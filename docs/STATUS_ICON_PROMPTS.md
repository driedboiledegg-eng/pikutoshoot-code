# バフ・デバフの印のプロンプト（2026-10-26）

HPバーの上に並べる小さな印。12種類。
置き場所：`Assets/Resources/UI/Status/status_<名前>.png`（下の表の名前）。置けば、仮の「丸に1文字」から自動で絵に変わる。

## おすすめの作り方
12個を1枚のシートで作ると、絵柄がそろいやすい。マゼンタの背景で作ってもらえれば、こちらで背景を抜いて切り分け、ドットをそろえて置く（`remove_bg.py` → `split_sheet.py` → `pixel_snap.py`）。

### シート（12個まとめて）

```
A 4x3 grid sprite sheet of 12 small status effect icons for a dark-fantasy pixel art game, 
each icon a 32x32 pixel art emblem on a round aged-brass medallion frame, 
limited palette, crisp 1-pixel dark outline, no anti-aliasing, flat solid magenta (#FF00FF) background, 
even spacing between icons, no text, no letters, no numbers.
Buff icons (row 1–2) have a warm gold rim; debuff icons (row 3) have a dark red rim.
Row 1: (1) attack up — a sword with a small upward arrow, red-orange glow; 
(2) speed up — a winged boot with motion lines, green; 
(3) defense up — a sturdy shield with an upward arrow, steel blue; 
(4) regeneration — a green leaf with a small heart and sparkles.
Row 2: (5) steadfast / knockback immune — an iron anchor planted in the ground, brown; 
(6) dodge — a white rabbit silhouette leaping with afterimage lines; 
(7) hidden — a black feather cloak half-transparent, grey; 
(8) charmed — a pink heart with a small beast paw print.
Row 3: (9) attack down — a broken cracked sword with a downward arrow, dull brown; 
(10) slow — a snail shell with a blue chain, blue; 
(11) defense down — a cracked shield with a downward arrow, purple; 
(12) stunned — dizzy yellow stars circling in a small ring, yellow.
```

### 1個ずつ作る場合
共通の前置き（毎回、先頭に付ける）：

```
A single 32x32 pixel art status effect icon for a dark-fantasy game, round aged-brass medallion frame, 
limited palette, crisp 1-pixel dark outline, no anti-aliasing, centered, flat solid magenta (#FF00FF) background, no text.
```

| 名前（ファイル） | 意味 | 後ろに付ける文 | 縁 |
|---|---|---|---|
| attack_up | 攻撃力アップ | A sword with a small upward arrow, red-orange glow. | 金 |
| speed_up | 速さアップ（敵は移動、プレイヤーは武器の攻撃速度） | A winged boot with motion lines, green. | 金 |
| defense_up | 守り（受けるダメージが減る） | A sturdy shield with an upward arrow, steel blue. | 金 |
| regen | 持続回復 | A green leaf with a small heart and sparkles. | 金 |
| steadfast | ノックバックされない | An iron anchor planted in the ground, brown. | 金 |
| dodge | よけ（脱兎） | A white rabbit silhouette leaping with afterimage lines. | 金 |
| hidden | 姿を隠す（羽隠れ） | A black feather cloak, half-transparent, grey. | 金 |
| charm | 味方になっている（獣語り） | A pink heart with a small beast paw print. | 金 |
| attack_down | 攻撃力ダウン | A broken cracked sword with a downward arrow, dull brown. | 暗い赤 |
| slow | 鈍足 | A snail shell with a blue chain, blue. | 暗い赤 |
| defense_down | 防御ダウン（受けるダメージが増える） | A cracked shield with a downward arrow, purple. | 暗い赤 |
| stun | すくみ（足が止まる） | Dizzy yellow stars circling in a small ring, yellow. | 暗い赤 |

縁の色は、「Buff: warm gold rim」か「Debuff: dark red rim」を文の最後に付ける。

## 気をつけること
- 小さく出すので（画面で約44ドット）、細かい模様より、形がひと目で分かることを優先する
- 文字・数字は入れない（AIは文字を崩しやすい）
- できた絵は、そのまま送ってもらえれば、こちらで背景を抜いて名前を付けて置く
