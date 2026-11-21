using System.Collections.Generic;
using UnityEngine;

// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
// ★ 2026-11-12 刻印の作り直し：戦闘の中で刻印の効き目を数える所（docs/ENGRAVING_PLAN.md）
//   武器（WeaponBase）・弾（WeaponProjectile）・近接（MeleeWeapon）から呼ぶ。
//   ・当てた時の倍率（初撃・止め・対弾）、撃つ時の倍率（背水・同調・血の契約・血の昂り・返礼・連防）
//   ・血の武器の払い（契約・節約・還元・回収・加速）
//   ・守りが弾を消した時（癒しの守り・守りの吸収・血の盟約・報復・静止・反発・返礼の重ね・連防の重ね）
//   ・返礼の重ね（全部の攻撃武器で共有）、詠唱の加速（スキルのクールタイム）
//   敵の武器には効かない（WeaponBase.Engravings が元のデータの固有効果を返すだけなので、ここでは新しい種類に当たらない）
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
public static class EngraveRuntime
{
    public static bool Has(List<UniqueEffect> l, UniqueEffectType t) => Get(l, t) != null;
    public static UniqueEffect Get(List<UniqueEffect> l, UniqueEffectType t)
    {
        if (l == null) return null;
        foreach (UniqueEffect e in l) if (e != null && e.effectType == t) return e;
        return null;
    }
    public static float Value(List<UniqueEffect> l, UniqueEffectType t, float def = 0f) { UniqueEffect e = Get(l, t); return e != null ? e.effectValue : def; }
    public static float Duration(List<UniqueEffect> l, UniqueEffectType t, float def = 0f) { UniqueEffect e = Get(l, t); return e != null ? e.duration : def; }

    // ━━━ 返礼（全部の攻撃武器で共有の重ね）━━━
    static int riposteStacks;
    static float riposteBonus = 0.2f, riposteMax = 3f;
    public static int RiposteStacks => riposteStacks;
    public static void AddRiposte(UniqueEffect e)
    {
        if (e == null) return;
        riposteBonus = Mathf.Max(riposteBonus, e.effectValue);
        riposteMax = Mathf.Max(riposteMax, e.duration);
        riposteStacks = Mathf.Min(riposteStacks + 1, Mathf.RoundToInt(riposteMax));
    }
    // 攻撃武器が1発撃つたびに1重ね消費して、その1発が +riposteBonus
    static float ConsumeRiposte()
    {
        if (riposteStacks <= 0) return 1f;
        riposteStacks--;
        return 1f + riposteBonus;
    }

    // ━━━ 連防（守りの武器ごとの重ね）・血の昂り（攻撃武器ごとの重ね）━━━
    class Stack { public int n; public float until; }
    static readonly Dictionary<WeaponData, Stack> blockStacks = new Dictionary<WeaponData, Stack>();
    static readonly Dictionary<WeaponData, Stack> frenzy = new Dictionary<WeaponData, Stack>();
    static Stack Of(Dictionary<WeaponData, Stack> d, WeaponData w)
    {
        if (!d.TryGetValue(w, out Stack s)) { s = new Stack(); d[w] = s; }
        if (Time.time > s.until) s.n = 0;
        return s;
    }
    public static int BlockStacksOf(WeaponData w) => w != null ? Of(blockStacks, w).n : 0;
    public static int FrenzyOf(WeaponData w) => w != null ? Of(frenzy, w).n : 0;

    // ━━━ 詠唱の加速（装備の刻印から。WeaponSlotManager が反映のたびに計算し直す）━━━
    public static float CastSpeed { get; private set; } = 1f;
    public static void RecomputeCastSpeed(List<List<UniqueEffect>> equipped)
    {
        float r = 0f;
        if (equipped != null) foreach (List<UniqueEffect> l in equipped) r += Value(l, UniqueEffectType.CastSpeed);
        CastSpeed = 1f + Mathf.Clamp(r, 0f, 0.5f);
    }

    // 戦闘の始まりで重ねを消す
    public static void ResetBattle()
    {
        riposteStacks = 0;
        blockStacks.Clear();
        frenzy.Clear();
    }

