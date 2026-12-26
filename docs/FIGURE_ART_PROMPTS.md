# コードで描く敵の、衣装の元絵（2026-12-25）

敵はコードで描く（`docs/WORLD_DECISIONS.md`「脅威度ごとの作り込み」）。その前に衣装のイメージを絵で決め、コードはその絵に合わせる。
- ボス：開発者が絵を共有する（自分の絵・生成した絵のどちらでも）。雑魚：種族ごとにまとめて作る
- **どのプロンプトにも「少し俯瞰」の文（`ART_STYLE.md`「視点の文」）を入れる**（2026-12-26）
- 弓長と弓兵は先にコードで描いたので、下の 2 枚は**衣装をもっと良くしたい時だけ**作る。出来た絵に合わせてコードを直す

## 獣使いクルト：決まった姿（A 怪物ごっこの面・**角は 1 本**）の仕上げ 2×2（2026-12-26。`CHAPTER1_REWORK.md` §29-2）
見る所：①角が 4 体とも 1 本だけで、同じ側（画面の右）か　②角の無い側に花の束があるか　③面がまん丸・かぼちゃに見えないか　④細身の青年の背丈か（幼い子・2 頭身でない）　⑤笛を吹く姿がきれいか　⑥目覚めが「通さない」姿か　⑦俯瞰か・赤が無いか
見本：ArtSource/raw/figures/pose/tamer_base.png, ArtSource/raw/figures/pose/tamer_ref.png
→ `ArtSource/raw/figures/tamer_final.png`
```
Pixel art boss character sheet on a flat magenta (#FF00FF) background: a grid of 2 columns and 2 rows of equal cells, the SAME single character four times, one full-body pose per cell, the same scale in every cell, nothing touching or crossing the cell edges, wide magenta gaps between figures.
IMAGE 1 is the approved design of this character (left: at rest, right: awakened): keep his identity, clothes, materials, colors and painting exactly, and correct only what is written below. IMAGE 2 shows two other bosses of the same island (match their richness and pixel size, do not copy them), the green leather book he carries, and the dark moonlit forest where he stands.
CAMERA (most important): high-angle three-quarter view, the camera is above the character and looks down at about 35 degrees, like a top-down action RPG. We see the TOP surface of the head, helmet and shoulders; every round rim is an ellipse whose near edge curves DOWNWARD and covers the opening; the inside or underside of the head, hat, bell or hood is NEVER visible. The body is slightly foreshortened toward the feet. NOT a low angle, NOT eye level, NOT a side view.
Who he is: a slender youth of about seventeen, half human and half demon, gentle, a fine flute player who loves the forest. His friends are running away behind him; he came back ALONE to hold the road and buy them time. The design says KINDNESS and RESOLVE. He is not evil.
THE ONE HORN (the most important feature): he was born with ONE SINGLE demon horn, on one side of his head only, always on the RIGHT side of the picture. There is never a second horn, no twig horn, no stump on the other side. The horn is real: dark, ridged, thick at the root, growing out of his own head through a gap in the mask. His whole silhouette is built around this imbalance: the head tilts slightly under its weight, and the leaf mane is longer and heavier on the horn side.
THE MASK: the village children made it for him, for the game where he always played the monster, and they made it to FIT him: a hand-carved slab of rough bark, longer than it is wide, uneven and flat, NOT a perfect circle, NOT a pumpkin, NOT a button; a notch cut out on the right so that his real horn can pass, bound around the horn root with bits of colored-out faded string; two uneven eye holes, a crooked carved mouth; a mane of leaves and ferns. On the LEFT side, where he has no horn, the children tied a small bunch of white wildflowers instead.
Clothes: an old village wool blanket as a long cloak, warm grey-brown, mended by many different hands with visible stitches of different kinds, one faded blue patch; the hem reaches the ground and hides the legs; arms and hands wrapped in linen strips; a hand-carved flute of pale wood and bone on a cord at the chest. Tall slim proportions, about six heads tall.
Top left, AT REST: standing quietly, narrow closed shape, head bowed a little, one hand resting on the flute, the closed book held against his side. The horn is short, about as long as the mask is tall.
Top right, PLAYING THE FLUTE: both hands raise the flute to the mouth slit of the mask, the body curved in one long graceful line, the head tilted toward the horn side, eyes dark, the cloak and leaves lifted softly by the wind. The closed book hangs at his hip on a strap. Peaceful and beautiful, the best moment of the sheet.
Bottom left, READING FROM THE BOOK: he steps forward and holds the open book out in front of him with one hand, the other hand spread toward the enemy, the cloak swinging back in one strong diagonal.
Bottom right, AWAKENED: his demon blood has risen. The horn has grown long, thick and sweeping, more than twice as long as before, and where it grew it split the mask: the right half of the mask is broken away along a crack that starts at the horn; behind it only darkness and one calm pale moon-white eye. The left half of the mask and the white flowers are STILL there. Feet planted, both arms spread wide to bar the way, the cloak open like a wall that hides what is behind him, the open book in one hand. He is protecting, not attacking.
Pose: all facing left in three-quarter view, one shoulder lower than the other. Every silhouette readable as a black shape by its single horn.
Shape and light: big, medium and small shapes clearly different, large quiet areas of cloth, fine detail only around the head, the flute and the hands. He stands in a very dark green forest: keep him clearly LIGHTER than the background, warm grey-brown wool, pale linen, bone, moss green, cold moonlight from the top-left along the top edges, deep shadow only toward the hem. The brightest point is at the head or the flute. Limited muted palette.
Rich 16-bit pixel art, crisp square pixels, a dark 1-pixel outline.
Gentle, lonely, brave, a little uncanny, dignified. NOT cute, NOT a small child, no chibi proportions, no second horn, no antlers, no visible human face, no smile, no skin, no evil or cruel look, no skulls, no claws, no wings, no armor, no weapon except the book, no crown, no red anywhere, no shiny gold, no green magic flame, no sparkles, no musical notes, no magic circle, no text, no labels, no grid lines, no ground, no shadow on the ground, no pink or magenta tint on the figures.
```

