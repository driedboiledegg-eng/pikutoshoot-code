# 絵の作風の決まり（2026-12-08。生成する絵を全部そろえるための正本）

**基準は今の武器の作風**（2026-12-08 開発者の決定）：木目・縄・ひび・槌目まで描き込んだ、使い古した手作りの道具。暗めの暖色、左上からの強い光、1 ドットの暗い縁取り、光は煙るように（キラキラ無し）。武器・弾・敵の部品・設置物・スキルの絵・UI の小物も、これにそろえる。

## なぜばらけたか（2026-12-08 調べ）
- 文章だけで頼んでいた（毎回解釈が変わる）。前に作った絵を見本として渡していなかった
- 作風の書き出しが文書ごとに違った（武器・敵・UI・スキル）
- 1536px の絵を物ごとに違う倍率で縮めていた（同じ大きさでもドットの細かさがそろわない）
- 出た色をそのまま使っていた（鮮やかな物とくすんだ物が混ざる）
- 質が medium のままだった

## 作る手順（これからは全部これで）
1. **書き出しはここから**：プロンプトの文書では、共通の書き出しを書き写さず `<作風>` と書く（`Tools/generate_art.py` が下の「共通の書き出し」に置き換える）。物ごとの文だけを足す
2. **見本の絵を渡す**：文書の節に `見本：` の行で、気に入っている絵を 2〜3 枚書く（例：`見本：ArtSource/raw/weapons/hand_axe.png, ArtSource/raw/weapons/v2/ch1_old_wooden_sword.png`）。生成ツールが絵を一緒に渡して（画像の編集の API）、作風を寄せる。下の「章ごとの見本」から選ぶ
   - **立ち姿・置き物は「少し俯瞰」を必ず入れる**（2026-12-26 開発者の決定。真横・見上げる絵はゲームで使いにくい）。下の「視点の文」をプロンプトの 1 文目のすぐ後に置く。「見下ろしてくる」「そびえる」のように、カメラが下にあると読める言葉は使わない（門番で見上げる絵になった原因）
3. **下書きは medium、本番は high**：`--quality high`
4. **切り出したら色をそろえる**：`python3 Tools/normalize_art.py <切り出した絵...> --chapter 1`（その章の色の組へ寄せ、半透明を消す。前の絵は .orig.png に残す）
5. **外れを探す**：`python3 Tools/audit_art.py Assets/assets/weapons/v2` で、明るさ・鮮やかさ・色の数・縁取りが仲間から外れている絵を一覧にする（`ArtSource/work/audit/`）

## 共通の書き出し
```
Pixel art weapon sprite sheet on a flat magenta (#FF00FF) background. Style reference: rustic hand-crafted medieval gear in rich, densely detailed 16-bit pixel art, like the old weapons of this game (a plank shield bound with rope, a knotted branch hand axe, a cracked carved wooden sword): every surface is textured pixel by pixel (visible wood grain and knots, cracks and chips, rope and cloth wrappings with frayed ends, hammer marks and rust on iron), a thick dark 1-pixel outline, strong light from the top-left with deep shadows, a limited warm palette (old wood browns, dull iron grey, twine, leather, bone), realistic rugged proportions. NO cartoon shine, NO sparkles, NO stars, NO bright saturated colors, NO smooth rounded toy shapes; any magic glow is faint and smoky. No text, no hands, no characters. The sheet is ONE horizontal row of equal square cells with wide magenta gaps so nothing touches; each cell holds exactly one sprite centered, and each sprite fills most of its cell height so it can carry detail. Long weapons are drawn upright (tip up). Keep every sprite in the same style, palette and light direction so they match in game. Draw the cells in this exact order:
```

