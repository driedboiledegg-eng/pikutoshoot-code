# 2章（エルフの森）の生成プロンプト（2026-10-28）

案は `docs/CHAPTER2_PLAN.md`。できた絵は、ファイル名を書いた置き場所に置いてもらえれば、こちらで取り込む。
決まり：背景はマゼンタ（#FF00FF）の単色（地面の L1 と地図だけは不透明）、文字は入れない、ドット絵、部品・絵どうしの間を広く空ける。

---

## A. 地図（大陸の地図）　→ `ArtSource/raw/ui/map_ch2.png`
1章の地図（セルペンティア島）と同じ形の正方形。地図の上の印・道の点はコードで付ける。

```
Top-down fantasy continent map in detailed 16-bit pixel art, square image, framed by an old torn parchment border with ornate dark corners, no text, no letters, no labels.
The land is a lush elven forest continent surrounded by a calm blue sea.
South-west: open green grasslands and gentle flower hills with a few low trees and old standing stones carved with leaf patterns.
Center: a wide winding river with pebbled riverbanks and a shallow ford with wooden stepping posts crossing it.
North and east: a deep, rich moss forest of tall slender trees, with elven treehouses, rope bridges and a wooden lookout tower built high in the trees.
North-east: one colossal World Tree rising far above the forest, its huge glowing roots spreading over the land, its crown full of soft golden-green light, tiny glowing motes floating around it.
A faint winding footpath connects the grasslands, the river ford, the forest and the World Tree. Bright, magical, peaceful atmosphere, rich greens and golds, soft light from the World Tree.
```

---

## B. ステージの詳細の絵（12枚）　→ `ArtSource/raw/stages/ch2_<名前>.png`
1章の「砂浜」「村の大門」「獣のねぐら」と同じ、横長の小さな風景（ゲームでは約100x80ドット）。

```
1. ch2_meadow
Small landscape vignette in detailed 16-bit pixel art, wider than tall (5:4), on a flat magenta (#FF00FF) background, the scene has soft irregular edges like a cut-out, no text, no characters.
Scene: a wide sunny grassland at the edge of an elven forest, tall green grass waving, a few wildflowers, an old standing stone carved with a leaf pattern, the dark line of a forest on the horizon, blue sky with white clouds.
```
```
2. ch2_flower_hill
Small landscape vignette in detailed 16-bit pixel art, wider than tall (5:4), on a flat magenta (#FF00FF) background, the scene has soft irregular edges like a cut-out, no text, no characters.
Scene: a gentle hill covered in colorful wildflowers (white, yellow, pale blue), a lone low tree on top, butterflies, a narrow path winding over the hill, bright afternoon light.
```
```
3. ch2_riverbank
Small landscape vignette in detailed 16-bit pixel art, wider than tall (5:4), on a flat magenta (#FF00FF) background, the scene has soft irregular edges like a cut-out, no text, no characters.
Scene: a broad pebbled riverbank beside a clear flowing river, driftwood, reeds, smooth round stones, a forest on the far bank, sparkling water.
```
```
4. ch2_ford  （中ボス：浅瀬の弓長）
Small landscape vignette in detailed 16-bit pixel art, wider than tall (5:4), on a flat magenta (#FF00FF) background, the scene has soft irregular edges like a cut-out, no text, no characters.
Scene: a shallow river ford with a line of wooden stepping posts across the water, a small elven watch post with leaf-shaped banners on the far bank, several arrows stuck in the posts, tense mood, late afternoon light.
```
```
5. ch2_moss_forest_gate
Small landscape vignette in detailed 16-bit pixel art, wider than tall (5:4), on a flat magenta (#FF00FF) background, the scene has soft irregular edges like a cut-out, no text, no characters.
Scene: the entrance of a deep moss forest, two tall slender trees forming a natural arch, thick green moss on roots and rocks, ferns, shafts of sunlight falling through the leaves.
```
```
6. ch2_forest_path
Small landscape vignette in detailed 16-bit pixel art, wider than tall (5:4), on a flat magenta (#FF00FF) background, the scene has soft irregular edges like a cut-out, no text, no characters.
Scene: a narrow path through a dense green forest, twisting vines hanging from branches, glowing small blue flowers along the path, a squirrel on a branch, dim and mysterious.
```
```
7. ch2_lookout
Small landscape vignette in detailed 16-bit pixel art, wider than tall (5:4), on a flat magenta (#FF00FF) background, the scene has soft irregular edges like a cut-out, no text, no characters.
Scene: a wooden elven lookout tower built high on a giant tree trunk, rope ladders, a hawk circling in the sky, the forest canopy stretching below, windy.
```
```
8. ch2_treetop_village  （中ボス：樹の巫女と守り人）
Small landscape vignette in detailed 16-bit pixel art, wider than tall (5:4), on a flat magenta (#FF00FF) background, the scene has soft irregular edges like a cut-out, no text, no characters.
Scene: an elven village in the treetops, round wooden houses on wide branches, rope bridges between trees, warm hanging lanterns, a small shrine with a glowing leaf emblem at the center, twilight.
```
```
9. ch2_giant_tree_corridor
Small landscape vignette in detailed 16-bit pixel art, wider than tall (5:4), on a flat magenta (#FF00FF) background, the scene has soft irregular edges like a cut-out, no text, no characters.
Scene: a corridor between enormous ancient tree trunks like pillars, roots arching overhead, moss and hanging ivy, faint light at the far end.
```
```
10. ch2_glowing_moss
Small landscape vignette in detailed 16-bit pixel art, wider than tall (5:4), on a flat magenta (#FF00FF) background, the scene has soft irregular edges like a cut-out, no text, no characters.
Scene: a dark deep forest floor covered in softly glowing blue-green moss and glowing mushrooms, floating light motes, a great stag silhouette far in the back, magical night atmosphere.
```
```
11. ch2_world_tree_roots
Small landscape vignette in detailed 16-bit pixel art, wider than tall (5:4), on a flat magenta (#FF00FF) background, the scene has soft irregular edges like a cut-out, no text, no characters.
Scene: colossal glowing roots of the World Tree twisting over the ground like hills, golden light veins running through the bark, the gigantic trunk rising out of view at the top.
```
```
12. ch2_world_tree_crown  （ボス：エルフの王子の分身）
Small landscape vignette in detailed 16-bit pixel art, wider than tall (5:4), on a flat magenta (#FF00FF) background, the scene has soft irregular edges like a cut-out, no text, no characters.
Scene: a wide platform of woven branches high in the crown of the World Tree, huge golden-green glowing leaves all around, a carved elven throne-like altar with a leaf emblem, light pouring down, solemn and dazzling.
```

