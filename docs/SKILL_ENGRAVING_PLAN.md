# スキルの「紋」（限界突破の恩恵。2026-11-13 設計）

武器は限界突破でレアが上がり刻印の枠が増える（`docs/ENGRAVING_PLAN.md`）。スキルも同じ手応えにする。
ただしスキルは種類が多く、これからも作り直すので、**紋はスキルの種類にではなく「スキルが通る共通の経路」に付ける**。
新しいスキルも、経路を通る限り紋が自動で効く。作り直しても経路が残っていれば紋はそのまま。無くなった経路の紋はカケラに戻す。

決めた事（2026-11-13）：A（紋）＋ B（限界突破でコスト −1）で進める。数は最初は少なめ（型 10・便利 6・補 8）にして、章を作りながら足す。

## 1. 枠と開く段
| 枠 | 役割 | 数 | 開く段（Lv＝突破＋1） |
|---|---|---|---|
| 便利 | 使い勝手（MP・CT・ため・条件） | 1 | 最初から |
| 型 | 効き方を変える（武器のメイン） | 1 | 突破1（Lv2）。開く前から何が付くか薄く見える（`PredictMain` と同じ） |
| 補1 | 数値 | 1 | 突破2（Lv3） |
| 補2 | 数値 | 1 | 突破4（Lv5） |
- 開いた枠にはその時ランダムで紋が付く（空の枠はできない）。付け替えは共通の「紋のカケラ」で、補 10・便利 15・型 30 個（★ 2026-11-15。武器と同じ決まり。付けられるのは一度でも手に入れた事のある紋だけ）。カケラはスキルを分解した時・限界突破の材料にした時に、付いていた紋 1 つにつき 1 個
- スキルのレア度は上がらない（枠の数はレアで変えない。武器と違い、スキルは「コストで一緒に持てる数」を制限しているため）
- **B：限界突破 1 回ごとにスキルコスト −1**（下限は元の 6 割、切り上げ）。育てたスキルほど一緒に持てる

## 2. 経路（チャンネル）
| 経路 | 通る入口 | 判定 |
|---|---|---|
| 発動 | `SkillBase` の発動（全部） | 常に |
| ダメージ | `SkillEffects.Damage` / `DamageOpponent` / `CalculateDamage` | 使えば |
| 状態（すくみ・遅さ・押す・魅了） | `SkillEffects.Stun` / `Slow` / `Push`、`SkillStatus.Stun` / `Charm` | 使えば |
| 回復 | `SkillEffects.Heal` / `caster.Heal` / `CalculateHeal` | 使えば |
| 強化・シールド | `SkillStatus.Add` / `Keep` / `AddShield` / `AddDodge` / `ArmLastStand` | 使えば |
| 呼び出し | 分身（`SkillDecoy`）・獣・鷹・幻影（`PhantomWeapon`）など、味方として残る物 | 使えば |
| 自動 | `AutoSkillBase`（条件で発動） | 基底で |
| 場・武器・資源 | フィールドを置く、武器そのものを動かす、MP・ゴールド・HP を払う | 「発動」の紋だけ |
- 判定は **宣言**で持つ：`SkillBase.Channels`（ビット）。既定は基底クラスから（`DragSkillBase`＝発動＋ダメージ、`AutoSkillBase`＝発動＋自動）。数値で中身が決まる共通クラスは数値から出す（`BlessingSkill`：heal>0 → 回復、shield>0／power≠1 → 強化、regen>0 → 回復、repel>0 → 状態、guard>0 → 強化。`VolleySkill`：ダメージ＋slow>0 なら状態）。専用クラスは 1 行の上書き
- 紋の候補＝その経路に属する紋だけ（武器の `Excluded` と同じ自動の除外）。経路を 1 つも持たない（発動だけ）のスキルには便利と補だけ付き、型の枠は「発動」の型から

