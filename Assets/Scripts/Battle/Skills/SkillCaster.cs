using UnityEngine;
using System.Collections.Generic;

// ★ スキルを「誰が使ったか」（2026-10-21：プレイヤーと敵のスキルを一つの仕組みにまとめた）
//   スキル（SkillBase を継承したもの）は、プレイヤーにも敵にも同じ Prefab を使う。
//   違いはこの「使い手」だけで、位置・攻撃力・回復・守り・狙う相手をここから受け取る。
public interface ISkillCaster
{
    bool IsAlive { get; }
    bool IsEnemySide { get; }          // 敵が使ったか（相手と味方が入れ替わる）
    Transform Transform { get; }
    Vector3 Position { get; }
    float AttackPower { get; }         // ダメージ計算の「攻撃力」
    float MaxHP { get; }
    float HPRatio { get; }
    bool ConsumeMP(int amount);        // 敵はMPを使わない（いつも true）
    void Heal(float amount);
    void PayHP(float amount);          // HPを払う（HPを使うスキル）。HPは1より下げない
    void SetGuard(bool on);            // バリア：プレイヤーは無敵、敵はシールド
    void BoostAttackSpeed(float speedMultiplier, float duration, MonoBehaviour runner);
    SkillEngraveRuntime Engrave { get; }   // ★ 2026-11-13 スキルの紋（敵は None）
}

// プレイヤーが使う
public class PlayerSkillCaster : ISkillCaster
{
    readonly PlayerController p;
    public PlayerSkillCaster(PlayerController player) { p = player; }

    public PlayerController Player => p;
    public SkillEngraveRuntime Engrave { get; set; } = SkillEngraveRuntime.None;   // ★ 2026-11-13 紋（SkillSlotManager が入れる）
    public SkillBase Skill { get; set; }   // ★ 2026-11-21 このスキル本体（SkillBase.SetCaster が入れる。数字の色・札の光に使う）
    public bool IsAlive => p != null;
    public bool IsEnemySide => false;
    public Transform Transform => p != null ? p.transform : null;
    public Vector3 Position => p != null ? p.transform.position : Vector3.zero;
    public float MaxHP => p != null ? p.MaxHP : 100f;
    public float HPRatio => p != null ? p.HPRatio : 1f;

    // ★ スキルの攻撃力（2026-10-25）＝ プレイヤーの攻撃力（本体＋アクセサリ＋装備している武器の基礎攻撃力の合計）× 1/4
    //   スキルのデータは敵と同じ物を使い、敵は基礎攻撃力（10前後）を参照するので、同じくらいの大きさにそろえる
    public const float SkillPowerScale = 0.25f;
    // ★ 2026-10-28：スキルの強化（号令・鷹の目など）もスキルのダメージに入れる（武器と同じ）
    public float AttackPower => p != null ? p.TotalAttackPower * SkillPowerScale * SkillStatus.Power(p) : 0f;

    // ★ 2026-11-16 3章 坑夫の灯 Lv5「灯が満ちる」：次に使うスキルの MP がこの倍率（使ったら 1 に戻る。自動のスキルでも）
    public static float NextCostMul = 1f;
    public static event System.Action DiscountUsed;
    public static int CostNow(int amount) => amount > 0 && NextCostMul < 1f ? Mathf.Max(1, Mathf.RoundToInt(amount * NextCostMul)) : amount;

    public bool ConsumeMP(int amount)
    {
        if (amount <= 0) return true;
        if (p == null || !p.ConsumeMP(CostNow(amount))) return false;
        if (NextCostMul < 1f) { NextCostMul = 1f; DiscountUsed?.Invoke(); }
        return true;
    }
    public void Heal(float amount) { if (p != null) p.Heal(amount); }
    public void PayHP(float amount) { if (p != null) p.PayHP(amount); }
    public void SetGuard(bool on) { if (p != null) p.SetInvincible(on); }

    // 全武器の溜め時間を縮める（以前の攻撃速度アップと同じ）
    public void BoostAttackSpeed(float speedMultiplier, float duration, MonoBehaviour runner)
    {
        runner.StartCoroutine(Boost(speedMultiplier, duration));
    }

    System.Collections.IEnumerator Boost(float m, float duration)
    {
        WeaponBase[] weapons = Object.FindObjectsOfType<WeaponBase>();
        float[] original = new float[weapons.Length];
        for (int i = 0; i < weapons.Length; i++)
        {
            original[i] = weapons[i].chargingDuration;
            weapons[i].chargingDuration *= m;
        }
        yield return new WaitForSeconds(duration);
        for (int i = 0; i < weapons.Length; i++)
            if (weapons[i] != null) weapons[i].chargingDuration = original[i];
    }
}