## 獣使いクルト（1 章 12 面のボス・S）：3 案の見比べ（2026-12-26 作り直し。**届いた。A に決定・角は 1 本**。開発者「優しさと覚悟より」。案は `CHAPTER1_REWORK.md` §29）
見る所：①優しい青年だと分かるか（怪物に見えすぎない）　②下の段で「ここは通さない」覚悟が見えるか　③上と下が同じ者に見えるか　④幼い子・2 頭身・かわいい絵になっていないか　⑤顔・肌・足が見えないか　⑥俯瞰か　⑦暗い森の上で沈まない明るさか・赤が無いか
見本：ArtSource/raw/figures/pose/tamer_guide.png, ArtSource/raw/figures/pose/tamer_ref.png
→ `ArtSource/raw/figures/tamer_sheet.png`
```
Pixel art boss character design sheet on a flat magenta (#FF00FF) background: a grid of 3 columns and 2 rows of equal cells, one character per cell, nothing touching or crossing the cell edges, wide magenta gaps between cells.
IMAGE 1 is a sheet of crude 3D block models: it gives only the idea, the parts, the rough size and the CAMERA of each figure. Do NOT copy its stiff poses, plain tubes, plain colors or even detail. IMAGE 2 shows: on the left two finished bosses of the same island (match their painting, pixel size and richness, but do not copy the characters), in the middle the old green leather book he carries, closed (top) and open (bottom), copy its shape and worn colors, on the right the dark moonlit forest where he stands.
CAMERA (most important): high-angle three-quarter view, the camera is above the character and looks down at about 35 degrees, like a top-down action RPG. We see the TOP surface of the head, helmet and shoulders; every round rim is an ellipse whose near edge curves DOWNWARD and covers the opening; the inside or underside of the head, hat, bell or hood is NEVER visible. The body is slightly foreshortened toward the feet. NOT a low angle, NOT eye level, NOT a side view.
Who he is: a slender youth of about seventeen, half human and half demon, a foundling raised by a village. He plays the flute beautifully, loves the forest and every living thing in it, and is the gentle eldest of the village children. Tonight his friends are running away behind him, and he has come back ALONE to hold the road and buy them time. He does not want to fight and he is afraid, but he will not move. The design must say two things at once: KINDNESS and RESOLVE. He is not a monster and not evil.
Shared by all three columns: tall slim adolescent proportions, about six heads tall, narrow shoulders; an old village wool blanket worn as a long hooded cloak, warm grey-brown, carefully mended by many different hands, with one faded blue patch; the hem reaches the ground and hides the legs; arms wrapped in plain linen bandage strips down to the fingers; the face is never seen, only soft deep shadow or a mask; a simple hand-carved flute of pale wood and bone hangs at his chest on a cord; the closed book in one hand.
Each column is ONE character in two states. TOP ROW: before the fight, quiet and gentle, one hand resting on the flute, head slightly bowed. BOTTOM ROW: the SAME character with his demon blood awakened: feet planted, both arms spread wide to bar the way, the cloak opened like a wall to hide what is behind him, the open book in one hand, the head raised, the horn or horns grown long. It must read as someone PROTECTING, not attacking.
Column 1, THE MONSTER OF THE CHILDREN'S GAME.
Top: he wears a big clumsy mask the village children made for him, for the game where he always played the monster: rough bark, two uneven eye holes, a crooked stitched mouth, a mane of leaves, ferns and twigs, two bent twigs for horns.
Bottom: tonight he plays the monster for real. Half of the mask has broken away; behind it only darkness and one calm pale moon-white eye; on that side one long real demon horn curves up beside the little twig horn that is still left.
Column 2, THE HORN WITH THE NEST.
Top: his hood is empty shadow. One single horn has grown on one side like a small living branch, with a little bird's nest in it and one sleeping pale bird; small white wildflowers and leaves are woven around the shoulders; a wild hare leans against the hem.
Bottom: he has let them all go. The birds fly away from him, the petals scatter in the wind, the nest is empty, and the bare branching horn has grown huge and heavy on that one side. He stands alone.
Column 3, THE OLD WOLF.
Top: he shares his blanket with a big old grey wolf that stands close at his side and lays its head on his shoulder; two short horns push up under the hood.
Bottom: he steps in front of the wolf with his arms spread to shield it, the horns grown long; the old wolf refuses to leave, and behind him lifts its head in one long howl.
Pose: all facing left in three-quarter view, a clear flowing line through the body, one shoulder lower than the other. Every silhouette readable as a black shape. The top row is narrow and closed, the bottom row is wide and open.
Shape and light: big, medium and small shapes clearly different, large quiet areas of cloth, fine detail only around the head, the flute and the hands. He stands in a very dark green forest, so keep him clearly LIGHTER than the background: warm grey-brown wool, pale linen, bone, moss green, with cold moonlight from the top-left along the top edges and deep shadow only toward the hem. The brightest point is at the head or the flute. Limited muted palette.
Rich 16-bit pixel art, crisp square pixels, a dark 1-pixel outline.
Gentle, lonely, brave, quietly sorrowful, a little uncanny, dignified. NOT cute, NOT a small child, no chibi proportions, no big round eyes, no visible human face, no smile, no skin, no evil or cruel look, no gore, no skulls, no claws, no wings, no armor, no whip, no staff, no weapon except the book, no crown, no red anywhere, no shiny gold, no green magic flame, no sparkles, no magic circle, no text, no labels, no grid lines, no ground, no shadow on the ground, no pink or magenta tint on the figures.
```

