using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// （SpiritSkills.cs から分けた。Unity は MonoBehaviour のクラス名とファイル名が同じでないと Prefab に保存できない）
public class SpiritSummonSkill : SkillBase
{
    protected override SkillCastFx.Motif CastMotif => SkillCastFx.Motif.Summon;
    public override bool PlayerUsesDuration => true;
    protected override EnemyPartsVisual.SkillPose EnemyPose => EnemyPartsVisual.SkillPose.Raise;
    protected override MagicCircleTextures.Style? CastCircle => MagicCircleTextures.Style.Rune;
    protected override Color SkillColor => new Color(1f, 0.6f, 0.3f, 0.95f);
    public GameObject spiritPrefab;
    public float life = 15f;
    public int maxAlive = 3;
    readonly List<GameObject> summoned = new List<GameObject>();

    protected override bool AIWantsToCast() { summoned.RemoveAll(g => g == null); return summoned.Count < maxAlive && NearestOpponent(9f) != null; }

    protected override void OnActivate()
    {
        if (spiritPrefab == null) return;
        float dur = life * Dur(LevelData);
        int n = 1;
        if (!IsEnemyCast && player != null && player.HPRatio > 0.3f) { player.PayHP(player.MaxHP * 0.1f); n = 2; }
        if (currentLevel >= 5) n++;
        for (int i = 0; i < n; i++)
        {
            Vector3 p = CasterPosition + new Vector3((i - (n - 1) * 0.5f) * 0.9f, IsEnemyCast ? -0.4f : 0.6f, 0f);
            if (!IsEnemyCast) AllyBeast.Spawn(caster, spiritPrefab, p, CalculateDamage(LevelData), dur, SkillColor);
            else
            {
                GameObject g = Object.Instantiate(spiritPrefab, p, Quaternion.identity);
                EnemyController ec = g.GetComponent<EnemyController>();
                if (ec != null) ec.isSummoned = true;
                summoned.Add(g);
            }
            SkillParticles.Burst(p, SkillColor, 10, 2f, 0.4f, 0.1f);
        }
    }

    public override void Describe(List<(string label, string value)> o, SkillLevelData lv, int level) { o.Add(("精霊", $"1体（HP10%を払うと2体）・{Sec(life * Dur(lv))}")); }
}
