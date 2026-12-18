[한국어](../docs/ARCHITECTURE.md) · [English](../docs-en/ARCHITECTURE.md) · [日本語](../docs-ja/ARCHITECTURE.md) · [简体中文](ARCHITECTURE.md)

> 本文档为韩语原版的翻译。

# μBMSC Custom Editor — 架构与格式规范 (`ARCHITECTURE.md`)

## 1. 基于刻的时间·坐标模型 (Tick-Based Timing Model)

为避免浮点数时间误差，μBMSC 将所有编辑运算都建立在 **刻（`VPosition`）** 坐标系之上。

- **基础分辨率：** 4/4 拍（`Ratio = 1.0`）1 小节 = `192` 刻，1 拍（四分音符）= `48` 刻
- **变拍子小节（`#mmm02:R`）：** 当小节 $m \in [0, 999]$ 的倍率为 $R_m$ 时，
  $$\text{MeasureLength}[m] = 192 \times R_m, \quad \text{MeasureBottom}[m] = \sum_{k=0}^{m-1} \text{MeasureLength}[k]$$
- **刻 → 小节逆变换（`MeasureAtDisplacement`）：** 对 `MeasureBottom[1..999]` 数组执行上界二分查找（`O(log M)`，最多 10 次比较），确定任意 `VPosition` 所属的小节索引。
- **刻 → 秒（Seconds）积分（`GetTimeFromVPosition`）：**
  在 `[0, VPosition)` 区间上单遍遍历已排序的 `Notes[1..N]`（`O(N)`，零分配），积分各区间的当前有效 BPM 与 `#STOP` 停顿刻数。
  $$\Delta t_{\text{run}} = \frac{\Delta\text{tick}}{192} \times \frac{240}{\text{BPM}} = \frac{\Delta\text{tick} \times 1.25}{\text{BPM}}, \qquad \Delta t_{\text{stop}} = \frac{\text{STOP}}{192} \times \frac{240}{\text{BPM}} = \frac{\text{STOP} \times 1.25}{\text{BPM}}$$
  若同一 `VPosition` 同时放置了 `#BPM` 变更与 `#STOP` 事件，则依据 BMS 标准先应用 `#BPM` 变更，再按新 BPM 计算 `#STOP` 持续时间。

---

## 2. 内部列索引与 BMS 通道映射 (`EditorColumns.vb`)

| 内部索引常量 | 值 | 列名 | BMS 基础通道 | LongNote 通道 | Hidden 通道 | Landmine 通道 |
| --- | --- | --- | --- | --- | --- | --- |
| `niMeasure` | `0` | `Measure` | `#mmm02`（倍率） | - | - | - |
| `niSCROLL` | `1` | `SCROLL` | `SC`（`#SCROLLxx`） | - | - | - |
| `niBPM` | `2` | `BPM` | `03`（整数 Hex） / `08`（`#BPMxx`） | - | - | - |
| `niSTOP` | `3` | `STOP` | `09`（`#STOPxx`） | - | - | - |
| `niA1`–`niA8` | `5`–`12` | 1P 搓皿 + 7 键 | `16, 11..15, 18, 19` | `56, 51..55, 58, 59` | `36, 31..35, 38, 39` | `D6, D1..D5, D8, D9` |
| `niD1`–`niD8` | `14`–`21` | 2P 7 键 + 搓皿 | `21..25, 28, 29, 26` | `61..65, 68, 69, 66` | `41..45, 48, 49, 46` | `E1..E5, E8, E9, E6` |
| `niBGA` / `niLAYER` / `niPOOR` | `23` / `24` / `25` | 演出轨道 | `04` / `07` / `06` | - | - | - |
| `niB` 及以上 | `27+` | `B1`, `B2`, ... | `01`（多轨） | - | - | - |

> **设计注意事项：** 加入 `niSCROLL = 1` 后，从 `niBPM` 起的所有列索引相比旧版 iBMSC 3.0 均后移 `+1`。查找/替换（`diagFind`）与统计（`dgStatistics`）对话框也与此表保持 1:1 同步。

---

## 3. 核心流水线时间复杂度对比

