# 3章（ドワーフの鉱山）の生成プロンプト（2026-10-29）

計画は `docs/CHAPTER3_PLAN.md`。できた絵は、書いてある置き場所に置いてもらえれば、こちらで切り出して取り込む。
決まり：背景はマゼンタ（#FF00FF）の単色（地面の L1 と地図だけは不透明）、文字は入れない、ドット絵、部品・絵どうしの間を広く空ける。

## 作る順番（おすすめ）
1. **武器（G）・敵の部品（E・F）・スキルのアイコン（H）** … これだけあれば、仮の地面で3章を遊べる
2. **地面（C）・地上物（D）・壊す置物（J）**
3. **地図（A）・ステージの絵（B）・アクセサリ（I）・王の立ち絵（E-18）**

---

## A. 地図（大陸の地図）　→ `ArtSource/raw/ui/map_ch3.png`
1章・2章の地図と同じ形の正方形。地図の上の印・道の点はコードで付ける。
```
Top-down fantasy continent map in detailed 16-bit pixel art, square image, framed by an old torn parchment border with ornate dark corners, no text, no letters, no labels.
The land is a rugged mountainous continent of the dwarves, surrounded by a dark grey sea.
South-west: deep red rock canyons with winding gorges and a rope bridge, a narrow river at the bottom.
Center: big grey mountains riddled with mine entrances, mine-cart rails and wooden scaffolding, piles of ore, glowing crystal caves.
East: a fortified dwarven forge town built into the mountainside, stone walls, many chimneys with smoke, a huge central furnace glowing orange.
North: the largest mountain with a giant carved stone gate leading deep underground to the dwarf king's throne, faint orange glow of molten metal inside.
A faint winding path connects the canyon, the mines, the forge town and the great mountain. Heavy, warm, industrious atmosphere: rust reds, stone greys, ember oranges.
```

---

## B. ステージの詳細の絵（12枚）　→ `ArtSource/raw/stages/ch3_<名前>.png`
2章と同じ、横長の小さな風景（ゲームでは約100x80ドット）。共通の書き出し：
```
Small landscape vignette in detailed 16-bit pixel art, wider than tall (5:4), on a flat magenta (#FF00FF) background, the scene has soft irregular edges like a cut-out, no text, no characters.
```
上の書き出しの後に、それぞれ次の1行を付ける：
1. `ch3_red_canyon`：Scene: the entrance of a deep red rock canyon, steep layered cliffs, a long rope bridge across the gorge, dust in warm sunlight.
2. `ch3_canyon_floor`：Scene: the bottom of a narrow canyon beside a small rushing river, fallen boulders, a dwarven stone path along the cliff.
3. `ch3_mine_entrance`（火薬の樽を壊す）：Scene: a mine entrance in a grey mountainside, wooden scaffolding and a watch tower, mine-cart rails leading into the dark, stacked gunpowder barrels marked with red bands.
4. `ch3_first_shaft`（中ボス：鉱山の親方）：Scene: a long mine tunnel lit by a row of warm hanging lanterns, timber supports, a cart full of ore, cracks in the ceiling with loose rocks.
5. `ch3_crystal_cave`：Scene: an underground cave full of large glowing blue and violet crystals, rune stones carved by dwarves, soft magical light.
6. `ch3_underground_river`（水門の歯車を壊す）：Scene: an underground river in a cavern, a huge wooden water wheel and an iron sluice gate with big gears, mist and dripping water.
7. `ch3_forge_gate`：Scene: a massive stone city gate built into the mountain, iron doors with hammer emblems, many chimneys with smoke rising behind.
8. `ch3_furnace_plaza`（中ボス：鍛冶の名工）：Scene: a wide stone plaza with a giant glowing furnace and a huge anvil in the center, sparks flying, tools hanging on racks.
9. `ch3_smelter`：Scene: a smelting workshop with channels of glowing molten iron flowing across a dark stone floor, big crucibles, heat haze.
10. `ch3_artisan_street`（動力炉を壊す）：Scene: a narrow street of dwarven workshops with shop signs shaped like tools (no text), carts of goods, and a strange brass clockwork machine with a glowing core in the middle.
11. `ch3_royal_shaft`：Scene: a deep royal mine tunnel decorated with gold trim and carved stone pillars, gold veins in the walls, banners with a crown and hammer emblem.
12. `ch3_mountain_throne`（ボス：ドワーフの王）：Scene: a colossal underground hall carved from the mountain, a stone throne on a high dais, rivers of molten metal glowing on both sides, giant carved dwarf statues.

