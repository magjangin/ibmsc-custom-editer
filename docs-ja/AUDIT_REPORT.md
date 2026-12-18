[한국어](../docs/AUDIT_REPORT.md) · [English](../docs-en/AUDIT_REPORT.md) · [日本語](AUDIT_REPORT.md) · [简体中文](../docs-zh-CN/AUDIT_REPORT.md)

> このドキュメントは韓国語版の翻訳です。

# 全数監査および改善レポート (`AUDIT_REPORT.md`)

本ドキュメントは、`ibmsc-custom-editer` リポジトリの全ファイル全数監査、ボトルネック解消、アップデート耐性強化の履歴をサイクルごとに記録したものです。

---

## Round 1 — レンダリング・GDI+ ハンドルリーク・オーディオロック・64 ビット Win10/11 耐性強化

### 1. 監査対象範囲
- 全ソースファイル 31 個（`.vb`）、プロジェクト／マニフェスト／設定 6 個（`.sln`、`.vbproj`、`app.config`、`packages.config`、`app.manifest`、`Application.myapp`）、リソース（`.resx`）、テーマ・言語 XML 24 個（`iBMSC/Data/`、`misc/Data/`）。

### 2. 発見された主要問題と解決内容

| 区分 | ファイル | 発見された問題（原因） | 適用された解決策 |
| --- | --- | --- | --- |
| **GDI+ ボトルネック／リーク** | `PanelDraw.vb` | フレームごとに可視ノーツ数だけ `Pen`、`SolidBrush`、`LinearGradientBrush` を解放せずに生成し、毎秒数万個のアンマネージ GDI ハンドルリークおよび GC ストールを誘発；小節別 `SolidBrush`・マウスライン `Pen` の反復割り当て | すべての GDI+ オブジェクトを `Using` スコープで即座に解放、小節番号ブラシのループ外単一化、`Pens.White` 静的ペン再利用、同一座標 `LinearGradientBrush` の `OutOfMemoryException` 防御（`EnsureDistinctGradientEnd`）を追加 |
| **ラベル変換ボトルネック** | `PanelDraw.vb` | `DrawNote`/`DrawNoteNT` で毎フレーム `C10to36` 直後に `C36to10` 逆変換を 2 回ずつ重複呼び出し、かつ `hWAV` 境界未検証 | `ResolveNoteLabel` ヘルパーで整数インデックス（`Value \ 10000`）を直接参照し、`1..UBound(hWAV)` 境界防御を実装 |
| **波形描画ボトルネック** | `PanelDraw.vb` | `DrawWaveform` で毎フレーム `ReDim Preserve` により BPM 配列を再割り当てし、数千ピクセルごとに `Decimal`（128 ビットソフトウェア除算）+ `O(Pixels * BPMs)` 二重ループを実行 | 事前カウント単一割り当て + `Double` FPU 演算 + `xI3` 単調増加性を利用した `O(Pixels + BPMs)` ツーポインタスキャンへ移行 |
| **リソースライフサイクル** | `VisualSettings.vb`, `MainWindow.vb` | `visualSettings` 内の 21 個の `Pen`/`SolidBrush`/`Font` が終了時に解放されない | `IDisposable` 実装および `FormClosed` 時に `vo.Dispose()` を呼び出し |
| **ダイアログ GDI+ リーク** | `Dialogs/ColorPicker.vb`, `SCompareMethod.vb` | `CreateGraphics()` 未解放、0 サイズ領域での `Allocate` 例外可能性、`0..255` ループ内のブラシ数百個未解放 | `Using` ベースの `Graphics`/`BufferedGraphics`/ブラシ解放および空領域ガードを追加 |
| **ファイルロック & デバイス耐性** | `Audio.vb`, `Waveform.vb` | `NVorbisSource.Dispose()` で `VorbisReader` 解放がコメントアウトされており `.ogg` プレビュー後にファイルハンドルがロック；オーディオ出力デバイスがない環境で `New WasapiOut()` 例外により起動不可 | `VorbisReader(stream, True)` および `Dispose()` の正常実装で `.ogg` ファイルロックを完全解消；WASAPI 初期化／再生例外の隔離と大文字小文字無視の `.wav`↔`.ogg` フォールバック適用；波形ロード失敗時の例外ポップアップを安全な警告処理に変更 |
| **64 ビット & Win10/11 耐性** | `app.manifest`, `AboutBox1.vb`, `MainWindow.vb`, `OpGeneral.vb` | `Release|AnyCPU` 64 ビット実行時の `Me.Handle.ToInt32` オーバーフロー危険、`app.manifest` の Windows 10/11 互換 GUID 欠落、`BC40004` コンパイル警告（`hSCROLL`） | Win32 P/Invoke（`SendMessage`、`SHChangeNotify`）を `IntPtr` 化、Windows Vista～11 `<supportedOS>` 宣言有効化、`Shadows Dim hSCROLL` 適用で警告 0 件を達成 |

