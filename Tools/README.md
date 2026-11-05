# 素材の前処理ツール

Python 3 と Pillow・numpy・scipy を使う（`py -3 -m pip install pillow numpy scipy`）。コマンドはプロジェクトのルートで実行する。

## 素材の流れ（通常はこれだけ）

```
AIで生成（マゼンタ #FF00FF の単色背景・推奨）
  → ArtSource/raw/ground/ または ArtSource/raw/objects/ に置く（Unityには取り込まれない）
  → Tools/build_assets.py の RECIPES に1行足す
  → py -3 Tools/build_assets.py           … 背景透過 → 切り出し → ドット揃え → Assets/assets/ へ
  → Unityでメニュー「Tools/地面タイル/レイヤーセットを作成」（地面素材のとき）
```

`Assets/assets/` 以下の画像は `Assets/Editor/PixelArtImportPostprocessor.cs` によって次の設定で取り込まれる。
- PPU 32、Point、圧縮なし
- ピボット：地面タイルは中央、それ以外は足元

## 生成の自動化 `generate_art.py`（2026-11-01）

プロンプトの文書（`docs/CHAPTER4_PROMPTS.md` など）を読み、「→ `ArtSource/raw/...png`」の置き場所と、すぐ下のコードの枠のプロンプトを組にして、OpenAI の画像API で生成して保存する。**もう置いてある絵は飛ばす**ので、途中で止めても続きから作れる。追加のライブラリは要らない。

準備（1回だけ）：OpenAI の API キーを作り、環境変数に入れる（キーはファイルに書かない・コミットしない）。お金の上限を OpenAI の画面で決めておく。
```
export OPENAI_API_KEY="（自分のキー）"     # ~/.zshrc に書いておくと毎回入れなくてよい
```
```
python3 Tools/generate_art.py docs/CHAPTER4_PROMPTS.md --list            # 作る物を並べるだけ（お金はかからない）
python3 Tools/generate_art.py docs/CHAPTER4_PROMPTS.md --only weapons    # 置き場所に weapons を含む物だけ
python3 Tools/generate_art.py docs/CHAPTER4_PROMPTS.md --limit 1         # まず1枚だけ試す
python3 Tools/generate_art.py docs/CHAPTER4_PROMPTS.md                   # まだ無い絵を全部
```
4〜12章をまとめて作る（文書をいくつでも並べられる。取り込み済みの2・3章の文書は入れない）：
```
python3 Tools/generate_art.py docs/CHAPTER4_PROMPTS.md docs/CHAPTER5_PROMPTS.md docs/CHAPTER6_PROMPTS.md docs/CHAPTER7_PROMPTS.md docs/CHAPTER8_PROMPTS.md docs/CHAPTER9_PROMPTS.md docs/CHAPTER10_PROMPTS.md docs/CHAPTER11_PROMPTS.md docs/CHAPTER12_PROMPTS.md --list
```
- 5〜12章のプロンプトの文書は `Tools/prompt_docs/` のスクリプトで作った（`python3 Tools/prompt_docs/ch5_6.py` など）。計画が変わったら、スクリプトを直して作り直す

| 項目 | 説明 |
|---|---|
| `--only 文字` | 置き場所にその文字を含む物だけ（何度でも付けられる。例 `--only enemy_parts --only ground`） |
| `--force` | 置いてある絵も作り直す（前の絵は `.old.png` に残す） |
| `--quality` | low・medium（既定）・high・xhigh・max。高いほど細かく、お金がかかる |
| `--model` | 既定は `gpt-image-2.5-flare`（速い）。細かさ重視なら `gpt-image-2.5-sunburst`（遅い）。環境変数 `ART_MODEL` でも変えられる。gpt-image-1 は 2026-10-23 に終わった |

- 絵の形は置き場所で決める：ステージの絵・武器やスキルのシート・地上物は横長（1536x1024）、立ち絵は縦長（1024x1536）、ほかは正方形（1024x1024）
- 使ったプロンプトは `ArtSource/work/prompts/` に残る
- 生成した後は、今まで通り `build_assets.py` や敵の部品の取り込みで切り出す。並びが崩れた絵は `--only 名前 --force` で作り直す

### UI部品の一括生成（2026-11-04・Windows）

`docs/ui_prompts_build.txt`（1行＝「名前 | 大きさ | プロンプト」）を読んで、マゼンタ背景で生成 → 抜いて縮めて `Assets/Resources/UI/Build/` に置くまでを自動でやる。PowerShell でプロジェクトのルートから：

