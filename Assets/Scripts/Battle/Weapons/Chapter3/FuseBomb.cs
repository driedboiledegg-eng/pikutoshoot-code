using System.Collections.Generic;
using UnityEngine;

// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
// ★ 3章：発破筒（2026-10-30）
//   筒が山なりに飛んで、狙った所に落ちる → 導火線が火花を散らして fuse 秒 → 大爆発
//   爆風は相手に当たり、相手の弾も消す。落ちた所に赤い輪が出る
//   プレイヤーの筒は敵に、敵の筒はプレイヤーに当たる
//   ★ 2026-10-31 弾と同じように止められる（プレイヤーは動けないので、以前は敵の筒が必ず当たっていた）：
//     ・敵の筒：プレイヤーの防御の武器（打ち消せる属性）が筒へ飛んでいき、触れると弾き飛ばす。振っている近接の武器・防御の弾も弾く
//     ・プレイヤーの筒：近くに落ちると、敵の防御の近接武器（打ち消せる属性・使える時）が弾き飛ばす
//     弾かれた筒は、弾いた側から離れる向きへ転がって、その場ですぐ爆発する（爆風は今まで通り相手にだけ当たる）
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
public class FuseBomb : MonoBehaviour
{
    // ★ 飛んでいる・燃えている筒の名簿（防御の武器が狙うため）
    public static readonly List<FuseBomb> Active = new List<FuseBomb>();
    void OnEnable() { if (!Active.Contains(this)) Active.Add(this); }
    void OnDisable() => Active.Remove(this);

    public bool ByPlayer => byPlayer;
    public WeaponElement Element => element;
    public bool Knocked => knocked;
    bool knocked, explodeOnLand;
    float guardCheck;
    const float KnockReach = 0.7f;   // 武器が筒に触れたとみなす距離
    Vector3 from, to;
    float flight, fuse, radius, damage, breakRate, t;
    bool critical, byPlayer, landed;
    WeaponElement element;
    List<UniqueEffect> effects;
    SpriteRenderer sr;
    float spin;

    static readonly Color Fire = new Color(1f, 0.55f, 0.2f, 0.9f);

    // ★ 2026-11-02 霜の機雷：落ちた後、相手がこの距離まで来たらすぐ爆発する（0なら導火線のまま）
    [HideInInspector] public float triggerRadius;

    public static FuseBomb Throw(Vector3 from, Vector3 to, float speed, float fuse, float radius, float damage, float breakRate,
        bool critical, WeaponElement element, Sprite sprite, Vector3 scale, bool byPlayer, List<UniqueEffect> effects = null)
    {
        from.z = 0f; to.z = 0f;
        GameObject go = new GameObject(byPlayer ? "FuseBomb" : "FuseBomb_Enemy");
        go.transform.position = from;
        FuseBomb b = go.AddComponent<FuseBomb>();
        b.from = from; b.to = to;
        b.flight = Mathf.Clamp(Vector2.Distance(from, to) / Mathf.Max(1f, speed), 0.25f, 1.1f);
        b.fuse = fuse; b.radius = radius; b.damage = damage; b.breakRate = breakRate;
        b.critical = critical; b.byPlayer = byPlayer; b.element = element; b.effects = effects;
        b.sr = go.AddComponent<SpriteRenderer>();
        b.sr.sprite = sprite;
        RenderLayers.Set(b.sr, "Effect");
        b.sr.sortingOrder = 30;
        go.transform.localScale = scale;
        b.spin = Random.Range(500f, 720f) * (Random.value < 0.5f ? -1f : 1f);
        return b;
    }

