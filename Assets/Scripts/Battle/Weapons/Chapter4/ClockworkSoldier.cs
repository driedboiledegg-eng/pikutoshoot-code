using UnityEngine;

// ★ 4章：ゼンマイ兵（プレイヤーの物。2026-11-02）
//   投げた所に機械の兵が立ち、前（画面の上）へゆっくり歩く。近くの敵を叩き、触れた敵の足を止める壁になる。
//   敵の弾を3つ受けるか、seconds で壊れて消える。置いている間、投げた武器は攻撃しない（RangedWeapon が待つ）
//   敵が持つゼンマイ兵は、ゆっくり歩いてくる弾（WeaponProjectile）なので、守りの武器や近接の武器で壊せる
public class ClockworkSoldier : MonoBehaviour
{
    const float WalkSpeed = 0.45f;
    const float HitInterval = 0.8f;
    const float HitReach = 0.9f;
    const float BlockReach = 0.65f;

    float left, damage, hitTimer, bob;
    int hp = 3;
    WeaponElement element;
    SpriteRenderer sr;
    Vector3 basePos;

    public bool Alive => this != null && left > 0f;

    public static ClockworkSoldier Deploy(Vector3 from, Vector3 at, float seconds, float damage, WeaponElement element, Sprite look, Vector3 scale)
    {
        at.z = 0f;
        GameObject go = new GameObject("ClockworkSoldier");
        go.transform.position = at;
        ClockworkSoldier s = go.AddComponent<ClockworkSoldier>();
        s.left = seconds; s.damage = damage; s.element = element; s.basePos = at;
        s.sr = go.AddComponent<SpriteRenderer>();
        s.sr.sprite = look;
        RenderLayers.Set(s.sr, "Effect");
        s.sr.sortingOrder = 20;
        go.transform.localScale = scale;
        Chapter4Runner.Line(from, at, new Color(1f, 0.9f, 0.6f, 0.5f), 0.03f, 0.2f);
        SkillParticles.Burst(at, new Color(0.9f, 0.8f, 0.5f, 0.9f), 8, 1.8f, 0.3f, 0.08f);
        return s;
    }

    void Update()
    {
        left -= Time.deltaTime;
        if (left <= 0f || hp <= 0) { Break(); return; }

        // 前へ歩く（よちよち揺れる）
        basePos += Vector3.up * WalkSpeed * Time.deltaTime;
        bob += Time.deltaTime * 10f;
        transform.position = basePos + new Vector3(0f, Mathf.Abs(Mathf.Sin(bob)) * 0.05f, 0f);
        transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Sin(bob) * 6f);

        // 触れた敵は足が止まる（壁）
        EnemyController nearest = null;
        float best = HitReach;
        foreach (EnemyController e in EnemyController.Active)
        {
            if (e == null || e.IsDeadNow || e.IsCharmed || e.isObjective) continue;
            float d = Vector2.Distance(transform.position, e.transform.position);
            if (d < BlockReach) e.PauseMovement(0.2f);
            if (d < best) { best = d; nearest = e; }
        }

        // 近くの敵を叩く
        hitTimer -= Time.deltaTime;
        if (nearest != null && hitTimer <= 0f)
        {
            hitTimer = HitInterval;
            nearest.TakeDamage(damage, 0f, false, element);
            nearest.OnMeleeHit(nearest.transform.position - transform.position, false, 1.2f);
            MeleeImpactEffect.PlaySlash(nearest.transform.position + new Vector3(0f, 0.15f, 0f),
                nearest.transform.position - transform.position, element, false);
        }

        // 敵の弾を受け止める（3つで壊れる）
        for (int i = WeaponProjectile.Active.Count - 1; i >= 0; i--)
        {
            WeaponProjectile p = WeaponProjectile.Active[i];
            if (p == null || !p.isEnemyProjectile) continue;
            if (Vector2.Distance(p.transform.position, transform.position) > 0.45f) continue;
            SkillParticles.Burst(p.transform.position, new Color(1f, 0.85f, 0.5f, 0.9f), 5, 2f, 0.2f, 0.06f);
            Destroy(p.gameObject);
            hp--;
            if (sr != null) sr.color = Color.Lerp(Color.white, new Color(1f, 0.6f, 0.5f), 1f - hp / 3f);
        }
    }

    void Break()
    {
        SkillParticles.Burst(transform.position, new Color(0.85f, 0.7f, 0.4f, 0.9f), 12, 2.5f, 0.4f, 0.1f, 3f);
        Destroy(gameObject);
    }
}
