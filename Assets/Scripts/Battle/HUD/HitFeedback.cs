using System;
using UnityEngine;

// ★ 2026-11-21 戦闘中の効き目の見分け（docs/ADVICE_SESSION_FEEDBACK.md §9）
//   敵に入った一撃が「何のおかげか」を、数字の種類と、効いた物の光で見せる。見た目だけ（ダメージの量・条件は変えない）。
//   ・数字：白＝武器／金＝会心／紫＋丸＝スキル／橙＋ひし形＝刻印・紋／大きな金＝重なった一撃
//   ・効いた武器（回っている武器）が一瞬光る。スキルは下の札・自動の印が光る（SkillFlash を札が聞く）
//   ・重なった一撃（条件の合った刻印・紋の数＋会心が 2 以上）：光の星・二重の紋・粒・揺れ・音
public static class HitFeedback
{
    // スキルの当たりが入った（札・自動の印が聞いて光る）
    public static event Action<SkillBase> SkillFlash;

    static readonly Color Gold = new Color(1f, 0.84f, 0.3f, 1f);
    static readonly Color Hot = new Color(1f, 0.98f, 0.85f, 1f);
    static readonly Color Orange = new Color(1f, 0.63f, 0.25f, 1f);

    static float lastCombinedFx = -9f, lastSkillFlash = -9f;
    static SkillBase lastSkillFlashed;

    // 今の一撃（HitContext）から数字の種類を決め、効いた物を光らせる。EnemyController が数字を出す時に呼ぶ
    public static DamageText.Kind Resolve(EnemyController enemy, bool isCritical, out bool follow)
    {
        int marks = HitContext.marks;
        follow = HitContext.followUp;

        // 効いた物を光らせる
        if (marks > 0 && HitContext.weapon != null) FlashWeapon(HitContext.weapon);
        if (HitContext.isSkill && HitContext.skill != null) FlashSkill(HitContext.skill);

        if (!follow && marks + (isCritical ? 1 : 0) >= 2)
        {
            if (enemy != null) PlayCombined(enemy.transform.position + Vector3.up * 0.5f);
            return DamageText.Kind.Combined;
        }
        if (isCritical) return DamageText.Kind.Critical;
        if (marks > 0) return DamageText.Kind.Engrave;
        if (HitContext.isSkill) return DamageText.Kind.Skill;
        return DamageText.Kind.Normal;
    }

    // 回っている武器そのものが一瞬光る（同じ武器は 0.15 秒あける）
    static void FlashWeapon(WeaponBase w)
    {
        if (w == null || Time.time - w.lastEngraveFlash < 0.15f) return;
        w.lastEngraveFlash = Time.time;
        Vector3 p = w.transform.position;
        SkillFx.Burst(p, 0.35f, 1.3f, SkillFx.A(Orange, 0.85f), 0.2f, SkillFx.Glow, "Effect", 7);
        SkillFx.Burst(p, 0.2f, 0.7f, SkillFx.A(Hot, 0.9f), 0.12f, SkillFx.Glow, "Effect", 8);
        SkillParticles.Burst(p, Orange, 4, 2.2f, 0.25f, 0.07f);
    }

    static void FlashSkill(SkillBase s)
    {
        if (s == lastSkillFlashed && Time.unscaledTime - lastSkillFlash < 0.15f) return;
        lastSkillFlashed = s; lastSkillFlash = Time.unscaledTime;
        SkillFlash?.Invoke(s);
    }

    // ━━━ 重なった一撃 ━━━
    //   白い芯の光 → 十字と斜めの光の筋（星）→ 二重の紋（文字の輪と星形）と衝撃の輪 → 金の粒が飛び散り、白い粒が舞い上がる。
    //   数字（DamageText.Kind.Combined）はこれらより手前に出て、後ろに薄い影を敷くので読める。
    //   続けて起きた時（0.1 秒以内）は芯の光と粒だけにして、画面を埋めない
    static void PlayCombined(Vector3 pos)
    {
        bool full = Time.time - lastCombinedFx >= 0.1f;
        lastCombinedFx = Time.time;

        // 数字の後ろの薄い影（読みやすさ）
        SkillFx.Burst(pos, 1.5f, 1.9f, new Color(0f, 0f, 0f, 0.45f), 0.55f, SkillFx.Glow, "Effect", 3);
        // 白い芯
        SkillFx.Burst(pos, 0.4f, 2.4f, SkillFx.A(Hot, 0.95f), 0.16f, SkillFx.Glow, "Effect", 9);
        SkillParticles.Burst(pos, Gold, full ? 16 : 8, 6.5f, 0.45f, 0.13f);
        if (!full) return;

        // 光の星：横に長く、縦に中くらい、斜めに細く短く（少しだけ傾ける）
        float tilt = UnityEngine.Random.Range(-10f, 10f);
        Streak(pos, tilt, 1.9f, 0.3f, Hot, 0.24f);
        Streak(pos, tilt + 90f, 1.25f, 0.24f, Hot, 0.22f);
        Streak(pos, tilt + 45f, 0.85f, 0.13f, Gold, 0.18f);
        Streak(pos, tilt - 45f, 0.85f, 0.13f, Gold, 0.18f);

        // 二重の紋と衝撃の輪
        SkillFx.Burst(pos, 0.5f, 2.3f, SkillFx.A(Gold, 0.95f), 0.42f,
            MagicCircleTextures.Get(MagicCircleTextures.Style.Rune, MagicCircleTextures.Layer.Outer), "Effect", 6);
        SkillFx.Burst(pos, 0.3f, 1.5f, SkillFx.A(Hot, 0.9f), 0.32f,
            MagicCircleTextures.Get(MagicCircleTextures.Style.Star, MagicCircleTextures.Layer.Middle), "Effect", 7);
        SkillFx.Burst(pos, 0.6f, 3.2f, SkillFx.A(Gold, 0.7f), 0.3f, SkillFx.Ring, "Effect", 5);

        // 舞い上がる白い粒（余韻）
        SkillParticles.Burst(pos, Hot, 7, 2.2f, 0.75f, 0.08f, -0.6f);

        CameraShake.Shake(0.06f, 0.1f);
        Sound.PlayFirst(Sound.HitCombined, Sound.EnemyHitCrit, 0.9f, null, 0.1f);
    }

    static void Streak(Vector3 pos, float angleDeg, float half, float width, Color color, float seconds)
    {
        float a = angleDeg * Mathf.Deg2Rad;
        Vector3 d = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f) * half;
        SkillFx.Beam(pos - d, pos + d, color, seconds, width);
    }
}
