# 4章（蒸気機関の雪国）の生成プロンプト（2026-11-01）

計画は `docs/CHAPTER4_PLAN.md`。**どのプロンプトも、コードの枠の中をそのまま貼れば使える全文**です。できた絵は、見出しの置き場所に置いてもらえれば、こちらで切り出して取り込みます。

- 素材が無くても、仮の絵で先に4章を動かせるようにする（できた順に差し替える）
- 1枚にまとめた物：武器14（1枚）、スキルのアイコン8（1枚）、壊す置物・技の見た目・アクセサリ（1枚）
- 敵の部品は、取り込みの仕組みが「1枚に1人」なので、1人ずつ別の画像です

## 作る順番（おすすめ）
1. 武器（1枚）・スキルのアイコン（1枚）・敵の部品（22枚）… これで仮の地面で4章を遊べる
2. 地面（10枚）・地上物（5枚）・置物とアクセサリ（1枚）
3. 地図・ステージの詳細の絵12枚・女王と王子の立ち絵

---

## 1. 武器（14個・1枚）
### 武器
→ `ArtSource/raw/ch4/weapons/sheet_a.png`
```
Pixel art weapon sprite sheet on a flat magenta (#FF00FF) background, 16-bit era, crisp 1-pixel dark outlines, 14 weapons in two rows of 7, each weapon drawn upright (blade, head, muzzle or tip pointing up), wide gaps between weapons so they never touch, no text, no hands.
Steampunk weapons of a snowy northern kingdom: brass, copper, dark iron, leather, frosted glass, small pipes and gauges, some with faint blue magic-science glow:
1. grappling hook gun: a brass pistol-like launcher with a three-pronged steel hook loaded in the muzzle and a coil of cable
2. steam pile driver: a heavy iron arm-mounted piston with a thick sharp steel stake and a small steam boiler
3. chainsaw: a compact dwarven chainsaw with a long toothed chain bar and a brass engine
4. ram cannon: a short wide brass cannon with a flat ram-shaped iron head on the shell
5. long rifle: a very long slender steam rifle with a brass scope and a wooden stock
6. gear launcher: a stubby gun with a spinning saw-toothed gear loaded on top
7. lightning coil: a staff topped with a copper tesla coil and a glowing blue crackling orb
8. frost mine: a round iron disc mine with frosty blue glowing lights and icy spikes
9. clockwork soldier: a small toy-like brass soldier with a big wind-up key on its back and a tiny iron shield
10. steam vent: a brass fan-shaped nozzle with many small pipes and a pressure valve, puffing white steam
11. magic lightning rod: a tall silver rod with a pointed tip, glass insulator rings and a pale blue glow
12. alchemist twin swords: a pair of slender elven swords, one blade glowing red and one glowing blue, small vials in the hilts, drawn side by side as one icon
13. great pile driver: a giant reinforced steam pile driver with a huge stake, twin boilers and a pressure core
14. great discharge: an ornate silver scepter with three tesla coils around a big glowing blue crystal sparking lightning
```

## 2. スキルのアイコン（8個・1枚）
### スキルのアイコン
→ `ArtSource/raw/ch4/skills/sheet_a.png`
```
Pixel art skill icon sheet on a flat magenta (#FF00FF) background, 16-bit era, crisp outlines, dynamic emblem-like icons without frames, 8 icons in two rows of 4, each about 70x70 pixels, wide gaps between icons so they never touch, no text.
1. Overheat Furnace: a red-hot furnace door bursting with flames and a pressure gauge needle in the red zone
2. Boiler Doll: a small round walking boiler robot with a fuse sparking on its head, about to explode
3. Scout Drone: a small brass propeller drone projecting a red target mark below it
4. Blizzard Veil: a swirling white snowstorm with a slowed arrow frozen in the wind
5. Recoil Cannon: a big cannon blasting a cone-shaped shockwave that pushes figures back
6. Orbit Expander: concentric brass rings expanding outward around a glowing center
7. Mirror Charge: a glowing silhouette of a figure with copied weapons rushing forward, leaving afterimages
8. Grand Experiment: a big glass flask with swirling red and blue liquids switching places, sparks of lightning
```

## 3. 敵の部品（22人・1人1枚）
上の段に組み上げた見本、下の段に部品7つ（頭・胴・上腕2・手2・腰の小物）。顔は黒い空洞、武器は描かない。

### E-1 雪原の兵（鉄の大盾＋手斧・前衛）
→ `ArtSource/raw/enemy_parts/human_snow_soldier_sheet.png`
```
Pixel art game sprite sheet on a flat magenta (#FF00FF) background, 16-bit era, crisp 1-pixel dark outlines, front view slightly from above, no text, no weapon in the hands.
The character is an empty hollow shell: where the face should be there is only a pitch-black empty hole, no eyes, no face, no skin. Dressed for a freezing snowy land with steam-age technology (brass, leather, wool, goggles).
Top row (centered): the fully assembled character, floating, arms slightly out to the sides, empty hands closed as if gripping something.
Bottom row, left to right, each part separated by wide gaps, parts must not touch:
1. head: a fur-lined steel helmet with ear flaps and round brass goggles
2. torso: a thick grey wool greatcoat with brass buttons and a crossbelt
3. upper arm (pointing down): padded grey sleeve with a steel shoulder plate
4. upper arm (mirror of 3)
5. hand: a thick fur-lined leather gauntlet, closed fist
6. hand (mirror of 5)
7. a small brass hand-warmer canister, to hang at the waist
```