```
$env:OPENAI_API_KEY = "（自分のキー）"            # この窓だけ有効。ずっと使うなら setx OPENAI_API_KEY "（キー）" を1回（新しい窓から効く）
py -3 Tools/generate_art.py docs/ui_prompts_build.txt --list      # 作る物を並べるだけ（お金はかからない）
py -3 Tools/generate_art.py docs/ui_prompts_build.txt --limit 1   # まず1枚（tab 系は横長 1536x1024 で出る）
py -3 Tools/generate_art.py docs/ui_prompts_build.txt             # 残り全部（ArtSource/raw/ui_build/ に出る。あるものは飛ばす）
py -3 Tools/key_magenta.py ArtSource/raw/ui_build --fit docs/ui_prompts_build.txt   # マゼンタを抜き、余白を落として一覧の大きさに縮め、Assets/Resources/UI/Build/ へ
```
- 頭のコメントの共通の前置き（英語の長い行）を、各行のプロンプトの前に自動で付ける
- 大きさは API の3つの形（1024x1024・1536x1024・1024x1536）に丸めて生成し、`--fit` で一覧の大きさに縮める（縦横比は保つので、320x64 の指定でも 287x64 のようになることがある）
- 気に入らない絵は `--only 名前 --force` で作り直す。`key_magenta.py` は Pillow が要る（`py -3 -m pip install pillow`）

## 一括取り込み `build_assets.py`

`RECIPES` に素材ごとの設定を書いておき、まとめて実行する。同じファイル名で上書きされるので、Unity側の参照は保たれる。
```
py -3 Tools/build_assets.py              # 全部
py -3 Tools/build_assets.py tree_giant   # 名前に含む物だけ
```
| 項目 | 説明 |
|---|---|
| `sheet=True` | 複数の絵が並んだシート。1つずつ切り出して `name_00, name_01 …` にする |
| `merge` | シートで、この距離（px）以内の破片を同じまとまりにする。別の絵がくっつく時は下げる |
| `cell` | 元画像の何pxを1ドットにするか。**同じ層の素材は同じ値**にしてドットの細かさを揃える |
| `width` | 単体の地上物の出力幅（32px＝1マス。画面の横幅は約180px） |

途中経過は `ArtSource/work/`（Git管理外）に残るので、うまくいかない時はそこを見る。

## 個別のツール

### 背景 → 透過 `remove_bg.py`
```
py -3 Tools/remove_bg.py ArtSource/raw/objects -o ArtSource/work/alpha
```
| オプション | 既定 | 説明 |
|---|---|---|
| `--key` | auto | 背景色。auto=外周から自動判定 / white / magenta / 16進数 |
| `--tolerance` | 自動 | 背景とみなす幅。背景のムラから自動で決める |
| `--feather` | 24 | 輪郭をなめらかにする幅。背景色のフチは自動で取り除く |
| `--mode all/edge` | all | edge=外周から繋がった背景だけ消す（絵の内側に背景に近い色がある素材用） |

マゼンタ背景では、輪郭に残ったピンクの色かぶりも自動で取り除く（`--no-despill` で無効）。
**不透明の画像（L1の土など）には使わない。** 外周の色を背景と誤認して穴があく。

### シートの切り出し `split_sheet.py`
```
py -3 Tools/split_sheet.py ArtSource/work/alpha/grass_sheet.png -o ArtSource/work/grass --prefix grass --merge 10
```

### ドットのマス目に揃える `pixel_snap.py`
```
py -3 Tools/pixel_snap.py 入力 -o 出力 --width 64
```
| オプション | 既定 | 説明 |
|---|---|---|
| `--size WxH` / `--width W` / `--cell N` | （どれか必須） | 出力の解像度。`--cell` は「元画像のNpxを1ドットにする」 |
| `--colors` | 32 | 色数の上限。にじみが残るなら下げる（16〜24） |
| `--alpha-threshold` | 128 | 半透明のフチを透明/不透明に振り分ける境目 |
| `--keep-alpha` | – | 霧・光など半透明を残す素材用（平均で縮小） |
| `--accent R` | 0 | 目・宝石など鮮やかで明るい色が、マスのR割以上あればその色を優先する（例 0.1）。小さな赤い目が消えるのを防ぐ |
| `--keep-specks` | – | 孤立した1ドットの点を消さない（既定では消す。細い輪郭線の途切れ対策） |
| `--scale` | 1 | 確認用の整数倍拡大。**Unityに入れる素材は1のまま** |
| `--split N` | – | 揃えた画像を N×N のタイルに切り分ける（名前_r行_c列.png）。L1の大きなシームレス画像用 |

