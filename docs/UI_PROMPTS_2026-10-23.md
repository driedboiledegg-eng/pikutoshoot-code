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

---

## 6. 図鑑（「書見台の上の魔物図鑑」にする）

### 方針
- 図鑑のタブは、書斎の背景の上に**分厚い革の本を1冊開いた形**にする。ページの紙の上に一覧・詳細を書くので、背景の上でも読める
- タブ（敵・武器・スキル）＝本の上から垂れる**しおりのリボン**（3色）。検索＝**紙の付箋に虫眼鏡**。絞り込み＝**真鍮の小さな札**
- 一覧
  - 敵：ステージ詳細と同じ**敵の札**（脅威ごとの枠・朱の判子・未遭遇は封）を2列
  - 武器・スキル：ほかの画面と同じ**レア度の枠のカード**（武器＝縦長のカード、スキル＝戦闘中のスキルカード）を3列。まだ見ていない物は暗い札に「？」
- 詳細（いま一番見にくい所）
  - いちばん上に**大きな標本の額**（敵の絵、下に名札、右上に脅威の判子）
  - その下に「出没する場所」「持っている武器」「奪える能力」を、同じカード（スキルカードの形）で並べる
  - 数値（HP・攻撃など）は**印の絵＋数**の表。物語の話は**封をした手紙**（読める段階になると封が開く）
  - 「戻る」は本の左上の**しおり**

### 6-1. 本とページ（縦長）
```
Pixel art game UI sprite sheet on a flat magenta (#FF00FF) background, pieces clearly separated with wide gaps, front view, no text, no letters, no numbers.
Style: an old monster encyclopedia, dark brown leather and aged parchment, brass corners, crisp 1-pixel outlines, limited palette, 16-bit era.
1. a tall single book page (about 96x160 pixels): aged parchment with a dark leather book cover edge visible around it, brass corner protectors on the four corners, a slightly darker binding shadow along the left side, faint stains. The inside is EMPTY plain paper (it will be stretched).
2. three ribbon bookmarks hanging down (each about 24x48 pixels): red, green, blue silk ribbons with a small brass tip, each in two versions side by side: SELECTED (longer, bright) and NOT SELECTED (shorter, faded).
3. a search slip (about 96x20 pixels): a torn paper strip pinned at the left with a small brass magnifying glass drawn at the left end, the rest empty.
4. small brass label plates for filters (about 40x16 pixels), two versions: ON (polished, bright) and OFF (dull, darker).
5. a back button shaped like a short leather bookmark tab pointing left (about 40x20 pixels), empty.
```

### 6-2. 標本の額と、物語の手紙
```
Pixel art game UI sprite sheet on a flat magenta (#FF00FF) background, pieces clearly separated with wide gaps, front view, no text, no letters, no numbers.
Style: naturalist's specimen display, dark wood and brass, aged parchment, crisp 1-pixel outlines, limited palette, 16-bit era.
1. a large specimen display frame (about 80x80 pixels): ornate dark wooden frame with brass corners and a small brass nameplate attached at the bottom center (empty plate), the inside is an EMPTY transparent window.
2. the same frame for a boss: blackened iron with red accents and a small horned skull ornament at the top.
3. a sealed letter (about 72x40 pixels): folded parchment closed with a red wax seal and a string, slightly worn.
4. the same letter opened flat (about 72x48 pixels): unfolded parchment with a broken wax seal at the top, the inside EMPTY for text.
5. a stat row strip (about 96x12 pixels): a faint ink-ruled line with a small dot at the left end, for listing numbers.
```

---

