# 生成プロンプト（2026-10-23）

決まりはこれまでと同じ：背景はマゼンタ（#FF00FF）、文字は入れない、部品の間を広く空ける、ドット絵。
背景の絵だけはマゼンタではなく、画面いっぱいの絵。

---

## 1. 地図の上のステージの印（いまの茶色の点の代わり）
状態ごとに形を変えて、地図の上で一目で分かるように。印の下に名前の札はコードで付ける。
```
Pixel art game UI sprite sheet on a flat magenta (#FF00FF) background, pieces clearly separated with wide gaps, front view, no text, no letters, no numbers.
Style: markers placed on an old parchment adventure map, medieval fantasy, crisp 1-pixel outlines, limited palette, 16-bit era, readable at small size (about 32x40 pixels each).
1. LOCKED stage: a small grey stone cairn half hidden in faint fog, dull colors.
2. OPEN stage (not cleared yet): a red map pin with a small fluttering red pennant flag, bright and inviting.
3. CLEARED stage: the same pin but the pennant is replaced by a small dark red ink cross mark painted on a round parchment tag, slightly faded.
4. BOSS stage (not cleared): a black iron pin with a tattered dark banner showing a horned skull silhouette, ominous red glow at the base.
5. BOSS stage (cleared): the same black pin with the banner torn down and a red ink cross over the skull.
6. SELECTED highlight: a soft golden ring drawn on the ground (an ellipse seen from above, about 48x20 pixels), empty center.
7. the player's current-position token: a small dark hooded silhouette standing on a round wooden base (about 24x32 pixels).
8. a short dotted path segment in dark brown ink (about 24x6 pixels), for drawing routes between markers.
```

## 2. 背景（4枚）　縦長 9:16、ホームの「冒険者の部屋の机」と同じ描き方
真ん中から下は書類や一覧が重なるので、明るさは控えめで、細かすぎない絵に。
上のほうと左右の端に見どころを寄せる。

### 2-1. ショップ（売買）
```
Pixel art background illustration, vertical 9:16, no text, no letters, no UI.
A dim cozy medieval merchant's shop interior at night seen from behind the counter: a heavy wooden counter across the lower part of the picture (its top surface is plain and empty), shelves on the back wall with swords, bows, small shields, potion bottles and rolled scrolls, a brass balance scale, a hanging oil lantern giving warm orange light, a small sack of gold coins. Rich 16-bit pixel art, warm browns and amber light, soft vignette, the center area calm and not too detailed so UI cards can be placed over it.
```

### 2-2. 実績
```
Pixel art background illustration, vertical 9:16, no text, no letters, no UI.
A medieval adventurer's trophy hall: a stone wall with hanging banners, mounted beast trophies (a wolf head, bear claws, crossed antlers), shelves with medals, small trophies and sealed certificates with red wax, a wooden notice board, warm torch light from the sides. Rich 16-bit pixel art, warm and proud mood, the center calm and slightly darker so a list of paper cards can be placed over it.
```

### 2-3. 図鑑
```
Pixel art background illustration, vertical 9:16, no text, no letters, no UI.
A quiet scholar's study at night: tall bookshelves full of old leather books on both sides, a large open monster encyclopedia resting on a wooden lectern in the lower center (its pages blank), candles, a magnifying glass, ink and quill, pinned sketches of beasts on the wall, a round window with moonlight. Rich 16-bit pixel art, deep blue and warm candle tones, the center calm so UI can be placed over it.
```

### 2-4. 強化（合成）
```
Pixel art background illustration, vertical 9:16, no text, no letters, no UI.
A blacksmith's forge combined with an alchemist's workshop: a glowing furnace and a big iron anvil with a hammer on one side, on the other side a stone table with a faintly glowing purple magic circle carved into it (used to fuse items), tongs, crucibles, hanging tools, sparks and warm glow. Rich 16-bit pixel art, orange fire light against dark stone, the center calm and a bit darker so UI can be placed over it.
```

## 3. 種類の印（カードに付ける小さなアイコン）
16x16 くらい。カードの角や下の帯に並べる。下の「カードの見せ方」の案で使う。
```
Pixel art icon sheet on a flat magenta (#FF00FF) background, each icon about 16x16 pixels inside a small round dark coin-shaped badge, clearly separated, no text, crisp 1-pixel outlines, 16-bit era, readable at tiny size.
1. MELEE: a short sword
2. RANGED: a bow with an arrow
3. PHYSICAL damage: a steel fist / gauntlet (grey-silver badge)
4. MAGIC damage: a four-pointed star sparkle (blue badge)
5. BLOOD damage: a red blood drop (crimson badge)
6. ATTACK role: crossed swords
7. DEFENSE role: a round shield
8. AUTO skill: a small gear
9. MANUAL skill: a pointing hand / finger tap
10. MP cost: a blue mana droplet
11. HP cost: a red heart
12. COOLDOWN: a small hourglass
```