## L1（ベースの土）を大きなシームレス画像から作る
AIで1枚の大きなシームレス画像（例：1254px、1ドット≒10px）を作り、128×128ドットに揃えて32pxの16枚に分ける。背景透過はしない。
```
py -3 Tools/pixel_snap.py ArtSource/raw/ground/dirt_a.png -o Assets/assets/ground/L1_base --size 128x128 --colors 24 --split 32
```
- Unityのメニュー「Tools/地面タイル/レイヤーセットを作成」を実行すると、名前から自動で「模様モード（4×4）」になり、元の並び順で敷き詰められる。
- 差分を増やすときは、**端（上下左右の外周）が同じ**別の画像を `dirt_b` として同様に分割する。模様1枚分（4×4マス）ごとにランダムで使い分けられる。
- 分割タイルと通常のタイルを同じフォルダに混ぜない。
- 草など細かい色が平均で消える素材は、Pillowの最も近い画素での縮小（`Image.NEAREST`）で128×128にしてから分割する（岸辺の土 `ground_shore` はこの方法。`pixel_snap.py` だと草の緑が消えた）。
  `python3 Tools/make_l1.py 元画像 出力フォルダ 名前` で同じことができる（1章の砂浜・畑・石畳・土の道の L1 はこれで作った）。

## 大きさの目安（PPU 32、32px＝1マス、画面の横幅≒5.6マス）
| 種類 | 現在の値 |
|---|---|
| L2 草・苔 / L3 下草 / L4 根 | 元画像9px＝1ドット（6〜64px） |
| 巨木 | 幅128（4マス） |
| 広葉樹・枯れ木 | 幅96（3マス） |
| 倒木 | 幅88 |
| シダの茂み | 幅72 |
| 大岩 | 幅64 |
| キノコ・小石・花 | 幅32〜40 |
| 0章 封印跡：船の残骸 / 魔法陣（story/） | 幅160 |
| 0章 封印跡：倒れた石柱 | 幅112 |
| 0章 封印跡：祠 / 流木 / 石柱 / フジツボの岩 / 鎖 / 魚の骨 / 街灯 | 幅72〜44 |
| 0章 封印跡：地面（L1 塩の割れ地、L2 塩、L3 枯れ海藻、L4 貝殻・砂紋・干上がった水たまり） | 森と同じ（L1 128×128を4×4分割、他は9px＝1ドット） |
| 敵（魔物化した姿） | 元画像16px＝1ドット（約50×60px）。`accent=0.1` で目を残す |

## 部品に分けた敵 `build_enemy_parts.py`
上の段に組み上げた見本、下の段に部品を並べたシート（マゼンタ背景）から、動かせる部品を作る。
```
python3 Tools/build_enemy_parts.py Tools/enemy_parts/patrol_guard.json
```
レシピ（`Tools/enemy_parts/<名前>.json`）に、部品の名前・役割（head/body/shoulder/hand/skirt/hang）・見本の上での置き場所（中心 cx・上端 top。layout_height ドットの見本で書くと、height を変えても位置が合う）・描く順を、シートの左からの順に書く。使わない部品は "skip": true。灯りを入れる部品（ランタンなど）は "glow": true（ガラスを黄色く塗り、`<部品>_keep.png` を作る）。部品の中の小さな穴は自動で埋める。
置き場所（cx・top）を書かない部品は、大きさから自動で並べる（頭は胴から head_lift ドット（既定2）浮かせる。頭→胴→上腕（arm）→手（hand）→肩当て→腰の小物。dx・dy で少しずらせる）。シートに描かれた武器は "weapon": true で `Assets/assets/weapons/<名前>_00.png` に保存する（釣り竿）。本当の色で残すだけの部品は "keep": true（水晶玉）。
出力は `Assets/assets/enemies/<名前>/`（組み上げた姿・parts/・layout.json）。Unity で「Tools/敵/部品の見た目を取り込む」を実行する。

## 脅威D（名もなき民）`build_nameless.py`
ボス以外の敵の頭と胴を、ちがう敵どうしで組み合わせた見た目を作る（12通り、0.85倍、頭と胴だけ。腕・小物・武器なし）。部品のレシピを変えたら作り直す。
```
python3 Tools/build_nameless.py
```

## 仮スプライト `make_placeholders.py`
```
py -3 Tools/make_placeholders.py          # 無いものだけ作る（本番素材のあるフォルダには作らない）
py -3 Tools/make_placeholders.py --force  # 作り直す
```

## 生成時の注意
- 背景はマゼンタ（#FF00FF）の単色。素材自体にマゼンタ・ピンク系の色を使わない。
- 地上物・地面の装飾は「斜め上から見た絵」。L2/L3は回転させず、左右反転だけで使い回す。
- 地面タイル（L1）はシームレス（上下左右がつながる絵）で生成する。

## 武器・スキル・刻印の一覧（docs/ROLES.xlsx）
- `roles/build_roles_base.py`：今ある物の数値のシート（ファイルを作り直す）
- `roles/build_roles_plan.py`：12章までの計画のシート（候補・敵の割り振り・刻印石・ボスの上位版）
- 順に実行する。増やした時は表に足して実行。エクセルを手で直した時は、先にスクリプトの値も直す（上書きされるため）