## 7. クイック装備の札（ホームの所持品。武器・アクセサリ・スキル共通）
手配書の下の狭い場所に、たくさん並べて一目で選べる小さな札。今の縦長のカードより背が低く、横に4〜5枚並ぶ大きさ。
左上に絵の窓、下に名前の帯、右に種類の印を縦に3つはめる小さな穴。レア度で縁の素材が変わる（ほかのカードと同じ5段階）。
装備中は、札の上の端に掛ける赤い紐のタグで見せる。
```
Pixel art game UI sprite sheet on a flat magenta (#FF00FF) background, pieces clearly separated with wide gaps, front view, no text, no letters, no numbers.
Style: small inventory tags for a medieval adventurer's equipment, crisp 1-pixel outlines, limited palette, 16-bit era.
Five compact cards of the same shape (each about 48x40 pixels): a square EMPTY transparent picture window on the left two thirds, a thin plain name strip along the bottom, and along the right edge a column of three tiny round empty sockets (for small icons). Only the border material changes:
1. C: plain worn wood with iron nails
2. R: green-stained wood with leaves
3. SR: polished silver with blue enamel
4. SSR: dark purple and gold filigree
5. UR: white marble and radiant gold
Also:
6. an "equipped" marker: a small red cloth tag hanging on a short string (about 14x20 pixels), empty.
7. a "selected" outline: a thin soft golden glow border of the same card shape, empty center.
No glow effects on the five cards themselves.
```

---

## 8. ショップの棚（カードの後ろの灰色の板の代わり）
```
Pixel art game UI sprite sheet on a flat magenta (#FF00FF) background, pieces clearly separated with wide gaps, front view, no text, no letters, no numbers.
Style: medieval merchant's shop furniture, warm dark wood, iron fittings, crisp 1-pixel outlines, limited palette, 16-bit era.
1. a long horizontal wooden display shelf seen from the front (about 160x56 pixels): a back board of vertical wooden planks with a thick front shelf edge at the bottom, iron brackets at both ends, a few nails and small scratches. The middle area is plain (it will be stretched horizontally).
2. a small hanging wooden sign plate for the shelf label (about 48x16 pixels), empty, hanging from two short chains.
```

## 9. 強化（合成）の画面
### 画面の形（案）
- 上半分＝**作業台**。真ん中に選んでいる物の大きなカード。左に**材料の置き場**（必要な数だけ空きの枠が並ぶ）、右に**合成した後の姿**（Lv が1つ上がったカード）。間に矢印
- 下半分＝持ち物の一覧（クイック装備の小さな札）。武器・スキル・アクセサリのタブ、並べ替え
- 一覧の札を押す：まだ何も選んでいない／別の物 → 上の真ん中に「選んでいる物」として出る。選んでいる物と同じ物 → 左の材料の置き場へ移る
- 材料を押す：一覧へ戻る
- 右の「合成した後」を押す：合成（Lv2 以上の材料を使う時は今までどおり確認）。長押し：合成後の詳細
- 材料がそろうと、矢印と右のカードが光る。必要なゴールドは右のカードの下

### 素材
```
Pixel art game UI sprite sheet on a flat magenta (#FF00FF) background, pieces clearly separated with wide gaps, front view, no text, no letters, no numbers.
Style: a blacksmith-alchemist's fusion workbench, dark wood, iron and brass, faint purple magic glow, crisp 1-pixel outlines, limited palette, 16-bit era.
1. a wide workbench panel seen from the front (about 160x80 pixels): a thick dark wooden tabletop with iron corner plates and a few tools (tongs, small hammer) lying at the far edges, the middle area plain (it will be stretched).
2. an EMPTY material slot (about 28x32 pixels): a small iron tray / socket with a faint dashed inner outline, empty center.
3. the same material slot FILLED state: the tray with a soft warm glow around its rim, empty center.
4. a big ornate arrow pointing right (about 40x24 pixels) made of iron with brass rivets, two versions side by side: INACTIVE (dull iron) and ACTIVE (glowing purple runes along it).
5. a result pedestal frame (about 56x64 pixels): a brass and dark wood display stand with a small purple magic circle engraved on its base, the upper part EMPTY transparent (a card will be placed there).
6. a small cost plate (about 40x14 pixels) of brass with a coin engraved at the left end, the rest empty.
```

---

