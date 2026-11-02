using System.Collections.Generic;
using UnityEngine;

// ★ 4章：蒸気の噴出口（プレイヤーの守り。2026-11-02）
//   近くに打ち消せる敵の弾が minBullets 個以上たまった時だけ、扇に蒸気を噴いて全部まとめて消し、近くの敵を押し返す。
//   1発ずつの弾には反応しない（武器のふつうの狙い・攻撃は止める：WeaponBase.SuppressTargeting）。噴いた後は攻撃の間隔だけ待つ
public class SteamVentGuard : MonoBehaviour
{
    WeaponBase weapon;
    WeaponData data;
    float cooldown;
    Transform player;

    static readonly Color Steam = new Color(0.95f, 0.97f, 1f, 0.85f);
    readonly List<WeaponProjectile> found = new List<WeaponProjectile>();

    public static void Attach(WeaponBase weapon, WeaponData data)
    {
        SteamVentGuard g = weapon.GetComponent<SteamVentGuard>();
        if (data == null || data.ventMinBullets <= 0) { if (g != null) Destroy(g); return; }
        if (g == null) g = weapon.gameObject.AddComponent<SteamVentGuard>();
        g.weapon = weapon; g.data = data;
    }

    void Update()
    {
        if (weapon == null || data == null) return;
        if (player == null)
        {
            GameObject pl = GameObject.FindGameObjectWithTag("Player");
            if (pl == null) return;
            player = pl.transform;
        }
        cooldown -= Time.deltaTime * SkillStatus.Speed(player.GetComponent<PlayerController>());
        if (cooldown > 0f) return;

        float range = data.attackRange;
        found.Clear();
        Vector2 sum = Vector2.zero;
        foreach (WeaponProjectile p in WeaponProjectile.Active)
        {
            if (p == null || !p.isEnemyProjectile) continue;
            if (WeaponAttributeSystem.GetResult(p.element, weapon.element, WeaponType.Defense) != CollisionResult.Cancel) continue;
            if (Vector2.Distance(player.position, p.transform.position) > range) continue;
            if (!DamageDistributionHelper.IsApproaching(player.position, p)) continue;
            found.Add(p);
            sum += (Vector2)(p.transform.position - player.position);
        }
        if (found.Count < data.ventMinBullets) return;

        // 噴く
        cooldown = data.firingDuration + data.postFireDuration + data.chargingDuration;
        Vector2 dir = sum.sqrMagnitude > 0.0001f ? sum.normalized : Vector2.up;
        Vector3 mouth = player.position + (Vector3)(dir * 0.9f);
        for (int i = 0; i < 5; i++)
        {
            Vector3 puff = player.position + (Vector3)(Quaternion.Euler(0f, 0f, (i - 2) * 22f) * dir * (range * 0.55f));
            SkillFx.Burst(puff, 0.4f, range * 0.9f, Steam, 0.5f, SkillFx.Glow);
        }
        SkillParticles.Burst(mouth, Steam, 30, 5f, 0.6f, 0.2f, -1f);
        Sound.PlayFirst("steam", Sound.MeleeSwing, 0.9f);
        foreach (WeaponProjectile p in found)
        {
            if (p == null) continue;
            BattleEvents.RaisePlayerBlocked(p.transform.position);
            ProjectileFall.Drop(p, player.position);
        }
        foreach (EnemyController e in new List<EnemyController>(EnemyController.Active))
        {
            if (e == null || e.IsDeadNow || e.IsCharmed || e.isObjective) continue;
            Vector2 away = e.transform.position - player.position;
            if (away.magnitude > range * 0.8f) continue;
            e.OnMeleeHit(away, false, 3f);
        }
        weapon.transform.position = mouth;   // 噴いた向きへ武器が向く（軌道へはすぐ戻る）
    }
}
