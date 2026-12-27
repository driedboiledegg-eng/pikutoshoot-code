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

## 1 章の 4 人（2026-12-27。まだ生成していない）
物語は `CHARACTER_STORIES.md`。弓長と同じ作風（線と平らな色だけ → 仕上げの道具で影を足す）。

**4 人で決めたこと**
- **頭の覆いだけ外す**：鐘・日の石・蛾の頭・木の皮の面を外して、素顔を見せる。外した物は捨てずに、背中・頭の横に残す（黒塗りの時も、戦いの姿と同じ物の影に見える）
- **目線の高さで描く**：戦いの姿の「見下ろす視点」は使わない。弓長の絵と同じで、詳細の画面の奥に出すだけなので
- **色の決め手は 1 人 1 つ**：ホルスト＝緑青の鐘、ガレス＝子どもの赤い襟巻き、ルチア＝灯りの橙、クルト＝白い花（イスカ＝黄土の布）
- **見本は 2 枚**：1 枚目＝作風（弓長の元の絵）、2 枚目＝戦いの姿（服の素材と外側の形）
- ★案（開発者の確認前）：ガレスの襟巻き、ルチアのつくろい跡・そばかす・ほくろ、クルトの縦長の瞳、ホルストの焦げたひげ

**届いた絵の見る所**：①角はクルトに 1 本だけ、画面の右 ②ガレスが細身か・剣の柄を握っているか ③ルチアの手が 1 つの灯りを両手で持っているか（指の数）④ホルストの傷は片目だけか ⑤なだらかな影が入っていないか ⑥両手が上半分にあるか

**村長（2026-12-27 決定・ゲームに入れた）**：元の絵 `gareth_true.png`。仕上げは `--flat --face 0.51,0.14 --earth 0.5`（`--earth`＝桃色に寄った茶色を土の茶色へ）

**黒塗りの間だけの影（2026-12-27 決定。開発者「B で行きます」）**
- 顔の出た絵をそのまま黒く塗ると、頭の形で人だと分かる → 黒塗りの間は、**頭を戦いの姿の覆いにした影**を使う。黒が剥がれた所から本当の形になる
- 置き場所：`Assets/Resources/BossArt/<敵の名前>_影.png`（無ければ絵のままの形で黒塗り。弓長は無し）
- 作り方：`Tools/make_boss_shade.py` の `SHAPES` に、消す所と足す所を書く → `python3 Tools/make_boss_shade.py <敵の名前>`。.meta は弓長の物を写して番号だけ替える
- 村長＝頭を欠けた石の板に、背中の板は消す。これから：門番＝角の付いた鐘（背中の鐘は消す）、聖職者＝蛾の頭と触角、獣使い＝角と木の皮の面
- **門番・聖職者（2026-12-27 絵が届いた。複製のゲームで見本まで。本体にはまだ）**：仕上げは 門番 `--face 0.45,0.15 --earth 0.4`、聖職者 `--face 0.51,0.16 --earth 0.3`（どちらも `--flat`）。影は `make_boss_shade.py` に入れた（門番＝角の付いた鐘、聖職者＝毛に埋もれた蛾の頭。触角は絵の草の穂がそのまま残る）
- **獣使い**：`kurt_true_v0.png`＝初めの 1 枚（素顔。画面右の左腕の先が右手になっている）、`kurt_true.png`＝その手を隠し、面を被せた物。どちらも使わず、顔を描き直す（下）。`kurt_true.png` を使う時は `--face 0.38,0.15 --earth 1`、影は要らない（もう頭が面と角）
- 7〜8 章の一瞬だけ透ける時（Unstable）は、透けた所だけ本当の絵が見える

### 顔の描き直し（2026-12-27 開発者「聖職者と獣使いの顔がかなり AI 感が強い」。**2 枚とも、まだ生成していない**）
| AI らしく見える所（5 人の顔を並べて見た） | 直し方 |
|---|---|
| 真正面・左右対称。弓長は横顔、門番はあごを上げている | 斜め向きにする |
| 大きくて細かい瞳・まつげ、点のような鼻、とがったあご | 目は小さく単純に。鼻筋・ほお骨・あごの角を描く |
| 髪の細い線が顔の前に何本も垂れる | 髪は 5〜7 個の大きな束。顔に掛けない |
| そばかす・傷・しわが、意味の無い所に均等に散る（**プロンプトに特徴を並べすぎたせい**） | 若い 2 人の印は 1 つまで |
| 服には黒いベタがあるのに、顔には影が無い | 顔にも大きな黒い影を 1 つ |