---

## C. 地面のセット（5つ）
L1：不透明のシームレスな1枚 → `ArtSource/raw/ground/ch2_<名前>_l1.png`（1254x1254、1ドット≒10px。マゼンタ背景は使わない）
L2〜L4：上の段＝広い模様4つ、中の段＝茂み4つ、下の段＝小物6つのシート → `ArtSource/raw/ground/ch2_<名前>_sheet.png`

**C-1. 草原（1・2面）**
```
Seamless tileable top-down ground texture in pixel art, viewed straight from above, 1254x1254 pixels where each pixel dot is about 10 pixels, opaque, no magenta, no objects, no shadows from above.
Short bright green meadow grass with slight color variation, tiny patches of lighter grass and a few bare soil spots, soft and even so it tiles without visible seams.
```
```
Top-down pixel art ground decal sheet on a flat magenta (#FF00FF) background, viewed straight from above, 16-bit, crisp, wide gaps between pieces, no text.
Top row: 4 broad irregular patches of slightly darker and lighter meadow grass with soft edges.
Middle row: 4 tufts: tall grass tuft, white and yellow wildflower cluster, clover patch, small low bush.
Bottom row: 6 small details: a few pebbles, a fallen leaf, a tiny mushroom, a dandelion, a small stone with a leaf carving, a butterfly resting.
```
**C-2. 河原（3・4面）**
```
Seamless tileable top-down ground texture in pixel art, viewed straight from above, 1254x1254 pixels where each pixel dot is about 10 pixels, opaque, no magenta.
Pebbled riverbank ground: small round grey and tan pebbles mixed with damp sand, a few patches of short grass, even and natural so it tiles without visible seams.
```
```
Top-down pixel art ground decal sheet on a flat magenta (#FF00FF) background, viewed straight from above, 16-bit, crisp, wide gaps between pieces, no text.
Top row: 4 broad irregular patches: wet dark sand, shallow clear water puddle with ripples, damp mud, larger flat stones.
Middle row: 4 tufts: reed cluster, riverside grass tuft, small fern, moss on a stone.
Bottom row: 6 small details: a few smooth pebbles, a tiny shell, a feather, a broken twig, a small frog-sized lily pad, wet footprints.
```
**C-3. 苔の森（5・6・9面）**
```
Seamless tileable top-down ground texture in pixel art, viewed straight from above, 1254x1254 pixels where each pixel dot is about 10 pixels, opaque, no magenta.
Rich forest floor: dark soil covered with soft green moss and scattered fallen leaves, slightly darker than a meadow, even so it tiles without visible seams.
```
```
Top-down pixel art ground decal sheet on a flat magenta (#FF00FF) background, viewed straight from above, 16-bit, crisp, wide gaps between pieces, no text.
Top row: 4 broad irregular patches of thick bright moss with soft edges.
Middle row: 4 tufts: fern cluster, ivy patch, clump of small blue glowing flowers, low bush with berries.
Bottom row: 6 small details: acorns, a small mushroom group, a fallen leaf, a twig, a pine cone, a tiny root poking out of the ground.
```
**C-4. 樹上の里（7・8面）**
```
Seamless tileable top-down ground texture in pixel art, viewed straight from above, 1254x1254 pixels where each pixel dot is about 10 pixels, opaque, no magenta.
A wide floor of light brown wooden planks woven with living branches, as on a treetop platform, a few leaves on it, even so it tiles without visible seams.
```
```
Top-down pixel art ground decal sheet on a flat magenta (#FF00FF) background, viewed straight from above, 16-bit, crisp, wide gaps between pieces, no text.
Top row: 4 broad patches: moss growing on planks, a woven leaf mat, a darker worn plank area, a round rug with a leaf pattern.
Middle row: 4 tufts: potted herbs, a pile of leaves, a small flower box, a coiled rope.
Bottom row: 6 small details: a fallen leaf, a feather, a small lantern on the floor, a wooden cup, a knot in the wood, scattered seeds.
```
**C-5. 光る苔と世界樹（10・11・12面）**
```
Seamless tileable top-down ground texture in pixel art, viewed straight from above, 1254x1254 pixels where each pixel dot is about 10 pixels, opaque, no magenta.
Dark ancient bark and root surface of a gigantic tree, covered in patches of softly glowing blue-green moss, faint golden light veins, even so it tiles without visible seams.
```
```
Top-down pixel art ground decal sheet on a flat magenta (#FF00FF) background, viewed straight from above, 16-bit, crisp, wide gaps between pieces, no text.
Top row: 4 broad patches of glowing blue-green moss with soft edges.
Middle row: 4 tufts: glowing mushroom cluster, golden glowing flower, a curled root, a cluster of luminous ferns.
Bottom row: 6 small details: floating light mote, a glowing seed, a golden leaf, a small crystal, a fallen glowing petal, a crack with golden light.
```

---

