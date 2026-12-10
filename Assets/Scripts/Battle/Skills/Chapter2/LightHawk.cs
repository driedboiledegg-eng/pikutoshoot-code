using System.Collections.Generic;
using UnityEngine;

// ★ 2026-12-09 光の鷹（急降下）：部品（体・頭・尾・左右の羽）を組んで、羽を肩から振って羽ばたかせる
//   上から見た画面なので「高さ」は大きさで見せる（高く上がるほど大きく、降りるほど小さく）。影は呼び手が足元に置く
//   部品が無い時は丸ごとの絵 1 枚で、縦に縮めて羽ばたきの代わりにする
public class LightHawk
{
    const float PPU = 32f;
    public readonly Transform root;
    readonly SpriteRenderer body, head, tail, wingL, wingR, whole, halo;
    readonly List<SpriteRenderer> all = new List<SpriteRenderer>();
    Color tint;
    float alpha = 1f, flap;

    public Vector3 Position { get => root.position; set => root.position = new Vector3(value.x, value.y, 0f); }
    public float Scale { get => root.localScale.x; set => root.localScale = new Vector3(value, value, 1f); }
    // 頭の位置（キラッと光らせる所）
    public Vector3 HeadPos => root.TransformPoint(new Vector3(0f, 9f / PPU, 0f));

    LightHawk(HawkParts parts, Sprite wholeSprite, Vector3 pos, float scale, Color tint, Color glow, string layer, int order)
    {
        this.tint = tint;
        root = new GameObject("LightHawk").transform;
        Position = pos;
        Scale = scale;
        halo = Add("Halo", SkillFx.Glow, Vector2.zero, layer, order - 1);
        float hs = 2.2f / Mathf.Max(0.0001f, SkillFx.Glow.bounds.size.x);
        halo.transform.localScale = new Vector3(hs, hs * 0.7f, 1f);
        halo.color = SkillFx.A(glow, 0.45f);
        if (parts != null && parts.Complete)
        {
            tail = Add("Tail", parts.tail, new Vector2(0f, 13f), layer, order + 1);
            body = Add("Body", parts.body, new Vector2(0f, 0f), layer, order + 2);
            wingR = Add("WingR", parts.wingR, new Vector2(18f, 5f), layer, order + 4);
            wingL = Add("WingL", parts.wingL, new Vector2(-18.5f, 5f), layer, order + 4);
            head = Add("Head", parts.head, new Vector2(0f, 7f), layer, order + 6);
        }
        else whole = Add("Whole", wholeSprite != null ? wholeSprite : SkillFx.Glow, Vector2.zero, layer, order + 2);
        Apply();
    }

    public static LightHawk Create(HawkParts parts, Sprite wholeSprite, Vector3 pos, float scale, Color tint, Color glow,
                                   string layer = "Effect", int order = 60)
        => new LightHawk(parts, wholeSprite, pos, scale, tint, glow, layer, order);

    SpriteRenderer Add(string name, Sprite sp, Vector2 px, string layer, int order)
    {
        GameObject g = new GameObject(name);
        g.transform.SetParent(root, false);
        g.transform.localPosition = px / PPU;
        SpriteRenderer sr = g.AddComponent<SpriteRenderer>();
        sr.sprite = sp;
        RenderLayers.Set(sr, layer);
        sr.sortingOrder = order;
        if (name != "Halo") all.Add(sr);
        return sr;
    }

    public bool Alive => root != null;

    // 羽の角度（度。+ で上へ振り上げる、- で後ろへたたむ）
    public void Flap(float deg)
    {
        flap = deg;
        if (root == null) return;
        if (wingR != null)
        {
            Vector2 shoulderR = new Vector2(4f, 5f), shoulderL = new Vector2(-4f, 5f);
            float r = deg * Mathf.Deg2Rad;
            wingR.transform.localPosition = (shoulderR + new Vector2(Mathf.Cos(r), Mathf.Sin(r)) * 14f) / PPU;
            wingR.transform.localRotation = Quaternion.Euler(0f, 0f, deg);
            wingL.transform.localPosition = (shoulderL + new Vector2(-Mathf.Cos(r), Mathf.Sin(r)) * 14.5f) / PPU;
            wingL.transform.localRotation = Quaternion.Euler(0f, 0f, -deg);
            // 羽を振り上げた時は体が少し沈み、振り下ろすと浮く
            float lift = -Mathf.Sin(r) * 1.5f;
            body.transform.localPosition = new Vector3(0f, Mathf.Round(lift) / PPU, 0f);
            head.transform.localPosition = new Vector3(0f, (7f + Mathf.Round(lift)) / PPU, 0f);
        }
        else if (whole != null)
            whole.transform.localScale = new Vector3(1f, Mathf.Lerp(0.7f, 1.05f, (deg + 60f) / 100f), 1f);
    }

    // 頭を向ける（度。0 で頭が上）
    public void Tilt(float deg) { if (root != null) root.rotation = Quaternion.Euler(0f, 0f, deg); }

    public void SetAlpha(float a) { alpha = Mathf.Clamp01(a); Apply(); }
    public void SetTint(Color c) { tint = c; Apply(); }
    public void SetGlow(Color c, float a) { if (halo != null) halo.color = SkillFx.A(c, a * alpha); }

    void Apply()
    {
        foreach (SpriteRenderer sr in all) if (sr != null) sr.color = SkillFx.A(tint, tint.a * alpha);
        if (halo != null) { Color h = halo.color; h.a = Mathf.Min(h.a, 0.45f * alpha); halo.color = h; }
    }

    // 部品ごとの残像（降りる時の尾）
    public void Afterimage(Color c, float a, float life)
    {
        foreach (SpriteRenderer sr in all) if (sr != null) SkillFx.Afterimage(sr, a, life, c, -8);
    }

    public void Destroy() { if (root != null) Object.Destroy(root.gameObject); }
}
