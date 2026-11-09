using UnityEngine;

// ★ 2026-11-09 血盟の聖典（12章・血・遠）：玉を当てた敵に血の印（WeaponData.placedSprites[0]）。印のある敵は血の武器全部から受けるダメージが bloodMarkRate 増える（bloodMarkSeconds）
public class BloodMark : MonoBehaviour
{
    float until, rate;
    SpriteRenderer sr;

    public static void Apply(EnemyController enemy, WeaponData d)
    {
        if (enemy == null || d == null) return;
        BloodMark m = enemy.GetComponentInChildren<BloodMark>();
        if (m == null)
        {
            GameObject g = new GameObject("BloodMark");
            g.transform.SetParent(enemy.transform, false);
            g.transform.localPosition = new Vector3(0f, 0.55f, 0f);
            m = g.AddComponent<BloodMark>();
            m.sr = g.AddComponent<SpriteRenderer>();
            m.sr.sortingLayerName = "Effect"; m.sr.sortingOrder = 4;
            Vector3 ls = enemy.transform.lossyScale;
            g.transform.localScale = new Vector3(0.5f / Mathf.Max(0.01f, ls.x), 0.5f / Mathf.Max(0.01f, ls.y), 1f);
        }
        m.sr.sprite = d.placedSprites != null && d.placedSprites.Length > 0 ? d.placedSprites[0] : null;
        m.until = Time.time + d.bloodMarkSeconds; m.rate = d.bloodMarkRate;
    }

    public static float Mul(EnemyController enemy)
    {
        if (enemy == null) return 1f;
        BloodMark m = enemy.GetComponentInChildren<BloodMark>();
        return m != null && Time.time < m.until ? 1f + m.rate : 1f;
    }

    void Update()
    {
        float left = until - Time.time;
        if (left <= 0f) { Destroy(gameObject); return; }
        if (sr != null) sr.color = new Color(1f, 1f, 1f, Mathf.Clamp01(left / 0.5f) * (0.8f + 0.2f * Mathf.Sin(Time.time * 8f)));
    }
}
