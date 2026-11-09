using UnityEngine;

// ★ 2026-11-09 魂縛の鎖（11章・魔法・近）：斬った敵を縛り、続けて別の敵を斬ると2体を鎖で繋ぐ。片方が受けたダメージの soulLinkRate がもう片方にも入る（soulLinkSeconds）。
//   鎖の絵は WeaponData.partSprites[0]（半透明の1片を2体の間に並べる）
public class SoulLink : MonoBehaviour
{
    const int Links = 10;
    static EnemyController pending; static float pendingAt;

    EnemyController a, b;
    float lastA, lastB, until, rate;
    WeaponElement element;
    SpriteRenderer[] links;

    public static void OnHit(EnemyController enemy, WeaponData d, WeaponElement element)
    {
        if (enemy == null || d == null) return;
        if (pending != null && pending != enemy && !pending.IsDeadNow && Time.time - pendingAt < 1.5f)
        {
            Make(pending, enemy, d, element);
            pending = null;
            return;
        }
        pending = enemy; pendingAt = Time.time;
        SkillParticles.Burst(enemy.transform.position + Vector3.up * 0.3f, new Color(0.6f, 0.8f, 1f, 0.8f), 3, 1.5f, 0.25f, 0.06f);
    }

    static void Make(EnemyController a, EnemyController b, WeaponData d, WeaponElement element)
    {
        foreach (SoulLink old in FindObjectsOfType<SoulLink>())
            if (old.a == a || old.b == a || old.a == b || old.b == b) Destroy(old.gameObject);
        GameObject g = new GameObject("SoulLink");
        SoulLink l = g.AddComponent<SoulLink>();
        l.a = a; l.b = b; l.lastA = a.GetCurrentHP(); l.lastB = b.GetCurrentHP();
        l.until = Time.time + d.soulLinkSeconds; l.rate = d.soulLinkRate; l.element = element;
        Sprite sp = d.partSprites != null && d.partSprites.Length > 0 ? d.partSprites[0] : null;
        l.links = new SpriteRenderer[Links];
        for (int i = 0; i < Links; i++)
        {
            GameObject o = new GameObject("Link" + i);
            o.transform.SetParent(g.transform, false);
            l.links[i] = o.AddComponent<SpriteRenderer>();
            l.links[i].sprite = sp; l.links[i].sortingLayerName = "Effect"; l.links[i].sortingOrder = 2;
            l.links[i].color = new Color(0.8f, 0.9f, 1f, 0.7f);
            o.transform.localScale = Vector3.one * 0.5f;
        }
        SkillFx.Burst((a.transform.position + b.transform.position) * 0.5f, 0.2f, 1.2f, new Color(0.6f, 0.8f, 1f, 0.7f), 0.3f);
    }

    void Update()
    {
        if (a == null || b == null || a.IsDeadNow || b.IsDeadNow || Time.time >= until) { Destroy(gameObject); return; }
        // 受けたダメージを分け合う（自分で入れた分は数えない）
        float hpA = a.GetCurrentHP(), hpB = b.GetCurrentHP();
        float dA = lastA - hpA, dB = lastB - hpB;
        if (dA > 0.01f) { b.TakeDamage(dA * rate, 1f, false, element); SkillParticles.Burst(b.transform.position, new Color(0.6f, 0.8f, 1f, 0.9f), 2, 1.5f, 0.2f, 0.05f); }
        if (dB > 0.01f) { a.TakeDamage(dB * rate, 1f, false, element); SkillParticles.Burst(a.transform.position, new Color(0.6f, 0.8f, 1f, 0.9f), 2, 1.5f, 0.2f, 0.05f); }
        lastA = a.GetCurrentHP(); lastB = b.GetCurrentHP();
        // 鎖を2体の間に並べる
        Vector3 pa = a.transform.position + Vector3.up * 0.2f, pb = b.transform.position + Vector3.up * 0.2f;
        float ang = Mathf.Atan2(pb.y - pa.y, pb.x - pa.x) * Mathf.Rad2Deg;
        for (int i = 0; i < Links; i++)
        {
            if (links[i] == null) continue;
            links[i].transform.position = Vector3.Lerp(pa, pb, (i + 0.5f) / Links);
            links[i].transform.rotation = Quaternion.Euler(0f, 0f, ang);
        }
    }
}