## D. 地上物（5つのシート）　→ `ArtSource/raw/objects/ch2_<名前>_objects.png`
```
D-1. 草原の地上物
Pixel art game objects sprite sheet on a flat magenta (#FF00FF) background, 16-bit, crisp 1-pixel dark outlines, front view slightly from above, wide gaps between objects, no text.
Objects for an elven grassland: 1. a lone low broad-leaf tree, 2. a large wildflower bush, 3. a mossy boulder, 4. a small rock, 5. an old standing stone carved with a leaf pattern, 6. a wooden signpost topped with a carved leaf, 7. a tall grass clump.
```
```
D-2. 河原の地上物
Pixel art game objects sprite sheet on a flat magenta (#FF00FF) background, 16-bit, crisp 1-pixel dark outlines, front view slightly from above, wide gaps between objects, no text.
Objects for a riverbank: 1. a large piece of driftwood, 2. a stack of flat river stones, 3. a wooden stepping post sticking out of water, 4. a small moored wooden boat, 5. a tall reed cluster, 6. a fallen log bridge, 7. an elven watch post with leaf-shaped banners.
```
```
D-3. 苔の森の地上物
Pixel art game objects sprite sheet on a flat magenta (#FF00FF) background, 16-bit, crisp 1-pixel dark outlines, front view slightly from above, wide gaps between objects, no text.
Objects for a deep moss forest: 1. a tall slender elven-forest tree, 2. a moss-covered fallen log, 3. a giant mushroom, 4. a big fern cluster, 5. a hollow mossy stump, 6. a cluster of glowing blue flowers, 7. a vine-covered rock.
```
```
D-4. 樹上の里の地上物
Pixel art game objects sprite sheet on a flat magenta (#FF00FF) background, 16-bit, crisp 1-pixel dark outlines, front view slightly from above, wide gaps between objects, no text.
Objects for an elven treetop village: 1. a round wooden treehouse on a thick branch, 2. a short rope bridge segment, 3. a wooden lookout tower, 4. a hanging lantern on a pole, 5. a tall leaf-shaped banner, 6. elven wooden barrels and crates, 7. a small shrine with a glowing leaf emblem.
```
```
D-5. 世界樹の地上物
Pixel art game objects sprite sheet on a flat magenta (#FF00FF) background, 16-bit, crisp 1-pixel dark outlines, front view slightly from above, wide gaps between objects, no text.
Objects for the World Tree: 1. a huge glowing root arching out of the ground, 2. a rock covered in glowing blue-green moss, 3. a large glowing seed pod, 4. a carved elven stone shrine with a leaf seal emblem, 5. a small pool of glowing water, 6. a cluster of golden glowing flowers, 7. a section of the colossal World Tree trunk with golden light veins (big).
```

---

## E. 敵の部品（エルフ）　→ `ArtSource/raw/enemy_parts/<名前>_sheet.png`
1章と同じ並び：上の段に組み上げた見本、下の段に部品を左から。**顔は黒い空洞**（中身の無い殻）。**武器は描かない**（奪える武器と同じ絵を持たせる）。
エルフの印：頭の部品に長くとがった耳（髪や頭巾から出る）。葉の飾り。脅威Cは素朴に、中ボス・ボスだけ肩当てなどで豪華に。

共通の書き出し（各プロンプトの頭に入っている）：
```
Pixel art game sprite sheet on a flat magenta (#FF00FF) background, 16-bit era, crisp 1-pixel dark outlines, front view slightly from above, no text, no weapon in the hands.
The character is an empty hollow shell: where the face should be there is only a pitch-black empty hole, no eyes, no face, no skin. Long pointed elf ears stick out from the hair or hood.
Top row (centered): the fully assembled character, floating, arms slightly out to the sides, empty hands closed as if gripping something.
Bottom row, left to right, each part separated by wide gaps, parts must not touch:
```

