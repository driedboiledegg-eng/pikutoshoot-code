using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
// ★ 4章（蒸気機関の雪国）の武器の仕組み（2026-11-02）。値は WeaponData の「4章」の項目
//   弾が当たった時（WeaponProjectile から）・近接で斬った時（MeleeWeapon から）に呼ぶ
//   ・鉤縄銃：当てた敵をプレイヤーの方へ引きずる（敵が撃つと、プレイヤーの武器が少し止まる）
//   ・衝角砲：当てた敵を大きく押し返し、押された先の敵にもダメージ
//   ・歯車弾：当てた敵に歯車が食い込み、削り続ける（GearGrind）
//   ・雷撃コイル・大放電：敵から敵へ跳ね、跳ねるたびに強くなる（大放電は最後に最初の敵へ戻る）
//   ・蒸気杭打ち機：当てた敵のすぐ後ろの敵にも同じダメージ。大杭打ち機は蒸気が噴き出して押し返す
//   ・調合の双剣：赤と青の薬が同じ相手に両方付くと爆発
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
public static class Chapter4Hits
{
    static readonly Color Spark = new Color(0.55f, 0.85f, 1f, 1f);
    static readonly Color Steam = new Color(0.95f, 0.97f, 1f, 0.8f);
    static readonly Color Red = new Color(1f, 0.3f, 0.3f, 1f);
    static readonly Color Blue = new Color(0.35f, 0.6f, 1f, 1f);
    static readonly Color Mix = new Color(0.85f, 0.45f, 1f, 1f);

    static bool Alive(EnemyController e) => e != null && !e.IsDeadNow && !e.IsCharmed;

    static Vector3 PlayerPos()
    {
        GameObject pl = GameObject.FindGameObjectWithTag("Player");
        return pl != null ? pl.transform.position : Vector3.zero;
    }

    // ━━━ 弾がプレイヤーの側から敵に当たった。true なら弾はここで消える ━━━
    public static bool OnProjectileHitEnemy(WeaponProjectile p, EnemyController enemy, float damage)
    {
        WeaponData d = p.source;
        if (d == null || enemy == null) return false;
        Vector2 dir = p.MoveDirection.sqrMagnitude > 0.0001f ? p.MoveDirection : Vector2.up;

        if (d.pullDistance > 0f && !enemy.isObjective) Pull(enemy, d.pullDistance);
        if (d.ramCollisionRate > 0f) RamCollision(enemy, dir, damage, d.ramCollisionRate, p.element);
        if (d.grindSeconds > 0f && !enemy.isObjective)
        {
            GearGrind.Attach(enemy, d.grindSeconds, damage * d.grindDamageRate, p.element, p.GetComponentInChildren<SpriteRenderer>(), 0f, d.grindOrbitRadius);   // ★ 2026-11-09 土星の血環は周りを回る
            return true;
        }
        if (d.lightningJumps > 0)
        {
            Lightning(enemy, damage, d, p.element);
            return true;
        }
        return false;
    }

    // ━━━ 敵の弾がプレイヤーに当たった ━━━
    public static void OnProjectileHitPlayer(WeaponProjectile p, PlayerController pc)
    {
        WeaponData d = p.source;
        if (d == null || pc == null) return;
        if (d.pullDistance > 0f) SkillEffects.Stun(pc, 0.9f);                  // 鉤に武器を引っかけられ、少し止まる
        if (d.ramCollisionRate > 0f) SkillEffects.Slow(pc, 0.6f, 1.5f);         // 武器を押しのけられる
        if (d.grindSeconds > 0f) SkillEffects.Slow(pc, 0.7f, d.grindSeconds);   // 武器に歯車が食い込む
    }

    // ━━━ 2026-11-08 投擲式ハンマー：着弾の衝撃波（周りの敵を傷つけて押し返す）━━━
    public static void ImpactShock(Vector3 at, WeaponData d, float damage, WeaponElement element)
    {
        float r = d.impactShockRadius;
        PlacedFrames.Play(at, d.placedSprites, 0.35f, r, new Color(0.9f, 0.95f, 1f, 0.9f));
        CameraShake.Shake(0.05f, 0.1f);
        List<EnemyController> hit = new List<EnemyController>();
        foreach (EnemyController e in EnemyController.Active)
            if (Alive(e) && Vector2.Distance(e.transform.position, at) <= r) hit.Add(e);
        foreach (EnemyController e in hit)
        {
            Vector2 dir = (Vector2)(e.transform.position - at);
            if (dir.sqrMagnitude < 0.01f) dir = Vector2.up;
            e.TakeDamage(damage * d.impactShockRate, 0f, false, element);
            if (!e.isObjective) e.OnMeleeHit(dir.normalized, false, 2f);
        }
    }

    // ━━━ 鉤縄：プレイヤーの方へ引きずる（ボスは半分）━━━
    public static void Pull(EnemyController enemy, float distance)
    {
        if (!Alive(enemy)) return;
        if (SkillEffects.IsBoss(enemy)) distance *= 0.5f;
        Chapter4Runner.Run(PullRoutine(enemy, distance));
    }

