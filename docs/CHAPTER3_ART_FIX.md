# 3章の絵の直し（2026-12-22〜）

章を仕上げる手順 8（`docs/CHAPTER_FINISH_FLOW.md`）。**ボスだけ、腕をひじで分けて描き直す**（開発者「作り直すのはボスだけ」。`docs/ART_STYLE.md`「人型の敵の部品」）：二の腕（肩→ひじ）2・前腕＋こぶし（ひじ→こぶし）2。部品の役は今と同じ（二の腕＝arm・前腕＝hand。手はひじを中心に回る）。ふつうの敵は今の切り方のまま。
今の 4 体の絵は形も色もまとまっているので、**見た目は今のまま**、腕の切り方だけを変える。今の絵は `_old` に残し、見本にする。
プロンプトに「ずんぐり」「大きな頭」と書かない（2 章の 1 回目が可愛すぎた原因）。ドワーフは背が低く肩が広いが、大人の戦士として描かせる。

取り込み：レシピ（`Tools/enemy_parts/<名前>.json`）に `"elbow": true`・`"hand_overlap": 2`・`role_scale`（arm 0.8・hand 0.85）を足して `python3 Tools/build_enemy_parts.py Tools/enemy_parts/<名前>.json` → Unity の「Tools/敵/部品の見た目を取り込む」。

## 1. 鉱山の親方（4 面の中ボス）

今の絵：ランプの付いた鉄の兜・赤茶の編んだ長いひげ・鋲を打った鉄板の上着・赤い布・つるはしの紋の前掛け・腰に鍵束。武器（大地砕き）は描かない。

見本：ArtSource/raw/enemy_parts/dwarf_mine_boss_sheet_old.png, ArtSource/raw/enemy_parts/dwarf_royal_guard_sheet.png
→ `ArtSource/raw/enemy_parts/dwarf_mine_boss_sheet.png`（今の絵は `dwarf_mine_boss_sheet_old.png` に残した）

```
Pixel art game sprite sheet on a flat magenta (#FF00FF) background, 16-bit era, crisp 1-pixel dark outlines, front view slightly from above, no text, no weapon in the hands. Keep the SAME character design, colors and proportions as the first reference sheet: an adult dwarf warrior, short legs, broad strong shoulders, a long heavy beard, the face hidden in shadow under the helmet (a plain black void, no eyes, no face drawn). Serious and grim, NOT cute: not chibi, not a toy or mascot, no oversized round head, no oversized round fists. Heavy hand-made mining gear, worn and weathered: dull iron grey, soot-darkened leather, old copper and faded red cloth, hammer marks, rivets and scratches, dim light from the upper left, no shiny or glossy surfaces, no sparkles. Densely textured but with BIG clear shapes that still read when shrunk to 32 pixels tall: no thin dangling strands.
The character is the foreman of a dwarf mine: an iron mining helmet with two small round lamps on the front, a long braided red-brown beard, a heavy riveted iron-plated coat over faded red cloth, a leather apron with a crossed-pickaxe emblem, a thick belt, iron-plated sleeves and leather gloves, heavy boots.
Top row (centered): the fully assembled character, standing, arms slightly out to the sides, empty hands closed as if gripping something. The arms are cut at the ELBOW so they can bend: the upper arm part ends at the elbow, the forearm part starts at the elbow and ends in the closed fist.
Bottom row, left to right, each part separated by wide gaps, parts must not touch:
1. head: the iron mining helmet with the two lamps and the long braided red-brown beard, the face a black void
2. torso: the riveted iron-plated coat with the red cloth and the pickaxe-emblem apron, the belt
3. upper arm (pointing down), shoulder to elbow only: the riveted iron shoulder plate and sleeve, ending at the elbow
4. upper arm (mirror of 3)
5. forearm with hand (pointing down), elbow to fist: the iron-banded leather bracer and the leather-gloved hand, closed
6. forearm with hand (mirror of 5)
7. a heavy iron ring of old keys hanging from a short chain
```