### E-2 雪原の銃兵（長銃・後衛）
→ `ArtSource/raw/enemy_parts/human_rifleman_sheet.png`
```
Pixel art game sprite sheet on a flat magenta (#FF00FF) background, 16-bit era, crisp 1-pixel dark outlines, front view slightly from above, no text, no weapon in the hands.
The character is an empty hollow shell: where the face should be there is only a pitch-black empty hole, no eyes, no face, no skin. Dressed for a freezing snowy land with steam-age technology (brass, leather, wool, goggles).
Top row (centered): the fully assembled character, floating, arms slightly out to the sides, empty hands closed as if gripping something.
Bottom row, left to right, each part separated by wide gaps, parts must not touch:
1. head: a white fur hat with a long sniper's scope-goggle over the black hole
2. torso: a long white snow-camouflage coat with an ammunition bandolier
3. upper arm (pointing down): white sleeve with a leather elbow pad
4. upper arm (mirror of 3)
5. hand: a thin leather shooting glove, closed fist
6. hand (mirror of 5)
7. a leather pouch of brass cartridges, to hang at the waist
```

### E-3 歯車の兵（歯車弾・中衛）
→ `ArtSource/raw/enemy_parts/human_gear_gunner_sheet.png`
```
Pixel art game sprite sheet on a flat magenta (#FF00FF) background, 16-bit era, crisp 1-pixel dark outlines, front view slightly from above, no text, no weapon in the hands.
The character is an empty hollow shell: where the face should be there is only a pitch-black empty hole, no eyes, no face, no skin. Dressed for a freezing snowy land with steam-age technology (brass, leather, wool, goggles).
Top row (centered): the fully assembled character, floating, arms slightly out to the sides, empty hands closed as if gripping something.
Bottom row, left to right, each part separated by wide gaps, parts must not touch:
1. head: a brass helmet with a small spinning cog on top
2. torso: a dark blue uniform with gear-shaped brass medals and a gear magazine on the chest
3. upper arm (pointing down): dark blue sleeve with a brass cog cuff
4. upper arm (mirror of 3)
5. hand: a grey leather glove, closed fist
6. hand (mirror of 5)
7. a small box of spare saw-toothed gears, to hang at the waist
```

### E-4 砲兵（衝角砲・中衛）
→ `ArtSource/raw/enemy_parts/human_gunner_sheet.png`
```
Pixel art game sprite sheet on a flat magenta (#FF00FF) background, 16-bit era, crisp 1-pixel dark outlines, front view slightly from above, no text, no weapon in the hands.
The character is an empty hollow shell: where the face should be there is only a pitch-black empty hole, no eyes, no face, no skin. Dressed for a freezing snowy land with steam-age technology (brass, leather, wool, goggles).
Top row (centered): the fully assembled character, floating, arms slightly out to the sides, empty hands closed as if gripping something.
Bottom row, left to right, each part separated by wide gaps, parts must not touch:
1. head: a heavy iron cap with ear protectors and soot marks
2. torso: a thick brown leather coat with a reinforced chest plate
3. upper arm (pointing down): brown sleeve with iron bands
4. upper arm (mirror of 3)
5. hand: a big padded leather glove, closed fist
6. hand (mirror of 5)
7. a ramrod and a small powder flask, to hang at the waist
```

### E-5 機械工（蒸気杭打ち機・前衛）
→ `ArtSource/raw/enemy_parts/dwarf_mechanic_sheet.png`
```
Pixel art game sprite sheet on a flat magenta (#FF00FF) background, 16-bit era, crisp 1-pixel dark outlines, front view slightly from above, no text, no weapon in the hands.
The character is a short, stocky, broad-shouldered dwarf, but an empty hollow shell: where the face should be there is only a pitch-black empty hole, no eyes, no face, no skin. A thick braided beard hangs below the black hole (the beard is part of the shell). Dressed as a steam-engine mechanic of a snowy land (oily leather, brass gauges, fur).
Top row (centered): the fully assembled character, floating, arms slightly out to the sides, empty hands closed as if gripping something.
Bottom row, left to right, each part separated by wide gaps, parts must not touch:
1. head: a round welding mask pushed up on a leather cap, red braided beard
2. torso: a greasy leather apron over a fur vest, a pressure gauge on the chest
3. upper arm (pointing down): thick arm with a brass piston brace
4. upper arm (mirror of 3)
5. hand: a heavy riveted iron glove, closed fist
6. hand (mirror of 5)
7. a big wrench, to hang at the waist
```

### E-6 鎖鋸の機械工（鎖鋸・前衛）
→ `ArtSource/raw/enemy_parts/dwarf_sawyer_sheet.png`
```
Pixel art game sprite sheet on a flat magenta (#FF00FF) background, 16-bit era, crisp 1-pixel dark outlines, front view slightly from above, no text, no weapon in the hands.
The character is a short, stocky, broad-shouldered dwarf, but an empty hollow shell: where the face should be there is only a pitch-black empty hole, no eyes, no face, no skin. A thick braided beard hangs below the black hole (the beard is part of the shell). Dressed as a steam-engine mechanic of a snowy land (oily leather, brass gauges, fur).
Top row (centered): the fully assembled character, floating, arms slightly out to the sides, empty hands closed as if gripping something.
Bottom row, left to right, each part separated by wide gaps, parts must not touch:
1. head: a steel helmet with a face guard and a grey braided beard
2. torso: chain-mail under a thick oil-stained coat, a small fuel tank on the back
3. upper arm (pointing down): arm with a leather sleeve and metal studs
4. upper arm (mirror of 3)
5. hand: a thick leather glove, closed fist
6. hand (mirror of 5)
7. a fuel can, to hang at the waist
```

