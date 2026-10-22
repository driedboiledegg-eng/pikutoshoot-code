using UnityEngine;

// ★ 村長：号令（2026-10-22）
//   周りの味方の攻撃と速さを上げる（8秒）
//   敵が使う：周りの敵が強くなる（村長を先に倒す理由）
//   プレイヤーが使う：自分の武器が速く・強くなる
//   Lv3：時間+3秒　Lv5：かかった味方の受けるダメージ−20%
public class RallySkill : SkillBase
{

    // ★ 敵が使う時の「ため」とモーション
    protected override EnemyPartsVisual.SkillPose EnemyPose => EnemyPartsVisual.SkillPose.Raise;
    protected override float DefaultEnemyWindup => 0.7f;
    [Header("=== 号令 ===")]
    [Tooltip("届く半径（敵が使う時。レベルの rangeMultiplier を掛ける）")]
    public float radius = 4f;
    [Tooltip("続く時間（秒）")]
    public float duration = 8f;
    [Tooltip("攻撃力の倍率")]
    public float powerMultiplier = 1.3f;
    [Tooltip("速さの倍率（敵：移動、プレイヤー：武器の攻撃）")]
    public float speedMultiplier = 1.3f;
    public Color color = new Color(1f, 0.55f, 0.2f, 0.8f);

    protected override void OnActivate()
    {
        SkillLevelData lv = LevelData;
        float r = radius * (lv != null ? lv.rangeMultiplier : 1f);
        float d = (duration + (currentLevel >= 3 ? 3f : 0f)) * (lv != null ? lv.durationMultiplier : 1f);
        float taken = currentLevel >= 5 ? 0.8f : 1f;

        Vector3 pos = CasterPosition;
        SkillFx.Burst(pos, 0.5f, r * 2f, color, 0.6f);
        SkillFx.Burst(pos, 0.3f, r * 1.3f, SkillFx.A(color, 0.5f), 0.45f);

        foreach (Component ally in SkillEffects.AlliesIn(caster, pos, r))
        {
            SkillStatus.Of(ally).Add(d, speed: speedMultiplier, power: powerMultiplier, damageTaken: taken);
            SkillFx.Burst(SkillEffects.PosOf(ally), 0.3f, 1.2f, color, 0.5f, SkillFx.Glow);
            if (ally is EnemyController e) RallyGlow.Attach(e.transform, d, color);
        }
        if (!IsEnemyCast && CasterAlive) RallyGlow.Attach(CasterTransform, d, color);
    }
}
