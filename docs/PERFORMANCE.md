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