- 今の顔を見本に渡すと、また似る → **頭を灰色の丸に消した見本**を渡す。顔の描き方は門番の絵を見本にする
- 絵の具合をコードで描き足すのはしない（生成の絵と合わない。開発者の決定）
- 獣使い：面は横へずらすのが苦手 → **首から胸に下げる**。左腕の先は右手になりやすい → **手は外套の中に隠す**
- 選ぶ時：縮めて（高さ 300 くらい）見て、誰の顔か見分けられるか。4 枚くらい作り、いちばん「整っていない」顔を選ぶ

#### 聖職者ルチアの顔
見本：ArtSource/raw/figures/pose/true_ref_lucia_nohead.png, ArtSource/raw/bossart/horst_true.png
→ `ArtSource/raw/bossart/lucia_true_v2.png`
```
Edit the FIRST attached illustration: its head is missing and only a grey oval marks the place. Draw the missing head and hair there. Keep everything else exactly as it is: the two grass plumes, the braid on the left side of the picture, the wool collar, the robe, the mantle, the lamp and both hands, the line art, the colors, the camera and the crop. The SECOND attached image shows how a face is drawn in this series (bones, few heavy lines, small eyes, flat color): copy its way of drawing only, NOT its person, age, beard or scar.
Her head: a woman of 28, wife of the village chief, the one everybody comes to when they are in trouble. She chose to stay beside her husband. The head is in three-quarter view, turned toward the left side of the picture, chin level; the eyes look at the viewer from the side.
A plain, memorable face, not a beautiful one: a long face with a strong straight nose with a small bump, broad cheekbones, a wide mouth, heavy upper lids, thick straight brows. Expression: a small closed smile, higher on one side, that lifts one cheek; the eyes do not smile, they are calm and have already decided. One single mole under one eye. No freckles.
Hair: light ash brown, parted at the side and pulled back behind the ear in big clumps into the braid, forehead and ear visible. The plumes are stuck into this hair.
Drawing rule for the face: a human artist's face, NOT an AI face.
- The head is turned, never a front view. The two halves of the face are clearly different in width; the far eye is narrower and partly cut by the bridge of the nose.
- Build the face from bones first: brow ridge, cheekbone, a real nose with a bridge and a side plane, a jaw with a corner. The nose is clearly drawn, not a tiny dot. The chin is not pointed.
- Eyes are SMALL and simple: one thick upper lid line, the iris is one flat color partly hidden by the lid, one dark pupil. No white highlight, no detailed iris, no eyelashes, no lines around the eyes.
- One large solid BLACK shadow shape on the far side of the face and under the jaw, with a hard edge, like the black shapes in the clothes.
- Hair is 5 to 7 big clumps of different size with solid black between them. NO thin single hairs, NO strands crossing the face, NO lock between the eyes.
- Few lines: only lines that explain the form. No scratches, no small cracks, no random wrinkles, no evenly scattered dots on the skin.
FLAT colors only: no shading, no gradients, no glow, no highlights. Tall vertical 2:3, perfectly flat magenta (#FF00FF) background, also in every gap. NOT cute, NOT a pretty idol face, no huge eyes, no blush, no sparkles, no text, no frame, no scenery, no pink or magenta tint on the character.
```

