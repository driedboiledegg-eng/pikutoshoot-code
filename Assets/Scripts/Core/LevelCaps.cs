using UnityEngine;

// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
// ★ 強化できるレベルの上限（2026-10-28）
//   武器・スキル・アクセサリは、はじめ Lv3 まで。死神ショップで、それぞれ別に上限を上げる（最大 Lv5）。
//   レベルの上がった装備はとても強いので、すぐに簡単になりすぎないようにするため。
//   上限は「死神ショップで買った回数 × 効果の量」から毎回計算する（セーブに別の値を持たない）。
//   上限より上の物（前のセーブで強化ずみ）はそのまま使える。もう強化できないだけ。
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
public static class LevelCaps
{
    public const int Base = 3;
    public const int Max = 5;

    public static int Weapon => Cap(DeathShopItemData.EffectType.IncreaseWeaponLevelCap);
    public static int Skill => Cap(DeathShopItemData.EffectType.IncreaseSkillLevelCap);
    public static int Accessory => Cap(DeathShopItemData.EffectType.IncreaseAccessoryLevelCap);

    static int Cap(DeathShopItemData.EffectType type)
        => Mathf.Clamp(Base + Mathf.RoundToInt(DeathShopManager.SumEffect(type)), 1, Max);
}