    void Update()
    {
        t += Time.deltaTime;
        if (!landed)
        {
            float k = Mathf.Clamp01(t / flight);
            Vector3 p = Vector3.Lerp(from, to, k);
            p.y += Mathf.Sin(k * Mathf.PI) * Mathf.Min(1.6f, Vector2.Distance(from, to) * 0.35f);   // 山なり
            transform.position = p;
            transform.Rotate(0f, 0f, spin * Time.deltaTime);
            if (k >= 1f) Land();
            else TryIntercept();
            return;
        }
        TryIntercept();
        if (this == null) return;
        if (triggerRadius > 0f && Triggered()) { Explode(); return; }
        // 導火線：火花が散り、筒が赤く明滅して、だんだん速くなる
        float left = fuse - t;
        float beat = Mathf.Sin(t * Mathf.Lerp(8f, 30f, 1f - Mathf.Clamp01(left / fuse)));
        if (sr != null) sr.color = Color.Lerp(Color.white, new Color(1f, 0.45f, 0.3f), 0.5f + 0.5f * beat);
        if (Random.value < 0.5f)
            SkillParticles.Burst(transform.position + new Vector3(0.1f, 0.2f, 0f), new Color(1f, 0.85f, 0.4f, 1f), 1, 1.2f, 0.25f, 0.06f);
        if (left <= 0f) Explode();
    }

    void Land()
    {
        if (explodeOnLand) { transform.position = to; Explode(); return; }
        landed = true;
        t = 0f;
        transform.position = to;
        transform.rotation = Quaternion.Euler(0f, 0f, Random.Range(-30f, 30f));
        SkillParticles.Burst(to, new Color(0.7f, 0.6f, 0.5f, 0.8f), 6, 1.5f, 0.3f, 0.08f, 3f);
        // 爆発する範囲を、赤い輪で知らせる
        SkillFx.Burst(to, radius * 2f, radius * 2f, new Color(1f, 0.3f, 0.2f, byPlayer ? 0.25f : 0.45f), fuse);
    }

    // ━━━ 弾かれる ━━━
    void TryIntercept()
    {
        if (knocked) return;
        if (!byPlayer) InterceptByPlayer();
        else
        {
            guardCheck -= Time.deltaTime;
            if (guardCheck <= 0f) { guardCheck = 0.15f; InterceptByEnemy(); }
        }
    }

    // 敵の筒を、プレイヤーの防御の武器・振っている近接の武器・防御の弾が弾く
    void InterceptByPlayer()
    {
        Vector3 p = transform.position;
        Vector3 center = PlayerPos();
        WeaponSlotManager slots = WeaponSlotManager.Instance;
        if (slots != null)
            foreach (WeaponBase w in slots.ActiveWeapons)
            {
                if (w == null || !w.gameObject.activeInHierarchy) continue;
                bool guard = w.weaponType == WeaponType.Defense && CanCancel(w.element, WeaponType.Defense);
                bool swing = w.weaponType != WeaponType.Defense && w is MeleeWeapon && w.CurrentState == WeaponState.Firing;
                if (!guard && !swing) continue;
                if (Vector2.Distance(w.transform.position, p) > KnockReach) continue;
                Knock(p - center, w.transform.position);
                return;
            }
        for (int i = WeaponProjectile.Active.Count - 1; i >= 0; i--)
        {
            WeaponProjectile d = WeaponProjectile.Active[i];
            if (d == null || d.isEnemyProjectile || d.weaponType != WeaponType.Defense) continue;
            if (!CanCancel(d.element, WeaponType.Defense)) continue;
            if (Vector2.Distance(d.transform.position, p) > KnockReach) continue;
            Vector3 at = d.transform.position;
            ProjectileFall.Drop(d, p);
            Knock(p - center, at);
            return;
        }
    }

    // プレイヤーの筒を、近くの敵の防御の近接武器が弾く
    void InterceptByEnemy()
    {
        Vector3 p = transform.position;
        float reach = landed ? radius + 0.4f : 1.0f;
        foreach (EnemyController e in EnemyController.Active)
        {
            if (e == null || e.IsDeadNow || e.IsCharmed) continue;
            if (Vector2.Distance(e.transform.position, p) > reach) continue;
            foreach (EnemyMeleeWeapon g in e.GetComponentsInChildren<EnemyMeleeWeapon>())
            {
                if (g == null || !g.TryParryBomb(p, element)) continue;
                Knock(p - e.transform.position, e.transform.position);
                return;
            }
        }
    }

    bool CanCancel(WeaponElement guardElement, WeaponType guardType) =>
        WeaponAttributeSystem.GetResult(element, guardElement, guardType) == CollisionResult.Cancel;

