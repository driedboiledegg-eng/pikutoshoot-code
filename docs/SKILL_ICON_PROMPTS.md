# スキルの絵の生成プロンプト（章ごとに 1 枚でまとめて作る）

決まりは `docs/SKILL_ICON_PLAN.md`。**1 枚に 12 個まとめて生成する**（1 個ずつ作ると、また作風がばらける）。4×3 の 12 番目は何も描いていない台（後でスキルが増えた時の背景に使う）。
俯瞰の文は入れない（紋章のように正面から見る印なので。立ち姿・置き物とは別）。
下絵と質感の見本＝`Tools/skill_icons/guides.py`、形の点の並び＝`Tools/skill_icons/shapes.py`。
並び：化かし・幻猪の突進・脱兎・黒羽の群れ／星降り・群猟・荒熊の怒り・号令／祈りの灯・半魔の目覚め・獣使いの笛・台だけ

## 1 章のスキルの絵 A 木彫りの札（4×3）
見る所：①12 個の背景・線の太さ・光の向きがそろっているか　②親指の大きさに縮めても何か分かるか　③光は青だけか（赤・橙・紫が無いか）　④輪や枠が描かれていないか　⑤彫った跡が見え、つるつるの木の置物になっていないか
見本：ArtSource/raw/ch1/pose/skill_icons_a_guide.png, ArtSource/raw/ch1/pose/skill_icons_ref.png
→ `ArtSource/raw/ch1/skill_icons_a.png`
```
Pixel art icon sheet for a dark fantasy mobile game, horizontal image on a flat magenta (#FF00FF) background: a grid of 4 columns and 3 rows, 12 round medallions of exactly the same size, evenly spaced, nothing touching or crossing the edge of its circle, wide magenta gaps between them. No frame or ring around the circles: the game adds its own wooden ring.
IMAGE 1 is a rough layout sheet. It defines the position and size of every circle, which subject is in which circle, its direction and its silhouette. Keep the order and the silhouettes, but redraw every subject beautifully: the flat polygons are only placeholders, the anatomy must become natural and powerful. IMAGE 2 shows finished art of the same game: the wooden frame that will surround these icons, an old carved wooden sword, and the wild beasts (black faces, small white eyes, shaggy fur). Match its pixel size, rough hand-made feeling and muted colors. Do not copy its objects.
Material: every medallion is a round disc of dark old oak board with fine horizontal grain and a few cracks. The subject is CARVED in low relief from paler wood on the same board, like a hand-made village charm: visible chisel cuts, slightly uneven edges, worn high points that shine bone-white, deep dark cuts in the shadows. Fur and feathers are shown by rows of chisel strokes. Colors: dark brown #2B1B10 to #49301C for the board, #80562F to #DCB67C for the carving, bone white #FFF6DD for eyes, tusks and claws. The blue magic light is painted into the carved grooves and glows softly.
One subject per circle, big, filling about 80 percent of the circle, readable at thumb size on a phone: a strong simple silhouette first, detail only inside it. All 12 circles look like one set made by the same hand on the same day: same background, same material, same light from the top-left, same line weight, same few colors. The bottom center of each circle is covered by a small number plate in the game: keep nothing important there.
The ONLY bright color is the magic light: pale icy blue flame (#6FB8DC to #C4EEFC with a white core), used in small amounts. It is the same blue in every circle.
Row 1, left to right:
1. The face of a sly fox from the front, narrow white eyes, big pointed ears, one small blue ghost flame floating on each side.
2. A wild boar charging to the right with its head lowered, bristling mane swept back, black face, one white eye, long curved ivory tusk.
3. A wild hare leaping to the right at full stretch, long ears laid back, black face, one white eye, three thin blue streaks trailing behind it.
4. A crow seen from the front with its wings spread wide and long ragged feathers hanging down, black head, two tiny white eyes.
Row 2, left to right:
5. A star falling down to the left with a broad blue tail of light, a few tiny cross-shaped stars around it.
6. The head of a wolf from the front, staring, black muzzle, white eyes, and the heads of two more wolves half hidden behind it on both sides with one white eye each.
7. The print of a huge bear paw with five long pale claws, torn by three slanting blue claw marks.
8. A sword standing upright, point down, in front of a round sun with short pointed rays. The blade glows blue. A family crest of a village chief.
Row 3, left to right:
9. An old hand lantern with a small steady blue flame inside and short soft rays on both sides.
10. A cracked face mask from the front: the left half is a calm young human face with a closed eye, the right half is dark with one glowing white eye, and a single curved blue horn grows only from the right side. A thin glowing blue crack runs between the halves. Exactly ONE horn.
11. A curved animal horn used as a musical instrument, bound with two leather bands, its opening to the upper right, two curved blue waves of sound coming out of it.
12. An empty medallion: only the background material, no subject at all.
Crisp square pixels of one single size, as if each circle were about 74 pixels wide, 4 to 5 flat tones per material, dark outline around the subject.
NOT cute, not cartoon, not glossy, no smooth gradients, no 3D render, no sparkles, no embers, no smoke, no dust, no magic circles, no letters, no runes, no text, no numbers, no red, no orange, no purple, no gold shine, no ring or border, no drop shadow on the magenta, no pink or magenta tint inside the circles.
```