## 10. チュートリアル（0章）の案内の素材（2回目：王道の中世ファンタジーRPG）
1回目（暗い紫の魔力）は怪しすぎ、プレイヤーが魔王側だと悟られるので、王道のRPGの案内の見た目にする。
古い羊皮紙＋金の縁＋青い淡い光（ギルドや冒険者の手引き書のような雰囲気）。
```
Pixel art game UI sprite sheet on a flat magenta (#FF00FF) background, pieces clearly separated with wide gaps, front view, no text, no letters, no numbers.
Style: classic medieval fantasy RPG tutorial interface, like an adventurer's guidebook: warm aged parchment, polished gold and brass trim, small blue gemstones, a soft gentle light-blue glow. Friendly and heroic, nothing dark, no skulls, no purple, no smoke. Crisp 1-pixel outlines, limited palette, 16-bit era.
1. a large explanation panel (about 128x72 pixels): a parchment sheet set in a thin gold frame with a small blue gem in each corner and a tiny gold ornament at the middle of the top and bottom edges. The inside is EMPTY plain parchment (it will be stretched).
2. a small operation hint tag (about 48x16 pixels): a short ribbon-shaped parchment label with gold edges, empty.
3. a pointing hand cursor in two frames side by side (each about 20x24 pixels): a white gloved hand with a gold cuff, index finger pointing down; frame A finger up, frame B finger pressing down with a small light-blue ripple under the fingertip.
4. a highlight bracket set (about 40x40 pixels): four gold corner brackets with small blue gems, forming a square around an EMPTY center (they will be placed around a target).
5. a downward pointing arrow (about 16x20 pixels): gold with a light-blue gem, for bouncing above a target.
6. a "next" button (about 24x24 pixels): a round gold medallion with a blue gem in the center and a small right-pointing chevron engraved, empty around it.
7. a small round icon frame (about 32x32 pixels): gold ring with four small blue gems, EMPTY transparent center (for showing a weapon or skill icon inside the explanation panel).
```

---

## 11. 武器のアイコン（カード・クイック装備・知らせの帯で使う）
戦闘で回る武器の絵は縦に細長い（幅12〜50・高さ100）ので、四角い枠に入れると細い線にしか見えない。
アイコン専用に、**斜め45度に置いて、太く短く、持ち手を切り詰めて頭の部分を大きく**描いた絵を作る。
1枚の大きさは 64x64 くらい。枠はカードの側で付けるので、アイコンには枠も背景も描かない。
```
Pixel art item icon sheet on a flat magenta (#FF00FF) background, 12 icons in a 4x3 grid, each icon about 64x64 pixels, wide gaps between icons, no frames, no background plates, no text, no letters.
Style: chunky readable inventory icons for a medieval fantasy RPG, each weapon drawn diagonally (handle at bottom-left, head at top-right), the handle shortened and the head drawn large and bold so the weapon reads clearly at small size, thick dark 1-pixel outline, strong light from top-left, limited warm palette (old wood browns, dull iron grey, twine and leather), 16-bit era.
1. a crooked wooden stick with a small side twig and a few leaves
2. a rough grey fist-sized stone with a chipped edge
3. a crude bow made of a bent branch and twine, with one arrow nocked across it
4. a crude spear: a wooden pole with a sharp stone tip tied on with rope
5. a crude round-ish wooden shield made of planks bound with rope, seen from the front (not diagonal), slightly tilted
6. a farmer's hoe: wooden handle with a wide flat iron blade bent at a right angle
7. a woodcutter's hand axe: short handle, heavy iron axe head with a shiny edge
8. a grass sickle: short wooden grip with a large curved iron blade
9. a pitchfork: wooden pole with three long iron tines (show the three tines clearly)
10. a fishing rod: a bent bamboo rod with a reel, a line and a small red-white float
11. a gate guard's spear: a long pole with a broad leaf-shaped iron spearhead and a small red tassel
12. a village chief's wooden sword: a carved wooden sword with a sun emblem on the guard
```

## 12. 魔物使いの武器とアクセサリ
- 武器「ボロボロの魔導書」（決定）：遠距離（念じる）。**葉の球を2つ続けて放つ**。倒すと奪える。
  今は使わなくなった青の魔導書の絵で仮置き。絵ができたら `Assets/assets/weapons/beast_grimoire_00.png`（本）と
  `Assets/assets/weapons/leaf_orb_0〜2.png`（葉の球・3コマ）に置き（2026-10-23 取り込み済み）、「Tools/ストーリー/魔物使いに魔導書を持たせる」をもう一度実行すると差し替わる
