[한국어](../docs/ARCHITECTURE.md) · [English](../docs-en/ARCHITECTURE.md) · [日本語](ARCHITECTURE.md) · [简体中文](../docs-zh-CN/ARCHITECTURE.md)

> このドキュメントは韓国語版の翻訳です。

# μBMSC Custom Editor — アーキテクチャおよびフォーマット仕様 (`ARCHITECTURE.md`)

## 1. 時間・座標モデル (Tick-Based Timing Model)

μBMSC は浮動小数点の時間誤差を避けるため、すべての編集演算を **ティック（`VPosition`）** 座標系の上で実行します。

- **基本解像度:** 4/4 拍子（`Ratio = 1.0`）1 小節 = `192` ティック、1 拍（四分音符）= `48` ティック
- **変拍子小節（`#mmm02:R`）:** 小節 $m \in [0, 999]$ の倍率が $R_m$ のとき、
  $$\text{MeasureLength}[m] = 192 \times R_m, \quad \text{MeasureBottom}[m] = \sum_{k=0}^{m-1} \text{MeasureLength}[k]$$
- **ティック → 小節の逆変換（`MeasureAtDisplacement`）:** `MeasureBottom[1..999]` 配列に対する上限二分探索（`O(log M)`、最大 10 回比較）で任意の `VPosition` が属する小節インデックスを決定します。
- **ティック → 秒（Seconds）の積分（`GetTimeFromVPosition`）:**
  整列済み `Notes[1..N]` を `[0, VPosition)` 区間にわたって単一パス（`O(N)`、アロケーション 0 回）で走査し、区間ごとの有効 BPM と `#STOP` 停止ティックを積分します。
  $$\Delta t_{\text{run}} = \frac{\Delta\text{tick}}{192} \times \frac{240}{\text{BPM}} = \frac{\Delta\text{tick} \times 1.25}{\text{BPM}}, \qquad \Delta t_{\text{stop}} = \frac{\text{STOP}}{192} \times \frac{240}{\text{BPM}} = \frac{\text{STOP} \times 1.25}{\text{BPM}}$$
  同一 `VPosition` に `#BPM` 変更と `#STOP` イベントが同時に配置された場合、BMS 標準に従って `#BPM` 変更を先に反映してから新しい BPM を基準に `#STOP` 持続時間を計算します。

---

## 2. 内部カラムインデックスおよび BMS チャンネル対応 (`EditorColumns.vb`)

| 内部インデックス定数 | 値 | カラム名 | BMS 基本チャンネル | LongNote チャンネル | Hidden チャンネル | Landmine チャンネル |
| --- | --- | --- | --- | --- | --- | --- |
| `niMeasure` | `0` | `Measure` | `#mmm02`（倍率） | - | - | - |
| `niSCROLL` | `1` | `SCROLL` | `SC`（`#SCROLLxx`） | - | - | - |
| `niBPM` | `2` | `BPM` | `03`（整数 Hex） / `08`（`#BPMxx`） | - | - | - |
| `niSTOP` | `3` | `STOP` | `09`（`#STOPxx`） | - | - | - |
| `niA1`–`niA8` | `5`–`12` | 1P スクラッチ + 7 キー | `16, 11..15, 18, 19` | `56, 51..55, 58, 59` | `36, 31..35, 38, 39` | `D6, D1..D5, D8, D9` |
| `niD1`–`niD8` | `14`–`21` | 2P 7 キー + スクラッチ | `21..25, 28, 29, 26` | `61..65, 68, 69, 66` | `41..45, 48, 49, 46` | `E1..E5, E8, E9, E6` |
| `niBGA` / `niLAYER` / `niPOOR` | `23` / `24` / `25` | 演出トラック | `04` / `07` / `06` | - | - | - |
| `niB` 以上 | `27+` | `B1`, `B2`, ... | `01`（マルチライン） | - | - | - |

> **設計上の注意:** `niSCROLL = 1` が追加されたことで、`niBPM` 以降のすべてのカラムインデックスが従来の iBMSC 3.0 と比べて `+1` シフトしました。検索／置換（`diagFind`）および統計（`dgStatistics`）ダイアログもこのテーブルと 1:1 で同期しています。

---

## 3. 主要パイプラインの時間計算量比較