## 3. 紋の候補（最初の数。値は【仮】）
### 便利（6）
| 紋 | 効き目 |
|---|---|
| 節約 | MP −20% |
| 早戻り | クールタイム −15% |
| 即応 | ため半分 |
| 身軽 | コスト −2（B とは別） |
| 気配 | 自動の条件がゆるい（HP 70%→85%、近さ ×1.3）。自動でないスキルには付かない |
| 弾み | 使った直後 3 秒、武器が速い（×1.15） |

### 型（10）
| 経路 | 紋 | 効き目 |
|---|---|---|
| 発動 | 威圧 | 発動時、周り 2.5 の敵を 0.5 秒すくませる |
| 発動 | 備え | 発動時、最大HPの 8% のシールド（4 秒） |
| ダメージ | 残響 | 同じ所に 0.4 秒後もう一度、半分の威力（当たった敵ごと） |
| ダメージ | 追い込み | 当てた敵は 3 秒、受けるダメージ +15% |
| ダメージ | 割り増し | 1 体だけに当たった時は 1.5 倍 |
| 状態 | 伝染 | かかった敵の隣（1.5）にも半分の時間 |
| 回復 | 余韻 | 効き終わった後 3 秒、受けるダメージ −20% |
| 回復 | 溢れ | 最大HPを越えた分はシールド（上限 最大HPの 20%） |
| 強化・シールド | 覚悟 | HP 半分以下なら効き目 1.5 倍（倍率の物）／シールド 1.5 倍 |
| 呼び出し | 増員 | +1 体（上限 +1。幻影は +1 本） |
- 自動の型「二度目」（CT 中にもう 1 回）は、再充填の計算が要るので 2 回目の追加で

### 補（8）
| 紋 | 効き目 | 付く経路 |
|---|---|---|
| 力 | 威力 +15% | ダメージ |
| 広がり | 範囲 +20% | 範囲を使う物（`PlayerUsesRange`） |
| 長持ち | 持続 +25% | 持続を使う物（`PlayerUsesDuration`） |
| 縛り | すくみ・遅さの時間 +30% | 状態 |
| 癒し | 回復 +20% | 回復 |
| 厚み | シールド +20% | 強化・シールド |
| 居残り | 呼び出した物が残る時間 +25% | 呼び出し |
| 手際 | 自動の再発動 −10%（CT） | 自動 |

### 共鳴（最初は 4）
型 × 便利、型 × 補の決まった組み合わせで少し増す（武器と同じ `Resonances` の形）：追い込み×力（+15%→+25%）、残響×早戻り（残響が 60%）、余韻×癒し（余韻 −30%）、増員×居残り（残る時間 +40%）

## 4. 実装の入口
- `SkillInventoryItem.engravings`（int[4]：0 便利・1 型・2〜3 補）とカケラ。セーブは `SaveData.skillEngraveShards`（数）と `skillEngraveKnown`（手に入れた事のある紋）
- 戦闘：`SkillSlotManager` がスキルを出す時に紋を渡す（`slotMul` と同じ経路）。`SkillBase` に `SkillEngraveRuntime` を持たせ、
  - MP（`mpCost`）・クールタイム（`StartCooldown`）・ため（`PlayerChargeTime`）・範囲／持続（`LevelData` の倍率を読む所）・コスト（装備の計算）を 1 か所ずつ掛ける
  - `SkillEffects.Damage` / `Heal` / `Stun` / `Slow` / `Push` と `SkillStatus.Add` / `AddShield` に「今かけているスキル」を渡す（static な `SkillEffects.Current`。発動の間だけ立てる）。型の紋はここで効く。スキル側のコードは触らない
  - 呼び出しは `SkillEffects.RegisterSummon(skill, obj, lifetime)` を 1 つ足し、分身・獣・鷹・幻影がそこを通るようにする（4 か所）
