[한국어](../docs/ARCHITECTURE.md) · [English](ARCHITECTURE.md) · [日本語](../docs-ja/ARCHITECTURE.md) · [简体中文](../docs-zh-CN/ARCHITECTURE.md)

> This is a translation of the Korean document.

# μBMSC Custom Editor — Architecture & Format Specification (`ARCHITECTURE.md`)

## 1. Tick-Based Timing Model

To avoid floating-point time drift, μBMSC performs all editing operations on a **tick (`VPosition`)** coordinate system.

- **Base Resolution:** One 4/4 measure (`Ratio = 1.0`) = `192` ticks, 1 beat (quarter note) = `48` ticks
- **Time-Signature-Scaled Measure (`#mmm02:R`):** When measure $m \in [0, 999]$ has ratio $R_m$,
  $$\text{MeasureLength}[m] = 192 \times R_m, \quad \text{MeasureBottom}[m] = \sum_{k=0}^{m-1} \text{MeasureLength}[k]$$
- **Tick → Measure Reverse Lookup (`MeasureAtDisplacement`):** Determines which measure index an arbitrary `VPosition` belongs to via an upper-bound binary search (`O(log M)`, at most 10 comparisons) on `MeasureBottom[1..999]`.
- **Tick → Seconds Integration (`GetTimeFromVPosition`):**
  Iterates over sorted `Notes[1..N]` across `[0, VPosition)` in a single pass (`O(N)`, zero allocations), integrating active BPM per segment and `#STOP` stop ticks.
  $$\Delta t_{\text{run}} = \frac{\Delta\text{tick}}{192} \times \frac{240}{\text{BPM}} = \frac{\Delta\text{tick} \times 1.25}{\text{BPM}}, \qquad \Delta t_{\text{stop}} = \frac{\text{STOP}}{192} \times \frac{240}{\text{BPM}} = \frac{\text{STOP} \times 1.25}{\text{BPM}}$$
  When a `#BPM` change and a `#STOP` event are placed at the same `VPosition`, following the BMS standard, the `#BPM` change is applied first and the `#STOP` duration is calculated using the new BPM.

---

## 2. Internal Column Indices & BMS Channel Mapping (`EditorColumns.vb`)

| Internal Index Constant | Value | Column Name | Default BMS Channel | LongNote Channel | Hidden Channel | Landmine Channel |
| --- | --- | --- | --- | --- | --- | --- |
| `niMeasure` | `0` | `Measure` | `#mmm02` (ratio) | - | - | - |
| `niSCROLL` | `1` | `SCROLL` | `SC` (`#SCROLLxx`) | - | - | - |
| `niBPM` | `2` | `BPM` | `03` (integer Hex) / `08` (`#BPMxx`) | - | - | - |
| `niSTOP` | `3` | `STOP` | `09` (`#STOPxx`) | - | - | - |
| `niA1`–`niA8` | `5`–`12` | 1P Scratch + 7 Keys | `16, 11..15, 18, 19` | `56, 51..55, 58, 59` | `36, 31..35, 38, 39` | `D6, D1..D5, D8, D9` |
| `niD1`–`niD8` | `14`–`21` | 2P 7 Keys + Scratch | `21..25, 28, 29, 26` | `61..65, 68, 69, 66` | `41..45, 48, 49, 46` | `E1..E5, E8, E9, E6` |
| `niBGA` / `niLAYER` / `niPOOR` | `23` / `24` / `25` | Visual Tracks | `04` / `07` / `06` | - | - | - |
| `niB` and above | `27+` | `B1`, `B2`, ... | `01` (multi-lane) | - | - | - |

> **Design Note:** With the addition of `niSCROLL = 1`, all column indices from `niBPM` onward shifted by `+1` compared to legacy iBMSC 3.0. The Find/Replace (`diagFind`) and Statistics (`dgStatistics`) dialogs are synchronized 1:1 with this table.

---

## 3. Core Pipeline Time Complexity Comparison

