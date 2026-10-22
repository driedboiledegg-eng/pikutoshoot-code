using UnityEngine;

// ★ 狐：化かし（2026-10-22）
//   使い手の分身（おとり）を少し離れた所に出す（5秒）
//   プレイヤーが使う：近くの敵は分身へ寄っていく（敵の群れを引きはがす）
//   敵が使う：狐が増えて見え、プレイヤーの武器が分身も狙う
//   Lv3：分身+1　Lv5：分身が消える時に小さく爆ぜる
public class FoxTrickSkill : SkillBase
{

    // ★ 敵が使う時の「ため」とモーション
    protected override EnemyPartsVisual.SkillPose EnemyPose => EnemyPartsVisual.SkillPose.Puff;
    protected override float DefaultEnemyWindup => 0.5f;
    protected override MagicCircleTextures.Style? CastCircle => MagicCircleTextures.Style.Rune;
    protected override Color SkillColor => new Color(1f, 0.75f, 0.45f, 0.9f);
    [Header("=== 化かし ===")]
    public int decoyCount = 2;
    [Tooltip("分身が残る時間（秒。レベルの durationMultiplier を掛ける）")]
    public float lifetime = 5f;
    [Tooltip("分身を出す距離（プレイヤー）")]
    public float playerSpawnDistance = 2.5f;
    [Tooltip("分身を出す距離（敵）")]
    public float enemySpawnDistance = 1.2f;
    [Tooltip("プレイヤーの分身が敵を引き寄せる半径")]
    public float attractRadius = 6f;

    protected override void OnActivate()
    {
        SkillLevelData lv = LevelData;
        float life = lifetime * (lv != null ? lv.durationMultiplier : 1f);
        int count = decoyCount + (currentLevel >= 3 ? 1 : 0);
        float pop = currentLevel >= 5 ? (lv != null ? CalculateDamage(lv) : 15f) : 0f;
        float dist = IsEnemyCast ? enemySpawnDistance : playerSpawnDistance;
        float speed = 0f;
        if (caster is EnemySkillCaster ec && ec.Enemy != null) speed = ec.Enemy.moveSpeed;

        Vector3 pos = CasterPosition;
        float start = Random.Range(0f, 360f);
        for (int i = 0; i < count; i++)
        {
            float a = (start + 360f / count * i) * Mathf.Deg2Rad;
            Vector3 p = pos + new Vector3(Mathf.Cos(a), Mathf.Sin(a)) * dist;
            SkillDecoy.Spawn(caster, pos, p, life, attractRadius, speed, pop);
        }
        // 煙の「ぼん」（本体から）
        SkillFx.Burst(pos, 0.4f, 2.2f, new Color(1f, 1f, 1f, 0.7f), 0.5f, SkillFx.Glow);
        SkillFx.Burst(pos, 0.3f, 2.6f, new Color(1f, 0.85f, 0.6f, 0.6f), 0.5f);
        SkillParticles.Burst(pos + Vector3.up * 0.3f, new Color(0.9f, 0.9f, 0.95f, 0.6f), 30, 2.5f, 0.9f, 0.3f, -0.2f);
    }
}