## 門番（1 章 4 面のボス。鐘を被った守護者）の参考イラスト（2026-12-26）
開発者「デザインと方向性はいいが、立ち絵としての強さ・まとまりが弱い。生成したイラストを見て仕上げる」。**ゲームに出すのはコードで描いた姿**で、この絵は形・重心・明暗の手本にする。
- **今の弱い所**：①正面を向いた左右対称の棒立ちで、重心が無い ②鐘・胴・腕の大きさと細かさが同じくらいで、主役の形が無い ③体が同じ太さの筒 ④明るい色（角・ふち・縄・藁）が散らばり、目が顔へ集まらない ⑤槍が体から離れて、1 つの塊に見えない
- **残す物**：村の鐘を被った顔の無い頭・ひびからもれる光・横へ張って先が下がる角・注連縄・藁の体・長い腕と鉄の指・手に持つのは槍 1 本だけ（盾・鎖・ほかの武器は持たせない）・足は見せない
- **届いた絵**（2026-12-26）：俯瞰の 3 枚を手本にする＝`gatekeeper_stand.png`（傾き・裾）・`gatekeeper_stand_b.png`（鐘の見え方・胸の縄）・`gatekeeper_throw.png`（投げる直前）。後の 2 枚は見上げる絵で不採用（「見下ろしてくる」の一文が原因。直した）
- ①が決まってから、②に①を添えて作る（②は槍を引いた形の手本。無くても仕上げられる）

### ①立ち姿（1 体）
見本：ArtSource/raw/figures/pose/gatekeeper_base.png
→ `ArtSource/raw/figures/gatekeeper_stand.png`
```
Pixel art game boss character, ONE single full-body figure centered on a flat magenta (#FF00FF) background, with a wide empty margin on every side. The attached image is a rough draft of the character: keep its idea and its parts, but do NOT copy its stiff symmetrical stance, its proportions or its even detail. Redraw it as a powerful, unforgettable boss key visual.
CAMERA (most important): high-angle three-quarter view, the camera is above the character and looks down at about 35 degrees, like a top-down action RPG. We see the TOP surface of the head, helmet and shoulders; every round rim is an ellipse whose near edge curves DOWNWARD and covers the opening; the inside or underside of the head, hat, bell or hood is NEVER visible. The body is slightly foreshortened toward the feet. NOT a low angle, NOT eye level, NOT a side view.
Who it is: the guardian of a village gate, a tall silent thing that has stood there for twenty years. Its head is an old heavy bronze village bell, worn mouth-down over the head like a helmet down to the shoulders: a rounded dome with a hanging loop on top, thick straight walls, a thick flared lip, dark weathered bronze with a little green patina. It must read as a real cast bell, NOT as a hat, a hood, a bucket or a barrel. There is no face at all: only one jagged crack running up the front of the bell, with cold pale light leaking out of it. Two long bone horns burst out of the sides of the bell, spread wide and droop at the tips, slightly uneven, one tip broken.
Body: a towering mass of dark old straw and frayed rope, bound tightly at the chest with one very thick twisted sacred rope, no legs and no feet visible. Very long thin arms wrapped in cord, ending in long thin black-iron fingers. It holds exactly ONE weapon, a long spear with a broad bone-colored blade and an iron crossbar. The other hand is empty and hangs almost to the ground, fingers spread.
Pose: heavy and menacing, a clear diagonal line of action. The body turns to the left in three-quarter view, the weight sinks onto the spear, one shoulder is much higher than the other, the bell tilts to one side. The spear is planted close to the body and crosses the silhouette, so that spear, arm and body form one connected shape.
Shape design: one huge clear silhouette recognizable as a black shape, like a leaning triangle: large bell and horns, massive uneven shoulders of straw, a pinched waist at the rope, then a wide ragged hem that drags behind on the ground. Big, medium and small shapes clearly different; large quiet dark areas, fine detail only around the bell, the rope and the hands.
Light and color: the glowing crack is the brightest point and the only cold light; the bell and horns are the second brightest; the body falls into deep shadow toward the hem. Strong light from the top-left, a limited palette of dark straw brown, weathered bronze, bone, black iron and rope. No red anywhere.
Rich 16-bit pixel art, crisp square pixels, a dark 1-pixel outline.
Eerie, ancient, solemn, inhuman. NOT cute, no big-head chibi proportions, no visible eyes, no mouth, no human skin, no armor plates, no shield, no chains, no extra weapons, no cartoon shine, no sparkles, no magic circle, no text, no ground, no shadow on the ground, no pink or magenta tint on the character.
```

### ②槍を投げる直前（1 体。①が決まってから。無くてもよい）
見本：ArtSource/raw/figures/gatekeeper_stand.png
→ `ArtSource/raw/figures/gatekeeper_throw.png`
```
Pixel art game boss character, ONE single full-body figure centered on a flat magenta (#FF00FF) background, with a wide empty margin on every side. The attached image is the character. Draw EXACTLY this same character: the same bell head, horns, crack, rope, straw body, arms, spear, colors, pixel size, outline and body height. Do not redesign, add or remove anything.
CAMERA (most important): high-angle three-quarter view, the camera is above the character and looks down at about 35 degrees, like a top-down action RPG. We see the TOP surface of the head, helmet and shoulders; every round rim is an ellipse whose near edge curves DOWNWARD and covers the opening; the inside or underside of the head, hat, bell or hood is NEVER visible. The body is slightly foreshortened toward the feet. NOT a low angle, NOT eye level, NOT a side view.
Only the pose changes: the instant before it throws the spear at someone below, to the lower left. The whole body twists and leans back like a drawn bow, the spear arm is pulled far back and high behind the bell, the spear points down to the lower left, the long empty hand reaches forward toward the target with spread iron fingers, the straw hem swings the other way. The crack in the bell has opened wide and blazes with cold pale light.
One clear diagonal line of action and one readable silhouette. Facing left. Crisp square pixels, strong light from the top-left. No motion blur, no speed lines, no magic circle, no red, no text, no ground, no shadow on the ground, no pink or magenta tint on the character.
```