---

## C. 地面のセット（5つ）
L1：不透明のシームレスな1枚 → `ArtSource/raw/ground/ch3_<名前>_l1.png`（1254x1254、1ドット≒10px。マゼンタ背景は使わない）
L2〜L4：上の段＝広い模様4つ、中の段＝茂み・小物4つ、下の段＝小物6つのシート → `ArtSource/raw/ground/ch3_<名前>_sheet.png`

**C-1. 渓谷（1・2面）** `canyon`
```
Seamless tileable top-down ground texture in pixel art, viewed straight from above, 1254x1254 pixels where each pixel dot is about 10 pixels, opaque, no magenta, no objects, no shadows from above.
Dry red-brown canyon ground: packed reddish dirt and small gravel, a few flat layered rock patches, warm dusty colors, even so it tiles without visible seams.
```
```
Top-down pixel art ground decal sheet on a flat magenta (#FF00FF) background, viewed straight from above, 16-bit, crisp, wide gaps between pieces, no text.
Top row: 4 broad irregular patches: darker red gravel, flat layered sandstone, dry cracked mud, pale dust.
Middle row: 4 tufts: dry desert grass tuft, a small thorny shrub, a cluster of red pebbles, a small cactus-like succulent.
Bottom row: 6 small details: a few pebbles, an old bone, a rusty nail, a small animal skull, a broken pickaxe head, a crack in the rock.
```
**C-2. 鉱山（3・4・11面）** `mine`
```
Seamless tileable top-down ground texture in pixel art, viewed straight from above, 1254x1254 pixels where each pixel dot is about 10 pixels, opaque, no magenta.
Dark grey mine tunnel floor: packed dark earth and crushed stone, scattered small coal bits, cool dim colors, even so it tiles without visible seams.
```
```
Top-down pixel art ground decal sheet on a flat magenta (#FF00FF) background, viewed straight from above, 16-bit, crisp, wide gaps between pieces, no text.
Top row: 4 broad patches: a short straight section of mine-cart rails on wooden sleepers, a pile of loose gravel, a dark coal dust stain, wooden planks laid on the floor.
Middle row: 4 pieces: a small pile of ore with glints of metal, a coiled rope, a dropped shovel, a small heap of rubble.
Bottom row: 6 small details: coal lumps, a lantern on the floor, iron spikes, a glinting gold nugget, a wooden wedge, a dwarf boot print.
```
**C-3. 洞窟（5・6面）** `cave`
```
Seamless tileable top-down ground texture in pixel art, viewed straight from above, 1254x1254 pixels where each pixel dot is about 10 pixels, opaque, no magenta.
Damp cave floor of smooth dark blue-grey rock with faint wet shine and tiny glittering mineral specks, even so it tiles without visible seams.
```
```
Top-down pixel art ground decal sheet on a flat magenta (#FF00FF) background, viewed straight from above, 16-bit, crisp, wide gaps between pieces, no text.
Top row: 4 broad patches: a shallow clear underground puddle, smooth wet rock, a patch of pale cave moss, a field of tiny blue crystals.
Middle row: 4 pieces: a small cluster of glowing blue crystals, a stalagmite stump, glowing cave mushrooms, a carved rune stone slab.
Bottom row: 6 small details: a single small crystal, a water drip ripple, a pebble, a glowing spore, a crystal shard, a crack with blue light.
```
**C-4. 鍛冶の街（7・8・10面）** `forge_town`
```
Seamless tileable top-down ground texture in pixel art, viewed straight from above, 1254x1254 pixels where each pixel dot is about 10 pixels, opaque, no magenta.
A dwarven town street of large square grey stone paving slabs, slightly worn, with soot stains, even so it tiles without visible seams.
```
```
Top-down pixel art ground decal sheet on a flat magenta (#FF00FF) background, viewed straight from above, 16-bit, crisp, wide gaps between pieces, no text.
Top row: 4 broad patches: soot-blackened stones, a round iron drain cover with a hammer emblem, a mosaic of an anvil, scattered metal shavings.
Middle row: 4 pieces: a small pile of iron ingots, a dropped hammer, a bucket of water, a short stack of firewood.
Bottom row: 6 small details: glowing ember sparks, a horseshoe, a coin, an iron nail, a gear, a chip of coal.
```
**C-5. 溶鉱炉（9・12面）** `smelter`
```
Seamless tileable top-down ground texture in pixel art, viewed straight from above, 1254x1254 pixels where each pixel dot is about 10 pixels, opaque, no magenta.
Black volcanic stone floor with thin cracks glowing dull orange from heat beneath, dark and hot, even so it tiles without visible seams.
```
```
Top-down pixel art ground decal sheet on a flat magenta (#FF00FF) background, viewed straight from above, 16-bit, crisp, wide gaps between pieces, no text.
Top row: 4 broad patches: a short channel of glowing molten iron, a cooled black slag puddle, hot glowing cracks, an iron grate floor.
Middle row: 4 pieces: a cooling ingot glowing red, a small slag heap, an iron crucible tipped over, a chain on the floor.
Bottom row: 6 small details: floating embers, a glowing drop of metal, a soot mark, a cracked brick, a tiny flame, a metal scrap.
```

