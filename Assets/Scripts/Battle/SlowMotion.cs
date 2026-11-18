using UnityEngine;
using System.Collections.Generic;

// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
// ★ スローモーションの共通の仕組み
//
// スキル選択（SkillSelectionController）と敵のタップ詳細（EnemyTapDetail）など、
// 複数の場所がスローにしたい時に、別々に Time.timeScale を書き換えると、
// 片方が解除した時にもう片方の分まで元に戻ってしまう。
// ここで「誰がスローにしているか」を数え、全員が解除した時だけ元の速さに戻す。
// ポーズ・リザルトなど、ほかの処理が時間を止めている時は触らない。
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
public static class SlowMotion
{
    static readonly Dictionary<object, float> requests = new Dictionary<object, float>();
    static float appliedScale = -1f;      // ここが最後に設定した速さ（-1＝設定していない）
    static float defaultFixedDelta = -1f;

    public static bool IsActive => requests.Count > 0;

    // owner のスローを始める（同じ owner は上書き）
    public static void Request(object owner, float scale)
    {
        if (owner == null) return;
        requests[owner] = Mathf.Clamp(scale, 0.05f, 1f);
        Apply();
    }

    // owner のスローを解除する。全員が解除したら元の速さに戻す
    public static void Release(object owner)
    {
        if (owner == null || !requests.Remove(owner)) return;
        Apply();
    }

    // ★ 2026-11-18 ポーズを解いた後に、続いているスローを掛け直す（0章の説明の間にポーズした時）
    public static void Reapply()
    {
        if (requests.Count > 0) Apply();
    }

    static void Apply()
    {
        if (defaultFixedDelta < 0f) defaultFixedDelta = Time.fixedDeltaTime;
        // ★ 2026-11-18 ポーズの間は時間を動かさない（解いた時に Reapply で掛け直す）
        if (requests.Count > 0 && PauseManager.Instance != null && PauseManager.Instance.IsPaused) return;

        if (requests.Count == 0)
        {
            // ★ ほかの処理（ポーズ等）が時間をいじっている時は触らない
            if (appliedScale > 0f && Mathf.Approximately(Time.timeScale, appliedScale))
                Time.timeScale = GameSpeed.Normal;   // ★ 倍速の時は倍速へ戻す
            Time.fixedDeltaTime = defaultFixedDelta;
            appliedScale = -1f;
            return;
        }

        // 一番遅いスローに合わせる
        float scale = 1f;
        foreach (float s in requests.Values) scale = Mathf.Min(scale, s);

        // 止まっている（ポーズ等）時は、スローで上書きしない
        if (Mathf.Approximately(Time.timeScale, 0f) && appliedScale < 0f) return;

        Time.timeScale = scale;
        Time.fixedDeltaTime = defaultFixedDelta * scale;
        appliedScale = scale;
    }
}
