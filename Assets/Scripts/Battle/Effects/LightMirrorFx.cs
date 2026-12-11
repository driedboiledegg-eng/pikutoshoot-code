using UnityEngine;
using System.Collections.Generic;

// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
// ★ 2026-12-11 光の鏡（分身：鏡から幻影が抜け出る。docs/SKILL_FX_PLAN.md「分身」）
//   ① 立つ：下から上へ伸びて立つ（少し行き過ぎて戻る）。金のふち・淡い光の面・上に小さな飾りの光
//   ② 光が走る（Shine）：斜めの白い光の帯が左から右へ鏡の面をなでる
//   ③ 割れる（Break）：白く光って、ドットのかけらになって散る ／ 薄れる（Fade）
//   ドットの大きさ（1/32）にそろえる。follow を渡すと、その物に付いていく（回る武器）
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
public class LightMirrorFx : MonoBehaviour
{
    const float Px = 1f / 32f;
    const float RiseTime = 0.16f;
    Transform follow;
    Vector3 followOffset;
    float w, h, t, shineT = -1f, flash, fadeT = -1f, fadeTime = 0.3f;
    Color color;
    string layer; int order;
    SpriteRenderer fill, glow, gem, edge;
    readonly SpriteRenderer[] frame = new SpriteRenderer[4];
    readonly List<SpriteRenderer> band = new List<SpriteRenderer>();

    public Vector3 Center => transform.position + Vector3.up * h * 0.5f;

    // pos：鏡の下の真ん中　width/height：大きさ（ワールド）
    public static LightMirrorFx Spawn(Vector3 pos, float width, float height, Color color, Transform follow = null,
                                      string layer = "Effect", int order = 18)
    {
        GameObject g = new GameObject("LightMirror");
        g.transform.position = Snap(pos);
        LightMirrorFx m = g.AddComponent<LightMirrorFx>();
        m.w = Mathf.Max(4f * Px, Mathf.Round(width / Px) * Px);
        m.h = Mathf.Max(6f * Px, Mathf.Round(height / Px) * Px);
        m.color = color; m.layer = layer; m.order = order;
        m.follow = follow;
        if (follow != null) m.followOffset = g.transform.position - follow.position;
        m.glow = SkillFx.Make("Glow", SkillFx.Glow, g.transform.position, Mathf.Max(m.w, m.h) * 1.6f, SkillFx.A(color, 0f), layer, order - 1, g.transform);
        m.fill = SkillFx.Make("Face", SkillFx.Square, g.transform.position, 1f, SkillFx.A(Color.Lerp(color, Color.white, 0.6f), 0f), layer, order, g.transform);
        for (int i = 0; i < 4; i++)
            m.frame[i] = SkillFx.Make("Frame", SkillFx.Square, g.transform.position, 1f, SkillFx.A(color, 0f), layer, order + 2, g.transform);
        m.edge = SkillFx.Make("Edge", SkillFx.Square, g.transform.position, 1f, SkillFx.A(Color.white, 0f), layer, order + 1, g.transform);
        m.gem = SkillFx.Make("Gem", PixelSpark.Star(2), g.transform.position, 0.22f, SkillFx.A(Color.white, 0f), layer, order + 3, g.transform);
        int rows = Mathf.Clamp(Mathf.RoundToInt(m.h / (2f * Px)), 4, 24);
        for (int i = 0; i < rows; i++)
            m.band.Add(SkillFx.Make("Shine", SkillFx.Square, g.transform.position, 3f * Px, SkillFx.A(Color.white, 0f), layer, order + 1, g.transform));
        m.Layout(0f);
        return m;
    }

    public void Shine() { shineT = 0f; flash = Mathf.Max(flash, 0.5f); }
    public void Flash(float a = 1f) { flash = Mathf.Max(flash, a); }
    public void Fade(float seconds) { if (fadeT < 0f) { fadeT = 0f; fadeTime = Mathf.Max(0.05f, seconds); } }

    // 白く光って、ドットのかけらになって散る
    public void Break()
    {
        Vector3 c = Center;
        int n = Mathf.Clamp(Mathf.RoundToInt((w + h) / (6f * Px)), 6, 22);
        for (int i = 0; i < n; i++)
        {
            Vector3 p = c + new Vector3(Random.Range(-w, w) * 0.5f, Random.Range(-h, h) * 0.5f, 0f);
            Color pc = Random.value < 0.4f ? Color.white : Color.Lerp(color, Color.white, 0.4f);
            SkillParticles.Burst(p, pc, 1, Random.Range(1.2f, 2.6f), Random.Range(0.25f, 0.45f), 2f * Px);
        }
        SkillFx.Burst(c, 0.2f, Mathf.Max(w, h) * 1.8f, SkillFx.A(Color.white, 0.95f), 0.18f, SkillFx.Glow, layer, order + 4);
        SkillFx.Burst(c, 0.1f, Mathf.Max(w, h) * 1.3f, SkillFx.A(color, 0.9f), 0.22f, null, layer, order + 4);
        Destroy(gameObject);
    }

