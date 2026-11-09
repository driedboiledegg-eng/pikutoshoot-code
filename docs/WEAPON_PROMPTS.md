# 武器の絵のプロンプト（作り直し。2026-11-08 開始）

`docs/WEAPON_ART_PLAN.md` の表（武器ごとの「必要な絵」）を、そのまま生成の指示にした物。**1本の武器＝1枚のシート**。シートは同じ大きさの升を横1列に並べ、升の順は表の「必要な絵」の順（待機→攻撃→分離→弾→設置）。`Tools/generate_art.py docs/WEAPON_PROMPTS.md --list` で何が作られるか見られる（置き場所に `/weapons/` が入っているので横長 1536x1024 で出る）。

作ってから：升ごとに切り出し → 決まりの大きさに縮める（長物 32×96・中物 48×64・小物 64×64、弾は小12・中20・大32） → `Assets/assets/weapons_v2/` に置く → `WeaponData` に付ける。

## 共通の書き出し（武器のシート）
→ `ArtSource/raw/weapons/v2/<名前>.png`
```
Pixel art weapon sprite sheet on a flat magenta (#FF00FF) background. Style reference: rustic hand-crafted medieval gear in rich, densely detailed 16-bit pixel art, like the old weapons of this game (a plank shield bound with rope, a knotted branch hand axe, a cracked carved wooden sword): every surface is textured pixel by pixel (visible wood grain and knots, cracks and chips, rope and cloth wrappings with frayed ends, hammer marks and rust on iron), a thick dark 1-pixel outline, strong light from the top-left with deep shadows, a limited warm palette (old wood browns, dull iron grey, twine, leather, bone), realistic rugged proportions. NO cartoon shine, NO sparkles, NO stars, NO bright saturated colors, NO smooth rounded toy shapes; any magic glow is faint and smoky. No text, no hands, no characters. The sheet is ONE horizontal row of equal square cells with wide magenta gaps so nothing touches; each cell holds exactly one sprite centered, and each sprite fills most of its cell height so it can carry detail. Long weapons are drawn upright (tip up). Keep every sprite in the same style, palette and light direction so they match in game. Draw the cells in this exact order:
```
**2026-11-08 この書き出しで作風が決まった**（獣使いの手引書・投石紐・潮見の槍で確認。木目・縄・ひびが入り、光は煙るように）。以降の章も同じ書き出しで出す。

作風の手本は `ArtSource/raw/weapons/hand_axe.png`・`wooden_sword.png`・`crude_shield.png`（1章の最初に作った物。縦長1枚に1本で、木目・縄・ひびまで描き込んだ無骨な手作りの道具）。2026-11-08 の1回目（鮮やかで丸くキラキラ）と2回目の書き出し（暗く・くすんで。git 6dcc55d5）はやめて、この手本に寄せた。

上の書き出しの後に、それぞれ次の行を付ける（升の数と中身）。

### 1章 失われた海底大陸（11本・17升）
世界観：潮と地震で地図が失われる大陸の、海辺の小さな村。流木・貝・縄・使い古した木と鉄、少しの青銅。派手な光は無し。

