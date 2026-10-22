using UnityEngine;
using System.Collections.Generic;

// ★ スキルでかかる一時的な効果（2026-10-22）。プレイヤーにも敵にも付く（必要になった時に自動で付ける）
//   ・速さ（敵：移動の速さ、プレイヤー：武器の攻撃の速さ）
//   ・攻撃力の倍率　・受けるダメージの倍率　・ノックバックされない
//   ・すくみ（敵：足が止まる、プレイヤー：武器の攻撃がとても遅くなる）
//   ・よけ（次に受ける攻撃を1回よける）
public class SkillStatus : MonoBehaviour
{
    class Mod
    {
        public float until;
        public float speed = 1f, power = 1f, damageTaken = 1f;
        public bool knockbackImmune;
    }

    readonly List<Mod> mods = new List<Mod>();
    float stunUntil;
    int dodgeCharges;

    public float SpeedMul { get; private set; } = 1f;
    public float PowerMul { get; private set; } = 1f;
    public float DamageTakenMul { get; private set; } = 1f;
    public bool KnockbackImmune { get; private set; }
    public bool Stunned => Time.time < stunUntil;
    public int DodgeCharges => dodgeCharges;

    // ★ よけた時（演出用）
    public event System.Action OnDodged;

    public static SkillStatus Of(Component c)
    {
        if (c == null) return null;
        SkillStatus s = c.GetComponent<SkillStatus>();
        if (s != null) return s;
        s = c.gameObject.AddComponent<SkillStatus>();
        c.gameObject.AddComponent<SkillStatusVisual>(); // ★ 効果の見た目（オーラ・星など）
        return s;
    }

    // 付いていれば返す（付いていない＝効果なし）
    public static SkillStatus Find(Component c) =>
        c != null ? c.GetComponentInParent<SkillStatus>() : null;

    public static float Power(Component c) { SkillStatus s = Find(c); return s != null ? s.PowerMul : 1f; }
    public static float Speed(Component c) { SkillStatus s = Find(c); return s != null ? s.SpeedMul : 1f; }

    public void Add(float duration, float speed = 1f, float power = 1f, float damageTaken = 1f, bool knockbackImmune = false)
    {
        mods.Add(new Mod
        {
            until = Time.time + duration,
            speed = speed, power = power, damageTaken = damageTaken,
            knockbackImmune = knockbackImmune
        });
        Recalc();
    }

    public void Stun(float duration) => stunUntil = Mathf.Max(stunUntil, Time.time + duration);

    public void AddDodge(int max = 1) => dodgeCharges = Mathf.Min(max, dodgeCharges + 1);

    // 攻撃を受けた時に呼ぶ。よけたら true
    public bool TryDodge()
    {
        if (dodgeCharges <= 0) return false;
        dodgeCharges--;
        OnDodged?.Invoke();
        return true;
    }

    void Update()
    {
        if (mods.RemoveAll(m => Time.time >= m.until) > 0) Recalc();
    }

    void Recalc()
    {
        float sp = 1f, pw = 1f, dt = 1f; bool kb = false;
        foreach (Mod m in mods) { sp *= m.speed; pw *= m.power; dt *= m.damageTaken; kb |= m.knockbackImmune; }
        SpeedMul = sp; PowerMul = pw; DamageTakenMul = dt; KnockbackImmune = kb;
    }
}