## 視点の文（立ち姿・敵・ボス。2026-12-26）
```
CAMERA (most important): high-angle three-quarter view, the camera is above the character and looks down at about 35 degrees, like a top-down action RPG. We see the TOP surface of the head, helmet and shoulders; every round rim is an ellipse whose near edge curves DOWNWARD and covers the opening; the inside or underside of the head, hat, bell or hood is NEVER visible. The body is slightly foreshortened toward the feet. NOT a low angle, NOT eye level, NOT a side view.
```
- 出来た絵の見分け方：丸いふちの手前が下へふくらみ、中が見えなければ俯瞰。中（裏側）が見えたら見上げる絵なので作り直す
- 置き物・建物の視点は `docs/SCENERY_ART_PROMPTS.md`（奥行き ×0.6・高さ ×0.8 の下絵を渡す）

## 大きさ（`docs/WEAPON_ART_PLAN.md` と同じ。PPU 32）
- 武器：長物 32×96・中物 48×64・小物 64×64。弾：小 12×12・中 20×20（細長 8×24）・大 32×32
- 縮める時は、その種類の決まりの大きさへ（同じ種類は同じドットの細かさになる）

## 章ごとの素材の言葉と色の組
色の組は、今の武器の絵（`Assets/assets/weapons/v2/chN_*`）から取り出した 24 色（暗い順。`Tools/art_palettes.json`）。プロンプトには素材の言葉を、`normalize_art.py` には色の組を使う。

### 1章 失われた海底大陸
- 素材：潮と地震で地図が失われる大陸の、海辺の小さな村。流木・貝・縄・使い古した木と鉄、少しの青銅。派手な光は無し。
- 色：`#050203` `#130E09` `#22170E` `#371E10` `#3A2917` `#3D311C` `#553017` `#394023` `#543C24` `#6A3B1B` `#6C4323` `#624D2C` `#555831` `#8B5125` `#895B2F` `#736140` `#906C3F` `#A56F3A` `#9D8C5B` `#BC874A` `#C89B5E` `#D2B774` `#E2CE92` `#F3D595`

### 2章 聖樹の閉ざされた国
- 素材：聖樹に閉ざされたエルフの国。白木と若葉、樹皮、翠玉、宿り木。魔法の光は葉の緑と白で、煙るように（キラキラ無し）。物理の弾（石・矢・槍）と区別が付くように、魔法の弾は「光の玉」。
- 色：`#020102` `#0D0605` `#1C0806` `#22130D` `#2A1F12` `#2D3119` `#422316` `#463F1F` `#68261B` `#5E4225` `#5C552B` `#7D462A` `#666231` `#697333` `#8F5F3B` `#907A47` `#899348` `#AF7B4F` `#A89A62` `#C4925D` `#CEA469` `#D1B977` `#DDD69B` `#F7E0B2`

### 3章 ドワーフの鉱山
- 素材：ドワーフの鉱山と鍛冶。鉄灰・深鉄（青黒）・銅・煤けた木。重く厚く、槌目と鋲。魔法は鉱石の杖だけ（結晶の光は鈍い青緑）。
- 色：`#010102` `#110908` `#1C1612` `#221F1C` `#2E1F14` `#3B2013` `#1F2F31` `#4F2512` `#392E22` `#4D3421` `#3C3832` `#64361C` `#324B43` `#594A3B` `#774725` `#6C5B45` `#8C5C34` `#617460` `#9D6E41` `#A77F56` `#789575` `#C0996B` `#A4C097` `#E4D4AF`

### 4章 蒸気機関の雪国
- 素材：蒸気と機械の雪国。真鍮・銅・黒鉄・革・霜の付いたガラス・小さな管と計器。銃は横向き。魔法は宝石と薬品の色（鈍い）。
- 色：`#020204` `#170B0B` `#241919` `#2A2324` `#432117` `#2F3038` `#46332A` `#593323` `#6B3620` `#47403F` `#972B1D` `#58504E` `#80502F` `#625F62` `#976943` `#676D78` `#807066` `#B86B37` `#868F9B` `#BE946A` `#A6B6C4` `#DAB98E` `#D2DBD9` `#F7E3B2`

