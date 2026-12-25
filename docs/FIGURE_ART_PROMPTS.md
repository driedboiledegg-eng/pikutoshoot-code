# コードで描く敵の、衣装の元絵（2026-12-25）

敵はコードで描く（`docs/WORLD_DECISIONS.md`「脅威度ごとの作り込み」）。その前に衣装のイメージを絵で決め、コードはその絵に合わせる。
- ボス：開発者が絵を共有する（自分の絵・生成した絵のどちらでも）。雑魚：種族ごとにまとめて作る
- 弓長と弓兵は先にコードで描いたので、下の 2 枚は**衣装をもっと良くしたい時だけ**作る。出来た絵に合わせてコードを直す

## 弓長イスカの作り直し：3 案の見比べ（2026-12-25。開発者「ボスらしさが少ない」）
上の段＝ふだんの姿、下の段＝弓を引く姿。3 案とも鷺に見え、脚は長い裾で隠す。気に入った案を 1 つ選ぶ（混ぜてもよい）。選んだ後に、その案だけの基準の絵を作る。

| 案 | 大きな形 | ボスらしさ | 物語とのつながり |
|---|---|---|---|
| A 翼の長 | 引きずるほど長い外套。引くと画面をふさぐ大きな翼 | 大きさ・広がり | 拾った羽根を何十年もつないだ、川で一番長い務めの印 |
| B 境の番人 | 背に古い境の杭が扇のように並び、白い結び布が無数に垂れる | 重さ・不気味さ | 結び目の数だけ旅人を追い返した。1 本だけ金茶の布 |
| C 届かぬ星 | 背より高い白い弓が、体の後ろで大きな弧になる。羽根の冠 | 気高さ・光 | 弓の節の光が、二つ名の「届かぬ星」 |

見る所：影の形だけでボスだと分かるか／部下と同じ村の装いに見えるか／人の脚や腕が目立たないか

見本：ArtSource/raw/figures/pose/elf_village_style.png
→ `ArtSource/raw/figures/heron_boss_sheet.png`
```
Pixel art boss character design sheet on a flat magenta (#FF00FF) background: a grid of 3 columns and 2 rows of equal square cells, one full-body figure per cell, nothing touching or crossing the cell edges. Rich, densely detailed 16-bit pixel art with large clearly visible square pixels, a dark 1-pixel outline, strong light from the top-left, deep shadows, muted natural colors.
The attached image shows young watch members of the same village. Match its pixel size, outline, camera angle and home-made materials (reed, straw, bark, undyed cloth, moss). Do not copy its characters.
Draw three different designs for their captain, the boss of a misty river ford: an old, silent, dignified elven archer who looks like a giant grey heron at first glance. The boss must look far more imposing than the young watch members: very tall, a huge simple silhouette recognizable as a black shape, many layered details, a clear bright focal point at the head and chest, and dark heavy lower parts.
Common to all three: a real person in clothes, but the human body must be almost invisible; a long S-curved neck shape made by a high wrapped collar; a small pale birch-bark mask-hood with a long narrow pointed visor (reads as a heron's beak) and long black cords behind (read as a crest); the face completely hidden in shadow; layered robes and reeds reaching the ground, so no trousers and no legs are visible, only a glimpse of a bark-wrapped foot; one green leaf-shaped clasp on the chest; one single golden-brown cloth strip among off-white ones; a bow taller than the wearer, one dry naturally curved white branch with small knots along it. No feathers growing from the body, no bird feet, no real beak. All face left and slightly toward the viewer, three-quarter view seen from a little above.
Column 1, THE GREAT WINGS: an enormous cloak of woven dark reeds covered in overlapping rows of found feathers, white at the shoulders, slate blue-grey, then almost black at the hem, trailing far behind on the ground like a train.
Column 2, THE BORDER KEEPER: a fan of old weathered wooden border stakes strapped upright on the back, rising above the head, with hundreds of knotted off-white cloth strips hanging from the stakes and shoulders like ragged plumage; heavy, ancient, unsettling.
Column 3, THE UNREACHABLE STAR: the great white bow carried upright behind the body as one huge pale arc framing the head; a tall fan-shaped crown of white heron plumes; a narrow dark blue-grey robe with a pale chest of hanging reed plumes; tiny pale blue-green lights in the knots of the bow, like a constellation.
Top row: each one at rest, perfectly still, wrapped up and closed, a great heron standing in shallow water. Bottom row: the same three, same clothes, drawing the great bow and aiming down to the left; the cloak hangs over both arms and opens like vast wings filling the cell; only the fingers are visible; the knots of the bow glow pale blue-green.
Solemn, patient, menacing, sorrowful. NOT cute, no big head, no chibi, no cartoon shine, no sparkles, no armor, no gold, no gems, no text, no labels, no grid lines, no ground, no water, no shadow on the ground.
```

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
