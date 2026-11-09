using UnityEngine;

// ★ 4章：魔導の避雷針（プレイヤーの守り。2026-11-02）
//   近くを飛ぶ敵の魔法の弾を、避雷針へ引き寄せて吸う（物理・血の弾は引き寄せない）。
//   absorbCount 個吸うと、プレイヤーの近くの敵へ雷を1回落とす（武器の一撃の2.5倍）。ふつうの守り（体当たり）もそのまま
public class LightningRodGuard : MonoBehaviour
{
    WeaponBase weapon;
    WeaponData data;
    int absorbed;
    Transform player;

    static readonly Color Spark = new Color(0.6f, 0.85f, 1f, 1f);

    public static void Attach(WeaponBase weapon, WeaponData data)
    {
        LightningRodGuard g = weapon.GetComponent<LightningRodGuard>();
        if (data == null || (data.rodAbsorbCount <= 0 && !data.tauntPull)) { if (g != null) Destroy(g); return; }
        if (g == null) g = weapon.gameObject.AddComponent<LightningRodGuard>();
        g.weapon = weapon; g.data = data;
    }

    void Update()
    {
        if (weapon == null || data == null) return;
        Vector3 rod = transform.position;
        for (int i = WeaponProjectile.Active.Count - 1; i >= 0; i--)
        {
            WeaponProjectile p = WeaponProjectile.Active[i];
            if (p == null || !p.isEnemyProjectile) continue;
            // 避雷針は魔法の弾だけ。挑発の大盾（tauntPull）は打ち消せる弾を全部引き寄せる（5章）
            if (data.tauntPull) { if (WeaponAttributeSystem.GetResult(p.element, weapon.element, WeaponType.Defense) != CollisionResult.Cancel) continue; }
            else if (p.element != WeaponElement.Magic) continue;
            float d = Vector2.Distance(p.transform.position, rod);
            if (d > data.rodPullRadius) continue;
            if (d < 0.35f)
            {
                if (data.tauntPull) continue;   // ★ 2026-11-08 守護の大盾：引き寄せるだけ。消すのは盾の一振り（守りの計算）
                Absorb(p);
                continue;
            }
            p.Steer(rod - p.transform.position, 8f);   // 避雷針へ曲がる
        }
    }

    void Absorb(WeaponProjectile p)
    {
        SkillParticles.Burst(p.transform.position, Spark, 6, 2f, 0.25f, 0.07f);
        BattleEvents.RaisePlayerBlocked(p.transform.position);
        Destroy(p.gameObject);
        absorbed++;
        if (data.rodAbsorbCount <= 0 || absorbed < data.rodAbsorbCount) return;
        absorbed = 0;
        Strike();
    }

    // 近くの敵へ雷を落とす
    void Strike()
    {
        if (player == null)
        {
            GameObject pl = GameObject.FindGameObjectWithTag("Player");
            if (pl != null) player = pl.transform;
        }
        Vector3 center = player != null ? player.position : transform.position;
        EnemyController target = null;
        float best = 4.5f;
        foreach (EnemyController e in EnemyController.Active)
        {
            if (e == null || e.IsDeadNow || e.IsCharmed) continue;
            float d = Vector2.Distance(center, e.transform.position);
            if (d < best) { best = d; target = e; }
        }
        if (target == null) return;
        float damage = weapon.AllOutDamage(out bool critical) * 2.5f;
        Vector3 top = target.transform.position + new Vector3(0f, 3f, 0f);
        Chapter4Runner.Bolt(top, target.transform.position, Spark, 0.12f);
        Chapter4Runner.Bolt(transform.position, top, new Color(0.6f, 0.85f, 1f, 0.5f), 0.04f);
        SkillFx.Burst(target.transform.position, 0.3f, 1.5f, new Color(0.6f, 0.85f, 1f, 0.8f), 0.3f, SkillFx.Glow);
        CameraShake.Shake(0.06f, 0.12f);
        target.TakeDamage(damage, 0f, critical, WeaponElement.Magic);
        target.OnMeleeHit(Vector2.down, critical, 1.2f);
    }
}