### 5章 王立魔法王国
- 素材：王立魔法王国。白い石と青い布、銀と結晶の杖、学院の本。騎士の鉄は磨かれているが使い込まれている。血の武器が初登場（血刃）。
- 色：`#040204` `#141015` `#1C1D25` `#2F2621` `#212539` `#3C2A1F` `#2F333A` `#4A2F24` `#242F4B` `#742315` `#2E3A54` `#3B3E4A` `#46494E` `#68533F` `#86583C` `#4F6282` `#7A716D` `#9B7B5F` `#8A9FB3` `#CEAA85` `#EDCA9C` `#B7C9DA` `#D0E4EC` `#F7ECD5`

### 6章 商人の大陸
- 素材：商人の大陸、傭兵団の武器。団ごとの色：正義＝白と青、実力主義＝赤と鉄、少数精鋭＝金と黒、闇＝紫と黒。影の武器は紫の煙。
- 色：`#010102` `#0B0407` `#0D0B15` `#151117` `#29130B` `#1B181F` `#271D1A` `#3A1B11` `#2B2420` `#4B2717` `#302D2E` `#3D2E24` `#6F2517` `#4B3B30` `#504D47` `#6B4C34` `#8B4F2B` `#716A5D` `#A07246` `#AB8860` `#B69D7A` `#D1AD79` `#E2CAA1` `#F7EBCB`

### 7章 流刑の島
- 素材：流刑の島の戦闘民族。骨・棘・砂・黒曜石・鞣した皮。鉄は少なく粗い。血の守りが初登場（血砂の数珠）。
- 色：`#010001` `#080303` `#160605` `#1E100D` `#281A15` `#3D1E18` `#2D2A1F` `#6E1B14` `#42332A` `#503A2F` `#643B2B` `#58483B` `#5B5540` `#725345` `#7E554B` `#70644D` `#8E5745` `#73724A` `#8C6C58` `#A77352` `#A28B6B` `#CB9F74` `#DDBF9B` `#F3E2C5`

### 8章 教皇国の岩場
- 素材：教皇国。白と金の聖職者の道具と、人の血の深い赤。岩と石。血の武器は5本、全て「固まった血→広がる血」の2枚組。
- 色：`#070000` `#0F0403` `#1A0F0A` `#360100` `#370201` `#35110A` `#590100` `#5B0201` `#5C0A06` `#392416` `#7A0503` `#4C321E` `#8E0A05` `#AC0C06` `#56422C` `#704225` `#A62D1F` `#9C4D28` `#8C6A44` `#B8663C` `#BF8252` `#CBA26D` `#EDCB98` `#F9EAB9`

### 9章 巨大生物の大陸
- 素材：竜の民。巨大生物の羽・角・甲羅・爪をそのまま使った武器。
- 色：`#050305` `#1F100B` `#2E241B` `#432A19` `#41363D` `#5F3A21` `#5F432D` `#454464` `#785030` `#595062` `#8A603B` `#635F76` `#93704A` `#6C70AE` `#B58B5D` `#948A8D` `#7585D0` `#CDA877` `#94A1CB` `#E1C090` `#A0BEEF` `#F0D9AE` `#CCE3F3` `#F8F8EC`

### 10章 人工精霊の島
- 素材：人工精霊の島。金属ではなく光と魔力の固まり。天体（環・星・月・彗星）がモチーフ。精霊の血は紫がかった赤。
- 色：`#020000` `#090506` `#1D0101` `#220606` `#1B1212` `#450202` `#470808` `#232022` `#411C19` `#660E0E` `#352F34` `#811413` `#3E4049` `#643A30` `#AB1712` `#674F45` `#934038` `#D1412C` `#846D62` `#BE8364` `#BBA690` `#DEB08A` `#E1D1B6` `#F9E8CC`

### 11章 戦跡
- 素材：戦跡。朽ちた・燃え残った・魂の火をまとった英霊の武器。半透明や青白い炎。血は8章より黒い暗い赤。
- 色：`#020001` `#0D0505` `#1F0101` `#160F10` `#2B0B06` `#480201` `#281912` `#470D07` `#47190E` `#620905` `#382621` `#760A06` `#970A05` `#3D383E` `#5F3524` `#753A23` `#A33822` `#555D71` `#9F5F39` `#A67458` `#7896AD` `#D09C6F` `#96CBE0` `#E4C8A5`

