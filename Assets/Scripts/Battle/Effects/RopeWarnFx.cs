using UnityEngine;

// ★ 2026-12-25 渡らずの縄の予告：縄の張られる所に、両端の輪と、両端から真ん中へ伸びていく破線（そろった時に張られる）
public class RopeWarnFx : MonoBehaviour
{
    const int Dash = 18;
    readonly SpriteRenderer[] d = new SpriteRenderer[Dash];
    SkillRangeMark ra, rb; Color color; float t, time; bool closing; float fade = 1f;
    public static RopeWarnFx Spawn(Vector3 a, Vector3 b, Color c, float time)
    {
        RopeWarnFx f = new GameObject("RopeWarn_Auto").AddComponent<RopeWarnFx>();
        f.color = c; f.time = Mathf.Max(0.2f, time);
        float ang = Mathf.Atan2(b.y - a.y, b.x - a.x) * Mathf.Rad2Deg, len = Vector3.Distance(a, b);
        for (int i = 0; i < Dash; i++)
        {
            f.d[i] = SkillFx.Make("Dash", SkillFx.Square, Vector3.Lerp(a, b, (i + 0.5f) / Dash), 0.1f, SkillFx.A(c, 0f), "Effect", 3, f.transform);
            f.d[i].transform.rotation = Quaternion.Euler(0f, 0f, ang);
            f.d[i].transform.localScale = new Vector3(len / Dash * 0.6f, 0.07f, 1f);
        }
        f.ra = SkillFx.WarnRing(a + Vector3.down * 0.52f, 0.42f, SkillFx.A(c, 0.85f), f.time); f.rb = SkillFx.WarnRing(b + Vector3.down * 0.52f, 0.42f, SkillFx.A(c, 0.85f), f.time);
        return f;
    }
    public void Close() { if (closing) return; closing = true; if (ra != null) ra.Close(); if (rb != null) rb.Close(); }
    void Update()
    {
        t += Time.deltaTime; if (t > time + 0.5f) Close();
        if (closing) { fade -= Time.deltaTime / 0.12f; if (fade <= 0f) { Destroy(gameObject); return; } }
        float k = Mathf.Clamp01(t / (time * 0.8f)) * (Dash / 2f);
        for (int i = 0; i < Dash; i++)
        {
            float n = Mathf.Min(i, Dash - 1 - i);
            d[i].color = SkillFx.A(color, Mathf.Clamp01(k - n) * (0.55f + 0.3f * Mathf.Sin(t * 12f - n)) * fade);
        }
    }
}
