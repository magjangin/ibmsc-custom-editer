[한국어](AUDIT_REPORT.md) · [English](../docs-en/AUDIT_REPORT.md) · [日本語](../docs-ja/AUDIT_REPORT.md) · [简体中文](../docs-zh-CN/AUDIT_REPORT.md)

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

---

## Round 3 — 환경설정·XML 파서·UAC/읽기 전용 내성·구버전 테마 마이그레이션·다국어 완결

### 1. 감사 대상 범위
- `XMLUtil.vb`, `EditorPersistent.vb`, `ApplicationEvents.vb`, `MainWindow.vb`, `PanelEvents.vb`, `Utilities.vb`, `Option Windows/OpGeneral.vb`, `Option Windows/OpVisual.vb`, `Option Windows/OpPlayer.vb`, `Data/*.Lang.xml`(및 `misc/Data/*.Lang.xml`), `.gitignore`, 문서 전체(`README.md`, `AGENTS.md`, `CLAUDE.md`, `docs/*`).

### 2. 발견된 핵심 문제 및 해결 내역

| 구분 | 파일 | 발견된 문제 (원인) | 적용된 해결책 |
| --- | --- | --- | --- |
| **언어팩 로드 무한 루프 위험** | `EditorPersistent.vb` | `LoadLocale`의 `<Font>` 및 `<MonoFont>` 순회에서 `If xChildNode.LocalName <> "Family" Then Continue Do`가 `xChildNode = xChildNode.PreviousSibling`보다 앞에 있어, XML 주석(`<!-- -->`)이나 다른 자식 노드가 하나라도 있으면 기동 시 영구 무한 루프 프리징 발생 | `PreviousSibling` 전진을 `Continue Do` 이전에 수행하도록 수정하고 폰트 스타일 생성 실패 시 단계별 폴백(`Regular` → `Bold` → 기본 폰트) 적용 |
| **XML/설정 역직렬화 취약점** | `XMLUtil.vb`, `EditorPersistent.vb` | `CBool`/`CInt`/`CLng`/`CDec`/`Double.Parse` 직접 호출 및 `NumericUpDown.Value` 직접 대입으로 손상되거나 로케일 소수점(`,`)이 섞인 XML 로드 시 `FormatException` / `ArgumentOutOfRangeException` 크래시; XML 주석 존재 시 `XmlElement` 직접 캐스팅 예외; `FileStream` 미해제 | `CultureInfo.InvariantCulture` 기반 `TryParse`(쉼표 소수점 폴백 포함) 전환, 모든 `NumericUpDown` 복원에 `SetValClamped` 적용, `TryCast(node, XmlElement)` 가드 및 `Using` 스트림 관리 적용 |
| **다중 모니터 & 창 좌표 내성** | `EditorPersistent.vb` | 보조 모니터 분리 후 실행 시 이전 모니터 좌표로 창이 복원되어 화면 밖(Off-screen)에 갇힘 | `EnsureWindowVisibleOnScreens`로 `Screen.AllScreens` 교차 영역(`>= 64x32`)을 검사하고, 화면 밖일 경우 주 모니터 작업 영역 중앙으로 자동 재배치 |
| **레거시 테마 `SCROLL` 밀림 버그** | `EditorPersistent.vb`, `OpVisual.vb` | iBMSC 2.x `.th` 테마(`LoadThemeComptability`, 27열) 및 3.0~3.3 XML 테마 로드 시 `niSCROLL = 1` 삽입이 반영되지 않아 모든 열 폭·제목·색상이 1칸씩 밀리고 `"VKMOUSEOVERE "` 후행 공백 오타로 길이 조절 테두리 색상이 무시됨 | 2.x `.th` 및 `< 3.4`(27열) XML 감지 시 `Index >= 1` 열을 `+1` 자동 매핑(`SCROLL`은 `BPM` 스타일 계승), `"VKMOUSEOVERE"` 오타 및 빈 줄 파싱 예외 수정, `OpVisual` 열 너비 `SetValClamped` 및 모달 다이얼로그 `Using` 해제 적용 |
| **읽기 전용 폴더 & UAC 내성** | `Utilities.vb`, `ApplicationEvents.vb`, `MainWindow.vb`, `EditorPersistent.vb`, `OpGeneral.vb` | `Program Files` 등 쓰기 제한 폴더에서 설정 저장·자동 저장·크래시 백업·커서 임시 파일(CWD 생성)·기본 테마 초기화(`____TempFile.Theme.xml` 디스크 기록)가 `UnauthorizedAccessException`으로 실패; 파일 연결(`Associate`)이 관리자 전용 `HKCR`에 직접 기록하여 일반 권한(`asInvoker`)에서 항상 실패 | `%LocalAppData%\iBMSC`(`AutoSave`, `Temp`, `iBMSC.Settings.xml`) 쓰기 가능 경로 자동 폴백 및 시작 시 양쪽 경로 복구 스캔, `Path.GetTempPath()` + `Guid` 기반 임시 커서 생성, `TBThemeDef_Click` 인메모리 XML 로드, `HKCU\Software\Classes` 기반 비관리자 파일 확장자 연결로 전환 |
| **`Ctrl+G` 마디 이동 미동작 & 쓰기 모드 이중 렌더링** | `MainWindow.vb`, `PanelEvents.vb` | `mnGotoMeasure_Click`(`Ctrl+G`)이 `PanelVScroll` 배열만 바꾸고 `VScrollBar.Value`/`Minimum` 및 패널 다시 그리기를 수행하지 않아 화면이 이동하지 않음; 쓰기 모드 마우스 이동 시 `PMainInMouseMove` 한 번에 `RefreshPanelAll()`이 2회 중복 호출됨; 대문자 확장자(`.BMS`, `.WAV`) 드래그 앤 드롭 누락 | `Ctrl+G` 실행 시 스크롤바 `Minimum` 동적 확장 + 활성 `VScrollBar.Value` 동기화 + 즉시 리프레시 적용; 쓰기 모드 마우스 이동 리프레시를 단일 호출로 병합; 드래그 앤 드롭 확장자 소문자 정규화 및 종료 시 잠긴 임시 파일 삭제 예외 무시 |
| **4개 국어 언어팩 정합성 & 인코딩** | `Data/*.Lang.xml`, `misc/Data/*.Lang.xml` | `eng.Lang.xml`의 `<PromptEnterSTOP>` 중복 오타로 `PromptEnterSCROLL` 누락; `kor.Lang.xml`의 `파일 (F)` 단축키 오프셋 오류(`amp="6"`), `보기`/`변환` 오역, `SCROLL`·`GotoMeasure`·`PromptEnterMeasure` 번역 누락 및 레거시 `euc-kr` 인코딩; `jpn`/`chs` 일부 신규 키 누락 | `kor.Lang.xml` UTF-8 전환 및 누락 키·메뉴 오역 완전 보완, `eng`/`jpn`/`chs` 누락 키 및 오타 수정, `iBMSC/Data` ↔ `misc/Data` 24개 XML 전체 파서 검증 및 SHA-256 100% 일치 달성 |

---

## 3차에 걸친 전수 감사 최종 요약

- **감사 완료 범위:** VB.NET 소스 31개 + 디자이너/리소스 + 매니페스트/솔루션 설정 + 다국어/테마 XML 24개 전수 점검 완료
- **빌드 무결성:** `MSBuild` `Debug` 및 `Release` 재빌드 **오류 0건, 경고 0건**
- **호환성 보장:** `.ibmsc` 바이너리 포맷(노트 31바이트 레코드 및 Undo 스트림) 100% 하위/상위 호환 유지, 표준 2자리 BMS(`mBMplay.exe`) 및 확장 3자리 BMS(`001`–`ZZZ`, `46,655` 슬롯) 동시 지원