### 12章 聖なる浮島
- 素材：最終章。精霊4体と勇者の末裔たちの武器。光・星・風・岩・月影。聖なる血は明るい赤に金の光。聖樹の木剣は1章の古木の木剣と同じ形。
- 色：`#010103` `#040308` `#0D0406` `#0E0B14` `#14131C` `#30170E` `#1B1D28` `#531B0B` `#362F25` `#7D1F0F` `#553621` `#5A432A` `#CC1508` `#695A41` `#835433` `#A9582D` `#8A764C` `#B87236` `#AC9576` `#D8A064` `#D7C1A2` `#F5CB8D` `#F0E2BA` `#FCF6E1`

## 人型の敵の部品（2026-12-20）
- **体つき**：見本の敵（例：エルフの弓兵）と同じ細身の大人・3 頭身ほど。プロンプトに「ずんぐり」「大きな頭」と書かない（弓長・王子の 1 回目が可愛すぎた原因）。「NOT cute: not chibi, not a toy」と、くすんだ使い古しの色を書く。
- **切り方**：ふつうの敵は 頭・胴・上腕 2・手 2・腰の小物（上腕は肩から手首まで、手はこぶし）。
- **ボスだけ腕をひじで分ける**（開発者「作り直すのはボスだけ」）：二の腕（肩→ひじ）2・前腕＋こぶし（ひじ→こぶし）2。武器を使う動きでひじが曲がる。部品の役は今と同じ（二の腕＝arm・前腕＝hand。手はひじを中心に回る）。

## 章ごとの見本（`見本：` に書く絵）
- どの章でも：`ArtSource/raw/weapons/hand_axe.png`・`ArtSource/raw/weapons/crude_shield.png`（作風の手本。木目・縄・ひび）
- 1 章：`ArtSource/raw/weapons/v2/ch1_old_wooden_sword.png`・`ArtSource/raw/weapons/v2/ch1_beast_tamer_book.png`
- 2〜12 章：その章の `ArtSource/raw/weapons/v2/chN_*.png` から、仕上がりのいい物を 1〜2 枚（外れの一覧で「外れていない」物）

## 今のずれ（2026-12-08 `Tools/audit_art.py` で調べた）
まとまりごとの真ん中の値（基準＝今の武器 v2）：

| まとまり | 枚数 | 明るさ | 鮮やかさ | 縁の暗さ | 描き込み | 見立て |
|---|---|---|---|---|---|---|
| 武器 v2（基準） | 277 | 0.33 | 0.48 | 0.07 | 0.161 | 基準 |
| 武器（作り直し前の古い絵） | 122 | 0.39 | 0.52 | 0.10 | 0.193 | 明るく描き込みが粗い。まだ使っている物（0章の枝・石・粗末な弓など）から作り直す |
| アクセサリ | 26 | 0.38 | **0.60** | **0.22** | 0.178 | 鮮やかすぎ・縁が太い。作り直しか、色の組へ寄せる |
| スキルの印 | 117 | **0.45** | **0.60** | 0.12 | 0.191 | 明るく鮮やか（キラキラ寄り）。作り直しか、色の組へ寄せる |
| 効果 | 85 | 0.33 | 0.51 | 0.08 | 0.152 | ほぼ合っている |
| 敵の部品 | 355 | 0.40 | 0.46 | **0.02** | 0.225 | 縁取りがほとんど無い（魔物化のフィルターで縁を付けているので、絵には要らないかも。見て決める） |
| 話の絵 | 18 | 0.42 | 0.50 | 0.08 | 0.128 | 少し明るい |

一枚ずつの外れの表と一覧：`ArtSource/work/audit/`（`weapons_accessories_skills.md` / `.png`。赤枠＝外れ 3 以上）。