    static Vector3 PlayerPos()
    {
        GameObject pl = GameObject.FindGameObjectWithTag("Player");
        return pl != null ? pl.transform.position : Vector3.zero;
    }

    // 弾いた側から離れる向きへ転がし、着いたらすぐ爆発
    void Knock(Vector3 away, Vector3 hitAt)
    {
        knocked = true;
        Vector2 dir = away;
        if (dir.sqrMagnitude < 0.0001f) dir = Random.insideUnitCircle;
        dir.Normalize();
        MeleeImpactEffect.PlayParry(transform.position, (Vector3)dir);
        if (byPlayer) BattleEvents.RaiseEnemyBlocked(transform.position);
        else BattleEvents.RaisePlayerBlocked(transform.position);
        from = transform.position;
        to = from + (Vector3)(dir * (radius + 1.2f));
        flight = 0.3f;
        t = 0f;
        landed = false;
        explodeOnLand = true;
    }

    // ★ 2026-11-02 霜の機雷：プレイヤーの機雷は敵が、敵の機雷はプレイヤーの武器（かプレイヤー）が近づくと爆発
    bool Triggered()
    {
        Vector3 p = transform.position;
        if (byPlayer)
        {
            foreach (EnemyController e in EnemyController.Active)
                if (e != null && !e.IsDeadNow && !e.IsCharmed && Vector2.Distance(e.transform.position, p) <= triggerRadius) return true;
            return false;
        }
        if (Vector2.Distance(PlayerPos(), p) <= triggerRadius) return true;
        WeaponSlotManager slots = WeaponSlotManager.Instance;
        if (slots != null)
            foreach (WeaponBase w in slots.ActiveWeapons)
                if (w != null && w.gameObject.activeInHierarchy && Vector2.Distance(w.transform.position, p) <= triggerRadius) return true;
        return false;
    }

    void Explode()
    {
        Vector3 p = transform.position;
        SkillFx.Burst(p, 0.4f, radius * 2.2f, Fire, 0.4f, SkillFx.Glow);
        SkillFx.Burst(p, 0.3f, radius * 2.4f, new Color(1f, 0.85f, 0.5f, 0.85f), 0.35f);
        SkillParticles.Burst(p, Fire, 30, 5f, 0.55f, 0.16f);
        SkillParticles.Burst(p, new Color(0.35f, 0.3f, 0.28f, 0.8f), 14, 2.5f, 0.8f, 0.2f, -1f);
        CameraShake.Shake(0.14f, 0.22f);
        Sound.PlayFirst("explosion", Sound.EnemyHit, 1f);

        // 爆風は相手の弾を消す
        for (int i = WeaponProjectile.Active.Count - 1; i >= 0; i--)
        {
            WeaponProjectile w = WeaponProjectile.Active[i];
            if (w == null || w.isEnemyProjectile != byPlayer) continue;
            if (Vector2.Distance(w.transform.position, p) > radius) continue;
            SkillParticles.Burst(w.transform.position, Fire, 4, 1.5f, 0.2f, 0.07f);
            Destroy(w.gameObject);
        }

        if (byPlayer)
        {
            foreach (EnemyController e in new List<EnemyController>(EnemyController.Active))
            {
                if (e == null || e.IsDeadNow || e.IsCharmed) continue;
                if (Vector2.Distance(e.transform.position, p) > radius) continue;
                e.TakeDamage(damage, breakRate, critical, element);
                e.OnMeleeHit(e.transform.position - p, critical, 2f);
                if (effects == null) continue;
                foreach (UniqueEffect u in effects)
                {
                    if (u.effectType == UniqueEffectType.SlowEnemy) e.ApplySlow(u.effectValue, u.duration);
                    else if (u.effectType == UniqueEffectType.DefenseDown) e.ApplyDefenseDown(u.effectValue, u.duration);
                }
            }
        }
        else
        {
            GameObject pl = GameObject.FindGameObjectWithTag("Player");
            PlayerController pc = pl != null ? pl.GetComponent<PlayerController>() : null;
            if (pc != null && Vector2.Distance(pc.transform.position, p) <= radius) pc.TakeDamage(damage, element);
        }
        Destroy(gameObject);
    }
}
