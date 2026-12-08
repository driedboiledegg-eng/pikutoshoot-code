# 1章の絵の直し（2026-12-08。世界観の崩れ・作風のずれ・直す物の一覧）

1章を仕上げるのに合わせて、1章で使う絵を `docs/ART_STYLE.md` にそろえる。撮影用の写しで 12 ステージと地図を撮り、素材を見直して決めた。
作り直す絵のプロンプトは下の「プロンプト」（`python3 Tools/generate_art.py docs/CHAPTER1_ART_FIX.md --list`。本番は `--quality high`）。

> ★ 2026-12-08 取り込んだ：武器 4 本（木の枝・石・粗末な槍・熊手）・畑の区画 3 つ・桟橋（開発者が手で生成）。1面は桟橋 1 つにした。5面は（開発者の希望で）区画をやめ、一面の耕した土に真ん中の道と所々の野菜にした（区画の絵は使わない）。残り：地図の絵・スキルの印の作り直し・地図の 1面／12面の印。

## 1. 世界観が崩れている所（ステージ・地図）

| 場所 | 何がおかしいか | 原因 | 直し方 | 絵は要るか |
|---|---|---|---|---|
| 8面 村長の家の前 | **教会と村長の家が写らない**（教会は左のはしに少し、家は見えない） | 決まった配置が x＝−4.0（教会）・4.5（家）で、画面の幅（真ん中から ±2.9 くらい）の外 | 教会を (−2.2, 3.5)、村長の家を (2.3, 7.0) へ。村長が家の前に立つ形に | 要らない（置き場所だけ） |
| 5面 村の畑 | 画面の全部が同じ耕した土の縞で、終わりも道も無い。その上に、斜めから見た「囲いのある畑」の絵が重なり（二重の畑・向きが違う）、干し草の山・小屋・荷車・木が畑の真ん中に散らばる | 地面の下地を畑の土にしているので、どこまでも畑。置き物は畑の中にも無作為に置かれる | 下地は土の道と草にして、**真上から見た四角い畑の区画**をあぜ道で区切って並べる（決まった配置）。干し草・小屋・荷車・かかしは、あぜ道とはしにだけ置く。斜めの「囲いのある畑」はやめる | 要る：真上から見た畑の区画（キャベツ・麦・耕しただけ の 3 つ） |
| 6面 市の立つ広場・7面 村の中心 | 石畳ばかりで建物がほとんど見えない（「大きな家が並ぶ」「屋台が並ぶ」が伝わらない） | 家・屋台が無作為で、画面の外のはしにも置かれる | 道の両側（x＝±2.3）に家を並べる決まった配置。6面は屋台を真ん中寄りに 2〜3 つ | 要らない |
| 4面 村の大門 | 見張り台と柵が画面の外（x＝−3.7・±4.6） | 置き場所 | 見張り台を −2.4、柵を ±2.6 へ（門の両側の柵が画面に入る） | 要らない |
| 1面 砂浜 | 桟橋が、杭を積んだ山に見える。砂の模様の繰り返しが目立つ | 桟橋の絵が杭だけ。砂のタイルの種類が少ない | 板を渡した桟橋の絵にする。砂のタイルを足すか、置き物（流木・貝）を少し増やす | 要る：桟橋 |
| 地図（1章） | 5面（村の畑）の印が畑ではなく森の中にある。1面と 12 面の印が見えない。地図の絵が明るく鮮やかで、ゲームの中（暗めの暖色）と雰囲気が違う。ステージの札の絵も鮮やかな風景画 | 印の位置。地図・札の絵は別の作風で作った | 5面の印を畑の上へ。1面（砂浜）・12 面（骨の谷）の印を見える所へ。地図と札の絵は、明るさと鮮やかさを落とす（`normalize_art.py --tone`）か、作風の決まりで作り直す | 作り直すなら要る |

## 2. 1章で使う絵の、作風のずれ（`Tools/audit_art.py`。基準＝1章の武器：明るさ 0.33・鮮やかさ 0.55）

