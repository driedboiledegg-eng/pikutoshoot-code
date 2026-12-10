# 2章の絵の直し（2026-12-09〜）

2章を仕上げながら、絵のずれを直す（作風の決まり：`docs/ART_STYLE.md`）。できた絵は置き場所に置いてもらえれば、こちらで部品に切り出して取り込む。

## 1. 鷹（敵の鷹・急降下の光の鷹）

今の鷹（`ArtSource/raw/enemy_parts/hawk_sheet.png`）は正面向きで顔が丸く、ふくろうに見える。急降下で羽ばたかせたり突っ込ませたりすると、正面の顔が目立つ。

1 回目の作り直し（2026-12-10・`ArtSource/raw/enemy_parts/hawk_v2_try1.png`）は、羽と尾はとても良いが、頭が横向き（横顔）で、突っ込む姿は正面からになった。プロンプトで「くちばしを横向きに」と頼んだのが原因。
2 回目は **真上から見下ろした背中側・左右対称・頭は画像の上を向く** にそろえる。羽・尾・色は 1 回目の絵をそのまま見本にする。突っ込む姿も真上から（ゲームでは向きを回して敵へ飛ばすので、頭が上を向いていれば良い）。部品の切り方は今と同じ（頭・体・左右の羽・尾）。

★ 2026-12-10 開発者が羽を内と外に分けたシートを描いた（`ArtSource/raw/enemy_parts/hawk_v2_sheet.png`：見本の 2 つの姿・頭・体・尾・足・右の内の羽・関節の重なり・右と左の外の羽）。左の内の羽が無いので、右の左右反転で作る（開発者）。急降下の魂の鷹に使った（`Tools/build_spirit_hawk.py`）。敵の鷹も同じ日に新しい絵にした（下）。

★ 2026-12-10 敵の鷹も新しい絵にした（開発者「a」）：`Tools/build_spirit_hawk.py` が敵の部品も作る（`assets/enemies/hawk`・12 ピクセル＝1 ドットで約 76×38。10 では画面の幅の半分ほどになり大きすぎた）。羽は内（wing）と外（wing_tip）、肩・手首の回る所（layout.json の jx・jy）。`EnemyPartsVisual` に `Role.WingTip` と `Part.joint`、`JointedWing`（急降下の魂の鷹と同じ羽ばたき）。Unity の「Tools/敵/部品の見た目を取り込む（鷹）」で鷹の Prefab に入れる。前の正面の鷹の部品（wing_l・wing_r）は消した。

★ 2026-12-10 敵の鷹は頭をプレイヤー（画面の下）へ向けた（開発者「上向きで違和感。180 度回してプレイヤー向きに」）。`Tools/build_spirit_hawk.py` の `ENEMY_FACE_DOWN` で絵と位置を 180 度回す。`EnemyPartsVisual` は頭が体より下の鳥を見分けて、羽を折る向きを逆にする（尾が上なので、外の羽は上へ折れる）。急降下の魂の鷹は今まで通り（飛ぶ向きへ回す）。

★ 2026-12-10 敵の鷹を一回り小さく（14 ピクセル＝1 ドット・約 64×31。開発者「一回り小さく」）。

見本：ArtSource/raw/enemy_parts/hawk_v2_try1.png, ArtSource/raw/enemy_parts/deer_sheet.png
→ `ArtSource/raw/enemy_parts/hawk_v2_sheet.png`

```
Pixel art game sprite sheet on a flat magenta (#FF00FF) background, 16-bit era, crisp 1-pixel dark outlines, a real animal drawn naturally, no text. Rustic, densely detailed 16-bit pixel art with dark warm colors and strong light from the upper left, matching the reference images. Keep the feathers, colors, wing shapes and tail of the first reference image exactly; only the viewing angle changes.
Camera: looking straight down from directly above the flying bird, like a top-down game camera. We see only the bird's back: never its face, throat, belly or legs. The bird is perfectly left-right symmetric and its head points straight up toward the top of the image.
Top row (centered): the hawk from directly above, wings spread wide, tail fanned. The head is seen from above: a narrow brown crown, the hooked yellow-grey beak tip pointing straight up, the eyes only as tiny glints on both sides of the head under a pale brow stripe.
Second row (centered): the same hawk from directly above in a fast dive, wings folded back tight along the body into an arrowhead shape, head pointing straight up, tail closed into a narrow point. No legs, no talons.
Bottom row, left to right, separated by wide gaps, parts must not touch: 1. head from above, beak pointing straight up, symmetric, 2. back and body from above, no legs, 3. wing (left side of the image), 4. wing (right side of the image), 5. fanned tail from above.
```
