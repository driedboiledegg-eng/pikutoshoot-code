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

**2〜12章の117枚も 2026-11-08 にそろった。** 見直した結果、出し直すのは `ch8_bloodline_prayer_beads` だけ（升2の濡れた数珠が升1と同じに見えた。文章を強めた）。他は升の数・並び・作風とも狙いどおり。

**1章の11枚は 2026-11-08 にそろった（`ArtSource/raw/weapons/v2/ch1_*.png`）。** 升の並び・色・作風は全部そろっている。木剣の形（真っ直ぐで幅広の一枚木の刃・年輪・紐巻きの鍔と柄・丸い柄頭）を12章の聖樹の木剣の文章に写した。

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

### 5章 王立魔法王国（13本・24升）
世界観：王立魔法王国。白い石と青い布、銀と結晶の杖、学院の本。騎士の鉄は磨かれているが使い込まれている。血の武器が初登場（血刃）。

1. `ch5_adventurer_longsword`：1 cell. Cell 1: an adventurer's longsword, plain straight steel blade with nicks, simple iron crossguard, worn leather grip, a travel-stained look.
2. `ch5_royal_knight_greatsword`：1 cell. Cell 1: the knight commander's greatsword, a long broad steel blade with a fuller, a wide guard engraved with the royal crest, blue cord grip, heavy pommel.
3. `ch5_knight_longsword`：1 cell. Cell 1: a royal knight's longsword, straight polished blade, crossguard with a small royal crest, blue and silver grip, a bit more ornate than the adventurer's sword.
4. `ch5_guardian_tower_shield`：1 cell. Cell 1: the heavy armored adventurer's great tower shield, very tall and wide, layered steel plates with a faint pale rune ring in the center, dents and scratches, a thick leather strap.
5. `ch5_crystal_staff`：3 cells. Cell 1: a royal mage researcher's staff of silver and dark wood with a small clear crystal held in a claw at the top. Cell 2: the same staff with the crystal grown huge, a large faceted crystal glowing with dense white-blue light at the top. Cell 3: a big faceted crystal shard glowing white-blue, dense and heavy (large magic projectile).
6. `ch5_academy_grimoire`：3 cells. Cell 1: a research student's grimoire closed, dark blue leather with silver star corners. Cell 2: the same grimoire open, pages showing star charts, faint blue smoky light. Cell 3: a star-shaped orb of pale blue light with a soft smoky edge (medium magic projectile).
7. `ch5_academy_fire_staff`：2 cells. Cell 1: an academy student's staff, dark wood with an iron cage at the top holding a steady dim flame. Cell 2: a ball of dim orange fire with dark smoke (medium projectile).
8. `ch5_guardian_magic_staff`：2 cells. Cell 1: an adventurer mage's staff of pale wood and silver with a flat crystal disc at the top. Cell 2: a horizontal segment of a flat band of pale light, even thickness, slightly translucent (will be stretched into the light path).
9. `ch5_guardian_crystal`：3 cells. Cell 1: the defense teacher's guardian crystal, a hovering cluster of pale blue crystals bound by a silver ring (the ring is the handle part). Cell 2: a pale blue crystal bolt, thick and pointed (medium defensive projectile). Cell 3: a small sharp crystal splinter (small projectile).
10. `ch5_magic_lance`：2 cells. Cell 1: a royal magic knight's lance, a long steel lance with a spiral silver tip and a faint blue light at the point, blue cloth near the grip. Cell 2: a horizontal segment of a thin straight beam of blue-white light (will be stretched into the long thrust).
11. `ch5_magic_sword`：1 cell. Cell 1: a mage soldier's magic sword, a straight blade with faint blue runes along the fuller, a silver guard with a small blue stone, dark grip.
12. `ch5_magic_shield`：1 cell. Cell 1: a defense mage's round shield of dark steel with a large silver rune circle engraved on the face, the runes glowing faintly blue, a leather strap at the edge.
13. `ch5_blood_blade`：2 cells. Cell 1: the academy headmaster's blood blade at rest, a short dagger-like blade of dried, darkened, cracked blood on a bone handle (small). Cell 2: the same weapon attacking, the blade grown into a long wide blade of fresh liquid blood, dripping, about twice the size, deep red with dark edges.