1. `ch1_hand_axe`：1 cell. Cell 1: a woodcutter's hand axe, short worn wooden handle, chunky iron head with a chipped edge, a bit of rope around the grip.
2. `ch1_sling`：2 cells. Cell 1: a shepherd's sling made of braided cord and a leather pouch, drawn hanging straight with a grey round stone sitting in the pouch. Cell 2: a single small round grey stone (projectile) with a light highlight.
3. `ch1_fisher_harpoon`：2 cells. Cell 1: a fisherman's harpoon, a long driftwood shaft with a barbed bronze tip and a short coil of rope tied below the head. Cell 2: a short straight segment of thick hemp rope (will be repeated to draw the line), horizontal, same thickness as the rope on the harpoon.
4. `ch1_tide_spear`：2 cells. Cell 1: a village gate guard's spear, plain wooden shaft and a leaf-shaped iron head with a blue-green sea-glass bead under the head. Cell 2: the same spear as a GREAT spear, about 1.5 times longer and thicker, head glowing faintly blue-green like a rising tide (big projectile).
5. `ch1_hunting_bow`：2 cells. Cell 1: a hunter's shortbow of dark wood with a leather grip and a taut string, drawn upright. Cell 2: a plain hunting arrow, straight, iron head, grey goose feather fletching (thin and long).
6. `ch1_beast_tamer_book`：3 cells. Cell 1: a closed handbook with a worn green leather cover, a leaf emblem and a strap. Cell 2: the same book open, pages fanned, a soft green glow rising from the pages. Cell 3: a small round glowing leaf-green ball of light with a tiny leaf inside (projectile).
7. `ch1_sling_staff`：1 cell. Cell 1: a watchman's staff sling, a long wooden staff with a forked top holding a leather cradle and cords, a stone resting in the cradle (the stone projectile is shared with ch1_sling).
8. `ch1_grass_sickle`：1 cell. Cell 1: a grass-cutting sickle, short wooden handle and a wide curved thin iron blade, slightly rusty.
9. `ch1_hoe`：1 cell. Cell 1: a farmer's hoe, long wooden handle, broad flat iron blade with dried soil on it.
10. `ch1_old_wooden_sword`：1 cell. Cell 1: the village chief's ancient wooden sword carved from a single piece of old sacred tree, dark polished grain, faint pale rings in the wood, a simple cord-wrapped grip (this exact shape returns in chapter 12 as the holy tree sword).
11. `ch1_plank_shield`：1 cell. Cell 1: a carpenter's plank shield, a few vertical planks nailed together with iron bands and a rope handle visible at the edge, square-ish with rounded corners.

### 2章 聖樹の閉ざされた国（13本・27升）
世界観：聖樹に閉ざされたエルフの国。白木と若葉、樹皮、翠玉、宿り木。魔法の光は葉の緑と白で、煙るように（キラキラ無し）。物理の弾（石・矢・槍）と区別が付くように、魔法の弾は「光の玉」。

1. `ch2_forest_javelin`：1 cell. Cell 1: a forest patrol's throwing javelin, slender pale-wood shaft with bark left on part of it, narrow bronze head with barbs, a leather thong near the middle.
2. `ch2_leaf_dagger`：1 cell. Cell 1: a kingdom soldier's leaf-shaped dagger, slim green-tinted steel blade, bark-wrapped grip, a small leaf-shaped pommel.
3. `ch2_leaf_bow`：2 cells. Cell 1: a magic archer's bow of pale white wood with living leaves sprouting from the limbs, a string of braided green fiber. Cell 2: an arrow made of pale light, thin and long, soft white glow with a faint leaf-shaped head (magic projectile, no sparkles).
4. `ch2_forest_grimoire`：3 cells. Cell 1: a closed grimoire bound in bark and moss-green leather with a silver leaf clasp. Cell 2: the same grimoire open, pages covered in vine patterns, a faint smoky green light rising. Cell 3: a small dim green orb of light with a smoky edge (small magic projectile).
5. `ch2_branch_staff`：3 cells. Cell 1: a magic soldier's staff made of a living branch with a cluster of young leaves and a knot at the top, rope-wrapped grip. Cell 2: a big heavy orb of pale-green light, dense and smoky, slow-looking (large magic projectile). Cell 3: a tangle of thin living branches and leaves curling into a loose ball shape (overlay that wraps around a hit enemy).
6. `ch2_sacred_tree_piercer`：3 cells. Cell 1: the elven archer commander's great longbow carved from the sacred tree, pale white wood with bark inlays and a silver grip, taut. Cell 2: the same longbow drawn, the string pulled back and the whole bow glowing faintly white with light gathering at the grip. Cell 3: a straight horizontal beam segment of white-green light, thin and even (will be stretched into the instant flash line).
7. `ch2_jade_ring`：2 cells. Cell 1: a court mage's thin silver chain pendant with a jade (dark green) ring hanging from it, drawn hanging straight. Cell 2: a dense dark-green bolt of light shaped like a short flame (medium defensive magic projectile).
8. `ch2_flower_warden_grimoire`：7 cells. Cell 1: a closed grimoire with a cover of pressed petals and bark, a thorny vine clasp. Cell 2: the same grimoire open, pages showing rose drawings, faint pink-green smoky light. Cell 3: a small glowing seed, teardrop-shaped, dim warm light (small projectile). Cells 4,5,6: a thorny rose bush blooming in three stages, bud, half open, fully open, dark green leaves and deep red petals, seen from the front, roughly round. Cell 7: the same rose bush withering, petals falling, dull colors.
9. `ch2_sapling_staff`：2 cells. Cell 1: a defense mage's short staff cut from a young sapling, pale bark, a fork at the top holding a small seed pod, twine grip. Cell 2: a small pale seed with a whitish glow (small defensive projectile, lighter in color than the flower warden's seed).
10. `ch2_millennium_tree_greatsword`：4 cells. Cell 1: a huge greatsword carved from a thousand-year tree, dark heartwood blade with faint pale rings, a wide bark-covered guard, rope-and-leather grip, faint smoky green light along the edge. Cells 2,3,4: a ring of young leaves spreading outward in three stages, small ring, medium ring, wide thin ring, drawn as a circle of leaves and light seen from above (area effect frames).
11. `ch2_branch_leaf_spear`：1 cell. Cell 1: a royal guard's long spear with a pale wood shaft, a leaf-shaped silver head, small branches and leaves growing just below the head, a green cord tassel.
12. `ch2_forest_leaf_sword`：1 cell. Cell 1: a kingdom soldier's plain straight sword with a leaf-green steel blade, simple crossguard shaped like two leaves, bark grip, faint pale light on the edge.
13. `ch2_white_branch_guard_sword`：1 cell. Cell 1: the prince's twin guard sword, a slender straight sword of pale white wood and silver, the blade shaped like a long white branch, a silver leaf guard, a white cord grip (a second translucent copy is made in game, do not draw it).