```
E-1. elf_scout（エルフの斥候・弓）
Pixel art game sprite sheet on a flat magenta (#FF00FF) background, 16-bit era, crisp 1-pixel dark outlines, front view slightly from above, no text, no weapon in the hands.
The character is an empty hollow shell: where the face should be there is only a pitch-black empty hole, no eyes, no face, no skin. Long pointed elf ears stick out from the hair or hood.
Top row (centered): the fully assembled character, floating, arms slightly out to the sides, empty hands closed as if gripping something.
Bottom row, left to right, each part separated by wide gaps, parts must not touch:
1. head: a short green hood with a leaf clasp, light blond hair, the face a solid black hole
2. torso: a light leather jerkin over a green tunic, a quiver strap across the chest, a short cape
3. upper arm (pointing down): green sleeve with leather bracer
4. upper arm (mirror of 3)
5. hand: a fingerless leather archery glove, closed fist
6. hand (mirror of 5)
7. a small leather quiver with green-fletched arrows, to hang at the waist
```
```
E-2. elf_swordsman（エルフの剣士）
Pixel art game sprite sheet on a flat magenta (#FF00FF) background, 16-bit era, crisp 1-pixel dark outlines, front view slightly from above, no text, no weapon in the hands.
The character is an empty hollow shell: where the face should be there is only a pitch-black empty hole, no eyes, no face, no skin. Long pointed elf ears stick out from the hair or hood.
Top row (centered): the fully assembled character, floating, arms slightly out to the sides, empty hands closed as if gripping something.
Bottom row, left to right, each part separated by wide gaps, parts must not touch:
1. head: long silver hair tied back with a leaf band, the face a solid black hole
2. torso: a slim light-green coat with a high collar and a cream sash, leaf embroidery
3. upper arm (pointing down): green sleeve
4. upper arm (mirror of 3)
5. hand: a light leather glove, closed fist
6. hand (mirror of 5)
7. an empty sword scabbard with a leaf ornament, to hang at the waist
```
```
E-3. elf_spearguard（エルフの槍衛士）
Pixel art game sprite sheet on a flat magenta (#FF00FF) background, 16-bit era, crisp 1-pixel dark outlines, front view slightly from above, no text, no weapon in the hands.
The character is an empty hollow shell: where the face should be there is only a pitch-black empty hole, no eyes, no face, no skin. Long pointed elf ears stick out from the hair or hood.
Top row (centered): the fully assembled character, floating, arms slightly out to the sides, empty hands closed as if gripping something.
Bottom row, left to right, each part separated by wide gaps, parts must not touch:
1. head: a simple bronze-green leaf-shaped helmet with ear openings, the face a solid black hole
2. torso: a bark-brown scale armor vest over a dark green tunic, a belt with a leaf buckle
3. upper arm (pointing down): dark green sleeve with a bark-like plate
4. upper arm (mirror of 3)
5. hand: a sturdy brown gauntlet, closed fist
6. hand (mirror of 5)
7. a small round wooden token with a carved leaf, to hang at the waist
```
```
E-4. elf_healer（エルフの癒し手）
Pixel art game sprite sheet on a flat magenta (#FF00FF) background, 16-bit era, crisp 1-pixel dark outlines, front view slightly from above, no text, no weapon in the hands.
The character is an empty hollow shell: where the face should be there is only a pitch-black empty hole, no eyes, no face, no skin. Long pointed elf ears stick out from the hair or hood.
Top row (centered): the fully assembled character, floating, arms slightly out to the sides, empty hands open and gentle.
Bottom row, left to right, each part separated by wide gaps, parts must not touch:
1. head: a white hood with a pale green leaf circlet, long light hair, the face a solid black hole
2. torso: a long white and pale-green robe with leaf embroidery and a soft green glow at the hem
3. upper arm (pointing down): wide white sleeve
4. upper arm (mirror of 3)
5. hand: a slender pale hand in a white glove, open
6. hand (mirror of 5)
7. a small glass vial of glowing green water, to hang at the waist
```
```
E-5. elf_apprentice（エルフの見習い術士）
Pixel art game sprite sheet on a flat magenta (#FF00FF) background, 16-bit era, crisp 1-pixel dark outlines, front view slightly from above, no text, no weapon in the hands.
The character is an empty hollow shell: where the face should be there is only a pitch-black empty hole, no eyes, no face, no skin. Long pointed elf ears stick out from the hair or hood.
Smaller and younger-looking than the other elves.
Top row (centered): the fully assembled character, floating, arms slightly out to the sides, empty hands closed as if gripping something.
Bottom row, left to right, each part separated by wide gaps, parts must not touch:
1. head: a slightly too big floppy light-blue cap with a leaf pin, messy short hair, the face a solid black hole
2. torso: a short light-blue apprentice robe with a rope belt, a few ink stains
3. upper arm (pointing down): loose light-blue sleeve
4. upper arm (mirror of 3)
5. hand: a small hand in a cloth glove, closed fist
6. hand (mirror of 5)
7. a small satchel with a rolled scroll sticking out, to hang at the waist
```
```
E-6. elf_mage（エルフの魔術師）
Pixel art game sprite sheet on a flat magenta (#FF00FF) background, 16-bit era, crisp 1-pixel dark outlines, front view slightly from above, no text, no weapon in the hands.
The character is an empty hollow shell: where the face should be there is only a pitch-black empty hole, no eyes, no face, no skin. Long pointed elf ears stick out from the hair or hood.
Top row (centered): the fully assembled character, floating, arms slightly out to the sides, empty hands closed as if gripping something.
Bottom row, left to right, each part separated by wide gaps, parts must not touch:
1. head: a deep blue pointed hood with silver leaf trim, the face a solid black hole
2. torso: a deep blue and teal mage robe with silver vine patterns and a crystal brooch
3. upper arm (pointing down): blue sleeve with silver cuff
4. upper arm (mirror of 3)
5. hand: a dark blue glove with a small glowing rune, closed fist
6. hand (mirror of 5)
7. a small pouch of glowing seeds, to hang at the waist
```
```
E-7. elf_sorcerer（エルフの魔導士）
Pixel art game sprite sheet on a flat magenta (#FF00FF) background, 16-bit era, crisp 1-pixel dark outlines, front view slightly from above, no text, no weapon in the hands.
The character is an empty hollow shell: where the face should be there is only a pitch-black empty hole, no eyes, no face, no skin. Long pointed elf ears stick out from the hair or hood.
Top row (centered): the fully assembled character, floating, arms slightly out to the sides, empty hands closed as if gripping something.
Bottom row, left to right, each part separated by wide gaps, parts must not touch:
1. head: a tall emerald hood with a golden leaf crest, long white hair, the face a solid black hole
2. torso: an emerald and gold scholar robe with layered collars and hanging talismans
3. upper arm (pointing down): emerald sleeve with gold trim
4. upper arm (mirror of 3)
5. hand: an emerald glove with gold rings, closed fist
6. hand (mirror of 5)
7. a small chained book charm, to hang at the waist
```
```
E-8. elf_falconer（エルフの鷹匠）
Pixel art game sprite sheet on a flat magenta (#FF00FF) background, 16-bit era, crisp 1-pixel dark outlines, front view slightly from above, no text, no weapon in the hands.
The character is an empty hollow shell: where the face should be there is only a pitch-black empty hole, no eyes, no face, no skin. Long pointed elf ears stick out from the hair or hood.
Top row (centered): the fully assembled character, floating, arms slightly out to the sides, empty hands closed.
Bottom row, left to right, each part separated by wide gaps, parts must not touch:
1. head: a brown feathered cap with a hawk feather, auburn hair, the face a solid black hole
2. torso: a brown and green hunting coat with feather trim on the shoulders
3. upper arm (pointing down): brown sleeve
4. upper arm (mirror of 3)
5. hand: a thick leather falconry gauntlet, closed fist
6. hand: a plain leather glove, closed fist
7. a small leather pouch with a bird whistle, to hang at the waist
```