### 6章 商人の大陸（13本・25升）
世界観：商人の大陸、傭兵団の武器。団ごとの色：正義＝白と青、実力主義＝赤と鉄、少数精鋭＝金と黒、闇＝紫と黒。影の武器は紫の煙。

1. `ch6_mercenary_crossbow`：2 cells. Cell 1: a crossbow of the Justice company seen from the side, blue-white painted stock, steel prod, a small white emblem. Cell 2: a steel bolt with blue fletching (thin long projectile).
2. `ch6_thousand_spears`：2 cells. Cell 1: the elite company captain's spear thrower, a black lacquered launcher holding a bundle of small gold-tipped javelins. Cell 2: a single small javelin, black shaft, gold tip (thin long projectile).
3. `ch6_guard_crossbow`：2 cells. Cell 1: a Justice defender's short thick crossbow seen from the side, wide prod, white-blue stock, sturdy. Cell 2: a short thick bolt with a broad head (medium projectile, short and fat).
4. `ch6_mercenary_saber`：1 cell. Cell 1: a Meritocracy company swordsman's saber, a curved single-edged blade with a red cord wrapped grip, iron knuckle guard, battle nicks.
5. `ch6_twin_conqueror_greatswords`：2 cells. Cell 1: the Meritocracy captain's right greatsword, a heavy blade with a red-stained edge, iron guard, red leather grip. Cell 2: the matching left greatsword, same size, slightly different guard and a darker blade (separate part).
6. `ch6_war_axe`：1 cell. Cell 1: a Meritocracy axeman's great two-handed war axe, a huge crescent blade with red paint chips, a long iron-banded haft.
7. `ch6_mercenary_buckler`：1 cell. Cell 1: a Justice shield bearer's small round buckler, white-blue painted steel with a central boss, a hand grip visible behind.
8. `ch6_shadow_twin_blades`：3 cells. Cell 1: the Shadow company captain's twin blades at rest, two curved black blades crossed together with purple-black wrappings. Cell 2: a single shadow blade flying, black blade with a trail of dark purple smoke (medium projectile). Cell 3: a shadow portal, a small round hole of darkness with purple smoke at the edge (effect where the second blade emerges behind the enemy).
9. `ch6_shadow_talismans`：5 cells. Cell 1: a stack of black paper talismans with purple ink marks, tied with string (at rest). Cell 2: a single talisman flying, fluttering, purple glow on the ink (small projectile). Cells 3,4: a talisman stuck on something, two frames of the ink pulsing dim and bright. Cell 5: the talisman bursting, a dark purple explosion with torn paper.
10. `ch6_magic_gauntlet`：1 cell. Cell 1: a Meritocracy brawler's magic gauntlet, a steel gauntlet with red leather and a faint red glow in the knuckle plates.
11. `ch6_magic_shortsword`：1 cell. Cell 1: an elite mage-knight's shortsword of gold and black, a short straight blade with gold filigree and a faint pale glow (a shadow copy is made in game, do not draw it).
12. `ch6_chains_of_judgment`：2 cells. Cell 1: the Justice captain's shackle with chains wound around it, white-gold metal, a blue stone set in the cuff (at rest, chains wound). Cell 2: a short piece of white-gold chain, two or three links glowing faintly, horizontal (will be repeated to form the line).
13. `ch6_talisman_ring`：1 cell. Cell 1: an elite guard mage's ring of black iron with several small gold talismans hanging from it on short cords.

### 7章 流刑の島（12本・25升）
世界観：流刑の島の戦闘民族。骨・棘・砂・黒曜石・鞣した皮。鉄は少なく粗い。血の守りが初登場（血砂の数珠）。

