using UnityEngine;

// ★ 1章のスキルの簡単な見た目（2026-10-22）。専用の絵ができるまでは、共通の光（Glow）と輪（ShockwaveRing）で描く
public static class SkillFx
{
    static Sprite glow, ring;
    public static Sprite Glow => glow != null ? glow : (glow = Resources.Load<Sprite>("Effects/Common/Glow"));
    public static Sprite Ring => ring != null ? ring : (ring = Resources.Load<Sprite>("Effects/Common/ShockwaveRing"));

    // 絵を1枚置く。diameter：見た目の直径（ワールド単位）
    public static SpriteRenderer Make(string name, Sprite sprite, Vector3 pos, float diameter, Color color,
                                      string layer = "Effect", int order = 5, Transform parent = null)
    {
        GameObject obj = new GameObject(name);
        if (parent != null) obj.transform.SetParent(parent, false);
        obj.transform.position = new Vector3(pos.x, pos.y, 0f);
        SpriteRenderer sr = obj.AddComponent<SpriteRenderer>();
        sr.sprite = sprite;
        sr.color = color;
        RenderLayers.Set(sr, layer);
        sr.sortingOrder = order;
        SetDiameter(sr, diameter);
        return sr;
    }

    // 絵の長い方の辺を size（ワールド単位）に合わせる。縦長・横長の絵（槍・弓など）を枠に収める時用
    public static void SetLongestSide(SpriteRenderer sr, float size)
    {
        if (sr == null) return;
        Vector2 b = sr.sprite != null ? (Vector2)sr.sprite.bounds.size : Vector2.one;
        float native = Mathf.Max(0.0001f, b.x, b.y);
        float s = size / native;
        Vector3 parentScale = sr.transform.parent != null ? sr.transform.parent.lossyScale : Vector3.one;
        sr.transform.localScale = new Vector3(s / Mathf.Max(0.0001f, Mathf.Abs(parentScale.x)),
                                              s / Mathf.Max(0.0001f, Mathf.Abs(parentScale.y)), 1f);
    }

    public static void SetDiameter(SpriteRenderer sr, float diameter)
    {
        if (sr == null) return;
        float native = sr.sprite != null ? Mathf.Max(0.0001f, sr.sprite.bounds.size.x) : 1f;
        float s = diameter / native;
        Vector3 parentScale = sr.transform.parent != null ? sr.transform.parent.lossyScale : Vector3.one;
        sr.transform.localScale = new Vector3(s / Mathf.Max(0.0001f, Mathf.Abs(parentScale.x)),
                                              s / Mathf.Max(0.0001f, Mathf.Abs(parentScale.y)), 1f);
    }

    // 広がりながら消える（輪・光）
    public static void Burst(Vector3 pos, float fromDiameter, float toDiameter, Color color, float duration,
                             Sprite sprite = null, string layer = "Effect", int order = 6)
    {
        SpriteRenderer sr = Make("SkillBurst_Auto", sprite != null ? sprite : Ring, pos, fromDiameter, color, layer, order);
        SkillFxAnim anim = sr.gameObject.AddComponent<SkillFxAnim>();
        anim.Play(fromDiameter, toDiameter, duration);
    }

    // 光の筋：from から to へ一瞬で伸びて消える
    public static void Beam(Vector3 from, Vector3 to, Color color, float duration, float width = 0.35f)
    {
        Vector3 d = to - from;
        SpriteRenderer sr = Make("SkillBeam_Auto", Glow, (from + to) * 0.5f, 1f, color, "Effect", 8);
        sr.transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg);
        float native = sr.sprite != null ? sr.sprite.bounds.size.x : 1f;
        sr.transform.localScale = new Vector3(d.magnitude / native * 1.2f, width / native, 1f);
        SkillBeamFade f = sr.gameObject.AddComponent<SkillBeamFade>();
        f.duration = duration;
    }

    // 色を少し変える（a：透明度）
    public static Color A(Color c, float a) { c.a = a; return c; }
}