#### 獣使いクルトの顔
見本：ArtSource/raw/figures/pose/true_ref_kurt_nohead.png, ArtSource/raw/bossart/horst_true.png
→ `ArtSource/raw/bossart/kurt_true_v2.png`
```
Edit the FIRST attached illustration: its head is missing and only a grey oval marks the place. Draw the missing head and hair there. Keep everything else exactly as it is: the ONE brown ringed horn on the right side of the picture, the collar of green leaves, the patched blanket cloak, the flute in the hand on the left side of the picture, the notebook, the line art, the camera and the crop. The SECOND attached image shows how a face is drawn in this series (bones, few heavy lines, small eyes, flat color): copy its way of drawing only, NOT its person, age, beard or scar.
His head: a boy of 16, half human and half demon, kind and shy. He was running away with the village children and turned back alone to stop the enemy. The head is in three-quarter view, turned toward the left side of the picture, chin slightly down, looking ahead past the viewer. The horn grows from the side of the head nearest to us, above the ear, and its root is covered by hair.
A plain, memorable boy's face, not a handsome one: thin, a long nose a little too big for the face, hollow cheeks, ears that stick out, thick uneven brows, a wide mouth. Eyes narrow, dull amber, thin vertical pupils. Expression: afraid and staying anyway: the inner ends of the brows are pulled up AND together, the lips are pressed so hard that the lower lip disappears, the jaw is tight. NOT angry, no glare, no smile, no crying. No scars.
Hair: dark brown, cut unevenly at home, short, in big blunt clumps, forehead half open. One small green leaf.
Mask: he has taken it off. The crooked wooden mask with two round eye holes, a zigzag mouth and a bunch of white flowers hangs from a string around his neck and rests on the leaf collar at the right side of his chest, front side to the viewer, about as big as his face. It covers no part of the face and does not cover the flute.
Other arm: it stays completely UNDER the cloak and lifts the blanket out to the right side of the picture like a wall, as if to shield someone behind him. No second hand is visible: exactly one hand in the whole picture.
Drawing rule for the face: a human artist's face, NOT an AI face.
- The head is turned, never a front view. The two halves of the face are clearly different in width; the far eye is narrower and partly cut by the bridge of the nose.
- Build the face from bones first: brow ridge, cheekbone, a real nose with a bridge and a side plane, a jaw with a corner. The nose is clearly drawn, not a tiny dot. The chin is not pointed.
- Eyes are SMALL and simple: one thick upper lid line, the iris is one flat color partly hidden by the lid, one dark pupil. No white highlight, no detailed iris, no eyelashes, no lines around the eyes.
- One large solid BLACK shadow shape on the far side of the face and under the jaw, with a hard edge, like the black shapes in the clothes.
- Hair is 5 to 7 big clumps of different size with solid black between them. NO thin single hairs, NO strands crossing the face, NO lock between the eyes.
- Few lines: only lines that explain the form. No scratches, no small cracks, no random wrinkles, no evenly scattered dots on the skin.
The blanket is a warm EARTH brown, not reddish. Exactly one horn.
FLAT colors only: no shading, no gradients, no glow, no highlights. Tall vertical 2:3, perfectly flat magenta (#FF00FF) background, also in every gap. NOT cute, NOT a pretty idol face, no huge eyes, no blush, no sparkles, no text, no frame, no scenery, no pink or magenta tint on the character.
```

### 門番ホルスト（本当の姿：村の門を任された、歴戦の槍）
- ねらい：伸びたひげ・目の傷・皆を見渡す目。**右手は鐘の縄**＝自分が目立つより、村へ知らせる人。角の付いた鐘は、被らずに背中へ下げる
- 届いたら：`python3 Tools/finish_boss_art.py ArtSource/raw/bossart/horst_true.png "村の門番" --flat --face 0.5,0.2`（顔の場所は絵に合わせる）