### E-7 噴出口の機械工（蒸気の噴出口・中衛）
→ `ArtSource/raw/enemy_parts/dwarf_steam_vent_sheet.png`
```
Pixel art game sprite sheet on a flat magenta (#FF00FF) background, 16-bit era, crisp 1-pixel dark outlines, front view slightly from above, no text, no weapon in the hands.
The character is a short, stocky, broad-shouldered dwarf, but an empty hollow shell: where the face should be there is only a pitch-black empty hole, no eyes, no face, no skin. A thick braided beard hangs below the black hole (the beard is part of the shell). Dressed as a steam-engine mechanic of a snowy land (oily leather, brass gauges, fur).
Top row (centered): the fully assembled character, floating, arms slightly out to the sides, empty hands closed as if gripping something.
Bottom row, left to right, each part separated by wide gaps, parts must not touch:
1. head: a brass diving-helmet-like hood with a round window over the black hole, white beard
2. torso: a coat covered with copper pipes and small valves leaking steam
3. upper arm (pointing down): arm wrapped in copper tubing
4. upper arm (mirror of 3)
5. hand: a brass glove with a valve wheel on the back, closed fist
6. hand (mirror of 5)
7. a small steam tank, to hang at the waist
```

### E-8 ゼンマイ技師（ゼンマイ兵・中衛）
→ `ArtSource/raw/enemy_parts/dwarf_clockmaker_sheet.png`
```
Pixel art game sprite sheet on a flat magenta (#FF00FF) background, 16-bit era, crisp 1-pixel dark outlines, front view slightly from above, no text, no weapon in the hands.
The character is a short, stocky, broad-shouldered dwarf, but an empty hollow shell: where the face should be there is only a pitch-black empty hole, no eyes, no face, no skin. A thick braided beard hangs below the black hole (the beard is part of the shell). Dressed as a steam-engine mechanic of a snowy land (oily leather, brass gauges, fur).
Top row (centered): the fully assembled character, floating, arms slightly out to the sides, empty hands closed as if gripping something.
Bottom row, left to right, each part separated by wide gaps, parts must not touch:
1. head: a cap with many magnifying lenses, a neat brown braided beard
2. torso: a waistcoat full of tools, keys and tiny gears, a big wind-up key on the back
3. upper arm (pointing down): rolled sleeve with a tool strap
4. upper arm (mirror of 3)
5. hand: a fine leather glove, closed fist
6. hand (mirror of 5)
7. a tiny clockwork soldier toy, to hang at the waist
```

### E-9 鉤縄の狩人（鉤縄銃・後衛）
→ `ArtSource/raw/enemy_parts/elf_hook_hunter_sheet.png`
```
Pixel art game sprite sheet on a flat magenta (#FF00FF) background, 16-bit era, crisp 1-pixel dark outlines, front view slightly from above, no text, no weapon in the hands.
The character is an empty hollow shell: where the face should be there is only a pitch-black empty hole, no eyes, no face, no skin. Long pointed elf ears stick out from the hair or hood. Dressed for a freezing snowy land, elegant magic-science gear (silver, pale blue glass, fur trim).
Top row (centered): the fully assembled character, floating, arms slightly out to the sides, empty hands closed as if gripping something.
Bottom row, left to right, each part separated by wide gaps, parts must not touch:
1. head: a white fur hood with long elf ears, silver goggles
2. torso: a light pale-blue coat with a coiled rope and hooks across the chest
3. upper arm (pointing down): pale-blue sleeve with a silver bracer
4. upper arm (mirror of 3)
5. hand: a white leather glove, closed fist
6. hand (mirror of 5)
7. a coil of thin steel cable, to hang at the waist
```

### E-10 罠師（霜の機雷・中衛）
→ `ArtSource/raw/enemy_parts/elf_trapper_sheet.png`
```
Pixel art game sprite sheet on a flat magenta (#FF00FF) background, 16-bit era, crisp 1-pixel dark outlines, front view slightly from above, no text, no weapon in the hands.
The character is an empty hollow shell: where the face should be there is only a pitch-black empty hole, no eyes, no face, no skin. Long pointed elf ears stick out from the hair or hood. Dressed for a freezing snowy land, elegant magic-science gear (silver, pale blue glass, fur trim).
Top row (centered): the fully assembled character, floating, arms slightly out to the sides, empty hands closed as if gripping something.
Bottom row, left to right, each part separated by wide gaps, parts must not touch:
1. head: a short frosty-blue hood with elf ears, frost crystals on the edge
2. torso: a fur-trimmed vest with small round frost mines clipped on
3. upper arm (pointing down): sleeve with frost-blue patches
4. upper arm (mirror of 3)
5. hand: a padded glove, closed fist
6. hand (mirror of 5)
7. a pouch with a glowing blue mine, to hang at the waist
```

### E-11 電工（雷撃コイル・後衛）
→ `ArtSource/raw/enemy_parts/elf_electrician_sheet.png`
```
Pixel art game sprite sheet on a flat magenta (#FF00FF) background, 16-bit era, crisp 1-pixel dark outlines, front view slightly from above, no text, no weapon in the hands.
The character is an empty hollow shell: where the face should be there is only a pitch-black empty hole, no eyes, no face, no skin. Long pointed elf ears stick out from the hair or hood. Dressed for a freezing snowy land, elegant magic-science gear (silver, pale blue glass, fur trim).
Top row (centered): the fully assembled character, floating, arms slightly out to the sides, empty hands closed as if gripping something.
Bottom row, left to right, each part separated by wide gaps, parts must not touch:
1. head: silver hair with tall elf ears and a headset with tiny copper coils
2. torso: a white lab coat with copper wires and a glowing blue battery on the chest
3. upper arm (pointing down): white sleeve with a copper ring
4. upper arm (mirror of 3)
5. hand: a rubber insulating glove, closed fist
6. hand (mirror of 5)
7. a small glass jar with lightning inside, to hang at the waist
```

