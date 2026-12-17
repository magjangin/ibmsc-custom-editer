[한국어](README.md) · [English](README.en.md) · [日本語](README.ja.md) · [简体中文](README.zh-CN.md)

# μBMSC Custom Editor (`ibmsc-custom-editer`)

Windows 10 / 11 64비트 환경과 대용량 BMS/BME/BML/PMS 커스텀 채보 제작 워크플로에 맞춰 안정성·렌더링 성능·외부 플레이어 호환성을 강화한 **iBMSC / μBMSC (VB.NET WinForms, .NET Framework 4.8)** 커스텀 포크입니다.

---

## 주요 특징 및 커스텀 개선 사항

### 1. 편집 및 포맷 지원
- **지원 차트 포맷:** `.bms`, `.bme`, `.bml`, `.pms`, `.txt`, StepMania `.sm` 가져오기, `.ibmsc` 프로젝트 바이너리 입출력
- **확장 3자리 Base36 WAV 슬롯 (`001`–`ZZZ`):** 기존 2자리(`01`–`ZZ`, 1,295개) 한계를 넘어 최대 **46,655개** 키음 슬롯 편집 지원
- **확장 타이밍 이벤트:** `#BPMxx` / `#STOPxx` 최대 1,295개 확장 옵션 및 `#SCROLLxx` (`SC` 채널) 스크롤 변속 편집 지원
- **이중 롱노트 입력 모드:** NoteTool(`NT`) 길이 기반 편집 모드와 전통적인 `BMSE` 시작/끝 쌍(`#LNTYPE 1` / `#LNOBJ`) 편집 모드 실시간 전환
- **3분할 동기화 뷰포트:** 좌·중·우 3개 독립/잠금 스크롤 패널 및 실시간 스테레오 BGM 파형(`WAV` / `OGG`) 오버레이

### 2. 외부 프리뷰 플레이어 호환성
- **`mBMplay.exe` 표준 2자리 BMS 자동 분기:** 프리뷰 플레이어가 `mBMplay.exe`일 경우 2자리 Base36(`#WAV01`–`#WAVZZ`) 표준 규격으로 임시 BMS(`___TempBMS.bms`)를 생성하고, `uBMplay.exe` / `o2play.exe` 등 확장 플레이어는 3자리 규격으로 프리뷰를 실행합니다.
- **작업 디렉터리 보장:** 차트 폴더를 `WorkingDirectory`로 고정해 상대 경로 오디오·BGA 에셋 누락을 방지합니다.

### 3. 성능 병목 해결 및 런타임 내성 강화
- **GDI+ 비관리 핸들 누수 제거:** 프레임당 수백 개씩 생성되던 `Pen`, `SolidBrush`, `LinearGradientBrush`, `BufferedGraphics`, `Graphics` 핸들을 즉시 해제(`Using`)하고 0길이 그라디언트 `OutOfMemoryException` 방어 로직을 적용했습니다.
- **고속 파형 렌더링 (`O(Pixels + BPMs)`):** 스트리밍 청크 디코딩으로 대용량 오디오 로딩 시 OOM을 방지하고, `Decimal` 나눗셈을 `Double` FPU 연산 및 단조 증가 투포인터 스캔으로 전환했습니다.
- **대용량 차트 입출력·편집 `O(N)` 최적화:** BMS/SM 파싱(`List(Of Note)` + `StringBuilder`), 46,655 슬롯 WAV 리스트 단일 배치 갱신(`AddRange`), 이진 탐색 기반 마디 조회(`O(log M)`), 마우스 이동 실시간 시각 적분 무할당화, 다중 노트 삭제·Undo/Redo·BGM 이동 단일 패스 압축을 적용했습니다.
- **3자리 WAV 전 구간 일관성 및 다이얼로그 정합성:** 노트 클릭 미리듣기, WAV 일괄 등록·순서 이동, 라벨 일괄 변경, 찾기/치환(`Ctrl+F`), 통계(`Ctrl+T`) 다이얼로그 전반에서 `#SCROLL` 컬럼과 3자리 `#WAV001`–`#WAVZZZ`(46,655 슬롯)를 정확히 처리하며, `FileShare.ReadWrite` 공유 스트림으로 외부 BMS 플레이어 실행 중에도 잠금 충돌 없이 차트를 열 수 있습니다.
- **오디오 파일 잠금 해제 및 무음 장치 내성:** `NVorbisSource` 해제 시 하위 파일 스트림을 즉시 닫아 `.ogg` 키음 외부 편집 잠금을 해소하고, 오디오 출력 장치가 없는 환경(원격 데스크톱 등)에서도 크래시 없이 동작합니다.
- **읽기 전용 폴더·다중 모니터·UAC 무권한 내성:** `Program Files`나 읽기 전용 폴더에서 실행 시 설정·자동 저장·크래시 백업이 `%LocalAppData%\iBMSC`로 자동 폴백되며, 보조 모니터 분리 시 화면 밖 창 위치 자동 복구, 관리자 권한 없는(`HKCU\Software\Classes`) 파일 확장자 연결, 레거시 2.x/3.0~3.3 테마 자동 열 보정 및 4개 국어(`kor`, `eng`, `jpn`, `chs`) 스키마 완결성을 갖추었습니다.
- **Windows 10/11 64비트(`AnyCPU`) 호환:** `IntPtr` 기반 Win32 P/Invoke(`SendMessage`, `SHChangeNotify`) 및 최신 OS 호환성 매니페스트(`app.manifest`)를 적용했습니다.

