using UnityEngine;

// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
// ★ 章をクリアするごとの強化（2026-10-31。死神ショップとは別。docs/MASTER_PLAN.md「敵の強さの伸び方」）
//   クリアした章（大陸のステージを全部クリア）1つごとに、最大HP・最大MP・スキルコストの上限・攻撃力が上がる。
//   保存はせず、受け取った「踏破」の実績の数から毎回計算する（2026-11-30。Achievements）
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
public static class ChapterClearBonus
{
    public const int HpPerChapter = 40;   // 2026-10-31 プレイヤーのHPを2倍（200→400）にしたので +20 → +40
    public const int MpPerChapter = 5;
    public const int SkillCostPerChapter = 5;   // ★ 2026-12-08 4 → 5（土台を 40 → 24 に下げた分、後半で追いつく。12章の前で 79）
    public const float AttackRatePerChapter = 0.04f;   // 攻撃力 +4%（足し算。12章の前で +44%）

    // ★ 2026-11-30 実績の「踏破」を受け取った数で数える（以前はクリアした章の数。自動で入っていた）。デバッグで章を決めている時は前のまま
    public static int Chapters => StorySettings.Instance.debugOverride ? StoryProgress.ClearedChapters : Achievements.ClaimedChapters;

    public static int Hp => HpPerChapter * Chapters;
    public static int Mp => MpPerChapter * Chapters;
    public static int SkillCost => SkillCostPerChapter * Chapters;
    public static float AttackMultiplier => 1f + AttackRatePerChapter * Chapters;
    // ★ 2026-12-08 プレイヤーの攻撃の倍率＝章クリアの分＋亡者の市の「基礎攻撃力アップ」（1 回 +3%。足し算）。武器もスキルも、この倍率が掛かった攻撃力から
    public static float PlayerAttackRate => AttackMultiplier + DeathShopManager.SumEffect(DeathShopItemData.EffectType.BaseAttackUp);

    // 知らせのカードの本文（n 章分）
    public static string Describe(int n)
    {
        return $"最大HP +{HpPerChapter * n}\n最大MP +{MpPerChapter * n}\n" +
               $"スキルコストの上限 +{SkillCostPerChapter * n}\n攻撃力 +{Mathf.RoundToInt(AttackRatePerChapter * 100f * n)}%";
    }
}