// 敵が使う
public class EnemySkillCaster : ISkillCaster
{
    readonly EnemyController e;
    public EnemySkillCaster(EnemyController enemy) { e = enemy; }

    public EnemyController Enemy => e;
    public SkillEngraveRuntime Engrave => SkillEngraveRuntime.None;
    public bool IsAlive => e != null;
    public bool IsEnemySide => true;
    public Transform Transform => e != null ? e.transform : null;
    public Vector3 Position => e != null ? e.transform.position : Vector3.zero;
    public float AttackPower => e != null ? e.BasePower : 0f;
    public float MaxHP => e != null ? e.maxHP : 100f;
    public float HPRatio => e != null ? e.HPRatio : 1f;

    public bool ConsumeMP(int amount) => true;
    public void Heal(float amount) { if (e != null) e.HealHP(amount); }
    public void PayHP(float amount) { if (e != null) e.PayHP(amount); }
    public void SetGuard(bool on) { if (e != null) e.SetShield(on); }

    // 敵には武器の溜め時間が無いので、速さと攻撃力を上げる（溜め時間が半分＝2倍）
    public void BoostAttackSpeed(float speedMultiplier, float duration, MonoBehaviour runner)
    {
        if (e == null) return;
        float m = 1f / Mathf.Max(0.1f, speedMultiplier);
        e.StartCoroutine(e.ApplyBuff(Mathf.Min(m, 2f), duration));
    }
}

// ★ 相手・味方の見分け（使い手が敵なら入れ替わる）
public static class SkillTargeting
{
    // 当たったものが、使い手から見た「相手」か
    public static bool IsOpponent(ISkillCaster caster, Collider2D hit)
    {
        if (hit == null) return false;
        return caster != null && caster.IsEnemySide ? IsPlayer(hit) : hit.CompareTag("Enemy");
    }

    static bool IsPlayer(Collider2D hit) =>
        hit.CompareTag("Player") || hit.GetComponentInParent<PlayerController>() != null;

    // 相手にダメージを与える（与えられたら true）
    public static bool DamageOpponent(ISkillCaster caster, Collider2D hit, float damage)
    {
        if (!IsOpponent(caster, hit)) return false;
        if (caster != null && caster.IsEnemySide)
        {
            PlayerController p = hit.GetComponentInParent<PlayerController>();
            if (p == null) return false;
            p.TakeDamage(damage);
            return true;
        }
        EnemyController enemy = hit.GetComponent<EnemyController>();
        if (enemy == null) return false;
        enemy.TakeDamage(damage);
        return true;
    }

    // 相手の弾か（居合斬りで斬り落とすなど）
    public static bool IsOpponentProjectile(ISkillCaster caster, Collider2D hit)
    {
        if (hit == null) return false;
        WeaponProjectile proj = hit.GetComponent<WeaponProjectile>();
        if (proj == null) return false;
        return caster != null && caster.IsEnemySide ? !proj.isEnemyProjectile : proj.isEnemyProjectile;
    }

    // いちばん近い相手（いなければ null）
    public static Transform NearestOpponent(ISkillCaster caster, Vector3 from, float maxRange = float.MaxValue)
    {
        if (caster != null && caster.IsEnemySide)
        {
            PlayerController pc = PlayerController.Current;
            Transform p = pc != null ? pc.transform : null;
            if (p == null) { GameObject g = GameObject.FindGameObjectWithTag("Player"); p = g != null ? g.transform : null; }
            if (p == null) return null;
            return Vector2.Distance(from, p.position) <= maxRange ? p : null;
        }

        // ★ 2026-10-26：敵の名簿から探す（以前は毎回タグで全体を探していた）。敵の分身（タグ Enemy）も含める
        Transform nearest = null;
        float best = maxRange;
        foreach (EnemyController e in EnemyController.Active)
        {
            if (e == null || !e.CompareTag("Enemy")) continue;
            float d = Vector2.Distance(from, e.transform.position);
            if (d < best) { best = d; nearest = e.transform; }
        }
        Transform decoy = SkillDecoy.NearestEnemySide(from, best);
        if (decoy != null) nearest = decoy;
        return nearest;
    }