    // ━━━ 当てた時の倍率（敵ごと）：初撃・止め・対弾 ━━━
    public static float HitMul(List<UniqueEffect> l, EnemyController enemy)
    {
        HitContext.SetPendingMarks(0);   // ★ 2026-11-21 効き目の見分け：条件の合った刻印の数（見た目だけ）
        if (l == null || l.Count == 0 || enemy == null) return 1f;
        float m = 1f;
        int marks = 0;
        UniqueEffect e;
        if ((e = Get(l, UniqueEffectType.FirstStrike)) != null && enemy.HPRatio >= 0.999f) { m *= 1f + e.effectValue; marks++; }
        if ((e = Get(l, UniqueEffectType.Finisher)) != null && enemy.HPRatio <= 0.3f) { m *= 1f + e.effectValue; marks++; }
        if ((e = Get(l, UniqueEffectType.AntiShooter)) != null && WeaponTargeting.ShootsFromAfar(enemy.gameObject)) { m *= 1f + e.effectValue; marks++; }
        HitContext.SetPendingMarks(marks);
        return m;
    }

    // ★ 2026-11-21 効き目の見分け：直前の AttackMul で条件の合った刻印の数（背水は HP 半分以下・血の昂り／連防は重ねがある時・返礼は重ねを使った時）。
    //   いつも掛かる物（同調・血の契約）は数えない。見た目だけに使う
    public static int LastAttackMarks { get; private set; }

    // ━━━ 撃つ（振る）時の倍率：背水・同調・血の契約・血の昂り・返礼・連防 ━━━
    public static float AttackMul(List<UniqueEffect> l, WeaponData w, PlayerController pc)
    {
        LastAttackMarks = 0;
        if (l == null || l.Count == 0) return 1f;
        float m = 1f;
        int marks = 0;
        UniqueEffect e;
        if ((e = Get(l, UniqueEffectType.Desperation)) != null && pc != null) { m *= 1f + e.effectValue * Mathf.Clamp01(1f - pc.HPRatio); if (pc.HPRatio <= 0.5f) marks++; }
        if ((e = Get(l, UniqueEffectType.Sync)) != null && w != null && HasOtherSameElement(w)) m *= 1f + e.effectValue;
        if ((e = Get(l, UniqueEffectType.BloodContract)) != null) m *= e.effectValue;
        if ((e = Get(l, UniqueEffectType.BloodFrenzy)) != null && w != null) { int n = Mathf.Min(5, FrenzyOf(w)); m *= 1f + e.effectValue * n; if (n > 0) marks++; }
        if ((e = Get(l, UniqueEffectType.BlockStack)) != null && w != null && w.weaponType == WeaponType.Defense) { int n = Mathf.Min(5, BlockStacksOf(w)); m *= 1f + e.effectValue * n; if (n > 0) marks++; }
        if (w != null && w.weaponType == WeaponType.Attack) { float r = ConsumeRiposte(); m *= r; if (r > 1f) marks++; }
        LastAttackMarks = marks;
        return m;
    }

    static bool HasOtherSameElement(WeaponData w)
    {
        WeaponSlotManager sm = WeaponSlotManager.Instance;
        if (sm == null || sm.equippedWeaponData == null) return false;
        int same = 0;
        foreach (WeaponData d in sm.equippedWeaponData) if (d != null && d.element == w.element) same++;
        return same >= 2;
    }

    // 会心率に足す分
    public static float CritAdd(List<UniqueEffect> l) => Value(l, UniqueEffectType.CritUp);

    // ━━━ 血の武器：払う量の倍率と、払った後 ━━━
    public static float BloodCostMul(List<UniqueEffect> l)
    {
        float m = 1f;
        if (Has(l, UniqueEffectType.BloodContract)) m *= 2f;
        UniqueEffect t = Get(l, UniqueEffectType.BloodThrift);
        if (t != null) m *= Mathf.Clamp01(1f - t.effectValue);
        return m;
    }

    // 払った直後：還元（MPに）・加速（武器を速く）。回収のために払った量を武器に覚えさせる
    public static void OnPaid(List<UniqueEffect> l, WeaponBase weapon, PlayerController pc, float amount)
    {
        if (l == null || amount <= 0f) return;
        UniqueEffect e;
        if ((e = Get(l, UniqueEffectType.BloodReturn)) != null && pc != null) pc.RecoverMPInstant(amount * e.effectValue);
        if ((e = Get(l, UniqueEffectType.BloodHaste)) != null && weapon != null) weapon.Haste(e.effectValue, e.duration);
        if (weapon != null) weapon.lastBloodPaid = amount;
    }

