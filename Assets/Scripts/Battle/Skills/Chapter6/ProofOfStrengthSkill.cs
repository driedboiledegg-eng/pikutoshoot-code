using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// （LeaderSkills.cs から分けた。Unity は MonoBehaviour のクラス名とファイル名が同じでないと Prefab に保存できない）
//   実力の証明（ProofOfStrength）：seconds 秒、敵を倒すたびに攻撃 +5%（最大10回）。敵が使うと、その間に倒れた仲間の数だけ強くなる
//   影縫い（ShadowStitch）：狙った所の範囲の敵を seconds 秒その場に縫い止める（動けないが攻撃はする）。プレイヤーが受けると武器が遅くなる
//   正義の執行（ExecutionOfJustice）：seconds 秒、HPが半分以下の敵へのダメージ×2
//   少数精鋭（EliteFew・常時）：装備している武器が3本以下なら攻撃 ×1.2（敵はいつも）
public class ProofOfStrengthSkill : SkillBase
{
    public override void CollectHighlights(List<Component> into) => AddPlayerWeapons(into);
    protected override SkillCastFx.Motif CastMotif => SkillCastFx.Motif.Rage;
    public override bool PlayerUsesDuration => true;
    protected override EnemyPartsVisual.SkillPose EnemyPose => EnemyPartsVisual.SkillPose.Rage;
    protected override MagicCircleTextures.Style? CastCircle => MagicCircleTextures.Style.Star;
    protected override Color SkillColor => new Color(1f, 0.35f, 0.3f, 0.9f);
    public float seconds = 10f;
    public float perKill = 0.05f;
    public int maxStacks = 10;
    int stacks; float until; bool hooked;

    protected override void OnActivate()
    {
        float dur = seconds * Dur(LevelData);
        stacks = 0; until = Time.time + dur;
        if (!hooked) { Chapter6Field.EnemyDied += OnDied; hooked = true; }
        StartCoroutine(Hold(dur));
    }

    void OnDied(EnemyController e)
    {
        if (Time.time >= until || !CasterAlive || stacks >= maxStacks) return;
        if (IsEnemyCast == (e != null && e.CompareTag("Enemy")) == false) { }   // 敵が使う時は仲間が倒れた数、プレイヤーは倒した数（どちらも敵が倒れた数）
        stacks++;
        SkillParticles.Burst(CasterPosition + Vector3.up * 0.5f, SkillColor, 4 + stacks, 2f, 0.4f, 0.09f);
    }

    IEnumerator Hold(float dur)
    {
        Component t = caster != null ? caster.Transform : null;
        while (Time.time < until && t != null)
        {
            SkillStatus.Of(t).Keep(this, 0.35f, power: 1f + perKill * (currentLevel >= 5 ? 1.5f : 1f) * stacks);
            yield return new WaitForSeconds(0.25f);
        }
    }

    protected override void OnDestroy() { base.OnDestroy(); if (hooked) Chapter6Field.EnemyDied -= OnDied; }

    public override void Describe(List<(string label, string value)> o, SkillLevelData lv, int level)
    {
        o.Add(("倒すたび", $"攻撃+{perKill * (level >= 5 ? 1.5f : 1f) * 100f:0}%（{maxStacks}回まで）"));
        o.Add(("続く", Sec(seconds * Dur(lv))));
    }
}