見本：ArtSource/raw/bossart/iska_true_v3.png, ArtSource/raw/figures/pose/true_ref_gatekeeper.png
→ `ArtSource/raw/bossart/horst_true.png`
```
Character illustration for a dark fantasy game. ONE single character on a perfectly flat magenta (#FF00FF) background. The FIRST attached image shows the line and color style only: do NOT copy its character, pose, feathers or stakes. The SECOND attached image is how this same person looks as a monster in the game: use it only for the costume materials and the outer outline, do NOT copy its pixel art, its monster body or its missing face. Here the person has taken the head covering off and we see a real human face.
Character: a human man, 48 years old, the veteran gatekeeper of a small poor island village. He is not the strongest warrior; he is the calm one who watches over everyone and decides. A man of few words who cannot explain things well.
Body: tall, thick neck and wide sloping shoulders, but a real worn body of an old spearman, a little stooped, NOT a bodybuilder. Realistic adult proportions.
Face, not a generic handsome face: a long untrimmed grey-brown beard down to the chest with one side shorter where it was once burned; an old deep scar running straight down through the brow, the closed eyelid and the cheek of ONE eye, that eye is half shut and pale; heavy eyelids, a wide nose once broken and healed crooked, deep lines across the forehead. Short rough hair, grey at the temples. The other eye is sharp and clear and looks far past the viewer, as if counting all his people at once. Expression: stern, silent, steady. Mouth closed. No smile, no shouting.
Costume: a huge rough cloak of dry straw bundles over the shoulders, shaggy and wide like in the second image; one very thick twisted straw rope across the chest that holds the cloak; under it a plain dark brown work tunic; strips of cloth wound around both forearms.
The bell: the old cracked village bell of dull green bronze with two big curved ivory horns hangs on his back from the thick rope. It is seen behind his right shoulder (the right side of the picture), one horn rises behind his head, the other horn points down and outward. He does not wear it. The crack is dark, no light inside.
Hands: the hand on the left side of the picture holds a tall spear upright with a firm, relaxed, practiced grip: a plain wooden shaft wound with cord, a small iron crossbar, one long leaf-shaped pale stone blade. The other hand, large and scarred, holds the bell rope in front of the chest, ready to pull it and warn the village.
Asymmetry: the straw is thick and long on the right side of the picture and worn thin on the spear side, where years of throwing have rubbed it away.
Drawing: hand-inked line art exactly like the first attached image, a Japanese dark fantasy manga artist's color page. Line weight changes a lot: thick and heavy on the lower right side, thin and sometimes broken on the upper left side. Lines are slightly rough, not perfectly smooth. A few solid black shapes in the deepest folds.
Color: FLAT colors only, one flat color per material. No shading, no gradients, no soft light, no glow, no highlights. Only these colors: dry straw brown, dark earth brown, dull green bronze, ivory for the horns and the blade, weathered skin, grey-brown hair. No purple, no navy.
Detail: only the face and the hands are drawn in detail. Everything else is big simple shapes with empty areas for the eye to rest. Repeated parts are clearly different in size: a few big ones, some medium ones, a few small, bent or broken ones. Every item has a use; no extra ornaments, belts, armor plates or jewels.
Camera: eye level, the same as the first attached image. NOT a low angle.
Composition: tall vertical 2:3. The figure is cropped at the knees, the clothes run off the bottom edge. The head is about 20 percent from the top and near the horizontal center; both hands are in the upper half; the lower half is simple and dark. Thin empty magenta margin at the top and both sides. The magenta is one perfectly flat color, also between the hair strands and in every gap.
NOT pixel art, NOT photorealistic, NOT a 3D render, NOT cute, no chibi, no big head, no huge round eyes, no sparkles, no magic effects, no text, no frame, no scenery, no pink or magenta tint on the character.
```

### 村長ガレス（本当の姿：村を背負う細身の剣士で、父親）
- ねらい：**細い体に、村じゅうの男の上着**＝村長の面。**首に、短すぎる子どもの襟巻き**＝父親の面（色の決め手。弓長の黄土の布と同じ役）。欠けた日の石は背中へ
- 届いたら：`python3 Tools/finish_boss_art.py ArtSource/raw/bossart/gareth_true.png "村長" --flat --face 0.5,0.2`（顔の場所は絵に合わせる）

