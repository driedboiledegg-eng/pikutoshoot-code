using UnityEngine;

public class AutoHealSkill : AutoSkillBase
{
    protected override SkillCastFx.Motif CastMotif => SkillCastFx.Motif.Holy;   // ★ 2026-10-28 ための演出
    [Header("=== 自動回復設定 ===")]
    [Tooltip("このHP割合以下になると発動（0〜1）")]
    public float triggerHPRatio = 0.3f;

    [Tooltip("回復量")]
    public float healAmount = 25f;

    [Header("=== 回復演出 ===")]
    [Tooltip("光の膨らみのスプライト（Common/Glow流用可）")]
    public Sprite glowSprite;

    [Tooltip("回復の波紋（リング）のスプライト（Common/ShockwaveRing流用可）")]
    public Sprite ringSprite;

    [Tooltip("上昇する光の粒のスプライト（Common/Glow流用可）")]
    public Sprite sparkleSprite;

    [Tooltip("回復演出の色（回復らしい緑系）")]
    public Color healColor = new Color(0.5f, 1f, 0.6f, 0.8f);

    [Tooltip("光の膨らみの直径")]
    public float glowSize = 1.4f;

    [Tooltip("波紋（リング）の直径")]
    public float ringSize = 1.8f;

    // 発動条件：HPが設定値以下
    protected override bool CheckCondition()
    {
        if (!CasterAlive) return false;

        // HPRatio = 現在HP / 最大HP（0〜1）
        return caster.HPRatio <= triggerHPRatio;
    }

    protected override void OnActivate()
    {
        if (!CasterAlive) return;

        caster.Heal(healAmount);

        // ★ 回復の演出（HealSkillより控えめ：とっさの自動発動なので）
        HealEffectHelper.PlayHealBurst(
            CasterPosition,
            glowSprite, ringSprite, sparkleSprite,
            healColor, glowSize, ringSize);
    }

    protected override string GetNotifyMessage()
        => $"💚 自動回復！ +{healAmount}HP";
}
