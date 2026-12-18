[한국어](ARCHITECTURE.md) · [English](../docs-en/ARCHITECTURE.md) · [日本語](../docs-ja/ARCHITECTURE.md) · [简体中文](../docs-zh-CN/ARCHITECTURE.md)

# μBMSC Custom Editor — 아키텍처 및 포맷 명세 (`ARCHITECTURE.md`)

## 1. 시간·좌표 모델 (Tick-Based Timing Model)

μBMSC는 부동소수점 시간 오차를 피하기 위해 모든 편집 연산을 **틱(`VPosition`)** 좌표계 위에서 수행합니다.

- **기본 해상도:** 4/4박자(`Ratio = 1.0`) 1마디 = `192` 틱, 1박(4분음표) = `48` 틱
- **변박 마디 (`#mmm02:R`):** 마디 $m \in [0, 999]$의 배율이 $R_m$일 때,
  $$\text{MeasureLength}[m] = 192 \times R_m, \quad \text{MeasureBottom}[m] = \sum_{k=0}^{m-1} \text{MeasureLength}[k]$$
- **틱 → 마디 역변환 (`MeasureAtDisplacement`):** `MeasureBottom[1..999]` 배열에 대한 상한 이진 탐색(`O(log M)`, 최대 10회 비교)으로 임의의 `VPosition`이 속한 마디 인덱스를 결정합니다.
- **틱 → 초(Seconds) 적분 (`GetTimeFromVPosition`):**
  정렬된 `Notes[1..N]`을 `[0, VPosition)` 구간에 대해 단일 패스(`O(N)`, 할당 0회)로 순회하며 구간별 활성 BPM과 `#STOP` 정지 틱을 적분합니다.
  $$\Delta t_{\text{run}} = \frac{\Delta\text{tick}}{192} \times \frac{240}{\text{BPM}} = \frac{\Delta\text{tick} \times 1.25}{\text{BPM}}, \qquad \Delta t_{\text{stop}} = \frac{\text{STOP}}{192} \times \frac{240}{\text{BPM}} = \frac{\text{STOP} \times 1.25}{\text{BPM}}$$
  동일 `VPosition`에 `#BPM` 변경과 `#STOP` 이벤트가 동시에 배치된 경우, BMS 표준에 따라 `#BPM` 변경을 먼저 반영한 뒤 새 BPM 기준으로 `#STOP` 지속 시간을 계산합니다.

---

## 2. 내부 컬럼 인덱스 및 BMS 채널 매핑 (`EditorColumns.vb`)

| 내부 인덱스 상수 | 값 | 컬럼명 | BMS 기본 채널 | LongNote 채널 | Hidden 채널 | Landmine 채널 |
| --- | --- | --- | --- | --- | --- | --- |
| `niMeasure` | `0` | `Measure` | `#mmm02` (배율) | - | - | - |
| `niSCROLL` | `1` | `SCROLL` | `SC` (`#SCROLLxx`) | - | - | - |
| `niBPM` | `2` | `BPM` | `03` (정수 Hex) / `08` (`#BPMxx`) | - | - | - |
| `niSTOP` | `3` | `STOP` | `09` (`#STOPxx`) | - | - | - |
| `niA1`–`niA8` | `5`–`12` | 1P 스크래치 + 7키 | `16, 11..15, 18, 19` | `56, 51..55, 58, 59` | `36, 31..35, 38, 39` | `D6, D1..D5, D8, D9` |
| `niD1`–`niD8` | `14`–`21` | 2P 7키 + 스크래치 | `21..25, 28, 29, 26` | `61..65, 68, 69, 66` | `41..45, 48, 49, 46` | `E1..E5, E8, E9, E6` |
| `niBGA` / `niLAYER` / `niPOOR` | `23` / `24` / `25` | 연출 트랙 | `04` / `07` / `06` | - | - | - |
| `niB` 이상 | `27+` | `B1`, `B2`, ... | `01` (다중 라인) | - | - | - |

> **설계 주의사항:** `niSCROLL = 1`이 추가되면서 `niBPM` 이후 모든 컬럼 인덱스가 기존 iBMSC 3.0 대비 `+1` 이동했습니다. 검색/치환(`diagFind`) 및 통계(`dgStatistics`) 다이얼로그도 이 테이블과 1:1로 동기화되어 있습니다.

---

## 3. 핵심 파이프라인 시간 복잡도 비교