見本：ArtSource/raw/bossart/iska_true_v3.png, ArtSource/raw/figures/pose/true_ref_chief.png
→ `ArtSource/raw/bossart/gareth_true.png`
```
Character illustration for a dark fantasy game. ONE single character on a perfectly flat magenta (#FF00FF) background. The FIRST attached image shows the line and color style only: do NOT copy its character, pose, feathers or stakes. The SECOND attached image is how this same person looks as a monster in the game: use it only for the costume materials and the outer outline, do NOT copy its pixel art, its monster body or its missing face. Here the person has taken the head covering off and we see a real human face.
Character: a human man, about 35 years old, the young chief of a small poor island village, a trained swordsman and a father. He sent the children away and stayed behind.
Body: SLIM and tall. A lean swordsman's body: long neck, straight back, narrow waist, firm forearms with visible tendons, hard where the sword needs it and nowhere else. NOT bulky, NOT a big muscular man, NOT an old man. Realistic adult proportions.
Face, not a generic handsome face: narrow long face with high cheekbones, a slightly large straight nose, a small old cut through one eyebrow, faint tired lines under the eyes, thin short stubble along the jaw. Dark brown hair tied loosely at the back, a few strands fallen over the forehead. The eyes are calm and look directly at the viewer: firm like a chief, but the brows are a little sad like a father who has just said goodbye. Mouth closed, a very small tension at one corner. No smile, no anger.
Costume, the chief: many old coats of the village men are laid over his shoulders like one heavy wide cloak, three or four layers, with flat empty sleeves hanging down at both sides and a few moth holes and stitched patches. The front is OPEN, so we clearly see how slim he is under all that weight: a plain dark fitted tunic with a simple cloth sash.
Costume, the father: a small child's knitted scarf in faded brick red, much too short for him, tied once around his neck with a clumsy child's knot. It is the only strong color in the picture and close to the face.
Behind him: a round old stone disc with worn sun rays and one broken edge hangs on his back from a plain cord, partly hidden, its curved top visible behind the shoulder on the right side of the picture. He does not wear it on the head.
Hands: the hand on the left side of the picture holds an old wooden sword by the grip, blade straight up beside his face in a quiet swordsman's guard: a simple straight one-handed sword carved from pale old wood, with a short wooden crossguard, small dents along the edge. The hand holds only the grip, never the blade. The other hand gently holds the end of the small red scarf against his chest.
Asymmetry: on the sword side the coats are pushed back to free the arm; on the other side they hang long to the bottom edge.
Drawing: hand-inked line art exactly like the first attached image, a Japanese dark fantasy manga artist's color page. Line weight changes a lot: thick and heavy on the lower right side, thin and sometimes broken on the upper left side. Lines are slightly rough, not perfectly smooth. A few solid black shapes in the deepest folds.
Color: FLAT colors only, one flat color per material. No shading, no gradients, no soft light, no glow, no highlights. Only these colors: dark brown, grey-brown, dusty blue-grey for one single coat, pale old wood, grey stone, faded brick red for the scarf only, light skin. No purple, no navy.
Detail: only the face and the hands are drawn in detail. Everything else is big simple shapes with empty areas for the eye to rest. Repeated parts are clearly different in size: a few big ones, some medium ones, a few small, bent or broken ones. Every item has a use; no extra ornaments, belts, armor plates or jewels.
Camera: eye level, the same as the first attached image. NOT a low angle.
Composition: tall vertical 2:3. The figure is cropped at the knees, the clothes run off the bottom edge. The head is about 20 percent from the top and near the horizontal center; both hands are in the upper half; the lower half is simple and dark. Thin empty magenta margin at the top and both sides. The magenta is one perfectly flat color, also between the hair strands and in every gap.
NOT pixel art, NOT photorealistic, NOT a 3D render, NOT cute, no chibi, no big head, no huge round eyes, no sparkles, no magic effects, no text, no frame, no scenery, no pink or magenta tint on the character.
```

### 聖職者ルチア（本当の姿：村でいちばん頼られる祈り手で、ガレスの妻）
- ねらい：優しいほほえみ＋**まっすぐ立ち、目をそらさない**＝覚悟。古い服の穴は 1 つ残らずつくろってある＝丁寧な性格。蛾の胸の火は、両手で持つ礼拝堂の灯り
- 届いたら：`python3 Tools/finish_boss_art.py ArtSource/raw/bossart/lucia_true.png "聖職者_礼拝堂" --flat --face 0.5,0.2`（顔の場所は絵に合わせる）

