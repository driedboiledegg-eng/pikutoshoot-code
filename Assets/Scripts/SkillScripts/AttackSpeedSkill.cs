using UnityEngine;
using System.Collections;

public class AttackSpeedSkill : AutoSkillBase
{
    [Header("=== 攻撃速度アップ設定 ===")]
    public float speedMultiplier = 0.5f;
    public float effectDuration = 10f;

    [Tooltip("発動フラッシュ・持続中のオーラを再生するコンポーネント。" +
             "このGameObjectに付けてここへ割り当てる")]
    public AttackSpeedEffectManager effectManager;

    private bool isEffectActive = false;

    protected override bool CheckCondition()
    {
        return !isEffectActive;
    }

    protected override void OnActivate()
    {
        StartCoroutine(ApplySpeedBoost());
    }

    IEnumerator ApplySpeedBoost()
    {
        isEffectActive = true;

        // ★ 使い手の攻撃を速くする（プレイヤー：全武器の溜め時間を縮める、敵：速さと攻撃力を上げる）
        if (CasterAlive)
            caster.BoostAttackSpeed(speedMultiplier, effectDuration, this);

        // ★ 発動フラッシュ＋持続中のオーラをまとめて再生
        if (effectManager != null && CasterAlive)
            effectManager.PlayBuff(CasterTransform, effectDuration);

        yield return new WaitForSeconds(effectDuration);

        isEffectActive = false;

        if (!IsEnemyCast)
            SkillBannerUI.ShowMessage(skillName + " の効果終了");
    }

    protected override string GetNotifyMessage()
        => $"攻撃速度上昇";
}