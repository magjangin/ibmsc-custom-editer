[한국어](README.md) · [English](README.en.md) · [日本語](README.ja.md) · [简体中文](README.zh-CN.md)

> This is a translation of the Korean README.

# μBMSC Custom Editor (`ibmsc-custom-editer`)

A custom fork of **iBMSC / μBMSC (VB.NET WinForms, .NET Framework 4.8)** with improved stability, rendering performance and external player compatibility, tuned for Windows 10 / 11 64-bit and for large-scale BMS/BME/BML/PMS custom chart authoring workflows.

---

## Key features and custom improvements

### 1. Editing and format support
- **Supported chart formats:** `.bms`, `.bme`, `.bml`, `.pms`, `.txt`, StepMania `.sm` import, and `.ibmsc` project binary read/write
- **Extended 3-digit Base36 WAV slots (`001`–`ZZZ`):** Goes beyond the old 2-digit limit (`01`–`ZZ`, 1,295 slots) and supports editing up to **46,655** keysound slots
- **Extended timing events:** An option to extend `#BPMxx` / `#STOPxx` up to 1,295 entries, plus editing of `#SCROLLxx` (`SC` channel) scroll speed changes
- **Dual long note input modes:** Switch in real time between the NoteTool (`NT`) length-based editing mode and the traditional `BMSE` start/end pair (`#LNTYPE 1` / `#LNOBJ`) editing mode
- **Three-pane synchronized viewport:** Three left/center/right panels with independent or locked scrolling, and a real-time stereo BGM waveform (`WAV` / `OGG`) overlay

### 2. External preview player compatibility
- **Automatic standard 2-digit BMS branch for `mBMplay.exe`:** When the preview player is `mBMplay.exe`, the editor generates a temporary BMS (`___TempBMS.bms`) in the standard 2-digit Base36 format (`#WAV01`–`#WAVZZ`); for extended players such as `uBMplay.exe` / `o2play.exe`, it runs the preview in the 3-digit format.
- **Guaranteed working directory:** The chart folder is fixed as the `WorkingDirectory`, preventing missing audio and BGA assets referenced by relative paths.

### 3. Performance bottleneck fixes and runtime hardening
- **Eliminated GDI+ unmanaged handle leaks:** The `Pen`, `SolidBrush`, `LinearGradientBrush`, `BufferedGraphics` and `Graphics` handles that used to be created by the hundreds per frame are now released immediately (`Using`), and a guard against the zero-length gradient `OutOfMemoryException` has been added.
- **Fast waveform rendering (`O(Pixels + BPMs)`):** Streaming chunk decoding prevents OOM when loading large audio files, and `Decimal` division has been replaced with `Double` FPU arithmetic and a monotonically increasing two-pointer scan.
- **`O(N)` optimization of large-chart I/O and editing:** Applied BMS/SM parsing (`List(Of Note)` + `StringBuilder`), single-batch updates of the 46,655-slot WAV list (`AddRange`), binary-search-based measure lookup (`O(log M)`), allocation-free real-time time integration on mouse move, and single-pass compaction for multi-note deletion, Undo/Redo and BGM moves.
- **3-digit WAV consistency across the board and dialog correctness:** The `#SCROLL` column and 3-digit `#WAV001`–`#WAVZZZ` (46,655 slots) are handled correctly throughout note-click preview, batch WAV registration and reordering, batch label changes, and the Find/Replace (`Ctrl+F`) and Statistics (`Ctrl+T`) dialogs. Shared streams with `FileShare.ReadWrite` let you open charts without lock conflicts even while an external BMS player is running.
- **Released audio file locks and tolerance of missing audio devices:** When an `NVorbisSource` is disposed, the underlying file stream is closed immediately, removing the lock that blocked external editing of `.ogg` keysounds; the editor also runs without crashing in environments with no audio output device (such as Remote Desktop).
- **Tolerance of read-only folders, multiple monitors and no UAC elevation:** When run from `Program Files` or a read-only folder, settings, autosave and crash backups automatically fall back to `%LocalAppData%\iBMSC`. Window positions left off-screen after a secondary monitor is disconnected are restored automatically, file extension associations work without administrator rights (`HKCU\Software\Classes`), legacy 2.x/3.0–3.3 themes get their columns corrected automatically, and the schemas of all four languages (`kor`, `eng`, `jpn`, `chs`) are complete.
- **Windows 10/11 64-bit (`AnyCPU`) compatibility:** Applied `IntPtr`-based Win32 P/Invoke (`SendMessage`, `SHChangeNotify`) and a modern OS compatibility manifest (`app.manifest`).

---

## BMS tick-based timing formulas

All note coordinates (`VPosition`) inside the editor and the BGM waveform sample mapping are computed with tick formulas based on **one 4/4 measure = 192 ticks (one beat = 48 ticks)**.

- **Measure length when the measure ratio $R_m$ (`#mmm02:R`) is applied:**
  $$\text{MeasureTicks}(m) = 192 \times R_m$$
- **Elapsed time per measure (seconds):**
  $$\Delta t_{\text{measure}} = R_m \times \frac{240}{\text{BPM}}$$