### 3章 ドワーフの鉱山（11本・18升）
世界観：ドワーフの鉱山と鍛冶。鉄灰・深鉄（青黒）・銅・煤けた木。重く厚く、槌目と鋲。魔法は鉱石の杖だけ（結晶の光は鈍い青緑）。

1. `ch3_double_bit_throwing_axe`：1 cell. Cell 1: a miner's double-bit throwing axe, two broad iron blades back to back with hammer marks, a short thick oak handle with an iron cap and a leather loop.
2. `ch3_throwing_hammer`：1 cell. Cell 1: a blacksmith's throwing hammer, compact square iron head with a rounded face and a leather-wrapped short handle, a cord at the end.
3. `ch3_iron_crossbow`：2 cells. Cell 1: a mine guard's heavy iron crossbow seen from the side, thick iron prod, dark wooden stock with iron bands, a winding crank. Cell 2: a heavy iron bolt, thick and short, square iron head, leather vanes (thin long projectile but thick).
4. `ch3_deep_iron_twin_axe`：3 cells. Cell 1: the dwarf king's twin-bladed axe of deep blue-black iron, two curved blades with copper inlays, a thick iron haft with rune-like chisel marks. Cells 2,3: the same axe spinning in place, two frames of rotation (axe tilted at different angles with a faint grey motion blur ring around it).
5. `ch3_intercept_crossbow`：2 cells. Cell 1: a gate guard's small light crossbow seen from the side, slim prod, plain wood, a simple lever. Cell 2: a small short bolt, plain iron tip, wooden shaft (small projectile).
6. `ch3_iron_breaker_maul`：1 cell. Cell 1: the royal forge master's giant maul, a massive rectangular iron head with deep hammer marks and copper rivets, a long reinforced oak handle with iron rings.
7. `ch3_iron_hammer`：1 cell. Cell 1: a blacksmith's one-handed forging hammer, iron head with one flat face and one wedge face, worn wooden handle, soot stains.
8. `ch3_mining_pickaxe`：1 cell. Cell 1: a miner's pickaxe, long wooden handle with a worn grip, iron head with one sharp pick and one flat chisel, dust and small chips.
9. `ch3_iron_tower_shield`：1 cell. Cell 1: a shield soldier's tall iron tower shield, slightly curved, riveted iron plates with a central ridge, dents and scratches, a leather strap visible at one edge.
10. `ch3_ball_and_chain`：3 cells. Cell 1: a mine guard's flail handle alone, a short thick wooden handle with an iron cap and a chain ring on top, no chain and no ball attached. Cell 2: a heavy spiked iron ball alone, round with short pyramid spikes and a chain ring (separate part). Cell 3: a single short piece of thick iron chain, two or three links, horizontal (will be repeated between the handle and the ball).
11. `ch3_ore_staff`：3 cells. Cell 1: a gem cutter's staff, a dark wooden rod with a cluster of raw blue-green ore crystals bound to the top with copper wire. Cell 2: a jagged shard of blue-green crystal with a dim inner glow (medium magic projectile). Cell 3: a pillar of blue-green crystal growing out of a bit of rocky ground, jagged, dim glow (placed object).

