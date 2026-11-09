using System.Collections.Generic;
using UnityEngine;

// ★ 2026-11-09 影札（6章）：札が敵に貼り付き、数秒後に爆ぜる。貼り付いている間に敵が倒れたら、札は近くの別の敵へ飛び移る。
//   絵は WeaponData.placedSprites：[0][1]＝貼り付いた札（点滅）、[2]＝爆ぜ
public class StickyTalisman : MonoBehaviour
{
    WeaponData data;
    float damage, until;
    WeaponElement element;
    SpriteRenderer sr;
    EnemyController host;

    public static void Attach(EnemyController enemy, WeaponData data, float damage, WeaponElement element, float seconds)
    {
        if (enemy == null || data == null) return;
        StickyTalisman t = enemy.GetComponent<StickyTalisman>();
        if (t != null) { t.damage = Mathf.Max(t.damage, damage); return; }   // 重ねない。時間はそのまま
        t = enemy.gameObject.AddComponent<StickyTalisman>();
        t.data = data; t.damage = damage; t.element = element; t.until = Time.time + seconds; t.host = enemy;
        t.Build();
    }

    void Build()
    {
        Sprite s = data.placedSprites != null && data.placedSprites.Length > 0 ? data.placedSprites[0] : null;
        if (s == null) return;
        SpriteRenderer body = host.GetComponentInChildren<SpriteRenderer>();
        GameObject o = new GameObject("StickyTalisman");
        o.transform.SetParent(host.transform, false);
        o.transform.localPosition = new Vector3(0.15f, 0.3f, 0f);
        sr = o.AddComponent<SpriteRenderer>();
        sr.sprite = s;
        if (body != null)
        {
            RenderLayers.Set(sr, RenderLayers.Get(body)); sr.sortingOrder = body.sortingOrder + 3;
            float k = body.bounds.size.y * 0.45f / Mathf.Max(0.01f, s.bounds.size.y * Mathf.Abs(host.transform.lossyScale.y));
            o.transform.localScale = new Vector3(k, k, 1f);
        }
    }

    void Update()
    {
        if (host == null) { Destroy(this); return; }
        if (sr != null && data.placedSprites != null && data.placedSprites.Length > 1)
        {
            float left = until - Time.time;
            float rate = left < 1f ? 10f : 4f;
            sr.sprite = data.placedSprites[Mathf.FloorToInt(Time.time * rate) % 2 == 0 ? 0 : 1];
        }
        if (host.IsDeadNow) { Jump(); return; }
        if (Time.time >= until) Burst();
    }

    // 宿主が倒れた：近くの別の敵へ飛び移る（時間は引き継ぐ）
    void Jump()
    {
        EnemyController next = null; float best = 3f;
        foreach (EnemyController e in EnemyController.Active)
        {
            if (e == null || e == host || e.IsDeadNow || e.IsCharmed || e.GetComponent<StickyTalisman>() != null) continue;
            float d = Vector2.Distance(e.transform.position, transform.position);
            if (d < best) { best = d; next = e; }
        }
        if (next != null)
        {
            SkillFx.Beam(transform.position, next.transform.position, new Color(0.7f, 0.4f, 1f, 0.7f), 0.15f, 0.08f);
            StickyTalisman t = next.gameObject.AddComponent<StickyTalisman>();
            t.data = data; t.damage = damage; t.element = element; t.until = until; t.host = next; t.Build();
        }
        Destroy(this);
    }

    void Burst()
    {
        Vector3 at = transform.position;
        Sprite burst = data.placedSprites != null && data.placedSprites.Length > 2 ? data.placedSprites[2] : null;
        if (burst != null) PlacedFrames.Play(at, new[] { burst }, 0.3f, data.stickyBurstRadius, Color.white);
        CameraShake.Shake(0.04f, 0.08f);
        List<EnemyController> hit = new List<EnemyController>();
        foreach (EnemyController e in EnemyController.Active)
            if (e != null && !e.IsDeadNow && !e.IsCharmed && Vector2.Distance(e.transform.position, at) <= data.stickyBurstRadius) hit.Add(e);
        foreach (EnemyController e in hit) e.TakeDamage(damage * data.stickyBurstRate, 0f, false, element);
        Destroy(this);
    }

    void OnDestroy() { if (sr != null) Destroy(sr.gameObject); }
}