- **Elapsed time for an arbitrary tick offset $\Delta\text{tick}$ (seconds):**
  $$\Delta t = \frac{\Delta\text{tick}}{192} \times \frac{240}{\text{BPM}} = \frac{\Delta\text{tick} \times 1.25}{\text{BPM}}$$
- **Stop duration of a `#STOP` event (1 STOP unit = 1/192 measure = 1 tick):**
  $$\Delta t_{\text{stop}} = \frac{\text{STOP}}{192} \times \frac{240}{\text{BPM}} = \frac{\text{STOP} \times 1.25}{\text{BPM}}$$

---

## How to build and run

### Requirements
- Windows 10 / 11
- **.NET Framework 4.8** Developer Pack
- Visual Studio 2022 or later (or MSBuild 15.0+)

### Command-line build with MSBuild
```powershell
# Release build (output: iBMSC\bin\Release\μBMSC.exe)
msbuild iBMSC.sln /t:Build /p:Configuration=Release /v:minimal

# Debug build (output: iBMSC\bin\Debug\μBMSC.exe)
msbuild iBMSC.sln /t:Build /p:Configuration=Debug /v:minimal
```

---

## Directory structure

| Path | Description |
| --- | --- |
| `iBMSC.sln` | Visual Studio solution file |
| `iBMSC/MainWindow.vb` | Main editor state, note sorting/pairing, File menu and preview launch |
| `iBMSC/ChartIO.vb` | Parser and serialization engine for `.bms`/`.bme`/`.bml`/`.pms`/`.sm`/`.ibmsc` |
| `iBMSC/PanelDraw.vb` | `BufferedGraphics` rendering of the three panels; drawing of grid, notes and waveform |
| `iBMSC/PanelEvents.vb` | Mouse/keyboard input, note placement, dragging and length adjustment, box selection |
| `iBMSC/Audio.vb`, `Waveform.vb` | `CSCore` WASAPI + `NVorbis` keysound preview and BGM waveform decoder |
| `iBMSC/EditorPersistent.vb` | Loader for settings (`iBMSC.Settings.xml`), themes (`*.Theme.xml`) and language packs (`*.Lang.xml`) |
| `iBMSC/TimeSelectionOps.vb` | BPM scaling, per-section speed changes and STOP conversion based on time-range selection |
| `iBMSC/Data/` | Default multilingual language packs (`kor`, `eng`, `jpn`, `chs`) and theme preset XML |
| [`docs-en/ARCHITECTURE.md`](docs-en/ARCHITECTURE.md) | Tick timing model, internal column-to-BMS channel mapping, `.ibmsc` binary specification and complexity tables |
| [`docs-en/AUDIT_REPORT.md`](docs-en/AUDIT_REPORT.md) | Results of full audits per cycle, and the history of bottleneck fixes and update-resilience hardening |

---

## Main keyboard shortcuts

| Shortcut | Action |
| --- | --- |
| `F1` / `F2` / `F3` | Switch to time selection mode / selection mode / write mode |
| `F5` / `F6` / `F7` | Play preview from the start / play from the current measure / stop |
| `F11` | Toggle full screen |
| `Ctrl+Z` / `Ctrl+Y` | Undo / redo (ring buffer of up to 100 steps) |
| `Ctrl+G` | Scroll straight to a given measure (`0`–`999`) |
| `Ctrl+F` / `Ctrl+T` | Search, delete and batch-replace notes in a range / view per-channel note statistics |
| `G` / `D` | Toggle grid snap / toggle vertical movement lock |
| `,` / `.` / `/` | Grid division ×2 / ×1/2 / switch to custom (`/`) division |
| `1`–`8`, `0` | Move selected notes to `A1`–`A8` or to an empty `BGM` track |
| `Shift` / `Ctrl` / `Ctrl+Shift` | (Write mode) long note / invisible note (Hidden) / mine note (Landmine) |

---

## Troubleshooting and FAQ

- **When 3-digit `#WAV001` audio is not heard in the preview player (`mBMplay` vs `uBMplay`):**
  `mBMplay.exe` only supports the standard 2-digit Base36 range (`01`–`ZZ`, up to 1,295 slots), so the editor automatically generates a 2-digit BMS for previews. To preview large charts that use 1,296 or more keysounds, connect `uBMplay.exe` or a `beatoraja` / `LR2`-family player.
- **Where settings and autosave go when installed in a write-restricted folder such as `Program Files`:**
  If the executable's folder is writable, the editor runs in portable mode and saves there; if not, it automatically redirects saving and restoring to `%LocalAppData%\iBMSC\` (`iBMSC.Settings.xml`, `AutoSave\`).
- **Whether associating file extensions (`.bms`, `.bme`, `.pms`, `.ibmsc`) requires administrator rights:**
  The association under `일반 옵션 → 파일 확장자` (General Options → File Extensions) is written to the current user's registry (`HKCU\Software\Classes`), so it works right away without administrator elevation (UAC).

---

## License and credits

- Original **iBMSC** by **Doaz** (`[4th Age]`)
- **μBMSC** patches by **zardoru** (`CSCore` + `NVorbis`, `#SCROLL`, 3-digit `#WAV`)
- Custom fork & performance/compatibility maintenance by **magjangin**
