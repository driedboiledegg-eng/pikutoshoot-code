using UnityEngine;

// ★ 2026-11-08 浮遊宝珠（4章・守り）：宝珠が本体（台座）から離れ、弾の来る側をゆっくり漂って触れた弾を消す。
//   防ぐ力（一撃×守りの倍率）を使い切ると台座へ戻って満たし、また出る。絵は WeaponData.partSprites[0]
public class FloatingOrbGuard : MonoBehaviour
{
    WeaponBase weapon;
    WeaponData data;
    Transform orb;
    SpriteRenderer orbSr;
    float pool, refillTimer;
    bool returning;

    public static void Attach(WeaponBase weapon, WeaponData data)
    {
        FloatingOrbGuard g = weapon.GetComponent<FloatingOrbGuard>();
        if (data == null || !data.floatingOrb) { if (g != null) Destroy(g); return; }
        if (g == null) g = weapon.gameObject.AddComponent<FloatingOrbGuard>();
        g.weapon = weapon; g.data = data;
        g.Build();
    }

    void Build()
    {
        if (orb != null) Destroy(orb.gameObject);
        GameObject o = new GameObject("FloatingOrb");
        o.transform.position = transform.position;
        o.transform.localScale = transform.lossyScale;
        orb = o.transform;
        orbSr = o.AddComponent<SpriteRenderer>();
        orbSr.sprite = data.partSprites != null && data.partSprites.Length > 0 ? data.partSprites[0] : data.weaponSprite;
        SpriteRenderer mine = GetComponent<SpriteRenderer>();
        if (mine != null) { RenderLayers.Set(orbSr, RenderLayers.Get(mine)); orbSr.sortingOrder = mine.sortingOrder + 1; }
        pool = Pool();
    }

    float Pool()
    {
        float dmg = weapon.AllOutDamage(out _);
        return Mathf.Max(1f, dmg * Mathf.Max(1f, data.blockMultiplier));
    }

    void Update()
    {
        if (orb == null || data == null) return;
        Vector3 home = transform.position;
        if (returning)
        {
            orb.position = Vector3.MoveTowards(orb.position, home, data.orbSpeed * 1.5f * Time.deltaTime);
            orbSr.color = new Color(1f, 1f, 1f, 0.5f);
            if (Vector2.Distance(orb.position, home) < 0.1f && (refillTimer += Time.deltaTime) >= 1f)
            {
                refillTimer = 0f; pool = Pool(); returning = false;
                SkillFx.Burst(home, 0.2f, 1f, new Color(0.8f, 0.7f, 1f, 0.6f), 0.2f);
            }
            return;
        }
        orbSr.color = Color.white;
        // 近づいてくる敵の弾（打ち消せる物）のうち、プレイヤーに一番近い物へ漂う
        Vector3 center = PlayerController.Current != null ? PlayerController.Current.transform.position : home;
        WeaponProjectile best = null; float bestD = Mathf.Max(weapon.attackRange, 3f);
        foreach (WeaponProjectile p in WeaponProjectile.Active)
        {
            if (p == null || !p.isEnemyProjectile) continue;
            if (WeaponAttributeSystem.GetResult(p.element, weapon.element, WeaponType.Defense) != CollisionResult.Cancel) continue;
            if (!DamageDistributionHelper.IsApproaching(center, p)) continue;
            float d = Vector2.Distance(center, p.transform.position);
            if (d < bestD) { bestD = d; best = p; }
        }
        Vector3 goal = best != null ? best.transform.position : Vector3.Lerp(home, center, 0.3f);
        orb.position = Vector3.MoveTowards(orb.position, goal, data.orbSpeed * Time.deltaTime);
        orb.position += new Vector3(0f, Mathf.Sin(Time.time * 3f) * 0.004f, 0f);

        // 触れた弾を削る
        for (int i = WeaponProjectile.Active.Count - 1; i >= 0; i--)
        {
            WeaponProjectile p = WeaponProjectile.Active[i];
            if (p == null || !p.isEnemyProjectile) continue;
            if (Vector2.Distance(p.transform.position, orb.position) > 0.35f) continue;
            if (WeaponAttributeSystem.GetResult(p.element, weapon.element, WeaponType.Defense) != CollisionResult.Cancel) continue;
            HitEffectManager.PlayClashEffect(p.transform.position);
            BattleEvents.RaisePlayerBlocked(p.transform.position);
            if (pool < p.projectileHP) { p.projectileHP -= pool; pool = 0f; }
            else { pool -= p.projectileHP; ProjectileFall.Drop(p, orb.position); }
            if (pool <= 0f) { returning = true; break; }
        }
    }

    void OnDestroy() { if (orb != null) Destroy(orb.gameObject); }
}
