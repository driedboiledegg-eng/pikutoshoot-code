using System.Collections.Generic;
using UnityEngine;

// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
// ★ スキルの紋の、戦闘での効き目（2026-11-13。docs/SKILL_ENGRAVING_PLAN.md）
//   SkillSlotManager がスキルを出す時に、持ち物の紋からこれを作って PlayerSkillCaster に持たせる。
//   便利・補の倍率は SkillBase（MP・CT・ため・LevelData の写し）で、型は SkillEffects の入口（Damage・Stun・Slow・Heal）で効く。
//   敵のスキルは持たない（None）
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
public class SkillEngraveRuntime
{
    public static readonly SkillEngraveRuntime None = new SkillEngraveRuntime();

    readonly HashSet<SkillEngraveType> has = new HashSet<SkillEngraveType>();
    readonly List<SkillEngravings.Resonance> resonances = new List<SkillEngravings.Resonance>();

    public bool Has(SkillEngraveType t) => has.Contains(t);
    public bool Any => has.Count > 0;
    bool Res(string name) { foreach (var r in resonances) if (r.name == name) return true; return false; }

    public static SkillEngraveRuntime From(SkillInventoryItem item)
    {
        SkillEngraveRuntime r = new SkillEngraveRuntime();
        if (item?.engravings == null) return r;
        foreach (int e in item.engravings) if (e != 0) r.has.Add((SkillEngraveType)e);
        r.resonances.AddRange(SkillEngravings.ActiveResonances(item));
        return r;
    }

    // ─── 便利 ───
    public float MpMul => Has(SkillEngraveType.Thrift) ? 0.8f : 1f;
    public float CooldownMul(bool isAuto) => (Has(SkillEngraveType.QuickReturn) ? 0.85f : 1f) * (isAuto && Has(SkillEngraveType.Deft) ? 0.9f : 1f);
    public float ChargeMul => Has(SkillEngraveType.Instant) ? 0.5f : 1f;
    public float AutoHpBonus => Has(SkillEngraveType.Sense) ? 0.15f : 0f;
    public float AutoNearMul => Has(SkillEngraveType.Sense) ? 1.3f : 1f;
    public bool Momentum => Has(SkillEngraveType.Momentum);

    // ─── 補 ───
    public float PowerMul => Has(SkillEngraveType.Power) ? 1.15f : 1f;
    public float RangeMul => Has(SkillEngraveType.Reach) ? 1.2f : 1f;
    public float DurationMul => Has(SkillEngraveType.Lasting) ? 1.25f : 1f;
    public float StatusMul => Has(SkillEngraveType.Bind) ? 1.3f : 1f;
    public float HealMul => Has(SkillEngraveType.Mend) ? 1.2f : 1f;
    public float ShieldMul => Has(SkillEngraveType.Thick) ? 1.2f : 1f;
    public float SummonLingerMul => Has(SkillEngraveType.Linger) ? (Res("群れ") ? 1.4f : 1.25f) : 1f;
    public int ExtraSummons => Has(SkillEngraveType.Reinforce) ? 1 : 0;

    // ─── 型 ───
    public bool Intimidate => Has(SkillEngraveType.Intimidate);
    public bool Brace => Has(SkillEngraveType.Brace);
    public bool Echo => Has(SkillEngraveType.Echo);
    public float EchoRate => Res("こだま") ? 0.6f : 0.5f;
    public bool Hunt => Has(SkillEngraveType.Hunt);
    public float HuntTaken => Res("狩り立て") ? 1.25f : 1.15f;
    public bool FirstBlow => Has(SkillEngraveType.FirstBlow);
    public bool Contagion => Has(SkillEngraveType.Contagion);
    public bool Afterglow => Has(SkillEngraveType.Afterglow);
    public float AfterglowTaken => Res("灯火") ? 0.7f : 0.8f;
    public bool Overflow => Has(SkillEngraveType.Overflow);

    // 1 回の発動の中で「最初に当てた 1 体」を数える（初撃）
    int castId;
    int firstBlowCast = -1;
    public void BeginCast() { castId++; }
    public bool TakeFirstBlow()
    {
        if (!FirstBlow || firstBlowCast == castId) return false;
        firstBlowCast = castId;
        return true;
    }

    // ─── 発動時（SkillBase から）───
    public void OnCast(ISkillCaster caster)
    {
        BeginCast();
        if (caster == null || caster.IsEnemySide) return;
        Vector3 pos = caster.Position;
        if (Intimidate)
        {
            foreach (Component c in SkillEffects.OpponentsIn(caster, pos, 2.5f)) SkillEffects.Stun(c, 0.5f);
            SkillFx.Burst(pos, 0.5f, 5f, new Color(0.9f, 0.85f, 1f, 0.5f), 0.3f, SkillFx.Ring);
        }
        if (Brace && caster.Transform != null)
            SkillStatus.Of(caster.Transform.GetComponent<PlayerController>()).AddShield(caster.MaxHP * 0.08f, 4f);
        if (Momentum && caster.Transform != null)
            SkillStatus.Of(caster.Transform.GetComponent<PlayerController>()).Add(3f, speed: 1.15f);
    }

    // ─── ダメージの入口（SkillEffects から）。返り値＝実際に与える量 ───
    // ★ 2026-11-21 効き目の見分け：直前の OnDamage で条件の合った紋の数（初撃）。見た目だけに使う
    public int LastDamageMarks { get; private set; }

    public float OnDamage(ISkillCaster owner, Component target, float damage)
    {
        LastDamageMarks = 0;
        if (target == null) return damage;
        float d = damage;
        if (TakeFirstBlow()) { d *= 1.5f; LastDamageMarks++; }
        if (Hunt) SkillStatus.Of(target).Add(3f, damageTaken: HuntTaken);
        if (Echo) SkillEngraveFx.Echo(target, damage * EchoRate, 0.4f, owner is PlayerSkillCaster pc ? pc.Skill : null);
        return d;
    }

    // ─── 状態の入口 ───
    public float StatusDuration(float d) => d * StatusMul;
    public void Spread(ISkillCaster owner, Component target, System.Action<Component> apply)
    {
        if (!Contagion || target == null || owner == null) return;
        foreach (Component c in SkillEffects.OpponentsIn(owner, SkillEffects.PosOf(target), 1.5f))
            if (c != target) apply(c);
    }

    // ─── 回復の入口 ───
    public void AfterHeal(Component target, float amount)
    {
        if (target == null) return;
        if (Afterglow) SkillStatus.Of(target).Add(3f, damageTaken: AfterglowTaken);
        if (Overflow && target is PlayerController p)
        {
            float missing = Mathf.Max(0f, p.MaxHP - p.CurrentHP);
            float over = amount - missing;
            if (over > 0.5f) SkillStatus.Of(p).AddShield(Mathf.Min(over, p.MaxHP * 0.2f), 6f);
        }
    }
}