    // ━━━ 当てた時：魔力の吸収・金運。倒した時：血の昂り・血の回収 ━━━
    public static void OnHit(List<UniqueEffect> l, WeaponData w, WeaponBase weapon, EnemyController enemy, float dealt, Vector3 pos)
    {
        if (l == null || l.Count == 0 || enemy == null) return;
        PlayerController pc = PlayerController.Current;
        UniqueEffect e;
        if ((e = Get(l, UniqueEffectType.ManaOnHit)) != null && pc != null) pc.RecoverMPInstant(e.effectValue);
        if ((e = Get(l, UniqueEffectType.GoldOnHit)) != null && GameManager.Instance != null && Random.value < 0.25f)
        {
            GameManager.Instance.AddGold(Mathf.Max(1, Mathf.RoundToInt(e.effectValue)));
            SkillParticles.Burst(pos, new Color(1f, 0.85f, 0.3f, 1f), 3, 2f, 0.3f, 0.06f);
        }
        if (enemy.IsDeadNow && !enemy.isObjective)
        {
            if ((e = Get(l, UniqueEffectType.BloodFrenzy)) != null && w != null)
            {
                Stack s = Of(frenzy, w);
                s.n = Mathf.Min(5, s.n + 1); s.until = Time.time + e.duration;
                SkillParticles.Burst(pos, new Color(0.9f, 0.15f, 0.25f, 1f), 4 + s.n, 2.5f, 0.3f, 0.07f);
            }
            if ((e = Get(l, UniqueEffectType.BloodRecover)) != null && weapon != null && weapon.lastBloodPaid > 0f && pc != null)
            {
                pc.Heal(weapon.lastBloodPaid * e.effectValue);
                weapon.lastBloodPaid = 0f;
            }
        }
    }

    // ━━━ 守りが弾を消した（相殺に勝った）時 ━━━
    //   consumed：消した弾のHP（攻撃力）。attacker：消した敵の弾（無ければ null）
    public static void OnBlockWin(List<UniqueEffect> l, WeaponData w, WeaponProjectile attacker, float consumed, Vector3 pos)
    {
        if (l == null || l.Count == 0) return;
        PlayerController pc = PlayerController.Current;
        UniqueEffect e;
        if ((e = Get(l, UniqueEffectType.HealGuard)) != null && pc != null) pc.Heal(pc.MaxHP * e.effectValue);
        if ((e = Get(l, UniqueEffectType.ManaOnBlock)) != null && pc != null) pc.RecoverMPInstant(e.effectValue);
        if ((e = Get(l, UniqueEffectType.BloodPact)) != null && pc != null && consumed > 0f)
        {
            pc.Heal(consumed * e.effectValue);
            SkillParticles.Burst(pos, new Color(0.9f, 0.2f, 0.3f, 0.9f), 4, 2f, 0.3f, 0.06f);
        }
        if ((e = Get(l, UniqueEffectType.Retribution)) != null && attacker != null && attacker.ownerEnemy != null && !attacker.ownerEnemy.IsDeadNow && consumed > 0f)
        {
            EnemyController target = attacker.ownerEnemy;
            HitContext.Saved hc = HitContext.PushEngraveFollow();   // ★ 2026-11-21 追い打ちの数字（橙の +）
            target.TakeDamage(consumed * e.effectValue, 1f, false, w != null ? w.element : WeaponElement.Blood);
            HitContext.Pop(hc);
            SkillFx.Burst(target.transform.position, 0.3f, 1.2f, new Color(0.9f, 0.1f, 0.2f, 0.8f), 0.25f, SkillFx.Glow);
        }
        if ((e = Get(l, UniqueEffectType.Stasis)) != null)
        {
            foreach (WeaponProjectile p in WeaponProjectile.Active)
                if (p != null && p.isEnemyProjectile && p != attacker && Vector2.Distance(p.transform.position, pos) <= 2.2f) p.Slow(e.effectValue, e.duration);
            SkillFx.Burst(pos, 0.25f, 2.2f, new Color(0.6f, 0.8f, 1f, 0.5f), 0.3f, SkillFx.Glow);
        }
        if ((e = Get(l, UniqueEffectType.Repel)) != null)
        {
            foreach (EnemyController en in new List<EnemyController>(EnemyController.Active))
            {
                if (en == null || en.IsDeadNow || en.isObjective) continue;
                Vector2 away = en.transform.position - pos;
                if (away.magnitude > 1.8f) continue;
                en.OnMeleeHit(away, false, e.effectValue);
            }
        }
        if ((e = Get(l, UniqueEffectType.Riposte)) != null) AddRiposte(e);
        if ((e = Get(l, UniqueEffectType.BlockStack)) != null && w != null)
        {
            Stack s = Of(blockStacks, w);
            s.n = Mathf.Min(5, s.n + 1); s.until = Time.time + e.duration;
        }
    }
}