---

## D. 地上物（5つのシート）　→ `ArtSource/raw/objects/ch3_<名前>_objects.png`
共通の書き出し：
```
Pixel art game objects sprite sheet on a flat magenta (#FF00FF) background, 16-bit, crisp 1-pixel dark outlines, front view slightly from above, wide gaps between objects, no text.
```
- D-1 `canyon`：Objects for a red rock canyon: 1. a tall layered red rock pillar, 2. a large boulder, 3. a small rock, 4. a dead twisted tree, 5. a dwarven stone waymarker with a hammer carving, 6. a short rope bridge post with ropes, 7. a dry thorny bush.
- D-2 `mine`：Objects for a dwarven mine: 1. a wooden mine-cart full of ore on rails, 2. a timber support frame, 3. a hanging lantern on a post, 4. a stack of wooden crates, 5. a pile of ore rocks, 6. a wooden watch tower (big), 7. a wheelbarrow with a pickaxe.
- D-3 `cave`：Objects for a crystal cave: 1. a large cluster of glowing blue crystals, 2. a tall stalagmite, 3. a carved dwarven rune pillar, 4. a group of glowing mushrooms, 5. a rock with crystal veins, 6. a small underground pond, 7. a broken stone archway (big).
- D-4 `forge_town`：Objects for a dwarven forge town: 1. a stone chimney with smoke, 2. an anvil on a stump, 3. a weapon rack with axes and hammers, 4. barrels of ale, 5. a stone lamp post, 6. a hanging banner with a hammer and crown emblem, 7. a small stone workshop house (big).
- D-5 `smelter`：Objects for a smelting hall: 1. a large glowing crucible on legs, 2. a stack of iron ingots, 3. a giant bellows, 4. a pile of black slag, 5. an iron chain hanging from a frame, 6. a carved stone dwarf statue (big), 7. a brazier with fire.

---

## E. 敵の部品（ドワーフ）　→ `ArtSource/raw/enemy_parts/<名前>_sheet.png`
1章・2章と同じ並び：上の段に組み上げた見本、下の段に部品を左から。**顔は黒い空洞**（中身の無い殻）。**武器は描かない**（奪える武器と同じ絵を持たせる）。
ドワーフの印：背が低くがっしり、太い腕。**黒い空洞の下に、編み込んだ濃いひげ**（ひげも殻の一部。顔は無い）。

共通の書き出し（各プロンプトの頭に入れる）：
```
Pixel art game sprite sheet on a flat magenta (#FF00FF) background, 16-bit era, crisp 1-pixel dark outlines, front view slightly from above, no text, no weapon in the hands.
The character is a short, stocky, broad-shouldered dwarf, but an empty hollow shell: where the face should be there is only a pitch-black empty hole, no eyes, no face, no skin. A thick braided beard hangs below the black hole (the beard is part of the shell).
Top row (centered): the fully assembled character, floating, arms slightly out to the sides, empty hands closed as if gripping something.
Bottom row, left to right, each part separated by wide gaps, parts must not touch:
```
上の書き出しの後に、それぞれ次の部品を付ける（1. 頭　2. 胴　3・4. 上腕（左右）　5・6. 手（左右）　7. 腰の小物）：