    // 回復・守りなどを受ける味方。プレイヤーは自分だけ。
    // 敵は「誰に使うか」（EnemySkillSlot.targetType）で変わる
    public static List<ISkillCaster> Supported(ISkillCaster caster, SkillTargetType target, float radius)
    {
        List<ISkillCaster> result = new List<ISkillCaster>();
        if (caster == null || !caster.IsAlive) return result;

        if (!(caster is EnemySkillCaster ec) || target == SkillTargetType.Self || target == SkillTargetType.PlayerPosition)
        {
            result.Add(caster);
            return result;
        }

        switch (target)
        {
            case SkillTargetType.AllAllies:
                foreach (EnemyController e in EnemyController.Active)
                    result.Add(new EnemySkillCaster(e));
                break;
            case SkillTargetType.NearestAlly:
                EnemyController nearest = null;
                float best = float.MaxValue;
                foreach (EnemyController e in EnemyController.Active)
                {
                    if (e == ec.Enemy) continue;
                    float d = Vector2.Distance(caster.Position, e.transform.position);
                    if (d < best) { best = d; nearest = e; }
                }
                result.Add(nearest != null ? new EnemySkillCaster(nearest) : caster);
                break;
            case SkillTargetType.SmallArea:
            case SkillTargetType.LargeArea:
                float r = target == SkillTargetType.LargeArea ? radius * 3f : radius;
                foreach (Collider2D hit in Physics2D.OverlapCircleAll(caster.Position, r))
                {
                    EnemyController e = hit.GetComponent<EnemyController>();
                    if (e != null) result.Add(new EnemySkillCaster(e));
                }
                if (result.Count == 0) result.Add(caster);
                break;
        }
        return result;
    }
}

// ★ 1章のスキル（2026-10-22）で使う、相手・味方への効果のまとめ
public static class SkillEffects
{
    // 範囲の中の相手（使い手が敵ならプレイヤー、プレイヤーなら敵）
    public static List<Component> OpponentsIn(ISkillCaster caster, Vector3 pos, float radius)
    {
        List<Component> result = new List<Component>();
        if (caster != null && caster.IsEnemySide)
        {
            PlayerController p = Object.FindObjectOfType<PlayerController>();
            if (p != null && Vector2.Distance(pos, p.transform.position) <= radius) result.Add(p);
            return result;
        }
        foreach (Collider2D hit in Physics2D.OverlapCircleAll(pos, radius))
        {
            if (hit == null || !hit.CompareTag("Enemy")) continue;
            EnemyController e = hit.GetComponent<EnemyController>();
            if (e != null && !result.Contains(e)) result.Add(e);
        }
        return result;
    }

    // 範囲の中の味方（使い手がプレイヤーなら自分だけ、敵なら範囲の中の敵）
    public static List<Component> AlliesIn(ISkillCaster caster, Vector3 pos, float radius)
    {
        List<Component> result = new List<Component>();
        if (caster == null) return result;
        if (!caster.IsEnemySide)
        {
            if (caster is PlayerSkillCaster pc && pc.Player != null &&
                Vector2.Distance(pos, pc.Player.transform.position) <= radius)
                result.Add(pc.Player);
            return result;
        }
        foreach (Collider2D hit in Physics2D.OverlapCircleAll(pos, radius))
        {
            EnemyController e = hit != null ? hit.GetComponent<EnemyController>() : null;
            if (e != null && !result.Contains(e)) result.Add(e);
        }
        return result;
    }

    public static void Damage(Component target, float damage)
    {
        if (target is EnemyController e)
        {
            // ★ 2026-11-21 効き目の見分け：スキルの当たりとして挟む（もう挟んであれば、そのまま）
            if (HitContext.isSkill || HitContext.IsWeaponHit) { e.TakeDamage(damage); return; }
            HitContext.Saved hc = HitContext.PushSkill(null);
            e.TakeDamage(damage);
            HitContext.Pop(hc);
        }
        else if (target is PlayerController p) p.TakeDamage(damage);
    }

    static SkillBase SkillOf(ISkillCaster owner) => owner is PlayerSkillCaster pc ? pc.Skill : null;

    public static void Heal(Component target, float amount)
    {
        if (target is EnemyController e) e.HealHP(amount);
        else if (target is PlayerController p) p.Heal(amount);
    }

    // ★ 2026-11-13 使い手つきの入口：スキルの紋（残響・追い込み・初撃・伝染・縛り・余韻・溢れ）はここで効く。
    //   スキルを作る時はこちらを使う（docs/SKILL_ENGRAVING_PLAN.md §5）。敵の使い手は紋を持たないので今まで通り
    static SkillEngraveRuntime Eng(ISkillCaster owner) => owner != null && owner.Engrave != null ? owner.Engrave : SkillEngraveRuntime.None;