## 村長ガレスと妻ルチア（1 章 8 面のボス 2 人）：3 組の見比べ（2026-12-26。案は `CHAPTER1_REWORK.md` §28）
上の段＝ガレス、下の段＝ルチア。**縦の列が 1 組**。気に入った組を 1 つ選ぶ（別の列どうしを組み合わせてもよい）。選んだ後に、その 2 人だけの大きな立ち姿のプロンプトを作る。ゲームに出すのはコードで描いた姿で、絵は形・重心・明暗の手本にする。下絵＝`Tools/scenery/c1_8_figures.py`

### 決まった 2 人の仕上げ：立ち姿と技の姿（2×2。2026-12-26 開発者「上着と蛾が個人的にはお気に入り」）
左の列＝村長、右の列＝ルチア。上の段＝ふだん、下の段＝技（村長＝号令・ルチア＝祈りの灯）。技の姿は、袖の持ち上がり方と翅の開き方を、コードで描く時の手本にする。
見る所：①4 体が、見本の 2 人と同じ人に見えるか　②空の袖が、筒や丸太でなく**布**に見えるか　③村長が剣の**柄**を握っているか　④2 人に同じ傷み（虫食いの穴・同じ布の継ぎ）があり、夫婦に見えるか　⑤ルチアの技で、翅が大きく開いて画面をふさぐ迫力があるか　⑥俯瞰か・赤が無いか
見本：ArtSource/raw/figures/pose/chief_pair_base.png, ArtSource/raw/figures/pose/chief_pair_ref.png
→ `ArtSource/raw/figures/chief_pair_final.png`
```
Pixel art boss character sheet on a flat magenta (#FF00FF) background, horizontal image: a grid of 2 columns and 2 rows of equal wide cells, one full-body figure per cell, nothing touching or crossing the cell edges, wide magenta gaps between figures.
IMAGE 1 shows the two chosen characters: left, the COAT GIANT; right, the MOTH WIDOW. Draw exactly these two characters, with the same heads, materials, colors and mood, and apply only the changes written below. IMAGE 2 is for style only: a finished boss of the same village, the wooden sword, and the blue-violet evening village where they stand. Do not draw anything else from image 2.
CAMERA (most important): high-angle three-quarter view, the camera is above the character and looks down at about 35 degrees, like a top-down action RPG. We see the TOP surface of the head, helmet and shoulders; every round rim is an ellipse whose near edge curves DOWNWARD and covers the opening; the inside or underside of the head, hat, bell or hood is NEVER visible. The body is slightly foreshortened toward the feet. NOT a low angle, NOT eye level, NOT a side view.
They are a married couple, the last guardians of a small village. He is broad and heavy, she is tall and narrow at rest. They must look like they belong together: the SAME moth holes eaten into his coats and her wings, and a few patches of his brown and faded indigo coat cloth sewn into her pale wings with coarse thread.
Left column, THE COAT GIANT. Keep: the round weathered stone slab as a head with shallow worn grooves and one broken corner, the huge pile of old work coats, the long dry wooden arms. Change: make the stone older and more worn, the grooves shallow, uneven and half erased, so that it never looks like a gear or a flower. The empty sleeves must be soft, limp, flattened CLOTH with folds, seams and frayed cuffs, hanging down by their weight, NOT stiff tubes, NOT pipes, NOT logs. Fewer and bigger coat shapes: one large dark coat over the shoulders, the others half hidden below it, trailing behind on the ground. He carries exactly one weapon, the worn wooden sword, held by its HANDLE, below the round pommel and above the crossguard.
Right column, THE MOTH WIDOW. Keep: the pale hood-like head with only a black hollow, the ragged feathery antennae, the dusty torn wings folded like a widow's veil, the eye marks. Change: taller and slimmer than in image 1, with a longer trailing hem behind. No heart-shaped stone on the chest: only a ragged narrow opening in the grey fur with a small candle flame burning deep inside. The rings of the eye marks are dull grey-brown, not golden, uneven like stains.
Top row, AT REST. Left: stooped, the weight sunk onto the sword planted in front of him, one shoulder higher, the free hand hanging almost to the ground. Right: bowed in one long quiet curve, wings closed, antennae lowered, the flame small.
Bottom row, THE MOMENT OF THEIR POWER. Left: he has risen to his full height and lifts the sword straight up with one long arm; ALL the empty sleeves rise around him at once, reaching upward and outward like a silent crowd raising its arms; a faint candle-colored light glows inside the grooves of the stone. Right: she opens both wings wide to the sides, filling the cell like a huge torn sail, the undersides darker, both eye marks fully visible, antennae raised, and the flame in her chest burns tall and lights the inner fur and the wing roots from within.
Shape and light: one huge clear silhouette for each, readable as a black shape. Big, medium and small shapes clearly different, large quiet dark areas, fine detail only around the head, the hands and the flame. The body falls into deep shadow toward the hem. Strong light from the top-left. Limited muted palette: warm browns, faded indigo, grey stone, ivory and dust grey. Warm light only from the flame and the grooves, a dim candle color.
All four face left in three-quarter view. Rich 16-bit pixel art, crisp square pixels of one single size, a dark 1-pixel outline.
Eerie, ancient, sorrowful, dignified, inhuman. NOT cute, no big-head chibi proportions, no visible eyes, no mouth, no human skin, no legs, no feet, no crown, no armor, no shield, no extra weapons, nothing in her possession, no wings of an angel or a butterfly, no red anywhere, no shiny gold, no sparkles, no magic circle, no floating particles, no text, no labels, no grid lines, no ground, no shadow on the ground, no pink or magenta tint on the figures.
```

