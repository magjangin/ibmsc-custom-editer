[한국어](../docs/AUDIT_REPORT.md) · [English](AUDIT_REPORT.md) · [日本語](../docs-ja/AUDIT_REPORT.md) · [简体中文](../docs-zh-CN/AUDIT_REPORT.md)

> This is a translation of the Korean document.

# Full Audit & Improvement Report (`AUDIT_REPORT.md`)

This document records the cycle-by-cycle history of full-repository audits, bottleneck resolutions, and update-resilience hardening for the `ibmsc-custom-editer` repository.

---

## Round 1 — Rendering, GDI+ Handle Leaks, Audio Locking & 64-bit Win10/11 Resilience

### 1. Audit Scope
- All 31 source files (`.vb`), 6 project/manifest/config files (`.sln`, `.vbproj`, `app.config`, `packages.config`, `app.manifest`, `Application.myapp`), resources (`.resx`), and 24 theme/language XML files (`iBMSC/Data/`, `misc/Data/`).

### 2. Core Issues Found & Resolutions

| Category | File | Issue Found (Root Cause) | Applied Fix |
| --- | --- | --- | --- |
| **GDI+ Bottleneck/Leaks** | `PanelDraw.vb` | Created `Pen`, `SolidBrush`, and `LinearGradientBrush` per visible note every frame without disposal, leaking tens of thousands of unmanaged GDI handles per second and causing GC stalls; repeatedly allocated per-measure `SolidBrush` and mouse-line `Pen` | Wrapped all GDI+ objects in `Using` scopes for immediate disposal, hoisted measure-number brush outside the loop, reused static `Pens.White`, and added zero-length `LinearGradientBrush` `OutOfMemoryException` guard (`EnsureDistinctGradientEnd`) |
| **Label Conversion Bottleneck** | `PanelDraw.vb` | `DrawNote`/`DrawNoteNT` redundantly called `C10to36` immediately followed by `C36to10` twice per frame without bounds-checking `hWAV` | Replaced with `ResolveNoteLabel` helper using direct integer index lookup (`Value \ 10000`) and `1..UBound(hWAV)` bounds check |
| **Waveform Drawing Bottleneck** | `PanelDraw.vb` | `DrawWaveform` reallocated the BPM array via `ReDim Preserve` every frame and ran `Decimal` (128-bit software division) + an `O(Pixels * BPMs)` nested loop across thousands of pixels | Pre-counted single allocation + `Double` FPU arithmetic + `O(Pixels + BPMs)` two-pointer scan exploiting monotonic `xI3` |
| **Resource Lifetime** | `VisualSettings.vb`, `MainWindow.vb` | 21 `Pen`/`SolidBrush`/`Font` objects inside `visualSettings` were never disposed on exit | Implemented `IDisposable` and called `vo.Dispose()` in `FormClosed` |
| **Dialog GDI+ Leaks** | `Dialogs/ColorPicker.vb`, `SCompareMethod.vb` | Unreleased `CreateGraphics()`, potential `Allocate` exception on zero-size regions, hundreds of undisposed brushes inside `0..255` loops | Disposed `Graphics`/`BufferedGraphics`/brushes with `Using` and added empty-region guards |
| **File Lock & Device Resilience** | `Audio.vb`, `Waveform.vb` | `VorbisReader` disposal in `NVorbisSource.Dispose()` was commented out, locking `.ogg` files after preview; `New WasapiOut()` threw on environments with no audio output device, preventing launch | Properly implemented `VorbisReader(stream, True)` and `Dispose()` to eliminate `.ogg` file locks; isolated WASAPI init/playback exceptions and added case-insensitive `.wav`↔`.ogg` fallback; replaced exception popups on waveform load failure with safe warnings |
| **64-bit & Win10/11 Resilience** | `app.manifest`, `AboutBox1.vb`, `MainWindow.vb`, `OpGeneral.vb` | `Me.Handle.ToInt32` overflow risk under `Release|AnyCPU` 64-bit, missing Windows 10/11 compatibility GUIDs in `app.manifest`, `BC40004` compiler warning (`hSCROLL`) | Switched Win32 P/Invoke (`SendMessage`, `SHChangeNotify`) to `IntPtr`, enabled Windows Vista–11 `<supportedOS>` declarations, applied `Shadows Dim hSCROLL` to achieve 0 warnings |