    public static void Damage(ISkillCaster owner, Component target, float damage)
    {
        SkillEngraveRuntime r = Eng(owner);
        float d = r.Any ? r.OnDamage(owner, target, damage) : damage;
        HitContext.Saved hc = HitContext.PushSkill(SkillOf(owner), r.Any ? r.LastDamageMarks : 0);   // ★ 2026-11-21 効き目の見分け
        Damage(target, d);
        HitContext.Pop(hc);
    }

    // ★ 2026-11-16 3章 §0-7 防御で伸びるダメージ（地鳴り）：敵の防御を無視し、防御 1 につき perPoint（8%）増える（上限 ×2.5）。
    //   プレイヤーへはそのままのダメージ（プレイヤーの防御は別の仕組み）。紋は Damage と同じに効く
    public static float DefenseBonus(Component target, float perPoint = 0.08f) =>
        target is EnemyController e ? Mathf.Min(DefenseBonusMax, 1f + Mathf.Max(0f, e.defensePower) * perPoint) : 1f;
    public const float DefenseBonusMax = 2.5f;   // ★ 2026-11-16 上限（防御の倍率で敵の防御が上がったため）
    public static void DamageByDefense(ISkillCaster owner, Component target, float damage, float perPoint = 0.08f)
    {
        SkillEngraveRuntime r = Eng(owner);
        float d = (r.Any ? r.OnDamage(owner, target, damage) : damage) * DefenseBonus(target, perPoint);
        if (target is EnemyController e)
        {
            HitContext.Saved hc = HitContext.PushSkill(SkillOf(owner), r.Any ? r.LastDamageMarks : 0);   // ★ 2026-11-21 効き目の見分け
            e.TakeDamage(d, 1f);
            HitContext.Pop(hc);
        }
        else if (target is PlayerController p) p.TakeDamage(d);
    }

    public static void Heal(ISkillCaster owner, Component target, float amount)
    {
        Heal(target, amount);
        SkillEngraveRuntime r = Eng(owner);
        if (r.Any) r.AfterHeal(target, amount);
    }

    public static void Stun(ISkillCaster owner, Component target, float duration)
    {
        SkillEngraveRuntime r = Eng(owner);
        float d = r.StatusDuration(duration);
        Stun(target, d);
        r.Spread(owner, target, c => Stun(c, d * 0.5f));
    }

    public static void Slow(ISkillCaster owner, Component target, float multiplier, float duration)
    {
        SkillEngraveRuntime r = Eng(owner);
        float d = r.StatusDuration(duration);
        Slow(target, multiplier, d);
        r.Spread(owner, target, c => Slow(c, multiplier, d * 0.5f));
    }

    // ★ 2026-11-14 縛る（2章 §0-4）：敵はその場から動けない（攻撃はできる）。プレイヤーは武器の公転が半分の速さ。ボス格は半分の時間。紋「縛り」が掛かる
    public static void Bind(ISkillCaster owner, Component target, float duration)
    {
        if (target == null) return;
        SkillEngraveRuntime r = Eng(owner);
        float d = r.StatusDuration(duration);
        if (IsElite(target)) d *= 0.5f;
        SkillStatus.Of(target).Bind(d);
        r.Spread(owner, target, c => SkillStatus.Of(c).Bind(d * 0.5f));
    }

    public static bool IsBoss(Component target) =>
        target != null && target.GetComponent<BossController>() != null;

    // すくみ：敵は足が止まる（ボスは半分の時間）、プレイヤーは武器の攻撃がとても遅くなる
    public static void Stun(Component target, float duration)
    {
        if (target == null) return;
        if (target is PlayerController) SkillStatus.Of(target).Add(duration, speed: 0.3f);
        else SkillStatus.Of(target).Stun(IsBoss(target) ? duration * 0.5f : duration);
    }

    // 遅くする：敵は移動、プレイヤーは武器の攻撃
    public static void Slow(Component target, float multiplier, float duration)
    {
        if (target == null) return;
        SkillStatus.Of(target).Add(duration, speed: multiplier);
    }

    // 押す（敵だけ。プレイヤーは動かない）
    public static void Push(Component target, Vector2 direction, float scale)
    {
        if (target is EnemyController e) e.OnMeleeHit(direction, false, scale);
    }

    // 位置（消えていたら null）
    public static Vector3 PosOf(Component target) => target != null ? target.transform.position : Vector3.zero;

