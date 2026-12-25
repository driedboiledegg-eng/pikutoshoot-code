# コードで描く敵の、衣装の元絵（2026-12-25）

敵はコードで描く（`docs/WORLD_DECISIONS.md`「脅威度ごとの作り込み」）。その前に衣装のイメージを絵で決め、コードはその絵に合わせる。
- ボス：開発者が絵を共有する（自分の絵・生成した絵のどちらでも）。雑魚：種族ごとにまとめて作る
- 弓長と弓兵は先にコードで描いたので、下の 2 枚は**衣装をもっと良くしたい時だけ**作る。出来た絵に合わせてコードを直す

## エルフの部下 3 体：斥候・槍衛士・見習い術士（2026-12-25。衣装は案）
上の段＝ふだんの姿（生き物や草に見える）、下の段＝武器を使う姿（人だと分かるが、着た物は外さない）。

| 敵 | 初めに見える形 | そう見える所（人としての理由） | 武器 |
|---|---|---|---|
| 斥候 | 中腰で走るイタチ | 後ろへ長く垂れた頭巾の先＝尾（濡れた髪をまとめる袋）・口元の白い布＝白いのど（息を隠す）・細い茶の上着 | 梢の短弓 |
| 槍衛士 | 立っている葦の束 | 背負って肩から立てた葦＝葦むら（岸に隠れて待つ）・背の高い襟・足元まで垂れた葦 | 粗末な槍（束の 1 本に見える） |
| 見習い術士 | キノコ | 広い樹皮の笠＝かさ（雨と日よけ）・足まで隠れる白っぽい衣＝柄（師のお下がりで大きすぎる） | 宿木の杖 |

見る所：3 体が影の形だけで見分けられるか／同じ村の装いに見えるか／顔が影に隠れているか。1 体だけ気に入らない時は、その体だけ作り直せばよい

見本：ArtSource/raw/figures/pose/elf_outer_ring.png
→ `ArtSource/raw/figures/elf_outer_ring_sheet.png`
```
Pixel art character design sheet on a flat magenta (#FF00FF) background: a grid of 3 columns and 2 rows of equal square cells, one full-body figure per cell, nothing touching or crossing the cell edges. Rich, densely detailed 16-bit pixel art with large clearly visible square pixels, a dark 1-pixel outline, strong light from the top-left, deep shadows, muted natural colors.
The attached image shows two people of the same village (a tall captain in a reed cloak, and a young watchman in a straw coat, crouching and shooting) and, on the right, the three weapons to use: a crooked white-branch bow with moss and small leaves, a crude wooden spear with a rag tied near the head, and a gnarled staff with mistletoe growing around its head. Match the pixel size, outline, camera angle and home-made clothing of those people. Copy the weapon designs, sized naturally for the person holding them.
Three different elves who guard a river ford. Each looks like an animal or a plant at first glance, but is a real person in handmade clothes of reed, straw, bark and undyed cloth: no animal ears, no fur growing from the body, no animal feet, no real tail. Every one wears one off-white knotted cloth strip, the mark of the watch. Every face is hidden in shadow. All face left and slightly toward the viewer, three-quarter view seen from a little above. The three silhouettes must be clearly different: low and long, tall and narrow, wide on top.
Column 1, the SCOUT, reads as a weasel: slim, bent low while running on two legs; a narrow warm-brown jacket; a close hood whose long thin end trails far behind (reads as a tail); the off-white strip wrapped over the mouth and throat; bark-wrapped forearms and shins; soft shoes. Weapon: the crooked white-branch bow.
Column 2, the SPEAR GUARD, reads as a clump of river reeds: sturdy, standing straight and still; tall bundles of grey-green reeds tied upright on the back and shoulders, rising above the head with a few brown cattail heads; a high reed collar hiding the face; long reeds hanging to the shins; the off-white strip tied around the bundle at the chest. Weapon: the crude spear, hidden upright among the reeds like one more stem.
Column 3, the APPRENTICE MAGE, reads as a mushroom: short and slight; a very wide shallow hat of layered brown bark with a little moss on top; a pale plain robe far too large, hiding hands and feet, damp and dark at the hem; one leaf-shaped green clasp too big for the wearer; the off-white strip hanging from the hat as a chin tie. Weapon: the mistletoe staff.
Top row: each one at rest, almost mistaken for the animal or plant, the weapon hardly noticeable. Column 1 runs low, column 2 stands motionless, column 3 stands with the hat tilted down.
Bottom row: the same three, same clothes, in the moment of attack. Column 1 stops, half stands and draws the bow, aiming down and to the left; column 2 steps forward as the reeds part and thrusts the spear down and to the left; column 3 lifts the hat a little and raises the staff, a faint smoky green-white glow under the brim.
Quiet, wary, solemn. NOT cute, no big heads, no chibi, no cartoon shine, no sparkles, no text, no labels, no grid lines, no ground, no shadow on the ground.
```

