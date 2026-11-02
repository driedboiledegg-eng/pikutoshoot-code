using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// （DeadSkills.cs から分けた。Unity は MonoBehaviour のクラス名とファイル名が同じでないと Prefab に保存できない）
public class MarchOfTheDeadSkill : SkillBase
{
    protected override SkillCastFx.Motif CastMotif => SkillCastFx.Motif.Summon;
    public override bool PlayerUsesDuration => true;
    protected override EnemyPartsVisual.SkillPose EnemyPose => EnemyPartsVisual.SkillPose.Raise;
    protected override float DefaultEnemyWindup => 1.5f;
    protected override MagicCircleTextures.Style? CastCircle => MagicCircleTextures.Style.Rune;
    protected override Color SkillColor => new Color(0.55f, 0.3f, 0.8f, 0.95f);
    public GameObject skeletonPrefab;
    public float life = 12f;
    public int max = 10;
    readonly List<GameObject> raised = new List<GameObject>();

    protected override bool AIWantsToCast() { raised.RemoveAll(g => g == null); return raised.Count == 0 && NearestOpponent(10f) != null; }

    protected override void OnActivate()
    {
        if (skeletonPrefab == null) return;
        int n = Mathf.Clamp(Chapter11Field.EnemiesDiedThisBattle, 2, max);
        float dur = life * Dur(LevelData);
        for (int i = 0; i < n; i++)
        {
            Vector3 at = CasterPosition + new Vector3((i - (n - 1) * 0.5f) * 0.7f, IsEnemyCast ? -0.5f - (i % 2) * 0.6f : 0.6f + (i % 2) * 0.6f, 0f);
            if (!IsEnemyCast) { AllyBeast b = AllyBeast.Spawn(caster, skeletonPrefab, at, CalculateDamage(LevelData), dur, SkillColor); if (b != null) raised.Add(b.gameObject); }
            else
            {
                GameObject g = Instantiate(skeletonPrefab, at, Quaternion.identity);
                EnemyController ec = g.GetComponent<EnemyController>();
                if (ec != null) ec.isSummoned = true;
                raised.Add(g);
            }
            SkillParticles.Burst(at, SkillColor, 8, 2f, 0.4f, 0.1f);
        }
        CameraShake.Shake(0.1f, 0.3f);
    }

    public override void Describe(List<(string label, string value)> o, SkillLevelData lv, int level) { o.Add(("骸骨", $"倒れた敵の数（最大{max}）")); o.Add(("続く", Sec(life * Dur(lv)))); }
}
