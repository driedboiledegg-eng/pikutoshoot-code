# ボスの本当の姿（敵の詳細の奥に出す 1 枚。2026-12-25）

ボスを押した時の詳細（`EnemyTapDetail`）は、奥に**そのボスの本当の姿の 1 枚**、手前に戦闘のドットの姿を重ねる（開発者の決定）。
奥の絵は初めは**黒塗り**で、物語が進むと黒が剥がれて本当の立ち絵が見える（`BossPortrait`。黒塗りはゲームが付けるので、絵は**塗った完成の状態**で用意する）。

| 物語の進み | 見え方 |
|---|---|
| 〜6 章（Intact） | 黒塗り。輪郭の細い光だけ |
| 7〜8 章（Unstable） | ときどき一瞬だけ、黒の所々が透ける |
| 9 章の反転の後（Broken） | そのボスの詳細を初めて開いた時に 1 度だけ、黒が欠片になって剥がれ落ちる（顔が最後）。次からは初めから見える |

- **置き場所**：`Assets/Resources/BossArt/<敵の名前>.png`（例：`浅瀬の弓長.png`）。置くだけで出る。無い敵は、ドットの姿だけを大きく出す
- **大きさ**：縦長 1024×1536。背景はマゼンタ 1 色で作り、`python3 Tools/cut_boss_art.py <元の絵> <敵の名前>` で背景を抜いて置く
- **画面での見え方**：
  - 絵の下を画面の下にそろえ、高さは画面の 6 割ほど。**下半分は闇に溶けて見えない**。顔・手・武器など見せたい所は、絵の上半分に入れる
  - 左下にはドットの姿が立つ（高さは絵の上から 6 割の所まで）。顔は絵の真ん中か少し右、上から 2 割ほどに置く（左利きの設定では左右が逆になるので、真ん中がいちばん安全）
  - 顔は「上から 2 割・左右の真ん中」の辺りが、剥がれる時に最後に残る
- **黒塗りの時の形**：2 章では、中身が人だとほぼ気づかせない（`docs/WORLD_DECISIONS.md`）。衣装は着たままにして、**外側の形は動物に見える姿と同じ**にする。違うのは、頭の覆いを外して顔が見えることだけ。耳は髪に沿わせて、影で飛び出さないようにする
- **作風**：手前のドットの姿と混ざらないように、ドット絵ではなく、筆の跡のある厚塗りのイラスト。衣装・色・持ち物はコードの姿と同じ
- 今の `浅瀬の弓長.png` は**仮**（衣装を決めた時の鷺の姿）。下の絵ができたら同じ名前で差し替える

## 浅瀬の弓長（本当の姿：境の川を預かるエルフの長、イスカ）
見本：ArtSource/raw/figures/heron_boss_base.png
→ `ArtSource/raw/bossart/iska_true.png`
```
Character portrait illustration for a dark fantasy game, ONE single character on a flat magenta (#FF00FF) background, tall vertical composition (2:3). The attached image shows this character's costume while disguised by fear as a giant heron. Now paint the TRUE person inside it: an elf, the captain of the watch at a shallow river crossing. Keep the costume the same in shape, color and place: the huge cloak of overlapping feathers (white at the shoulders, slate blue-grey, almost black at the hem), the high wrapped collar, the one green leaf-shaped clasp, the off-white knotted cloths, exactly one golden-brown cloth strip hanging from the clasp, the five old weathered pointed stakes tied to the back, the great bow made from one dry white branch. Do NOT copy its pixel style.
The only change: the pale birch-bark hood with the long pointed visor has been pushed back and rests behind the neck, so the face is visible for the first time.
The face: an adult elf with a calm, androgynous, weathered face, someone who has stood watch for a very long time. Long ash-grey hair, damp with mist, loosely tied with thin black cords, a few strands across the face. Tired pale grey-green eyes looking slightly down to the left, not at the viewer. Not angry: the quiet sorrow of someone who sent a warning that never arrived. Fine lines under the eyes, pale skin with a cold tone, no make-up. Long elven ears lying back close to the hair, not sticking out of the outline.
Pose: standing still, body turned slightly to the left, almost the same outline as the attached image. One bark-wrapped hand holds the white bow upright beside the shoulder. The other hand rests at the chest and gently touches the golden-brown cloth.
Composition: the face is in the horizontal center, about 20 percent from the top; the stakes rise behind the head. The face, both hands and the grip of the bow are all in the upper half of the picture. The lower half is only the dark heavy cloak, simple, fading to almost black, with nothing important in it. Leave a thin empty magenta margin at the top and both sides; the cloak may run off the bottom edge.
Style: refined digital painting with visible confident brush strokes, rich texture, realistic adult proportions, muted natural colors. Light: one cold pale light from the top-left like morning mist over water, a thin rim light on the hair, the feathers and the stakes, deep teal shadows. The brightest area is the face.
Quiet, dignified, sorrowful, human. NOT cute, no big head, no big eyes, no chibi, no anime shine, no smile, no beak, no mask on the face, no sparkles, no glowing magic, no gold, no gems, no text, no frame, no scenery, no water, no pink or magenta tint on the character.
```
