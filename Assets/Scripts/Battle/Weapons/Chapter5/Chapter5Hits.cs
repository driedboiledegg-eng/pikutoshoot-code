using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
// ★ 5章（学問の大陸）の武器の仕組み（2026-11-02）。値は WeaponData の「5章」の項目
//   ・炎の杖・業火の杖：当てた相手が燃える。燃えている敵は回復しない（プレイヤーは回復が半分）。業火は倒れると燃え移る
//   ・氷の杖：当てるたびに冷えて遅くなり、4回で2秒凍る（ボスは遅くなるだけ）。プレイヤーは武器が遅くなり、4回で2秒止まる
//   ・錫杖・聖者の錫杖：当てるたびに持ち主が回復（敵は周りの仲間も）
//   ・疾風の剣：狙った敵の向こうまで直線上の敵をまとめて斬る
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
public static class Chapter5Hits
{
    static readonly Color Fire = new Color(1f, 0.5f, 0.2f, 0.95f);
    static readonly Color Frost = new Color(0.6f, 0.85f, 1f, 0.95f);
    static readonly Color Holy = new Color(1f, 0.95f, 0.6f, 0.9f);

    // ━━━ 燃える ━━━
    class Burn { public float until, tick, damage; public bool spread; public WeaponElement element; }
    static readonly Dictionary<Component, Burn> burns = new Dictionary<Component, Burn>();
    static bool runnerOn;

    public static bool IsBurning(Component c) => c != null && burns.TryGetValue(c, out Burn b) && Time.time < b.until;
    public static void Cure(Component c) { if (c != null) { burns.Remove(c); chills.Remove(c); } }   // ★ 9章 脱皮

    public static void Ignite(Component c, float seconds, float tickDamage, bool spread, WeaponElement element)
    {
        if (c == null) return;
        if (!burns.TryGetValue(c, out Burn b)) burns[c] = b = new Burn();
        b.until = Mathf.Max(b.until, Time.time + seconds);
        b.damage = Mathf.Max(b.damage, tickDamage);
        b.spread |= spread;
        b.element = element;
        SkillFx.Burst(c.transform.position, 0.3f, 1.1f, Fire, 0.3f, SkillFx.Glow);
        if (!runnerOn) { runnerOn = true; Chapter4Runner.Run(BurnLoop()); }
    }

    static IEnumerator BurnLoop()
    {
        List<Component> gone = new List<Component>();
        while (true)
        {
            yield return new WaitForSeconds(0.5f);
            gone.Clear();
            foreach (var kv in burns)
            {
                Component c = kv.Key; Burn b = kv.Value;
                if (c == null) { gone.Add(c); continue; }
                bool dead = c is EnemyController e ? e.IsDeadNow : false;
                if (dead || Time.time >= b.until)
                {
                    if (dead && b.spread && Time.time < b.until) Spread(c.transform.position, b);
                    gone.Add(c);
                    continue;
                }
                SkillParticles.Burst(c.transform.position + Vector3.up * 0.3f, Fire, 3, 1.2f, 0.35f, 0.08f, -1f);
                if (c is EnemyController en) en.TakeDamage(b.damage, 0f, false, b.element);
                else if (c is PlayerController pc) pc.TakeDamage(b.damage, b.element);
            }
            foreach (Component c in gone) burns.Remove(c);
            if (burns.Count == 0) { runnerOn = false; yield break; }
        }
    }

    // 業火：倒れた敵の周りに燃え移る
    static void Spread(Vector3 at, Burn b)
    {
        SkillFx.Burst(at, 0.4f, 3.2f, Fire, 0.4f, SkillFx.Glow);
        foreach (EnemyController e in new List<EnemyController>(EnemyController.Active))
        {
            if (e == null || e.IsDeadNow || e.IsCharmed || e.isObjective) continue;
            if (Vector2.Distance(e.transform.position, at) > 1.6f) continue;
            Ignite(e, Mathf.Max(2f, b.until - Time.time), b.damage, true, b.element);
        }
    }

    // ━━━ 凍える ━━━
    class Chill { public int stacks; public float last; }
    static readonly Dictionary<Component, Chill> chills = new Dictionary<Component, Chill>();

    public static void AddChill(Component c, float perHit)
    {
        if (c == null) return;
        if (!chills.TryGetValue(c, out Chill ch) || Time.time - ch.last > 3f) chills[c] = ch = new Chill();
        ch.stacks++; ch.last = Time.time;
        SkillParticles.Burst(c.transform.position + Vector3.up * 0.3f, Frost, 4, 1.5f, 0.3f, 0.07f);
        bool boss = SkillEffects.IsBoss(c);
        if (c is EnemyController e)
        {
            e.ApplySlow(Mathf.Max(0.3f, 1f - perHit * ch.stacks), 3f);
            if (ch.stacks >= 4 && !e.isObjective)
            {
                ch.stacks = 0;
                if (boss) e.ApplySlow(0.3f, 2f); else SkillStatus.Of(e).Stun(2f);
                SkillFx.Burst(e.transform.position, 0.4f, 1.6f, Frost, 0.5f, SkillFx.Glow);
            }
        }
        else if (c is PlayerController pc)
        {
            SkillStatus.Of(pc).Add(3f, speed: Mathf.Max(0.4f, 1f - perHit * ch.stacks));
            if (ch.stacks >= 4)
            {
                ch.stacks = 0;
                SkillStatus.Of(pc).Add(2f, speed: 0.02f);
                SkillFx.Burst(pc.transform.position, 0.4f, 2f, Frost, 0.5f, SkillFx.Glow);
            }
        }
    }

