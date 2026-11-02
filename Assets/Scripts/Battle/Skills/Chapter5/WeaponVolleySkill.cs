using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// ★ 5章：剣術一斉攻撃・一斉射撃（門下生。2026-11-02。自動）
//   近接（Melee）：近くに相手が count 体以上いる時、近接の武器が射程・間隔を無視して一斉に1回攻撃
//   遠距離（Ranged）：奥（farFrom より遠く）に相手が count 体以上いる時、遠距離の武器が一斉に1回撃つ
//   敵が使うと、周りの仲間の同じ種類の武器が一斉に攻める（守りの武器で受ける）
//   Lv3：ダメージ×1.3　Lv5：2回
public class WeaponVolleySkill : AutoSkillBase
{
    public enum Mode { Melee, Ranged }
    protected override Color SkillColor => new Color(1f, 0.85f, 0.5f, 0.9f);
    protected override MagicCircleTextures.Style? CastCircle => MagicCircleTextures.Style.Star;
    protected override EnemyPartsVisual.SkillPose EnemyPose => EnemyPartsVisual.SkillPose.Raise;
    protected override float DefaultEnemyWindup => 0.5f;

    public Mode mode = Mode.Melee;
    public int count = 3;
    public float nearRadius = 3f;
    public float farFrom = 4f;
    public float allyRadius = 5f;

    int Opponents()
    {
        int n = 0;
        Vector3 c = CasterPosition;
        foreach (Component t in SkillEffects.OpponentsIn(caster, c, 12f))
        {
            float d = Vector2.Distance(c, t.transform.position);
            if (mode == Mode.Melee ? d <= nearRadius : d >= farFrom) n++;
        }
        return n;
    }

    protected override bool CheckCondition() => Opponents() >= count;
    protected override bool AIWantsToCast() => IsEnemyCast ? NearestOpponent(9f) != null : Opponents() >= count;

    protected override void OnActivate()
    {
        float mul = currentLevel >= 3 ? 1.3f : 1f;
        int times = currentLevel >= 5 ? 2 : 1;
        StartCoroutine(IsEnemyCast ? EnemyVolley(times) : PlayerVolley(mul, times));
    }

    IEnumerator PlayerVolley(float mul, int times)
    {
        for (int round = 0; round < times; round++)
        {
            if (round > 0) yield return new WaitForSeconds(0.5f);
            WeaponSlotManager slots = WeaponSlotManager.Instance;
            if (slots == null) yield break;
            foreach (WeaponBase w in new List<WeaponBase>(slots.ActiveWeapons))
            {
                if (w == null || w.weaponType == WeaponType.Defense) continue;
                if ((mode == Mode.Melee) != w.IsMeleeWeapon) continue;
                EnemyController target = Nearest(w.transform.position);
                if (target == null) break;
                if (w.IsMeleeWeapon)
                {
                    float damage = w.AllOutDamage(out bool crit) * mul;
                    Vector2 dir = target.transform.position - w.transform.position;
                    target.TakeDamage(damage, w.defenseBreakRate, crit, w.element);
                    target.OnMeleeHit(dir, crit, 1.5f);
                    MeleeImpactEffect.PlaySlash(target.transform.position + Vector3.up * 0.15f, dir, w.element, crit);
                    Chapter4Runner.Line(w.transform.position, target.transform.position, SkillColor, 0.05f, 0.15f);
                }
                else
                {
                    SkillFx.Burst(w.transform.position, 0.2f, 1f, SkillColor, 0.25f);
                    w.AllOutFire(target.gameObject, mul);
                }
                yield return new WaitForSeconds(0.05f);
            }
        }
    }

    IEnumerator EnemyVolley(int times)
    {
        for (int round = 0; round < times; round++)
        {
            if (round > 0) yield return new WaitForSeconds(0.5f);
            foreach (EnemyController e in new List<EnemyController>(EnemyController.Active))
            {
                if (e == null || e.IsDeadNow || e.IsCharmed) continue;
                if (Vector2.Distance(e.transform.position, CasterPosition) > allyRadius) continue;
                if (mode == Mode.Melee)
                    foreach (EnemyMeleeWeapon mw in e.GetComponentsInChildren<EnemyMeleeWeapon>()) mw.AllOutStrike();
                else
                    foreach (EnemyWeapon rw in e.GetComponentsInChildren<EnemyWeapon>()) rw.AllOutFire();
                SkillFx.Burst(e.transform.position, 0.2f, 1.2f, SkillColor, 0.25f);
                yield return new WaitForSeconds(0.05f);
            }
        }
    }

    static EnemyController Nearest(Vector3 from)
    {
        EnemyController best = null; float bd = float.MaxValue;
        foreach (EnemyController e in EnemyController.Active)
        {
            if (e == null || e.IsDeadNow || e.IsCharmed) continue;
            float d = Vector2.Distance(from, e.transform.position);
            if (d < bd) { bd = d; best = e; }
        }
        return best;
    }

    public override void Describe(List<(string label, string value)> o, SkillLevelData lv, int level)
    {
        o.Add((mode == Mode.Melee ? "近くに" : "奥に", $"{count}体以上で"));
        o.Add(("威力", Mul(level >= 3 ? 1.3f : 1f)));
        if (level >= 5) o.Add(("回数", "2回"));
    }
}
