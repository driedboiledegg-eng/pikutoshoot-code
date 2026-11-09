# 武器の絵のプロンプト（作り直し。2026-11-08 開始）

`docs/WEAPON_ART_PLAN.md` の表（武器ごとの「必要な絵」）を、そのまま生成の指示にした物。**1本の武器＝1枚のシート**。シートは同じ大きさの升を横1列に並べ、升の順は表の「必要な絵」の順（待機→攻撃→分離→弾→設置）。`Tools/generate_art.py docs/WEAPON_PROMPTS.md --list` で何が作られるか見られる（置き場所に `/weapons/` が入っているので横長 1536x1024 で出る）。

作ってから：升ごとに切り出し → 決まりの大きさに縮める（長物 32×96・中物 48×64・小物 64×64、弾は小12・中20・大32） → `Assets/assets/weapons_v2/` に置く → `WeaponData` に付ける。

## 共通の書き出し（武器のシート）
→ `ArtSource/raw/weapons/v2/<名前>.png`
```
Pixel art weapon sprite sheet on a flat magenta (#FF00FF) background. Style reference: rustic hand-crafted medieval gear in rich, densely detailed 16-bit pixel art, like the old weapons of this game (a plank shield bound with rope, a knotted branch hand axe, a cracked carved wooden sword): every surface is textured pixel by pixel (visible wood grain and knots, cracks and chips, rope and cloth wrappings with frayed ends, hammer marks and rust on iron), a thick dark 1-pixel outline, strong light from the top-left with deep shadows, a limited warm palette (old wood browns, dull iron grey, twine, leather, bone), realistic rugged proportions. NO cartoon shine, NO sparkles, NO stars, NO bright saturated colors, NO smooth rounded toy shapes; any magic glow is faint and smoky. No text, no hands, no characters. The sheet is ONE horizontal row of equal square cells with wide magenta gaps so nothing touches; each cell holds exactly one sprite centered, and each sprite fills most of its cell height so it can carry detail. Long weapons are drawn upright (tip up). Keep every sprite in the same style, palette and light direction so they match in game. Draw the cells in this exact order:
```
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