    // ━━━ 当たった（プレイヤーの武器 → 敵）━━━
    public static void OnHitEnemy(WeaponData d, EnemyController enemy, float damage, PlayerController owner, Vector3 from, WeaponElement element)
    {
        if (d == null || enemy == null) return;
        if (d.burnSeconds > 0f && !enemy.isObjective) Ignite(enemy, d.burnSeconds, damage * 0.15f, d.burnSpread, element);
        if (d.chillPerHit > 0f && !enemy.isObjective) AddChill(enemy, d.chillPerHit);
        if (d.healOnHit > 0f && owner != null)
        {
            owner.Heal(damage * d.healOnHit);
            SkillParticles.Burst(owner.transform.position + Vector3.up * 0.4f, Holy, 4, 1.2f, 0.4f, 0.08f);
        }
    }

    // ━━━ 当たった（敵の武器 → プレイヤー）━━━
    public static void OnHitPlayer(WeaponData d, PlayerController pc, float damage, EnemyController owner)
    {
        if (d == null || pc == null) return;
        if (d.burnSeconds > 0f) Ignite(pc, d.burnSeconds * 0.6f, damage * 0.08f, false, d.element);
        if (d.chillPerHit > 0f) AddChill(pc, d.chillPerHit);
        if (d.healOnHit > 0f && owner != null)
        {
            float heal = damage * d.healOnHit * 2f;
            owner.HealHP(heal);
            foreach (EnemyController e in EnemyController.Active)
                if (e != null && e != owner && !e.IsDeadNow && Vector2.Distance(e.transform.position, owner.transform.position) <= 3f) e.HealHP(heal * 0.5f);
            SkillFx.Burst(owner.transform.position, 0.3f, 2.4f, Holy, 0.4f);
        }
    }

    // ━━━ 疾風の剣：直線上の敵をまとめて斬る ━━━
    public static void LineSweep(Vector3 from, Vector3 through, float extra, float damage, bool critical, WeaponElement element, List<EnemyController> already)
    {
        Vector2 dir = through - from;
        if (dir.sqrMagnitude < 0.0001f) return;
        float len = dir.magnitude + extra;
        dir.Normalize();
        Vector3 end = from + (Vector3)(dir * len);
        Chapter4Runner.Line(from, end, new Color(0.8f, 1f, 0.9f, 0.8f), 0.08f, 0.2f);
        foreach (EnemyController e in new List<EnemyController>(EnemyController.Active))
        {
            if (e == null || e.IsDeadNow || e.IsCharmed || already.Contains(e)) continue;
            Vector2 rel = e.transform.position - from;
            float along = Vector2.Dot(rel, dir);
            float side = Mathf.Abs(rel.x * dir.y - rel.y * dir.x);
            if (along < 0f || along > len || side > 0.8f) continue;
            e.TakeDamage(damage, 0f, critical, element);
            e.OnMeleeHit(dir, critical, 1.2f);
            MeleeImpactEffect.PlaySlash(e.transform.position + Vector3.up * 0.15f, dir, element, critical);
        }
    }
}

// ★ 結界の魔導書：光の板（2026-11-02）
//   弾が来る方へ張る。板に触れた相手の弾（打ち消せる属性）を消し、hits 回で割れる。seconds で消える。持ち主1つにつき max 枚まで
public class BarrierPanel : MonoBehaviour
{
    static readonly List<BarrierPanel> all = new List<BarrierPanel>();
    Object owner;
    bool enemySide;
    int hits;
    float until;
    WeaponElement element;
    SpriteRenderer sr;
    float pool, poolMax;      // ★ 2026-11-09 岩壁の護符：HP（一撃×倍率）。0なら hits 回で割れる前の作り
    Sprite[] stages;          // ★ 無傷・ひび・崩れかけ

    public static bool CanPlace(Object owner, int max)
    {
        all.RemoveAll(p => p == null);
        int n = 0;
        foreach (BarrierPanel p in all) if (p.owner == owner) n++;
        return n < max;
    }

    // ★ 2026-11-09 岩壁の護符：HP を持つ壁（削り切られるまで残る。絵は残りで3段階）
    float breakDamage; Sprite breakSprite;   // ★ 2026-11-09 大地の守護盾：砕けた時に周りの敵へ