    void Update()
    {
        float dt = Time.deltaTime;
        t += dt;
        if (follow != null) transform.position = Snap(follow.position + followOffset);
        flash = Mathf.Max(0f, flash - dt * 3f);
        float fade = 1f;
        if (fadeT >= 0f)
        {
            fadeT += dt;
            fade = Mathf.Clamp01(1f - fadeT / fadeTime);
            if (fade <= 0f) { Destroy(gameObject); return; }
        }
        // 立つ：下から伸びて、少し行き過ぎて戻る
        float k = Mathf.Clamp01(t / RiseTime);
        float rise = k < 1f ? UiFx.OutBack(k) : 1f;
        Layout(rise);
        float shimmer = 0.85f + 0.15f * Mathf.Sin(t * 7f);
        fill.color = SkillFx.A(fill.color, (0.38f + 0.45f * flash) * shimmer * fade * k);
        foreach (SpriteRenderer f in frame) f.color = SkillFx.A(Color.Lerp(Color.Lerp(color, Color.white, 0.25f), Color.white, flash * 0.8f), fade * k);
        edge.color = SkillFx.A(Color.white, (0.55f + 0.3f * flash) * fade * k);
        glow.color = SkillFx.A(color, (0.25f + 0.45f * flash) * fade * k);
        gem.color = SkillFx.A(Color.white, (0.6f + 0.4f * Mathf.Sin(t * 9f)) * fade * Mathf.Clamp01((t - RiseTime) / 0.1f));

        // 光の帯：斜めの白い帯が左から右へ（面の外ははみ出さない）
        float sweep = shineT >= 0f ? (shineT += dt) / 0.22f : -1f;
        for (int i = 0; i < band.Count; i++)
        {
            SpriteRenderer b = band[i];
            if (sweep < 0f || sweep > 1f) { b.color = SkillFx.A(b.color, 0f); continue; }
            float yy = (i + 0.5f) / band.Count;              // 0（下）〜1（上）
            float x = Mathf.Lerp(-w * 0.9f, w * 0.9f, sweep) + (yy - 0.5f) * h * 0.45f;
            bool inside = Mathf.Abs(x) < w * 0.5f - 3f * Px;
            b.transform.position = Snap(transform.position + new Vector3(x, yy * h * rise, 0f));
            b.color = SkillFx.A(Color.white, inside ? 0.9f * fade : 0f);
        }
    }

    void Layout(float rise)
    {
        float hh = h * Mathf.Max(0.01f, rise);
        Vector3 b = transform.position;
        Set(fill, b + new Vector3(0f, hh * 0.5f, 0f), w - 2f * Px, hh - 2f * Px);
        const float T = 2f * Px;   // ふちの太さ 2 ドット
        Set(frame[0], b + new Vector3(0f, T * 0.5f, 0f), w, T);                 // 下
        Set(frame[1], b + new Vector3(0f, hh - T * 0.5f, 0f), w, T);            // 上
        Set(frame[2], b + new Vector3(-w * 0.5f + T * 0.5f, hh * 0.5f, 0f), T, hh);   // 左
        Set(frame[3], b + new Vector3(w * 0.5f - T * 0.5f, hh * 0.5f, 0f), T, hh);    // 右
        Set(edge, b + new Vector3(-w * 0.5f + T + Px * 0.5f, hh * 0.5f, 0f), Px, Mathf.Max(0.001f, hh - 2f * T));   // 左の内側の光の線
        gem.transform.position = Snap(b + new Vector3(0f, hh + 2f * Px, 0f));
        glow.transform.position = b + new Vector3(0f, hh * 0.5f, 0f);
    }

    static void Set(SpriteRenderer sr, Vector3 p, float sx, float sy)
    {
        if (sr == null) return;
        sr.transform.position = p;
        sr.transform.localScale = new Vector3(Mathf.Max(0.001f, sx), Mathf.Max(0.001f, sy), 1f);
    }

    static Vector3 Snap(Vector3 p) => new Vector3(Mathf.Round(p.x / Px) * Px, Mathf.Round(p.y / Px) * Px, 0f);
}