- アクセサリ「獣語りの首飾り」（案）：呼んだ動物（仲間）が強くなる。奪える
```
Pixel art game sprite sheet on a flat magenta (#FF00FF) background, pieces clearly separated with wide gaps, no text, no letters.
Style: medieval dark fantasy, belongs to a half-demon beast tamer who wears a purple coat with feathers, crisp 1-pixel dark outlines, 16-bit era, limited palette (old leather browns, yellowed paper, moss green, deep purple, faint green glow).
1. WEAPON in-game sprite, about 48x56 pixels: a tattered old spellbook floating half open, cracked dark brown leather cover with torn corners, loose yellowed pages sticking out, a few dry leaves and a small black-purple feather tucked between the pages, a faint green glow leaking from inside. Seen from the front, slightly tilted.
2. the same book as an inventory ICON, about 64x64 pixels, drawn larger and bolder so it reads at small size.
3. the PROJECTILE, about 24x24 pixels: a round orb of swirling green leaves with a soft bright green core, a few small leaves trailing behind it, flying to the right.
4. ACCESSORY icon, about 64x64 pixels: a necklace of wolf and boar fangs strung on a leather cord with two small purple-black feathers and a central carved bone charm shaped like an animal paw, a faint purple glow around the charm.
```

## 13. 奪った・拾った時の知らせ（右側に積む帯）
今はコードで描いた四角の板。帯は横長 560x96（9スライスで伸ばす）。左にアイコンの丸い台、右に名前と「〜を奪い取った！」の文字をコードで載せる。
奪った時は「魔王側の紫の力」、拾った・買った時は「冒険者の羊皮紙」で、ひと目で区別できるように。
```
Pixel art game UI sprite sheet on a flat magenta (#FF00FF) background, pieces clearly separated with wide gaps, front view, no text, no letters, no numbers.
Style: medieval dark fantasy RPG notification UI, crisp 1-pixel outlines, 16-bit era, the middle areas plain and flat so the pieces can be 9-slice stretched and text placed on top.
1. STOLEN banner: a long horizontal plate (about 280x48 pixels) of dark violet-black torn parchment, edged with thin glowing purple magic lines, small claw-scratch marks at both ends, a faint purple mist leaking from the right edge. The center is plain dark so white text is readable.
2. GAINED banner: the same shape (about 280x48 pixels) but made of warm cream parchment with a thin brown ink border and small gold corner rivets, calm and clean.
3. a round icon socket for the left end of the STOLEN banner (about 52x52 pixels): a dark stone ring with purple runes faintly glowing around it, empty dark center.
4. a round icon socket for the GAINED banner (about 52x52 pixels): a brass ring with a dark leather center, empty.
5. a "new item" seal (about 32x32 pixels): a red wax seal stamp with a small star shape pressed into it, no letters.
6. a burst effect behind the icon when something is stolen (about 64x64 pixels): purple magic sparks bursting outward in a ring, transparent center.
7. three small type badges (about 24x24 pixels each, round): a sword (weapon), an open spell book with a sparkle (skill), a ring with a gem (accessory), each on a dark round coin.
```

## 14. ヒール（回復スキル）のアイコン
1章のスキルのアイコン（星読みの火・祈りの灯など）と同じ描き方。64x64 くらい。
```
Pixel art skill icon on a flat magenta (#FF00FF) background, single icon about 64x64 pixels, no frame, no text, no letters.
Style: matches a set of medieval fantasy skill icons, each icon is a small glowing scene above a faint magic circle drawn in perspective, crisp 1-pixel outlines, 16-bit era, vivid but soft glow.
Subject: HEAL. A pair of cupped hands holding a soft green-white glowing light shaped like a small leaf-heart, tiny sparkles and green light particles rising upward, a faint pale green holy magic circle under the hands. Gentle, warm, clearly "restore health".
```

---

