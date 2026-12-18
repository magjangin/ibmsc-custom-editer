[한국어](../docs/AUDIT_REPORT.md) · [English](../docs-en/AUDIT_REPORT.md) · [日本語](../docs-ja/AUDIT_REPORT.md) · [简体中文](AUDIT_REPORT.md)

> 本文档为韩语原版的翻译。

# 全面审计与改进报告 (`AUDIT_REPORT.md`)

本文档按轮次记录 `ibmsc-custom-editer` 仓库的全文件全面审计、瓶颈解决以及更新健壮性强化的历史。

---

## Round 1 — 渲染、GDI+ 句柄泄漏、音频锁定与 64 位 Win10/11 健壮性强化

### 1. 审计范围
- 全部 31 个源文件（`.vb`）、6 个项目/清单/配置文件（`.sln`、`.vbproj`、`app.config`、`packages.config`、`app.manifest`、`Application.myapp`）、资源文件（`.resx`）、24 个主题·语言 XML（`iBMSC/Data/`、`misc/Data/`）。

### 2. 发现的核心问题与解决方案

| 类别 | 文件 | 发现的问题（原因） | 采用的解决方案 |
| --- | --- | --- | --- |
| **GDI+ 瓶颈/泄漏** | `PanelDraw.vb` | 每帧按可见音符数创建 `Pen`、`SolidBrush`、`LinearGradientBrush` 且未释放，导致每秒数万个非托管 GDI 句柄泄漏及 GC 卡顿；按小节重复分配 `SolidBrush` 与鼠标线 `Pen` | 所有 GDI+ 对象均用 `Using` 作用域立即释放，将小节号画刷移至循环外单一化，复用静态 `Pens.White`，添加零长度 `LinearGradientBrush` 的 `OutOfMemoryException` 防护（`EnsureDistinctGradientEnd`） |
| **标签转换瓶颈** | `PanelDraw.vb` | `DrawNote`/`DrawNoteNT` 每帧在 `C10to36` 后紧接着重复调用 2 次 `C36to10` 逆转换且未检查 `hWAV` 边界 | 引入 `ResolveNoteLabel` 辅助函数直接以整数索引（`Value \ 10000`）查询并加入 `1..UBound(hWAV)` 边界防护 |
| **波形绘制瓶颈** | `PanelDraw.vb` | `DrawWaveform` 每帧用 `ReDim Preserve` 重新分配 BPM 数组，并在数千像素上执行 `Decimal`（128 位软件除法）+ `O(Pixels * BPMs)` 嵌套循环 | 改为预计数单次分配 + `Double` FPU 运算 + 利用 `xI3` 单调递增性质的 `O(Pixels + BPMs)` 双指针扫描 |
| **资源生命周期** | `VisualSettings.vb`, `MainWindow.vb` | `visualSettings` 内的 21 个 `Pen`/`SolidBrush`/`Font` 在退出时未释放 | 实现 `IDisposable` 并在 `FormClosed` 时调用 `vo.Dispose()` |
| **对话框 GDI+ 泄漏** | `Dialogs/ColorPicker.vb`, `SCompareMethod.vb` | `CreateGraphics()` 未释放、零尺寸区域可能触发 `Allocate` 异常、`0..255` 循环内数百个画刷未释放 | 基于 `Using` 释放 `Graphics`/`BufferedGraphics`/画刷并添加空区域防护 |
| **文件锁定与设备兼容** | `Audio.vb`, `Waveform.vb` | `NVorbisSource.Dispose()` 中释放 `VorbisReader` 的代码被注释，导致试听 `.ogg` 后文件句柄被锁；无音频输出设备时 `New WasapiOut()` 抛异常导致无法启动 | 正确实现 `VorbisReader(stream, True)` 与 `Dispose()` 彻底消除 `.ogg` 文件锁；隔离 WASAPI 初始化/播放异常并加入忽略大小写的 `.wav`↔`.ogg` 回退；波形加载失败时由异常弹窗改为安全警告处理 |
| **64 位与 Win10/11 兼容** | `app.manifest`, `AboutBox1.vb`, `MainWindow.vb`, `OpGeneral.vb` | `Release|AnyCPU` 64 位运行时 `Me.Handle.ToInt32` 存在溢出风险、`app.manifest` 缺少 Windows 10/11 兼容 GUID、`BC40004` 编译警告（`hSCROLL`） | 将 Win32 P/Invoke（`SendMessage`、`SHChangeNotify`）改为 `IntPtr`，启用 Windows Vista~11 `<supportedOS>` 声明，应用 `Shadows Dim hSCROLL` 实现 0 警告 |