**武器の敵**
- E-1 `dwarf_miner`（鉱夫・つるはし）：1. head: a leather miner's cap with a small candle lantern on top, brown braided beard 2. torso: a dirty brown work shirt with suspenders and a tool belt 3-4. rolled sleeve with strong forearm 5-6. thick leather glove, closed fist 7. a small pouch of ore
- E-2 `dwarf_smith`（鍛冶屋・戦鎚）：1. head: bald with a sweatband, black braided beard tied with iron rings 2. torso: a heavy leather apron over a bare stocky chest 3-4. bare muscular arm with soot 5-6. heavy smith glove 7. a pair of tongs
- E-3 `dwarf_tunnel_guard`（坑道の衛兵・鉄の大盾＋手斧）：1. head: a round iron helmet with cheek guards, red braided beard 2. torso: chain mail with an iron breastplate and a hammer emblem 3-4. iron shoulder plate 5-6. iron gauntlet 7. a horn on a strap
- E-4 `dwarf_crossbowman`（石弓兵・石弓）：1. head: a leather cap with goggles pushed up, grey braided beard 2. torso: a padded jerkin with a bolt bandolier 3-4. padded sleeve 5-6. fingerless glove 7. a quiver of short heavy bolts
- E-5 `dwarf_blaster`（発破師・発破筒）：1. head: a scorched leather hood with smoked goggles, singed beard 2. torso: a vest with rows of small explosive tubes (unlit) 3-4. scorched sleeve 5-6. thick fireproof glove 7. a coil of fuse
- E-6 `dwarf_runecarver`（ルーン刻み・ルーンの盾＋宿木の杖）：1. head: a deep blue hood with glowing rune embroidery, white braided beard 2. torso: blue robes with a belt of rune stones 3-4. wide blue sleeve 5-6. hand with glowing blue rune tattoos 7. a chisel and small hammer
- E-7 `dwarf_bouncer`（酒場の用心棒・両刃の大斧）：1. head: wild hair with a headband, huge braided ginger beard 2. torso: a sleeveless leather vest showing a huge chest 3-4. massive bare arm with bracers 5-6. spiked leather glove 7. a beer mug on a chain
- E-8 `dwarf_royal_guard`（近衛の重装兵・鉄の大盾＋戦鎚。とても硬い）：1. head: a full gold-trimmed great helm with a crest, the black hole visible through the visor, beard braided with gold 2. torso: thick plate armor with gold trim and the royal crown-and-hammer emblem 3-4. huge pauldron 5-6. heavy plate gauntlet 7. a royal tabard flap

**スキルの敵**
- E-9 `dwarf_furnace_keeper`（炉の番人・鍛え直し）：1. head: a soot-covered cap, beard with glowing ember sparks in it 2. torso: a heat-proof coat with a glowing orange coal pendant 3-4. thick sleeve 5-6. glove holding nothing, faint orange glow 7. a small bag of coal
- E-10 `dwarf_ale_carrier`（酒樽運び・不屈の酒）：1. head: a cloth cap, bushy beard with foam 2. torso: an apron with a small keg strapped to the back 3-4. rolled sleeve 5-6. bare hand 7. a tankard
- E-11 `dwarf_hexer`（鉱山の呪い師・地鳴り）：1. head: a hood made of rough sackcloth with stone beads, long grey beard with stone charms 2. torso: a robe hung with bone and stone talismans 3-4. thin sleeve with beads 5-6. bony hand with stone rings 7. a pouch of rune pebbles
- E-12 `dwarf_blast_chief`（発破頭・落盤）：1. head: a helmet with a big lamp and a red stripe, burly black beard 2. torso: a reinforced vest with a whistle and a red sash 3-4. armored sleeve 5-6. glove 7. a detonator box with a plunger
- E-13 `dwarf_veteran`（古参の盾持ち・鉄壁）：1. head: a dented old helmet, white braided beard with scars on the shell 2. torso: old battered armor with many repairs 3-4. scarred shoulder plate 5-6. worn gauntlet 7. a medal on a ribbon
- E-14 `dwarf_guide`（坑道の案内人・坑夫の灯）：1. head: a cap with a large glowing lantern lens, short tidy beard 2. torso: a jacket with a map case and rope 3-4. sleeve with a compass strap 5-6. glove 7. a lantern hanging from the belt (glowing warm yellow)

