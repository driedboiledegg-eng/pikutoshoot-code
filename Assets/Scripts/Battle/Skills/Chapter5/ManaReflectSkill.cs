using System.Collections.Generic;
using UnityEngine;

// ★ 5章：魔力反射（反射の研究者。2026-11-02。自動）
//   近づく相手の魔法の弾を1発、跳ね返す（自分の弾になって相手へ飛ぶ）。敵が使うと、こちらの魔法の弾が1発返ってくる
//   Lv3：2発　Lv5：返した弾のダメージ×1.5
public class ManaReflectSkill : AutoSkillBase
{
    protected override Color SkillColor => new Color(0.7f, 0.9f, 1f, 0.9f);
    protected override MagicCircleTextures.Style? CastCircle => MagicCircleTextures.Style.Hex;
    protected override float PlayerChargeTime => 0f;
    protected override float DefaultEnemyWindup => 0f;
    public float watchRadius = 2.2f;

    WeaponProjectile Incoming()
    {
        Vector3 c = CasterPosition;
        WeaponProjectile best = null; float bd = watchRadius;
        foreach (WeaponProjectile p in WeaponProjectile.Active)
        {
            if (p == null || p.isEnemyProjectile != !IsEnemyCast || p.element != WeaponElement.Magic) continue;
            if (!DamageDistributionHelper.IsApproaching(c, p)) continue;
            float d = Vector2.Distance(c, p.transform.position);
            if (d < bd) { bd = d; best = p; }
        }
        return best;
    }

    protected override bool CheckCondition() => Incoming() != null;
    protected override bool AIWantsToCast() => Incoming() != null;

    protected override void OnActivate()
    {
        int n = currentLevel >= 3 ? 2 : 1;
        for (int i = 0; i < n; i++)
        {
            WeaponProjectile p = Incoming();
            if (p == null) break;
            p.isEnemyProjectile = IsEnemyCast;
            p.ReflectDirection();
            if (currentLevel >= 5) p.transform.localScale *= 1.3f;
            SkillFx.Burst(p.transform.position, 0.2f, 1.2f, SkillColor, 0.3f, SkillFx.Glow);
            MeleeImpactEffect.PlayParry(p.transform.position, p.MoveDirection);
        }
    }

    public override void Describe(List<(string label, string value)> o, SkillLevelData lv, int level)
    {
        o.Add(("跳ね返す", $"魔法の弾 {(level >= 3 ? 2 : 1)}発"));
    }
}