## 弓長の基準
見本：ArtSource/raw/figures/pose/heron_base.png
→ `ArtSource/raw/figures/heron_base.png`
```
Pixel art game character, full body, on a flat magenta (#FF00FF) background. Use the attached image as the exact guide for pose, proportions, facing direction and camera angle, and redraw it as rich, densely detailed 16-bit pixel art with large clearly visible square pixels (the character is about 95 pixels tall), a dark 1-pixel outline, strong light from the top-left, deep shadows, muted natural colors.
A tall thin elven watch captain wrapped in reeds, who looks like a grey heron at first glance. He is a real person in clothes, never a bird: no feathers growing from the body, no bird feet, no real beak. Facing left and slightly toward the viewer, three-quarter view seen from a little above, standing on one leg with the other foot raised.
Clothes: a close-fitting pale birch-bark hood with a long narrow pointed visor (reads as a beak) and two thin black cords trailing from the back (read as a crest); a chest ornament of hanging pale reed plumes; one small green leaf-shaped clasp; a shoulder cape edged with a row of found white feathers; a long cloak of woven grey-green reeds, ragged and dark with water at the hem, weighted with small tied pebbles; four cloth strips at the hip, three off-white and one golden brown; birch-bark leggings tied with cord below the knees; simple dark shoes.
The face is hidden in the shadow under the hood. A very long pale whitewood bow is carried on the back. Calm, still, watchful, solemn. NOT cute, no big head, no chibi, no cartoon shine, no sparkles, no text, no ground, no shadow on the ground.
```

## 弓兵の基準
見本：ArtSource/raw/figures/pose/archer_base.png
→ `ArtSource/raw/figures/archer_base.png`
```
Pixel art game character, full body, on a flat magenta (#FF00FF) background. Use the attached image as the exact guide for pose, proportions, facing direction and camera angle, and redraw it as rich, densely detailed 16-bit pixel art with large clearly visible square pixels (the crouching character is about 45 pixels tall), a dark 1-pixel outline, strong light from the top-left, deep shadows, muted natural colors.
A young elven river watchman crouching low under a short straw raincoat, who looks like a sitting duck at first glance. He is a real person in clothes, never a bird: no feathers, no bird feet, no real beak. Facing left and slightly toward the viewer, three-quarter view seen from a little above.
Clothes: a round grey-green cloth hood with a short flat birch-bark visor (reads as a duck bill); one off-white cloth strip knotted around the neck (reads as a white collar); a short coat of overlapping rows of dry straw, round and thick, its knotted end sticking up behind (reads as a tail); plain dark trousers; straw sandals. The face is hidden in the shadow under the hood. A crude short bow made from a crooked branch is held low, half hidden under the straw coat.
Quiet, wary, holding his breath. NOT cute, no big head, no chibi, no cartoon shine, no sparkles, no text, no ground, no shadow on the ground.
```
