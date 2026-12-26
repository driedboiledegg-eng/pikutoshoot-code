# ボスの本当の姿（敵の詳細の奥に出す 1 枚。2026-12-25）

ボスを押した時の詳細（`EnemyTapDetail`）は、奥に**そのボスの本当の姿の 1 枚**、手前に戦闘のドットの姿を重ねる（開発者の決定）。
奥の絵は初めは**黒塗り**で、物語が進むと黒が剥がれて本当の立ち絵が見える（`BossPortrait`。黒塗りはゲームが付けるので、絵は**塗った完成の状態**で用意する）。

| 物語の進み | 見え方 |
|---|---|
| 〜6 章（Intact） | 黒塗り。輪郭の細い光だけ |
| 7〜8 章（Unstable） | ときどき一瞬だけ、黒の所々が透ける |
| 9 章の反転の後（Broken） | そのボスの詳細を初めて開いた時に 1 度だけ、黒が欠片になって剥がれ落ちる（顔が最後）。次からは初めから見える |

- **置き場所**：`Assets/Resources/BossArt/<敵の名前>.png`（例：`浅瀬の弓長.png`）。置くだけで出る。無い敵は、ドットの姿だけを大きく出す
- **大きさ**：縦長 1024×1536。背景はマゼンタ 1 色で作り、`python3 Tools/finish_boss_art.py <元の絵> <敵の名前> --face <左から>,<上から>` で背景を抜き、仕上げをして置く（顔の場所は 0〜1。仕上げなしで抜くだけなら `cut_boss_art.py`）
- **画面での見え方**：
  - 絵の下を画面の下にそろえ、高さは画面の 6 割ほど。**下半分は闇に溶けて見えない**。顔・手・武器など見せたい所は、絵の上半分に入れる
  - 左下にはドットの姿が立つ（高さは絵の上から 6 割の所まで）。顔は絵の真ん中か少し右、上から 2 割ほどに置く（左利きの設定では左右が逆になるので、真ん中がいちばん安全）
  - 顔は「上から 2 割・左右の真ん中」の辺りが、剥がれる時に最後に残る
- **黒塗りの時の形**：2 章では、中身が人だとほぼ気づかせない（`docs/WORLD_DECISIONS.md`）。衣装は着たままにして、**外側の形は動物に見える姿と同じ**にする。違うのは、頭の覆いを外して顔が見えることだけ。耳は髪に沿わせて、影で飛び出さないようにする
- **作風**：手前のドットの姿と混ざらないように、ドット絵にはしない。**アニメ調のゲームの立ち絵**（2026-12-26 開発者「もうちょっとアニメ調、リアルな感じじゃなく」）：はっきりした線・影は 2〜3 段の面で塗る・顔は整理して描く。頭身は大人のまま、色は沈んだ自然の色で、かわいくしない。衣装・色・持ち物はコードの姿と同じ
- 今の `浅瀬の弓長.png` は、線と平らな色だけの絵 `iska_true_v3.png` に `--flat --face 0.42,0.2` の仕上げを掛けた物（2026-12-26 開発者「一旦これで」）。ほかのボスの作風の見本にもする

## AI らしさを減らす（2026-12-26 開発者「AI 感が強い。対策できるならしておきたい」）
| AI らしく見える所（弓長の絵で確かめた） | 絵を頼む時 | 仕上げ（`finish_boss_art.py`） |
|---|---|---|
| どこも同じ細かさで描いてある | 描き込む所を顔と手だけに絞り、ほかは大きな面にする | 右下を大きな黒に沈める |
| なだらかな塗り・ぼんやりした光 | 影と光を描かせない（線と平らな色だけ） | 5 段の面に分け、境目を筆のかすれにする。光は左上に 1 つ |
| 線の太さが一定 | 太い所と切れる所を指定する | 光の側で細く途切れ、影の側で太い |
| 紫がかった紺になる | 色を言葉で絞る | 暗い色をゲームの青緑にそろえる（はっきりした色の小物だけ残す） |
| 整いすぎた、よくある顔 | 特徴を 3 つ決める（鼻・眉・傷・しわ・年齢） | 直せない |
| 同じ形の繰り返し（羽根・杭・飾り） | 大・中・小と、欠けた物を混ぜる | 直せない |
| 意味の無い飾り・持ち方のおかしな手 | 物の数と、手が何をしているかを書く | 直せない |

**進め方**
1. 開発者がラフを描く（棒人間でよい。姿勢・顔の向き・影の外側の形）→ 見本の 1 枚目に付ける。構図を人が決めるのが、いちばん効く
2. 下の型で、**線と平らな色だけ**の絵を作る。見本の 2 枚目に仕上げ済みの `Assets/Resources/BossArt/浅瀬の弓長.png` を付けて、作風をそろえる
3. `finish_boss_art.py --flat` を掛ける（元の線と色を残し、影・青緑の色味・筆のかすれだけを足す）。`--flat` を付けないのは、影や光まで描かれた絵の時だけ（線を描き直すので、荒い線の絵に使うと目がつぶれる）
4. 開発者が 3 か所だけ手で直す：目と眉の線・手の指・いらない飾りを消す

## ほかのボスの型（`<…>` を書き替える。1 人ずつ、その場で埋めて下に足す）
見本：Assets/Resources/BossArt/浅瀬の弓長.png
→ `ArtSource/raw/bossart/boss_template.png`
```
Character illustration for a dark fantasy game. ONE single character on a perfectly flat magenta (#FF00FF) background, tall vertical composition (2:3). The first attached image is a rough sketch: follow its pose, head direction and outer outline exactly. The second attached image shows the line and color style only: do NOT copy its character.
Character: <who, race, age, job>. Costume: <each item with its number, color and place>.
Face, not a generic handsome face: <feature 1, e.g. a nose once broken and healed crooked>, <feature 2, e.g. one eyebrow cut by a scar>, <feature 3, e.g. deep lines beside the mouth>. Expression: <one clear feeling>.
Hands: the left hand <does what>, the right hand <does what>.
Drawing: hand-inked line art like a Japanese dark fantasy manga artist's color page. Line weight changes a lot: thick and heavy on the lower right side, thin and sometimes broken on the upper left side. Lines are slightly rough, not perfectly smooth.
Color: FLAT colors only, one flat color per material. No shading, no gradients, no soft light, no glow, no highlights. Only these colors: <4 to 6 colors>. No purple, no navy.
Detail: only the face and the hands are drawn in detail. Everything else is big simple shapes with empty areas for the eye to rest. Repeated parts are clearly different in size: a few big ones, some medium ones, a few small, bent or broken ones.
Asymmetry: <what is only on one side: a torn sleeve, a missing part, a repair in another color>. Every item has a use; no extra ornaments, belts or jewels.
Composition: the head about 20 percent from the top, near the horizontal center; both hands in the upper half; the lower half is simple. Realistic adult proportions.
NOT cute, no smile, no sparkles, no text, no frame, no scenery, no pink or magenta tint on the character.
```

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