### E-12 避雷針の技師（魔導の避雷針・中衛）
→ `ArtSource/raw/enemy_parts/elf_lightning_rod_sheet.png`
```
Pixel art game sprite sheet on a flat magenta (#FF00FF) background, 16-bit era, crisp 1-pixel dark outlines, front view slightly from above, no text, no weapon in the hands.
The character is an empty hollow shell: where the face should be there is only a pitch-black empty hole, no eyes, no face, no skin. Long pointed elf ears stick out from the hair or hood. Dressed for a freezing snowy land, elegant magic-science gear (silver, pale blue glass, fur trim).
Top row (centered): the fully assembled character, floating, arms slightly out to the sides, empty hands closed as if gripping something.
Bottom row, left to right, each part separated by wide gaps, parts must not touch:
1. head: a pointed silver cap with a tiny lightning rod on top, elf ears
2. torso: a dark blue robe with silver lines like circuits
3. upper arm (pointing down): dark blue sleeve with silver rings
4. upper arm (mirror of 3)
5. hand: a silver glove, closed fist
6. hand (mirror of 5)
7. a small crystal lens, to hang at the waist
```

### E-13 機関士（過熱炉・スキル）
→ `ArtSource/raw/enemy_parts/dwarf_engineer_sheet.png`
```
Pixel art game sprite sheet on a flat magenta (#FF00FF) background, 16-bit era, crisp 1-pixel dark outlines, front view slightly from above, no text, no weapon in the hands.
The character is a short, stocky, broad-shouldered dwarf, but an empty hollow shell: where the face should be there is only a pitch-black empty hole, no eyes, no face, no skin. A thick braided beard hangs below the black hole (the beard is part of the shell). Dressed as a steam-engine mechanic of a snowy land (oily leather, brass gauges, fur).
Top row (centered): the fully assembled character, floating, arms slightly out to the sides, empty hands closed as if gripping something.
Bottom row, left to right, each part separated by wide gaps, parts must not touch:
1. head: a striped engineer's cap and soot-black braided beard
2. torso: overalls with a red-hot glowing furnace door on the chest
3. upper arm (pointing down): sooty arm with a leather band
4. upper arm (mirror of 3)
5. hand: a heat-proof thick glove, closed fist
6. hand (mirror of 5)
7. a coal shovel head, to hang at the waist
```

### E-14 人形技師（ボイラー人形・スキル）
→ `ArtSource/raw/enemy_parts/dwarf_puppeteer_sheet.png`
```
Pixel art game sprite sheet on a flat magenta (#FF00FF) background, 16-bit era, crisp 1-pixel dark outlines, front view slightly from above, no text, no weapon in the hands.
The character is a short, stocky, broad-shouldered dwarf, but an empty hollow shell: where the face should be there is only a pitch-black empty hole, no eyes, no face, no skin. A thick braided beard hangs below the black hole (the beard is part of the shell). Dressed as a steam-engine mechanic of a snowy land (oily leather, brass gauges, fur).
Top row (centered): the fully assembled character, floating, arms slightly out to the sides, empty hands closed as if gripping something.
Bottom row, left to right, each part separated by wide gaps, parts must not touch:
1. head: a top hat with gears and goggles, a curled braided beard
2. torso: a long coat with a tiny boiler doll peeking from the pocket
3. upper arm (pointing down): sleeve with puppet strings hanging
4. upper arm (mirror of 3)
5. hand: a glove with control rings on the fingers, closed fist
6. hand (mirror of 5)
7. a tiny boiler with a pressure valve, to hang at the waist
```

### E-15 偵察機乗り（偵察機・スキル）
→ `ArtSource/raw/enemy_parts/human_scout_pilot_sheet.png`
```
Pixel art game sprite sheet on a flat magenta (#FF00FF) background, 16-bit era, crisp 1-pixel dark outlines, front view slightly from above, no text, no weapon in the hands.
The character is an empty hollow shell: where the face should be there is only a pitch-black empty hole, no eyes, no face, no skin. Dressed for a freezing snowy land with steam-age technology (brass, leather, wool, goggles).
Top row (centered): the fully assembled character, floating, arms slightly out to the sides, empty hands closed as if gripping something.
Bottom row, left to right, each part separated by wide gaps, parts must not touch:
1. head: a leather aviator cap with big round goggles and a scarf
2. torso: a brown bomber jacket with fur collar and a small remote-control box
3. upper arm (pointing down): jacket sleeve with a patch of wings
4. upper arm (mirror of 3)
5. hand: a thick leather glove, closed fist
6. hand (mirror of 5)
7. a tiny propeller, to hang at the waist
```

### E-16 雪原の斥候（吹雪の帳・スキル）
→ `ArtSource/raw/enemy_parts/elf_snow_scout_sheet.png`
```
Pixel art game sprite sheet on a flat magenta (#FF00FF) background, 16-bit era, crisp 1-pixel dark outlines, front view slightly from above, no text, no weapon in the hands.
The character is an empty hollow shell: where the face should be there is only a pitch-black empty hole, no eyes, no face, no skin. Long pointed elf ears stick out from the hair or hood. Dressed for a freezing snowy land, elegant magic-science gear (silver, pale blue glass, fur trim).
Top row (centered): the fully assembled character, floating, arms slightly out to the sides, empty hands closed as if gripping something.
Bottom row, left to right, each part separated by wide gaps, parts must not touch:
1. head: a white hood with elf ears, snow swirling around it
2. torso: a white cloak with silver snowflake embroidery
3. upper arm (pointing down): white sleeve with a fur cuff
4. upper arm (mirror of 3)
5. hand: a white glove, closed fist
6. hand (mirror of 5)
7. a small silver bell with a snowflake, to hang at the waist
```

