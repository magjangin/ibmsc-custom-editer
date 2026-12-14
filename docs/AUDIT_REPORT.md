# 전수 감사 및 개선 리포트 (`AUDIT_REPORT.md`)

본 문서는 `ibmsc-custom-editer` 저장소의 전체 파일 전수 감사, 병목 해결, 업데이트 내성 강화 이력을 사이클별로 기록합니다.

---

## Round 1 — 렌더링·GDI+ 핸들 누수·오디오 잠금·64비트 Win10/11 내성 강화

### 1. 감사 대상 범위
- 전체 소스 파일 31개(`.vb`), 프로젝트/매니페스트/설정 6개(`.sln`, `.vbproj`, `app.config`, `packages.config`, `app.manifest`, `Application.myapp`), 리소스(`.resx`), 테마·언어 XML 24개(`iBMSC/Data/`, `misc/Data/`).

### 2. 발견된 핵심 문제 및 해결 내역

| 구분 | 파일 | 발견된 문제 (원인) | 적용된 해결책 |
| --- | --- | --- | --- |
| **GDI+ 병목/누수** | `PanelDraw.vb` | 프레임마다 가시 노트 수만큼 `Pen`, `SolidBrush`, `LinearGradientBrush`를 해제 없이 생성하여 초당 수만 개의 비관리 GDI 핸들 누수 및 GC 스톨 유발; 마디별 `SolidBrush`·마우스 라인 `Pen` 반복 할당 | 모든 GDI+ 객체를 `Using` 스코프로 즉시 해제, 마디 번호 브러시 루프 외부 단일화, `Pens.White` 정적 펜 재사용, 동일 좌표 `LinearGradientBrush` `OutOfMemoryException` 방어(`EnsureDistinctGradientEnd`) 추가 |
| **라벨 변환 병목** | `PanelDraw.vb` | `DrawNote`/`DrawNoteNT`에서 매 프레임 `C10to36` 직후 `C36to10` 역변환을 2회씩 중복 호출 및 `hWAV` 경계 미검증 | `ResolveNoteLabel` 헬퍼로 정수 인덱스(`Value \ 10000`) 직접 조회 및 `1..UBound(hWAV)` 경계 방어 |
| **파형 드로잉 병목** | `PanelDraw.vb` | `DrawWaveform`에서 매 프레임 `ReDim Preserve`로 BPM 배열을 재할당하고, 수천 픽셀마다 `Decimal`(128비트 소프트웨어 나눗셈) + `O(Pixels * BPMs)` 중첩 루프 수행 | 사전 카운트 단일 할당 + `Double` FPU 연산 + `xI3` 단조 증가 성질을 이용한 `O(Pixels + BPMs)` 투포인터 스캔으로 전환 |
| **리소스 수명주기** | `VisualSettings.vb`, `MainWindow.vb` | `visualSettings` 내 21개 `Pen`/`SolidBrush`/`Font`가 종료 시 해제되지 않음 | `IDisposable` 구현 및 `FormClosed` 시 `vo.Dispose()` 호출 |
| **다이얼로그 GDI+ 누수** | `Dialogs/ColorPicker.vb`, `SCompareMethod.vb` | `CreateGraphics()` 미해제, 0크기 영역 `Allocate` 예외 가능성, `0..255` 루프 내 브러시 수백 개 미해제 | `Using` 기반 `Graphics`/`BufferedGraphics`/브러시 해제 및 빈 영역 가드 추가 |
| **파일 잠금 & 장치 내성** | `Audio.vb`, `Waveform.vb` | `NVorbisSource.Dispose()`에서 `VorbisReader` 해제가 주석 처리되어 `.ogg` 미리듣기 후 파일 핸들이 잠김; 오디오 출력 장치가 없는 환경에서 `New WasapiOut()` 예외로 앱 실행 불가 | `VorbisReader(stream, True)` 및 `Dispose()` 정상 구현으로 `.ogg` 파일 잠금 완전 해소; WASAPI 초기화/재생 예외 격리 및 대소문자 무시 `.wav`↔`.ogg` 폴백 적용; 파형 로드 실패 시 예외 팝업 대신 안전한 경고 처리 |
| **64비트 & Win10/11 내성** | `app.manifest`, `AboutBox1.vb`, `MainWindow.vb`, `OpGeneral.vb` | `Release|AnyCPU` 64비트 실행 시 `Me.Handle.ToInt32` 오버플로 위험, `app.manifest`에 Windows 10/11 호환성 GUID 누락, `BC40004` 컴파일 경고(`hSCROLL`) | Win32 P/Invoke(`SendMessage`, `SHChangeNotify`) `IntPtr` 전환, Windows Vista~11 `<supportedOS>` 선언 활성화, `Shadows Dim hSCROLL` 적용으로 경고 0건 달성 |

---

## Round 2 — 차트 입출력·편집 연산 알고리즘 병목 해결 및 3자리 WAV·다이얼로그 정합성 강화

### 1. 감사 대상 범위
- `ChartIO.vb`, `MainWindow.vb`, `PanelEvents.vb`, `EditorUndoRedo.vb`, `EditorColumns.vb`, `EditorRecent.vb`, `BMS.vb`, `Utilities.vb`, `MyO2.vb`, `TimeSelectionOps.vb`, `Dialogs/diagFind.*`, `Dialogs/dgStatistics.*`.

### 2. 발견된 핵심 문제 및 해결 내역

