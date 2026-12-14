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