### 3 組のデザイン見本（3×2。届いた。A の村長と C のルチアに決定）
見る所：①黒く塗りつぶしても 6 体が見分けられるか　②並べて夫婦（1 組）に見えるか　③かわいくなく、不気味か　④俯瞰か（頭と肩の上の面が見えるか）　⑤ガレスが持つのは木剣 1 本だけ、ルチアの手は空か　⑥赤が無いか
見本：ArtSource/raw/figures/pose/chief_pair_guide.png, ArtSource/raw/figures/pose/chief_pair_ref.png
→ `ArtSource/raw/figures/chief_pair_sheet.png`
```
Pixel art boss character design sheet on a flat magenta (#FF00FF) background: a grid of 3 columns and 2 rows of equal cells, one full-body figure per cell, nothing touching or crossing the cell edges, wide magenta gaps between figures.
IMAGE 1 is a sheet of crude 3D block models: it gives only the idea, the parts, the rough size and the CAMERA of each figure. Do NOT copy its stiff symmetrical poses, plain tubes or even detail. IMAGE 2 shows: on the left a finished boss of the same village (match its painting, pixel size, richness and eerie mood, but do not copy the character), in the middle the wooden sword that every top-row figure carries (copy its shape and worn brown wood, sized to the figure), on the right the blue-violet evening village where they stand.
CAMERA (most important): high-angle three-quarter view, the camera is above the characters and looks down at about 35 degrees, like a top-down action RPG. We see the TOP surface of the head, helmet and shoulders; every round rim is an ellipse whose near edge curves DOWNWARD and covers the opening; the inside or underside of the head, hat, bell or hood is NEVER visible. Each body is slightly foreshortened toward the feet. NOT a low angle, NOT eye level, NOT a side view.
Who they are: a married couple, the two last guardians of a small village. He is a broad heavy mass who stands in front with the sword. She is a tall narrow vertical shape who stands behind him with the light. Each column is ONE couple: the two figures in a column share a material and an idea and clearly belong together. They look like ancient silent things, not like people: no human face, no skin, no legs, no feet.
Column 1, THE COATS AND THE WAX.
Top: a huge stooped giant buried under dozens of old work coats of all the men of the village, layered one over another, rough wool and linen, dull brown, ochre-grey, faded indigo and moss, trailing behind on the ground. Many EMPTY sleeves hang from it all around, with black holes for cuffs. Its head is a thick round slab of weathered grey stone with a few shallow worn grooves spreading from the center like a forgotten sun, one third of the slab broken away, leaning to one side. No eyes. Two long thin arms of dark dry wood come out of the coats and hold the sword.
Bottom: a very tall thin praying figure made of melted candle wax: a long veil of ivory wax that has dripped and hardened in hundreds of runs, pooling and dragging far behind on the ground. Inside the hood there is NO face, only a deep black hollow with one small candle flame floating in it. Long thin wax arms, the hands pressed together in prayer and melted into each other. On its back hang five small dark iron lanterns, all burnt out and empty.
Column 2, THE HOUSE AND THE CHAPEL.
Top: a hunched giant built from the frame of an old house: thick crooked oak beams for bones, a heavy mantle of broken wooden roof shingles narrowing at the shoulders, a cracked stone lintel lying across the shoulders in place of a head, with one dark round hole. Long beam arms, black iron nails for fingers.
Bottom: a tall figure in long stone-grey and dull linen altar cloth. Its head is the round wooden-spoked window of a chapel in a thick stone ring, warm dim light behind dirty glass. Empty hands folded.
Column 3, THE ROOT AND THE MOTH.
Top: a swordsman of tangled ancient black-brown roots, a narrow waist, roots spreading and dragging over the ground instead of legs; the head is a split log end with cracked growth rings, jagged splinters standing out around it like broken rays; one root arm grows into the sword handle.
Bottom: a giant pale moth standing upright, its long dusty worn wings folded down to the ground like a widow's veil, two dark eye-shaped marks on the wings, ragged feathery antennae, a face that is only a black hollow, and a small warm light deep inside the chest. No hands.
Pose: at rest but menacing, all turned to the left in three-quarter view. The top figures lean their weight onto the sword, one shoulder higher than the other, a clear diagonal. The bottom figures are bowed in one long quiet curve. Every silhouette readable as a black shape.
Shape and light: big, medium and small shapes clearly different, large quiet dark areas, fine detail only around the head and hands. The one brightest point of each figure is at the head or chest; the body falls into deep shadow toward the hem. Warm light only from the small flames, dim candle color. Strong light from the top-left. Limited muted palette, warm browns and ivory that stand out from blue-violet stone.
Rich 16-bit pixel art, crisp square pixels, a dark 1-pixel outline.
Eerie, ancient, sorrowful, dignified, inhuman. NOT cute, no big-head chibi proportions, no smile, no visible eyes, no human skin, no crown, no armor, no shield, no staff, no book, no wings of an angel, no religious cross, no extra weapons, nothing held in the bottom figures' hands, no red anywhere, no shiny gold, no sparkles, no magic circle, no text, no labels, no grid lines, no ground, no shadow on the ground, no pink or magenta tint on the figures.
```

## 弓長イスカ：生成した絵を動かす版の素材（2026-12-25。コードで描く版と見比べる）
3 案の絵（`ArtSource/raw/figures/heron_boss_sheet.png`）が届いた。同じ衣装・同じ動きで「絵を動かす版」と「コードで描く版」を作り、GIF で見比べる。

