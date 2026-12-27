# スキルの絵の生成プロンプト（章ごとに 1 枚でまとめて作る）

決まりは `docs/SKILL_ICON_PLAN.md`。**1 枚に 1 章分をまとめて生成する**（1 個ずつ作ると、また作風がばらける）。
俯瞰の文は入れない（ボタンの印なので。立ち姿・置き物とは別）。
下絵と前の絵の見本＝`Tools/skill_icons/guides_color.py`、形の点の並び＝`Tools/skill_icons/shapes.py`。
並び：化かし・幻猪の突進・脱兎・黒羽の群れ／星降り・群猟・荒熊の怒り・号令／祈りの灯・半魔の目覚め・獣使いの笛・（空き）
没：木彫りの札・月夜の影絵（2026-12-26 開発者「木の枠じゃなくて、前みたいなカラフルなわかりやすいイラストを中心にしたい」）

## 1 章のスキルの絵 カラフル（4×3）
見る所：①親指の大きさに縮めても何か分かるか　②11 個の大きさ・縁の線・光の向き・描き込みがそろっているか　③1 個ごとに主な色が違い、すぐ見分けられるか　④火の粉やきらめきが散らばっていないか　⑤丸い台・枠・背景が付いていないか　⑥片角が 1 本だけか
見本：ArtSource/raw/ch1/pose/skill_icons_c_guide.png, ArtSource/raw/ch1/pose/skill_icons_c_ref.png
→ `ArtSource/raw/ch1/skill_icons_c.png`
```
Pixel art skill icon sheet for a dark fantasy mobile game, horizontal image on a flat magenta (#FF00FF) background: a grid of 4 columns and 3 rows of equal cells, 11 colorful illustrations, one per cell, the last cell (bottom right) stays empty magenta. Every illustration has the same visual size and is centered in its cell, with wide magenta gaps between them.
IMAGE 1 is a rough color plan. It defines which subject is in which cell, its direction, and its main colors. Keep the order, the directions and the colors, but redraw every subject as a beautiful finished illustration: the flat polygons are only placeholders, make the anatomy natural, dynamic and powerful. IMAGE 2 shows the old icons of this game (top two rows) and its wild beasts (bottom row). Keep the vivid, painted, colorful pixel feeling of the old icons, but make this set simpler, bolder and much more unified than they are. Do not copy their compositions.
ONE FAMILY: all 11 look painted by the same artist on the same day. Same dark outline (deep brown-black, never pure black) of the same thickness around every subject, same light from the top-left, same bright rim on the upper left edge, same deep cool shadow on the lower right, 5 to 6 flat tones for each material, same amount of detail.
READABLE: this is shown at thumb size on a phone. Big strong silhouette first, one clear subject, high contrast inside the subject, detail only where it helps. The magic effect stays attached to the subject as one or two big simple shapes with clean edges, never scattered into small pieces.
COLORFUL: each icon has its own main color, so the player can tell them apart at a glance.
Row 1, left to right:
1. FOX TRICK, main color orange: the head and chest of a sly red fox looking at us with narrowed eyes and a faint smile, big ears, one pale-blue ghost flame on each side of it.
2. PHANTOM BOAR, main color ice blue: a big wild boar made of pale blue spirit light, charging to the right with its head lowered, bristling mane streaming back, long curved white tusk, one white eye, two broad streaks of blue light behind it.
3. RUNNING HARE, main color cream and fresh green: a wild hare leaping to the right at full stretch, long ears laid back, alert eye, one broad curved ribbon of green wind under and behind it.
4. BLACK FEATHERS, main color violet: a crow with its wings spread wide, seen from the front, dark blue-violet feathers with bright violet rims, two glowing pale violet eyes. Its shape must be clearly visible on a dark background.
Row 2, left to right:
5. FALLING STAR, main color gold and blue-violet: one big shining golden star falling down to the left, with one broad blue-violet tail of light behind it.
6. PACK HUNT, main color steel blue: the head of a grey wolf from the front, staring with ice-blue eyes, teeth slightly bared, and the heads of two more wolves in darker blue-grey close behind it on both sides.
7. BEAR RAGE, main color brown and hot orange: a massive bear paw with shaggy brown fur and long pale claws striking down to the right, leaving three broad glowing orange claw marks.
8. RALLY, main color warm yellow and steel: a shining knight's sword standing upright, point down, in front of a golden sun with short pointed rays. A family crest of a village chief.
Row 3, left to right:
9. PRAYER LIGHT, main color warm amber: an old iron hand lantern with one big calm amber flame inside, its light glowing on the metal, a soft simple halo behind it.
10. HALF-DEMON AWAKENING, main color purple: a face from the front, split by a jagged glowing violet crack. The left half is a calm boy with his eye closed, light skin and brown hair. The right half is a dark purple demon with one glowing violet eye, and one single curved horn grows from this side only. Exactly ONE horn.
11. BEAST CALLER'S HORN, main color ivory and leaf green: a curved ivory animal horn used as an instrument, bound with two brown leather bands, its opening to the upper right, two broad curved waves of leaf-green light coming out of it.
Crisp square pixels of one single size, as if each illustration were about 74 pixels wide. Hard clean edges against the magenta.
NOT cute, not a toy, not a 3D render, no smooth gradients, no blur, no wooden board, no carving, no round medallion, no plate, no frame, no ring, no background scenery, no sparks, no embers, no glitter, no scattered particles, no smoke, no dust clouds, no magic circles, no letters, no runes, no text, no numbers, no drop shadow. All violet and purple is bluish, never pink or magenta, and no pink tint on the edges.
```