- 家：`SkillDetailPanelUI` に枠を出す（武器の表示を使い回す）。付け替えは `EngravePicker` のスキル版（`SkillEngravePicker`）
- 紋の決まり事は `Core/SkillEngravings.cs`（候補・開く段・PredictMain・共鳴・名前）。`Engravings.cs` を写して作る

## 5. 経路に乗らない・特殊なスキル（2026-11-13 の洗い出し。見直す時に気を付ける物）
今あるスキル 93 個を機械的に見た。ほぼ全部が「ダメージ・状態・回復・強化・呼び出し」のどれかを通る。通らないのは次の 3 種類で、これらには便利・補と「発動」の型だけが付く：
- **場を変える**：吹雪の帳・大実験（4章）、連唱・二重詠唱（5章）、擬態・嵐（7・9章）、血刃・血の契約・戦神降臨（8章）、血魔変換（10章）
- **武器そのものを動かす**：攻撃速度（0章・引退）、軌道拡張機・偵察機（4章）、剣術一斉攻撃（5章）、少数精鋭（6章）、丸呑み（7章）、分身（2章。幻影は「呼び出し」として数える）
- **資源を扱う**：魔力反射（5章）、黄金の盾・傭兵・大当たり・豪遊（6章。ゴールド）、潮の満ち引き（10章。MP）
作り直す時の決まり：
- ダメージは `SkillEffects.Damage`、状態は `SkillEffects.Stun/Slow/Push`、回復は `SkillEffects.Heal`、強化は `SkillStatus.Add` を通す（今の決まりのまま）。直接 `enemy.TakeDamage` を呼ばない
- 2026-11-14 足した共通の入口（黒羽の群れで作った。他のスキルからも使う）：
  - **予告の妨害** `SkillEffects.IsWindingUp(相手)`／`WindingUpSkill(相手)`／`DelayWindup(使い手, 相手, 秒, ボス格の秒)`：相手（敵・プレイヤー）が今スキルの予告（ため）の途中かを知り、残りを延ばす。紋「縛り」が掛かる。スキル側は `SkillBase.BeginWindup(秒)` → `while (WindupRunning) yield return null` で待てば延ばせる（共通のためは済み。自分で予告するコルーチンは幻猪の突進のように書き替える）。延ばした時の見た目は `OnWindupExtended`（既定：魔法陣・アイコンがぶれる。`MagicCircleFx.Wobble/Extend`、`SkillCastFx.Charge.Wobble/Extend`、`EnemyPartsVisual.ExtendPose`）
  - **プレイヤーのための延長**：同じ `DelayWindup(…, player, 秒, 秒)`（`SkillBase.PlayerSkills` から ため中の物を探す）。取りやめにはしない
  - **武器を鈍らせる** `SkillEffects.Hinder(使い手, player, 倍率, 秒)`＝`Slow` と同じ入口（武器は `SkillStatus.Speed` を見る）。印は `SkillStatusVisual`（黒い羽）
  - **予告の間のすくみで取りやめ** `SkillBase.StunCancelsWindup`（スキルごとに true にする。黒羽の群れ）：共通のための間に使い手がすくんだら取りやめる。自分で予告する物は幻猪の突進のように自分で見る
  - 設定：**敵のスキルはプレイヤーの武器では防げない**（盾で防ぐ・鴉を落とす仕組みは作らない）。対処は「予告の間に倒す・すくませる」と「使った後の隙を叩く」
  - **遅い敵の印**：`SkillStatusVisual` が遅い敵の頭の上に紫の文字の輪を回す（`SkillEffects.Slow` を通せば自動で付く）
  - 画面の中か：`SkillEffects.OnScreen(位置)`。ボス格（S・A・B）：`SkillEffects.IsElite(相手)`
  - 延ばせない物：ボスの踏み込み・居合（`BossMovement`。スキルではない）、武器の自然攻撃（`EnemyNaturalAttack`・`EnemyMeleeWeapon`）、放った後の遅れ（星読みの火の印→火、落盤の影→岩）。ための無いスキル（脱兎・命の種・魔力反射・英霊の祝福）は延ばす物が無い
