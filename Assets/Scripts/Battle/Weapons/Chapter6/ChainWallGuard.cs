using UnityEngine;

// ★ 2026-11-09 裁きの鎖（6章・魔法の守り・壁）：自分と一番近い敵の間に鎖を張り、鎖に触れた魔法の弾を削る。
//   鎖全体で防ぐ力（一撃×守りの倍率）を持ち、尽きると切れて、張り直すまで間がある。敵が動けば鎖も向きを変える。
//   鎖の絵は WeaponData.partSprites[0]（1片を並べる）。武器本体は振らない（MeleeWeapon.ApplyWeaponData から付ける）
public class ChainWallGuard : MonoBehaviour
{
    const int Links = 14;
    WeaponBase weapon;
    WeaponData data;
    SpriteRenderer[] links;
    float pool, refillAt;
    bool broken;

    public static void Attach(WeaponBase weapon, WeaponData data)
    {
        ChainWallGuard g = weapon.GetComponent<ChainWallGuard>();
        if (data == null || !data.chainWall) { if (g != null) Destroy(g); return; }
        if (g == null) g = weapon.gameObject.AddComponent<ChainWallGuard>();
        g.weapon = weapon; g.data = data; g.Build();
    }

    void Build()
    {
        if (links != null) foreach (SpriteRenderer s in links) if (s != null) Destroy(s.gameObject);
        links = new SpriteRenderer[Links];
        Sprite sp = data.partSprites != null && data.partSprites.Length > 0 ? data.partSprites[0] : null;
        SpriteRenderer mine = GetComponent<SpriteRenderer>();
        for (int i = 0; i < Links; i++)
        {
            GameObject o = new GameObject("Link" + i);
            links[i] = o.AddComponent<SpriteRenderer>();
            links[i].sprite = sp;
            if (mine != null) { RenderLayers.Set(links[i], RenderLayers.Get(mine)); links[i].sortingOrder = mine.sortingOrder - 1; }
            o.transform.localScale = transform.lossyScale;
            o.SetActive(false);
        }
        pool = Pool();
    }

    float Pool() => Mathf.Max(1f, weapon.AllOutDamage(out _) * Mathf.Max(1f, data.blockMultiplier));

    void Update()
    {
        if (links == null || weapon == null) return;
        Transform player = PlayerController.Current != null ? PlayerController.Current.transform : null;
        if (player == null) { Hide(); return; }
        if (broken)
        {
            Hide();
            if (Time.time >= refillAt) { broken = false; pool = Pool(); SkillFx.Burst(transform.position, 0.2f, 1f, new Color(1f, 0.95f, 0.7f, 0.6f), 0.2f); }
            return;
        }
        // 一番近い敵
        EnemyController near = null; float best = Mathf.Max(weapon.attackRange * 1.6f, 3f);
        foreach (EnemyController e in EnemyController.Active)
        {
            if (e == null || e.IsDeadNow || e.IsCharmed) continue;
            float d = Vector2.Distance(e.transform.position, player.position);
            if (d < best) { best = d; near = e; }
        }
        if (near == null) { Hide(); return; }
        Vector2 a = player.position, b = near.transform.position;
        Vector2 dir = (b - a).normalized; float len = Vector2.Distance(a, b);
        float ang = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;
        for (int i = 0; i < Links; i++)
        {
            float t = (i + 0.5f) / Links;
            links[i].gameObject.SetActive(true);
            links[i].transform.position = (Vector3)(a + dir * (len * t));
            links[i].transform.rotation = Quaternion.Euler(0f, 0f, ang);
            links[i].color = new Color(1f, 1f, 1f, 0.7f + 0.2f * Mathf.Sin(Time.time * 5f + i));
        }
        // 鎖に触れた弾を削る
        for (int i = WeaponProjectile.Active.Count - 1; i >= 0; i--)
        {
            WeaponProjectile p = WeaponProjectile.Active[i];
            if (p == null || !p.isEnemyProjectile) continue;
            if (WeaponAttributeSystem.GetResult(p.element, weapon.element, WeaponType.Defense) != CollisionResult.Cancel) continue;
            Vector2 v = (Vector2)p.transform.position - a;
            float along = Vector2.Dot(v, dir);
            if (along < 0.3f || along > len - 0.3f) continue;
            if (Mathf.Abs(v.x * dir.y - v.y * dir.x) > 0.35f) continue;
            HitEffectManager.PlayClashEffect(p.transform.position);
            BattleEvents.RaisePlayerBlocked(p.transform.position);
            if (pool < p.projectileHP) { p.projectileHP -= pool; pool = 0f; }
            else { pool -= p.projectileHP; ProjectileFall.Drop(p, p.transform.position); }
            if (pool <= 0f)
            {
                broken = true; refillAt = Time.time + data.chainWallRefill;
                SkillParticles.Burst(p.transform.position, new Color(1f, 0.95f, 0.7f, 1f), 10, 2.5f, 0.3f, 0.08f);
                break;
            }
        }
    }

    void Hide() { if (links != null) foreach (SpriteRenderer s in links) if (s != null) s.gameObject.SetActive(false); }
    void OnDestroy() { if (links != null) foreach (SpriteRenderer s in links) if (s != null) Destroy(s.gameObject); }
}
