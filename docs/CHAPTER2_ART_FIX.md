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

## 2. 浅瀬の弓長（4 面の中ボス）

今の絵（`ArtSource/raw/enemy_parts/elf_bow_captain_sheet.png`）は描き込みが細かすぎる（長い髪・小さな葉がたくさん・羽根飾り）。36 ドットに縮めると、髪が頭から離れて浮き、葉が点になって体の形が崩れる（2026-12-10 開発者「弓長やっぱり崩れてる」）。
うまく取り込めているエルフの弓兵（`elf_archer_sheet.png`）と同じ形（頭が大きめの小柄な体・フードの中の顔は影）にそろえ、長である印は「大きな形」で出す：深い緑のフード付きマント＋金の縁取り、肩にかかる大きな葉の形の短い外套（葉は大きく少なく）、フードに白い羽根 1 本、革の籠手。長い髪は描かない。部品の切り方は今と同じ（頭・胴・上腕 2・手 2・腰の小物＝矢筒）。武器は描かない。

見本：ArtSource/raw/enemy_parts/elf_bow_captain_sheet_v2.png, ArtSource/raw/enemy_parts/elf_archer_sheet.png
→ `ArtSource/raw/enemy_parts/elf_bow_captain_sheet.png`（今の絵は `elf_bow_captain_sheet_old.png` に残す）

```
Pixel art game sprite sheet on a flat magenta (#FF00FF) background, 16-bit era, crisp 1-pixel dark outlines, front view slightly from above, no text, no weapon in the hands. Same proportions and style as the reference elf archer: a slim, lean adult figure about three heads tall, narrow shoulders, thin arms and legs, slim boots, the face hidden in the deep shadow of the hood (a plain black void, no eyes, no face drawn). Serious and grim, NOT cute: not chibi, not a toy or mascot, no squat round body, no oversized round boots or fists. Rustic hand-made gear, worn and weathered: faded muted dark colors (dull moss green, dark brown, dull tarnished gold), frayed cloth edges, scuffed leather, dim light from the upper left, no shiny or glossy surfaces, no sparkles. Densely textured but with BIG clear shapes that still read when shrunk to 36 pixels tall: no long hair, no tiny scattered leaves, no thin dangling strands.
The character is the captain of the elf archers who guards a river ford: a deep green hooded cloak with a thin gold trim, a short shoulder mantle made of a few large overlapping leaf shapes, one white feather tucked into the side of the hood, a dark leather vest with a belt, leather bracers, brown boots.
Top row (centered): the fully assembled character, standing, arms slightly out to the sides, empty hands closed as if gripping something. The arms are cut at the ELBOW so they can bend: the upper arm part ends at the elbow, the forearm part starts at the elbow and ends in the closed fist.
Bottom row, left to right, each part separated by wide gaps, parts must not touch:
1. head: the deep green hood with gold trim, pointed elf ears sticking out, one white feather, the face a black void
2. torso: the leaf-shaped shoulder mantle over a dark leather vest and belt, the cloak hanging behind
3. upper arm (pointing down), shoulder to elbow only: the green sleeve, ending at the elbow
4. upper arm (mirror of 3)
5. forearm with hand (pointing down), elbow to fist: the leather bracer and the leather-gloved hand, closed
6. forearm with hand (mirror of 5)
7. a leather quiver full of white-fletched arrows, with a small gold leaf clasp
```


## 3. エルフの王子の分身（12 面のボス）

今の絵（`ArtSource/raw/enemy_parts/elf_prince_clone_sheet.png`）は、腰まである長い髪・透けてひらひらした何枚もの衣・光の粒で、42 ドットに縮めると形が崩れ、人に見えない（2026-12-15 開発者「見た目が人間離れしすぎです」。顔の黒い所の下に髪の束が首のように伸び、顔が浮いて見える）。
エルフの弓兵・弓長と同じ形（頭が大きめのがっしりした体・フードの中の顔は影）にそろえ、王子である印は「大きな形」で出す：白いフード付きの短いマント＋金の縁取り、フードの上に金と若葉の葉冠、白と深い緑の上着に金の帯、胸に翠玉の首飾り（腰の小物）。長い髪・透けた布・光の粒は描かない。部品の切り方は今と同じ（頭・胴・上腕 2・手 2・腰の小物＝翠玉の首飾り）。武器は描かない（曙光の王弓を持たせる）。

見本：ArtSource/raw/enemy_parts/elf_prince_clone_sheet_v2.png, ArtSource/raw/enemy_parts/elf_bow_captain_sheet_v2.png
→ `ArtSource/raw/enemy_parts/elf_prince_clone_sheet.png`（今の絵は `elf_prince_clone_sheet_old.png` に残す）