- 2026-11-14 足した共通の入口（1章のスキルの作り直し。docs/CHAPTER1_SKILL_REDESIGN.md §1・§2。他の章でも使う）：
  - **効き目が終わってから CT** `SkillBase.HoldCooldown(秒)`（OnActivate の中で呼ぶ。効き目の間はストックを使わず、札に残り秒数 `EffectLeft`。使える＝重ねられる）、`ExtendEffect(秒)`（号令 Lv5 の勢い）
  - **重ねがけ** `SkillEffects.StackMul(相手, key, 秒)`：同じ key の効き目が残っていれば 0.5、無ければ 1（祈りの灯）。`StackCount` で何個目か
  - **強化の見せ方** `SkillStatus.Add/Keep(..., color: 色)`：色を付けた強化は、プレイヤーなら武器にその色の縁取り＋火の尾（`WeaponBuffFx`）と魂の火の色、敵なら輪郭の色（`EnemyVisualController.SetSkillOutline`）＋昇る粒（どちらも `SkillStatusVisual` が自動で出す）。`SkillStatus.BuffColor/GuardColor/BuffLeft`、`Drop(key)`、`ClearStun()`、`stunImmune: true`（荒熊：すくみ・遅さが効かない）
  - **地面の範囲の円** `SkillFx.GroundRing(位置, 半径, 色, 秒, 付いていく相手)`（敵の村長・聖職者・狼・魔物使いの構えの間）
  - **敵の目の色** `EnemyVisualController.SetEyeColor(色, 秒)`（遠吠えで速くなった敵）
  - **よけの入口** `SkillStatus.AddDodge(上限, 消せる量の割合, 反応する割合)` → `TryDodge(ダメージ, 最大HP)` が残りのダメージを返す（プレイヤー・敵の TakeDamage が呼ぶ。`LastDodgeFull` で まるごと／軽減）
  - **敵が倒れた知らせ** `EnemyController.AnyDied`（号令 Lv5・半魔 Lv5）
  - **結晶の見せ方** `PlayerSlimeVisual.Current.SetMood(key, Mood)`（魂の火の色・面の境目・回る速さ・角・ひび・面の色）、`FlashCrystal`、`Swell`、`Shake`、`BodyRenderer`（残像に写す）
  - **演出の部品** `FallingStar.Drop`（上から降る星。相手を追う）、`ScreenDim.Request/Release`（背景だけ暗く）、`SkillFx.Afterimage`（絵の写しの残像）、`SkillFx.Square`、`AllyBeast.Spawn(..., rise, lord)`（地面からせり上がる仲間の獣）、`SkillCastFx.Look.circleSize`、`Motif.Quiet`
  - **プール** `SkillFxPool`：`SkillFx.Burst/Beam/Afterimage`・`SkillParticles.Burst` は使い回し（上限 72／36）。`SkillFx.Make` は呼び手が消す
  - **敵の魔法陣** `EnemyUsesCircle => false`（動物のスキルは出さない）。**予告中のすくみで取りやめ** `StunCancelsWindup => true`（1章の敵のスキル全部）
  - 2章（2026-11-14）**縛る** `SkillEffects.Bind(使い手, 相手, 秒)`：新しい状態（`SkillStatus.Bind/Bound/BindLeft`）。敵はその場から動けないが手の届く相手には攻撃できる。プレイヤーは武器の公転が半分（`SkillStatus.OrbitMul`）。ボス格は半分、紋「縛り」が掛かる。経路は Status。印は「縛」（StatusKind.Bound）、足元の根の輪は `SkillStatusVisual`
  - 2章：`SkillStatus.SetShield/ClearShield/ShieldMax`（泡の大きさを残りで見せる）、`PhantomWeapon.Dash/Hold`（幻影の突進）、`WeaponSlotManager.SpawnPhantom(..., src)`（元の武器とすれ違う光）、`EnemyController.movementType == KeepDistance`（距離を取る敵を先に狙う）
  - **記号・言葉の文字を出さない**：スキルの演出で ！・？・♪・↑・×、「よけ」「軽減」などの文字は出さない。**スキルの名前は出してよい**（2026-11-14 決定：プレイヤー・敵の頭の上のスキル名 `EnemySkillEffect.Play`、バナー `SkillBannerUI`）。残っている共通の UI：自動のスキルの印と「停止」、札の「×N」（ストック・自動の印の数）、図鑑などの「？」、ダメージ・回復の数字
