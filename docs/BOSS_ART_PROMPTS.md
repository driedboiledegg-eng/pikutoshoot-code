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
- **作風**：手前のドットの姿と混ざらないように、ドット絵にはしない。**アニメ調のゲームの立ち絵**（2026-12-26 開発者「もうちょっとアニメ調、リアルな感じじゃなく」）：はっきりした線・影は 2〜3 段の面で塗る・顔は整理して描く。頭身は大人のまま、色は沈んだ自然の色で、かわいくしない。衣装・色・持ち物はコードの姿と同じ
- 今の `浅瀬の弓長.png` は**仮**（1 枚目に届いた写実寄りの絵 `iska_true_v1.png`。構図・衣装・表情はこれで決まり）。アニメ調の絵ができたら同じ名前で差し替える

## 浅瀬の弓長（本当の姿：境の川を預かるエルフの長、イスカ）
見本：ArtSource/raw/bossart/iska_true_v1.png
→ `ArtSource/raw/bossart/iska_true.png`
```
Redraw the attached illustration in a different art style. Keep the same character, pose, composition, costume, colors and flat magenta (#FF00FF) background: the adult elf watch captain with long ash-grey hair, face turned to the left, the huge feather cloak (white shoulders, slate blue-grey, almost black at the bottom), the green leaf clasp, one golden-brown cloth strip held by the bandaged hand, the white branch bow in the other hand, five old pointed stakes tied with off-white cloth on the back, the pale beak-shaped hood hanging behind the shoulder.
New style: a Japanese anime style character illustration for a dark fantasy mobile game, the kind used as a full-body character art. Clean confident ink line art with varying thickness, dark blue-brown lines instead of pure black. Cel-style shading: flat base colors with two or three clear shadow shapes with crisp edges, and only a little painted texture on the feathers and the wood. NOT photorealistic, NOT a realistic oil painting: no skin pores, no detailed wrinkles, no photographic lighting.
The face: drawn in an elegant anime style, simplified and beautiful but adult: sharp slender jaw, a small simple nose, narrow long eyes with clear pale grey-green irises and dark upper lash lines, thin straight brows, one or two thin lines under the eyes to show long years of watching. Quiet sorrowful expression, mouth closed, eyes looking down to the left. Long pointed elven ears, clearly longer than human ears, lying back along the hair.
The hair: large flowing locks drawn as clear shapes, with a few loose strands and one simple soft highlight band.
The feathers: fewer and larger, each one a clear readable shape, grouped into big layers; the lower half melts into simple almost black shapes with very little detail.
Body: realistic adult proportions, tall and dignified, about eight heads tall.
Light: one cold pale light from the top-left, a thin pale teal rim light along the hair, the feathers and the stakes. Muted natural colors, the face is the brightest area.
Composition: the head about 20 percent from the top and close to the horizontal center; both hands and the grip of the bow in the upper half. Thin empty magenta margin at the top and both sides; the cloak may run off the bottom edge. The magenta background is one perfectly flat color, also between the hair strands and the feathers.
NOT cute, no chibi, no big head, no huge round eyes, no blush, no smile, no sparkles, no glowing magic, no gold, no gems, no text, no frame, no scenery, no pink or magenta tint on the character.
```