見本：ArtSource/raw/bossart/iska_true_v3.png, ArtSource/raw/figures/pose/true_ref_moth.png
→ `ArtSource/raw/bossart/lucia_true.png`
```
Character illustration for a dark fantasy game. ONE single character on a perfectly flat magenta (#FF00FF) background. The FIRST attached image shows the line and color style only: do NOT copy its character, pose, feathers or stakes. The SECOND attached image is how this same person looks as a monster in the game: use it only for the costume materials and the outer outline, do NOT copy its pixel art, its monster body or its missing face. Here the person has taken the head covering off and we see a real human face.
Character: a human woman, about 28 years old, a priest of a small poor island village and the wife of the village chief. She is not a high-ranking priest; she is the one everybody comes to when they are in trouble. She could have run away, but she chose to stay and stand beside her husband.
Body: slender, adult, straight and quiet posture, feet firmly placed. She does not lean, hide or shrink. Realistic adult proportions. All clothes are modest and closed to the neck.
Face, not a generic beautiful face: soft oval face with a slightly wide mouth, a few pale freckles across the nose, thin natural brows, one small mole under one eye, a faint shadow under the eyes from a night without sleep. Long light ash-brown hair in one loose braid over one shoulder, a few loose hairs at the temple. Expression: a small gentle smile with closed lips, warm and calm, while the eyes look straight at the viewer without any fear. The smile is kind, the eyes have already decided. Not sad, not crying, not flirting.
Costume: a long off-white priest's robe, very old but perfectly cared for: clean, pressed, straight seams, every button closed. Over it a wide pale grey-beige mantle whose shape is like the folded wings of a moth, long and falling to both sides, with one large faded ring pattern in dull grey-brown on each side. All the small moth holes of the mantle are carefully mended with tidy stitches, and one patch is made from the same dusty blue-grey cloth as her husband's coat. A soft fluffy off-white wool collar around the neck. The hood is down, lying on her back. A plain round wooden holy medallion on a cord.
Hair pins: two long dry feathery grass plumes stand in her hair and curve to both sides like the antennae of a moth, one is a little bent.
Hands: both hands hold one small simple clay oil lamp in front of the chest, carefully, like something she has carried from the chapel; fingers slightly rough from work, clean short nails. The lamp has one small still flame drawn as a flat pale orange shape, no glow, no light rays.
Asymmetry: the braid on one side, the blue-grey patch on the other side; the mantle is longer on the right side of the picture.
Drawing: hand-inked line art exactly like the first attached image, a Japanese dark fantasy manga artist's color page. Line weight changes a lot: thick and heavy on the lower right side, thin and sometimes broken on the upper left side. Lines are slightly rough, not perfectly smooth. A few solid black shapes in the deepest folds.
Color: FLAT colors only, one flat color per material. No shading, no gradients, no soft light, no glow, no highlights. Only these colors: off-white, pale grey-beige, dull grey-brown, dusty blue-grey for one patch only, ash-brown hair, pale orange for the flame only, light skin. No purple, no navy.
Detail: only the face and the hands are drawn in detail. Everything else is big simple shapes with empty areas for the eye to rest. Repeated parts are clearly different in size: a few big ones, some medium ones, a few small, bent or broken ones. Every item has a use; no extra ornaments, belts, armor plates or jewels.
Camera: eye level, the same as the first attached image. NOT a low angle.
Composition: tall vertical 2:3. The figure is cropped at the knees, the clothes run off the bottom edge. The head is about 20 percent from the top and near the horizontal center; both hands are in the upper half; the lower half is simple and dark. Thin empty magenta margin at the top and both sides. The magenta is one perfectly flat color, also between the hair strands and in every gap.
NOT pixel art, NOT photorealistic, NOT a 3D render, NOT cute, no chibi, no big head, no huge round eyes, no sparkles, no magic effects, no text, no frame, no scenery, no pink or magenta tint on the character.
```

### 獣使いクルト（本当の姿：恩を返すために引き返した、半魔の子）
- ねらい：**面を横へずらして素顔**。笑っていないが、恨みも無い。**片腕を後ろへ広げてかばう**＝子どもたちの逃げた方。村の毛布の継ぎは、大事に育てられた跡
- 届いたら：`python3 Tools/finish_boss_art.py ArtSource/raw/bossart/kurt_true.png "魔族の動物使い" --flat --face 0.5,0.22`（顔の場所は絵に合わせる）