1. `ch7_poison_blowgun`：2 cells. Cell 1: a blowgun hunter's long thin tube of dark hollow reed with leather bands and a bone mouthpiece. Cell 2: a tiny dart with a bone needle and a tuft of dark green fiber (very small thin projectile).
2. `ch7_beast_bone_bow`：2 cells. Cell 1: a strong archer's bow made of a long curved beast bone with sinew string and leather grip. Cell 2: an arrow with a bone head and dark feather fletching (thin long projectile).
3. `ch7_sand_splitter_greatbow`：2 cells. Cell 1: a dust hunter's great bow, very large, made of layered horn and sand-colored wood, thick sinew string. Cell 2: a sand-colored arrow with a wide barbed head (thin long projectile).
4. `ch7_barbed_hook_rope`：2 cells. Cell 1: a hook hunter's coiled rope with a barbed iron hook resting on top (at rest, coil and hook together). Cell 2: the barbed iron hook alone, three curved barbs, a ring for the rope (separate part; the rope segment is shared with ch1_fisher_harpoon).
5. `ch7_chain_rings`：2 cells. Cell 1: a strategist's set of bladed rings stacked together on a leather cord (at rest). Cell 2: a single bladed iron ring, thin, sharp outer edge, dull inner edge (separate part, four are used in game).
6. `ch7_thorn_bone_club`：1 cell. Cell 1: a club warrior's club made from a thick beast bone with sharp thorn-like spikes and bone shards bound on with leather.
7. `ch7_siege_club`：2 cells. Cell 1: a desert destroyer's siege club, a massive thick wooden club with iron studs and a stone head bound with rope. Cell 2: a horizontal crack in the ground, a jagged dark fissure with broken earth and a dim glow deep inside (wide placed effect).
8. `ch7_obsidian_machete`：1 cell. Cell 1: an obsidian swordsman's machete, a curved blade of black volcanic glass with sharp chipped edges, bound to a wooden grip with sinew.
9. `ch7_iron_ring_blade`：3 cells. Cell 1: the Iron Breaker forge king's ring blade folded up, a compact stack of curved iron blade segments bound with a chain (at rest). Cells 2,3: the ring blade fully opened into a huge spinning ring of linked iron blades, two frames of rotation with a faint motion blur.
10. `ch7_miasma_cursed_orb`：4 cells. Cell 1: a swamp witch's cursed orb, a cloudy dark green glass ball hanging by a cord from a short crooked stick. Cell 2: a murky dark green orb trailing thin smoke (medium projectile). Cells 3,4: a cloud of green miasma in two frames, drifting and shifting, semi-transparent with darker swirls (placed area).
11. `ch7_cursed_thorn_bracelet`：2 cells. Cell 1: a trapper's bracelet of twisted dark iron with long curved thorns, a dull purple stone. Cell 2: a cluster of dark thorns curling inward (overlay stuck on a cursed enemy).
12. `ch7_blood_sand_prayer_beads`：3 cells. Cell 1: the sand sea sage's prayer beads at rest, a string of beads of dried, dark, cracked blood like sandstone (small). Cell 2: the same beads swollen with fresh dark red blood, glistening and dripping (attack form, bigger). Cell 3: a single round bead of dark red blood with a wet highlight (medium projectile).

### 8章 教皇国の岩場（11本・19升）
世界観：教皇国。白と金の聖職者の道具と、人の血の深い赤。岩と石。血の武器は5本、全て「固まった血→広がる血」の2枚組。