### 武器（まだ古い絵の物）
| 武器 | 絵 | 直し方 |
|---|---|---|
| 木の枝 | `weapons/stick_00.png`（作り直し前） | 作り直す（下のプロンプト） |
| 石 | `weapons/stone_00.png` | 作り直す |
| 粗末な槍 | `weapons/crude_spear_00.png` | 作り直す |
| 熊手 | `weapons/pitchfork_00.png` | 作り直す |
| 粗末な弓・矢、狩猟弓の矢、手引書の弾 | — | `docs/WEAPON_MOTION_PROMPTS.md`（作った） |

### スキルの印（1章。`skills/icons/`）
明るさ・鮮やかさのばらつきが大きく、キラキラ（作風で禁じている）も多い。
| 外れ方 | 印 |
|---|---|
| 明るすぎ（0.5 以上） | 回復・祈りの灯・脱兎・化かし・獣と話す・遠吠え・幻猪の突進 |
| 鮮やかすぎ（0.7 以上） | 幻猪の突進・荒熊の怒り・号令・星降り・半魔の目覚め・祈りの灯 |
| 暗すぎ | 黒羽の群れ |
直し方：明るさと鮮やかさだけを寄せる `normalize_art.py --tone` は、色合いを残したまま落ち着く（試した）。ただしキラキラや光の描き方は残るので、**本番は作り直す**（印用の書き出しを作風の決まりに足してから）。色の組へ寄せる方（`--tone` なし）は、回復の緑・魔族の紫が茶色になるので印には使わない。

### アクセサリ・敵
- アクセサリ（魔族の短いツノ）：基準に近い。そのまま
- 敵の部品：まだ見ていない（次に、1章の敵を並べて見る）

## 3. プロンプト

### 武器（作り直し前の古い絵）
見本：ArtSource/raw/weapons/hand_axe.png, ArtSource/raw/weapons/v2/ch1_old_wooden_sword.png, ArtSource/raw/weapons/v2/ch1_hoe.png
→ `ArtSource/raw/weapons/v2/<名前>.png`
```
<作風>
```
1. `ch0_stick_v2`：1 cell. Cell 1: a child's play sword made from a crooked tree branch, bark peeling in places, a small side twig snapped off, a strip of cloth wrapped as a grip, drawn upright.
2. `ch0_stone_v2`：1 cell. Cell 1: a fist-sized rough grey field stone with a chipped edge and a patch of moss, heavy and solid (projectile, also the idle look).
3. `ch0_crude_spear_v2`：1 cell. Cell 1: a crude patrol spear, a straight pole of rough wood with a sharpened flint head bound on with twine, a frayed rag tied below the head, drawn upright.
4. `ch1_pitchfork_v2`：1 cell. Cell 1: a farmer's hay pitchfork, a long worn wooden handle and three slightly bent iron tines, a few dry straws caught between the tines, drawn upright.

### 置き物（畑・桟橋）
見本：ArtSource/raw/weapons/hand_axe.png, ArtSource/raw/weapons/v2/ch1_hoe.png
→ `ArtSource/raw/objects/ch1_farm_and_pier.png`
```
Pixel art game objects sprite sheet on a flat magenta (#FF00FF) background, viewed from straight above with a slight tilt (top-down, like the ground of the game, NOT isometric), rustic hand-crafted medieval village in rich, densely detailed 16-bit pixel art: visible wood grain, worn planks, rope, dry soil clods; a thick dark 1-pixel outline, light from the top-left, a limited warm palette (old wood browns, dull greens, straw yellow, soil brown). NO cartoon shine, NO sparkles, NO bright saturated colors. No text, no characters. ONE horizontal row of objects with wide magenta gaps so nothing touches. Draw in this order:
1. a rectangular vegetable field plot seen from above: neat horizontal rows of cabbages on dark plowed soil, a low border of packed earth, about twice as wide as tall.
2. the same size field plot with rows of golden wheat seen from above.
3. the same size field plot, freshly plowed soil with horizontal furrows and a few clods, nothing growing.
4. a short wooden pier seen from above: weathered planks laid across two rows of posts, a coil of rope and a small bollard at the end, about three times longer than wide, drawn vertically.
```
