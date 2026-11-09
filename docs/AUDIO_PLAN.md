# 効果音・BGM の計画（2026-11-09）

## 方針（2026-11-09 決定）
- **効果音もBGMも自作する**（Python で計算して作る。録音素材・配布素材を使わない）。理由：フリー素材は聞き覚えのある音が多く、遊んでいる時の集中がそがれるため。自作なら再配布・AI学習の制限もなく、リポジトリを公開する時に外さなくてよい
- 合成で良い音にならない物だけ、別の手を考える（効果音ラボのまま残す・あまり知られていない素材集（Sonniss の GDC 素材集など）・作曲を頼む）。配布素材を使う時は、利用条件（商用・クレジット・再配布・AI学習）をここに書く
- 雰囲気：ドット絵のシリアスなファンタジー。ピコピコしたレトロな音（以前の `Tools/make_sfx.py`）にはしない
- **よく鳴る音は現実に寄せず、重くて聞きやすく（2026-11-09 決定）**：武器を何本も持つので、振る・撃つ・当たる音がたくさん重なる。高いシャー（ノイズ）を入れない（3kHz より上を落とす）・中低音の音程で重さを出す・0.1〜0.2秒で切る。たまに鳴る音（スキル・回復・倒れるなど）は、今のまま少し飾ってよい
- 鳴らす仕組みは変えない（`Assets/Resources/Audio/SE/<名前>.wav` に置くだけで鳴る。名前は docs/SOUND_LIST.md）

## 作り方
| ファイル | 役目 |
|---|---|
| `Tools/audio/sfxlib.py` | 合成の部品（ノイズ・叩いた物の響き・弦・風切り・残響・大きさ揃え・wav と .meta の書き出し） |
| `Tools/audio/make_preview.py` | 試聴ページ（音をページの中に入れた HTML）を作る。`python3 Tools/audio/make_preview.py <出力先.html>`。スマホでも聞けるよう claude.ai の非公開ページ（https://claude.ai/artifact/TTDiB3HHo6FyzdJ2xBzDz5）に載せている。音を作るたびに作り直して同じURLに上げる |
| `Tools/audio/make_se.py` | 効果音1つずつの作り方。`python3 Tools/audio/make_se.py`（全部）、`python3 Tools/audio/make_se.py block gold`（指定した物だけ）、`--out <フォルダ>`（聞き比べ用に別の場所へ） |

- 名前ごとに乱数を決めているので、作り直しても同じ音になる。音を変えたい時は make_se.py のその音の関数を直して作り直す
- **大きさ**：一番大きい50ミリ秒の平均で揃える。測る時は200Hzより下を除く（スマホのスピーカーで出ない低音だけで大きく見えないように）。とても多く重なる音（振る・撃つ・当たる）-19dB・よく鳴る音 -17dB・ふつう -14dB・大きな出来事 -11dB。上限 -1dB
- **.meta**：スクリプトが書く（`normalize: 0`。Unity に大きさを揃え直させないため。効果音は読み込み時に展開・モノラル）。前の効果音ラボの .meta は `normalize: 1` だった
- 形式は wav（44.1kHz・16bit・モノラル）。Unity が読み込む時に Vorbis に圧縮するので、ゲームの大きさは wav より小さくなる