---

## Round 2 — 譜面入出力・編集演算アルゴリズムのボトルネック解消および 3 桁 WAV・ダイアログ整合性強化

### 1. 監査対象範囲
- `ChartIO.vb`, `MainWindow.vb`, `PanelEvents.vb`, `EditorUndoRedo.vb`, `EditorColumns.vb`, `EditorRecent.vb`, `BMS.vb`, `Utilities.vb`, `MyO2.vb`, `TimeSelectionOps.vb`, `Dialogs/diagFind.*`, `Dialogs/dgStatistics.*`.

### 2. 発見された主要問題と解決内容

| 区分 | ファイル | 発見された問題（原因） | 適用された解決策 |
| --- | --- | --- | --- |
| **保存時クラッシュバグ** | `ChartIO.vb` | `GenerateKeyTracks` で小節境界の隣接ノーツを `xprevNotes` へ繰り越す際、`BMSChannelList(CurrentBMSChannel)` により文字列チャンネル（`"SC"`, `"D1"`, `"11"`）を整数インデックスへ誤キャストしクラッシュや誤ったチャンネルマッピングが発生；地雷（`Landmine`）属性の欠落 | `CurrentBMSChannel` 直接参照へ修正し、`.Landmine = IsChannelLandmine(CurrentBMSChannel)` および次小節 `MeasureBottom` 繰り越し座標補正を追加 |
| **譜面読み込み `O(N^2)` ボトルネック** | `ChartIO.vb` | `OpenBMS`/`OpenSM` でノーツごとに `ReDim Preserve Notes(Notes.Length)` を呼び出し（大容量譜面で数万回の配列全体コピー）、拡張フィールド文字列の `+=` 累積、`#IF`/`#SWITCH` 2 パス目の重複パース | `List(Of Note)` バッファリング（`O(N)`）、`StringBuilder` 導入、2 パス目条件分岐スタック同期およびヘッダ／配列インデックス境界防御 |
| **46,655 スロット UI ボトルネック** | `ChartIO.vb`, `MainWindow.vb` | `LWAV.Items.Add` 46,655 回および `LBeat.Items.Add` 1,000 回の個別呼び出しによりファイルオープン／新規作成時に UI ブロッキングが発生 | `PopulateWavList` ヘルパー（`BeginUpdate` + `AddRange` + `EndUpdate`）へ統合し単一バッチ挿入で高速化 |
| **譜面保存ボトルネック** | `ChartIO.vb`, `EditorColumns.vb`, `BMS.vb` | `GetMeasureLimits` 線形スキャン（`O(M*N)`）、小節ごとに 72 チャンネル × ノーツ反復スキャン、`GetBMSChannelBy` のランタイム `Convert.ToInt32("50", 16)` パース、`IsChannelLandmine` の反復 `C36to10` 呼び出し | `GetMeasureLimits` 二分探索（`O(log N)`）、小節内ノーツの単一パス・チャンネルバケット化（`Dictionary`）、コンパイル時 16 進／Base36 定数化、`StringBuilder` シリアライズ適用 |
| **リアルタイム時間計算バグ & ボトルネック** | `MainWindow.vb` | マウス移動ごとに呼ばれる `GetTimeFromVPosition` が全ノーツに LINQ `GroupBy`+`ToDictionary`+`ElementAt` を実行し、カーソル以降の未来 BPM 変速まで誤合算して負の区間誤差が発生；ノーツホバー時に `TempVPosition` 時間を表示 | 割り当てなしの `[0, vpos)` 単一パス積分（`deltaTicks * 1.25 / BPM`）に置き換え、未来 BPM 汚染バグと GC 割り当てを同時解消；ホバー時は `Notes(xI1).VPosition` 時刻を表示 |
| **編集／削除／Undo `O(N^2)` ボトルネック** | `MainWindow.vb`, `EditorUndoRedo.vb`, `PanelEvents.vb`, `MyO2.vb`, `TimeSelectionOps.vb` | `RemoveNotes`、`fdrDelete`、`PerformCommand`（`opAddNote`/`opRemoveNote`）、`ConvertBMSE2NT`、`ConvertNT2BMSE` でノーツ 1 個ごとに配列シフトおよび `ReDim Preserve` 反復；`MoveToBGM` で衝突時に `xI0 = 1` リセット（`Notes(1)` 欠落バグ + 多重ループボトルネック） | すべての複数削除・変換を `O(N)` 単一パス In-place 圧縮へ移行、連続 `opAddNote`/`opRemoveNote` バッチ処理、`MoveToBGM` に `HashSet(Of Integer)` 占有カラム探索を導入 |
| **`niSCROLL` 追加後の UI インデックスずれバグ** | `diagFind.*`, `dgStatistics.*` | `niSCROLL = 1` 導入後に `diagFind`（`Ctrl+F`）のすべてのカラム `Tag` が 1 つずつずれ、`A2` チェック時に `A1` が選択され `SCROLL` が欠落；`dgStatistics`（`Ctrl+T`）の行が 1 つずつずれて `BPM` 行に `SCROLL` 個数が出力され `Total` 行欠落およびヘッダ列重複配置 | `diagFind` 全チェックボックスの `Tag` を `EditorColumns.vb` 定数と一致させ `SCROLL` ボタンを追加；`dgStatistics` を 8 行テーブル（`SCROLL`～`Total`）へ拡張しヘッダ列（`Hidden`/`Errors`/`Total`）の整列を修正 |
| **3 桁 WAV (`001`–`ZZZ`) 一貫性 & 同時ファイルアクセス** | `PanelEvents.vb`, `MainWindow.vb`, `diagFind.*`, `Utilities.vb` | クリック試聴（`PanelPreviewNoteIndex`）、WAV 追加／移動（`AddToPOWAV`/`BWAVUp`/`BWAVDown`）、ラベル変更（`POBModify`）、検索（`diagFind`）が 2 桁（`1295`）に固定され 3 桁 WAV が誤動作；外部プレイヤー実行中のファイルオープン時にロック競合の恐れ | 全区間で `MaxWavIndex`（`46655`, `ZZZ`）拡張、`IsLabelMatch` 数値カラム境界防御、`FileShare.ReadWrite`（`ReadTextShared`/`OpeniBMSC`）適用、`isFontInstalled` キャッシュ化および `IsBase36` 無割り当てループ化 |