1. `ch8_rock_piercer_javelin`：1 cell. Cell 1: a monk's throwing javelin with a heavy chiseled stone head and a hardwood shaft wrapped in white cloth strips.
2. `ch8_gravel_bow`：2 cells. Cell 1: a desert hunter's short recurve bow of dark wood with a wide leather pouch on the string for pebbles. Cell 2: a small rough grey-brown pebble (small projectile).
3. `ch8_rock_breaker_sling_staff`：2 cells. Cell 1: a guardian monk's great staff sling, a tall thick staff with iron-reinforced fork holding a big leather cradle with a boulder. Cell 2: a big rough boulder with cracks (large projectile).
4. `ch8_pugilist_wraps`：1 cell. Cell 1: a war priest's fist wraps, a clenched-fist-shaped bundle of white cloth strips with iron knuckle studs and blood stains (no hand visible inside, just the wraps shaped like a fist).
5. `ch8_prayer_stone_staff`：2 cells. Cell 1: the war god's shrine maiden's staff, white wood with gold rings and a smooth grey prayer stone set at the top. Cell 2: a soft pale gold bolt of light, oval, dim (medium magic projectile).
6. `ch8_rock_wall_talisman`：4 cells. Cell 1: a cleric's talisman, a white paper slip with gold writing pressed between two thin wooden boards and tied with red string. Cells 2,3,4: a tall wall of glowing rock in three states, intact with faint gold runes, cracked, crumbling with pieces falling (placed wall, taller than wide).
7. `ch8_fighting_spirit_gauntlet`：1 cell. Cell 1: the sleepless ascetic's gauntlet, a plain iron gauntlet wrapped in prayer cloth, a faint white-gold aura around the knuckles.
8. `ch8_blood_prayer_holy_spear`：2 cells. Cell 1: the archbishop's holy spear, a white and gold ceremonial spear with dried dark blood caked on the spearhead (at rest). Cell 2: the same spear with the head bursting into a large blade of fresh liquid blood, twice the size, dripping (attack form, this is the projectile).
9. `ch8_bloodline_prayer_beads`：2 cells. Cell 1: a blood devotee's prayer beads at rest, dry bright-red beads on a gold wire (small). Cell 2: the same beads in attack form, CLEARLY DIFFERENT from cell 1: every bead swollen to about twice its size, round and wet like fresh liquid blood, glossy highlights, blood dripping down from the beads in long drops (the bead projectile is shared with ch7_blood_sand_prayer_beads).
10. `ch8_war_god_blood_fist`：2 cells. Cell 1: the pope's blood fist at rest, a gauntlet shape made of hardened dark red blood with cracks (small). Cell 2: the same fist swollen into a huge fist of liquid blood, dripping, about twice the size.
11. `ch8_blood_oath_bracelet`：2 cells. Cell 1: the mercy nun's bracelet of dried blood on gold wire (small, at rest). Cell 2: a round shield of liquid blood spreading out from the bracelet, a disc of deep red with a wet rim.

### 9章 巨大生物の大陸（5本・10升）
世界観：竜の民。巨大生物の羽・角・甲羅・爪をそのまま使った武器。

1. `ch9_great_eagle_feather_arrow_bow`：2 cells. Cell 1: a dragon-folk archer's bow decorated with huge brown eagle feathers along the limbs, horn tips, sinew string. Cell 2: an arrow fletched with one huge eagle feather, bone head (thin long projectile with a big feather).
2. `ch9_giant_beast_horn`：1 cell. Cell 1: a dragon-folk warrior's throwing horn, a thick curved horn of a giant beast with a leather grip wrapped around the base, chipped tip (drawn large).
3. `ch9_great_turtle_shell_piece`：2 cells. Cell 1: a dragon-folk defender's mace made from a thick piece of ancient turtle shell bound to a wooden handle with sinew. Cell 2: a cracked shell fragment pattern, a dark cracked patch (overlay for the broken-shell mark).
4. `ch9_thunder_stag_antler_staff`：4 cells. Cell 1: a dragon shrine maiden's staff topped with a large branching antler, blue-white light between the tines. Cell 2: a crackling blue-white orb of lightning (medium projectile, flies upward). Cell 3: a vertical lightning bolt striking down, thick jagged blue-white bolt (tall effect). Cell 4: a faint ring of blue-white light on the ground seen from above (warning mark before the strike).
5. `ch9_storm_feather_claws`：1 cell. Cell 1: a dragon-folk prayer-keeper's claw weapon, three curved bone claws on a leather hand strap decorated with small storm-grey feathers.

### 10章 人工精霊の島（12本・34升）
世界観：人工精霊の島。金属ではなく光と魔力の固まり。天体（環・星・月・彗星）がモチーフ。精霊の血は紫がかった赤。