## 1 章のスキルの絵 B 月夜の影絵（4×3）
見る所：①12 個の背景・線の太さ・光の向きがそろっているか　②親指の大きさに縮めても何か分かるか　③光は青だけか（赤・橙・紫が無いか）　④輪や枠が描かれていないか　⑤影の周りに月が見え、真っ黒なかたまりになっていないか
見本：ArtSource/raw/ch1/pose/skill_icons_b_guide.png, ArtSource/raw/ch1/pose/skill_icons_ref.png
→ `ArtSource/raw/ch1/skill_icons_b.png`
```
Pixel art icon sheet for a dark fantasy mobile game, horizontal image on a flat magenta (#FF00FF) background: a grid of 4 columns and 3 rows, 12 round medallions of exactly the same size, evenly spaced, nothing touching or crossing the edge of its circle, wide magenta gaps between them. No frame or ring around the circles: the game adds its own wooden ring.
IMAGE 1 is a rough layout sheet. It defines the position and size of every circle, which subject is in which circle, its direction and its silhouette. Keep the order and the silhouettes, but redraw every subject beautifully: the flat polygons are only placeholders, the anatomy must become natural and powerful. IMAGE 2 shows finished art of the same game: the wooden frame that will surround these icons, an old carved wooden sword, and the wild beasts (black faces, small white eyes, shaggy fur). Match its pixel size, rough hand-made feeling and muted colors. Do not copy its objects.
Material: every medallion is the same night in a deep forest: a large pale moon (#B7CDB6, a little lighter in its upper left) fills most of the circle, with dark teal-green darkness (#1B3536 to #0C181B) around its rim. The subject stands in front of the moon as a painted dark shape, nearly black (#0A0D10 to #222C33), with a thin cold rim of moonlight (#4F6A72 to #7FA0A4) along its upper left edge that shows the fur, the feathers, the metal or the wood. Inside the dark shape only a few quiet planes of light, so that it still has volume. Eyes, tusks and claws are pale white. Eerie, silent, like an old tale told at night. The moon must stay visible around every silhouette.
One subject per circle, big, filling about 80 percent of the circle, readable at thumb size on a phone: a strong simple silhouette first, detail only inside it. All 12 circles look like one set made by the same hand on the same day: same background, same material, same light from the top-left, same line weight, same few colors. The bottom center of each circle is covered by a small number plate in the game: keep nothing important there.
The ONLY bright color is the magic light: pale icy blue flame (#6FB8DC to #C4EEFC with a white core), used in small amounts. It is the same blue in every circle.
Row 1, left to right:
1. The face of a sly fox from the front, narrow white eyes, big pointed ears, one small blue ghost flame floating on each side.
2. A wild boar charging to the right with its head lowered, bristling mane swept back, black face, one white eye, long curved ivory tusk.
3. A wild hare leaping to the right at full stretch, long ears laid back, black face, one white eye, three thin blue streaks trailing behind it.
4. A crow seen from the front with its wings spread wide and long ragged feathers hanging down, black head, two tiny white eyes.
Row 2, left to right:
5. A star falling down to the left with a broad blue tail of light, a few tiny cross-shaped stars around it.
6. The head of a wolf from the front, staring, black muzzle, white eyes, and the heads of two more wolves half hidden behind it on both sides with one white eye each.
7. The print of a huge bear paw with five long pale claws, torn by three slanting blue claw marks.
8. A sword standing upright, point down, in front of a round sun with short pointed rays. The blade glows blue. A family crest of a village chief.
Row 3, left to right:
9. An old hand lantern with a small steady blue flame inside and short soft rays on both sides.
10. A cracked face mask from the front: the left half is a calm young human face with a closed eye, the right half is dark with one glowing white eye, and a single curved blue horn grows only from the right side. A thin glowing blue crack runs between the halves. Exactly ONE horn.
11. A curved animal horn used as a musical instrument, bound with two leather bands, its opening to the upper right, two curved blue waves of sound coming out of it.
12. An empty medallion: only the background material, no subject at all.
Crisp square pixels of one single size, as if each circle were about 74 pixels wide, 4 to 5 flat tones per material, dark outline around the subject.
NOT cute, not cartoon, not glossy, no smooth gradients, no 3D render, no sparkles, no embers, no smoke, no dust, no magic circles, no letters, no runes, no text, no numbers, no red, no orange, no purple, no gold shine, no ring or border, no drop shadow on the magenta, no pink or magenta tint inside the circles.
```