## 2. 鍛冶の名工（8 面の中ボス）

今の絵：ゴーグルの付いた革の帽子・白い編んだ長いひげ・鎖かたびらの袖・金床と炎の紋の革の前掛け・赤い帯・腰に小さな槌。武器（不壊の大盾）は描かない。

見本：ArtSource/raw/enemy_parts/dwarf_master_smith_sheet_old.png, ArtSource/raw/enemy_parts/dwarf_smith_sheet.png
→ `ArtSource/raw/enemy_parts/dwarf_master_smith_sheet.png`（今の絵は `dwarf_master_smith_sheet_old.png` に残した）

```
Pixel art game sprite sheet on a flat magenta (#FF00FF) background, 16-bit era, crisp 1-pixel dark outlines, front view slightly from above, no text, no weapon in the hands. Keep the SAME character design, colors and proportions as the first reference sheet: an old adult dwarf master blacksmith, short legs, broad strong shoulders, a long heavy beard, the face hidden in shadow under the cap (a plain black void, no eyes, no face drawn). Serious and grim, NOT cute: not chibi, not a toy or mascot, no oversized round head, no oversized round fists. Heavy hand-made smithing gear, worn and weathered: soot-darkened leather, dull iron grey chainmail, old copper and brass, faded red cloth, scorch marks and burns, dim light from the upper left, no shiny or glossy surfaces, no sparkles. Densely textured but with BIG clear shapes that still read when shrunk to 32 pixels tall: no thin dangling strands.
The character is the greatest smith of the dwarf forge town: a leather cap with brass goggles pushed up on it, a long braided white beard with small iron rings, a chainmail shirt, a thick scorched leather apron with an anvil-and-flame emblem, a faded red sash, leather-wrapped forearms, heavy boots.
Top row (centered): the fully assembled character, standing, arms slightly out to the sides, empty hands closed as if gripping something. The arms are cut at the ELBOW so they can bend: the upper arm part ends at the elbow, the forearm part starts at the elbow and ends in the closed fist.
Bottom row, left to right, each part separated by wide gaps, parts must not touch:
1. head: the leather cap with the brass goggles and the long braided white beard, the face a black void
2. torso: the chainmail shirt with the scorched leather apron, the anvil-and-flame emblem and the red sash
3. upper arm (pointing down), shoulder to elbow only: the chainmail sleeve with a leather shoulder pad, ending at the elbow
4. upper arm (mirror of 3)
5. forearm with hand (pointing down), elbow to fist: the leather-wrapped forearm with a brass band and the thick leather-gloved hand, closed
6. forearm with hand (mirror of 5)
7. a small smithing hammer hanging from a short chain
```

## 3. からくりの番兵（10 面のボス）

今の絵：真鍮のからくりの巨人。丸い胴に炉の窓（鈍い橙の光）・覗き穴の兜・蒸気の管・歯車。機械なので顔は無い。

見本：ArtSource/raw/enemy_parts/clockwork_sentinel_sheet_old.png, ArtSource/raw/enemy_parts/dwarf_royal_guard_sheet.png
→ `ArtSource/raw/enemy_parts/clockwork_sentinel_sheet.png`（今の絵は `clockwork_sentinel_sheet_old.png` に残した）

