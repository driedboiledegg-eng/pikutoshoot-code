using UnityEngine;

// ★ 2026-11-08 深鉄の双刃斧（3章の王。守り）：投げた所で数秒回り続け、触れた弾を削って敵へ返す。
//   防ぐ力（一撃×守りの倍率）を持ち、消した（返した）弾のHP分だけ減る。尽きるか時間で消える。
//   絵は WeaponData.placedSprites（回転のコマ）。置いている間、武器本体は隠す（手元が空）
public class SpinningGuard : MonoBehaviour
{
    WeaponData data;
    WeaponElement element;
    float pool, until, frameTimer, unit, trapTimer;   // ★ 2026-11-09 unit＝一撃（天王星の双環が0.25秒ごとに削る量）
    int frame;
    SpriteRenderer sr, hidden;
    System.Action onEnd;

    public static void Place(Vector3 pos, WeaponData data, float damage, WeaponElement element, Vector3 scale, SpriteRenderer hideWhilePlaced, System.Action onEnd, float timeMul = 1f)   // ★ 2026-11-12 timeMul：刻印「持続」
    {
        if (data == null) return;
        GameObject g = new GameObject("SpinningGuard");
        g.transform.position = new Vector3(pos.x, pos.y, 0f);
        g.transform.localScale = scale;
        SpinningGuard s = g.AddComponent<SpinningGuard>();
        s.data = data; s.element = element; s.onEnd = onEnd;
        s.pool = damage * Mathf.Max(1f, data.blockMultiplier); s.unit = Mathf.Max(1f, damage);
        s.until = Time.time + data.placeGuardSeconds * timeMul;
        s.sr = g.AddComponent<SpriteRenderer>();
        Sprite[] f = data.placedSprites;
        s.sr.sprite = f != null && f.Length > 0 ? f[0] : data.weaponSprite;
        s.sr.sortingLayerName = "Effect"; s.sr.sortingOrder = 3;
        s.hidden = hideWhilePlaced;
        if (s.hidden != null) s.hidden.enabled = false;
        SkillFx.Burst(pos, 0.3f, 1.2f, new Color(0.7f, 0.8f, 1f, 0.7f), 0.25f);
    }

    void Update()
    {
        // 回転のコマ送り（絵が1枚なら回す）
        Sprite[] f = data.placedSprites;
        if (f != null && f.Length > 1)
        {
            if ((frameTimer += Time.deltaTime) > 0.08f) { frameTimer = 0f; frame = (frame + 1) % f.Length; sr.sprite = f[frame]; }
        }
        else transform.Rotate(0f, 0f, 720f * Time.deltaTime);

        float r2 = data.placeGuardRadius * data.placeGuardRadius;
        // ★ 2026-11-09 天王星の双環：環の間に入った弾は進めず、0.25秒ごとに一撃分ずつ削られ続ける
        if (data.placeGuardTrap)
        {
            bool tick = (trapTimer += Time.deltaTime) >= 0.25f;
            if (tick) trapTimer = 0f;
            for (int i = WeaponProjectile.Active.Count - 1; i >= 0; i--)
            {
                WeaponProjectile p = WeaponProjectile.Active[i];
                if (p == null || !p.isEnemyProjectile) continue;
                Vector2 off = p.transform.position - transform.position;
                if (off.sqrMagnitude > r2) continue;
                if (WeaponAttributeSystem.GetResult(p.element, element, WeaponType.Defense) != CollisionResult.Cancel) continue;
                p.Steer(-off, 100f);   // 中心へ向け直す（毎フレームなので中心の周りに留まる）
                if (off.magnitude > data.placeGuardRadius * 0.6f) p.transform.position = transform.position + (Vector3)(off.normalized * data.placeGuardRadius * 0.6f);
                if (!tick) continue;
                float drain = Mathf.Min(pool, Mathf.Min(p.projectileHP, unit));
                pool -= drain; p.projectileHP -= drain;
                BattleEvents.RaisePlayerBlocked(p.transform.position);
                SkillParticles.Burst(p.transform.position, new Color(0.8f, 0.3f, 0.6f, 0.9f), 2, 1.5f, 0.2f, 0.05f);
                if (p.projectileHP <= 0f) { HitEffectManager.PlayClashEffect(p.transform.position); ProjectileFall.Drop(p, transform.position); }
                if (pool <= 0f) { End(); return; }
            }
            if (Time.time >= until) End();
            return;
        }
        for (int i = WeaponProjectile.Active.Count - 1; i >= 0; i--)
        {
            WeaponProjectile p = WeaponProjectile.Active[i];
            if (p == null || !p.isEnemyProjectile) continue;
            if (((Vector2)(p.transform.position - transform.position)).sqrMagnitude > r2) continue;
            if (WeaponAttributeSystem.GetResult(p.element, element, WeaponType.Defense) != CollisionResult.Cancel) continue;
            HitEffectManager.PlayClashEffect(p.transform.position);
            BattleEvents.RaisePlayerBlocked(p.transform.position);
            if (pool < p.projectileHP)
            {
                p.projectileHP -= pool; pool = 0f;
                End(); return;
            }
            pool -= p.projectileHP;
            if (data.placeGuardReflect)
            {
                // 敵へ返す：一番近い敵の方へ向きを変え、こちらの弾にする
                p.isEnemyProjectile = false;
                EnemyController near = null; float best = 99f;
                foreach (EnemyController e in EnemyController.Active)
                {
                    if (e == null || e.IsDeadNow || e.IsCharmed) continue;
                    float d = Vector2.Distance(e.transform.position, p.transform.position);
                    if (d < best) { best = d; near = e; }
                }
                if (near != null) p.Steer(near.transform.position - p.transform.position, 100f);
                else p.ReflectDirection();
            }
            else ProjectileFall.Drop(p, transform.position);
            if (pool <= 0f) { End(); return; }
        }
        if (Time.time >= until) End();
    }

    void End()
    {
        SkillParticles.Burst(transform.position, new Color(0.7f, 0.8f, 1f, 0.9f), 8, 2f, 0.3f, 0.08f);
        if (hidden != null) hidden.enabled = true;
        onEnd?.Invoke();
        Destroy(gameObject);
    }

    void OnDestroy() { if (hidden != null) hidden.enabled = true; }
}