- **部品に分けず、姿勢ごとに 1 枚の絵を作って差し替える**：長い外套が体を覆うので、腕や脚に分けると切れ目が出る。動きは「決めの形を並べて間を埋めない」と決めたので、姿勢の差し替えと合う
- **作る順番**：①基準 → ②弓を引く → ③歩く。ここまでで一度見比べる。④は絵の版を使うと決めた時だけ
- ②〜④には、①で出来た絵を見本に添える。衣装の説明は書いていないので、①を別の案に変えても文はそのまま使える
- 矢・弓の節の光・波紋・霧・足元の影は絵に入れない（どちらの版もコードで付けて、体だけを比べる）
- ①の衣装は**案**：A の羽根の外套に、B の境の杭（5 本）と白い結び布を合わせた形。A・B・C のどれかをそのまま使うなら、①は作らず、その案の上の段を切り出して基準にする

見る所：②③の 6 コマが、同じ人・同じ大きさ・同じ衣装に見えるか（杭の数・金茶の布・葉の留め具の位置）。ずれたコマだけ作り直せばよい

### ①基準（ふだんの姿 1 体）
見本：ArtSource/raw/figures/pose/heron_boss_options.png
→ `ArtSource/raw/figures/heron_boss_base.png`
```
Pixel art game boss character, ONE single full-body figure centered on a flat magenta (#FF00FF) background, with a wide empty margin on every side. The attached image is a design sheet of three costumes (left, middle, right) for the same elven watch captain, who looks like a giant grey heron at first glance. Match its pixel size, outline, colors, camera angle and level of detail exactly.
Combine two of the costumes into one final design. From the LEFT costume take everything as it is: the pale birch-bark mask-hood with the long narrow pointed visor, the black cords behind the head, the face lost in shadow, the high wrapped collar, the green leaf-shaped clasp, the huge cloak of overlapping feathers (white at the shoulders, slate blue-grey, almost black at the hem) over dark reeds, trailing behind on the ground. From the MIDDLE costume take only the old weathered pointed wooden border stakes and the torn off-white knotted cloth strips: exactly FIVE stakes strapped upright on the back in a fan, the center one tallest and rising above the head, a few long strips tied to the stakes and shoulders and hanging down over the feathers. The feathers must stay clearly visible; the strips must not cover them.
Exactly ONE golden-brown cloth strip, hanging straight down from the leaf clasp, among the off-white ones. The great bow, one dry naturally curved white branch taller than the wearer, is strapped upright on the back beside the stakes, unstrung-looking and quiet, like one more pale stake.
Pose: standing perfectly still, wrapped up and closed, like a heron in shallow water. No arms, no hands and no legs visible, only a glimpse of one bark-wrapped foot at the hem. Facing left and slightly toward the viewer, three-quarter view seen from a little above.
A huge simple silhouette recognizable as a black shape; the brightest area is the head and chest, the hem is dark and heavy. Strong light from the top-left, deep shadows, muted natural colors, crisp square pixels, a dark 1-pixel outline.
Solemn, patient, menacing, sorrowful. NOT cute, no big head, no chibi, no cartoon shine, no sparkles, no glowing lights, no gold, no gems, no text, no ground, no water, no shadow on the ground, no pink or magenta tint on the character.
```

### ②弓を引いて放つ（6 コマ）
見本：ArtSource/raw/figures/heron_boss_base.png
→ `ArtSource/raw/figures/heron_boss_shoot.png`
```
Pixel art game animation sprite sheet on a flat magenta (#FF00FF) background: a grid of 3 columns and 2 rows of equal cells, read left to right, then top to bottom. One full-body figure per cell, nothing touching or crossing the cell edges, wide magenta gaps between figures.
The attached image is the character. Draw EXACTLY this same character in all six cells: the same costume, the same number of stakes, the same cloth strips, the same colors, the same pixel size and outline, the same head size and the same body height. Do not redesign, add or remove anything. Same camera in every cell: facing left and slightly toward the viewer, three-quarter view seen from a little above. The standing foot stays at the same place in every cell, on the same baseline.
The six key poses of one bow shot, aiming down to the left:
1. At rest, exactly the pose of the attached image.
2. The body sinks slightly and leans forward; the cloak begins to part in front; the great bow has been brought from the back to the front, held low and tilted, still half hidden by the cloak.
3. The bow is raised and points down to the left, an arrow on the string, the string only half pulled; the cloak lifts with both arms like wings beginning to open.
4. Full draw, the most powerful pose: the string pulled back to the cheek, the bow deeply bent, the body leaning back a little; the cloak hangs from both arms and is spread like enormous wings filling the cell.
5. The instant after release: the arrow is gone, the bow is straight again, the string hand is open behind the head, the cloak and cloth strips are blown backward.
6. Follow-through: the bow is lowered, the arms sink, the heavy cloak falls closed again a moment later than the body.
The arms stay under the cloak in every cell; only the fingers may be seen. No bare arms, no trousers, no legs; only a glimpse of a bark-wrapped foot at the hem. The bow is no longer on the back once it is in the hands.
Crisp square pixels, a dark 1-pixel outline, strong light from the top-left. No motion blur, no speed lines, no glowing lights, no magic effects, no text, no numbers, no labels, no grid lines, no ground, no water, no shadow on the ground, no pink or magenta tint on the character.
```

