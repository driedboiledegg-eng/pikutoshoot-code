using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// （DragonSkills.cs から分けた。Unity は MonoBehaviour のクラス名とファイル名が同じでないと Prefab に保存できない）
//   竜の息（DragonBreath）：狙った向きの扇に炎。当たった相手は燃え、大きい敵ほど長く燃える（巨大生物は3倍）
//   竜の大息（GreatDragonBreath）：竜の息の上位。画面の半分を焼き、燃やす（扇がとても広い）
//   巨獣の行進（MarchOfGiants）：巨大生物の影が画面をゆっくり横切り、通った相手全部に大ダメージ
public class DragonBreathSkill : DragSkillBase
{
    public override void CollectHighlights(List<Component> into)
    {
        Vector2 d;
        if (!AimPreviewDirection(out d)) { Transform t = NearestOpponent(); d = t != null ? (Vector2)(t.position - CasterPosition) : Vector2.up; }
        d.Normalize();
        foreach (Component c in SkillEffects.OpponentsIn(caster, CasterPosition, LeveledRadius(range))) if (InCone(c.transform.position, d)) into.Add(c);
    }
    protected override SkillCastFx.Motif CastMotif => SkillCastFx.Motif.Rage;
    public override bool PlayerUsesRange => true;
    protected override EnemyPartsVisual.SkillPose EnemyPose => EnemyPartsVisual.SkillPose.Howl;
    protected override float DefaultEnemyWindup => 1.0f;
    protected override MagicCircleTextures.Style? CastCircle => MagicCircleTextures.Style.Star;
    protected override Color SkillColor => new Color(1f, 0.5f, 0.2f, 0.95f);
    public float range = 5f;
    public float halfAngle = 35f;
    public float burnSeconds = 3f;
    public Sprite coneSprite;

    bool InCone(Vector3 p, Vector2 d)
    {
        Vector2 rel = p - CasterPosition;
        return rel.magnitude <= LeveledRadius(range) && Vector2.Angle(d, rel) <= halfAngle;
    }
    public override void ShowAimPreview(bool on)
    {
        if (!on || !CasterAlive) { base.ShowAimPreview(false); return; }
        Transform t = NearestOpponent();
        Vector2 d = t != null ? (Vector2)(t.position - CasterPosition) : Vector2.up;
        AimPreview.ShowLane(CasterTransform, d, LeveledRadius(range), Mathf.Tan(halfAngle * Mathf.Deg2Rad) * LeveledRadius(range));
    }
    public override void UpdateAimPreview(Vector2 screenDirection) { if (screenDirection.sqrMagnitude > 4f) AimPreview.SetDirection(screenDirection); }
    protected override bool AIWantsToCast() => NearestOpponent(range) != null;

    protected override void OnActivate()
    {
        float damage = CalculateDamage(LevelData);
        Vector2 dir = fireDirection.sqrMagnitude > 0.0001f ? fireDirection.normalized : Vector2.up;
        float r = LeveledRadius(range);
        StartCoroutine(Flames(dir, r));
        foreach (Component c in SkillEffects.OpponentsIn(caster, CasterPosition, r))
        {
            if (!InCone(c.transform.position, dir)) continue;
            SkillEffects.Damage(c, damage);
            bool big = c is EnemyController e && Chapter9Hits.IsBig(e);
            float burn = burnSeconds * (big ? 3f : 1f) * (currentLevel >= 5 ? 1.3f : 1f);
            Chapter9Burn(c, burn, damage * 0.1f);
        }
    }

    static void Chapter9Burn(Component c, float seconds, float tick)
    {
        // 5章の「燃える」を使う（回復が効かなくなる）
        WeaponData d = ScriptableObject.CreateInstance<WeaponData>();
        d.burnSeconds = seconds;
        if (c is EnemyController e) Chapter5Hits.OnHitEnemy(d, e, tick / 0.15f, null, e.transform.position, WeaponElement.Magic);
        else if (c is PlayerController p) Chapter5Hits.OnHitPlayer(d, p, tick / 0.08f, null);
        Object.Destroy(d);
    }

    IEnumerator Flames(Vector2 dir, float r)
    {
        Vector3 from = CasterPosition;
        for (int i = 0; i < 12; i++)
        {
            float k = (i + 1) / 12f;
            float a = Random.Range(-halfAngle, halfAngle) * Mathf.Deg2Rad;
            Vector2 d = new Vector2(dir.x * Mathf.Cos(a) - dir.y * Mathf.Sin(a), dir.x * Mathf.Sin(a) + dir.y * Mathf.Cos(a));
            SkillFx.Burst(from + (Vector3)(d * r * k), 0.3f, 0.8f + k * 1.2f, SkillColor, 0.35f, coneSprite != null && i == 0 ? coneSprite : SkillFx.Glow);
            SkillParticles.Burst(from + (Vector3)(d * r * k), SkillColor, 6, 2f, 0.4f, 0.12f, 1f);
            yield return new WaitForSeconds(0.03f);
        }
    }

    public override void Describe(List<(string label, string value)> o, SkillLevelData lv, int level)
    {
        o.Add(("届く", $"{range * Rng(lv):0.#}・扇{halfAngle * 2f:0}°")); o.Add(("燃える", $"{Sec(burnSeconds)}（大きい敵は3倍）"));
    }
}
