using UnityEngine;

// ★ 2026-12-09 風切り：回す武器の先が、空気を切って白い弧を残す（門番の登場で槍をまわす所。回す・薙ぐスキルにも使える）
//   呼び手が毎フレーム Draw（中心・先までの半径・先の向き・回る向き・強さ 0〜1）を呼ぶ。止めると Release で薄くなって消える
//   武器の両端（真ん中を持って回す時）は ends = 2。時間は止まった時間でも動くように unscaled で数える
//   弧：先の所が太く明るく、後ろへ細く、まばらになって消える。外と内に細い風の筋が少し遅れて付いてくる
public class WindSlashFx : MonoBehaviour
{
    SpriteRenderer[] arcs;
    Color color;
    int ends;
    float releaseAt = -1f, lastAlpha;

    public static WindSlashFx Spawn(Color color, int ends = 2, string layer = "Effect", int order = 4)
    {
        GameObject g = new GameObject("WindSlash_Auto");
        WindSlashFx w = g.AddComponent<WindSlashFx>();
        w.color = color; w.ends = Mathf.Clamp(ends, 1, 2);
        w.arcs = new SpriteRenderer[w.ends * 3];
        for (int i = 0; i < w.arcs.Length; i++)
        {
            GameObject o = new GameObject("Arc");
            o.transform.SetParent(g.transform, false);
            SpriteRenderer sr = o.AddComponent<SpriteRenderer>();
            RenderLayers.Set(sr, layer);
            sr.sortingOrder = order + (i % 3 == 0 ? 1 : 0);
            w.arcs[i] = sr;
        }
        return w;
    }

    // 並び順を、ある絵（回している武器など）に合わせる。order はその層の中の順
    public void SortLike(SpriteRenderer r, int order)
    {
        if (r == null) return;
        for (int i = 0; i < arcs.Length; i++) { arcs[i].sortingLayerID = r.sortingLayerID; arcs[i].sortingOrder = order + (i % 3 == 0 ? 1 : 0); }
    }

    // strength：0〜1（回る速さ）。弧の長さと濃さが変わる
    public void Draw(Vector3 center, float radius, float headDeg, float dir, float strength)
    {
        releaseAt = -1f;
        strength = Mathf.Clamp01(strength);
        Vector3 p = center;
        p.x = Mathf.Round(p.x * PixelRing.PixelsPerUnit) / PixelRing.PixelsPerUnit;   // ドットの升目に合わせる
        p.y = Mathf.Round(p.y * PixelRing.PixelsPerUnit) / PixelRing.PixelsPerUnit;
        transform.position = p;
        int rp = Mathf.RoundToInt(radius * PixelRing.PixelsPerUnit);
        int sgn = dir >= 0f ? 1 : -1;
        lastAlpha = strength;
        for (int e = 0; e < ends; e++)
        {
            float h = headDeg + e * 180f;
            // ① 先の弧（太い）
            Set(arcs[e * 3], PixelArc.Get(rp, Mathf.Max(3, rp / 5), PixelArc.LengthStep(Mathf.Lerp(40f, 120f, strength)), PixelArc.HeadIndex(h), sgn), Mathf.Min(1f, 1.3f * strength), 1f);
            // ② 外の風の筋（細く、少し遅れて、短く）
            Set(arcs[e * 3 + 1], PixelArc.Get(Mathf.RoundToInt(rp * 1.16f), 1, PixelArc.LengthStep(Mathf.Lerp(20f, 80f, strength)), PixelArc.HeadIndex(h - sgn * 28f), sgn), Mathf.Min(1f, 1.0f * strength), 0.8f);
            // ③ 内の風の筋
            Set(arcs[e * 3 + 2], PixelArc.Get(Mathf.RoundToInt(rp * 0.68f), 1, PixelArc.LengthStep(Mathf.Lerp(15f, 60f, strength)), PixelArc.HeadIndex(h - sgn * 50f), sgn), 0.7f * strength, 0.6f);
        }
    }

    void Set(SpriteRenderer sr, Sprite s, float a, float whiteMix)
    {
        sr.sprite = s;
        Color c = Color.Lerp(color, Color.white, whiteMix * 0.5f); c.a = color.a * a;
        sr.color = c;
    }

    public void Release() { if (releaseAt < 0f) releaseAt = Time.unscaledTime; }

    void LateUpdate()
    {
        if (releaseAt < 0f) return;
        float k = Mathf.Clamp01((Time.unscaledTime - releaseAt) / 0.16f);
        foreach (SpriteRenderer sr in arcs) { Color c = sr.color; c.a *= 1f - k * 0.5f; sr.color = c; }
        if (k >= 1f) Destroy(gameObject);
    }
}