---

## Round 2 — Chart I/O & Editing Algorithm Bottlenecks + 3-Digit WAV & Dialog Consistency

### 1. Audit Scope
- `ChartIO.vb`, `MainWindow.vb`, `PanelEvents.vb`, `EditorUndoRedo.vb`, `EditorColumns.vb`, `EditorRecent.vb`, `BMS.vb`, `Utilities.vb`, `MyO2.vb`, `TimeSelectionOps.vb`, `Dialogs/diagFind.*`, `Dialogs/dgStatistics.*`.

### 2. Core Issues Found & Resolutions

| Category | File | Issue Found (Root Cause) | Applied Fix |
| --- | --- | --- | --- |
| **Crash Bug on Save** | `ChartIO.vb` | When carrying measure-boundary adjacent notes into `xprevNotes` in `GenerateKeyTracks`, `BMSChannelList(CurrentBMSChannel)` miscast string channels (`"SC"`, `"D1"`, `"11"`) as integer indices, causing crashes or wrong channel mapping; missing `Landmine` attribute | Referenced `CurrentBMSChannel` directly, added `.Landmine = IsChannelLandmine(CurrentBMSChannel)` and next-measure `MeasureBottom` carryover coordinate correction |
| **Chart Loading `O(N^2)` Bottleneck** | `ChartIO.vb` | `OpenBMS`/`OpenSM` called `ReDim Preserve Notes(Notes.Length)` per note (tens of thousands of full-array copies on large charts), accumulated extended-field strings with `+=`, and double-parsed `#IF`/`#SWITCH` in pass 2 | Introduced `List(Of Note)` buffering (`O(N)`), `StringBuilder`, pass-2 conditional stack sync, and header/array index bounds guards |
| **46,655-Slot UI Bottleneck** | `ChartIO.vb`, `MainWindow.vb` | 46,655 individual `LWAV.Items.Add` calls and 1,000 `LBeat.Items.Add` calls blocked the UI on file open / new file creation | Unified into `PopulateWavList` helper (`BeginUpdate` + `AddRange` + `EndUpdate`) for single-batch insertion |
| **Chart Saving Bottleneck** | `ChartIO.vb`, `EditorColumns.vb`, `BMS.vb` | Linear scan in `GetMeasureLimits` (`O(M*N)`), 72 channels × notes repeated scan per measure, runtime `Convert.ToInt32("50", 16)` in `GetBMSChannelBy`, repeated `C36to10` in `IsChannelLandmine` | Binary search in `GetMeasureLimits` (`O(log N)`), single-pass channel bucketing per measure (`Dictionary`), compile-time hex/Base36 constants, `StringBuilder` serialization |
| **Real-Time Timing Bug & Bottleneck** | `MainWindow.vb` | `GetTimeFromVPosition` (called on every mouse move) ran LINQ `GroupBy`+`ToDictionary`+`ElementAt` over all notes and erroneously summed future BPM changes past the cursor, causing negative-region drift; displayed `TempVPosition` time on note hover | Replaced with allocation-free `[0, vpos)` single-pass integration (`deltaTicks * 1.25 / BPM`), fixing both future-BPM contamination and GC allocations; displayed `Notes(xI1).VPosition` on hover |
| **Edit/Delete/Undo `O(N^2)` Bottleneck** | `MainWindow.vb`, `EditorUndoRedo.vb`, `PanelEvents.vb`, `MyO2.vb`, `TimeSelectionOps.vb` | `RemoveNotes`, `fdrDelete`, `PerformCommand` (`opAddNote`/`opRemoveNote`), `ConvertBMSE2NT`, and `ConvertNT2BMSE` shifted arrays and repeated `ReDim Preserve` per note; `MoveToBGM` reset `xI0 = 1` on collision (`Notes(1)` skip bug + multi-loop bottleneck) | Converted all bulk deletes/conversions to `O(N)` single-pass in-place compaction, batched consecutive `opAddNote`/`opRemoveNote`, and added `HashSet(Of Integer)` occupied-column lookup in `MoveToBGM` |
| **UI Index Shift After Adding `niSCROLL`** | `diagFind.*`, `dgStatistics.*` | After introducing `niSCROLL = 1`, all column `Tag` values in `diagFind` (`Ctrl+F`) shifted by 1 so checking `A2` selected `A1` and `SCROLL` was missing; rows in `dgStatistics` (`Ctrl+T`) shifted by 1, printing `SCROLL` counts on the `BPM` row, omitting `Total`, and duplicating header columns | Aligned all `diagFind` checkbox `Tag`s with `EditorColumns.vb` constants and added the `SCROLL` button; expanded `dgStatistics` to 8 rows (`SCROLL`–`Total`) and fixed header column alignment (`Hidden`/`Errors`/`Total`) |
| **3-Digit WAV (`001`–`ZZZ`) Consistency & Concurrent File Access** | `PanelEvents.vb`, `MainWindow.vb`, `diagFind.*`, `Utilities.vb` | Click preview (`PanelPreviewNoteIndex`), WAV add/move (`AddToPOWAV`/`BWAVUp`/`BWAVDown`), batch label modify (`POBModify`), and find (`diagFind`) were capped at 2 digits (`1295`), breaking 3-digit WAVs; opening a chart while an external player ran could hit lock conflicts | Expanded `MaxWavIndex` (`46655`, `ZZZ`) everywhere, added numeric-column bounds guard in `IsLabelMatch`, applied `FileShare.ReadWrite` (`ReadTextShared`/`OpeniBMSC`), cached `isFontInstalled`, and made `IsBase36` an allocation-free loop |

