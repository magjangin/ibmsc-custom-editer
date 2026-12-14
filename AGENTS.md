# ibmsc-custom-editer — 프로젝트 인수인계 문서 (AGENTS.md)

> 최종 갱신: 2026-12-14 (1차 전수 감사 및 렌더링·오디오·64비트 호환성 강화 반영)

## 1. 대상 환경 및 버전 고정

- **분류:** 독립 데스크톱 애플리케이션 (BMS/BME/BML/PMS 리듬게임 차트 에디터, 게임 모드 아님)
- **어셈블리 / 버전:** `μBMSC.exe` (`AssemblyVersion 3.2.1.0`)
- **타깃 프레임워크:** `.NET Framework 4.8` (`WinForms`, VB.NET)
- **외부 의존성 (`packages/`):**
  - `CSCore 1.2.1.1` (`WASAPI` 오디오 출력 및 WAV/MP3 디코딩)
  - `NVorbis 0.8.5.0` (`.ogg` Ogg Vorbis 스트림 디코딩)

## 2. 런타임 백엔드 및 아키텍처

- **언어 및 컴파일 옵션:** VB.NET (`Option Explicit On`, `Option Strict Off`, `Option Infer On`), `Release|AnyCPU` (64비트 OS에서 64비트 네이티브 실행)
- **핵심 좌표계:** 4/4박자 1마디 = `192` 틱(1박 = `48` 틱). 마디 배율 $R_m$ 적용 시 마디 길이는 $192 \times R_m$, 경과 시간은 $\Delta t = \frac{\Delta\text{tick}}{192} \times \frac{240}{\text{BPM}} = \frac{\Delta\text{tick} \times 1.25}{\text{BPM}}$.
- **노트 값 스케일링:** `Note.Value`는 실제 값 $\times 10000$ (`Long`)으로 저장(부동소수점 누적 오차 방지, WAV 인덱스는 `Value \ 10000`).

## 3. 설계 의도 및 커스텀 우회 사유 (Rationale)

1. **파형 OOM 방어 및 고속 렌더링 (`Waveform.vb`, `PanelDraw.vb`):**
   - 원본 `src.Length` 일괄 배열 할당은 긴 OGG/WAV에서 `OutOfMemoryException`을 유발하므로 스트리밍 청크 디코딩으로 프레임 배열만 유지한다.
   - 매 프레임 픽셀마다 수행하던 `Decimal` 나눗셈과 `O(Pixels * BPMs)` 선형 탐색을 `Double` 연산 + 단조 증가 투포인터(`O(Pixels + BPMs)`)로 교체했다.
2. **GDI+ 비관리 핸들 누수 원천 차단 (`PanelDraw.vb`, `VisualSettings.vb`, `ColorPicker.vb`):**
   - 노트별 그라디언트 브러시·펜·폰트가 해제 없이 생성되어 프로세스 GDI 핸들 한도(10,000개)에 도달하던 병목을 `Using` 블록과 `IDisposable`로 해결하고, 시작점과 끝점이 같은 `LinearGradientBrush` 생성 시 발생하는 GDI+ `OutOfMemoryException`을 방어했다.
3. **OGG 키음 파일 잠금 해제 및 오디오 엔드포인트 내성 (`Audio.vb`):**
   - `NVorbisSource.Dispose()`에서 `VorbisReader`와 스트림이 닫히지 않아 미리듣기 후 외부 DAW에서 `.ogg` 수정이 막히던 문제를 해결하고, 오디오 장치가 없는 환경에서도 에디터가 죽지 않도록 예외 격리를 적용했다.
4. **외부 프리뷰 플레이어 규격 분기 (`MainWindow.vb`, `ChartIO.vb`):**
   - `mBMplay.exe`는 3자리 `#WAV001` 규격을 읽지 못하므로 프리뷰 시 자동으로 2자리 표준 BMS(`wavKeyLength = 2`)로 직렬화하고, 그 외 플레이어는 3자리(`wavKeyLength = 3`)를 유지한다.
5. **64비트 Windows 10/11 내성 (`app.manifest`, `AboutBox1.vb`, `MainWindow.vb`, `OpGeneral.vb`):**
   - `Me.Handle.ToInt32` 호출이 64비트 `AnyCPU` 실행 시 상위 주소 HWND에서 `OverflowException`을 일으키므로 모든 Win32 핸들 P/Invoke를 `IntPtr`로 통일했다.

## 4. 핵심 모듈 맵

- `iBMSC/MainWindow.vb` — 앱 수명주기, 노트 정렬/LN 페어링, 클립보드, 프리뷰 프로세스 실행
- `iBMSC/ChartIO.vb` — BMS/SM/iBMSC 파싱 및 BMS 채널 직렬화
- `iBMSC/PanelDraw.vb` — `BufferedGraphics` 기반 3분할 에디터 렌더링
- `iBMSC/PanelEvents.vb` — 마우스/키보드 인터랙션 및 노트 편집 상태 머신
- `iBMSC/EditorPersistent.vb` — XML 기반 환경설정·테마·언어팩 입출력
- `iBMSC/EditorUndoRedo.vb`, `UndoRedo.vb` — 100슬롯 연결 리스트 기반 실행 취소/다시 실행

## 5. 주의사항 및 실패 이력 (Dead Ends / Gotchas)

- `.ibmsc` 바이너리 포맷(`OpeniBMSC` / `SaveiBMSC`)은 `Note.WriteBinWriter`와 `UndoRedo.LinkedURCmd.toBytes` 바이트 레이아웃을 그대로 파일에 기록하므로, 기존 `.ibmsc` 호환성을 깨는 필드 순서 변경을 금지한다.
- GDI+ `LinearGradientBrush(Point, Point, Color, Color)`는 두 좌표가 동일하면 `OutOfMemoryException`을 던지므로 반드시 `EnsureDistinctGradientEnd`를 거친다.

## 6. 빌드 명령 및 산출물 경로

```powershell
& "C:\Program Files\Microsoft Visual Studio\18\Community\MSBuild\Current\Bin\MSBuild.exe" `
  "H:\source\repos\ibmsc-custom-editer\ibmsc-custom-editer\iBMSC.sln" `
  /t:Build /p:Configuration=Release /v:minimal
```
- **빌드 산출물:** `iBMSC\bin\Release\μBMSC.exe` (및 `Data\*.Lang.xml`, `Data\*.Theme.xml`)