    // ━━━ ★ 2026-11-14 予告の妨害（黒羽の群れ。docs/SKILL_ENGRAVING_PLAN.md §5）━━━
    // 画面の中にいるか（margin：画面の端からの余白。0.05 なら 5% 外まで「中」）
    public static bool OnScreen(Vector3 pos, float margin = 0.02f)
    {
        Camera cam = Camera.main;
        if (cam == null) return true;
        Vector3 v = cam.WorldToViewportPoint(pos);
        return v.z > 0f && v.x > -margin && v.x < 1f + margin && v.y > -margin && v.y < 1f + margin;
    }
    // ボス格（ボス・中ボス：敵の等級 S・A・B）
    public static bool IsElite(Component target)
    {
        if (IsBoss(target)) return true;
        EnemyController e = target as EnemyController;
        return e != null && e.profile != null &&
               (e.profile.enemyClass == EnemyClass.S || e.profile.enemyClass == EnemyClass.A || e.profile.enemyClass == EnemyClass.B);
    }
    // 相手が今「予告（ため）」の途中なら、そのスキル本体。敵は EnemySkillController の枠、プレイヤーは SkillBase.PlayerSkills から
    public static SkillBase WindingUpSkill(Component target)
    {
        if (target == null) return null;
        if (target is EnemyController e)
        {
            EnemySkillController esc = e.GetComponent<EnemySkillController>();
            if (esc == null) return null;
            foreach (EnemySkillSlot slot in esc.skillSlots)
                if (slot != null && slot.skill != null && slot.skill.IsWindingUp) return slot.skill;
            return null;
        }
        if (target is PlayerController)
        {
            foreach (SkillBase s in SkillBase.PlayerSkills)
                if (s != null && s.IsWindingUp) return s;
        }
        return null;
    }
    public static bool IsWindingUp(Component target) => WindingUpSkill(target) != null;
    // 予告の残りを延ばす（予告中でなければ false）。ボス格は eliteSeconds。紋「縛り」（状態の時間）が掛かる
    public static bool DelayWindup(ISkillCaster owner, Component target, float seconds, float eliteSeconds)
    {
        SkillBase s = WindingUpSkill(target);
        if (s == null) return false;
        float d = IsElite(target) ? eliteSeconds : seconds;
        d = Eng(owner).StatusDuration(d);
        return s.DelayWindup(d);
    }
    // プレイヤーの武器の回る速さを下げる（武器は SkillStatus.Speed を見る）＝ Slow と同じ入口
    public static void Hinder(ISkillCaster owner, Component target, float multiplier, float duration) => Slow(owner, target, multiplier, duration);

    // ━━━ ★ 2026-11-14 重ねがけ（§1-9）：同じスキルの効き目が重なった時、2 つ目からは効き目が半分 ━━━
    //   使い方：効き目をかける前に float mul = SkillEffects.StackMul(相手, key, 秒) を取り、回復・軽減などに掛ける。
    //   key はスキルごとの物（SkillData など）。先に効いている同じ key がまだ残っていれば 0.5、無ければ 1。
    //   返した後、その効き目を「残っている物」として秒数だけ覚える（終わった物は数えない）
    class Stack { public Component target; public object key; public float until; }
    static readonly List<Stack> stacks = new List<Stack>();
    public static float StackMul(Component target, object key, float duration, float secondMul = 0.5f)
    {
        stacks.RemoveAll(x => x.target == null || Time.time >= x.until);
        bool first = true;
        foreach (Stack x in stacks) if (x.target == target && Equals(x.key, key)) { first = false; break; }
        stacks.Add(new Stack { target = target, key = key, until = Time.time + Mathf.Max(0f, duration) });
        return first ? 1f : secondMul;
    }
    public static int StackCount(Component target, object key)
    {
        stacks.RemoveAll(x => x.target == null || Time.time >= x.until);
        int n = 0;
        foreach (Stack x in stacks) if (x.target == target && Equals(x.key, key)) n++;
        return n;
    }
}

// ★ 動物の見分け（魔物使いのスキル）
public static class Beasts
{
    public static bool IsBeast(EnemyController e)
    {
        if (e == null) return false;
        EnemyPartsVisual v = e.GetComponent<EnemyPartsVisual>();
        return v != null && v.IsBeast;
    }

    // 範囲の中の、敵の動物（味方になっているものは除く）
    public static List<EnemyController> EnemyBeastsIn(Vector3 pos, float radius, EnemyController except = null)
    {
        List<EnemyController> result = new List<EnemyController>();
        foreach (EnemyController e in EnemyController.Active)
        {
            if (e == except || e.IsCharmed || !IsBeast(e)) continue;
            if (Vector2.Distance(pos, e.transform.position) <= radius) result.Add(e);
        }
        return result;
    }
}
