using UnityEngine;

// ★ 2026-11-09 呪棘の腕輪（7章）：斬った敵に呪いの棘を仕込み、その敵が動くたびに動いた分だけ削る（止まっていれば減らない）。
//   棘の絵は WeaponData.placedSprites[0] を敵に重ねる
public class CurseThorns : MonoBehaviour
{
    float until, perUnit;
    WeaponElement element;
    Vector3 last;
    SpriteRenderer sr;
    EnemyController host;

    public static void Apply(EnemyController enemy, WeaponData d, float dealt, WeaponElement element)
    {
        if (enemy == null || d == null) return;
        CurseThorns c = enemy.GetComponent<CurseThorns>();
        if (c == null)
        {
            c = enemy.gameObject.AddComponent<CurseThorns>();
            c.host = enemy; c.element = element; c.last = enemy.transform.position;
            c.Build(d.placedSprites != null && d.placedSprites.Length > 0 ? d.placedSprites[0] : null);
        }
        c.perUnit = Mathf.Max(c.perUnit, dealt * d.curseMoveRate);
        c.until = Time.time + d.curseSeconds;
    }

    void Build(Sprite s)
    {
        if (s == null) return;
        SpriteRenderer body = host.GetComponentInChildren<SpriteRenderer>();
        GameObject o = new GameObject("CurseThorns");
        o.transform.SetParent(host.transform, false);
        sr = o.AddComponent<SpriteRenderer>();
        sr.sprite = s;
        if (body != null)
        {
            RenderLayers.Set(sr, RenderLayers.Get(body)); sr.sortingOrder = body.sortingOrder + 3;
            float k = body.bounds.size.y * 0.6f / Mathf.Max(0.01f, s.bounds.size.y * Mathf.Abs(host.transform.lossyScale.y));
            o.transform.localScale = new Vector3(k, k, 1f);
        }
    }

    void Update()
    {
        if (host == null || host.IsDeadNow) { Destroy(this); return; }
        float moved = Vector3.Distance(host.transform.position, last);
        last = host.transform.position;
        if (moved > 0.001f) host.TakeDamage(moved * perUnit, 1f, false, element);
        if (sr != null) sr.color = new Color(1f, 1f, 1f, 0.6f + 0.3f * Mathf.Sin(Time.time * 7f));
        if (Time.time >= until) Destroy(this);
    }

    void OnDestroy() { if (sr != null) Destroy(sr.gameObject); }
}