| 流水线 | 原复杂度 | 优化后复杂度 | 核心技术 |
| --- | --- | --- | --- |
| `OpenBMS` / `OpenSM` 音符加载 | `O(N^2)` | **`O(N)`** | `List(Of Note)` 扩容缓冲 + `StringBuilder` |
| `LWAV`（46,655 槽位） / `LBeat`（1,000 小节）刷新 | 46,655 次独立 Win32 消息 | **单次批量（`AddRange`）** | `BeginUpdate()` / `AddRange(Object())` / `EndUpdate()` |
| `SaveBMS` 小节区间查找 (`GetMeasureLimits`) | `O(M * N)` | **`O(M log N)`** | 对已排序 `Notes` 进行二分查找 |
| `SaveBMS` 分通道生成轨道 (`GenerateKeyTracks`) | `O(72 * K)` + 字符串重分配 | **`O(K)`** | 小节内音符单遍通道分桶（`Dictionary`）+ `StringBuilder` |
| `MeasureAtDisplacement` | `O(M)`（`999` 次线性扫描） | **`O(log M)`**（`<= 10` 次） | `MeasureBottom` 上界二分查找 |
| `GetTimeFromVPosition`（每次鼠标移动调用） | LINQ 多次分配 + `ElementAt` `O(B^2)` | **`O(N)` 零分配提前结束** | `[0, vpos)` 单循环积分 |
| `RemoveNotes` / `fdrDelete` / `PerformCommand` | `O(N^2 * K)`（反复 `ReDim Preserve`） | **`O(N)` 单次压缩** | 原地写指针压缩与连续 Undo/Redo 批处理 |
| `MoveToBGM` | `O(M * BGMCols * N)` | **`O(M * N)` 提前结束** | `HashSet(Of Integer)` 收集占用轨道 |
| `DrawWaveform` | `O(Pixels * BPMs)`（`Decimal`） | **`O(Pixels + BPMs)`（`Double`）** | 单调递增双指针扫描 |

---

## 4. `.ibmsc` 项目二进制格式摘要

- **魔数头部（8 字节）：** `"iBMSC"`（`0x534D4269`, `0x43`）+ `Major(1B)` + `Minor(1B)` + `Build(1B)`
- **分块结构（`Int32` FourCC）：**
  - `Pref` (`0x66657250`)：位掩码编辑选项 + 网格细分/倍率
  - `Head` (`0x64616548`)：元数据字符串（UTF-16LE）、基准 BPM（`Int64`，$\times 10000$）、Player/Rank/Difficulty/LNOBJ
  - `WAV\0` (`0x00564157`)：WAV 选项标志 + `(UInt16 Index, String Path)` 列表
  - `Beat` (`0x74616542`)：拍号变更模式 + 非 `192.0` 的变拍子小节列表
  - `Expn` (`0x6E707845`)：`#RANDOM` / `#IF` 等扩展 BMS 脚本原文
  - `Note` (`0x65746F4E`)：音符总数（`Int32`）+ 每个音符 31 字节记录（`Double VPos`, `Int32 Col`, `Int64 Val`, `Bool LN`, `Double Len`, `Bool Hid`, `Bool Mine`）
  - `Undo` (`0x6F646E55`)：100 槽位 Undo/Redo 链表命令序列化流

---

## 5. 环境配置、权限与系统更新健壮性架构

1. **只读目录自动回退（`Utilities.vb`, `EditorPersistent.vb`, `MainWindow.vb`, `ApplicationEvents.vb`）：**
   - 若便携文件夹具有写入权限，则按原样优先使用可执行文件所在目录（`My.Application.Info.DirectoryPath`）。
   - 当从 `Program Files` 或只读卷运行导致无法写入时，自动回退至 `%LocalAppData%\iBMSC\` 子目录（`iBMSC.Settings.xml`, `AutoSave\AutoSave_*.IBMSC`, `Temp\___TempBMS.bms`），并在启动时同时检查执行目录与 `%LocalAppData%\iBMSC` 两处，确保配置与自动保存无遗漏恢复。
2. **非管理员（`asInvoker`）文件扩展名关联（`Option Windows/OpGeneral.vb`）：**
   - 不写入需要管理员权限的 `HKEY_CLASSES_ROOT`，而是将 ProgID（`iBMSC.BMS`, `iBMSC.BME`, `iBMSC.BML`, `iBMSC.PMS`, `iBMSC.iBMSC`）注册至 `HKEY_CURRENT_USER\Software\Classes` 与 `Explorer\FileExts\<ext>\OpenWithProgids`，并通过 `SHChangeNotify(SHCNE_ASSOCCHANGED)` 立即刷新资源管理器图标缓存。
3. **多显示器与旧版主题兼容（`EditorPersistent.vb`）：**
   - `EnsureWindowVisibleOnScreens` 检查还原窗口区域与 `Screen.AllScreens` 的 `WorkingArea` 交集（`>= 64x32`），确保显示器布局变更后窗口不会被困在屏幕之外。
   - 加载 iBMSC 2.x `.th` 主题（27 列）及 3.0~3.3 `.Theme.xml`（27 列）时，自动修正因插入 `niSCROLL = 1` 引起的列索引偏移，保证所有列颜色与宽度不发生错位。