---

## Round 3 — Configuration, XML Parser, UAC/Read-Only Resilience, Legacy Theme Migration & Localization Completeness

### 1. Audit Scope
- `XMLUtil.vb`, `EditorPersistent.vb`, `ApplicationEvents.vb`, `MainWindow.vb`, `PanelEvents.vb`, `Utilities.vb`, `Option Windows/OpGeneral.vb`, `Option Windows/OpVisual.vb`, `Option Windows/OpPlayer.vb`, `Data/*.Lang.xml` (and `misc/Data/*.Lang.xml`), `.gitignore`, all docs (`README.md`, `AGENTS.md`, `CLAUDE.md`, `docs/*`).

### 2. Core Issues Found & Resolutions

| Category | File | Issue Found (Root Cause) | Applied Fix |
| --- | --- | --- | --- |
| **Language Pack Infinite Loop Risk** | `EditorPersistent.vb` | In `<Font>` and `<MonoFont>` traversal of `LoadLocale`, `If xChildNode.LocalName <> "Family" Then Continue Do` preceded `xChildNode = xChildNode.PreviousSibling`, causing a permanent infinite-loop freeze on startup if any XML comment (`<!-- -->`) or other child node existed | Moved `PreviousSibling` advance before `Continue Do` and added staged font-style fallback (`Regular` → `Bold` → default font) |
| **XML/Settings Deserialization Fragility** | `XMLUtil.vb`, `EditorPersistent.vb` | Direct `CBool`/`CInt`/`CLng`/`CDec`/`Double.Parse` calls and direct `NumericUpDown.Value` assignment caused `FormatException` / `ArgumentOutOfRangeException` crashes on corrupted XML or locale commas (`,`); direct `XmlElement` cast crashed on XML comments; `FileStream` left undisposed | Switched to `CultureInfo.InvariantCulture` `TryParse` (with comma-decimal fallback), applied `SetValClamped` to all `NumericUpDown` restorations, added `TryCast(node, XmlElement)` guards and `Using` stream management |
| **Multi-Monitor & Window Bounds Resilience** | `EditorPersistent.vb` | After disconnecting a secondary monitor, launching restored the window to off-screen coordinates | `EnsureWindowVisibleOnScreens` checks intersection (`>= 64x32`) with `Screen.AllScreens` and automatically recenters onto the primary monitor's working area if off-screen |
| **Legacy Theme `SCROLL` Shift Bug** | `EditorPersistent.vb`, `OpVisual.vb` | Loading iBMSC 2.x `.th` themes (`LoadThemeComptability`, 27 cols) and 3.0–3.3 XML themes ignored `niSCROLL = 1`, shifting all column widths, titles, and colors by 1; trailing-space typo `"VKMOUSEOVERE "` caused length-adjust border color to be ignored | Auto-mapped `Index >= 1` columns by `+1` when 2.x `.th` or `< 3.4` (27-col) XML is detected (`SCROLL` inherits `BPM` style), fixed `"VKMOUSEOVERE"` typo and blank-line parse exceptions, applied `SetValClamped` in `OpVisual`, and disposed modal dialogs via `Using` |
| **Read-Only Folder & UAC Resilience** | `Utilities.vb`, `ApplicationEvents.vb`, `MainWindow.vb`, `EditorPersistent.vb`, `OpGeneral.vb` | Running from `Program Files` or read-only folders threw `UnauthorizedAccessException` when saving settings, autosaves, crash backups, temp cursors (created in CWD), or default theme init (`____TempFile.Theme.xml` written to disk); file association (`Associate`) wrote directly to admin-only `HKCR` and always failed under `asInvoker` | Auto-fallback to writable `%LocalAppData%\iBMSC` (`AutoSave`, `Temp`, `iBMSC.Settings.xml`) with dual-location recovery scan on startup, `Path.GetTempPath()` + `Guid` temp cursors, in-memory XML loading in `TBThemeDef_Click`, and non-admin `HKCU\Software\Classes` file associations |
| **`Ctrl+G` Goto Measure Broken & Double Render in Write Mode** | `MainWindow.vb`, `PanelEvents.vb` | `mnGotoMeasure_Click` (`Ctrl+G`) only updated the `PanelVScroll` array without updating `VScrollBar.Value`/`Minimum` or repainting, so the view never scrolled; `PMainInMouseMove` in write mode redundantly called `RefreshPanelAll()` twice per move; uppercase extensions (`.BMS`, `.WAV`) were missed in drag & drop | Dynamically expanded scrollbar `Minimum`, synced active `VScrollBar.Value`, and refreshed immediately on `Ctrl+G`; merged write-mode mouse-move refreshes into a single call; lowercased drag & drop extensions and ignored locked temp-file deletion errors on exit |
| **4-Language Pack Consistency & Encoding** | `Data/*.Lang.xml`, `misc/Data/*.Lang.xml` | Duplicate `<PromptEnterSTOP>` typo in `eng.Lang.xml` omitted `PromptEnterSCROLL`; `kor.Lang.xml` had shortcut offset bug in `파일 (F)` ("File (F)", `amp="6"`), mistranslations in `보기`/`변환` ("View"/"Convert"), missing `SCROLL`/`GotoMeasure`/`PromptEnterMeasure`, and legacy `euc-kr` encoding; `jpn`/`chs` missed several new keys | Converted `kor.Lang.xml` to UTF-8 and fixed missing keys & menu mistranslations, fixed missing keys & typos in `eng`/`jpn`/`chs`, and verified 100% parser validity and SHA-256 parity across all 24 XML files between `iBMSC/Data` and `misc/Data` |

---

## Final Summary Across All 3 Audit Rounds

- **Completed Audit Scope:** Full inspection of 31 VB.NET source files + designers/resources + manifest/solution configs + 24 localization/theme XMLs
- **Build Integrity:** `MSBuild` `Debug` and `Release` rebuilds with **0 errors, 0 warnings**
- **Compatibility Guarantee:** 100% backward/forward compatibility for the `.ibmsc` binary format (31-byte note records and Undo stream), supporting both standard 2-digit BMS (`mBMplay.exe`) and extended 3-digit BMS (`001`–`ZZZ`, `46,655` slots)