---

## BMS 틱(Tick) 기반 타이밍 공식

편집기 내부의 모든 노트 좌표(`VPosition`)와 BGM 파형 샘플 매핑은 **4/4박자 1마디 = 192 틱(1박 = 48 틱)** 기준의 틱 공식으로 계산됩니다.

- **마디 배율 $R_m$ (`#mmm02:R`) 적용 시 마디 길이:**
  $$\text{MeasureTicks}(m) = 192 \times R_m$$
- **마디 단위 경과 시간 (초):**
  $$\Delta t_{\text{measure}} = R_m \times \frac{240}{\text{BPM}}$$
- **임의 틱 변위 $\Delta\text{tick}$ 의 경과 시간 (초):**
  $$\Delta t = \frac{\Delta\text{tick}}{192} \times \frac{240}{\text{BPM}} = \frac{\Delta\text{tick} \times 1.25}{\text{BPM}}$$
- **`#STOP` 이벤트 정지 시간 (1 STOP 단위 = 1/192 마디 = 1 틱):**
  $$\Delta t_{\text{stop}} = \frac{\text{STOP}}{192} \times \frac{240}{\text{BPM}} = \frac{\text{STOP} \times 1.25}{\text{BPM}}$$

---

## 빌드 및 실행 방법

### 요구 사항
- Windows 10 / 11
- **.NET Framework 4.8** Developer Pack
- Visual Studio 2022 이상 (또는 MSBuild 15.0+)

### MSBuild 명령줄 빌드
```powershell
# Release 빌드 (출력: iBMSC\bin\Release\μBMSC.exe)
msbuild iBMSC.sln /t:Build /p:Configuration=Release /v:minimal

# Debug 빌드 (출력: iBMSC\bin\Debug\μBMSC.exe)
msbuild iBMSC.sln /t:Build /p:Configuration=Debug /v:minimal
```

---

## 디렉터리 구조

