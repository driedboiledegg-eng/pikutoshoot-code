using UnityEngine;

// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
// ★ 戦闘画面の並び（2026-10-31 作り直し。docs/ui_mock_battle.png）
//   目は敵が来る画面の上を見ているので、「見る物」は上、「押す物」は指の届く下に置く。真ん中は敵と武器だけ
//   ・1段目（いちばん上）：左にMPの球、右へHPのバー、右の角に一時停止
//   ・HPのバーのすぐ下：状態の印（バフ・デバフ）
//   ・右の端（一時停止の下）：自動のスキルの印を縦に
//   ・2段目：ボスのHP（いる時だけ）・勝利条件の札（ボスがいればその下）
//   ・下：スキルのカード（決まった場所。使ったカードはその場で暗くなる）
//   数値は 1080x1920 の画面の単位。上からの距離は、切り欠き（安全な範囲）の下からの距離
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
public static class BattleHUDLayout
{
    public const float Row1Top = 22f;         // HPのバーの上の辺
    public const float HpHeight = 52f;
    public const float HpLeft = 168f;         // MPの球の右
    public const float HpRight = 118f;        // 一時停止の左
    public const float OrbSize = 132f;
    public const float OrbLeft = 22f;
    public const float OrbTop = 4f;
    public const float PauseSize = 84f;
    public const float Row2Top = 150f;        // ボスのバー・勝利条件の札の上の辺
    public const float AutoSkillSize = 104f;
    public const float AutoSkillTop = 116f;   // 自動のスキルの列の上の辺（一時停止の下）

    public static float SafeTop(Canvas any)
    {
        Canvas root = any != null ? any.rootCanvas : null;
        float scale = root != null && root.scaleFactor > 0f ? root.scaleFactor : 1f;
        return (Screen.height - Screen.safeArea.yMax) / scale;
    }
}
