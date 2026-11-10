using UnityEngine;
using System.Collections.Generic;

// 装備中アクセサリの効果をゲーム内に反映するマネージャー
// mainシーンの空オブジェクトにアタッチする
public class AccessoryEffectManager : MonoBehaviour
{
    void Start()
    {
        ApplyAllAccessoryEffects();
    }

    // 装備中の全アクセサリ効果を反映する
    void ApplyAllAccessoryEffects()
    {
        if (InventoryManager.Instance == null) return;

        PlayerController player =
            FindObjectOfType<PlayerController>();
        WeaponBase[] weapons = FindObjectsOfType<WeaponBase>();

        // 各効果の合計値を計算する
        float totalAttack        = 0f;
        float totalDefense       = 0f;
        float totalHP            = 0f;
        float totalMaxMP         = 0f;
        float totalMPRecovery    = 0f;
        float totalAttackSpeed   = 0f; // チャージ時間短縮率
        float totalRangedSpeed   = 0f; // ★ 2026-10-28 遠距離の武器だけ
        float totalHealBoost     = 0f; // ★ 2026-10-29 受ける回復
        float totalCritRate      = 0f;
        float totalCritDamage    = 0f;
        float totalCooldown      = 0f; // CT短縮率
        float totalMPCostDown    = 0f; // MP消費削減率
        float totalGoldUp        = 0f; // ゴールド倍率加算分
        float totalDamageNullify = 0f; // ダメージ無効確率
        bool  hasFlameTrail      = false; // ★ 火の呪符フラグ

        // 装備中アクセサリを全部チェック
        int slotIndex = 0;
        foreach (AccessoryInventoryItem item in
            InventoryManager.Instance.AccessoryInventory)
        {
            if (!item.isEquipped) continue;
            if (item.accessoryData == null) continue;

            AccessoryLevelData lvData =
                item.accessoryData.GetLevelData(item.level);

            if (lvData == null) continue;

            // 基礎ステータスを加算（★ 2026-11-09 枠のレベルの倍率）
            float slotMul = SlotLevels.Mul(SlotLevels.Kind.Accessory, slotIndex++);
            totalAttack  += lvData.attackBonus * slotMul;
            totalDefense += lvData.defenseBonus * slotMul;
            totalHP      += lvData.hpBonus * slotMul;

            // このレベルまでの全特殊効果を取得
            List<AccessoryUniqueEffect> effects =
                item.accessoryData.GetAllEffects(item.level);

            foreach (AccessoryUniqueEffect effect in effects)
            {
                switch (effect.effectType)
                {
                    case AccessoryEffectType.AttackUp:
                        totalAttack += effect.effectValue;
                        break;
                    case AccessoryEffectType.DefenseUp:
                        totalDefense += effect.effectValue;
                        break;
                    case AccessoryEffectType.HPUp:
                        totalHP += effect.effectValue;
                        break;
                    case AccessoryEffectType.MaxMPUp:
                        totalMaxMP += effect.effectValue;
                        break;
                    case AccessoryEffectType.MPRecoveryUp:
                        totalMPRecovery += effect.effectValue;
                        break;
                    case AccessoryEffectType.AttackSpeedUp:
                        totalAttackSpeed += effect.effectValue;
                        break;
                    case AccessoryEffectType.RangedAttackSpeedUp:
                        totalRangedSpeed += effect.effectValue;
                        break;
                    case AccessoryEffectType.HealBoost:
                        totalHealBoost += effect.effectValue;
                        break;
                    case AccessoryEffectType.CriticalRateUp:
                        totalCritRate += effect.effectValue;
                        break;
                    case AccessoryEffectType.CriticalDamageUp:
                        totalCritDamage += effect.effectValue;
                        break;
                    case AccessoryEffectType.CooldownDown:
                        totalCooldown += effect.effectValue;
                        break;
                    case AccessoryEffectType.MPCostDown:
                        totalMPCostDown += effect.effectValue;
                        break;
                    case AccessoryEffectType.GoldUp:
                        totalGoldUp += effect.effectValue;
                        break;
                    case AccessoryEffectType.DamageNullifyChance:
                        totalDamageNullify += effect.effectValue;
                        break;
                    // ★ 火の呪符：フラグを立てるだけ（値は不要）
                    case AccessoryEffectType.FlameTrail:
                        hasFlameTrail = true;
                        break;
                }
            }
        }

        // ===== プレイヤーへの反映 =====
        if (player != null)
        {
            // ★ 攻撃力ボーナスをプレイヤーに反映
            player.attackBonus = totalAttack;

            // 防御力ボーナス
            player.defenseBonus = totalDefense;

            // 最大HPアップ
            if (totalHP > 0)
                player.maxHP += totalHP;

            // 最大MPアップ
            if (totalMaxMP > 0)
                player.maxMP += totalMaxMP;

            // MP回復速度アップ
            if (totalMPRecovery > 0)
                player.mpRecoveryPerSecond += totalMPRecovery;

            // ダメージ無効確率をセット
            player.damageNullifyChance = totalDamageNullify;

            // ★ 2026-10-29 受ける回復が増える（世界樹の若葉）
            player.healBoostBonus = totalHealBoost;

            Debug.Log($"[AccessoryEffect] 防御+{totalDefense} " +
                      $"HP+{totalHP} MP+{totalMaxMP} " +
                      $"MP回復+{totalMPRecovery} " +
                      $"無効確率{totalDamageNullify:P0}");
        }

        // ===== 武器への反映 =====
        // ★ 火の呪符：発射した弾に軌跡フラグをセットする仕組みを武器に伝える
        if (hasFlameTrail)
        {
            foreach (WeaponBase weapon in weapons)
                weapon.enableFlameTrail = true;
        }

        foreach (WeaponBase weapon in weapons)
        {
            // クリティカル率アップ
            if (totalCritRate > 0)
                weapon.criticalRate += totalCritRate;

            // クリティカル倍率アップ
            if (totalCritDamage > 0)
                weapon.criticalMultiplier += totalCritDamage;

            // 攻撃速度アップ（チャージ時間を短縮）
            if (totalAttackSpeed > 0)
                weapon.chargingDuration *=
                    (1f - totalAttackSpeed);
            if (totalRangedSpeed > 0 && weapon.weaponData != null && weapon.weaponData.moveType == WeaponMoveType.Ranged)
                weapon.chargingDuration *= (1f - totalRangedSpeed);
        }

        // ===== GameManagerへの反映 =====
        if (GameManager.Instance != null && totalGoldUp > 0)
        {
            GameManager.Instance.goldMultiplier =
                1f + totalGoldUp;
            Debug.Log($"[AccessoryEffect] ゴールド倍率:" +
                      $"{GameManager.Instance.goldMultiplier}");
        }

        Debug.Log("[AccessoryEffect] 全アクセサリ効果を反映しました！");
    }
}