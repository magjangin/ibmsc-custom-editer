[한국어](README.md) · [English](README.en.md) · [日本語](README.ja.md) · [简体中文](README.zh-CN.md)

> この文書は韓国語 README の翻訳です。

# μBMSC Custom Editor (`ibmsc-custom-editer`)

Windows 10 / 11 64 ビット環境と、大容量の BMS/BME/BML/PMS カスタム譜面制作ワークフローに合わせて、安定性・描画性能・外部プレイヤーとの互換性を強化した **iBMSC / μBMSC (VB.NET WinForms, .NET Framework 4.8)** のカスタムフォークです。

---

## 主な特徴とカスタム改良点

### 1. 編集とフォーマット対応
- **対応譜面フォーマット:** `.bms`、`.bme`、`.bml`、`.pms`、`.txt`、StepMania `.sm` のインポート、`.ibmsc` プロジェクトバイナリの入出力
- **拡張 3 桁 Base36 WAV スロット（`001`–`ZZZ`）:** 従来の 2 桁（`01`–`ZZ`、1,295 個）の上限を超え、最大 **46,655 個** のキー音スロットの編集に対応
- **拡張タイミングイベント:** `#BPMxx` / `#STOPxx` を最大 1,295 個まで拡張するオプションと、`#SCROLLxx`（`SC` チャンネル）によるスクロール速度変化の編集に対応
- **2 種類のロングノーツ入力モード:** NoteTool（`NT`）の長さベース編集モードと、従来の `BMSE` 始点/終点ペア（`#LNTYPE 1` / `#LNOBJ`）編集モードをリアルタイムで切り替え
- **3 分割同期ビューポート:** 左・中央・右の 3 つの独立/ロックスクロールパネルと、リアルタイムのステレオ BGM 波形（`WAV` / `OGG`）オーバーレイ

### 2. 外部プレビュープレイヤーとの互換性
- **`mBMplay.exe` 向け標準 2 桁 BMS への自動切り替え:** プレビュープレイヤーが `mBMplay.exe` の場合は 2 桁 Base36（`#WAV01`–`#WAVZZ`）の標準仕様で一時 BMS（`___TempBMS.bms`）を生成し、`uBMplay.exe` / `o2play.exe` などの拡張プレイヤーでは 3 桁仕様でプレビューを実行します。
- **作業ディレクトリの保証:** 譜面フォルダを `WorkingDirectory` に固定し、相対パスで指定されたオーディオ・BGA アセットの欠落を防ぎます。

### 3. 性能ボトルネックの解消とランタイム耐性の強化
- **GDI+ アンマネージハンドルのリーク除去:** 1 フレームあたり数百個ずつ生成されていた `Pen`、`SolidBrush`、`LinearGradientBrush`、`BufferedGraphics`、`Graphics` ハンドルを即座に解放（`Using`）し、長さ 0 のグラデーションによる `OutOfMemoryException` の防御ロジックを適用しました。
- **高速波形描画（`O(Pixels + BPMs)`）:** ストリーミングのチャンクデコードで大容量オーディオ読み込み時の OOM を防ぎ、`Decimal` の除算を `Double` の FPU 演算と単調増加のツーポインタ走査に置き換えました。
- **大容量譜面の入出力・編集の `O(N)` 最適化:** BMS/SM のパース（`List(Of Note)` + `StringBuilder`）、46,655 スロットの WAV リストの単一バッチ更新（`AddRange`）、二分探索による小節の検索（`O(log M)`）、マウス移動時のリアルタイム時間積分のアロケーションフリー化、複数ノーツの削除・Undo/Redo・BGM 移動のシングルパス圧縮を適用しました。
- **3 桁 WAV の全範囲での一貫性とダイアログの整合性:** ノーツクリック時のプレビュー、WAV の一括登録・順序移動、ラベルの一括変更、検索/置換（`Ctrl+F`）、統計（`Ctrl+T`）の各ダイアログ全般で `#SCROLL` カラムと 3 桁の `#WAV001`–`#WAVZZZ`（46,655 スロット）を正しく処理し、`FileShare.ReadWrite` の共有ストリームにより、外部 BMS プレイヤーの実行中でもロックの競合なく譜面を開けます。
- **オーディオファイルのロック解除と無音デバイスへの耐性:** `NVorbisSource` の解放時に下位のファイルストリームを即座に閉じることで `.ogg` キー音を外部で編集する際のロックを解消し、オーディオ出力デバイスがない環境（リモートデスクトップなど）でもクラッシュせずに動作します。
- **読み取り専用フォルダ・マルチモニター・UAC 権限なしへの耐性:** `Program Files` や読み取り専用フォルダから実行した場合、設定・自動保存・クラッシュバックアップは `%LocalAppData%\iBMSC` に自動でフォールバックします。また、サブモニターを外したときに画面外に出たウィンドウ位置の自動復旧、管理者権限不要（`HKCU\Software\Classes`）のファイル拡張子の関連付け、レガシー 2.x/3.0~3.3 テーマのカラム自動補正、4 言語（`kor`、`eng`、`jpn`、`chs`）のスキーマの完全性を備えています。
- **Windows 10/11 64 ビット（`AnyCPU`）互換:** `IntPtr` ベースの Win32 P/Invoke（`SendMessage`、`SHChangeNotify`）と最新 OS 互換マニフェスト（`app.manifest`）を適用しました。

