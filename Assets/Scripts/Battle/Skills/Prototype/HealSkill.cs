using UnityEngine;

public class HealSkill : SkillBase
{
    protected override SkillCastFx.Motif CastMotif => SkillCastFx.Motif.Holy;   // ★ 2026-10-28 ための演出
    [Header("=== 回復演出 ===")]
    [Tooltip("光の膨らみのスプライト（Common/Glow流用可）")]
    public Sprite glowSprite;

    [Tooltip("回復の波紋（リング）のスプライト（Common/ShockwaveRing流用可）")]
    public Sprite ringSprite;

    [Tooltip("上昇する光の粒のスプライト（Common/Glow流用可）")]
    public Sprite sparkleSprite;

    [Tooltip("回復演出の色（回復らしい緑系）")]
    public Color healColor = new Color(0.4f, 1f, 0.5f, 0.85f);

    [Tooltip("光の膨らみの直径")]
    public float glowSize = 1.8f;

    [Tooltip("波紋（リング）の直径")]
    public float ringSize = 2.4f;

    // OnActivate はSkillBaseのTryActivate()から呼ばれる
    protected override void OnActivate()
    {
        // レベルデータを取得
        float healAmount = 0f;

        if (skillData != null)
        {
            SkillLevelData lvData =
                skillData.GetLevelData(currentLevel);
            // 基礎回復量 + 最大HPの参照率分を計算
            healAmount = CalculateHeal(lvData);
        }
        else
        {
            // skillDataが未設定の場合はSkillBaseのeffectValueを使う
            healAmount = 30f;
        }

        // ★ 使い手を回復する。敵が使う時は「誰に使うか」で周りの仲間も回復する
        //   回復量は使い手の最大HPで決める（以前の敵のスキルと同じ）
        float allyRadius = 2f * (LevelData != null ? LevelData.rangeMultiplier : 1f);
        float look = IsEnemyCast ? 0.7f : 1f; // 敵は少し小さく
        foreach (ISkillCaster target in SupportedAllies(allyRadius))
        {
            target.Heal(healAmount);

            // ★ 回復の演出（光の膨らみ・波紋・上昇する光の粒）
            HealEffectHelper.PlayHealBurst(
                target.Position,
                glowSprite, ringSprite, sparkleSprite,
                healColor, glowSize * look, ringSize * look);
        }

        Debug.Log($"💚 回復！ +{healAmount:F0}HP（Lv{currentLevel}）");
    }
}