### E-17 反動砲の砲手（反動砲・スキル）
→ `ArtSource/raw/enemy_parts/human_recoil_gunner_sheet.png`
```
Pixel art game sprite sheet on a flat magenta (#FF00FF) background, 16-bit era, crisp 1-pixel dark outlines, front view slightly from above, no text, no weapon in the hands.
The character is an empty hollow shell: where the face should be there is only a pitch-black empty hole, no eyes, no face, no skin. Dressed for a freezing snowy land with steam-age technology (brass, leather, wool, goggles).
Top row (centered): the fully assembled character, floating, arms slightly out to the sides, empty hands closed as if gripping something.
Bottom row, left to right, each part separated by wide gaps, parts must not touch:
1. head: a heavy padded helmet with a visor, steam vents on the side
2. torso: a stout armored coat with a big shoulder brace for recoil
3. upper arm (pointing down): heavily padded sleeve
4. upper arm (mirror of 3)
5. hand: a big padded glove, closed fist
6. hand (mirror of 5)
7. a brass shell casing, to hang at the waist
```

### E-18 軌道技師（軌道拡張機・スキル）
→ `ArtSource/raw/enemy_parts/elf_orbit_engineer_sheet.png`
```
Pixel art game sprite sheet on a flat magenta (#FF00FF) background, 16-bit era, crisp 1-pixel dark outlines, front view slightly from above, no text, no weapon in the hands.
The character is an empty hollow shell: where the face should be there is only a pitch-black empty hole, no eyes, no face, no skin. Long pointed elf ears stick out from the hair or hood. Dressed for a freezing snowy land, elegant magic-science gear (silver, pale blue glass, fur trim).
Top row (centered): the fully assembled character, floating, arms slightly out to the sides, empty hands closed as if gripping something.
Bottom row, left to right, each part separated by wide gaps, parts must not touch:
1. head: silver hair with elf ears and a thin circlet with small orbiting rings
2. torso: a pale coat with a device of concentric brass rings on the chest
3. upper arm (pointing down): pale sleeve with a brass ring
4. upper arm (mirror of 3)
5. hand: a silver glove, closed fist
6. hand (mirror of 5)
7. a small orrery-like ring device, to hang at the waist
```

### E-19 中ボス：砲兵隊長（4面）
→ `ArtSource/raw/enemy_parts/human_artillery_captain_sheet.png`
```
Pixel art game sprite sheet on a flat magenta (#FF00FF) background, 16-bit era, crisp 1-pixel dark outlines, front view slightly from above, no text, no weapon in the hands.
The character is an empty hollow shell: where the face should be there is only a pitch-black empty hole, no eyes, no face, no skin. Dressed for a freezing snowy land with steam-age technology (brass, leather, wool, goggles).
A big decorated artillery captain, larger and more decorated than ordinary soldiers.
Top row (centered): the fully assembled character, floating, arms slightly out to the sides, empty hands closed as if gripping something.
Bottom row, left to right, each part separated by wide gaps, parts must not touch:
1. head: a tall black fur hat with a brass badge and a monocle-like scope over the black hole
2. torso: a long dark red officer's greatcoat with gold epaulettes and medals
3. upper arm (pointing down): sleeve with gold braids and a steel shoulder plate
4. upper arm (mirror of 3)
5. hand: a white officer's glove, closed fist
6. hand (mirror of 5)
7. a brass spyglass, to hang at the waist
```

### E-20 中ボス：機関長（8面）
→ `ArtSource/raw/enemy_parts/dwarf_chief_engineer_sheet.png`
```
Pixel art game sprite sheet on a flat magenta (#FF00FF) background, 16-bit era, crisp 1-pixel dark outlines, front view slightly from above, no text, no weapon in the hands.
The character is a short, stocky, broad-shouldered dwarf, but an empty hollow shell: where the face should be there is only a pitch-black empty hole, no eyes, no face, no skin. A thick braided beard hangs below the black hole (the beard is part of the shell). Dressed as a steam-engine mechanic of a snowy land (oily leather, brass gauges, fur).
A huge veteran chief engineer, larger and more decorated than ordinary dwarves.
Top row (centered): the fully assembled character, floating, arms slightly out to the sides, empty hands closed as if gripping something.
Bottom row, left to right, each part separated by wide gaps, parts must not touch:
1. head: a brass helmet with two steam whistles and a massive white braided beard with brass rings
2. torso: heavy riveted armor-overalls with a glowing pressure core in the chest
3. upper arm (pointing down): massive arm with a piston shoulder
4. upper arm (mirror of 3)
5. hand: a huge iron glove with brass knuckles, closed fist
6. hand (mirror of 5)
7. a big ring of valve keys, to hang at the waist
```

### E-21 ボス：科学の女王（12面・後衛）
→ `ArtSource/raw/enemy_parts/elf_science_queen_sheet.png`
```
Pixel art game sprite sheet on a flat magenta (#FF00FF) background, 16-bit era, crisp 1-pixel dark outlines, front view slightly from above, no text, no weapon in the hands.
The character is an empty hollow shell: where the face should be there is only a pitch-black empty hole, no eyes, no face, no skin. Long pointed elf ears stick out from the hair or hood. Dressed for a freezing snowy land, elegant magic-science gear (silver, pale blue glass, fur trim).
The elf queen of science: tall, regal and cold, more decorated than anyone.
Top row (centered): the fully assembled character, floating, arms slightly out to the sides, empty hands closed as if gripping something.
Bottom row, left to right, each part separated by wide gaps, parts must not touch:
1. head: long silver hair with tall elf ears, a crown made of glass tubes and silver circuits glowing blue
2. torso: a royal white and silver gown-coat with a glowing blue core and a fur mantle
3. upper arm (pointing down): white sleeve with silver lightning lines
4. upper arm (mirror of 3)
5. hand: a long silver glove, closed fist
6. hand (mirror of 5)
7. a crystal flask with crackling lightning, to hang at the waist
```