### ③歩く（6 コマ）
見本：ArtSource/raw/figures/heron_boss_base.png
→ `ArtSource/raw/figures/heron_boss_walk.png`
```
Pixel art game animation sprite sheet on a flat magenta (#FF00FF) background: a grid of 3 columns and 2 rows of equal cells, read left to right, then top to bottom. One full-body figure per cell, nothing touching or crossing the cell edges, wide magenta gaps between figures.
The attached image is the character. Draw EXACTLY this same character in all six cells: the same costume, the same number of stakes, the same cloth strips, the same colors, the same pixel size and outline, the same head size and the same body height. Do not redesign, add or remove anything. Same camera in every cell: facing left and slightly toward the viewer, three-quarter view seen from a little above. The body is centered at the same place in every cell and all feet share one baseline; the character walks in place.
One slow, looping walk to the left, like a heron wading: long, careful, silent steps, the head held almost level. The cloak stays closed and hides the body; the bow stays on the back.
1. The near foot has just been placed forward, a glimpse of the bark-wrapped foot under the front of the hem; the train is stretched out behind.
2. The weight moves onto the near foot; the body is at its lowest; the hem spreads on the ground.
3. The body rises; the far foot passes under the cloak; the front of the hem lifts a little.
4. The far foot has just been placed forward, slightly higher in the picture than the near foot; the train is stretched out behind.
5. The weight moves onto the far foot; the body is at its lowest; the hem spreads on the ground.
6. The body rises; the near foot passes under the cloak; the front of the hem lifts a little.
The movement is mostly in the hem, the train and the swinging cloth strips. No legs, no trousers, no arms, no hands visible.
Crisp square pixels, a dark 1-pixel outline, strong light from the top-left. No motion blur, no text, no numbers, no labels, no grid lines, no ground, no water, no shadow on the ground, no pink or magenta tint on the character.
```

### ④跳ぶ・矢雨・倒れる（6 コマ。絵の版を使うと決めた時だけ）
見本：ArtSource/raw/figures/heron_boss_base.png
→ `ArtSource/raw/figures/heron_boss_acts.png`
```
Pixel art game animation sprite sheet on a flat magenta (#FF00FF) background: a grid of 3 columns and 2 rows of equal cells, read left to right, then top to bottom. One full-body figure per cell, nothing touching or crossing the cell edges, wide magenta gaps between figures.
The attached image is the character. Draw EXACTLY this same character in all six cells: the same costume, the same number of stakes, the same cloth strips, the same colors, the same pixel size and outline, and the same head size. Do not redesign, add or remove anything. Same camera in every cell: facing left and slightly toward the viewer, three-quarter view seen from a little above.
Six separate key poses:
1. Crouching deep before a leap, the cloak gathered and pressed low to the ground.
2. In the middle of a sideways leap, the cloak spread wide like wings, the hem lifted off the ground, the bow held close to the body.
3. Landed on one knee under the cloak, the bow in front, already aiming down to the left with a half-pulled string.
4. Standing tall and leaning back, the bow raised and pointed almost straight up at the sky at full draw, the cloak hanging open from both arms.
5. Badly wounded, sunk to both knees, the head hanging, one hand pressed to the chest, the bow lying across the lap.
6. Kneeling and completely still, bowed forward, the cloak collapsed around the body like a heap of reeds and feathers, the bow fallen on the ground in front.
The human body stays hidden under the clothes in every cell; only fingers and a glimpse of a bark-wrapped foot may be seen. The clothes never come off.
Crisp square pixels, a dark 1-pixel outline, strong light from the top-left. No motion blur, no glowing lights, no magic effects, no blood, no text, no numbers, no labels, no grid lines, no ground, no water, no shadow on the ground, no pink or magenta tint on the character.
```

## 弓長イスカの作り直し：3 案の見比べ（2026-12-25。開発者「ボスらしさが少ない」）
上の段＝ふだんの姿、下の段＝弓を引く姿。3 案とも鷺に見え、脚は長い裾で隠す。気に入った案を 1 つ選ぶ（混ぜてもよい）。選んだ後に、その案だけの基準の絵を作る。

| 案 | 大きな形 | ボスらしさ | 物語とのつながり |
|---|---|---|---|
| A 翼の長 | 引きずるほど長い外套。引くと画面をふさぐ大きな翼 | 大きさ・広がり | 拾った羽根を何十年もつないだ、川で一番長い務めの印 |
| B 境の番人 | 背に古い境の杭が扇のように並び、白い結び布が無数に垂れる | 重さ・不気味さ | 結び目の数だけ旅人を追い返した。1 本だけ金茶の布 |
| C 届かぬ星 | 背より高い白い弓が、体の後ろで大きな弧になる。羽根の冠 | 気高さ・光 | 弓の節の光が、二つ名の「届かぬ星」 |

見る所：影の形だけでボスだと分かるか／部下と同じ村の装いに見えるか／人の脚や腕が目立たないか