---

## Round 2 — 谱面读写与编辑算法瓶颈解决及 3 位 WAV·对话框一致性强化

### 1. 审计范围
- `ChartIO.vb`, `MainWindow.vb`, `PanelEvents.vb`, `EditorUndoRedo.vb`, `EditorColumns.vb`, `EditorRecent.vb`, `BMS.vb`, `Utilities.vb`, `MyO2.vb`, `TimeSelectionOps.vb`, `Dialogs/diagFind.*`, `Dialogs/dgStatistics.*`。

### 2. 发现的核心问题与解决方案

| 类别 | 文件 | 发现的问题（原因） | 采用的解决方案 |
| --- | --- | --- | --- |
| **保存时崩溃 Bug** | `ChartIO.vb` | `GenerateKeyTracks` 将小节边界相邻音符结转到 `xprevNotes` 时，通过 `BMSChannelList(CurrentBMSChannel)` 将字符串通道（`"SC"`、`"D1"`、`"11"`）错误强转为整数索引导致崩溃或错误通道映射；缺少地雷（`Landmine`）属性 | 改为直接引用 `CurrentBMSChannel`，补充 `.Landmine = IsChannelLandmine(CurrentBMSChannel)` 及下一小节 `MeasureBottom` 结转坐标修正 |
| **谱面加载 `O(N^2)` 瓶颈** | `ChartIO.vb` | `OpenBMS`/`OpenSM` 每个音符都调用 `ReDim Preserve Notes(Notes.Length)`（大谱面数万次全数组复制）、扩展字段字符串 `+=` 拼接、`#IF`/`#SWITCH` 第二遍重复解析 | 引入 `List(Of Note)` 缓冲（`O(N)`）、`StringBuilder`、第二遍条件栈同步及头部/数组索引边界防护 |
| **46,655 槽位 UI 瓶颈** | `ChartIO.vb`, `MainWindow.vb` | 46,655 次 `LWAV.Items.Add` 与 1,000 次 `LBeat.Items.Add` 单独调用导致打开文件/新建文件时 UI 阻塞 | 整合为 `PopulateWavList` 辅助函数（`BeginUpdate` + `AddRange` + `EndUpdate`）实现单次批量插入加速 |
| **谱面保存瓶颈** | `ChartIO.vb`, `EditorColumns.vb`, `BMS.vb` | `GetMeasureLimits` 线性扫描（`O(M*N)`）、每小节 72 通道 × 音符重复扫描、`GetBMSChannelBy` 运行时 `Convert.ToInt32("50", 16)` 解析、`IsChannelLandmine` 重复调用 `C36to10` | `GetMeasureLimits` 改为二分查找（`O(log N)`）、小节内音符单遍通道分桶（`Dictionary`）、编译期十六进制/Base36 常量化、`StringBuilder` 序列化 |
| **实时时间计算 Bug 与瓶颈** | `MainWindow.vb` | 每次鼠标移动都调用的 `GetTimeFromVPosition` 对全部音符执行 LINQ `GroupBy`+`ToDictionary`+`ElementAt`，且错误累加光标之后的未来 BPM 变速导致负数区间误差；悬停音符时显示 `TempVPosition` 时间 | 替换为零分配的 `[0, vpos)` 单遍积分（`deltaTicks * 1.25 / BPM`），同时解决未来 BPM 污染 Bug 与 GC 分配；悬停时显示 `Notes(xI1).VPosition` 时刻 |
| **编辑/删除/Undo `O(N^2)` 瓶颈** | `MainWindow.vb`, `EditorUndoRedo.vb`, `PanelEvents.vb`, `MyO2.vb`, `TimeSelectionOps.vb` | `RemoveNotes`、`fdrDelete`、`PerformCommand`（`opAddNote`/`opRemoveNote`）、`ConvertBMSE2NT`、`ConvertNT2BMSE` 对每个音符进行数组移位与反复 `ReDim Preserve`；`MoveToBGM` 冲突时重置 `xI0 = 1`（`Notes(1)` 漏掉 Bug + 多重循环瓶颈） | 将所有批量删除与转换改为 `O(N)` 单遍原地压缩，合并连续 `opAddNote`/`opRemoveNote` 批处理，`MoveToBGM` 引入 `HashSet(Of Integer)` 占用列查找 |
| **加入 `niSCROLL` 后 UI 索引错位 Bug** | `diagFind.*`, `dgStatistics.*` | 引入 `niSCROLL = 1` 后，`diagFind`（`Ctrl+F`）全部列 `Tag` 偏移 1 格，导致勾选 `A2` 实际选中 `A1` 且缺少 `SCROLL`；`dgStatistics`（`Ctrl+T`）行偏移 1 格，在 `BPM` 行输出 `SCROLL` 数量、缺失 `Total` 行且表头列重复 | 将 `diagFind` 全部复选框 `Tag` 对齐 `EditorColumns.vb` 常量并添加 `SCROLL` 按钮；将 `dgStatistics` 扩展为 8 行表（`SCROLL`~`Total`）并修正表头列（`Hidden`/`Errors`/`Total`）对齐 |
| **3 位 WAV (`001`–`ZZZ`) 一致性与并发文件访问** | `PanelEvents.vb`, `MainWindow.vb`, `diagFind.*`, `Utilities.vb` | 点击试听（`PanelPreviewNoteIndex`）、WAV 添加/移动（`AddToPOWAV`/`BWAVUp`/`BWAVDown`）、标签修改（`POBModify`）、查找（`diagFind`）固定在 2 位（`1295`）导致 3 位 WAV 异常；外部播放器运行时打开文件可能发生锁冲突 | 全流程扩展 `MaxWavIndex`（`46655`, `ZZZ`），`IsLabelMatch` 增加数字列边界防护，应用 `FileShare.ReadWrite`（`ReadTextShared`/`OpeniBMSC`），缓存 `isFontInstalled` 并将 `IsBase36` 改为零分配循环 |