### E-22 ボス：エルフの王子（12面・前衛）
→ `ArtSource/raw/enemy_parts/elf_prince_sheet.png`
```
Pixel art game sprite sheet on a flat magenta (#FF00FF) background, 16-bit era, crisp 1-pixel dark outlines, front view slightly from above, no text, no weapon in the hands.
The character is an empty hollow shell: where the face should be there is only a pitch-black empty hole, no eyes, no face, no skin. Long pointed elf ears stick out from the hair or hood. Dressed for a freezing snowy land, elegant magic-science gear (silver, pale blue glass, fur trim).
The real elf prince (the boss of chapter 2 was only his magic copy), now wearing a chemist's gear: noble, graceful and dangerous.
Top row (centered): the fully assembled character, floating, arms slightly out to the sides, empty hands closed as if gripping something.
Bottom row, left to right, each part separated by wide gaps, parts must not touch:
1. head: flowing platinum hair, long elf ears, a slim golden circlet of leaves and lab goggles pushed up
2. torso: a royal white and gold coat with a green mantle, rows of small red and blue vials across the chest
3. upper arm (pointing down): white sleeve with gold trim and a vial holster
4. upper arm (mirror of 3)
5. hand: a white glove stained with red and blue, closed fist
6. hand (mirror of 5)
7. a belt pouch holding a red vial and a blue vial, to hang at the waist
```

## 4. 動物（2匹・1匹1枚）
1章の狼・熊の絵を白く塗り替えても使える。新しく作るなら次の2枚。

### F-1 雪狼（遠吠え）
→ `ArtSource/raw/enemy_parts/snow_wolf_sheet.png`
```
Pixel art game sprite sheet on a flat magenta (#FF00FF) background, 16-bit era, thick dark 1-pixel outlines, realistic wild animal (not cute, no big shiny eyes), slightly fierce, muted natural colors.
Viewed from high above at a steep angle: the animal walks straight toward the viewer, its face looking up at the viewer, the back and body seen from above as a rounded shape, legs sticking out at the sides of the body.
Top row (centered): the fully assembled animal: a lean white snow wolf with thick frosty fur and pale blue eyes-glint.
Bottom row, left to right, each part separated by wide gaps, parts must not touch:
1. head
2. body
3. front leg (wolf's left)
4. front leg (right)
5. hind leg (left)
6. hind leg (right)
7. bushy white tail
```

### F-2 白熊（荒熊の怒り）
→ `ArtSource/raw/enemy_parts/polar_bear_sheet.png`
```
Pixel art game sprite sheet on a flat magenta (#FF00FF) background, 16-bit era, thick dark 1-pixel outlines, realistic wild animal (not cute, no big shiny eyes), slightly fierce, muted natural colors.
Viewed from high above at a steep angle: the animal walks straight toward the viewer, its face looking up at the viewer, the back and body seen from above as a rounded shape, legs sticking out at the sides of the body.
Top row (centered): the fully assembled animal: a huge polar bear with thick white fur, scars, and frost on its back.
Bottom row, left to right, each part separated by wide gaps, parts must not touch:
1. head
2. big round body
3. front paw (bear's left)
4. front paw (right)
5. hind leg (left)
6. hind leg (right)
7. short tail
```

## 5. 地面（5種類 × 下地1枚＋飾り1枚）
下地（L1）は不透明のシームレス（マゼンタは使わない）。飾り（L2〜L4）はマゼンタ背景のシート。

### 雪原（1・2・9面）・下地（L1）
→ `ArtSource/raw/ground/ch4_snowfield_l1.png`
```
Seamless tileable top-down ground texture in pixel art, viewed straight from above, 1254x1254 pixels where each pixel dot is about 10 pixels, opaque, no magenta, no objects, no shadows from above.
Deep snowy plain: soft white snow with faint blue shadows, a few packed footprints and wind ripples, even and natural so it tiles without visible seams.
```

### 雪原（1・2・9面）・飾り（L2〜L4）
→ `ArtSource/raw/ground/ch4_snowfield_sheet.png`
```
Top-down pixel art ground decal sheet on a flat magenta (#FF00FF) background, viewed straight from above, 16-bit, crisp, wide gaps between pieces so they never touch, no text.
Top row: 4 broad irregular patches: packed icy snow, bluish ice sheet, trampled grey slush, fresh powder drift.
Middle row: 4 tufts: a frozen dry grass tuft, a small snow-covered shrub, a cluster of icy pebbles, a tiny pine sapling.
Bottom row: 6 small details: a few stones, a frozen puddle, an animal track, a broken brass gear, a lost goggle lens, a crack in the ice.
```

### 蒸気の街（3・4・5面）・下地（L1）
→ `ArtSource/raw/ground/ch4_steam_town_l1.png`
```
Seamless tileable top-down ground texture in pixel art, viewed straight from above, 1254x1254 pixels where each pixel dot is about 10 pixels, opaque, no magenta, no objects, no shadows from above.
Snowy cobblestone street of a steam-age city: grey stones with snow in the gaps, faint soot stains, a few round iron manhole covers, even so it tiles without visible seams.
```

### 蒸気の街（3・4・5面）・飾り（L2〜L4）
→ `ArtSource/raw/ground/ch4_steam_town_sheet.png`
```
Top-down pixel art ground decal sheet on a flat magenta (#FF00FF) background, viewed straight from above, 16-bit, crisp, wide gaps between pieces so they never touch, no text.
Top row: 4 broad irregular patches: wet dark cobbles, slushy snow, soot-stained stone, warm steam-melted patch.
Middle row: 4 tufts: a small pile of coal, a snow pile, a cluster of scattered bolts, a small weed through stones.
Bottom row: 6 small details: a dropped gear, a brass bolt, a torn poster scrap (no text), a coin, a small grate, a crack in the stone.
```

### 鉄道（6面）・下地（L1）
→ `ArtSource/raw/ground/ch4_railway_l1.png`
```
Seamless tileable top-down ground texture in pixel art, viewed straight from above, 1254x1254 pixels where each pixel dot is about 10 pixels, opaque, no magenta, no objects, no shadows from above.
Snowy mountain railway bed seen from above: dark gravel ballast and snow, no rails (rails are separate decals), even so it tiles without visible seams.
```

