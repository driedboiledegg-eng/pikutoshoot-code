# スキルの絵の生成プロンプト（章ごとに 1 枚でまとめて作る）

決まりは `docs/SKILL_ICON_PLAN.md`。**1 枚に 1 章分をまとめて生成する**（1 個ずつ作ると、また作風がばらける）。
俯瞰の文は入れない（ボタンの印なので。立ち姿・置き物とは別）。
下絵と手本＝`Tools/skill_icons/guides_scene.py`、形の点の並び＝`Tools/skill_icons/shapes.py`。
並び：化かし・幻猪の突進・脱兎・黒羽の群れ／星降り・群猟・荒熊の怒り・号令／祈りの灯・半魔の目覚め・獣使いの笛・（空き）
没：木彫りの札・月夜の影絵／顔や物だけの印（狐の顔・熊の手形・灯籠など。効果が分からない）

## 1 章のスキルの絵 技が起きている瞬間（4×3）
見る所：①絵だけで「何が起きる技か」が分かるか　②化かし・突進・脱兎・群猟が、手本の構図のままか　③親指の大きさに縮めても読めるか　④11 個の描き込み・縁の線・光の向きがそろっているか　⑤丸い台・枠・背景が付いていないか　⑥半魔の角が 1 本だけか
見本：ArtSource/raw/ch1/pose/skill_icons_d_guide.png, ArtSource/raw/ch1/pose/skill_icons_d_ref.png
→ `ArtSource/raw/ch1/skill_icons_d.png`
```
Pixel art skill icon sheet for a dark fantasy mobile game, horizontal image on a flat magenta (#FF00FF) background: a grid of 4 columns and 3 rows of equal cells, 11 colorful illustrations, one per cell, the last cell (bottom right) stays empty magenta. Every illustration has the same visual size and is centered in its cell, with wide magenta gaps between them.
THE IDEA: each icon is a small ACTION SCENE of the skill at the moment it happens. A player who steals this skill from an enemy must understand from the picture alone what it does and imagine using it. Never a still emblem, a portrait or an object alone.
IMAGE 2 shows the four icons the developer likes best: fox, boar, hare, wolf. They are the quality target for ALL 11: a living subject in motion, rich painted pixel shading, vivid colors, and an effect that explains the skill.
IMAGE 1 is the layout. Cells 1, 2, 3 and 6 already contain these four liked icons: keep their composition, pose, direction and colors, and only repaint them cleanly in the shared style. The other seven cells are rough color sketches made of flat polygons: keep the idea, the composition, the direction and the main colors, but redraw everything as beautiful, natural, dynamic illustrations at the level of the four liked icons.
ONE FAMILY: all 11 look painted by the same artist on the same day. Same dark brown-black outline of the same thickness, same light from the top-left, same amount of detail, same pixel size.
READABLE at thumb size on a phone: one main subject with a big clear silhouette, the effect in a few big shapes around it that show the direction of the action. A little dust or wind is fine when it shows movement, but keep it in a few connected shapes, no loose single pixels.
Row 1, left to right:
1. FOX TRICK (makes decoys that lure the enemies): a sly orange fox stepping forward, two pale ghost copies of it behind on the left and the right, white mist curling at their feet.
2. PHANTOM BOAR (a spirit boar runs in a straight line and knocks everything away): a big boar made of glowing ice-blue light charging to the right with its head low, its mane and body streaming back in long streaks, dust bursting at its hooves. The whole boar fits inside the cell.
3. RUNNING HARE (slips away from an attack): a cream hare leaping to the right at full stretch, leaving a green afterimage and a curved ribbon of wind behind it.
4. BLACK FEATHERS (a flock of shadow crows dives at the enemies): three dark violet crows diving steeply from the upper left to the lower right, beaks and claws first, wings half folded, one big in front and two smaller behind it, each with a long violet trail. Bright violet rims so that they are visible on a dark background.
Row 2, left to right:
5. FALLING STARS (many small stars rain down, then a big one crashes): one huge golden star crashing down to the lower left with a broad blue-violet tail, a bright burst of light where it hits the ground, three or four small stars with short tails falling around it.
6. PACK HUNT (calls the pack to hunt the same prey): the grey wolf howling upward with its head thrown back, curved waves of pale blue sound around it.
7. BEAR RAGE (gets angry and becomes stronger the more it is hit): a massive brown bear rearing up and roaring straight at us, mouth wide open, long fangs, fur standing on end, both claws raised, surrounded by a tall burning orange aura that rises upward. It is powering itself up, not striking.
8. RALLY (a battle call that makes all weapons faster and stronger): a sword, an axe and a spear raised high together, blades shining, in front of a blazing golden sun, with a few strong streaks of light rushing upward along the weapons.
Row 3, left to right:
9. PRAYER LIGHT (heals little by little when life is low): two cupped hands in white priest sleeves holding a warm golden flame shaped like a heart, a thin dome of soft golden light protecting it.
10. HALF-DEMON AWAKENING (demon blood wakes up at the edge of death): a boy with messy brown hair, seen from the front, his face split by a glowing crack. His left half as we see it is still human and calm with the eye closed, pale gold fragments of a broken seal flying off. The other half has turned dark purple with one glowing violet eye, wild violet flames bursting up from it, and one single curved horn on that side only. Exactly ONE horn. Head and shoulders with a dark cloak.
11. BEAST CALLER'S HORN (calls a wolf and a boar to fight on your side): an ivory hunting horn with leather bands in the lower left, a big swirl of leaf-green sound flowing out of it, and a grey wolf and a brown boar leaping out of the swirl toward the right.
Crisp square pixels of one single size, as if each illustration were about 74 pixels wide. Hard clean edges against the magenta.
NOT cute, not a toy, not a 3D render, no smooth gradients, no blur, no flat vector look, no wooden board, no round medallion, no plate, no frame, no background scenery, no magic circles, no letters, no runes, no text, no numbers, no blood. All violet and purple is bluish, never pink or magenta, and no pink tint on the edges.
```
