using UnityEngine;

// ★ 2026-11-08 守護の魔杖（5章・守り・通路）：杖から前へ一直線に光の帯を敷き、帯の上の魔法の弾を消し続ける。
//   帯全体で防ぐ力（一撃×守りの倍率）を持ち、尽きるか時間で消える。絵は WeaponData.placedSprites[0]（横長の一片を並べる）
public class LaneGuard : MonoBehaviour
{
    WeaponData data;
    WeaponElement element;
    Vector2 start, dir;
    float length, pool, until, unit, flowTimer, frameTimer;   // ★ 2026-11-09 海王星の環：unit＝一撃（0.25秒ごとに削る量）
    int frame;
    SpriteRenderer[] segs;
    System.Action onEnd;

    public static void Place(Vector3 from, Vector2 direction, WeaponData data, float damage, WeaponElement element, Vector3 scale, System.Action onEnd, float timeMul = 1f)   // ★ 2026-11-12 timeMul：刻印「持続」
    {
        if (data == null) return;
        GameObject g = new GameObject("LaneGuard");
        g.transform.position = from;
        LaneGuard l = g.AddComponent<LaneGuard>();
        l.data = data; l.element = element; l.onEnd = onEnd;
        l.start = from; l.dir = direction.sqrMagnitude > 0.0001f ? direction.normalized : Vector2.up;
        l.length = data.laneGuardLength;
        l.pool = damage * Mathf.Max(1f, data.blockMultiplier); l.unit = Mathf.Max(1f, damage);
        l.until = Time.time + data.laneGuardSeconds * timeMul;
        Sprite s = data.placedSprites != null && data.placedSprites.Length > 0 ? data.placedSprites[0] : null;
        if (s != null)
        {
            float segLen = Mathf.Max(0.1f, s.bounds.size.x * Mathf.Abs(scale.x));
            int n = Mathf.Max(1, Mathf.CeilToInt(l.length / segLen));
            l.segs = new SpriteRenderer[n];
            float ang = Mathf.Atan2(l.dir.y, l.dir.x) * Mathf.Rad2Deg;
            for (int i = 0; i < n; i++)
            {
                GameObject c = new GameObject("Seg" + i);
                c.transform.SetParent(g.transform, false);
                c.transform.position = (Vector3)(l.start + l.dir * (segLen * (i + 0.5f)));
                c.transform.rotation = Quaternion.Euler(0f, 0f, ang);
                c.transform.localScale = scale;
                SpriteRenderer sr = c.AddComponent<SpriteRenderer>();
                sr.sprite = s; sr.sortingLayerName = "Effect"; sr.sortingOrder = 1;
                l.segs[i] = sr;
            }
        }
    }

    void Update()
    {
        float left = until - Time.time;
        float a = Mathf.Clamp01(left / 0.5f) * (0.75f + 0.15f * Mathf.Sin(Time.time * 6f));
        if (segs != null) foreach (SpriteRenderer sr in segs) if (sr != null) sr.color = new Color(1f, 1f, 1f, a);
        // ★ 2026-11-09 海王星の環：帯の上の弾を環（始点）へ流して0.25秒ごとに一撃分ずつ削る。帯の上の敵は遅くなる。絵は2コマ
        if (data.laneFlow)
        {
            if (data.placedSprites != null && data.placedSprites.Length > 1 && (frameTimer += Time.deltaTime) > 0.12f)
            {
                frameTimer = 0f; frame = (frame + 1) % data.placedSprites.Length;
                if (segs != null) foreach (SpriteRenderer sr in segs) if (sr != null) sr.sprite = data.placedSprites[frame];
            }
            bool tick = (flowTimer += Time.deltaTime) >= 0.25f;
            if (tick) flowTimer = 0f;
            for (int i = WeaponProjectile.Active.Count - 1; i >= 0; i--)
            {
                WeaponProjectile p = WeaponProjectile.Active[i];
                if (p == null || !p.isEnemyProjectile) continue;
                if (WeaponAttributeSystem.GetResult(p.element, element, WeaponType.Defense) != CollisionResult.Cancel) continue;
                Vector2 v = (Vector2)p.transform.position - start;
                float t = Vector2.Dot(v, dir);
                if (t < -0.2f || t > length) continue;
                if (Mathf.Abs(v.x * dir.y - v.y * dir.x) > data.laneGuardWidth) continue;
                p.Steer(start - (Vector2)p.transform.position, 100f);   // 環へ流す
                if (!tick) continue;
                float drain = Mathf.Min(pool, Mathf.Min(p.projectileHP, unit));
                pool -= drain; p.projectileHP -= drain;
                BattleEvents.RaisePlayerBlocked(p.transform.position);
                if (p.projectileHP <= 0f || t < 0.15f)
                {
                    HitEffectManager.PlayClashEffect(p.transform.position);
                    ProjectileFall.Drop(p, (Vector3)start);
                    if (data.bloodCost > 0f && PlayerController.Current != null) PlayerController.Current.PayHP(PlayerController.Current.MaxHP * data.bloodCost);
                }
                if (pool <= 0f) { End(); return; }
            }
            if (tick)
                foreach (EnemyController e in EnemyController.Active)
                {
                    if (e == null || e.IsDeadNow) continue;
                    Vector2 v = (Vector2)e.transform.position - start;
                    float t = Vector2.Dot(v, dir);
                    if (t < 0f || t > length || Mathf.Abs(v.x * dir.y - v.y * dir.x) > data.laneGuardWidth + 0.2f) continue;
                    SkillStatus.Of(e).Add(0.3f, speed: 0.5f);
                }
            if (left <= 0f) End();
            return;
        }
        for (int i = WeaponProjectile.Active.Count - 1; i >= 0; i--)
        {
            WeaponProjectile p = WeaponProjectile.Active[i];
            if (p == null || !p.isEnemyProjectile) continue;
            if (WeaponAttributeSystem.GetResult(p.element, element, WeaponType.Defense) != CollisionResult.Cancel) continue;
            // 帯の上にいるか（線分からの距離）
            Vector2 v = (Vector2)p.transform.position - start;
            float t = Vector2.Dot(v, dir);
            if (t < 0f || t > length) continue;
            float d = Mathf.Abs(v.x * dir.y - v.y * dir.x);
            if (d > data.laneGuardWidth) continue;
            HitEffectManager.PlayClashEffect(p.transform.position);
            BattleEvents.RaisePlayerBlocked(p.transform.position);
            if (pool < p.projectileHP) { p.projectileHP -= pool; pool = 0f; End(); return; }
            pool -= p.projectileHP;
            ProjectileFall.Drop(p, p.transform.position - (Vector3)dir);
            if (pool <= 0f) { End(); return; }
        }
        if (left <= 0f) End();
    }

    void End() { onEnd?.Invoke(); Destroy(gameObject); }
}
