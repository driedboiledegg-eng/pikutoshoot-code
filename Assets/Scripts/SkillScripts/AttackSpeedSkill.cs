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
    private float[] originalCooldowns;

    // ✅ WeaponOrbit → WeaponBase に変更
    private WeaponBase[] weapons;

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

        // ✅ WeaponBase として取得
        weapons = FindObjectsOfType<WeaponBase>();
        originalCooldowns = new float[weapons.Length];

        // 全武器のチャージ時間を短縮
        for (int i = 0; i < weapons.Length; i++)
        {
            originalCooldowns[i] = weapons[i].chargingDuration;
            weapons[i].chargingDuration *= speedMultiplier;
        }

        Debug.Log($"⚡ 攻撃速度アップ！{effectDuration}秒間");

        // ★ 発動フラッシュ＋持続中のオーラをまとめて再生
        if (effectManager != null && player != null)
            effectManager.PlayBuff(player.transform, effectDuration);

        yield return new WaitForSeconds(effectDuration);

        // 元に戻す
        for (int i = 0; i < weapons.Length; i++)
        {
            if (weapons[i] != null)
                weapons[i].chargingDuration = originalCooldowns[i];
        }

        isEffectActive = false;

        SkillBannerUI.ShowMessage(skillName + " の効果終了");
    }

    protected override string GetNotifyMessage()
        => $"攻撃速度上昇";
}