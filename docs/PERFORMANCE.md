# 処理の重さの対策（2026-10-26）

発表会で「Unity の中の状態を読み取る所が多く、重い」と助言を受けて調べた結果と、直したこと。

## 直したこと
1. **ログ**（`Assets/Scripts/Core/GameLog.cs`）
   - 開発用でないビルド（実機の通常のビルド）では、ふつうのログ（Debug.Log）を止める。警告・エラーは残る
   - 攻撃・命中・武器の状態の切り替えなど、毎回出ていたログ55か所を `GameLog.Verbose` に替えた。
     Player Settings の Scripting Define Symbols に `PIKUTO_VERBOSE` を入れた時だけ出る（入れていなければ、文字列を作る処理ごと消える）
2. **毎フレームの探し物を、名簿に替えた**
   - 敵：`EnemyController.Active`（出ている敵の名簿）。武器が狙う敵（以前は待っている間、毎フレーム FindGameObjectsWithTag）、スキルの狙い（NearestOpponent）、味方になった敵・回復の相手など
   - 弾：`WeaponProjectile.Active`（飛んでいる弾の名簿）。防御武器が弾を探す所（以前は毎フレーム FindObjectsOfType）、敵の盾・熊手が弾を探す所（以前は毎フレーム OverlapCircleAll）
   - プレイヤー：`PlayerController.Current`。攻撃のたびの FindObjectOfType、敵の分身の毎フレームのタグ検索をやめた
   - 敵のペット：いない時はタグで探さない（`PetBase.Count`）
3. **毎フレームの使い捨て（ゴミ）を減らした**：全部の武器が満タンかの確認・攻撃力の合計・長押しの範囲の表示で、毎フレーム配列を作っていたのを、使い回すリストに
   - 長押しの範囲の印（ReleaseRangePreview）は、道の点ごとの OverlapCircleAll をやめ、敵の名簿で距離を見る

## そのままにした物（重くない・まれにしか呼ばれない）
- `Camera.main`：Unity 2020.2 からは中で覚えているので軽い
- 画面を開いた時・ステージの始めだけの FindObjectOfType、Resources.Load（音の読み込みは覚えておく）
- 近接の一撃ごとの OverlapCircleAll（毎フレームではない）、自動モードのスキル探し（0.25秒ごと）

## 確かめ方
実機（iPhone）で Development Build にして Unity の Profiler をつなぐと、CPU の時間と GC Alloc（ゴミ）が見られる。
戦闘の Wave 中に、Scripts の時間と GC Alloc が前より下がっていればよい。

## 2026-11-14 スキルの演出の使い回し（docs/CHAPTER1_SKILL_REDESIGN.md §2-2）
- 広がる輪・光（`SkillFx.Burst`）、光の筋（`SkillFx.Beam`）、絵の写しの残像（`SkillFx.Afterimage`）、はじける粒（`SkillParticles.Burst`）は `SkillFxPool` の物を使い回す。出すたびに GameObject を作って捨てるのをやめた
- 同時に出す上限：絵 72・粒 36（`SkillFxPool.MaxSprites / MaxParticles`）。超えたら古い物から消す。残像・降る星・爪の跡もこの上限の中
- `SkillFx.Make` は呼び手が自分で消す物（魔法陣の層・印・体に付ける光）なので使い回さない

### 一番重い場面の確かめ方（Profiler は開発者が見る）
1. 1章の敵の多い面（森の奥。狼・鴉・猪が同時に 8 体以上出る Wave）を Development Build で実機（iPhone）に入れ、Profiler をつなぐ
2. 星降り Lv5（小さな星 12 ＋ 大きな星 2）を、敵のスキルの予告（狼の遠吠え・鴉の黒羽）と重なる所で使う。続けて黒羽の群れ（自動）・幻猪の突進 Lv3（2 頭）も重ねる
3. 見る物：CPU の `Scripts` と `GC Alloc`、`SkillFxPool.ActiveSprites / ActiveParticles`（上限に当たっていれば古い物が消えて見えなくなる＝上限を上げるか、出す数を減らす）。1 フレーム 16ms（60fps）を超える瞬間が何回あるか
4. 2章（2026-11-14 §11）：分身 Lv5（幻影 13 本）を敵の多い面で使い、星降り Lv5 と矢雨の矢の原（2 枚）が重なる所も見る。幻影 1 本ごとの Scripts の増えが 0.3ms 以下、矢の原の中の敵 10 体で GC Alloc が増え続けない
5. 3章（2026-11-16 §12）：武器 13 本＋分身 Lv5（幻影 13 本）を付けて、敵の多い面で総掛かりの号令 Lv5（2 回。光の戦士・彗星の尾・最後の 1 撃）を使う。続けて大落盤 Lv5（岩 6 つ＋崩れ落ち）と、坑夫の灯の魂の火（倒した敵の魂が灯へ飛ぶ。1 秒に 4 つまで）が重なる所も見る。突撃の間（0.05 秒ごとに 1 本）の Scripts が 6ms 以下、彗星の尾で GC Alloc が増え続けない、`SkillFxPool` の上限に当たって光の戦士や岩が消えない
6. 目安：星降り Lv5 の落下中でも Scripts が 6ms 以下、GC Alloc が星 1 個ごとに 1KB 以下。超えていれば、その場面で出している演出の数（SkillFx.Burst の呼び出し）を減らす
