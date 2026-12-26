# ボスの専用イラスト（敵の詳細の奥に出す 1 枚。2026-12-25）

ボスを押した時の詳細（`EnemyTapDetail`）は、奥に専用のイラスト、手前に戦闘のドットの姿を重ねる（開発者の決定）。

- **置き場所**：`Assets/Resources/BossArt/<敵の名前>.png`（例：`浅瀬の弓長.png`）。置くだけで出る。無い敵は、ドットの姿だけを大きく出す
- **大きさ**：縦長 1024×1536。背景はマゼンタ 1 色で作り、`python3 Tools/cut_boss_art.py <元の絵> <敵の名前>` で背景を抜いて置く
- **画面での見え方**：
  - 顔・武器など見せたい所は、絵の上から 6 割までに入れる。下の 3 割は暗さに溶け、名前と HP の線が重なる
  - 左下にはドットの姿が立つ。大事な物を置かない
  - 絵は画面の左側に、幅 8 割くらいまでで出る（右は戦いが見える）。左利きの設定では右側。体と顔は左を向く（中の絵のとおりに出る。裏返さない）
- **作風**：手前のドットの姿と混ざらないように、ドット絵ではなく、筆の跡のある厚塗りのイラスト。衣装・色・持ち物はコードの姿と同じ（`docs/WORLD_DECISIONS.md`）
- 人の素顔・外套を脱いだ姿は描かない
- 今の `浅瀬の弓長.png` は**仮**（衣装を決めた時の絵 `heron_boss_base` を切り抜いた物）。下の絵ができたら同じ名前で差し替える

## 浅瀬の弓長
見本：ArtSource/raw/figures/heron_boss_base.png
→ `ArtSource/raw/bossart/heron_captain.png`
```
Character illustration for a dark fantasy game, ONE single character on a flat magenta (#FF00FF) background, tall vertical composition (2:3). The attached image is the final costume design: keep every item of clothing, its shape, its colors and its place exactly the same. Do NOT copy its pixel style: paint it as a refined digital painting with visible confident brush strokes, rich texture and soft edges in the shadows.
The character is an elven watch captain who guards a shallow river crossing and looks like a giant grey heron at first glance: a pale birch-bark mask-hood with a long narrow pointed visor and black cords behind the head, the face completely lost in shadow; a high wrapped collar; one green leaf-shaped clasp; a huge cloak of overlapping feathers, white at the shoulders, slate blue-grey, almost black at the hem; five old weathered pointed stakes bound to the back with off-white knotted cloth; exactly one golden-brown cloth strip hanging from the clasp; a great bow made from one dry white branch.
Pose: a powerful calm moment just before the shot. The body faces left, seen from slightly below, so the figure towers over the viewer. The cloak spreads to the right like a half-opened wing. The bow is held upright in front, one bark-wrapped hand on the grip, the visor lowered as if looking down at someone standing in the water. No bare skin, no visible face, no legs.
Composition: the head, the hand and the bow are all in the upper 60 percent of the picture; the head is a little right of center. The lower third is only the dark heavy cloak, simple and almost black, with nothing important in it, fading into shadow. Leave a thin empty magenta margin at the top and both sides; the cloak may run off the bottom edge.
Light: one cold pale light from the top-left like morning mist over water, a thin rim light along the feathers and the stakes, deep teal shadows, muted natural colors. The brightest area is the visor and the white shoulder feathers.
Solemn, patient, menacing, sorrowful. NOT cute, no big head, no chibi, no anime shine, no sparkles, no glowing magic, no gold, no gems, no text, no frame, no scenery, no water, no pink or magenta tint on the character.
```