1. `ch10_stardust_pebble`：3 cells. Cell 1: a stardust spirit's small pouch of dark cloth with faint light leaking from the opening (at rest). Cell 2: a rough pebble of dark stone with glowing pale specks like stardust (medium projectile). Cell 3: a tiny glowing fragment of stardust (small projectile).
2. `ch10_comet_staff`：3 cells. Cell 1: a comet spirit's staff, a slim staff of pale crystal with a bright white-blue comet core at the top. Cell 2: a large comet, a dense white-blue core with a long tail (large projectile). Cell 3: a short segment of the comet's tail, a soft white-blue streak (will be repeated along the path).
3. `ch10_meteor_grimoire`：3 cells. Cell 1: a meteor spirit's grimoire closed, dark night-blue cover with a silver meteor emblem. Cell 2: the same grimoire open, a sky chart on the pages, faint light. Cell 3: a meteor falling straight down, a glowing rock with a tail pointing upward (medium projectile).
4. `ch10_moon_ring_shield`：6 cells. Cells 1,2,3: the moon spirit's shield in three phases, a crescent-shaped silver shield with a handle (new moon: dark, thin crescent), half moon (half lit), full moon (a full round glowing disc). Cells 4,5,6: the thrown moon ring in the same three phases, thin dark crescent, half ring, full bright ring (medium projectiles).
5. `ch10_star_sword`：1 cell. Cell 1: a spirit sword soldier's star sword, a blade made of pale starlight with a dark crystal grip, a faint smoky glow (an afterimage copy is made in game, do not draw it).
6. `ch10_satellite_orbs`：3 cells. Cell 1: a satellite spirit's stand, a small ring-shaped pedestal of pale crystal (at rest, empty). Cell 2: a round pale orb with a thin ring around it like a planet (outer orb, larger). Cell 3: a smaller pale orb (inner orb).
7. `ch10_saturn_blood_ring`：2 cells. Cell 1: the Saturn spirit's ring at rest, a ring of hardened purple-red blood mounted on a short crystal grip like a chakram (small). Cell 2: the ring expanded into a wide ring of liquid purple-red blood with a thin wet rim (projectile that orbits an enemy).
8. `ch10_uranus_twin_rings`：3 cells. Cell 1: the Uranus spirit's two small rings of hardened purple-red blood overlapping on a short crystal grip (at rest). Cells 2,3: the two rings expanded and spinning in opposite directions, two frames, liquid purple-red blood rings interlocked (placed object).
9. `ch10_neptune_ring`：4 cells. Cell 1: the Neptune spirit's ring of hardened purple-red blood on a short crystal grip (at rest). Cell 2: the same ring dripping with fresh liquid blood (attack form). Cells 3,4: a horizontal segment of a flowing band of purple-red blood in two frames of flow (will be stretched into the tide line).
10. `ch10_blood_star_talisman`：3 cells. Cell 1: a spellcraft spirit's talisman board, two thin crystal plates holding a talisman written in purple-red blood. Cell 2: the talisman flying, glowing purple-red (medium projectile). Cell 3: a reflected bullet, a dark orb wrapped in a shell of purple-red blood (medium projectile).
11. `ch10_sun_blood_claws`：4 cells. Cell 1: the Sun spirit's claws at rest, a set of hardened purple-red blood claws on a crystal strap (small). Cell 2: the same claws grown into long blades of liquid blood with a hot orange glow at the tips. Cells 3,4: a sun disc, a large ring of purple-red blood burning with orange fire, two frames of rotation (placed around the player).
12. `ch10_eclipse_dagger`：2 cells. Cell 1: a blood-craft spirit's dagger at rest, a black crystal dagger with a short blade of hardened purple-red blood (small). Cell 2: the same dagger with the blade stretched into a long blade of liquid dark blood, black and purple-red.

### 11章 戦跡（10本・21升）
世界観：戦跡。朽ちた・燃え残った・魂の火をまとった英霊の武器。半透明や青白い炎。血は8章より黒い暗い赤。