- 2026-11-16 足した共通の入口（3章のスキルの作り直し。docs/CHAPTER3_SKILL_REDESIGN.md §0-7）：
  - **今の一撃は誰の・何の攻撃か** `HitContext`（`kind`＝Melee／Projectile／Other、`attacker`、`weapon`）：武器の当たり（プレイヤーの近接・解放の薙ぎ払い・弾・直接当たる遠距離、敵の近接・自然攻撃・弾）の `TakeDamage` を `Push`／`Pop` で挟んである。スキル・場の効果は Other。受ける側の関所がこれを見る
  - **受けるダメージの関所** `SkillStatus.AddFilter/RemoveFilter(IncomingFilter)`：プレイヤー・敵の TakeDamage が、倍率の後・シールドの前に通す（鉄壁＝近接だけ、岩の鱗＝弾だけ）。`pierce` が true の時はそのまま返す
  - **守りを通す** `SkillStatus.Of(敵).AddGuardPierce(秒)`：その敵の武器の攻撃は、プレイヤーのダメージ軽減（`DamageTakenMul`）・シールド・関所（鉄壁の構え・岩の鱗）を無視する（`HitContext.PiercesGuards`）。よけ・防御力・HP の節目はそのまま
  - **溜めを消す** `WeaponBase.ClearPlayerCharge(消えた武器の一覧)`／`ClearCharge()`：プレイヤーの武器の溜めを 0 に戻す
  - **状態を受けない** `SkillStatus.AddStatusImmune(秒)`／`EndStatusImmune()`／`StatusImmune`：すくみ・遅さ・縛る・魅了・攻撃ダウン・受けるダメージ増を付けない。付いていた弱体も消える
  - **武器が止まる** `WeaponBase.FreezePlayerWeapons(秒)`／`UnfreezePlayerWeapons()`（全部）、`武器.Freeze(秒)`（1 本）：回るのも攻撃も止まり、溜まらない。ホームのプレビュー・敵の武器には効かない
  - **ダメージを後に回す** `SkillStatus.BeginDefer()` → 受けたダメージは HP から引かず `Deferred` に溜まる（`OnDeferred`）→ `ForgiveDeferred(量)`（倒すたびに減らす）→ `EndDefer()` が残りを返す。払い方は使うスキルが決める
  - **防御で伸びるダメージ** `SkillEffects.DamageByDefense(使い手, 相手, ダメージ, 0.08)`：敵の防御を無視し、防御 1 につき +8%。紋は `Damage` と同じに効く
  - **武器の当たりが防御で減った知らせ** `EnemyController.WeaponHitTaken(敵, 引く前, 引いた後)`（焼き入れの発動の条件）
  - **予告を取りやめた時の見せ方** `SkillBreakFx.Shatter(位置, 色)`（魔法陣が割れる。共通のためは自動）、`SkillBreakFx.SnapLine(始点, 終点, 色)`（狙いの線が切れる）
  - **次の 1 回の攻撃だけ強い** `SkillStatus.Of(敵).AddNextAttack(倍率, 秒, 色)`：敵の武器が 1 回攻撃すると消える（`SkillStatus.UsedAttack`。`EnemyWeapon`・`EnemyMeleeWeapon` が呼ぶ）。秒が過ぎても消える（鍛え直しの敵版）
  - **武器の熱** `ForgeHeat`（鍛え直し）：熱がある間は長押しですぐ満タン・解放の後の待ちなし、熱い解放は倍率が掛かる。当たりは `ForgeHeat.HitLanded`（飛び火などはここから `SkillEffects.Damage` を通す）。溜めと解放の中身は `WeaponBase.UpdateCharge`
  - **効き目を早く切り上げる** `SkillBase.EndEffectNow()`：`HoldCooldown` で長めに取った効き目を今終わらせ、ここから CT を数える
  - **プレイヤーの武器が防御を無視** `SkillStatus.PlayerPierce(秒, スキルも)`／`PlayerPiercesNow`（焼き入れ）
  - **効き目の間にもう一度押す** `SkillBase.CanPressAgain`（上書き）／`PressAgainNow`：札を選んで場を押すと `Activate` がもう一度呼ばれる。MP は減らない（王の玉座）
  - **武器がひざまずいて止まる** `WeaponBase.Kneel()`／`Rise()`、`SkillStatus.HoldAttacks`（王の玉座）
  - **いっせい攻撃** `武器.AllOutFire(狙い, 倍率, 彗星, 突き抜け, 最後の 1 撃)`（総掛かりの号令。近接は紋の入口を通るが、遠距離の彗星は武器の弾なので紋は掛からない）。敵の武器の 1 回分のダメージは `EnemyWeapon.AllOutDamage()`／`EnemyMeleeWeapon.AllOutDamage()` → `SkillEffects.Damage` で直接
  - **残る壁** `RockWall`（耐久・寿命・敵と敵の弾を止める・自分の弾は通す。大落盤）