```
Pixel art game sprite sheet on a flat magenta (#FF00FF) background, 16-bit era, crisp 1-pixel dark outlines, front view slightly from above, no text, no weapon in the hands. Same proportions and style as the reference elf archers: a slim, lean adult figure about three heads tall, narrow shoulders, thin arms and legs, slim boots, the face hidden in the deep shadow of the hood (a plain black void, no eyes, no face drawn). Serious and grim, NOT cute: not chibi, not a toy or mascot, no squat round body, no oversized round boots or fists. Rustic hand-made gear, worn and weathered: faded muted dark colors (aged off-white like old linen, dull deep green, dull tarnished gold), frayed cloth edges, scuffed leather, dim light from the upper left, no shiny or glossy surfaces, no sparkles. Densely textured but with BIG clear shapes that still read when shrunk to 42 pixels tall: no long hair, no flowing see-through fabric, no glowing particles, no tiny scattered leaves, no thin dangling strands.
The character is a young elf prince, a royal archer: a short white hooded cloak with a gold trim, a circlet of gold and fresh green leaves worn on top of the hood, pointed elf ears sticking out of the hood, a white and deep green tunic with a gold sash, a large emerald pendant on a gold chain on the chest, green sleeves with white-and-gold bracers, white leather boots. Noble and calm, clearly a person, not a ghost.
Top row (centered): the fully assembled character, standing, arms slightly out to the sides, empty hands closed as if gripping something. The arms are cut at the ELBOW so they can bend: the upper arm part ends at the elbow, the forearm part starts at the elbow and ends in the closed fist.
Bottom row, left to right, each part separated by wide gaps, parts must not touch:
1. head: the white hood with gold trim and the gold leaf circlet on top, pointed elf ears, the face a black void
2. torso: the white and deep green tunic with the gold sash, the short white cloak hanging behind the shoulders
3. upper arm (pointing down), shoulder to elbow only: the green sleeve, ending at the elbow
4. upper arm (mirror of 3)
5. forearm with hand (pointing down), elbow to fist: the white-and-gold bracer and the white leather-gloved hand, closed
6. forearm with hand (mirror of 5)
7. the large emerald pendant in a gold leaf setting on a short gold chain
```

取り込み：`python3 Tools/build_enemy_parts.py Tools/enemy_parts/elf_prince_clone.json` → Unity の「Tools/敵/部品の見た目を取り込む」。

## 4. スキルのアイコン（光の鎖・楔の結界・払いの護衛）

今はコードで描いた仮の絵（光の鎖）と、ほかのスキルのアイコンを借りている（楔の結界＝樹の帳・払いの護衛＝葉の守り）。2 章のほかのアイコン（`ch2_skills_d.png` の 4 つ）と同じ描き方：枠なし・絵と光の効果だけ・約 70 ドット。

見本：Assets/assets/skills/icons_ch2/ForestGrace.png, Assets/assets/skills/icons_ch2/ArrowRain.png
→ `ArtSource/raw/skills/ch2_skills_e.png`

```
Pixel art skill icon sheet on a flat magenta (#FF00FF) background, 16-bit era, crisp outlines, dynamic emblem-like icons without frames, each about 70x70 pixels, wide gaps between icons, no text. Same drawing style, palette and size as the attached reference icons: muted yellow-green and dull gold, densely detailed, light glows softly like haze, no neon colors, no bright lens-flare stars or sparkles.
1. Light Chain: a jagged chain of pale yellow-green light zigzagging between four small dull-gold seeds of light, like lightning jumping from target to target, soft haze at each point
2. Wedge Ward: three slender sapling wedges (pale wood with a few fresh leaves) driven into the ground at the corners of a triangle, a glowing green triangular barrier of leaf-shaped light connecting them
3. Sweeping Guard: a large golden greatsword swinging in a wide arc, a bright golden crescent trail behind the blade, a few light leaves scattered by the sweep
```
置いたら：アイコンは `Assets/assets/skills/icons_ch2/LightChain.png`・`WedgeWard.png`・`GuardParry.png` にする（こちらで切り出して差し替える）。

★ 2026-12-20 1 回目（弓長・王子・アイコン）は可愛すぎた（開発者「ちょっと可愛らしすぎる」）。プロンプトに「見本と同じずんぐりした体・大きな頭」と書いたのが原因で、見本の弓兵（細身・3 頭身ほど・使い古した布）より背が低く丸く、色も鮮やかで新品のようになった。§2・§3 を「細身の大人・3 頭身・可愛くしない・くすんだ使い古しの色」に、§4 を「くすんだ黄緑と鈍い金・光は煙るように・ネオンやキラキラ無し」に直した。払いの護衛（剣）は今の絵でも良い。

★ 2026-12-20 2 回目（弓長・王子・アイコン）は良くなった（細身・くすんだ色）。アイコンはこれで取り込んだ（`ch2_skills_e.png` → `icons_ch2/LightChain`・`WedgeWard`・`GuardParry`）。
弓長・王子は、武器を使う動きに合わせて **腕をひじで分けて** 描き直す（開発者「作り直すのはボスだけ」）：二の腕（肩→ひじ）と、前腕＋こぶし（ひじ→こぶし）。2 回目の絵は `_v2` に残し、見本にした。部品の役は今と同じ（二の腕＝arm・前腕＝hand。手はひじを中心に回る）。

★ 2026-12-20 3 回目（ひじで分けた弓長・王子）を取り込んだ（`build_enemy_parts.py`・レシピに `"elbow": true`・`hand_overlap` 2）。Unity は「Tools/敵/部品の見た目を取り込む（2章の弓長・王子の分身）」。