---

## BMS ティック（Tick）ベースのタイミング公式

エディタ内部のすべてのノーツ座標（`VPosition`）と BGM 波形サンプルのマッピングは、**4/4 拍子 1 小節 = 192 ティック（1 拍 = 48 ティック）** を基準とするティック公式で計算されます。

- **小節倍率 $R_m$（`#mmm02:R`）を適用したときの小節の長さ:**
  $$\text{MeasureTicks}(m) = 192 \times R_m$$
- **小節単位の経過時間（秒）:**
  $$\Delta t_{\text{measure}} = R_m \times \frac{240}{\text{BPM}}$$
- **任意のティック変位 $\Delta\text{tick}$ の経過時間（秒）:**
  $$\Delta t = \frac{\Delta\text{tick}}{192} \times \frac{240}{\text{BPM}} = \frac{\Delta\text{tick} \times 1.25}{\text{BPM}}$$
- **`#STOP` イベントの停止時間（1 STOP 単位 = 1/192 小節 = 1 ティック）:**
  $$\Delta t_{\text{stop}} = \frac{\text{STOP}}{192} \times \frac{240}{\text{BPM}} = \frac{\text{STOP} \times 1.25}{\text{BPM}}$$

---

## ビルドと実行方法

### 必要環境
- Windows 10 / 11
- **.NET Framework 4.8** Developer Pack
- Visual Studio 2022 以降（または MSBuild 15.0+）

### MSBuild によるコマンドラインビルド
```powershell
# Release ビルド（出力: iBMSC\bin\Release\μBMSC.exe）
msbuild iBMSC.sln /t:Build /p:Configuration=Release /v:minimal

# Debug ビルド（出力: iBMSC\bin\Debug\μBMSC.exe）
msbuild iBMSC.sln /t:Build /p:Configuration=Debug /v:minimal
```

---

## ディレクトリ構成

