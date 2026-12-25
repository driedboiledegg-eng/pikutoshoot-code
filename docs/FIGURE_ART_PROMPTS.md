# イラスト版の弓長・弓兵の素材（2026-12-25）

開発者「素材を十分に用意した場合の、イラストを動かして作る弓長や弓兵も見てみたい」のための素材。コード版と並べて比べ、どちらで作るかを決める。

## 作り方の考え
- 前のやり方（1 枚の絵を腕・頭に切って回す）ではなく、**姿勢ごとに 1 枚の絵を描いて差し替える**。動きが「決めの形を並べて間を埋めない」に決まったので、これで足りる
- 姿勢の見本はコードの絵（`ArtSource/raw/figures/pose/`。`ArtSource/work/world_c2_4/gif/PoseRef.cs` で書き出した）。並び・大きさ・向きが同じなので、同じ動きの上でそのまま比べられる
- 出来た絵は、コード版と同じドットの大きさに縮め、色をそろえてから GIF にする

## 生成の順番（全部で 7 枚。まず 1 と 2 だけ）
1. `heron_base`（弓長の基準の絵）→ 気に入るまで作り直す
2. `archer_base`（弓兵の基準の絵）
3. 残り 5 枚は、**決まった基準の絵と姿勢の見本の 2 枚を一緒に渡して**作る（人物が変わらないように）

見る所：枠ごとに顔・服・色が変わっていないか／足の位置が見本と同じか／弓が切れていないか。1 枠だけ崩れた時は、その枠だけ作り直せばよい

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

## 弓長の姿勢：立つ・歩く・跳ぶ
見本：ArtSource/raw/figures/heron_base.png, ArtSource/raw/figures/pose/heron_move.png
→ `ArtSource/raw/figures/heron_move.png`
```
Pixel art sprite sheet on a flat magenta (#FF00FF) background: a grid of 3 columns and 2 rows of equal square cells, one full-body figure per cell, nothing touching or crossing the cell edges. The FIRST attached image is the character: keep exactly the same person, clothes, colors, pixel size, outline and light in every cell. The SECOND attached image is the pose guide: copy the pose, size, position and facing direction of each cell exactly, and replace its rough drawing with the finished character.
Cells in order: 1 standing on one leg, head raised to listen; 2 walking, one foot lifted high behind; 3 walking, the foot swung forward; 4 walking, leaning onto the front foot; 5 sinking down before drawing the bow; 6 leaping sideways with the long bow held in front and the cloak spread behind.
He is a person in a reed cloak, not a bird. No text, no grid lines, no ground, no shadow.
```

## 弓長の姿勢：弓を射る
見本：ArtSource/raw/figures/heron_base.png, ArtSource/raw/figures/pose/heron_bow.png
→ `ArtSource/raw/figures/heron_bow.png`
```
Pixel art sprite sheet on a flat magenta (#FF00FF) background: a grid of 3 columns and 2 rows of equal square cells, one full-body figure per cell, nothing touching or crossing the cell edges. The FIRST attached image is the character: keep exactly the same person, clothes, colors, pixel size, outline and light in every cell. The SECOND attached image is the pose guide: copy the pose, size, position, bow angle and facing direction of each cell exactly, and replace its rough drawing with the finished character.
Cells in order: 1 bow just raised, string straight; 2 string half drawn; 3 string fully drawn and held, the cloak hanging from both arms like folded wings, small pale blue-green lights on the joints of the whitewood bow; 4 the instant after release, the bark arm guard of the front arm visible; 5 recoil, the bow tilted forward, the cloak swinging late; 6 lowering the bow, watching.
All aim down and to the left. The arrow is NOT drawn. He is a person in a reed cloak, not a bird. No text, no grid lines, no ground, no shadow.
```

## 弓長の姿勢：矢雨・片膝・倒れる
見本：ArtSource/raw/figures/heron_base.png, ArtSource/raw/figures/pose/heron_skill.png
→ `ArtSource/raw/figures/heron_skill.png`
```
Pixel art sprite sheet on a flat magenta (#FF00FF) background: a grid of 3 columns and 2 rows of equal square cells, one full-body figure per cell, nothing touching or crossing the cell edges. The FIRST attached image is the character: keep exactly the same person, clothes, colors, pixel size, outline and light in every cell. The SECOND attached image is the pose guide: copy the pose, size, position, bow angle and facing direction of each cell exactly, and replace its rough drawing with the finished character.
Cells in order: 1 bending down, the tip of the bow touching the water; 2 sweeping the tip of the bow forward along the water; 3 the bow raised to the sky and fully drawn, the cloak spread like wings, small pale blue-green lights on the joints of the bow; 4 the bow still raised just after release; 5 down on one knee, the bow in front; 6 defeated, on both knees, head bowed, still fully wrapped in the cloak, no bow.
The arrow is NOT drawn. No blood. He is a person in a reed cloak, not a bird. No text, no grid lines, no ground, no shadow.
```

## 弓兵の姿勢：しゃがむ・歩く・倒れる
見本：ArtSource/raw/figures/archer_base.png, ArtSource/raw/figures/pose/archer_move.png
→ `ArtSource/raw/figures/archer_move.png`
```
Pixel art sprite sheet on a flat magenta (#FF00FF) background: a grid of 3 columns and 2 rows of equal square cells, one full-body figure per cell, nothing touching or crossing the cell edges. The FIRST attached image is the character: keep exactly the same person, clothes, colors, pixel size, outline and light in every cell. The SECOND attached image is the pose guide: copy the pose, size, position and facing direction of each cell exactly, and replace its rough drawing with the finished character.
Cells in order: 1 crouching still; 2 crouching with the neck stretched up to look; 3 waddling forward in a crouch, body tilted to one side; 4 waddling, body tilted to the other side; 5 sinking lower, about to stand; 6 defeated, curled down flat under the straw coat.
He is a person in a straw coat, not a bird. No text, no grid lines, no ground, no shadow.
```

## 弓兵の姿勢：弓を射る
見本：ArtSource/raw/figures/archer_base.png, ArtSource/raw/figures/pose/archer_bow.png
→ `ArtSource/raw/figures/archer_bow.png`
```
Pixel art sprite sheet on a flat magenta (#FF00FF) background: a grid of 3 columns and 2 rows of equal square cells, one full-body figure per cell, nothing touching or crossing the cell edges. The FIRST attached image is the character: keep exactly the same person, clothes, colors, pixel size, outline and light in every cell. The SECOND attached image is the pose guide: copy the pose, size, position, bow angle and facing direction of each cell exactly, and replace its rough drawing with the finished character.
Cells in order: 1 suddenly half standing with the crude branch bow raised; 2 string a little drawn; 3 string drawn as far as the crude bow allows, held; 4 the instant after release; 5 recoil, the bow tilted forward; 6 dropping back into a crouch.
All aim down and to the left. The arrow is NOT drawn. He is a person in a straw coat, not a bird. No text, no grid lines, no ground, no shadow.
```