```
Pixel art game sprite sheet on a flat magenta (#FF00FF) background, 16-bit era, crisp 1-pixel dark outlines, front view slightly from above, no text, no weapon in the hands. Keep the SAME machine design, colors and proportions as the first reference sheet: a heavy clockwork guardian built by dwarves, a little taller than a dwarf, broad and solid. Serious and menacing, NOT cute: not a toy or mascot, no round friendly face, no oversized round head. Old hand-made machinery, worn and weathered: dull tarnished brass, dark iron, old copper pipes, rivets, dents, soot and green patina, dim light from the upper left, no shiny or glossy surfaces, no sparkles; the furnace glow in the chest is a dull smoky orange. Densely textured but with BIG clear shapes that still read when shrunk to 30 pixels tall: no thin dangling parts, no tiny loose gears.
The machine: a riveted brass helmet-head with a dark visor slit, a round barrel-shaped brass body with a small furnace window glowing dull orange in the middle, two short steam pipes on the back, thick jointed brass arms ending in three-fingered iron claws, short heavy legs.
Top row (centered): the fully assembled machine, standing, arms slightly out to the sides, claws closed as if gripping something. The arms are cut at the ELBOW JOINT so they can bend: the upper arm part ends at the elbow joint, the forearm part starts at the elbow joint and ends in the closed claw.
Bottom row, left to right, each part separated by wide gaps, parts must not touch:
1. head: the riveted brass helmet-head with the dark visor slit
2. torso: the round brass barrel body with the furnace window, the steam pipes behind, and the short legs
3. upper arm (pointing down), shoulder to elbow joint only: a thick brass shoulder joint and a brass pipe arm, ending at a round elbow joint
4. upper arm (mirror of 3)
5. forearm with claw (pointing down), elbow joint to claw: a riveted brass forearm and the three-fingered iron claw, closed
6. forearm with claw (mirror of 5)
7. a large brass cogwheel hanging from a short chain
```

## 4. ドワーフの王（12 面のボス）

今の絵：金の王冠・白い編んだ長いひげ・毛皮の縁の赤い王のマント・金の獅子の肩当て・紋章の鎧・腰に王の印章。武器（王の両刃斧）は描かない。

見本：ArtSource/raw/enemy_parts/dwarf_king_sheet_old.png, ArtSource/raw/enemy_parts/dwarf_royal_guard_sheet.png
→ `ArtSource/raw/enemy_parts/dwarf_king_sheet.png`（今の絵は `dwarf_king_sheet_old.png` に残した）

```
Pixel art game sprite sheet on a flat magenta (#FF00FF) background, 16-bit era, crisp 1-pixel dark outlines, front view slightly from above, no text, no weapon in the hands. Keep the SAME character design, colors and proportions as the first reference sheet: an old adult dwarf king and warrior, short legs, broad strong shoulders, a long heavy beard, the face hidden in shadow under the crown (a plain black void, no eyes, no face drawn). Serious, proud and grim, NOT cute: not chibi, not a toy or mascot, no oversized round head, no oversized round fists. Heavy royal armor, old and battle-worn: dull tarnished gold, dark iron, faded deep red cloth, worn white fur, scratches and dents, dim light from the upper left, no shiny or glossy surfaces, no sparkles. Densely textured but with BIG clear shapes that still read when shrunk to 36 pixels tall: no thin dangling strands, no tiny scattered jewels.
The character is the king of the dwarves under the mountain: a heavy gold crown with a few dull red gems, a long braided white beard with gold rings, a deep red royal cloak with a thick white fur collar hanging behind, gold lion-head shoulder plates, dark iron and gold plate armor with a crossed-hammers crest on the chest, armored boots.
Top row (centered): the fully assembled character, standing, arms slightly out to the sides, empty hands closed as if gripping something. The arms are cut at the ELBOW so they can bend: the upper arm part ends at the elbow, the forearm part starts at the elbow and ends in the closed fist.
Bottom row, left to right, each part separated by wide gaps, parts must not touch:
1. head: the gold crown and the long braided white beard, the face a black void
2. torso: the plate armor with the crossed-hammers crest, the fur collar and the red cloak hanging behind
3. upper arm (pointing down), shoulder to elbow only: the gold lion-head shoulder plate and the armored upper arm, ending at the elbow
4. upper arm (mirror of 3)
5. forearm with hand (pointing down), elbow to fist: the gold-trimmed iron vambrace and the armored gauntlet, closed
6. forearm with hand (mirror of 5)
7. the royal seal: a heavy gold medallion with a crossed-hammers crest on a short chain with a red tassel
```