1. `ch11_rotten_hero_bow`：2 cells. Cell 1: a heroic spirit archer's great bow, old cracked wood with peeling lacquer, torn wrappings, a faint pale blue ghostly glow. Cell 2: a rotten arrow with a rusted head and ragged fletching, a faint ghostly glow (thin long projectile).
2. `ch11_war_soul_banner`：2 cells. Cell 1: a heroic spirit standard bearer's banner, a tall spear-tipped pole with a torn battle flag, burnt edges, a faded crest, pale blue soul fire licking the cloth. Cell 2: a wide horizontal shockwave of pale blue fire, much wider than tall (wide defensive projectile).
3. `ch11_spirit_spear`：1 cell. Cell 1: a heroic spirit spearman's spear, an old iron spear wrapped in pale blue ghost fire, semi-transparent near the tip.
4. `ch11_soul_fire_grimoire`：3 cells. Cell 1: a great war mage's grimoire closed, scorched black leather with blue flames leaking from the pages. Cell 2: the same grimoire open, blue soul fire rising from the pages. Cell 3: a ball of blue soul fire with dark smoke (medium projectile).
5. `ch11_soul_binding_chains`：2 cells. Cell 1: a curse wraith's shackle wrapped in ghostly chains, rusted iron with a pale blue glow (at rest). Cell 2: a short piece of ghostly chain, two or three semi-transparent pale blue links, horizontal (will be repeated between bound enemies).
6. `ch11_hero_blood_spear`：2 cells. Cell 1: the wise general's spear, black iron with dried dark blood caked on the head (at rest). Cell 2: the same spear with the head bursting into a large blade of dark liquid blood (attack form, this is the projectile).
7. `ch11_heroic_spirit_blood_ring`：2 cells. Cell 1: the fierce general's ring of hardened dark blood on a short iron grip (at rest, small). Cell 2: the ring expanded into a wide ring of dark liquid blood (projectile that circles the player).
8. `ch11_sage_blood_codex`：3 cells. Cell 1: the holy sage's codex closed, a heavy tome bound in dark blood-stained leather with iron corners. Cell 2: the same codex open, pages soaked and glowing dark red. Cell 3: a single page fluttering, edges wet with dark blood (small projectile).
9. `ch11_savior_blood_sword`：2 cells. Cell 1: the savior's sword at rest, a short sword of hardened dark blood with cracks on an iron grip. Cell 2: the same sword swollen into a huge greatsword of dark liquid blood, twice the size, dripping.
10. `ch11_immortal_blood_shield`：2 cells. Cell 1: the champion's shield at rest, a round shield of hardened dark blood with deep cracks and an iron rim (small). Cell 2: the same shield with fresh dark blood spreading out from the rim into a larger wet disc.

### 12章 聖なる浮島（7本・19升）
世界観：最終章。精霊4体と勇者の末裔たちの武器。光・星・風・岩・月影。聖なる血は明るい赤に金の光。聖樹の木剣は1章の古木の木剣と同じ形。

1. `ch12_sky_wind_spear`：2 cells. Cell 1: the wind spirit Aeria's spear, a slim spear of pale crystal and white feathers with wind currents swirling around the shaft. Cell 2: a swirl of wind, a small spiral of pale lines (effect when the spear jumps to the next enemy).
2. `ch12_earth_guardian_shield`：5 cells. Cell 1: the rock spirit Guardia's shield, a thick shield of layered grey stone with moss and gold veins, a stone handle. Cells 2,3,4: a boulder in three states, intact with gold veins, cracked, crumbling. Cell 5: the boulder shattering into pieces with dust.
3. `ch12_starlight_magic_staff`：3 cells. Cell 1: the star spirit Lumiel's staff, a tall staff of white crystal with a star-shaped head of soft light. Cell 2: the same staff fully lit, the star blazing white with light streaming down the staff. Cell 3: a small streak of starlight falling straight down, like a tiny falling star (effect placed over each enemy).
4. `ch12_moon_shadow_shield`：2 cells. Cell 1: the moon shadow spirit Selenea's shield, a dark round shield of black crystal with a thin silver crescent on the face. Cell 2: a pool of shadow, a round dark puddle with a soft dark purple edge (placed object that swallows bullets).
5. `ch12_blood_pact_scripture`：4 cells. Cell 1: the hero's companion mage's scripture closed, white leather with gold clasps (at rest). Cell 2: the same scripture open, pages glowing with bright red blood light and gold. Cell 3: an orb of bright red blood with a gold glow (medium projectile). Cell 4: a small mark of bright red blood with a gold ring (overlay placed on marked enemies).
6. `ch12_blood_pact_holy_bow`：4 cells. Cell 1: the hero's companion archer's bow, white and gold with a string of bright red blood (at rest). Cell 2: the same bow with the blood string swollen thick and dripping (attack form). Cell 3: an arrow of bright red blood with a gold glow (thin long projectile). Cell 4: a heavy thick arrow of bright red blood, bigger and darker (medium projectile).
7. `ch12_holy_tree_wooden_sword`：2 cells. Cell 1: the holy tree wooden sword, the SAME shape as the chapter 1 village chief's old wooden sword: a straight broad single-piece wooden blade with a pointed tip, pale concentric growth rings showing on the blade face, a short straight guard wrapped with cord, a cord-wrapped grip and a small round wooden pommel, warm brown wood; now with glowing gold-white leaves growing from the guard and thin veins of bright red blood along the blade. Cell 2: the same sword attacking, the blade extended into a long blade of bright red blood and gold light, about twice the length.