**中ボス・ボス**（ほかより大きく、肩当てなどで豪華に）
- E-15 `dwarf_mine_boss`（中ボス：鉱山の親方）：A big, battle-hardened mine foreman. 1. head: a huge iron mining helmet with two lamps, a wide braided brown beard 2. torso: a reinforced leather coat with iron plates and a foreman's badge 3-4. massive arm with an iron shoulder guard 5-6. huge iron-knuckled glove 7. a ring of big keys
- E-16 `dwarf_master_smith`（中ボス：鍛冶の名工）：A legendary master blacksmith, proud. 1. head: a fine leather cap with goggles of polished brass, long silver beard braided with gold rings 2. torso: an embroidered master's apron over chain mail, a medal of the forge guild 3-4. arm with a glowing brass bracer 5-6. fine smith glove with gold trim 7. a small golden hammer charm
- E-17 `dwarf_king`（ボス：ドワーフの王）：The mighty king of the mountain, much larger than other dwarves, regal and fearsome. 1. head: a heavy golden crown on an iron helmet, a magnificent long braided beard with gold clasps and gems 2. torso: ornate gold and dark iron plate armor with a fur mantle and the royal crown-and-hammer emblem 3-4. huge golden pauldron 5-6. massive gold-trimmed gauntlet 7. a royal seal ring on a chain
- E-18 `dwarf_king` の立ち絵（タップ詳細・図鑑で黒塗りで出す） → `ArtSource/raw/story/dwarf_king_portrait.png`
```
Pixel art character portrait, upper body, three-quarter view, on a flat magenta (#FF00FF) background, 16-bit era, detailed, crisp outlines, no text.
The mighty dwarf king of the mountain: a heavy golden crown on an iron helmet, a magnificent long braided beard with gold clasps and gems, ornate gold and dark iron plate armor with a fur mantle, resting both hands on a huge double-bladed axe planted in front of him, a royal battle banner behind his shoulder. Stern, proud, unshakable expression.
```

**からくりの番兵（10面。4章の機械を少し見せる）**
- E-19 `clockwork_sentinel`：
```
Pixel art game sprite sheet on a flat magenta (#FF00FF) background, 16-bit era, crisp 1-pixel dark outlines, front view slightly from above, no text.
A squat brass clockwork guardian robot built by dwarves, riveted plates, a round glass window in the chest showing a glowing orange power core, small pipes venting steam, no face (a dark slit visor).
Top row (centered): the fully assembled machine, floating, arms slightly out to the sides.
Bottom row, left to right, each part separated by wide gaps, parts must not touch:
1. head: a brass dome with a dark slit visor 2. torso: riveted brass body with the glowing core window 3-4. brass piston arm 5-6. three-fingered brass claw 7. a small gear on a chain
```

---

## F. 動物の部品（少なめ・2種類）　→ `ArtSource/raw/enemy_parts/<名前>_sheet.png`
2章で作り直した時と同じ見え方（上から見下ろし、顔がこちらを向き、少し怖い）。共通の書き出し：
```
Pixel art game sprite sheet on a flat magenta (#FF00FF) background, 16-bit era, thick dark 1-pixel outlines, realistic wild animal (not cute, no big shiny eyes), slightly fierce, muted natural colors.
Viewed from high above at a steep angle: the animal walks straight toward the viewer, its face looking up at the viewer, the back and body seen from above as a rounded shape, legs sticking out at the sides of the body.
Top row (centered): the fully assembled animal.
Bottom row, left to right, each part separated by wide gaps, parts must not touch:
```
- F-1 `rock_lizard`（岩とかげ・樹皮の構え）：a big stocky lizard with a back covered in rough stone-like scales, grey and rust colors. Parts: 1. head 2. body 3-4. front legs 5-6. hind legs 7. thick tail
- F-2 `mole`（土竜・落盤）：a large burrowing mole with huge digging claws, dark grey velvety fur, a pink pointed snout. Parts: 1. head 2. round body 3-4. big front digging claws 5-6. small hind legs 7. short tail

---

