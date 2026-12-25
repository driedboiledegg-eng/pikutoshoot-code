# コードで描く敵の、衣装の元絵（2026-12-25）

敵はコードで描く（`docs/WORLD_DECISIONS.md`「脅威度ごとの作り込み」）。その前に衣装のイメージを絵で決め、コードはその絵に合わせる。
- ボス：開発者が絵を共有する（自分の絵・生成した絵のどちらでも）。雑魚：種族ごとにまとめて作る
- 弓長と弓兵は先にコードで描いたので、下の 2 枚は**衣装をもっと良くしたい時だけ**作る。出来た絵に合わせてコードを直す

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
