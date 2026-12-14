# ibmsc-custom-editer — 프로젝트 인수인계 문서 (AGENTS.md)

> 최종 갱신: 2026-12-14 (1~3차 전수 감사, 알고리즘 병목 `O(N)` 최적화, 3자리 WAV·다이얼로그 정합성, UAC/읽기 전용/다중 모니터 내성 강화 완료)

## 1. 대상 환경 및 버전 고정

- **분류:** 독립 데스크톱 애플리케이션 (BMS/BME/BML/PMS 리듬게임 차트 에디터, 게임 모드 아님)
- **어셈블리 / 버전:** `μBMSC.exe` (`AssemblyVersion 3.2.1.0`, 설정 XML 스키마 `3.4.0`)
- **타깃 프레임워크:** `.NET Framework 4.8` (`WinForms`, VB.NET)
- **외부 의존성 (`packages/`):**
  - `CSCore 1.2.1.1` (`WASAPI` 오디오 출력 및 WAV/MP3 디코딩)
  - `NVorbis 0.8.5.0` (`.ogg` Ogg Vorbis 스트림 디코딩)

## 2. 런타임 백엔드 및 아키텍처

- **언어 및 컴파일 옵션:** VB.NET (`Option Explicit On`, `Option Strict Off`, `Option Infer On`), `Debug|AnyCPU` 및 `Release|AnyCPU` (64비트 OS에서 64비트 네이티브 실행, 경고 0건)
- **핵심 좌표계:** 4/4박자 1마디 = `192` 틱(1박 = `48` 틱). 마디 배율 $R_m$ 적용 시 마디 길이는 $192 \times R_m$, 경과 시간은 $\Delta t = \frac{\Delta\text{tick}}{192} \times \frac{240}{\text{BPM}} = \frac{\Delta\text{tick} \times 1.25}{\text{BPM}}$.
- **노트 값 스케일링:** `Note.Value`는 실제 값 $\times 10000$ (`Long`)으로 저장(부동소수점 누적 오차 방지, WAV 인덱스는 `Value \ 10000`, 최대 `MaxWavIndex = 46655` (`001`–`ZZZ`)).
- **상세 아키텍처 및 감사 이력:** `docs/ARCHITECTURE.md`, `docs/AUDIT_REPORT.md` 참조.

## 3. 설계 의도 및 커스텀 우회 사유 (Rationale)

1. **파형 OOM 방어 및 고속 렌더링 (`Waveform.vb`, `PanelDraw.vb`):**
   - 원본 `src.Length` 일괄 배열 할당은 긴 OGG/WAV에서 `OutOfMemoryException`을 유발하므로 스트리밍 청크 디코딩으로 프레임 배열만 유지한다.
   - 매 프레임 픽셀마다 수행하던 `Decimal` 나눗셈과 `O(Pixels * BPMs)` 선형 탐색을 `Double` FPU 연산 + 단조 증가 투포인터(`O(Pixels + BPMs)`)로 교체했다.
2. **GDI+ 비관리 핸들 누수 원천 차단 (`PanelDraw.vb`, `VisualSettings.vb`, `ColorPicker.vb`, `OpVisual.vb`):**
   - 노트별 그라디언트 브러시·펜·모달 다이얼로그가 해제 없이 생성되어 프로세스 GDI 핸들 한도(10,000개)에 도달하던 병목을 `Using` 블록과 `IDisposable`로 해결하고, 시작점과 끝점이 같은 `LinearGradientBrush` 생성 시 발생하는 GDI+ `OutOfMemoryException`을 `EnsureDistinctGradientEnd`로 방어했다.
3. **차트 입출력·편집 알고리즘 `O(N)` 화 및 3자리 WAV 정합성 (`ChartIO.vb`, `MainWindow.vb`, `EditorUndoRedo.vb`, `PanelEvents.vb`, `diagFind.vb`, `dgStatistics.vb`):**
   - `GenerateKeyTracks`에서 마디 경계 이월 노트의 문자열 채널명을 배열 인덱스로 잘못 참조하던 크래시 버그를 수정했다.
   - `OpenBMS`/`OpenSM`(`List(Of Note)`), 46,655 슬롯 `LWAV`(`AddRange` 배치 갱신), `MeasureAtDisplacement`(이진 탐색 `O(log M)`), `GetTimeFromVPosition`(무할당 단일 패스 적분), 다중 삭제·변환·Undo/Redo 배치를 모두 `O(N)`화했다.
   - `niSCROLL = 1` 도입 이후 1칸씩 밀려 있던 `diagFind`(`Ctrl+F`), `dgStatistics`(`Ctrl+T`), 레거시 2.x `.th` / `<3.4` `.Theme.xml` 로더의 열 매핑을 모두 동기화하고 전 구간 3자리 WAV(`001`–`ZZZ`, `46655`)를 지원한다.