### 鉄道（6面）・飾り（L2〜L4）
→ `ArtSource/raw/ground/ch4_railway_sheet.png`
```
Top-down pixel art ground decal sheet on a flat magenta (#FF00FF) background, viewed straight from above, 16-bit, crisp, wide gaps between pieces so they never touch, no text.
Top row: 4 broad irregular patches: long straight rail segment with wooden sleepers (vertical), snow drift, dark gravel, frozen mud.
Middle row: 4 tufts: a snowy pine branch, a rock with snow cap, a coal lump pile, a frozen bush.
Bottom row: 6 small details: a rail spike, a broken sleeper piece, a coal lump, a signal lamp shard, a bolt, an icicle.
```

### 工場（7・8面）・下地（L1）
→ `ArtSource/raw/ground/ch4_factory_l1.png`
```
Seamless tileable top-down ground texture in pixel art, viewed straight from above, 1254x1254 pixels where each pixel dot is about 10 pixels, opaque, no magenta, no objects, no shadows from above.
Factory floor of a steam-engine works: riveted dark iron plates with yellow-black warning stripes at the edges, oil stains, light frost, even so it tiles without visible seams.
```

### 工場（7・8面）・飾り（L2〜L4）
→ `ArtSource/raw/ground/ch4_factory_sheet.png`
```
Top-down pixel art ground decal sheet on a flat magenta (#FF00FF) background, viewed straight from above, 16-bit, crisp, wide gaps between pieces so they never touch, no text.
Top row: 4 broad irregular patches: oil puddle, rusty plate, frosted metal, grated vent.
Middle row: 4 tufts: a pile of scrap metal, a coil of pipe, a heap of bolts, a small toolbox.
Bottom row: 6 small details: a wrench, a gear, a valve wheel, a spring, a broken gauge, a crack in the plate.
```

### 研究所（10・11・12面）・下地（L1）
→ `ArtSource/raw/ground/ch4_laboratory_l1.png`
```
Seamless tileable top-down ground texture in pixel art, viewed straight from above, 1254x1254 pixels where each pixel dot is about 10 pixels, opaque, no magenta, no objects, no shadows from above.
Laboratory floor: polished pale metal and frosted glass tiles with thin glowing blue lines like circuits, even so it tiles without visible seams.
```

### 研究所（10・11・12面）・飾り（L2〜L4）
→ `ArtSource/raw/ground/ch4_laboratory_sheet.png`
```
Top-down pixel art ground decal sheet on a flat magenta (#FF00FF) background, viewed straight from above, 16-bit, crisp, wide gaps between pieces so they never touch, no text.
Top row: 4 broad irregular patches: frosted glass tile, scorched metal, spilled blue liquid, cracked crystal tile.
Middle row: 4 tufts: a cluster of broken test tubes, a small coil of copper wire, a tiny tesla spark, a pile of crystal shards.
Bottom row: 6 small details: a vial, a lens, a burnt paper scrap (no text), a copper ring, a spark mark, a crack with blue light.
```

## 6. 地上物（5枚）
### 雪原の地上物
→ `ArtSource/raw/objects/ch4_snowfield_objects.png`
```
Pixel art game objects sprite sheet on a flat magenta (#FF00FF) background, 16-bit, crisp 1-pixel dark outlines, front view slightly from above, wide gaps between objects so they never touch, no text.
Objects for a snowy northern plain: 1. a tall snow-covered pine tree, 2. a large snow-capped boulder, 3. a small rock, 4. a frozen wooden fence, 5. a brass border lamp post, 6. a snowed-in abandoned cart, 7. a snowman-like snow pile.
```

### 蒸気の街の地上物
→ `ArtSource/raw/objects/ch4_steam_town_objects.png`
```
Pixel art game objects sprite sheet on a flat magenta (#FF00FF) background, 16-bit, crisp 1-pixel dark outlines, front view slightly from above, wide gaps between objects so they never touch, no text.
Objects for a steam-age snowy city: 1. a brick chimney puffing steam, 2. a brass street lamp, 3. a stack of crates, 4. a big pressure tank with gauges, 5. a gear-shaped shop sign (no text), 6. a small brick house with a copper roof (big), 7. a steam pipe junction.
```

### 鉄道の地上物
→ `ArtSource/raw/objects/ch4_railway_objects.png`
```
Pixel art game objects sprite sheet on a flat magenta (#FF00FF) background, 16-bit, crisp 1-pixel dark outlines, front view slightly from above, wide gaps between objects so they never touch, no text.
Objects for a snowy mountain railway: 1. a signal post with a lamp, 2. a water tower for locomotives (big), 3. a coal pile, 4. a snow-covered rock, 5. a wooden sleeper stack, 6. a lone pine tree, 7. a railway switch lever.
```

### 工場の地上物
→ `ArtSource/raw/objects/ch4_factory_objects.png`
```
Pixel art game objects sprite sheet on a flat magenta (#FF00FF) background, 16-bit, crisp 1-pixel dark outlines, front view slightly from above, wide gaps between objects so they never touch, no text.
Objects for a steam-engine factory: 1. a big boiler with pipes (big), 2. a conveyor belt segment, 3. a crane hook on a frame, 4. a stack of iron plates, 5. a toolbox cart, 6. a giant gear leaning on a wall, 7. a small furnace.
```

### 研究所の地上物
→ `ArtSource/raw/objects/ch4_laboratory_objects.png`
```
Pixel art game objects sprite sheet on a flat magenta (#FF00FF) background, 16-bit, crisp 1-pixel dark outlines, front view slightly from above, wide gaps between objects so they never touch, no text.
Objects for a magic-science laboratory: 1. a tesla coil tower crackling with blue lightning (big), 2. a glass tank with blue liquid, 3. a desk with test tubes, 4. a frosted crystal pillar, 5. a copper cable spool, 6. a broken experiment capsule, 7. a telescope-like device.
```