    static IEnumerator PullRoutine(EnemyController enemy, float distance)
    {
        Vector3 player = PlayerPos();
        Vector3 start = enemy.transform.position;
        Vector2 toPlayer = player - start;
        float room = Mathf.Max(0f, toPlayer.magnitude - 1.4f);   // プレイヤーの目の前までは寄せない
        float move = Mathf.Min(distance, room);
        if (move <= 0.05f) yield break;
        Vector3 end = start + (Vector3)(toPlayer.normalized * move);
        enemy.PauseMovement(0.6f);
        Chapter4Runner.Line(player, start, new Color(0.75f, 0.7f, 0.6f, 0.9f), 0.04f, 0.3f);
        float t = 0f;
        while (t < 0.3f)
        {
            if (!Alive(enemy)) yield break;
            t += Time.deltaTime;
            enemy.transform.position = Vector3.Lerp(start, end, Mathf.SmoothStep(0f, 1f, t / 0.3f));
            yield return null;
        }
        if (!Alive(enemy)) yield break;   // ★ 2026-12-27 引き寄せ切った時に、もう倒れて消えていることがある
        SkillParticles.Burst(enemy.transform.position, new Color(0.9f, 0.95f, 1f, 0.8f), 6, 1.5f, 0.3f, 0.08f);
    }

    // ━━━ 衝角砲：押された敵がぶつかった（後ろの）敵にもダメージ ━━━
    static void RamCollision(EnemyController hit, Vector2 dir, float damage, float rate, WeaponElement element)
    {
        dir.Normalize();
        if (!hit.isObjective) hit.OnMeleeHit(dir, false, 4f);
        Vector3 origin = hit.transform.position;
        bool any = false;
        foreach (EnemyController e in new List<EnemyController>(EnemyController.Active))
        {
            if (!Alive(e) || e == hit) continue;
            Vector2 rel = e.transform.position - origin;
            float along = Vector2.Dot(rel, dir);
            float side = Mathf.Abs(rel.x * dir.y - rel.y * dir.x);
            if (along < 0f || along > 2.0f || side > 0.8f) continue;
            e.TakeDamage(damage * rate, 0f, false, element);
            e.OnMeleeHit(dir, false, 2f);
            any = true;
        }
        if (any)
        {
            SkillFx.Burst(origin + (Vector3)(dir * 0.5f), 0.3f, 1.4f, new Color(1f, 0.85f, 0.5f, 0.8f), 0.25f);
            CameraShake.Shake(0.04f, 0.1f);
        }
    }

    // ━━━ 雷：跳ねるたびに強くなる ━━━
    public static void Lightning(EnemyController first, float damage, WeaponData d, WeaponElement element)
    {
        Chapter4Runner.Run(LightningRoutine(first, damage, d.lightningJumps, d.lightningRamp, d.lightningRange, d.lightningReturn, element));
    }

    static IEnumerator LightningRoutine(EnemyController first, float damage, int jumps, float ramp, float range, bool back, WeaponElement element)
    {
        List<EnemyController> hit = new List<EnemyController> { first };
        Vector3 at = first != null ? first.transform.position : Vector3.zero;
        SkillParticles.Burst(at, Spark, 8, 2.5f, 0.25f, 0.08f);
        EnemyController current = first;
        int k = 0;
        for (; k < jumps; k++)
        {
            yield return new WaitForSeconds(0.08f);
            Vector3 from = current != null ? current.transform.position : at;
            EnemyController next = null;
            float best = range;
            foreach (EnemyController e in EnemyController.Active)
            {
                if (!Alive(e) || hit.Contains(e)) continue;
                float dist = Vector2.Distance(from, e.transform.position);
                if (dist < best) { best = dist; next = e; }
            }
            if (next == null) break;
            Chapter4Runner.Bolt(from, next.transform.position, Spark);
            next.TakeDamage(damage * (1f + ramp * (k + 1)), 0f, false, element);
            next.OnMeleeHit(next.transform.position - from, false, 0.6f);
            hit.Add(next);
            current = next;
            at = next.transform.position;
        }
        // 大放電：最後に最初の敵へ戻って、もう一度当たる
        if (back && hit.Count > 1 && Alive(first))
        {
            yield return new WaitForSeconds(0.1f);
            Chapter4Runner.Bolt(at, first.transform.position, new Color(0.8f, 0.95f, 1f, 1f), 0.09f);
            first.TakeDamage(damage * (1f + ramp * (k + 1)), 0f, true, element);
            SkillFx.Burst(first.transform.position, 0.3f, 1.6f, new Color(0.6f, 0.85f, 1f, 0.8f), 0.3f, SkillFx.Glow);
        }
    }