---

## Round 3 — 环境配置、XML 解析器、UAC/只读兼容、旧版主题迁移与多语言完善

### 1. 审计范围
- `XMLUtil.vb`, `EditorPersistent.vb`, `ApplicationEvents.vb`, `MainWindow.vb`, `PanelEvents.vb`, `Utilities.vb`, `Option Windows/OpGeneral.vb`, `Option Windows/OpVisual.vb`, `Option Windows/OpPlayer.vb`, `Data/*.Lang.xml`（及 `misc/Data/*.Lang.xml`）、`.gitignore`、全部文档（`README.md`, `AGENTS.md`, `CLAUDE.md`, `docs/*`）。

### 2. 发现的核心问题与解决方案

| 类别 | 文件 | 发现的问题（原因） | 采用的解决方案 |
| --- | --- | --- | --- |
| **语言包加载死循环风险** | `EditorPersistent.vb` | `LoadLocale` 遍历 `<Font>` 和 `<MonoFont>` 时，`If xChildNode.LocalName <> "Family" Then Continue Do` 位于 `xChildNode = xChildNode.PreviousSibling` 之前，只要存在 XML 注释（`<!-- -->`）或其他子节点，启动时就会陷入永久死循环卡死 | 将 `PreviousSibling` 前移至 `Continue Do` 之前，并在字体样式创建失败时应用分级回退（`Regular` → `Bold` → 默认字体） |
| **XML/配置反序列化脆弱性** | `XMLUtil.vb`, `EditorPersistent.vb` | 直接调用 `CBool`/`CInt`/`CLng`/`CDec`/`Double.Parse` 及直接赋值 `NumericUpDown.Value`，加载损坏或混入区域小数点（`,`）的 XML 时发生 `FormatException` / `ArgumentOutOfRangeException` 崩溃；存在 XML 注释时直接强转 `XmlElement` 抛异常；`FileStream` 未释放 | 改为基于 `CultureInfo.InvariantCulture` 的 `TryParse`（含逗号小数点回退），所有 `NumericUpDown` 恢复均应用 `SetValClamped`，加入 `TryCast(node, XmlElement)` 防护及 `Using` 流管理 |
| **多显示器与窗口坐标兼容** | `EditorPersistent.vb` | 断开副显示器后启动时，窗口按先前显示器坐标恢复而被困在屏幕之外（Off-screen） | `EnsureWindowVisibleOnScreens` 检查与 `Screen.AllScreens` `WorkingArea` 的交集（`>= 64x32`），若在屏幕外则自动重排到主显示器工作区中央 |
| **旧版主题 `SCROLL` 错位 Bug** | `EditorPersistent.vb`, `OpVisual.vb` | 加载 iBMSC 2.x `.th` 主题（`LoadThemeComptability`，27 列）及 3.0~3.3 XML 主题时未反映 `niSCROLL = 1` 的插入，导致所有列宽·标题·颜色偏移 1 格，且 `"VKMOUSEOVERE "` 末尾空格拼写错误导致长度调整边框色被忽略 | 检测到 2.x `.th` 及 `< 3.4`（27 列）XML 时将 `Index >= 1` 列自动映射 `+1`（`SCROLL` 继承 `BPM` 样式），修复 `"VKMOUSEOVERE"` 拼写错误及空行解析异常，`OpVisual` 列宽应用 `SetValClamped` 并用 `Using` 释放模态对话框 |
| **只读文件夹与 UAC 兼容** | `Utilities.vb`, `ApplicationEvents.vb`, `MainWindow.vb`, `EditorPersistent.vb`, `OpGeneral.vb` | 在 `Program Files` 等写入受限文件夹中保存配置、自动保存、崩溃备份、光标临时文件（在 CWD 生成）、默认主题初始化（磁盘写入 `____TempFile.Theme.xml`）时因 `UnauthorizedAccessException` 失败；文件关联（`Associate`）直接写入管理员专用 `HKCR`，在普通权限（`asInvoker`）下必然失败 | 自动回退至可写路径 `%LocalAppData%\iBMSC`（`AutoSave`, `Temp`, `iBMSC.Settings.xml`）并在启动时双路径恢复扫描，基于 `Path.GetTempPath()` + `Guid` 生成临时光标，`TBThemeDef_Click` 改为内存加载 XML，文件扩展名关联改为非管理员 `HKCU\Software\Classes` |
| **`Ctrl+G` 跳转小节失效与写入模式双重渲染** | `MainWindow.vb`, `PanelEvents.vb` | `mnGotoMeasure_Click`（`Ctrl+G`）只修改 `PanelVScroll` 数组而未更新 `VScrollBar.Value`/`Minimum` 及重绘面板导致画面不动；写入模式鼠标移动时单次 `PMainInMouseMove` 重复调用 2 次 `RefreshPanelAll()`；大写扩展名（`.BMS`, `.WAV`）拖放遗漏 | 执行 `Ctrl+G` 时动态扩展滚动条 `Minimum` + 同步活动 `VScrollBar.Value` + 立即刷新；合并写入模式鼠标移动刷新为单次调用；拖放扩展名小写规范化并在退出时忽略被锁临时文件的删除异常 |
| **4 语言包一致性与编码** | `Data/*.Lang.xml`, `misc/Data/*.Lang.xml` | `eng.Lang.xml` 因 `<PromptEnterSTOP>` 重复拼写错误缺失 `PromptEnterSCROLL`；`kor.Lang.xml` 中 `파일 (F)`（“文件 (F)”）快捷键偏移错误（`amp="6"`）、`보기`/`변환`（“视图”/“转换”）误译、缺失 `SCROLL`·`GotoMeasure`·`PromptEnterMeasure` 翻译及旧版 `euc-kr` 编码；`jpn`/`chs` 缺失部分新键 | 将 `kor.Lang.xml` 转为 UTF-8 并全面补全缺失键与菜单误译，修正 `eng`/`jpn`/`chs` 缺失键及拼写错误，完成 `iBMSC/Data` ↔ `misc/Data` 24 个 XML 全解析验证且 SHA-256 100% 一致 |

---

## 历经 3 轮全面审计的最终总结

- **已完成审计范围：** VB.NET 源码 31 个 + 设计器/资源 + 清单/解决方案配置 + 多语言/主题 XML 24 个全面检查完成
- **构建完整性：** `MSBuild` `Debug` 与 `Release` 重新构建 **0 错误、0 警告**
- **兼容性保障：** 保持 `.ibmsc` 二进制格式（音符 31 字节记录及 Undo 流）100% 向下/向上兼容，同时支持标准 2 位 BMS（`mBMplay.exe`）与扩展 3 位 BMS（`001`–`ZZZ`，`46,655` 槽位）