| パイプライン | 従来の計算量 | 改善後の計算量 | 主要手法 |
| --- | --- | --- | --- |
| `OpenBMS` / `OpenSM` ノーツ読み込み | `O(N^2)` | **`O(N)`** | `List(Of Note)` 容量拡張バッファリング + `StringBuilder` |
| `LWAV`（46,655 スロット） / `LBeat`（1,000 小節）更新 | 46,655 回の個別 Win32 メッセージ | **単一バッチ（`AddRange`）** | `BeginUpdate()` / `AddRange(Object())` / `EndUpdate()` |
| `SaveBMS` 小節区間探索 (`GetMeasureLimits`) | `O(M * N)` | **`O(M log N)`** | 整列済み `Notes` に対する二分探索 |
| `SaveBMS` チャンネル別トラック生成 (`GenerateKeyTracks`) | `O(72 * K)` + 文字列再割り当て | **`O(K)`** | 小節内ノーツの単一パス・チャンネルバケット化（`Dictionary`）+ `StringBuilder` |
| `MeasureAtDisplacement` | `O(M)`（`999` 回線形スキャン） | **`O(log M)`**（`<= 10` 回） | `MeasureBottom` 上限二分探索 |
| `GetTimeFromVPosition`（マウス移動ごとに呼び出し） | LINQ 多重割り当て + `ElementAt` `O(B^2)` | **`O(N)` 無割り当て早期終了** | `[0, vpos)` 単一ループ積分 |
| `RemoveNotes` / `fdrDelete` / `PerformCommand` | `O(N^2 * K)`（`ReDim Preserve` 反復） | **`O(N)` 単一圧縮** | In-place write ポインタ圧縮および連続 Undo/Redo バッチ処理 |
| `MoveToBGM` | `O(M * BGMCols * N)` | **`O(M * N)` 早期終了** | `HashSet(Of Integer)` 占有トラック収集 |
| `DrawWaveform` | `O(Pixels * BPMs)` (`Decimal`) | **`O(Pixels + BPMs)` (`Double`)** | 単調増加ツーポインタスキャン |

---

## 4. `.ibmsc` プロジェクトバイナリフォーマット概要

- **マジックヘッダ（8 バイト）:** `"iBMSC"`（`0x534D4269`, `0x43`）+ `Major(1B)` + `Minor(1B)` + `Build(1B)`
- **チャンクブロック構造（`Int32` FourCC）:**
  - `Pref` (`0x66657250`): ビットマスク編集オプション + グリッド分割／倍率
  - `Head` (`0x64616548`): メタデータ文字列（UTF-16LE）、基準 BPM（`Int64`、$\times 10000$）、プレイヤー／ランク／難易度／LNOBJ
  - `WAV\0` (`0x00564157`): WAV オプションフラグ + `(UInt16 Index, String Path)` 一覧
  - `Beat` (`0x74616542`): 拍子変更モード + `192.0` 以外の変拍子小節一覧
  - `Expn` (`0x6E707845`): `#RANDOM` / `#IF` 等拡張 BMS スクリプト原文
  - `Note` (`0x65746F4E`): ノーツ数（`Int32`）+ ノーツあたり 31 バイトレコード（`Double VPos`, `Int32 Col`, `Int64 Val`, `Bool LN`, `Double Len`, `Bool Hid`, `Bool Mine`）
  - `Undo` (`0x6F646E55`): 100 スロット Undo/Redo 連結リストコマンドシリアライズストリーム

---

## 5. 環境設定・権限・OS アップデート耐性アーキテクチャ

1. **書き込み制限ディレクトリ自動フォールバック（`Utilities.vb`, `EditorPersistent.vb`, `MainWindow.vb`, `ApplicationEvents.vb`）:**
   - ポータブルフォルダに書き込み権限がある場合は従来どおり実行ファイルフォルダ（`My.Application.Info.DirectoryPath`）を優先使用します。
   - `Program Files` または読み取り専用ボリュームから実行されて書き込み不可の場合、自動的に `%LocalAppData%\iBMSC\` 配下（`iBMSC.Settings.xml`, `AutoSave\AutoSave_*.IBMSC`, `Temp\___TempBMS.bms`）へフォールバックし、起動時に実行フォルダと `%LocalAppData%\iBMSC` の双方を確認して設定と自動保存データを欠損なく復元します。
2. **非管理者（`asInvoker`）ファイル拡張子関連付け（`Option Windows/OpGeneral.vb`）:**
   - 管理者権限を要求する `HKEY_CLASSES_ROOT` の代わりに `HKEY_CURRENT_USER\Software\Classes` および `Explorer\FileExts\<ext>\OpenWithProgids` へ ProgID（`iBMSC.BMS`, `iBMSC.BME`, `iBMSC.BML`, `iBMSC.PMS`, `iBMSC.iBMSC`）を登録し、`SHChangeNotify(SHCNE_ASSOCCHANGED)` でエクスプローラーのアイコンキャッシュを即座に更新します。
3. **マルチモニターおよびレガシーテーマ互換（`EditorPersistent.vb`）:**
   - `EnsureWindowVisibleOnScreens` が `Screen.AllScreens` の `WorkingArea` と復元ウィンドウ領域の交差領域（`>= 64x32`）を確認し、モニター構成変更後もウィンドウが画面外に取り残されないよう保証します。
   - iBMSC 2.x `.th` テーマ（27 列）および 3.0～3.3 `.Theme.xml`（27 列）の読み込み時に、`niSCROLL = 1` 挿入による列インデックスのずれを自動補正してすべてのカラム色と幅を正しく保ちます。