    // ━━━ 杭打ち機：すぐ後ろの敵にも同じダメージ ━━━
    public static void PierceBehind(EnemyController hit, Vector3 origin, float damage, float range, bool critical, WeaponElement element)
    {
        Vector2 dir = hit.transform.position - origin;
        if (dir.sqrMagnitude < 0.0001f) dir = Vector2.up;
        dir.Normalize();
        Vector3 p = hit.transform.position;
        EnemyController behind = null;
        float best = float.MaxValue;
        foreach (EnemyController e in EnemyController.Active)
        {
            if (!Alive(e) || e == hit) continue;
            Vector2 rel = e.transform.position - p;
            float along = Vector2.Dot(rel, dir);
            float side = Mathf.Abs(rel.x * dir.y - rel.y * dir.x);
            if (along <= 0f || along > range || side > 0.7f) continue;
            if (along < best) { best = along; behind = e; }
        }
        if (behind == null) return;
        behind.TakeDamage(damage, 0f, critical, element);
        behind.OnMeleeHit(dir, critical, 1.5f);
        Chapter4Runner.Line(p, behind.transform.position, new Color(1f, 0.95f, 0.85f, 0.9f), 0.07f, 0.15f);
        MeleeImpactEffect.PlaySlash(behind.transform.position + new Vector3(0f, 0.15f, 0f), dir, element, critical);
    }

    // ━━━ 大杭打ち機：打ち込んだ杭から蒸気が噴き出し、周りを押し返す ━━━
    public static void SteamBurst(Vector3 at, float radius, float damage, WeaponElement element)
    {
        SkillFx.Burst(at, 0.4f, radius * 2f, Steam, 0.45f, SkillFx.Glow);
        SkillParticles.Burst(at, Steam, 22, 3.5f, 0.6f, 0.18f, -1.5f);
        foreach (EnemyController e in new List<EnemyController>(EnemyController.Active))
        {
            if (!Alive(e) || e.isObjective) continue;
            Vector2 away = e.transform.position - at;
            if (away.magnitude > radius) continue;
            if (damage > 0f) e.TakeDamage(damage, 0f, false, element);
            e.OnMeleeHit(away, false, 3f);
        }
    }

    // ━━━ 調合の双剣：赤と青の薬が両方付くと反応して爆発 ━━━
    static readonly Dictionary<EnemyController, (float red, float blue)> marks = new Dictionary<EnemyController, (float, float)>();
    const float MarkSeconds = 4f;

    public static void Alchemy(EnemyController enemy, bool red, float damage, float radius, float rate, WeaponElement element)
    {
        if (!Alive(enemy)) return;
        float now = Time.time;
        marks.TryGetValue(enemy, out (float red, float blue) m);
        if (red) m.red = now; else m.blue = now;
        SkillParticles.Burst(enemy.transform.position, red ? Red : Blue, 5, 1.2f, 0.3f, 0.07f);
        bool both = now - m.red < MarkSeconds && now - m.blue < MarkSeconds;
        if (!both) { marks[enemy] = m; Cleanup(); return; }
        marks.Remove(enemy);
        Vector3 p = enemy.transform.position;
        SkillFx.Burst(p, 0.4f, radius * 2.2f, Mix, 0.4f, SkillFx.Glow);
        SkillParticles.Burst(p, Red, 12, 3.5f, 0.45f, 0.12f);
        SkillParticles.Burst(p, Blue, 12, 3.5f, 0.45f, 0.12f);
        CameraShake.Shake(0.08f, 0.15f);
        foreach (EnemyController e in new List<EnemyController>(EnemyController.Active))
        {
            if (!Alive(e)) continue;
            Vector2 away = e.transform.position - p;
            if (away.magnitude > radius) continue;
            e.TakeDamage(damage * rate, 0f, false, element);
            e.OnMeleeHit(away, false, 1.5f);
        }
    }

    static void Cleanup()
    {
        if (marks.Count < 64) return;
        List<EnemyController> dead = new List<EnemyController>();
        foreach (var kv in marks) if (!Alive(kv.Key)) dead.Add(kv.Key);
        foreach (EnemyController e in dead) marks.Remove(e);
    }

    // 敵（王子）の双剣：1回ごとに赤・青を交互に付け、両方そろうとプレイヤーに大きな爆発
    static readonly Dictionary<int, bool> enemyNextRed = new Dictionary<int, bool>();
    static float playerRed = -99f, playerBlue = -99f;

    public static void EnemyAlchemyOnPlayer(Object weapon, WeaponData d, PlayerController pc, float damage)
    {
        if (pc == null || d == null || d.alchemyBurstRadius <= 0f) return;
        int id = weapon != null ? weapon.GetInstanceID() : 0;
        bool red = !enemyNextRed.TryGetValue(id, out bool r) || r;
        enemyNextRed[id] = !red;
        float now = Time.time;
        if (red) playerRed = now; else playerBlue = now;
        SkillParticles.Burst(pc.transform.position, red ? Red : Blue, 5, 1.2f, 0.3f, 0.07f);
        if (now - playerRed >= MarkSeconds || now - playerBlue >= MarkSeconds) return;
        playerRed = playerBlue = -99f;
        SkillFx.Burst(pc.transform.position, 0.4f, d.alchemyBurstRadius * 2.2f, Mix, 0.4f, SkillFx.Glow);
        CameraShake.Shake(0.1f, 0.18f);
        pc.TakeDamage(damage * d.alchemyBurstRate, d.element);
    }
}
