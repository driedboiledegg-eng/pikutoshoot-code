using UnityEngine;

// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
// ★ 限界突破できる回数の上限（2026-10-28。2026-11-09 に「レベルの上限」から「限界突破の回数」に変えた）
//   武器・スキル・アクセサリの level（1〜5）は「限界突破の段」。1＝突破0回、5＝突破4回。
//   限界突破は2章から（1章のボスを倒す＝FeatureUnlock.LimitBreak）。解放で1回、死神ショップで +1 ずつ（最大4回）。
//   上限は「解放したか＋死神ショップで買った回数 × 効果の量」から毎回計算する（セーブに別の値を持たない）。
//   上限より上の物（前のセーブで強化ずみ）はそのまま使える。もう突破できないだけ。
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
public static class LevelCaps
{
    public const int Base = 1;        // 突破0回＝段1
    public const int Max = 5;         // 突破4回＝段5
    public const int MaxBreaks = Max - Base;

    public static int Weapon => Cap(DeathShopItemData.EffectType.IncreaseWeaponLevelCap);
    public static int Skill => Cap(DeathShopItemData.EffectType.IncreaseSkillLevelCap);
    public static int Accessory => Cap(DeathShopItemData.EffectType.IncreaseAccessoryLevelCap);

    // 限界突破できる回数（0〜4）
    public static int Breaks(DeathShopItemData.EffectType type)
    {
        if (!FeatureUnlock.IsOpen(FeatureUnlock.Feature.LimitBreak)) return 0;
        return Mathf.Clamp(1 + Mathf.RoundToInt(DeathShopManager.SumEffect(type)), 0, MaxBreaks);
    }
    public static int WeaponBreaks => Breaks(DeathShopItemData.EffectType.IncreaseWeaponLevelCap);
    public static int SkillBreaks => Breaks(DeathShopItemData.EffectType.IncreaseSkillLevelCap);
    public static int AccessoryBreaks => Breaks(DeathShopItemData.EffectType.IncreaseAccessoryLevelCap);

    static int Cap(DeathShopItemData.EffectType type) => Base + Breaks(type);

    // 画面用：段（level）→「突破n」
    public static string BreakLabel(int level) => $"突破{Mathf.Max(0, level - 1)}";
}