見本：ArtSource/raw/bossart/iska_true_v3.png, ArtSource/raw/figures/pose/true_ref_tamer.png
→ `ArtSource/raw/bossart/kurt_true.png`
```
Character illustration for a dark fantasy game. ONE single character on a perfectly flat magenta (#FF00FF) background. The FIRST attached image shows the line and color style only: do NOT copy its character, pose, feathers or stakes. The SECOND attached image is how this same person looks as a monster in the game: use it only for the costume materials and the outer outline, do NOT copy its pixel art, its monster body or its missing face. Here the person has taken the head covering off and we see a real human face.
Character: a boy of 16, half human and half demon. He ran away from a home that hated him, was nearly starved when a travelling merchant found him, and the village chief took him in. He can talk with animals and plays the flute. He was running away with the village children, noticed there was not enough time, and turned back alone to stop the enemy.
Body: thin, a little too long in the arms and legs, like a boy who grew fast. Natural proportions of a sixteen-year-old, NOT a small child, NOT an adult hero. Fully clothed, only the face, neck and hands are seen.
Face, not a generic handsome face: thin face with slightly hollow cheeks, a short straight nose, thick natural eyebrows of different height, a small healed scratch on the chin, chapped lips. Messy dark brown hair, cut unevenly by someone at home, with one small green leaf caught in it. Eyes a little narrow, amber brown, with thin vertical pupils: the only strange thing in a gentle face. Expression: kind and shy by nature, but now resolved; brows drawn together, lips pressed, looking straight at the viewer. A little afraid and staying anyway. No hatred, no evil grin, no crying.
Horn: exactly ONE horn, only on the right side of the picture. It grows from the head above the temple, dark brown with rings, thick at the root, curving up and outward. There is no second horn, no stump and no horn on the other side.
Mask: a crooked oval monster mask made by small children from tree bark, tied with string, with simple round eye holes and a zigzag mouth, a notch cut for the horn, and a small bunch of white wild flowers on it. He has pushed it to the side of his head on the left side of the picture, so his whole face is visible.
Costume: a wide old wool blanket of the village worn as a cloak, warm brown, repaired many times by different hands: one dusty blue patch, one lighter brown patch, big and small stitches. A ragged collar of dry leaves of different sizes around the neck. A plain simple shirt under it, cloth strips wound around the wrists.
Hands: the hand on the left side of the picture holds a plain pale wooden flute with a cord close to his chest, just lowered from the lips. The other arm is stretched out low to the side and slightly backward with an open palm, spreading the blanket like a wall to shield whoever is behind him. The hand is still in the upper half of the picture. A small worn leather notebook hangs at the hip from a strap.
Asymmetry: the horn and the long leaves are on the right side of the picture, the mask and the white flowers on the left side.
Drawing: hand-inked line art exactly like the first attached image, a Japanese dark fantasy manga artist's color page. Line weight changes a lot: thick and heavy on the lower right side, thin and sometimes broken on the upper left side. Lines are slightly rough, not perfectly smooth. A few solid black shapes in the deepest folds.
Color: FLAT colors only, one flat color per material. No shading, no gradients, no soft light, no glow, no highlights. Only these colors: warm wool brown, dark bark brown, dull leaf green, off-white for the flowers and the flute, dusty blue for one patch only, light skin. No purple, no navy.
Detail: only the face and the hands are drawn in detail. Everything else is big simple shapes with empty areas for the eye to rest. Repeated parts are clearly different in size: a few big ones, some medium ones, a few small, bent or broken ones. Every item has a use; no extra ornaments, belts, armor plates or jewels.
Camera: eye level, the same as the first attached image. NOT a low angle.
Composition: tall vertical 2:3. The figure is cropped at the knees, the clothes run off the bottom edge. The head is about 20 percent from the top and near the horizontal center; both hands are in the upper half; the lower half is simple and dark. Thin empty magenta margin at the top and both sides. The magenta is one perfectly flat color, also between the hair strands and in every gap.
NOT pixel art, NOT photorealistic, NOT a 3D render, NOT cute, no chibi, no big head, no huge round eyes, no sparkles, no magic effects, no text, no frame, no scenery, no pink or magenta tint on the character.
```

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
