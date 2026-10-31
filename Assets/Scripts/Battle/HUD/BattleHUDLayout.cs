using UnityEngine;

// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
// ★ 戦闘画面の並び（2026-10-31 作り直し。docs/ui_mock_battle.png）
//   ★ 同じ日に実機で見直し：上のHP・MPは敵を見る時に気が散るので、自分のことは全部、下の専用エリアへ（HPBarUI）
//   ・上：敵のことだけ。ボスのHP（いる時だけ）・勝利条件の札（ボスがいればその下）・一時停止（右の角）
//   ・下の専用エリア：HP・MP・状態の印・自動のスキル・スキルのカード
//   数値は 1080x1920 の画面の単位。上からの距離は、切り欠き（安全な範囲）の下からの距離
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
public static class BattleHUDLayout
{
    public const float PauseSize = 84f;
    public const float Row2Top = 14f;         // ボスのバー・勝利条件の札の上の辺（いちばん上）
    public const float AutoSkillSize = 90f;   // 自動のスキルの印（専用エリアができる前に仮に置く時の大きさ）

    public static float SafeTop(Canvas any)
    {
        Canvas root = any != null ? any.rootCanvas : null;
        float scale = root != null && root.scaleFactor > 0f ? root.scaleFactor : 1f;
        return (Screen.height - Screen.safeArea.yMax) / scale;
    }
}