---

## Round 3 — 環境設定・XML パーサー・UAC/読み取り専用耐性・旧版テーマ移行・多言語完結

### 1. 監査対象範囲
- `XMLUtil.vb`, `EditorPersistent.vb`, `ApplicationEvents.vb`, `MainWindow.vb`, `PanelEvents.vb`, `Utilities.vb`, `Option Windows/OpGeneral.vb`, `Option Windows/OpVisual.vb`, `Option Windows/OpPlayer.vb`, `Data/*.Lang.xml`（および `misc/Data/*.Lang.xml`）、`.gitignore`、全ドキュメント（`README.md`, `AGENTS.md`, `CLAUDE.md`, `docs/*`）。

### 2. 発見された主要問題と解決内容

| 区分 | ファイル | 発見された問題（原因） | 適用された解決策 |
| --- | --- | --- | --- |
| **言語パック読み込み無限ループ危険** | `EditorPersistent.vb` | `LoadLocale` の `<Font>` および `<MonoFont>` 巡回で `If xChildNode.LocalName <> "Family" Then Continue Do` が `xChildNode = xChildNode.PreviousSibling` より前にあり、XML コメント（`<!-- -->`）や他の子ノードが 1 つでもあると起動時に永久無限ループフリーズが発生 | `PreviousSibling` 前進を `Continue Do` の前に実行するよう修正し、フォントスタイル生成失敗時の段階的フォールバック（`Regular` → `Bold` → 既定フォント）を適用 |
| **XML/設定デシリアライズ脆弱性** | `XMLUtil.vb`, `EditorPersistent.vb` | `CBool`/`CInt`/`CLng`/`CDec`/`Double.Parse` 直接呼び出しおよび `NumericUpDown.Value` 直接代入により、破損やロケール小数点（`,`）が混在した XML 読み込み時に `FormatException` / `ArgumentOutOfRangeException` クラッシュ；XML コメント存在時に `XmlElement` 直接キャスト例外；`FileStream` 未解放 | `CultureInfo.InvariantCulture` ベース `TryParse`（カンマ小数点フォールバック含む）へ移行、全 `NumericUpDown` 復元に `SetValClamped` 適用、`TryCast(node, XmlElement)` ガードおよび `Using` ストリーム管理を適用 |
| **マルチモニター & ウィンドウ座標耐性** | `EditorPersistent.vb` | サブモニター取り外し後の起動時に以前モニター座標へウィンドウが復元され画面外（Off-screen）に取り残される | `EnsureWindowVisibleOnScreens` で `Screen.AllScreens` 交差領域（`>= 64x32`）を検査し、画面外の場合は主モニター作業領域中央へ自動再配置 |
| **レガシーテーマ `SCROLL` ずれバグ** | `EditorPersistent.vb`, `OpVisual.vb` | iBMSC 2.x `.th` テーマ（`LoadThemeComptability`、27 列）および 3.0～3.3 XML テーマ読み込み時に `niSCROLL = 1` 挿入が反映されず全列の幅・タイトル・色が 1 つずつずれ、`"VKMOUSEOVERE "` 末尾空白の誤字で長さ調整枠線色が無視される | 2.x `.th` および `< 3.4`（27 列）XML 検出時に `Index >= 1` 列を `+1` 自動マッピング（`SCROLL` は `BPM` スタイル継承）、`"VKMOUSEOVERE"` 誤字および空行パース例外を修正、`OpVisual` 列幅 `SetValClamped` およびモーダルダイアログ `Using` 解放を適用 |
| **読み取り専用フォルダ & UAC 耐性** | `Utilities.vb`, `ApplicationEvents.vb`, `MainWindow.vb`, `EditorPersistent.vb`, `OpGeneral.vb` | `Program Files` 等書き込み制限フォルダで設定保存・自動保存・クラッシュバックアップ・カーソル一時ファイル（CWD 生成）・既定テーマ初期化（`____TempFile.Theme.xml` ディスク書き出し）が `UnauthorizedAccessException` で失敗；ファイル関連付け（`Associate`）が管理者専用 `HKCR` に直接書き込み通常権限（`asInvoker`）で常に失敗 | `%LocalAppData%\iBMSC`（`AutoSave`, `Temp`, `iBMSC.Settings.xml`）書き込み可能パスへの自動フォールバックおよび起動時双方パス復旧スキャン、`Path.GetTempPath()` + `Guid` ベース一時カーソル生成、`TBThemeDef_Click` インメモリ XML ロード、`HKCU\Software\Classes` ベース非管理者ファイル拡張子関連付けへ移行 |
| **`Ctrl+G` 小節移動未動作 & 書き込みモード二重描画** | `MainWindow.vb`, `PanelEvents.vb` | `mnGotoMeasure_Click`（`Ctrl+G`）が `PanelVScroll` 配列のみ変更し `VScrollBar.Value`/`Minimum` およびパネル再描画を行わないため画面が移動しない；書き込みモードのマウス移動時に `PMainInMouseMove` 1 回で `RefreshPanelAll()` が 2 回重複呼び出し；大文字拡張子（`.BMS`, `.WAV`）ドラッグ＆ドロップ漏れ | `Ctrl+G` 実行時にスクロールバー `Minimum` 動的拡張 + アクティブ `VScrollBar.Value` 同期 + 即時リフレッシュ適用；書き込みモードマウス移動リフレッシュを単一呼び出しへ統合；ドラッグ＆ドロップ拡張子の小文字正規化および終了時ロック済み一時ファイル削除例外を無視 |
| **4 言語パック整合性 & エンコーディング** | `Data/*.Lang.xml`, `misc/Data/*.Lang.xml` | `eng.Lang.xml` の `<PromptEnterSTOP>` 重複誤字で `PromptEnterSCROLL` 欠落；`kor.Lang.xml` の `파일 (F)`（「ファイル (F)」）ショートカットオフセット誤り（`amp="6"`）、`보기`/`변환`（「表示」/「変換」）誤訳、`SCROLL`・`GotoMeasure`・`PromptEnterMeasure` 翻訳漏れおよびレガシー `euc-kr` エンコーディング；`jpn`/`chs` 一部新規キー漏れ | `kor.Lang.xml` UTF-8 化および欠落キー・メニュー誤訳の完全補完、`eng`/`jpn`/`chs` 欠落キーおよび誤字修正、`iBMSC/Data` ↔ `misc/Data` 24 個 XML 全パーサー検証および SHA-256 100% 一致達成 |

---

## 3 次にわたる全数監査の最終まとめ

- **監査完了範囲:** VB.NET ソース 31 個 + デザイナー／リソース + マニフェスト／ソリューション設定 + 多言語／テーマ XML 24 個の全数点検完了
- **ビルド整合性:** `MSBuild` `Debug` および `Release` 再ビルド **エラー 0 件、警告 0 件**
- **互換性保証:** `.ibmsc` バイナリフォーマット（ノーツ 31 バイトレコードおよび Undo ストリーム）100% 下位／上位互換維持、標準 2 桁 BMS（`mBMplay.exe`）および拡張 3 桁 BMS（`001`–`ZZZ`、`46,655` スロット）同時対応
