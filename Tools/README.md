# 素材の前処理ツール

Python 3 と Pillow を使う（`py -3 -m pip install pillow`）。コマンドはプロジェクトのルートで実行する。

## 素材の流れ

```
AIで生成（白背景）
  → ArtSource/raw/      … 生成した元画像を置く（Unityには取り込まれない）
  → white_to_alpha.py  → ArtSource/alpha/
  → pixel_snap.py      → Assets/assets/…   … Unityが自動でドット絵設定にする
```

`Assets/assets/` 以下の画像は `Assets/Editor/PixelArtImportPostprocessor.cs` によって次の設定で取り込まれる。
- PPU 32、Point、圧縮なし
- ピボット：地面タイルは中央、それ以外は足元

## 1. 白背景 → 透過 `white_to_alpha.py`

```
py -3 Tools/white_to_alpha.py ArtSource/raw -o ArtSource/alpha
```
| オプション | 既定 | 説明 |
|---|---|---|
| `--mode all/edge` | all | all=画像全体の白を消す。edge=外周から繋がった白だけ消す（内側に白っぽい色がある素材用） |
| `--tolerance` | 20 | 白とみなす幅。灰色の背景が残るなら上げる |
| `--feather` | 24 | 輪郭をなめらかにする幅。白フチは自動で取り除く |

## 2. ドットのマス目に揃える `pixel_snap.py`

```
py -3 Tools/pixel_snap.py ArtSource/alpha/dirt.png -o Assets/assets/ground/L1_base --size 32x32
py -3 Tools/pixel_snap.py ArtSource/alpha/tree.png -o Assets/assets/objects --width 64
```
| オプション | 既定 | 説明 |
|---|---|---|
| `--size WxH` / `--width W` / `--cell N` | （どれか必須） | 出力の解像度。`--cell` は「AI画像の1ドットが約Nピクセル」の時に使う |
| `--colors` | 32 | 色数の上限。にじみが残るなら下げる（16〜24） |
| `--alpha-threshold` | 128 | 半透明のフチを透明/不透明に振り分ける境目 |
| `--keep-alpha` | – | 霧・光など半透明を残す素材用（平均で縮小） |
| `--scale` | 1 | 確認用の整数倍拡大。**Unityに入れる素材は1のまま** |
| `--split N` | – | 揃えた画像を N×N のタイルに切り分ける（名前_r行_c列.png）。L1の大きなシームレス画像用 |

### L1（ベースの土）を大きなシームレス画像から作る
AIで1枚の大きなシームレス画像（例：1254px、1ドット≒10px）を作り、128×128ドットに揃えて32pxの16枚に分ける。
```
py -3 Tools/pixel_snap.py ArtSource/raw/ground/dirt_a.png -o Assets/assets/ground/L1_base --size 128x128 --colors 24 --split 32
```
- Unityのメニュー「Tools/地面タイル/レイヤーセットを作成」を実行すると、名前から自動で「模様モード（4×4）」になり、元の並び順で敷き詰められる。
- 差分を増やすときは、**端（上下左右の外周）が同じ**別の画像を `dirt_b` として同様に分割する。模様1枚分（4×4マス）ごとにランダムで使い分けられる。
- 分割タイルと通常のタイルを同じフォルダに混ぜない。

### 解像度の目安（PPU 32）
| 種類 | 目安サイズ |
|---|---|
| 地面タイル L1〜L4 | 32×32 |
| 敵・キャラ | 32×48 前後 |
| 広葉樹 | 幅 40〜48 |
| 巨木 | 幅 64〜80 |
| 大岩 | 幅 40 前後 |

## 3. 仮スプライト `make_placeholders.py`

```
py -3 Tools/make_placeholders.py          # 無いものだけ作る
py -3 Tools/make_placeholders.py --force  # 作り直す
```
本番素材は**同じファイル名で上書き**すると、Unity側の参照を張り直さずに差し替わる。

## 注意
- 素材自体に白（≒#F0F0F0以上）を使わない。透過されてしまう。
- 地面タイル（L1）はシームレス（上下左右がつながる絵）で生成する。