| パス | 説明 |
| --- | --- |
| `iBMSC.sln` | Visual Studio ソリューションファイル |
| `iBMSC/MainWindow.vb` | メインエディタの状態、ノーツの整列/ペアリング、ファイルメニューとプレビューの実行 |
| `iBMSC/ChartIO.vb` | `.bms`/`.bme`/`.bml`/`.pms`/`.sm`/`.ibmsc` のパーサーとシリアライズエンジン |
| `iBMSC/PanelDraw.vb` | 3 分割パネルの `BufferedGraphics` 描画、グリッド・ノーツ・波形の描画 |
| `iBMSC/PanelEvents.vb` | マウス/キーボード入力、ノーツの配置・ドラッグ・長さ調整、矩形選択 |
| `iBMSC/Audio.vb`, `Waveform.vb` | `CSCore` WASAPI + `NVorbis` によるキー音プレビューと BGM 波形デコーダー |
| `iBMSC/EditorPersistent.vb` | 設定（`iBMSC.Settings.xml`）、テーマ（`*.Theme.xml`）、言語パック（`*.Lang.xml`）のローダー |
| `iBMSC/TimeSelectionOps.vb` | 時間範囲選択に基づく BPM 倍速/区間速度変化と STOP 変換 |
| `iBMSC/Data/` | 標準の多言語言語パック（`kor`、`eng`、`jpn`、`chs`）とテーマプリセット XML |
| [`docs-ja/ARCHITECTURE.md`](docs-ja/ARCHITECTURE.md) | ティックタイミングモデル、内部カラムと BMS チャンネルの対応、`.ibmsc` バイナリ仕様と計算量の表 |
| [`docs-ja/AUDIT_REPORT.md`](docs-ja/AUDIT_REPORT.md) | サイクルごとの全数監査結果、ボトルネック解消とアップデート耐性強化の履歴 |

---

## 主なショートカットキー

| ショートカット | 動作 |
| --- | --- |
| `F1` / `F2` / `F3` | 時間選択モード / 選択モード / 書き込みモードの切り替え |
| `F5` / `F6` / `F7` | 最初からプレビュー再生 / 現在の小節から再生 / 停止 |
| `F11` | 全画面表示の切り替え |
| `Ctrl+Z` / `Ctrl+Y` | 元に戻す / やり直し（最大 100 段階のリングバッファ） |
| `Ctrl+G` | 指定した小節（`0`–`999`）へ即座にスクロール移動 |
| `Ctrl+F` / `Ctrl+T` | ノーツ範囲の検索・削除・一括置換 / チャンネル別ノーツ統計の確認 |
| `G` / `D` | グリッドスナップの切り替え / 垂直移動ロックの切り替え |
| `,` / `.` / `/` | グリッド分割を 2 倍 / 1/2 倍 / ユーザー指定（`/`）分割に切り替え |
| `1`–`8`, `0` | 選択したノーツを `A1`–`A8` または空いている `BGM` トラックへ移動 |
| `Shift` / `Ctrl` / `Ctrl+Shift` | （書き込みモード）ロングノーツ / 透明ノーツ（Hidden）/ 地雷ノーツ（Landmine） |

---

## トラブルシューティングと FAQ

- **プレビュープレイヤー（`mBMplay` vs `uBMplay`）で 3 桁の `#WAV001` の音源が鳴らないとき:**
  `mBMplay.exe` は標準の 2 桁 Base36（`01`–`ZZ`、最大 1,295 個）までしか対応していないため、エディタはプレビュー時に自動で 2 桁の BMS を生成します。1,296 個以上のキー音を使う大容量譜面をプレビューするには、`uBMplay.exe` または `beatoraja` / `LR2` 系のプレイヤーを接続してください。
- **`Program Files` など書き込みが制限されたフォルダにインストールしたときの設定と自動保存の場所:**
  実行フォルダに書き込み権限があればポータブルモードとして実行フォルダに保存され、権限がなければ `%LocalAppData%\iBMSC\`（`iBMSC.Settings.xml`、`AutoSave\`）に自動で迂回して保存・復元されます。
- **ファイル拡張子（`.bms`、`.bme`、`.pms`、`.ibmsc`）の関連付けに管理者権限が必要か:**
  `일반 옵션 → 파일 확장자`（一般オプション → ファイル拡張子）での関連付けは現在のユーザーのレジストリ（`HKCU\Software\Classes`）に書き込まれるため、管理者権限への昇格（UAC）なしですぐに動作します。

---

## ライセンスとクレジット

- Original **iBMSC** by **Doaz** (`[4th Age]`)
- **μBMSC** patches by **zardoru** (`CSCore` + `NVorbis`, `#SCROLL`, 3-digit `#WAV`)
- Custom fork & performance/compatibility maintenance by **magjangin**