### 4章 蒸気機関の雪国（10本・23升）
世界観：蒸気と機械の雪国。真鍮・銅・黒鉄・革・霜の付いたガラス・小さな管と計器。銃は横向き。魔法は宝石と薬品の色（鈍い）。

1. `ch4_throwing_hammer_heavy`：3 cells. Cell 1: a dwarven smith soldier's throwing war hammer, a brass-banded iron head with a steam valve on top, a short reinforced handle. Cells 2,3: a shockwave ring on the ground in two stages, small thick ring then wide thin ring, grey dust and frost (impact effect frames).
2. `ch4_mechanical_crossbow`：2 cells. Cell 1: an engineer's mechanical crossbow seen from the side, steel prod, brass gears and a crank on the stock, a small magazine of bolts. Cell 2: a polished steel bolt with brass fletching (thin long projectile).
3. `ch4_frost_crystal_machinegun`：2 cells. Cell 1: the princess's frost crystal machine gun seen from the side, a long brass barrel with cooling fins covered in frost, a drum of pale blue crystals, an ornate silver grip. Cell 2: a small pale blue ice crystal bullet, pointed, frosty (small projectile).
4. `ch4_steam_harpoon_gun`：2 cells. Cell 1: a mine worker's steam harpoon gun seen from the side, a thick iron tube with a brass boiler and a pressure gauge, a harpoon loaded in the muzzle. Cell 2: a heavy iron harpoon, barbed head, thick shaft, no rope (thin long projectile but thick).
5. `ch4_intercept_cannon`：4 cells. Cell 1: an artillery soldier's small portable cannon seen from the side, short wide brass barrel on an iron cradle with a hand grip. Cell 2: a round black iron cannonball with a lit fuse stub (large projectile). Cells 3,4: the cannonball bursting in two stages, a flash of fire with iron fragments, then a cloud of grey smoke and frost.
6. `ch4_rotary_drill`：2 cells. Cell 1: a tunnel guard's arm-mounted rotary drill, a conical steel drill bit with spiral grooves on a brass housing with pipes, a leather arm strap. Cell 2: the same drill spinning, the bit drawn with motion blur, sparks and dust at the tip.
7. `ch4_gem_gun`：2 cells. Cell 1: a gem cutter's gem pistol seen from the side, a brass pistol with a faceted dark red gem set in the chamber, a wooden grip. Cell 2: a faceted gem bullet, a hard dark red polyhedron with a dim inner light, not a glowing orb (medium magic projectile).
8. `ch4_alchemy_launcher`：4 cells. Cell 1: a chemist's alchemy launcher, a brass cup-shaped catapult arm on an iron frame with two racks of small glass vials, one red, one blue. Cell 2: a small round glass vial of red liquid with a cork and a cloth wick (medium projectile). Cell 3: the same vial with blue liquid. Cell 4: a burst of mixed red and blue liquid with glass shards and purple vapor (reaction effect).
9. `ch4_floating_orb`：2 cells. Cell 1: a mana researcher's brass stand alone, a small ornate tripod base with a ring cradle at the top, frost on the brass, empty. Cell 2: a round pale violet mana orb with a dim smoky inner light and a thin brass band around it (separate floating part).
10. `ch4_resonance_sword`：2 cells. Cell 1: an elven mana engineer's resonance sword, a slim steel blade with a tuning-fork split near the tip, brass fittings and copper wire wrapped on the guard, a faint violet hum glow. Cell 2: a small resonance mark, a ring of thin violet lines like sound waves (overlay placed on marked enemies).