4. **OGG 키음 파일 잠금 해제, 공유 읽기 및 오디오 장치 내성 (`Audio.vb`, `MainWindow.vb`, `ChartIO.vb`):**
   - `NVorbisSource.Dispose()`에서 `VorbisReader(stream, True)`를 닫아 `.ogg` 미리듣기 후 외부 DAW 편집 잠금을 해소하고, `FileShare.ReadWrite`로 외부 플레이어 실행 중에도 차트 열기가 가능하며, 오디오 장치가 없는 환경에서도 크래시 없이 실행된다.
5. **UAC 비관리자 레지스트리·읽기 전용 폴백·다중 모니터·64비트 내성 (`OpGeneral.vb`, `EditorPersistent.vb`, `ApplicationEvents.vb`, `Utilities.vb`, `app.manifest`):**
   - 파일 연결을 `HKCR` 대신 `HKCU\Software\Classes`에 기록해 관리자 권한 없이 동작하며, 쓰기 제한 폴더 실행 시 `%LocalAppData%\iBMSC`로 설정·자동 저장·크래시 백업을 자동 폴백한다.
   - 보조 모니터 분리 시 화면 밖 창 좌표를 주 모니터 중앙으로 복구하고, `LoadLocale` 폰트 순회 무한 루프 버그를 제거했으며, 모든 Win32 핸들 P/Invoke를 64비트 안전 `IntPtr`로 통일했다.

## 4. 핵심 모듈 맵

- `iBMSC/MainWindow.vb` — 앱 수명주기, 노트 정렬/LN 페어링, 이진 탐색 마디 조회, 실시간 시각 적분, 프리뷰 프로세스 실행
- `iBMSC/ChartIO.vb` — BMS/SM/iBMSC 파싱(`O(N)`) 및 BMS 채널 버킷팅 직렬화
- `iBMSC/PanelDraw.vb` — `BufferedGraphics` 기반 3분할 에디터 및 파형 렌더링
- `iBMSC/PanelEvents.vb` — 마우스/키보드 인터랙션 및 노트 편집 상태 머신
- `iBMSC/EditorPersistent.vb`, `XMLUtil.vb` — `InvariantCulture` `TryParse` 기반 환경설정·테마·언어팩 입출력 및 레거시 마이그레이션
- `iBMSC/EditorUndoRedo.vb`, `UndoRedo.vb` — 100슬롯 연결 리스트 기반 실행 취소/다시 실행
- `iBMSC/Dialogs/diagFind.vb`, `dgStatistics.vb` — `SCROLL` 포함 전 채널 검색/치환 및 통계 다이얼로그

## 5. 주의사항 및 실패 이력 (Dead Ends / Gotchas)

- `.ibmsc` 바이너리 포맷(`OpeniBMSC` / `SaveiBMSC`)은 `Note.WriteBinWriter`(31바이트 고정 레코드)와 `UndoRedo.LinkedURCmd.toBytes` 바이트 레이아웃을 그대로 기록하므로, 기존 `.ibmsc` 호환성을 깨는 필드 순서·크기 변경을 절대 금지한다.
- GDI+ `LinearGradientBrush(Point, Point, Color, Color)`는 두 좌표가 동일하면 `OutOfMemoryException`을 던지므로 반드시 `EnsureDistinctGradientEnd`를 거친다.
- `Data/*.Lang.xml` 중 `eng`, `jpn`, `chs`는 UTF-16LE BOM(`encoding="utf-16"`), `kor.Lang.xml`은 UTF-8(`encoding="utf-8"`)로 선언되어 있으므로 편집 시 선언된 인코딩과 실제 바이트 인코딩을 일치시키고 `iBMSC/Data/`와 `misc/Data/`의 SHA-256 해시를 동일하게 유지한다.

## 6. 빌드 명령 및 산출물 경로

```powershell
& "C:\Program Files\Microsoft Visual Studio\18\Community\MSBuild\Current\Bin\MSBuild.exe" `
  "H:\source\repos\ibmsc-custom-editer\ibmsc-custom-editer\iBMSC.sln" `
  /t:Rebuild /p:Configuration=Release /v:minimal
```
- **빌드 산출물:** `iBMSC\bin\Release\μBMSC.exe` (및 `Data\*.Lang.xml`, `Data\*.Theme.xml`)
