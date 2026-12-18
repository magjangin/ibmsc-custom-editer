[한국어](README.md) · [English](README.en.md) · [日本語](README.ja.md) · [简体中文](README.zh-CN.md)

> 本文是韩文 README 的翻译。

# μBMSC Custom Editor (`ibmsc-custom-editer`)

这是 **iBMSC / μBMSC (VB.NET WinForms, .NET Framework 4.8)** 的自定义分支（fork），针对 Windows 10 / 11 64 位环境以及大体量 BMS/BME/BML/PMS 自制谱面制作工作流，强化了稳定性、渲染性能和外部播放器兼容性。

---

## 主要特性与自定义改进

### 1. 编辑与格式支持
- **支持的谱面格式：** `.bms`、`.bme`、`.bml`、`.pms`、`.txt`，导入 StepMania `.sm`，读写 `.ibmsc` 项目二进制文件
- **扩展 3 位 Base36 WAV 槽位（`001`–`ZZZ`）：** 突破原有 2 位（`01`–`ZZ`，1,295 个）的上限，支持编辑最多 **46,655 个**键音槽位
- **扩展时间事件：** 提供将 `#BPMxx` / `#STOPxx` 扩展至最多 1,295 个的选项，并支持编辑 `#SCROLLxx`（`SC` 通道）滚动变速
- **双长条输入模式：** 可在 NoteTool（`NT`）基于长度的编辑模式与传统 `BMSE` 起点/终点配对（`#LNTYPE 1` / `#LNOBJ`）编辑模式之间实时切换
- **三分屏同步视口：** 左、中、右 3 个可独立或锁定滚动的面板，以及实时立体声 BGM 波形（`WAV` / `OGG`）叠加显示

### 2. 外部预览播放器兼容性
- **针对 `mBMplay.exe` 自动切换为标准 2 位 BMS：** 当预览播放器为 `mBMplay.exe` 时，以 2 位 Base36（`#WAV01`–`#WAVZZ`）标准格式生成临时 BMS（`___TempBMS.bms`）；对于 `uBMplay.exe` / `o2play.exe` 等扩展播放器，则以 3 位格式运行预览。
- **保证工作目录：** 将谱面文件夹固定为 `WorkingDirectory`，防止以相对路径引用的音频和 BGA 资源丢失。

### 3. 解决性能瓶颈并增强运行时健壮性
- **消除 GDI+ 非托管句柄泄漏：** 原先每帧创建数百个的 `Pen`、`SolidBrush`、`LinearGradientBrush`、`BufferedGraphics`、`Graphics` 句柄现在会立即释放（`Using`），并加入了针对零长度渐变 `OutOfMemoryException` 的防护逻辑。
- **高速波形渲染（`O(Pixels + BPMs)`）：** 通过流式分块解码防止加载大体量音频时出现 OOM，并将 `Decimal` 除法改为 `Double` FPU 运算和单调递增的双指针扫描。
- **大体量谱面读写与编辑的 `O(N)` 优化：** 应用了 BMS/SM 解析（`List(Of Note)` + `StringBuilder`）、46,655 槽位 WAV 列表的单次批量更新（`AddRange`）、基于二分查找的小节查询（`O(log M)`）、鼠标移动时实时时间积分的零分配化，以及多音符删除、Undo/Redo、BGM 移动的单遍压缩。
- **3 位 WAV 全范围一致性与对话框正确性：** 在点击音符试听、WAV 批量注册与排序、标签批量修改、查找/替换（`Ctrl+F`）、统计（`Ctrl+T`）等对话框中，均能正确处理 `#SCROLL` 列和 3 位 `#WAV001`–`#WAVZZZ`（46,655 个槽位）；借助 `FileShare.ReadWrite` 共享流，即使外部 BMS 播放器正在运行，也能无锁冲突地打开谱面。
- **解除音频文件锁定并兼容无音频设备环境：** 释放 `NVorbisSource` 时会立即关闭底层文件流，解决了外部编辑 `.ogg` 键音时的锁定问题；在没有音频输出设备的环境（如远程桌面）中也能正常运行而不会崩溃。
- **兼容只读文件夹、多显示器和无 UAC 权限：** 从 `Program Files` 或只读文件夹运行时，设置、自动保存和崩溃备份会自动回退到 `%LocalAppData%\iBMSC`；此外还支持副显示器断开后自动恢复移出屏幕的窗口位置、无需管理员权限（`HKCU\Software\Classes`）的文件扩展名关联、旧版 2.x/3.0~3.3 主题的列自动修正，以及 4 种语言（`kor`、`eng`、`jpn`、`chs`）架构的完整性。
- **兼容 Windows 10/11 64 位（`AnyCPU`）：** 采用基于 `IntPtr` 的 Win32 P/Invoke（`SendMessage`、`SHChangeNotify`）和最新的操作系统兼容性清单（`app.manifest`）。

---

## 基于 BMS 刻（Tick）的时间公式

编辑器内部所有音符坐标（`VPosition`）以及 BGM 波形采样映射，都按照以 **4/4 拍 1 小节 = 192 刻（1 拍 = 48 刻）** 为基准的刻公式计算。

- **应用小节倍率 $R_m$（`#mmm02:R`）时的小节长度：**
  $$\text{MeasureTicks}(m) = 192 \times R_m$$
- **以小节为单位的经过时间（秒）：**
  $$\Delta t_{\text{measure}} = R_m \times \frac{240}{\text{BPM}}$$