| 경로 | 설명 |
| --- | --- |
| `iBMSC.sln` | Visual Studio 솔루션 파일 |
| `iBMSC/MainWindow.vb` | 메인 에디터 상태, 노트 정렬/페어링, 파일 메뉴 및 프리뷰 실행 |
| `iBMSC/ChartIO.vb` | `.bms`/`.bme`/`.bml`/`.pms`/`.sm`/`.ibmsc` 파서 및 직렬화 엔진 |
| `iBMSC/PanelDraw.vb` | 3분할 패널 `BufferedGraphics` 렌더링, 그리드·노트·파형 드로잉 |
| `iBMSC/PanelEvents.vb` | 마우스/키보드 입력, 노트 배치·드래그·길이 조절, 박스 선택 |
| `iBMSC/Audio.vb`, `Waveform.vb` | `CSCore` WASAPI + `NVorbis` 키음 미리듣기 및 BGM 파형 디코더 |
| `iBMSC/EditorPersistent.vb` | 설정(`iBMSC.Settings.xml`), 테마(`*.Theme.xml`), 언어팩(`*.Lang.xml`) 로더 |
| `iBMSC/TimeSelectionOps.vb` | 시간 범위 선택 기반 BPM 배속/구간 변속 및 STOP 변환 |
| `iBMSC/Data/` | 기본 다국어 언어팩(`kor`, `eng`, `jpn`, `chs`) 및 테마 프리셋 XML |
| `docs/ARCHITECTURE.md` | 틱 타이밍 모델, 내부 컬럼-BMS 채널 매핑, `.ibmsc` 바이너리 명세 및 복잡도 표 |
| `docs/AUDIT_REPORT.md` | 사이클별 전수 감사 결과, 병목 해결 및 업데이트 내성 강화 이력 |

---

## 주요 단축키

| 단축키 | 동작 |
| --- | --- |
| `F1` / `F2` / `F3` | 시간 선택 모드 / 선택 모드 / 쓰기 모드 전환 |
| `F5` / `F6` / `F7` | 처음부터 프리뷰 재생 / 현재 마디부터 재생 / 정지 |
| `F11` | 전체 화면 전환 |
| `Ctrl+Z` / `Ctrl+Y` | 실행 취소 / 다시 실행 (최대 100단계 링 버퍼) |
| `Ctrl+G` | 지정한 마디(`0`–`999`)로 즉시 스크롤 이동 |
| `Ctrl+F` / `Ctrl+T` | 노트 범위 검색·삭제·일괄 치환 / 채널별 노트 통계 확인 |
| `G` / `D` | 그리드 스냅 토글 / 수직 이동 잠금 토글 |
| `,` / `.` / `/` | 그리드 분할 2배 / 1/2배 / 사용자 지정(`/`) 분할 전환 |
| `1`–`8`, `0` | 선택 노트를 `A1`–`A8` 또는 빈 `BGM` 트랙으로 이동 |
| `Shift` / `Ctrl` / `Ctrl+Shift` | (쓰기 모드) 롱노트 / 투명 노트(Hidden) / 지뢰 노트(Landmine) |

---

## 문제 해결 및 FAQ

- **프리뷰 플레이어(`mBMplay` vs `uBMplay`)에서 3자리 `#WAV001` 음원이 안 들릴 때:**
  `mBMplay.exe`는 표준 2자리 Base36(`01`–`ZZ`, 최대 1,295개)까지만 지원하므로 에디터가 프리뷰 시 자동으로 2자리 BMS를 생성합니다. 1,296개 이상의 키음을 사용하는 대용량 차트 프리뷰에는 `uBMplay.exe` 또는 `beatoraja` / `LR2` 계열 플레이어를 연결해 주세요.
- **`Program Files` 등 쓰기 제한 폴더에 설치했을 때 설정과 자동 저장 위치:**
  실행 폴더에 쓰기 권한이 있으면 포터블 모드로 실행 폴더에 저장되며, 권한이 없으면 `%LocalAppData%\iBMSC\`(`iBMSC.Settings.xml`, `AutoSave\`)로 자동 우회 저장 및 복원됩니다.
- **파일 확장자(`.bms`, `.bme`, `.pms`, `.ibmsc`) 연결 시 관리자 권한이 필요한지:**
  `일반 옵션 → 파일 확장자` 연결은 현재 사용자 레지스트리(`HKCU\Software\Classes`)에 기록하므로 관리자 권한 승격(UAC) 없이 바로 동작합니다.

---

## 라이선스 및 크레딧

- Original **iBMSC** by **Doaz** (`[4th Age]`)
- **μBMSC** patches by **zardoru** (`CSCore` + `NVorbis`, `#SCROLL`, 3-digit `#WAV`)
- Custom fork & performance/compatibility maintenance by **magjangin**