### 中ボス・ボス（大きめ・肩当てあり）
```
E-9. elf_bow_captain（中ボス：浅瀬の弓長）
Pixel art game sprite sheet on a flat magenta (#FF00FF) background, 16-bit era, crisp 1-pixel dark outlines, front view slightly from above, no text, no weapon in the hands.
The character is an empty hollow shell: where the face should be there is only a pitch-black empty hole, no eyes, no face, no skin. Long pointed elf ears stick out from the hair.
A veteran archer captain, larger and more decorated than ordinary elves.
Top row (centered): the fully assembled character, floating, arms slightly out to the sides, empty hands closed as if gripping something.
Bottom row, left to right, each part separated by wide gaps, parts must not touch:
1. head: braided long silver-green hair with a feathered headband, the face a solid black hole
2. torso: a dark green leather coat with a long split tail, a large quiver strap, silver leaf emblem on the chest
3. upper arm (pointing down): sleeve with a leaf-shaped shoulder guard
4. upper arm (mirror of 3)
5. hand: a long dark archery gauntlet, closed fist
6. hand (mirror of 5)
7. a big quiver full of long white-fletched arrows, to hang at the waist
```
```
E-10. elf_shrine_maiden（中ボス：樹の巫女）
Pixel art game sprite sheet on a flat magenta (#FF00FF) background, 16-bit era, crisp 1-pixel dark outlines, front view slightly from above, no text, no weapon in the hands.
The character is an empty hollow shell: where the face should be there is only a pitch-black empty hole, no eyes, no face, no skin. Long pointed elf ears stick out from the hair.
A sacred maiden of the World Tree, elegant and calm.
Top row (centered): the fully assembled character, floating, arms slightly out to the sides, empty hands open.
Bottom row, left to right, each part separated by wide gaps, parts must not touch:
1. head: very long flowing pale-gold hair with a crown of fresh leaves and small white flowers, a thin veil, the face a solid black hole
2. torso: a white ceremonial robe with long green ribbons and a glowing leaf pendant
3. upper arm (pointing down): wide flowing white sleeve
4. upper arm (mirror of 3)
5. hand: a slender hand with a golden bracelet, open
6. hand (mirror of 5)
7. a small bell on a green ribbon, to hang at the waist
```
```
E-11. elf_warden（中ボス：守り人）
Pixel art game sprite sheet on a flat magenta (#FF00FF) background, 16-bit era, crisp 1-pixel dark outlines, front view slightly from above, no text, no weapon in the hands.
The character is an empty hollow shell: where the face should be there is only a pitch-black empty hole, no eyes, no face, no skin. Long pointed elf ears stick out from the helmet.
A big, heavily armored guardian, much broader than other elves.
Top row (centered): the fully assembled character, floating, arms slightly out to the sides, empty hands closed as if gripping a big sword.
Bottom row, left to right, each part separated by wide gaps, parts must not touch:
1. head: a tall bark-and-bronze helmet shaped like overlapping leaves, the face a solid black hole
2. torso: heavy armor of living bark plates and bronze, moss in the gaps, a green cloak
3. upper arm (pointing down): large bark shoulder plate and armored arm
4. upper arm (mirror of 3)
5. hand: a heavy bronze gauntlet, closed fist
6. hand (mirror of 5)
7. a carved wooden shield emblem with a leaf, to hang at the waist
```
```
E-12. elf_prince_clone（ボス：エルフの王子の分身）
Pixel art game sprite sheet on a flat magenta (#FF00FF) background, 16-bit era, crisp 1-pixel dark outlines, front view slightly from above, no text, no weapon in the hands.
The character is an empty hollow shell: where the face should be there is only a pitch-black empty hole, no eyes, no face, no skin. Long pointed elf ears stick out from the hair.
A magical copy of an elf prince: noble and graceful, slightly translucent with a faint golden-green shimmer at the edges, as if made of light.
Top row (centered): the fully assembled character, floating, arms slightly out to the sides, empty hands closed as if gripping something.
Bottom row, left to right, each part separated by wide gaps, parts must not touch:
1. head: flowing platinum hair with a slim golden circlet of leaves that glows, the face a solid black hole
2. torso: a royal white and gold coat with a green mantle, golden leaf embroidery, a glowing leaf brooch
3. upper arm (pointing down): white sleeve with a golden leaf shoulder ornament
4. upper arm (mirror of 3)
5. hand: a white glove with golden trim, closed fist
6. hand (mirror of 5)
7. a small golden leaf medallion on a chain, to hang at the waist
```
```
E-13. 王子の分身の立ち絵（タップ詳細・図鑑で黒塗りで出す） → ArtSource/raw/story/elf_prince_clone_portrait.png
Pixel art character portrait, upper body, three-quarter view, on a flat magenta (#FF00FF) background, 16-bit era, detailed, crisp outlines, no text.
A noble elf prince made of magic light: flowing platinum hair, long pointed ears, slim golden circlet of leaves, royal white and gold coat with a green mantle, holding a slender elegant rapier at his side. His body is slightly translucent with a golden-green shimmer, and two faint ghostly copies of him overlap behind him, slightly offset. Calm, distant, confident expression.
```

---

## F. 動物の部品　→ `ArtSource/raw/enemy_parts/<名前>_sheet.png`
1章の動物と同じ：本物の獣として描く（魔物らしさはゲームで付ける）。正面・やや上から。上の段に組み上げた見本、下の段に部品。