## 15. 新しい敵「草刈りの娘」（脅威C・草刈り鎌）（2026-10-24）
畑で草を刈っていた村の娘。ジグザグに素早く走り込み、鎌で細かく3回斬る。出す所は畑のステージ（5面あたり）。
ほかの敵と同じ部品のシート（上の段に組み上げた見本、下の段に部品を左から）。顔は黒い空洞、武器は描かない（草刈り鎌は今の絵を持たせる）。
保存先：`ArtSource/raw/enemy_parts/sickle_girl_sheet.png`（取り込みのレシピ `Tools/enemy_parts/sickle_girl.json` は用意済み）
```
Pixel art game character parts sheet on a flat magenta (#FF00FF) background, no text, no letters, no weapon.
Style: 16-bit era medieval fantasy RPG enemy, crisp 1-pixel dark outlines, limited palette, same style as a set of hollow village enemies: the character is an empty shell of clothes floating in the air, the face is a solid black void with no features, no visible skin, no legs and no feet (the skirt ends in a ragged hem and nothing is below it).
Character: a young village girl who cuts grass in the fields. Slim and light, smaller and narrower than a grown farmer. A faded green headscarf tied under the chin with two short braids of straw-blond hair hanging out from under it. A simple brown linen dress with rolled-up sleeves, a stained cream apron tied at the waist with a cord, a few blades of grass stuck to the apron. Worn leather work gloves. A small bundle of cut grass tied with twine hanging at her right hip.
Layout:
TOP ROW: the fully assembled character once, front view, centered, floating, arms slightly away from the body with empty hands (no weapon).
BOTTOM ROW, the same character split into separate parts, laid out left to right with wide gaps between them, each part complete and not overlapping:
1. HEAD: the headscarf with the two braids, the black void face inside it.
2. TORSO: the dress body with the apron and the ragged skirt hem, the neck opening dark and empty, no arms attached.
3. UPPER ARM (the character's left arm, appears on the right side of the picture): a short puffed rolled-up sleeve.
4. UPPER ARM (the character's right arm, appears on the left side of the picture): the mirrored sleeve.
5. HAND (the character's left hand): a gloved fist with a short cuff, slightly open as if gripping a handle.
6. HAND (the character's right hand): the mirrored gloved fist.
7. HIP ITEM: the small bundle of cut grass tied with twine.
```

---

## 16. 死神コインの店（2026-10-25）
ゲームオーバーの後などに開く、死神コインで永続の強化を買う店（`DeathShopPanelUI`。今はコードの紫の板だけ）。
魔王に仕える死神の、骨と蝋燭の屋台にする。品は縦に並ぶ横長の札（左にアイコン、右に値段と買うボタン）。
```
Pixel art game UI sprite sheet on a flat magenta (#FF00FF) background, pieces clearly separated with wide gaps, front view, no text, no letters, no numbers.
Style: medieval dark fantasy RPG, a grim reaper's shop serving a demon lord, crisp 1-pixel outlines, 16-bit era, palette of bone white, dusty purple cloth, black iron and warm candle light, the middle areas of panels plain so they can be 9-slice stretched and text placed on top.
1. shop header (about 300x70 pixels): a crooked wooden signboard hanging from two short iron chains, a small carved skull at the center top, a hooded reaper's scythe crossed behind it, the board itself plain.
2. shop background panel (about 180x260 pixels): a dark purple velvet cloth draped over an old wooden stall, small melted candles on both upper corners with warm flames, bone ornaments at the corners, the middle plain and dark.
3. item row plate (about 280x64 pixels): a long horizontal plate of dark wood with bone corner caps, a round dark socket on the left for an item icon, the rest plain.
4. item row plate SOLD OUT version: the same plate covered by a torn grey cloth with a black wax seal, dull and faded.
5. buy button (about 96x40 pixels): a small purple wax tablet with a bone frame, plain center.
6. buy button disabled: the same tablet cracked and greyed out.
7. death coin pouch (about 48x48 pixels): a small black leather pouch tied with a cord, a few purple skull coins spilling out.
8. candle flame flicker (about 16x24 pixels, 3 frames in a row): a small warm candle flame.
```

---