    public static void PlacePooled(Object owner, Vector3 at, Vector2 facing, float pool, float seconds, Sprite[] stages, WeaponElement element, bool enemySide, float breakRate = 0f, Sprite breakSprite = null)
    {
        Sprite first = stages != null && stages.Length > 0 ? stages[0] : null;
        Place(owner, at, facing, 1, seconds, first, element, enemySide);
        BarrierPanel p = all.Count > 0 ? all[all.Count - 1] : null;
        if (p == null) return;
        p.pool = p.poolMax = Mathf.Max(1f, pool); p.stages = stages; p.breakDamage = pool * breakRate; p.breakSprite = breakSprite;
        if (first != null) { float k = 1.6f / Mathf.Max(0.01f, first.bounds.size.y); p.transform.localScale = new Vector3(k, k, 1f); }
    }

    public static void Place(Object owner, Vector3 at, Vector2 facing, int hits, float seconds, Sprite sprite, WeaponElement element, bool enemySide)
    {
        at.z = 0f;
        GameObject go = new GameObject(enemySide ? "BarrierPanel_Enemy" : "BarrierPanel");
        go.transform.position = at;
        float angle = Mathf.Atan2(facing.y, facing.x) * Mathf.Rad2Deg;
        go.transform.rotation = Quaternion.Euler(0f, 0f, angle - 90f);
        BarrierPanel p = go.AddComponent<BarrierPanel>();
        p.owner = owner; p.enemySide = enemySide; p.hits = hits; p.until = Time.time + seconds; p.element = element;
        p.sr = go.AddComponent<SpriteRenderer>();
        p.sr.sprite = sprite;
        RenderLayers.Set(p.sr, "Effect"); p.sr.sortingOrder = 32;
        p.sr.color = new Color(1f, 1f, 1f, 0.85f);
        if (sprite != null) { float k = 1.1f / Mathf.Max(0.01f, sprite.bounds.size.x); go.transform.localScale = new Vector3(k, k, 1f); }
        all.Add(p);
        SkillFx.Burst(at, 0.3f, 1.4f, new Color(0.6f, 0.8f, 1f, 0.8f), 0.3f, SkillFx.Glow);
        Sound.PlayFirst("barrier", Sound.SkillCast, 0.6f);
    }

    void Update()
    {
        if (Time.time >= until || hits <= 0) { Break(); return; }
        if (sr != null) sr.color = new Color(0.8f, 0.9f, 1f, 0.55f + 0.3f * Mathf.Sin(Time.time * 6f));
        for (int i = WeaponProjectile.Active.Count - 1; i >= 0; i--)
        {
            WeaponProjectile b = WeaponProjectile.Active[i];
            if (b == null || b.isEnemyProjectile == enemySide) continue;
            if (WeaponAttributeSystem.GetResult(b.element, element, WeaponType.Defense) != CollisionResult.Cancel) continue;
            if (Vector2.Distance(b.transform.position, transform.position) > 0.6f) continue;
            SkillParticles.Burst(b.transform.position, new Color(0.7f, 0.85f, 1f, 0.9f), 6, 2f, 0.25f, 0.07f);
            if (enemySide) BattleEvents.RaiseEnemyBlocked(b.transform.position); else BattleEvents.RaisePlayerBlocked(b.transform.position);
            if (poolMax > 0f)
            {
                // ★ 2026-11-09 守りの計算：壁のHPから弾HPを引く。足りなければ弾を削って壁が崩れる
                if (pool < b.projectileHP) { b.projectileHP -= pool; pool = 0f; Break(); return; }
                pool -= b.projectileHP;
                ProjectileFall.Drop(b, transform.position);
                if (stages != null && stages.Length > 1 && sr != null)
                {
                    int idx = Mathf.Clamp(Mathf.FloorToInt((1f - pool / poolMax) * stages.Length), 0, stages.Length - 1);
                    sr.sprite = stages[idx];
                }
                if (pool <= 0f) { Break(); return; }
                continue;
            }
            Destroy(b.gameObject);
            hits--;
            if (hits <= 0) { Break(); return; }
        }
    }

    void Break()
    {
        SkillParticles.Burst(transform.position, new Color(0.7f, 0.85f, 1f, 0.8f), 10, 2f, 0.4f, 0.1f);
        if (breakDamage > 0f && !enemySide)
        {
            if (breakSprite != null) PlacedFrames.Play(transform.position, new[] { breakSprite }, 0.35f, 1.2f, Color.white);
            CameraShake.Shake(0.06f, 0.12f);
            foreach (EnemyController e in new List<EnemyController>(EnemyController.Active))
                if (e != null && !e.IsDeadNow && Vector2.Distance(e.transform.position, transform.position) <= 1.2f) e.TakeDamage(breakDamage, 0.5f, false, element);
        }
        Destroy(gameObject);
    }

    void OnDestroy() => all.Remove(this);
}