```
F-1. songbird（小鳥）
Pixel art game sprite sheet on a flat magenta (#FF00FF) background, 16-bit era, crisp 1-pixel dark outlines, a real animal drawn naturally, front view slightly from above, flying, no text.
Top row (centered): a small round songbird with green and yellow feathers, wings spread, hovering.
Bottom row, left to right, separated by wide gaps, parts must not touch: 1. head with small beak, 2. round body, 3. wing (bird's left), 4. wing (bird's right), 5. small fan tail.
```
```
F-2. squirrel（リス）
Pixel art game sprite sheet on a flat magenta (#FF00FF) background, 16-bit era, crisp 1-pixel dark outlines, a real animal drawn naturally, front view slightly from above, no text.
Top row (centered): a red-brown forest squirrel standing, holding an acorn, big fluffy tail curled up behind.
Bottom row, left to right, separated by wide gaps, parts must not touch: 1. head with tufted ears, 2. body, 3. front leg (squirrel's left), 4. front leg (right), 5. hind leg (left), 6. hind leg (right), 7. big fluffy tail.
```
```
F-3. frog（蛙）
Pixel art game sprite sheet on a flat magenta (#FF00FF) background, 16-bit era, crisp 1-pixel dark outlines, a real animal drawn naturally, front view slightly from above, no text.
Top row (centered): a plump green river frog with brown spots, ready to jump.
Bottom row, left to right, separated by wide gaps, parts must not touch: 1. head with big round eyes, 2. body, 3. front leg (frog's left), 4. front leg (right), 5. long hind leg (left), 6. long hind leg (right).
```
```
F-4. deer（鹿）
Pixel art game sprite sheet on a flat magenta (#FF00FF) background, 16-bit era, crisp 1-pixel dark outlines, a real animal drawn naturally, front view slightly from above, no text.
Top row (centered): a slender forest deer with small antlers, light brown coat with white spots.
Bottom row, left to right, separated by wide gaps, parts must not touch: 1. head with small antlers, 2. body, 3. front leg (deer's left), 4. front leg (right), 5. hind leg (left), 6. hind leg (right), 7. short white tail.
```
```
F-5. hawk（鷹）
Pixel art game sprite sheet on a flat magenta (#FF00FF) background, 16-bit era, crisp 1-pixel dark outlines, a real animal drawn naturally, front view slightly from above, flying, no text.
Top row (centered): a sharp brown and cream hawk with wide wings spread, talons out, fierce.
Bottom row, left to right, separated by wide gaps, parts must not touch: 1. head with hooked beak, 2. body with talons, 3. wing (hawk's left), 4. wing (right), 5. tail feathers.
```
```
F-6. great_stag（大鹿）
Pixel art game sprite sheet on a flat magenta (#FF00FF) background, 16-bit era, crisp 1-pixel dark outlines, a real animal drawn naturally, front view slightly from above, no text.
Top row (centered): a huge majestic forest stag, the lord of the forest, with enormous branching antlers covered in moss and tiny glowing flowers, dark brown coat with a white mane.
Bottom row, left to right, separated by wide gaps, parts must not touch: 1. head with the big mossy antlers, 2. large body with mane, 3. front leg (stag's left), 4. front leg (right), 5. hind leg (left), 6. hind leg (right), 7. short tail.
```

---

## G. 武器の絵（2枚）　→ `ArtSource/raw/weapons/ch2_weapons_a.png`・`ch2_weapons_b.png`
```
G-1.
Pixel art weapon sprite sheet on a flat magenta (#FF00FF) background, 16-bit era, crisp 1-pixel dark outlines, each weapon drawn upright, wide gaps between weapons, no text, no hands.
Elven weapons, graceful, with leaf motifs:
1. leaf bow: a light curved wooden bow with leaf carvings and a green string
2. slender sword: a thin elegant elven sword with a leaf-shaped guard
3. leaf-blade spear: a long spear with a broad leaf-shaped steel blade
4. apprentice staff: a short simple wooden staff with a small pale-blue crystal tied on with cord
5. sapling staff: a living young tree branch staff with fresh leaves and a glowing green bud at the top
6. leaf barrier: a round magical shield made of overlapping translucent glowing green leaves, faint rune circle (this is a magic barrier, not a metal shield)
```
```
G-2.
Pixel art weapon sprite sheet on a flat magenta (#FF00FF) background, 16-bit era, crisp 1-pixel dark outlines, each weapon drawn upright, wide gaps between weapons, no text, no hands.
Elven weapons, graceful, with leaf motifs:
1. emerald grimoire: a thick green spellbook with golden leaf corners and a glowing gem on the cover
2. longbow: a tall dark wooden longbow with silver fittings and white feathers tied at the grip
3. warden's greatsword: a huge broad sword whose blade looks like polished bark and bronze, moss on the hilt
4. royal rapier: a slim white-gold rapier with an elegant leaf basket hilt
5. World Tree bow: a radiant bow grown from a golden-green branch, leaves at both tips, glowing light string
```

---

## H. スキルのアイコン（3枚）　→ `ArtSource/raw/skills/ch2_skills_a.png`・`_b`・`_c`
1章のアイコン（遠吠え・荒熊の怒り・黒羽の群れ）と同じ：枠なし、絵と光の効果だけ、約70ドット。
```
H-1. 強化
Pixel art skill icon sheet on a flat magenta (#FF00FF) background, 16-bit era, crisp outlines, dynamic emblem-like icons without frames, each about 70x70 pixels, wide gaps between icons, no text.
1. Hawk Eye: a sharp golden hawk eye with a glinting crosshair sparkle
2. Wind Blessing: swirling green wind ribbons with leaves around a sword silhouette
3. Bark Stance: a shield-like plate of bark with green glowing cracks
4. Little Light: a small warm floating flame-like light orb with tiny sparks
5. Songbird Chirp: a small singing bird with music-like light ripples (no musical notes text)
6. Forest Dash: a leaping deer silhouette with speed lines and flying leaves
7. Split Image: three overlapping golden-green ghostly copies of an elegant sword in a fan
```
```
H-2. 回復・守り
Pixel art skill icon sheet on a flat magenta (#FF00FF) background, 16-bit era, crisp outlines, dynamic emblem-like icons without frames, each about 70x70 pixels, wide gaps between icons, no text.
1. Healing Drops: glowing green water droplets falling onto a small leaf
2. Cheek Pouch: a squirrel cheek full of acorns with a soft green healing glow
3. Sapling Blessing: a young sprout with golden light rising from it
4. Leaf Guard: a dome of overlapping green leaves
5. Bubble Guard: a shining transparent water bubble
6. Antler Ward: big glowing antlers forming a protective circle
7. Tree Veil: a curtain of glowing golden-green leaves like a veil
```
```
H-3. 攻撃・呼び出し
Pixel art skill icon sheet on a flat magenta (#FF00FF) background, 16-bit era, crisp outlines, dynamic emblem-like icons without frames, each about 70x70 pixels, wide gaps between icons, no text.
1. Vine Bind: thorny green vines bursting up and coiling tightly
2. Rain of Light Arrows: many glowing white-gold arrows falling diagonally
3. Dive: a hawk diving straight down with talons out and a sharp streak
4. Arrow Rain: a volley of wooden arrows falling in an arc
5. Hawk Call: a hawk spreading its wings above a raised gauntlet with a whistle light ring
```