## 17. クリア画面の「手に入れたもの」の置き場（作り直し、2026-10-25）
前の木の盆は斜めから見た絵で、縦に大きく伸ばすと布が縞になった。
今度は**真正面から見た平らな額**（縁は9スライスで伸ばしても崩れない形）と、**継ぎ目なく並べられる布の模様**を別々に作る。
画面での大きさは、横 930 × 縦 1100 くらい（縦長。カードが横4枚×2〜3段並ぶ）。
```
Pixel art game UI sprite sheet on a flat magenta (#FF00FF) background, pieces clearly separated with wide gaps, no text, no letters, no numbers.
Style: medieval dark fantasy RPG, 16-bit era, crisp 1-pixel dark outlines, warm wood, brass and deep red velvet, consistent pixel size.
1. LOOT FRAME, exactly front view, completely flat, NO perspective, NO tilt, NO shadow falling inside: a tall rectangular display frame about 200x240 pixels (portrait, width:height about 5:6). The border is a uniform dark wooden molding about 14 pixels thick on every side, with small brass corner caps on the four corners only, and one small brass ornament in the middle of the top edge. The edges between the corners are straight and repeat evenly so they can be stretched. The inside is FLAT deep red velvet with only a very faint, even texture, no folds, no wrinkles, no light spots, no gradient, so it can be stretched or tiled without visible seams.
2. VELVET TILE: a perfectly seamless tileable square of the same deep red velvet, 64x64 pixels, very subtle even texture only, no folds, no highlights, no border, edges must match when repeated.
3. CARD SLOT MARK (optional): a faint darker rectangular dent in the velvet, about 40x62 pixels, soft inner shadow, to show where one item card sits.
```

## 18. 魔物使いの魔導書（作り直し）と、鋭い落ち葉の弾（2026-10-26。取り込み済み）
- 前の本はきれいすぎた（ボロボロに見えない）。弾も「葉の球」で、風の玉に見えた → 鋭い落ち葉が刃のように飛ぶ弾にする
- 取り込み先は前と同じ：本 `Assets/assets/weapons/beast_grimoire_00.png`、アイコン `beast_grimoire_icon.png`、弾 `leaf_orb_0〜2.png`（3コマ）。置いたら「Tools/ストーリー/魔物使いに魔導書を持たせる」をもう一度実行
- 向き：本は**まっすぐ立てた正面向き**（ゲームでは回さずに立てたまま揺らす）。弾は**右向き**（先が右・尾が左。進む向きに合わせて回す）
```
Pixel art game sprite sheet on a flat magenta (#FF00FF) background, pieces clearly separated with wide gaps, no text, no letters, no numbers.
Style: medieval dark fantasy, belongs to a half-demon beast tamer who wears a purple coat with feathers, crisp 1-pixel dark outlines, 16-bit era, limited palette (rotten leather browns, stained yellow-grey paper, dark moss green, deep purple, a faint sickly green glow). Serious and grim, not cute.

1. WEAPON in-game sprite, about 48x56 pixels: a badly ruined grimoire standing upright, front view, not tilted, cover facing the viewer and slightly open at the top. The dark leather cover is cracked, scorched black at the edges, with a large chunk torn out of one corner and claw marks raking across it. The spine is split and held together with crude stitches and a rusted chain wrapped around it. Loose, torn, curling pages stick out at odd angles, some half burnt, one page hanging by a thread. Patches of moss and a few withered dark leaves grow out of the cracks, one black-purple feather jammed in the binding. A faint green glow seeps out only through the cracks and torn spots.
2. the same ruined book as an inventory ICON, about 64x64 pixels, drawn larger and bolder with the same damage, readable at small size.
3. the PROJECTILE, 3 animation frames in one row, each about 40x16 pixels, all pointing to the RIGHT: a single long, razor-sharp dead leaf shaped like a curved blade, dark green fading to rusty brown at the edges, with a hard bright edge along the cutting side and a pointed tip at the right end. Behind it on the left, two or three thin motion streaks and a few tiny torn leaf fragments. The three frames show the leaf fluttering slightly as it flies (frame 1 level, frame 2 tip tilted a little up, frame 3 tip tilted a little down), same size and position in each frame. No glowing orb, no round shape, no swirl of wind.
```
