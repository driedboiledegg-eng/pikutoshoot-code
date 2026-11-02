using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// （DeadSkills.cs から分けた。Unity は MonoBehaviour のクラス名とファイル名が同じでないと Prefab に保存できない）
public class RequiemBellSkill : SkillBase
{
    public override void CollectHighlights(List<Component> into) { foreach (Component c in SkillEffects.OpponentsIn(caster, CasterPosition, LeveledRadius(radius))) into.Add(c); }
    protected override SkillCastFx.Motif CastMotif => SkillCastFx.Motif.Holy;
    public override bool PlayerUsesRange => true;
    protected override EnemyPartsVisual.SkillPose EnemyPose => EnemyPartsVisual.SkillPose.Raise;
    protected override MagicCircleTextures.Style? CastCircle => MagicCircleTextures.Style.Holy;
    protected override Color SkillColor => new Color(0.85f, 0.9f, 1f, 0.95f);
    public float radius = 5f;
    public Sprite bellSprite;

    protected override void OnActivate()
    {
        float r = LeveledRadius(radius);
        Vector3 p = CasterPosition;
        float damage = CalculateDamage(LevelData);
        SkillFx.Burst(p, 0.5f, r * 2.2f, SkillColor, 0.6f, bellSprite != null ? bellSprite : SkillFx.Glow);
        Sound.PlayFirst("bell", Sound.SkillCast, 1f);
        if (!IsEnemyCast)
        {
            for (int i = Soul.all.Count - 1; i >= 0; i--) if (Soul.all[i] != null && Vector2.Distance(Soul.all[i].transform.position, p) <= r) Soul.all[i].Shatter(true);
            foreach (EnemyController e in new List<EnemyController>(EnemyController.Active))
            {
                if (e == null || e.IsDeadNow || Vector2.Distance(e.transform.position, p) > r) continue;
                if (e.isSummoned && !SkillEffects.IsBoss(e)) e.TakeDamage(e.maxHP * 2f, 1f, false, WeaponElement.Magic);   // 呼び出された物・骸骨は消える
                else e.TakeDamage(damage, 0f, false, WeaponElement.Magic);
            }
            foreach (GameObject d in GameObject.FindGameObjectsWithTag("Enemy"))
                if (d != null && d.GetComponent<SkillDecoy>() != null && Vector2.Distance(d.transform.position, p) <= r) d.GetComponent<SkillDecoy>().Absorb();
            return;
        }
        // 敵が使う：こちらの呼び出し・おとりが消え、少し傷つく
        foreach (GameObject a in GameObject.FindGameObjectsWithTag("AllyUnit")) if (a != null && Vector2.Distance(a.transform.position, p) <= r) Destroy(a);
        foreach (Component c in SkillEffects.OpponentsIn(caster, p, r)) SkillEffects.Damage(c, damage);
    }

    public override void Describe(List<(string label, string value)> o, SkillLevelData lv, int level) { o.Add(("範囲", $"{radius * Rng(lv):0.#}")); o.Add(("消す", "魂・分身・呼び出し")); }
}