- 味方として残る物は `RegisterSummon` を通す
- 経路が増えた・減った時は `Channels` の上書きを直す。見直しの時に「この経路の紋は効かない」物があれば、この節に足す

## 6. 入れた物（2026-11-13）
- `Core/SkillEngravings.cs`（決まり事・候補・カケラ・コスト・共鳴・名前）、`Battle/Skills/SkillEngraveRuntime.cs`（戦闘の効き目）、`SkillEngraveFx.cs`（残響）、`UI/Equipment/SkillEngravePicker.cs`（付け替え）
- `SkillInventoryItem.engravings`・セーブ（`SkillSaveData.engravings`・`skillEngraveFrag*`）・手に入れた時／突破／読み込みで `FillOpenSlots`、分解・材料で `Salvage`
- 入口：`SkillBase`（Channels・Engrave・LevelData の写し・ChargeTime・AutoHp／AutoNear・OnCast）、`SkillEffects.Damage／Heal／Stun／Slow(owner, …)`、`SkillSlotManager`（MP・CT）、`ISkillCaster.Engrave`
- 1〜2 章のスキルは使い手つきの入口に切り替え、経路を宣言した。呼び出し（化かし・笛・鷹・分身）に増員・居残り、シールド（泡・朝露）に厚み、自動（泡・黒羽・急降下・半魔）に気配
- 家：詳細のいちばん下の「紋」の札（`SkillDetailPanelUI`）、作業台の「紋」（`UpgradeWorkbench`）、コストの表示（BuildScreen・SkillEquipItemUI・DetailHero）、デバッグのカケラ。2026-11-14 試作の新しいホーム（ItemSheet・ForgeView）は消した
- まだ：3 章以降のスキルの入口の切り替え（見直す時に。§5 の決まり）、型「覚悟」「二度目」、紋の絵（宝石）

## 7. 作る順
1. `SkillEngravings`（決まり事）と `SkillInventoryItem.engravings`・セーブ・B（コスト −1）
2. 戦闘の入口（便利・補）→ 型（発動・ダメージ・回復・強化）→ 呼び出し・状態
3. 家の表示と付け替え（2章の刻印の案内に「スキルも」を足す）
4. 1〜2章のスキルで遊んで値を決め、章ごとに紋を足す