## 作った音
### 1. 戦闘の効果音（2026-11-09・19個）
同じ日に、よく鳴る8個（振る・撃つ・投げる・防ぐ・弾が落ちる・当たる・会心・敵が倒れる）を「重くて聞きやすい」音に作り直した。武器3本が連射する3秒の場面で比べると、4kHz より上の音が 12% → ほぼ 0%、重なった時の一番大きい所が +4.3dB（音割れ）→ 0.4dB。こもりすぎに聞こえたら、soft() の上限（2000〜3000Hz）を上げる
| 名前 | 作り | 長さ |
|---|---|---|
| melee_swing | 低く丸いブンッ | 0.13秒 |
| ranged_shot | こもった軽いポン（弓・魔法・銃のどれにも合う） | 0.11秒 |
| throw | 低いフォン（回る重さ） | 0.18秒 |
| charge_full | 刃を構えるチャキッ＋澄んだ響き | 0.52秒 |
| release | 重い風切り＋低い衝撃 | 0.53秒 |
| block | 鈍いゴンッ | 0.18秒 |
| bullet_fall | 小さなコトッ、コッ | 0.23秒 |
| enemy_hit | 短く重いドッ（一瞬で消える） | 0.09秒 |
| enemy_hit_crit | ドゴッ（低く太く、少し響く） | 0.28秒 |
| enemy_death | やわらかいボフッ | 0.24秒 |
| enemy_windup | 低いうなり声 | 0.34秒 |
| player_hurt | 鈍く重いドスッ | 0.24秒 |
| player_heal | 上がっていく柔らかいきらめき | 1.20秒 |
| player_death | コアにひび → 砕ける → 欠片が散る → 低い余韻 | 1.89秒 |
| skill_cast | 魔法陣が広がる（上がる光＋和音） | 1.09秒 |
| skill_auto | 小さなキラッ（控えめ） | 0.64秒 |
| skill_charge | 力がたまっていく上昇音 | 0.55秒 |
| skill_release | たまった力がはじける | 0.55秒 |
| enemy_skill | 暗く沈む響き（味方のスキルと聞き分けるため短調・下がる） | 0.92秒 |

- 効果音ラボの melee_swing・ranged_shot・enemy_hit・skill_cast（mp3）は外した。戻す時は `git checkout b330a480 -- Assets/Resources/Audio/SE/<名前>.mp3 Assets/Resources/Audio/SE/<名前>.mp3.meta`（同じ名前の .wav は消す。同じ名前が2つあるとどちらが鳴るか決まらない）
- 前は置いていなかったので鳴らなかった音（throw・block・enemy_death・player_hurt など）が、これから鳴るようになる

## これから作る物（順番）
2. 戦闘の流れの効果音：wave_start・boss_appear・boss_death・jingle_clear・jingle_gameover・steal・pickup・gold（ジングル2つを作ったら、効果音ラボの残りの mp3 を外す）
3. UI の効果音：ui_tap・ui_tab・ui_equip・ui_unequip・ui_upgrade・ui_decompose・ui_buy・ui_stamp・ui_unlock
4. BGM：bgm_battle・bgm_boss・bgm_home（1〜2分で切れ目なくくり返す。ステレオ）
5. 章ごとの戦闘のBGM：bgm_battle_ch0〜ch4。`Sound.cs` に ch2〜ch4 の名前を足す。**章で選ぶ処理は `Assets/Scripts/Battle/StageScrollManager.cs`（56行目あたり）にあり、今は0章か1章かしか見ていない**。このファイルは別のセッションの範囲なので、直す時に相談する（例：`Sound.BattleBgmFor(章)` を Sound.cs に作り、StageScrollManager からそれを呼ぶ1行だけ直す）
6. 5〜12章の戦闘のBGM（章を作る時に1曲ずつ）

## 確かめてほしいこと（あとで docs/TEST_CHECKLIST.md に移す）
- [ ] 1：Unity で読み込んだ時、SE の19個の .meta が上書きされず、Inspector で Normalize が外れている
- [ ] 1：戦闘で、振る・撃つ・投げる・当たる・会心・倒す・防ぐ・弾が落ちる・溜め・放つ・ダメージ・回復・倒れる・スキル（使う・自動・ため・放つ・敵）が鳴る
- [ ] 1：武器を何本も持って連射した時、音がうるさすぎず、こもりすぎてもいない（振る・撃つ・当たるの聞き分けができる）
- [ ] 1：大きさの釣り合い（当たる音が多く重なってもうるさすぎない。ダメージ・倒れる音は聞き逃さない）。直したい音は名前と「大きい/小さい/軽い/こもる」などを書いてもらえれば作り直す
- [ ] 1：スマホのスピーカーで、ドスッ（player_hurt）・ドサッ（enemy_death）が聞こえる