| 구분 | 파일 | 발견된 문제 (원인) | 적용된 해결책 |
| --- | --- | --- | --- |
| **저장 시 크래시 버그** | `ChartIO.vb` | `GenerateKeyTracks`에서 마디 경계 인접 노트를 `xprevNotes`로 이월할 때 `BMSChannelList(CurrentBMSChannel)`로 문자열 채널(`"SC"`, `"D1"`, `"11"`)을 정수 인덱스로 잘못 캐스팅해 크래시 또는 엉뚱한 채널 매핑 발생; 지뢰(`Landmine`) 속성 누락 | `CurrentBMSChannel` 직접 참조로 수정하고 `.Landmine = IsChannelLandmine(CurrentBMSChannel)` 및 다음 마디 `MeasureBottom` 이월 좌표 보정 |
| **차트 로딩 `O(N^2)` 병목** | `ChartIO.vb` | `OpenBMS`/`OpenSM`에서 노트마다 `ReDim Preserve Notes(Notes.Length)` 호출(대용량 채보에서 수만 회 배열 전체 복사), 확장 필드 문자열 `+=` 누적, `#IF`/`#SWITCH` 2차 패스 중복 파싱 | `List(Of Note)` 버퍼링(`O(N)`), `StringBuilder` 도입, 2차 패스 조건문 스택 동기화 및 헤더/배열 인덱스 경계 방어 |
| **46,655 슬롯 UI 병목** | `ChartIO.vb`, `MainWindow.vb` | `LWAV.Items.Add` 46,655회 및 `LBeat.Items.Add` 1,000회 개별 호출로 파일 열기/새 파일 생성 시 UI 블로킹 발생 | `PopulateWavList` 헬퍼(`BeginUpdate` + `AddRange` + `EndUpdate`)로 통합해 단일 배치 삽입으로 가속 |
| **차트 저장 병목** | `ChartIO.vb`, `EditorColumns.vb`, `BMS.vb` | `GetMeasureLimits` 선형 스캔(`O(M*N)`), 마디마다 72개 채널 × 노트 반복 스캔, `GetBMSChannelBy`의 런타임 `Convert.ToInt32("50", 16)` 파싱, `IsChannelLandmine`의 반복 `C36to10` 호출 | `GetMeasureLimits` 이진 탐색(`O(log N)`), 마디 내 노트 단일 패스 채널 버킷팅(`Dictionary`), 컴파일 타임 16진/Base36 상수화, `StringBuilder` 직렬화 적용 |
| **실시간 시간 계산 버그 & 병목** | `MainWindow.vb` | 마우스 이동 시마다 호출되는 `GetTimeFromVPosition`이 전체 노트에 LINQ `GroupBy`+`ToDictionary`+`ElementAt`을 수행하고, 커서 이후의 미래 BPM 변속까지 잘못 합산하여 음수 구간 오차 발생; 노트 호버 시 `TempVPosition` 시간 표시 | 할당 없는 `[0, vpos)` 단일 패스 적분(`deltaTicks * 1.25 / BPM`)으로 교체해 미래 BPM 오염 버그와 GC 할당을 동시 해결; 호버 시 `Notes(xI1).VPosition` 시각 표시 |
| **편집/삭제/Undo `O(N^2)` 병목** | `MainWindow.vb`, `EditorUndoRedo.vb`, `PanelEvents.vb`, `MyO2.vb`, `TimeSelectionOps.vb` | `RemoveNotes`, `fdrDelete`, `PerformCommand`(`opAddNote`/`opRemoveNote`), `ConvertBMSE2NT`, `ConvertNT2BMSE`에서 노트 1개마다 배열 시프트 및 `ReDim Preserve` 반복; `MoveToBGM`에서 충돌 시 `xI0 = 1` 리셋(`Notes(1)` 누락 버그 + 다중 루프 병목) | 모든 다중 삭제·변환을 `O(N)` 단일 패스 In-place 압축으로 전환, 연속 `opAddNote`/`opRemoveNote` 배치 처리, `MoveToBGM`에 `HashSet(Of Integer)` 점유 컬럼 탐색 도입 |
| **`niSCROLL` 추가 후 UI 인덱스 밀림 버그** | `diagFind.*`, `dgStatistics.*` | `niSCROLL = 1` 도입 후 `diagFind`(`Ctrl+F`)의 모든 컬럼 `Tag`가 1칸씩 밀려 `A2` 체크 시 `A1`이 선택되고 `SCROLL` 누락; `dgStatistics`(`Ctrl+T`) 행이 1칸씩 밀려 `BPM` 행에 `SCROLL` 개수가 출력되고 `Total` 행 누락 및 헤더 열 중복 배치 | `diagFind` 전 체크박스 `Tag`를 `EditorColumns.vb` 상수와 일치시키고 `SCROLL` 버튼 추가; `dgStatistics`를 8행 테이블(`SCROLL`~`Total`)로 확장하고 헤더 열(`Hidden`/`Errors`/`Total`) 정렬 수정 |
| **3자리 WAV(`001`–`ZZZ`) 일관성 & 동시 파일 접근** | `PanelEvents.vb`, `MainWindow.vb`, `diagFind.*`, `Utilities.vb` | 클릭 미리듣기(`PanelPreviewNoteIndex`), WAV 추가/이동(`AddToPOWAV`/`BWAVUp`/`BWAVDown`), 라벨 변경(`POBModify`), 찾기(`diagFind`)가 2자리(`1295`)에 고정되어 3자리 WAV 오작동; 외부 플레이어 실행 중 파일 열기 시 잠금 충돌 가능 | 전 구간 `MaxWavIndex`(`46655`, `ZZZ`) 확장, `IsLabelMatch` 숫자 컬럼 경계 방어, `FileShare.ReadWrite`(`ReadTextShared`/`OpeniBMSC`) 적용, `isFontInstalled` 캐싱 및 `IsBase36` 무할당 루프화 |