---

## I. アクセサリ（1枚）　→ `ArtSource/raw/ui/ch2_accessories.png`
```
Pixel art RPG item icon sheet on a flat magenta (#FF00FF) background, 3 items in one row with wide gaps, each about 48x48 pixels, 16-bit era, crisp 1-pixel dark outlines, no text.
1. Hawk-Feather Quiver: a small leather quiver decorated with brown and cream hawk feathers
2. World Tree Sapling Leaf: a single bright young leaf glowing softly gold-green, with a tiny dewdrop
3. Royal Leaf Crown: a slim golden circlet made of small leaves with a green gem in front
```


### F（作り直し・2026-10-28）1章の狐・猪・狼・鴉に合わせる
1回目の動物は、横や斜めから見た可愛い絵になり、1章の動物（上から見下ろし、顔がこちらを向き、少し怖い）と合わなかった。
共通の書き出し（1章の狐・野うさぎと同じ見え方）：
```
Pixel art game sprite sheet on a flat magenta (#FF00FF) background, 16-bit era, thick dark 1-pixel outlines, realistic wild animal (not cute, no big shiny eyes), slightly fierce, muted natural colors.
Viewed from high above at a steep angle: the animal walks straight toward the viewer, its face looking up at the viewer, the back and body seen from above as a rounded shape, legs sticking out at the sides of the body.
Top row (centered): the fully assembled animal.
Bottom row, left to right, each part separated by wide gaps, parts must not touch:
```
各動物のプロンプトは、上の書き出しの後に次の行を付ける（全文は会話に貼った物と同じ）。
- 小鳥：a small round wild songbird, olive green and dull yellow, wings spread, hovering, sharp small beak. Parts: 1. head 2. round body with small talons 3. wing (bird's left) 4. wing (right) 5. tail feathers
- リス：a wild red squirrel running toward the viewer, ears with tufts, long bushy tail raised behind. Parts: 1. head 2. body 3-4. front legs 5-6. hind legs 7. bushy tail
- 蛙：a big warty river frog crouching toward the viewer, olive with dark blotches, wide mouth. Parts: 1. head 2. body 3-4. front legs 5-6. long folded hind legs
- 鹿：a wild forest deer with short antlers walking toward the viewer, brown coat with pale spots. Parts: 1. head with antlers 2. body 3-4. front legs 5-6. hind legs 7. short tail
- 鷹：a fierce hawk diving toward the viewer, wings spread wide, brown and cream, talons out. Parts: 1. head 2. body with talons 3. wing (hawk's left) 4. wing (right) 5. tail feathers
- 大鹿：a huge ancient forest stag walking toward the viewer, enormous branching antlers covered in moss and small glowing flowers, dark brown coat with a heavy white mane, imposing. Parts: 1. head with the huge antlers 2. large body with mane 3-4. front legs 5-6. hind legs 7. short tail

---

# 2026-10-29 追加（武器・スキルの作り直しの分）
決まりは上と同じ（マゼンタ #FF00FF の単色の背景・文字なし・ドット絵・間を広く空ける）。置いてもらえれば、こちらで切り出して取り込む。

## G-3. 新しい武器（1枚）　→ `ArtSource/raw/weapons/ch2_weapons_c.png`
ゲームでは高さ約100ドット（細長い物は幅25〜45ドットくらい）。今は前の武器の絵を仮に使っている。
```
Pixel art weapon sprite sheet on a flat magenta (#FF00FF) background, 16-bit era, crisp 1-pixel dark outlines, each weapon drawn upright (blade or tip pointing up), wide gaps between weapons, no text, no hands.
Elven weapons, graceful, with leaf motifs:
1. leaf-rustle dagger: a short wide curved elven dagger, the blade shaped like a long green-tinted leaf with visible leaf veins, a wrapped leather grip
2. forest knight sword: a long straight elven knight's sword, narrow silver blade with a faint pale-blue magic glow along the edge, a leaf-shaped crossguard, a green gem in the pommel
3. treetop shortbow: a small compact recurve bow of dark twisted branch wood, wrapped with green cord, a few small leaves at the tips
4. mistletoe staff: a short staff of pale twisted wood with a cluster of mistletoe leaves and white berries at the top, a softly glowing pale-green orb nestled in the leaves
5. leaf-ward dagger: a slim elven parrying dagger whose blade is made of translucent glowing green leaf-light with a faint rune engraved on it (magic blade, not metal)
6. bloom-seed grimoire: a thick spellbook bound in dark green bark, a carved rose on the cover, small rose vines and a single glowing seed set in the center
7. dawnlight royal bow: an ornate royal elven bow of white wood and gold filigree, a sun-like gem at the grip, a radiant golden light string
8. twin guard sword: one slim elegant royal guard sword, white-silver blade with gold leaf engravings and a small wing-like guard (only one sword)
```
（作り直す時だけ。今の絵のままでもよい）
```
Pixel art weapon sprite sheet on a flat magenta (#FF00FF) background, 16-bit era, crisp 1-pixel dark outlines, each weapon drawn upright, wide gaps between weapons, no text, no hands.
1. star-piercer longbow: a tall elegant longbow of dark blue wood with silver star-shaped fittings, a faintly glowing white string (a magic bow)
2. great-tree sweeping greatsword: a huge broad greatsword whose blade looks like polished bark and bronze with a long curved edge for sweeping, moss and a small leaf on the hilt
```
置いたら：武器の画像は `Assets/assets/weapons/c2_<名前>_00.png`（leaf_rustle_dagger / forest_knight_sword / treetop_shortbow / mistletoe_staff / leaf_ward_dagger / bloom_seed_grimoire / dawnlight_royal_bow / twin_guard_swords、作り直しは longbow / warden_greatsword）にする。「2章を作成」を実行し直すと、仮の絵から切り替わる。

## E-11〜13. 新しいエルフの部品（3枚）　→ `ArtSource/raw/enemy_parts/<名前>_sheet.png`
今は斥候・剣士の絵を仮に使っている。上の E と同じ並び（上に見本、下に部品7つ）。
```
E-11. elf_archer（エルフの弓兵・粗末な弓）
Pixel art game sprite sheet on a flat magenta (#FF00FF) background, 16-bit era, crisp 1-pixel dark outlines, front view slightly from above, no text, no weapon in the hands.
The character is an empty hollow shell: where the face should be there is only a pitch-black empty hole, no eyes, no face, no skin. Long pointed elf ears stick out from the hair or hood.
A young low-rank elf militia archer, plain and rustic.
Top row (centered): the fully assembled character, floating, arms slightly out to the sides, empty hands closed as if gripping something.
Bottom row, left to right, each part separated by wide gaps, parts must not touch:
1. head: a plain brown cloth hood, messy light-brown hair, the face a solid black hole
2. torso: a simple undyed linen tunic with a patched brown vest and a rope belt
3. upper arm (pointing down): plain linen sleeve, rolled up
4. upper arm (mirror of 3)
5. hand: a worn simple leather glove, closed fist
6. hand (mirror of 5)
7. a small cloth quiver with a few plain arrows, to hang at the waist
```
```
E-12. elf_magic_archer（エルフの魔弓手・世界樹の弓）
Pixel art game sprite sheet on a flat magenta (#FF00FF) background, 16-bit era, crisp 1-pixel dark outlines, front view slightly from above, no text, no weapon in the hands.
The character is an empty hollow shell: where the face should be there is only a pitch-black empty hole, no eyes, no face, no skin. Long pointed elf ears stick out from the hair or hood.
An elf archer who shoots arrows of light, mystical and elegant.
Top row (centered): the fully assembled character, floating, arms slightly out to the sides, empty hands closed as if gripping something.
Bottom row, left to right, each part separated by wide gaps, parts must not touch:
1. head: long silver-white hair with a thin golden leaf diadem, the face a solid black hole
2. torso: a pale blue and white archer coat with glowing golden leaf embroidery, a light shoulder cape
3. upper arm (pointing down): pale blue sleeve with a thin golden armband
4. upper arm (mirror of 3)
5. hand: a white archery glove with a faintly glowing rune on the back, closed fist
6. hand (mirror of 5)
7. a slim white quiver holding arrows made of soft golden light, to hang at the waist
```
```
E-13. elf_knight（エルフの騎士・森騎士の長剣）
Pixel art game sprite sheet on a flat magenta (#FF00FF) background, 16-bit era, crisp 1-pixel dark outlines, front view slightly from above, no text, no weapon in the hands.
The character is an empty hollow shell: where the face should be there is only a pitch-black empty hole, no eyes, no face, no skin. Long pointed elf ears stick out from the helmet.
A disciplined elven knight of the forest, armored but graceful.
Top row (centered): the fully assembled character, floating, arms slightly out to the sides, empty hands closed as if gripping something.
Bottom row, left to right, each part separated by wide gaps, parts must not touch:
1. head: a sleek silver-green helmet with a leaf crest and ear openings, a short green plume, the face a solid black hole
2. torso: a fitted silver-green breastplate with a carved leaf emblem over a dark green tabard
3. upper arm (pointing down): silver-green pauldron and armored sleeve
4. upper arm (mirror of 3)
5. hand: a silver gauntlet, closed fist
6. hand (mirror of 5)
7. an empty long scabbard with a leaf ornament, to hang at the waist
```
置いたら：こちらで部品を切り出し、弓兵・魔弓手・騎士の絵を仮の絵から切り替える。

## H-4. 新しいスキルのアイコン（1枚・4つ）　→ `ArtSource/raw/skills/ch2_skills_d.png`
上の H と同じ（枠なし・約70ドット）。
```
Pixel art skill icon sheet on a flat magenta (#FF00FF) background, 16-bit era, crisp outlines, dynamic emblem-like icons without frames, each about 70x70 pixels, wide gaps between icons, no text.
1. Forest Grace: a small deer head in profile above a glowing green leaf, soft healing sparkles rising
2. Unyielding Antler: a pair of massive antlers glowing bright gold, standing firm, a radiant golden ring around them
3. Great Tree's Wrath: an old tree trunk with a cracked bark face of glowing red-orange cracks, angry red aura and flying splinters
4. Morning Dew Prayer: a glowing pale-blue magic circle on the ground with a large dewdrop floating in the center, a translucent dome barrier rising from the circle
```
置いたら：アイコンは `Assets/assets/skills/icons_ch2/ForestGrace.png`・`UnyieldingAntler.png`・`WardenWrath.png`・`MorningDew.png` にする（今は前のアイコンを仮に使っている）。

## R. 咲き種の魔導書の薔薇（あとで作る仕組み用・先に作ってもよい）　→ `ArtSource/raw/effects/bloom_rose.png`
種が止まった所で薔薇が咲き、障壁と続けて効くダメージの範囲を残す仕組みに使う。
```
Pixel art effect sprite sheet on a flat magenta (#FF00FF) background, 16-bit era, crisp 1-pixel dark outlines, top-down view, one horizontal row of 5 frames with wide gaps, no text.
A magical rose blooming from a glowing seed:
1. a small glowing green seed
2. the seed cracking with a tiny sprout
3. a closed rose bud on short thorny vines
4. a half-open glowing pink-red rose
5. a fully bloomed large magical rose, petals glowing at the edges, thorny vines spreading in a small circle around it
Also below the row: 3 single loose rose petals of different angles, and one faint translucent pink circular barrier ring made of thorny vines.
```