見本：ArtSource/raw/figures/pose/elf_village_style.png
→ `ArtSource/raw/figures/heron_boss_sheet.png`
```
Pixel art boss character design sheet on a flat magenta (#FF00FF) background: a grid of 3 columns and 2 rows of equal square cells, one full-body figure per cell, nothing touching or crossing the cell edges. Rich, densely detailed 16-bit pixel art with large clearly visible square pixels, a dark 1-pixel outline, strong light from the top-left, deep shadows, muted natural colors.
The attached image shows young watch members of the same village. Match its pixel size, outline, camera angle and home-made materials (reed, straw, bark, undyed cloth, moss). Do not copy its characters.
Draw three different designs for their captain, the boss of a misty river ford: an old, silent, dignified elven archer who looks like a giant grey heron at first glance. The boss must look far more imposing than the young watch members: very tall, a huge simple silhouette recognizable as a black shape, many layered details, a clear bright focal point at the head and chest, and dark heavy lower parts.
Common to all three: a real person in clothes, but the human body must be almost invisible; a long S-curved neck shape made by a high wrapped collar; a small pale birch-bark mask-hood with a long narrow pointed visor (reads as a heron's beak) and long black cords behind (read as a crest); the face completely hidden in shadow; layered robes and reeds reaching the ground, so no trousers and no legs are visible, only a glimpse of a bark-wrapped foot; one green leaf-shaped clasp on the chest; one single golden-brown cloth strip among off-white ones; a bow taller than the wearer, one dry naturally curved white branch with small knots along it. No feathers growing from the body, no bird feet, no real beak. All face left and slightly toward the viewer, three-quarter view seen from a little above.
Column 1, THE GREAT WINGS: an enormous cloak of woven dark reeds covered in overlapping rows of found feathers, white at the shoulders, slate blue-grey, then almost black at the hem, trailing far behind on the ground like a train.
Column 2, THE BORDER KEEPER: a fan of old weathered wooden border stakes strapped upright on the back, rising above the head, with hundreds of knotted off-white cloth strips hanging from the stakes and shoulders like ragged plumage; heavy, ancient, unsettling.
Column 3, THE UNREACHABLE STAR: the great white bow carried upright behind the body as one huge pale arc framing the head; a tall fan-shaped crown of white heron plumes; a narrow dark blue-grey robe with a pale chest of hanging reed plumes; tiny pale blue-green lights in the knots of the bow, like a constellation.
Top row: each one at rest, perfectly still, wrapped up and closed, a great heron standing in shallow water. Bottom row: the same three, same clothes, drawing the great bow and aiming down to the left; the cloak hangs over both arms and opens like vast wings filling the cell; only the fingers are visible; the knots of the bow glow pale blue-green.
Solemn, patient, menacing, sorrowful. NOT cute, no big head, no chibi, no cartoon shine, no sparkles, no armor, no gold, no gems, no text, no labels, no grid lines, no ground, no water, no shadow on the ground.
```

## エルフの部下 3 体：斥候・槍衛士・見習い術士（2026-12-25。衣装は案）
上の段＝ふだんの姿（生き物や草に見える）、下の段＝武器を使う姿（人だと分かるが、着た物は外さない）。

| 敵 | 初めに見える形 | そう見える所（人としての理由） | 武器 |
|---|---|---|---|
| 斥候 | 中腰で走るイタチ | 後ろへ長く垂れた頭巾の先＝尾（濡れた髪をまとめる袋）・口元の白い布＝白いのど（息を隠す）・細い茶の上着 | 梢の短弓 |
| 槍衛士 | 立っている葦の束 | 背負って肩から立てた葦＝葦むら（岸に隠れて待つ）・背の高い襟・足元まで垂れた葦 | 粗末な槍（束の 1 本に見える） |
| 見習い術士 | キノコ | 広い樹皮の笠＝かさ（雨と日よけ）・足まで隠れる白っぽい衣＝柄（師のお下がりで大きすぎる） | 宿木の杖 |

見る所：3 体が影の形だけで見分けられるか／同じ村の装いに見えるか／顔が影に隠れているか。1 体だけ気に入らない時は、その体だけ作り直せばよい

見本：ArtSource/raw/figures/pose/elf_outer_ring.png
→ `ArtSource/raw/figures/elf_outer_ring_sheet.png`
```
Pixel art character design sheet on a flat magenta (#FF00FF) background: a grid of 3 columns and 2 rows of equal square cells, one full-body figure per cell, nothing touching or crossing the cell edges. Rich, densely detailed 16-bit pixel art with large clearly visible square pixels, a dark 1-pixel outline, strong light from the top-left, deep shadows, muted natural colors.
The attached image shows two people of the same village (a tall captain in a reed cloak, and a young watchman in a straw coat, crouching and shooting) and, on the right, the three weapons to use: a crooked white-branch bow with moss and small leaves, a crude wooden spear with a rag tied near the head, and a gnarled staff with mistletoe growing around its head. Match the pixel size, outline, camera angle and home-made clothing of those people. Copy the weapon designs, sized naturally for the person holding them.
Three different elves who guard a river ford. Each looks like an animal or a plant at first glance, but is a real person in handmade clothes of reed, straw, bark and undyed cloth: no animal ears, no fur growing from the body, no animal feet, no real tail. Every one wears one off-white knotted cloth strip, the mark of the watch. Every face is hidden in shadow. All face left and slightly toward the viewer, three-quarter view seen from a little above. The three silhouettes must be clearly different: low and long, tall and narrow, wide on top.
Column 1, the SCOUT, reads as a weasel: slim, bent low while running on two legs; a narrow warm-brown jacket; a close hood whose long thin end trails far behind (reads as a tail); the off-white strip wrapped over the mouth and throat; bark-wrapped forearms and shins; soft shoes. Weapon: the crooked white-branch bow.
Column 2, the SPEAR GUARD, reads as a clump of river reeds: sturdy, standing straight and still; tall bundles of grey-green reeds tied upright on the back and shoulders, rising above the head with a few brown cattail heads; a high reed collar hiding the face; long reeds hanging to the shins; the off-white strip tied around the bundle at the chest. Weapon: the crude spear, hidden upright among the reeds like one more stem.
Column 3, the APPRENTICE MAGE, reads as a mushroom: short and slight; a very wide shallow hat of layered brown bark with a little moss on top; a pale plain robe far too large, hiding hands and feet, damp and dark at the hem; one leaf-shaped green clasp too big for the wearer; the off-white strip hanging from the hat as a chin tie. Weapon: the mistletoe staff.
Top row: each one at rest, almost mistaken for the animal or plant, the weapon hardly noticeable. Column 1 runs low, column 2 stands motionless, column 3 stands with the hat tilted down.
Bottom row: the same three, same clothes, in the moment of attack. Column 1 stops, half stands and draws the bow, aiming down and to the left; column 2 steps forward as the reeds part and thrusts the spear down and to the left; column 3 lifts the hat a little and raises the staff, a faint smoky green-white glow under the brim.
Quiet, wary, solemn. NOT cute, no big heads, no chibi, no cartoon shine, no sparkles, no text, no labels, no grid lines, no ground, no shadow on the ground.
```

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