- **任意刻位移 $\Delta\text{tick}$ 的经过时间（秒）：**
  $$\Delta t = \frac{\Delta\text{tick}}{192} \times \frac{240}{\text{BPM}} = \frac{\Delta\text{tick} \times 1.25}{\text{BPM}}$$
- **`#STOP` 事件的停顿时间（1 个 STOP 单位 = 1/192 小节 = 1 刻）：**
  $$\Delta t_{\text{stop}} = \frac{\text{STOP}}{192} \times \frac{240}{\text{BPM}} = \frac{\text{STOP} \times 1.25}{\text{BPM}}$$

---

## 构建与运行方法

### 环境要求
- Windows 10 / 11
- **.NET Framework 4.8** Developer Pack
- Visual Studio 2022 或更高版本（或 MSBuild 15.0+）

### 使用 MSBuild 命令行构建
```powershell
# Release 构建（输出：iBMSC\bin\Release\μBMSC.exe）
msbuild iBMSC.sln /t:Build /p:Configuration=Release /v:minimal

# Debug 构建（输出：iBMSC\bin\Debug\μBMSC.exe）
msbuild iBMSC.sln /t:Build /p:Configuration=Debug /v:minimal
```

---

## 目录结构

| 路径 | 说明 |
| --- | --- |
| `iBMSC.sln` | Visual Studio 解决方案文件 |
| `iBMSC/MainWindow.vb` | 主编辑器状态、音符排序/配对、文件菜单及预览启动 |
| `iBMSC/ChartIO.vb` | `.bms`/`.bme`/`.bml`/`.pms`/`.sm`/`.ibmsc` 的解析器与序列化引擎 |
| `iBMSC/PanelDraw.vb` | 三分屏面板的 `BufferedGraphics` 渲染，网格、音符和波形的绘制 |
| `iBMSC/PanelEvents.vb` | 鼠标/键盘输入、音符放置·拖动·长度调整、框选 |
| `iBMSC/Audio.vb`, `Waveform.vb` | 基于 `CSCore` WASAPI + `NVorbis` 的键音试听及 BGM 波形解码器 |
| `iBMSC/EditorPersistent.vb` | 设置（`iBMSC.Settings.xml`）、主题（`*.Theme.xml`）、语言包（`*.Lang.xml`）加载器 |
| `iBMSC/TimeSelectionOps.vb` | 基于时间范围选择的 BPM 倍速/区间变速及 STOP 转换 |
| `iBMSC/Data/` | 默认多语言语言包（`kor`、`eng`、`jpn`、`chs`）及主题预设 XML |
| [`docs-zh-CN/ARCHITECTURE.md`](docs-zh-CN/ARCHITECTURE.md) | 刻时间模型、内部列与 BMS 通道的映射、`.ibmsc` 二进制规范及复杂度表 |
| [`docs-zh-CN/AUDIT_REPORT.md`](docs-zh-CN/AUDIT_REPORT.md) | 各轮次的全面审计结果、瓶颈解决及更新健壮性强化的历史 |

---

## 主要快捷键

| 快捷键 | 操作 |
| --- | --- |
| `F1` / `F2` / `F3` | 切换时间选择模式 / 选择模式 / 写入模式 |
| `F5` / `F6` / `F7` | 从头播放预览 / 从当前小节播放 / 停止 |
| `F11` | 切换全屏 |
| `Ctrl+Z` / `Ctrl+Y` | 撤销 / 重做（最多 100 步的环形缓冲区） |
| `Ctrl+G` | 立即滚动到指定小节（`0`–`999`） |
| `Ctrl+F` / `Ctrl+T` | 按范围查找·删除·批量替换音符 / 查看各通道的音符统计 |
| `G` / `D` | 切换网格吸附 / 切换垂直移动锁定 |
| `,` / `.` / `/` | 网格细分 2 倍 / 1/2 倍 / 切换为自定义（`/`）细分 |
| `1`–`8`, `0` | 将选中的音符移动到 `A1`–`A8` 或空的 `BGM` 轨道 |
| `Shift` / `Ctrl` / `Ctrl+Shift` | （写入模式）长条 / 隐形音符（Hidden）/ 地雷音符（Landmine） |

---

## 故障排除与 FAQ

- **在预览播放器（`mBMplay` vs `uBMplay`）中听不到 3 位 `#WAV001` 音频时：**
  `mBMplay.exe` 只支持标准 2 位 Base36（`01`–`ZZ`，最多 1,295 个），因此编辑器在预览时会自动生成 2 位 BMS。要预览使用 1,296 个以上键音的大体量谱面，请连接 `uBMplay.exe` 或 `beatoraja` / `LR2` 系列播放器。
- **安装在 `Program Files` 等写入受限的文件夹时，设置和自动保存的位置：**
  如果运行文件夹有写入权限，则以便携模式保存到运行文件夹；如果没有权限，则自动改为保存到 `%LocalAppData%\iBMSC\`（`iBMSC.Settings.xml`、`AutoSave\`）并从该处恢复。
- **关联文件扩展名（`.bms`、`.bme`、`.pms`、`.ibmsc`）是否需要管理员权限：**
  `일반 옵션 → 파일 확장자`（常规选项 → 文件扩展名）中的关联写入当前用户的注册表（`HKCU\Software\Classes`），因此无需提升管理员权限（UAC）即可直接生效。

---

## 许可证与致谢

- Original **iBMSC** by **Doaz** (`[4th Age]`)
- **μBMSC** patches by **zardoru** (`CSCore` + `NVorbis`, `#SCROLL`, 3-digit `#WAV`)
- Custom fork & performance/compatibility maintenance by **magjangin**