| 파이프라인 | 기존 복잡도 | 개선 후 복잡도 | 핵심 기법 |
| --- | --- | --- | --- |
| `OpenBMS` / `OpenSM` 노트 적재 | `O(N^2)` | **`O(N)`** | `List(Of Note)` 용량 확장 버퍼링 + `StringBuilder` |
| `LWAV` (46,655 슬롯) / `LBeat` (1,000 마디) 갱신 | 46,655회 개별 Win32 메시지 | **단일 배치(`AddRange`)** | `BeginUpdate()` / `AddRange(Object())` / `EndUpdate()` |
| `SaveBMS` 마디 구간 탐색 (`GetMeasureLimits`) | `O(M * N)` | **`O(M log N)`** | 정렬된 `Notes`에 대한 이진 탐색 |
| `SaveBMS` 채널별 트랙 생성 (`GenerateKeyTracks`) | `O(72 * K)` + 문자열 재할당 | **`O(K)`** | 마디 내 노트 단일 패스 채널 버킷팅(`Dictionary`) + `StringBuilder` |
| `MeasureAtDisplacement` | `O(M)` (`999`회 선형 스캔) | **`O(log M)`** (`<= 10`회) | `MeasureBottom` 상한 이진 탐색 |
| `GetTimeFromVPosition` (마우스 이동마다 호출) | LINQ 다중 할당 + `ElementAt` `O(B^2)` | **`O(N)` 무할당 조기 종료** | `[0, vpos)` 단일 루프 적분 |
| `RemoveNotes` / `fdrDelete` / `PerformCommand` | `O(N^2 * K)` (`ReDim Preserve` 반복) | **`O(N)` 단일 압축** | In-place write 포인터 압축 및 연속 Undo/Redo 배치 처리 |
| `MoveToBGM` | `O(M * BGMCols * N)` | **`O(M * N)` 조기 종료** | `HashSet(Of Integer)` 점유 트랙 수집 |
| `DrawWaveform` | `O(Pixels * BPMs)` (`Decimal`) | **`O(Pixels + BPMs)` (`Double`)** | 단조 증가 투포인터 스캔 |

---

## 4. `.ibmsc` 프로젝트 바이너리 포맷 요약

- **매직 헤더 (8 바이트):** `"iBMSC"` (`0x534D4269`, `0x43`) + `Major(1B)` + `Minor(1B)` + `Build(1B)`
- **청크 블록 구조 (`Int32` FourCC):**
  - `Pref` (`0x66657250`): 비트마스크 편집 옵션 + 그리드 분할/배율
  - `Head` (`0x64616548`): 메타데이터 문자열(UTF-16LE), 기준 BPM(`Int64`, $\times 10000$), 플레이어/랭크/난이도/LNOBJ
  - `WAV\0` (`0x00564157`): WAV 옵션 플래그 + `(UInt16 Index, String Path)` 목록
  - `Beat` (`0x74616542`): 박자 변경 모드 + `192.0`이 아닌 변박 마디 목록
  - `Expn` (`0x6E707845`): `#RANDOM` / `#IF` 등 확장 BMS 스크립트 원문
  - `Note` (`0x65746F4E`): 노트 개수(`Int32`) + 노트당 31바이트 레코드(`Double VPos`, `Int32 Col`, `Int64 Val`, `Bool LN`, `Double Len`, `Bool Hid`, `Bool Mine`)
  - `Undo` (`0x6F646E55`): 100슬롯 Undo/Redo 연결 리스트 명령 직렬화 스트림

---

## 5. 환경설정·권한·OS 업데이트 내성 아키텍처

1. **쓰기 제한 디렉터리 자동 폴백 (`Utilities.vb`, `EditorPersistent.vb`, `MainWindow.vb`, `ApplicationEvents.vb`):**
   - 포터블 폴더에 쓰기 권한이 있으면 기존처럼 실행 파일 폴더(`My.Application.Info.DirectoryPath`)를 우선 사용합니다.
   - `Program Files` 또는 읽기 전용 볼륨에서 실행되어 쓰기가 불가능할 경우 자동으로 `%LocalAppData%\iBMSC\` 하위(`iBMSC.Settings.xml`, `AutoSave\AutoSave_*.IBMSC`, `Temp\___TempBMS.bms`)로 폴백하며, 시작 시 실행 폴더와 `%LocalAppData%\iBMSC` 양쪽을 모두 검사해 설정과 자동 저장본을 유실 없이 복원합니다.
2. **비관리자(`asInvoker`) 파일 확장자 연결 (`Option Windows/OpGeneral.vb`):**
   - 관리자 권한을 요구하는 `HKEY_CLASSES_ROOT` 대신 `HKEY_CURRENT_USER\Software\Classes` 및 `Explorer\FileExts\<ext>\OpenWithProgids`에 ProgID(`iBMSC.BMS`, `iBMSC.BME`, `iBMSC.BML`, `iBMSC.PMS`, `iBMSC.iBMSC`)를 등록하고 `SHChangeNotify(SHCNE_ASSOCCHANGED)`로 탐색기 아이콘 캐시를 즉시 갱신합니다.
3. **다중 모니터 및 레거시 테마 호환 (`EditorPersistent.vb`):**
   - `EnsureWindowVisibleOnScreens`가 `Screen.AllScreens`의 `WorkingArea`와 복원 창 영역의 교집합(`>= 64x32`)을 확인하여 모니터 구성 변경 후에도 창이 화면 밖에 갇히지 않도록 보장합니다.
   - iBMSC 2.x `.th` 테마(27열) 및 3.0~3.3 `.Theme.xml`(27열) 로드 시 `niSCROLL = 1` 삽입으로 인한 열 인덱스 변화를 자동 보정하여 모든 컬럼 색상과 폭이 어긋나지 않습니다.