## 7. 壊す置物・技の見た目・アクセサリ（1枚にまとめた）
### 置物とアクセサリ
→ `ArtSource/raw/ch4/special_objects.png`
```
Pixel art game objects sprite sheet on a flat magenta (#FF00FF) background, 16-bit, crisp 1-pixel dark outlines, front view slightly from above, three rows, wide gaps between objects so they never touch, no text.
Row 1 (things to destroy, each drawn intact and then cracked next to it):
1. a brass steam valve on a thick pipe with a red wheel (intact), 2. the same valve cracked and blasting white steam,
3. a tall lightning pillar: a metal tower with glass rings and a crackling blue top (intact), 4. the same pillar broken and sparking.
Row 2 (skill and weapon effects):
5. a small round walking boiler robot (Boiler Doll), 6. a small brass propeller scout drone, 7. a steel stake driven into the ground venting steam,
8. a frost mine placed on the ground glowing blue, 9. a red vial and a blue vial splashing together in a small explosion.
Row 3 (small item icons, about 48x48 pixels each):
10. Aiming Goggles: brass goggles with a red targeting lens,
11. Spare Gear: a shiny brass gear with a small wind-up key.
```

## 8. 立ち絵（2枚。タップ詳細・図鑑で黒塗りで出す）
### 科学の女王
→ `ArtSource/raw/story/elf_science_queen_portrait.png`
```
Pixel art character portrait, upper body, three-quarter view, on a flat magenta (#FF00FF) background, 16-bit era, detailed, crisp outlines, no text.
The elf queen of science: long silver hair, tall pointed ears, a crown of glass tubes and silver circuits glowing blue, a royal white and silver coat with a fur mantle, holding an ornate scepter with three tesla coils crackling with blue lightning. Cold, brilliant, commanding expression.
```

### エルフの王子
→ `ArtSource/raw/story/elf_prince_portrait.png`
```
Pixel art character portrait, upper body, three-quarter view, on a flat magenta (#FF00FF) background, 16-bit era, detailed, crisp outlines, no text.
The real elf prince: flowing platinum hair, long pointed ears, slim golden circlet of leaves with lab goggles pushed up, royal white and gold coat with a green mantle and rows of red and blue vials, holding two slender swords, one glowing red and one glowing blue. Calm, confident, a little reckless expression.
```

## 9. 地図（大陸の地図）
→ `ArtSource/raw/ui/map_ch4.png`
1〜3章の地図と同じ形の正方形。地図の上の印・道の点はコードで付ける。
```
Top-down fantasy continent map in detailed 16-bit pixel art, square image, framed by an old torn parchment border with ornate dark corners, no text, no letters, no labels.
The land is a frozen northern continent of steam and magic science, surrounded by a dark icy sea with floating ice.
South: wide white snowfields with a frozen border fence and a frozen canal with drawbridges.
Center-west: a big steam-age city with brass gear gates, many chimneys puffing steam and a tall clock tower in a central plaza.
Center-east: snowy mountains crossed by a long railway with iron bridges, a large steam-engine factory and a locomotive depot.
North-east: a mountain pass with polar bears' tracks.
Far north: a laboratory fortress behind an ice wall with lightning pillars, and a tall research tower on top crackling with blue lightning.
A faint winding path connects the snowfields, the city, the railway, the factory and the research tower. Cold, ingenious atmosphere: snow white, steel grey, brass gold, electric blue.
```

## 10. ステージの詳細の絵（12枚）
→ `ArtSource/raw/stages/ch4_<名前>.png`
3章と同じ、横長の小さな風景（ゲームでは約100x80ドット）。共通の書き出し：
```
Small landscape vignette in detailed 16-bit pixel art, wider than tall (5:4), on a flat magenta (#FF00FF) background, the scene has soft irregular edges like a cut-out, no text, no characters.
```
上の書き出しの後に、それぞれ次の1行を付ける：
1. `ch4_blizzard_field`：Scene: a white snowfield in a blizzard, a frozen wooden border fence, a brass lamp post half-buried in snow.
2. `ch4_frozen_canal`：Scene: a frozen canal with a brass drawbridge raised, ice on the water, steam rising from pipes along the bank.
3. `ch4_city_gate`（蒸気の弁を壊す）：Scene: a huge brass gear-shaped city gate with chimneys behind, big steam valves with red wheels on thick pipes beside the gate.
4. `ch4_gear_plaza`（中ボス：砲兵隊長）：Scene: a snowy city plaza with a giant clock tower full of gears, cannons lined up along the edge.
5. `ch4_workshop_street`：Scene: a narrow street of steam workshops with copper pipes overhead, small walking boiler robots and clockwork toys in the windows.
6. `ch4_mountain_railway`（生き残る）：Scene: a railway running along a snowy mountain over an iron bridge, a blizzard sweeping across.
7. `ch4_frozen_factory`：Scene: inside a steam-engine factory, conveyor belts, giant boilers and cranes, frost on the windows.
8. `ch4_engine_depot`（中ボス：機関長）：Scene: a locomotive depot with black steam engines in a row, a turntable and hanging chains.
9. `ch4_polar_pass`：Scene: a narrow snowy mountain pass with big polar bear tracks and wind-blown snow.
10. `ch4_lab_wall`（雷の柱を壊す）：Scene: a towering ice wall of a laboratory fortress with two metal lightning pillars crackling with blue light.
11. `ch4_experiment_hall`：Scene: a glass experiment hall full of test tubes, glowing tanks and copper coils.
12. `ch4_research_tower`（ボス：女王と王子）：Scene: the top of a tall research tower, a giant experiment machine with three tesla coils and a crackling blue core, a cold night sky.
