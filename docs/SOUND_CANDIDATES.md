# 効果音の候補（効果音ラボ・2026-10-26）

**2026-10-26：下の表の「候補」34個をすべて採用し、Assets/Resources/Audio/SE に名前を付け替えて入れた。**

シリアスな雰囲気に合わせ、実際に録った音（剣・金属・紙・鍵・鐘など）から選んだ候補。私（Claude）は音を聞けないので、題名と説明だけで選んでいる。
聞くときは、下の「ページ」を開いて、同じ題名の ▶ を押す（効果音ラボは mp3 への直接のリンクを禁止しているため、ページで聞く）。

- 配布元：効果音ラボ（https://soundeffect-lab.info/）
- 条件：ゲームに組み込むのは無料・商用も可・クレジット不要（任意）。**効果音のファイルそのものを配るのは禁止**（リポジトリを公開する時は、音のファイルを外す必要がある）。AI の学習に使うのは禁止

## ページ
- 戦闘[1]：https://soundeffect-lab.info/sound/battle/
- 戦闘[2]：https://soundeffect-lab.info/sound/battle/battle2.html
- ボタン・システム音：https://soundeffect-lab.info/sound/button/
- 生活[1]〜[3]：https://soundeffect-lab.info/sound/various/ ・ various2.html ・ various3.html
- 演出・アニメ：https://soundeffect-lab.info/sound/anime/

## 候補（名前 → 効果音ラボの題名）

| 名前 | 場面 | 候補（題名・ページ） | ファイル | 大きさ | 別の候補 |
|---|---|---|---|---|---|
| ui_tap | ボタン | カーソル移動12「コッ」（ボタン） | cursor12.mp3 | 5KB | 決定ボタンを押す9「金属音」・44「コカッ」 |
| ui_tab | タブ | ページをめくる1（生活[2]） | page1.mp3 | 23KB | ページをめくる2 |
| ui_equip | 装備 | 決定ボタンを押す19「ジャキッ。装備変更音」（ボタン） | decision19.mp3 | 29KB | 決定ボタンを押す14「RPGの装備品変更」 |
| ui_unequip | 外す | 剣を鞘にしまう（戦闘[1]） | sword-storage1.mp3 | 39KB | 刀を鞘にしまう1 |
| ui_upgrade | 強化 | ステータス上昇魔法1（戦闘[1]） | magic-statusup1.mp3 | 50KB | ステータス上昇魔法2 |
| ui_decompose | 分解 | 石が砕ける（生活） | stone-break1.mp3 | 18KB | 岩が真っ二つに割れる |
| ui_buy | 購入 | 財布をジャラッ（生活[1]） | wallet1.mp3 | 13KB | 財布にお金を入れる |
| ui_stamp | 判子 | 本を閉じる1（生活[2]） | book-close1.mp3 | 13KB | 打撃3「ドン」 |
| ui_unlock | 解放 | 鍵を開ける1（生活[1]） | key-in1.mp3 | 18KB | 教会の鐘1 |
| melee_swing | 振る | 剣の素振り2（戦闘[1]） | sword-gesture2.mp3 | 16KB | 剣の素振り3「小剣」 |
| ranged_shot | 弓で撃つ | 弓矢を放つ（戦闘[1]） | arrow-release1.mp3 | 26KB | — |
| throw | 投げる | 武器を振り回す（戦闘[2]） | wepon-swing1.mp3 | 18KB | ナイフを投げる |
| charge_full | 溜め満タン | 刀を構える「チャキッ」（戦闘[1]） | katana-hold1.mp3 | 33KB | パワーチャージ |
| release | 放つ | 剣で斬る6「力を溜めてから斬り裂く」（戦闘[1]） | sword-slash6.mp3 | 54KB | 大剣で斬る |
| block | 防ぐ | 盾で防御（戦闘[1]） | shield1.mp3 | 26KB | 剣で打ち合う2「カキイン」 |
| bullet_fall | 弾が落ちる | 木の棒を落とす（生活[3]） | stick-fall1.mp3 | 22KB | 鉄の棒を落とす |
| enemy_hit | 当たる | 剣で斬る2「ゲーム向けの短め」（戦闘[1]） | sword-slash2.mp3 | 26KB | 打撃2・剣で斬る3 |
| enemy_hit_crit | 会心 | 斧で斬る2「クリティカルヒット時」（戦闘[1]） | ax-slash-2.mp3 | 29KB | 大剣で斬る |
| enemy_death | 敵が倒れる | 倒れる「ドサッ」（戦闘[1]） | real-down1.mp3 | 26KB | バタンと倒れる |
| boss_death | ボスが倒れる | ドーン（演出） | doon1.mp3 | 60KB | 地響き |
| enemy_windup | 敵のため | ゴブリンの鳴き声3「唸り声」（戦闘[1]） | goblin-cry3.mp3 | 27KB | — |
| player_hurt | ダメージ | 重いパンチ1（戦闘[1]） | punch-heavy1.mp3 | 26KB | 打撃1 |
| player_heal | 回復 | 回復魔法1「小回復」（戦闘[1]） | magic-cure1.mp3 | 51KB | 回復魔法4「神聖な光」 |
| player_death | コアが砕ける | ガラスが割れる1「粉々になる」（生活） | glass-break1.mp3 | 59KB | ガラスが割れる2 |
| skill_cast | スキル | 魔法陣を展開（戦闘[1]） | magic-circle1.mp3 | 85KB | ステータス上昇魔法2 |
| skill_auto | 自動スキル | キラッ1（演出） | kira1.mp3 | 26KB | キラッ2 |
| enemy_skill | 敵のスキル | パワーチャージ（戦闘[1]） | magic-charge1.mp3 | 26KB | 暗黒魔法 |
| wave_start | Wave の開始 | 剣を抜く（戦闘[1]） | sword-drawn1.mp3 | 46KB | 戦闘突入音 |
| boss_appear | ボスの登場 | 魔の時計塔の鐘（演出） | clock-tower-bell1.mp3 | 60KB | 敵ユニット出現 |
| steal | 奪う | アイテムを入手1（演出） | item-get1.mp3 | 80KB | 宝箱を開ける |
| pickup | 拾う | アイテムを入手2（演出） | item-get2.mp3 | 49KB | — |
| gold | お金 | お金を落とす1（生活[1]） | money-drop1.mp3 | 32KB | お金がジャラジャラ |
| jingle_clear | クリア | ラッパのファンファーレ（演出） | trumpet1.mp3 | 47KB | 教会の鐘1 |
| jingle_gameover | ゲームオーバー | 絶望（演出） | despair1.mp3 | 129KB | 呪いの旋律 |

合計 34個・約1.3MB