## G. 武器の絵（2枚）　→ `ArtSource/raw/ch3/weapons/sheet_a.png`・`sheet_b.png`
ゲームでは高さ約100ドット。共通の書き出し：
```
Pixel art weapon sprite sheet on a flat magenta (#FF00FF) background, 16-bit era, crisp 1-pixel dark outlines, each weapon drawn upright (blade, head or tip pointing up), wide gaps between weapons, no text, no hands.
Sturdy dwarven weapons, heavy and well-crafted, iron, bronze and dark wood, with hammer and mountain motifs:
```
**G-1（6つ）**
1. pickaxe: a dwarven mining pickaxe with a sharp iron head and a short sturdy wooden handle bound with leather
2. war hammer: a heavy square-headed iron war hammer with bronze bands and a thick handle
3. double-bladed axe: a large double-bladed battle axe with two crescent iron blades and a bronze core
4. heavy crossbow: a compact heavy crossbow of dark wood and iron with a thick string and a loaded short bolt
5. blasting tube: a short iron tube packed with blasting powder, a fuse sticking out of the top, red warning bands
6. iron great shield: a tall rectangular iron tower shield with rivets and a hammer emblem

**G-2（5つ）**
1. rune shield: a round dwarven stone-and-iron shield carved with glowing blue runes
2. earth breaker: a giant war hammer whose stone head is cracked with glowing orange lines, like a piece of the mountain
3. unbreakable shield: a massive round shield of dark polished steel with gold rim and a central glowing forge emblem, flawless and heavy
4. king's twin axe: an ornate royal double-bladed axe of gold and dark iron, gems on the core, crown engraving
5. royal war banner: a tall battle standard on an iron pole with a pointed tip, a dark red banner with a gold crown-and-hammer emblem

---

## H. スキルのアイコン（2枚・10個）　→ `ArtSource/raw/ch3/skills/sheet_a.png`・`sheet_b.png`
2章のアイコンと同じ（枠なし、絵と光の効果だけ、約70ドット）。共通の書き出し：
```
Pixel art skill icon sheet on a flat magenta (#FF00FF) background, 16-bit era, crisp outlines, dynamic emblem-like icons without frames, each about 70x70 pixels, wide gaps between icons, no text.
```
**H-1（5つ）**
1. Reforge: a glowing red-hot sword blade on an anvil with a hammer striking it, bright sparks
2. Ground Rumble: cracked ground with shockwave rings spreading out and shards of a broken armor plate
3. Rockfall: big boulders falling from a cracked cave ceiling onto a glowing target mark
4. Iron Wall: a thick iron shield with arrows bouncing back off it, a reflecting glint
5. Stout Ale: a foaming wooden tankard of ale with a fierce red aura and a small cracked shield beside it

**H-2（5つ）**
1. Miner's Lamp: a warm glowing miner's lantern with light rays and small star sparkles
2. Great Cave-in: three huge boulders crashing down in a row, leaving a wall of stacked rocks
3. Quenching: a red-hot axe plunged into water with a burst of steam and glowing orange edges
4. Mountain's Guard: a golden mountain-shaped shield with a crown, a strong reflecting aura
5. All-Out Charge: a raised royal double axe with many weapons (axes, hammers, crossbows) flying forward together in a wave

---

## I. アクセサリ（1枚・2個）　→ `ArtSource/raw/ch3/accessories.png`
```
Pixel art RPG item icon sheet on a flat magenta (#FF00FF) background, 2 items in one row with wide gaps, each about 48x48 pixels, 16-bit era, crisp 1-pixel dark outlines, no text.
1. Ore Ring: a thick iron ring set with a rough glittering ore stone
2. Heavy Bracelet: a massive iron bracelet with bronze bands and a small hanging weight
```

---

## J. 壊す置物・技の見た目（1枚）　→ `ArtSource/raw/ch3/special_objects.png`
特殊な勝利条件（オブジェクトを壊す）と、技の見た目に使う。
```
Pixel art game objects sprite sheet on a flat magenta (#FF00FF) background, 16-bit, crisp 1-pixel dark outlines, front view slightly from above, wide gaps between objects, no text.
Row 1 (things to destroy, each drawn intact and then cracked/damaged next to it):
1. a wooden gunpowder barrel with red bands and a skull-free hazard mark (intact), 2. the same barrel cracked and leaking black powder,
3. a big iron sluice-gate gear wheel on a stone frame (intact), 4. the same gear cracked and bent,
5. a brass clockwork power core: a glass sphere with a glowing orange core in a brass cage (intact), 6. the same core cracked with sparks.
Row 2 (skill and weapon effects):
7. a large fallen boulder (for a rock wall), 8. a pile of 3 stacked boulders forming a short wall,
9. a long glowing crack in the ground (earth fissure) seen from above, 10. a dwarven blasting tube lying on the ground with a burning fuse,
11. a dark red royal battle banner planted in the ground (from the front).
```
