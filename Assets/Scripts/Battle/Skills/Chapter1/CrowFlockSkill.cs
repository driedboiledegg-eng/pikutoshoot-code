using UnityEngine;
using System.Collections.Generic;

// ★ 鴉：黒羽の群れ（2026-10-22）自動で発動
//   近くに相手がいると、鴉が飛び出して近い相手をつつく（少しダメージ＋2秒遅くする）
//   Lv3：鴉+2　Lv5：つつかれた相手は受けるダメージ+10%（3秒）
public class CrowFlockSkill : AutoSkillBase
{
    public override SkillChannel Channels => SkillChannel.Damage | SkillChannel.Status;   // ★ 2026-11-13 紋の経路

    protected override SkillCastFx.Motif CastMotif => SkillCastFx.Motif.Summon;   // ★ 2026-10-28 ための演出

    // ★ 敵が使う時の「ため」とモーション
    protected override EnemyPartsVisual.SkillPose EnemyPose => EnemyPartsVisual.SkillPose.Spread;
    protected override float DefaultEnemyWindup => 0.6f;
    protected override MagicCircleTextures.Style? CastCircle => MagicCircleTextures.Style.Rune;
    protected override Color SkillColor => new Color(0.55f, 0.35f, 0.8f, 0.9f);
    [Header("=== 黒羽の群れ ===")]
    public int crowCount = 3;
    [Tooltip("この距離に相手がいると飛び出す")]
    public float triggerRange = 6f;
    [Tooltip("遅くする倍率と時間（2026-11-13 0.6×2秒 → 0.5×3秒。ダメージより「遅くする」役）")]
    public float slowMultiplier = 0.5f;
    public float slowDuration = 3f;
    // ★ 2026-11-13 つつかれた相手が3秒間受けるダメージ：Lv1 から +10%、Lv5 で +20%（前は Lv5 だけ +10%）
    static float TakenMul(int level) => level >= 5 ? 1.2f : 1.1f;
    [Tooltip("小さな鴉の絵（鴉の組み上げた姿）")]
    public Sprite crowSprite;
    public float crowSize = 0.5f;

    protected override bool CheckCondition() => NearestOpponent(AutoNear(triggerRange)) != null;   // ★ 2026-11-13 紋「気配」

    protected override void OnActivate()
    {
        SkillLevelData lv = LevelData;
        float damage = lv != null ? CalculateDamage(lv) : 6f;
        int count = crowCount + (currentLevel >= 3 ? 2 : 0);

        // 近い相手から順に、1羽ずつ割り当てる（相手が少なければ同じ相手に何羽も）
        List<Component> targets = SkillEffects.OpponentsIn(caster, CasterPosition, triggerRange);
        Vector3 from = CasterPosition;
        targets.Sort((a, b) => Vector2.Distance(from, SkillEffects.PosOf(a)).CompareTo(Vector2.Distance(from, SkillEffects.PosOf(b))));
        if (targets.Count == 0) return;

        for (int i = 0; i < count; i++)
        {
            GameObject obj = new GameObject("Crow_Auto");
            obj.transform.position = from + Vector3.up * 0.3f + (Vector3)(Random.insideUnitCircle * 0.25f); // 体から飛び立つ
            CrowPeck crow = obj.AddComponent<CrowPeck>();
            crow.Setup(caster, targets[i % targets.Count], damage, slowMultiplier, slowDuration,
                TakenMul(currentLevel), crowSprite, crowSize, delay: i * 0.2f);
        }
    }

    public override void Describe(List<(string label, string value)> o, SkillLevelData lv, int level)
    {
        o.Add(("鴉", $"{crowCount + (level >= 3 ? 2 : 0)}羽"));
        o.Add(("届く", $"{triggerRange:0.#}以内の相手"));
        o.Add(("遅くする", $"{Mul(slowMultiplier)}・{Sec(slowDuration)}"));
        o.Add(("つつかれた相手", $"受けるダメージ+{Mathf.RoundToInt((TakenMul(level) - 1f) * 100f)}%・3秒"));
    }
}