## 4. アイテムカードの枠（縦長）＋特殊能力の宝石
ホームの所持品・装備の変更・強化・詳細の画面で共通に使う。スキルカードの枠と同じ5段階（C＝旅人の木枠、R＝森の狩人、SR＝騎士の銀、SSR＝王家の魔術、UR＝聖なる遺物）。
下の縁に宝石をはめる穴を3つ。合成で特殊能力が付くと、その能力の絵の宝石がはまる。

### 4-1. 枠
```
Pixel art game UI sprite sheet on a flat magenta (#FF00FF) background, five vertical card frames side by side with wide gaps, each about 48x64 pixels, front view, no text.
All five share the same shape: an ornate border around an EMPTY transparent window in the upper two thirds (for the item picture), a plain name plate strip below the window, and along the bottom edge three small round empty gem sockets.
1. C: plain worn wood with iron nails (traveler)
2. R: green-stained wood with leaves and vines (forest hunter)
3. SR: polished silver with blue enamel (knight)
4. SSR: dark purple velvet and gold filigree with a small amethyst on top (royal sorcery)
5. UR: white marble and radiant gold with a halo ornament on top (holy relic)
No glow effects, no sparkles (they are added by code).
```

### 4-2. 宝石（武器の特殊能力）
```
Pixel art icon sheet on a flat magenta (#FF00FF) background, 16 round cut gems in a 4x4 grid, each about 16x16 pixels, clearly separated, no text. Each gem has a tiny engraved glowing symbol inside it, crisp 1-pixel outlines, 16-bit era.
1. three small arrows (triple shot) – amber
2. an arrow piercing through a line (penetrate) – white
3. a burst explosion (explosion) – orange
4. a fang with a blood drop (lifesteal) – crimson
5. a snail spiral (slow) – teal
6. a cracked shield (defense down) – grey
7. a large round bullet (bigger shots) – yellow
8. two crossing slashes (extra slash) – silver
9. a lightning chain (chain) – electric blue
10. an eye with an arrow (homing) – green
11. a zigzag bouncing arrow (bounce) – lime
12. a mirror reflecting an arrow (reflect) – pale cyan
13. a boomerang (boomerang) – brown
14. three small crosshairs (multi lock-on) – red
15. an EMPTY gem socket (dark hole, nothing inside)
16. a LOCKED socket covered by a tiny iron plate with a rivet
```

---

## カードの見せ方の案（武器・スキル・アクセサリ）

**おすすめ：枠の形と色＝レア度、小さな印＝種類（文字は1文字か無し）**

- 枠の色を「物理＝緑」のように種類に使うと、レア度の色（R＝緑など）とぶつかる。枠はいちばん目立つ所なので、モチベーションになるレア度に使うのがよい
- 種類は、カードのいつも同じ場所に小さな印を並べる（3. の印）。場所が決まっていれば、文字を読まなくても形で分かる
  - 武器：左上に「近接（剣）／遠距離（弓）」、その下に「物理（拳）／魔法（星）／血（しずく）」の色付きの丸、右上に「攻（交差した剣）／防（盾）」
  - スキル：左上に「自動（歯車）／選択（指）」、右上に消費の札（MP は青いしずく＋数、HP は赤いハート＋％）。戦闘中のスキルカードと同じ見せ方
  - アクセサリ：効果の系統（攻・防・MP・状態異常）の印だけ
- 色だけに頼らない（色が見分けにくい人でも、形で分かる）
- 「遠」のような1文字は、印の絵が来るまでのつなぎに使う（今の「遠距離」より短く、カードの絵を邪魔しない）
- 下の縁の宝石の穴（4.）で、合成で付いた特殊能力が一目で分かる。詳細の画面では、宝石を押すとその説明が出る

---

## 5. 敵の札（ステージ詳細の「出現する敵」・図鑑で使う）
敵の絵（今ある敵のドット絵をそのまま中に置く）を入れる横長の札。脅威の段階（C・B・A・S）で枠を変え、まだ会っていない敵は封をした札。
名前・数・脅威の文字はコードで書く。
```
Pixel art game UI sprite sheet on a flat magenta (#FF00FF) background, pieces clearly separated with wide gaps, front view, no text, no letters, no numbers.
Style: medieval bounty hunter's monster record cards, aged parchment and dark wood, crisp 1-pixel outlines, limited palette, 16-bit era.
All cards share the same horizontal shape (about 80x40 pixels): on the left a square EMPTY transparent portrait window (about 32x32) with a small inner frame, on the right a plain parchment area with two faint ruled lines for writing (empty, no writing).
1. threat C: plain worn parchment card with a thin brown ink border
2. threat B: parchment card with a dark wooden border and iron corner rivets
3. threat A: parchment card with a dark red leather border, small claw-mark ornaments at the corners
4. threat S: black iron border with a crimson glow edge and a small horned skull emblem at the top center
5. unknown enemy: the same card but folded and sealed with a dark wax seal over the portrait window, slightly darker paper
6. a small round red ink stamp shape for the threat rank (about 16x16, empty center, for a letter written by code)
```