| Pipeline | Legacy Complexity | Improved Complexity | Key Technique |
| --- | --- | --- | --- |
| `OpenBMS` / `OpenSM` note loading | `O(N^2)` | **`O(N)`** | `List(Of Note)` capacity-growing buffer + `StringBuilder` |
| `LWAV` (46,655 slots) / `LBeat` (1,000 measures) update | 46,655 individual Win32 messages | **Single batch (`AddRange`)** | `BeginUpdate()` / `AddRange(Object())` / `EndUpdate()` |
| `SaveBMS` measure-range search (`GetMeasureLimits`) | `O(M * N)` | **`O(M log N)`** | Binary search over sorted `Notes` |
| `SaveBMS` per-channel track generation (`GenerateKeyTracks`) | `O(72 * K)` + string reallocations | **`O(K)`** | Single-pass per-measure channel bucketing (`Dictionary`) + `StringBuilder` |
| `MeasureAtDisplacement` | `O(M)` (`999` linear scans) | **`O(log M)`** (`<= 10` steps) | Upper-bound binary search on `MeasureBottom` |
| `GetTimeFromVPosition` (called on every mouse move) | Multi-alloc LINQ + `ElementAt` `O(B^2)` | **`O(N)` zero-alloc early exit** | `[0, vpos)` single-loop integration |
| `RemoveNotes` / `fdrDelete` / `PerformCommand` | `O(N^2 * K)` (repeated `ReDim Preserve`) | **`O(N)` single compaction** | In-place write-pointer compaction & batched consecutive Undo/Redo |
| `MoveToBGM` | `O(M * BGMCols * N)` | **`O(M * N)` early exit** | `HashSet(Of Integer)` occupied-track collection |
| `DrawWaveform` | `O(Pixels * BPMs)` (`Decimal`) | **`O(Pixels + BPMs)` (`Double`)** | Monotonically increasing two-pointer scan |

---

## 4. `.ibmsc` Project Binary Format Summary

- **Magic Header (8 bytes):** `"iBMSC"` (`0x534D4269`, `0x43`) + `Major(1B)` + `Minor(1B)` + `Build(1B)`
- **Chunk Block Structure (`Int32` FourCC):**
  - `Pref` (`0x66657250`): Bitmask editing options + grid division/multiplier
  - `Head` (`0x64616548`): Metadata strings (UTF-16LE), base BPM (`Int64`, $\times 10000$), Player/Rank/Difficulty/LNOBJ
  - `WAV\0` (`0x00564157`): WAV option flags + `(UInt16 Index, String Path)` list
  - `Beat` (`0x74616542`): Beat change mode + list of non-`192.0` scaled measures
  - `Expn` (`0x6E707845`): Raw extended BMS script text (`#RANDOM`, `#IF`, etc.)
  - `Note` (`0x65746F4E`): Note count (`Int32`) + 31-byte record per note (`Double VPos`, `Int32 Col`, `Int64 Val`, `Bool LN`, `Double Len`, `Bool Hid`, `Bool Mine`)
  - `Undo` (`0x6F646E55`): 100-slot Undo/Redo linked-list command serialization stream

---

## 5. Configuration, Permissions & OS-Update-Resilient Architecture

1. **Read-Only Directory Auto-Fallback (`Utilities.vb`, `EditorPersistent.vb`, `MainWindow.vb`, `ApplicationEvents.vb`):**
   - If the portable folder is writable, the executable directory (`My.Application.Info.DirectoryPath`) is used first as before.
   - When launched from `Program Files` or a read-only volume where writing fails, it automatically falls back to `%LocalAppData%\iBMSC\` (`iBMSC.Settings.xml`, `AutoSave\AutoSave_*.IBMSC`, `Temp\___TempBMS.bms`), and at startup checks both the executable folder and `%LocalAppData%\iBMSC` so settings and autosaves are restored without loss.
2. **Non-Admin (`asInvoker`) File Extension Association (`Option Windows/OpGeneral.vb`):**
   - Instead of `HKEY_CLASSES_ROOT` (which requires administrator privileges), registers ProgIDs (`iBMSC.BMS`, `iBMSC.BME`, `iBMSC.BML`, `iBMSC.PMS`, `iBMSC.iBMSC`) under `HKEY_CURRENT_USER\Software\Classes` and `Explorer\FileExts\<ext>\OpenWithProgids`, and refreshes the Explorer icon cache immediately via `SHChangeNotify(SHCNE_ASSOCCHANGED)`.
3. **Multi-Monitor & Legacy Theme Compatibility (`EditorPersistent.vb`):**
   - `EnsureWindowVisibleOnScreens` checks the intersection (`>= 64x32`) between restored window bounds and `WorkingArea` across `Screen.AllScreens`, ensuring windows never get stranded off-screen after monitor layout changes.
   - When loading iBMSC 2.x `.th` themes (27 columns) or 3.0–3.3 `.Theme.xml` (27 columns), automatically shifts column indices caused by inserting `niSCROLL = 1` so all column colors and widths align properly.
