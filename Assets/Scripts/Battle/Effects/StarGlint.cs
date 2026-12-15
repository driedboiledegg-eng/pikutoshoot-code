using UnityEngine;

// ★ 2026-12-15 星のきらめき（星穿ちの長弓・弓長の登場の芝居）：細い光の十字が現れて、少し回りながら縮んで消える。コードだけで描く
public class StarGlint : MonoBehaviour
{
    SpriteRenderer a, b, core;
    float life, age, size;
    Color color;
    public bool unscaled;   // 時間を止めた芝居の中でも動く

    public static StarGlint Spawn(Vector3 pos, float size, Color color, float life, bool unscaled = false, string layer = "Effect", int order = 10)
    {
        GameObject g = new GameObject("StarGlint");
        g.transform.position = pos;
        StarGlint s = g.AddComponent<StarGlint>();
        s.size = size; s.color = color; s.life = Mathf.Max(0.05f, life); s.unscaled = unscaled;
        s.a = SkillFx.Make("GlintA", SkillFx.Square, pos, 1f, color, layer, order, g.transform);
        s.b = SkillFx.Make("GlintB", SkillFx.Square, pos, 1f, color, layer, order, g.transform);
        s.core = SkillFx.Make("GlintCore", SkillFx.Glow, pos, size * 0.45f, SkillFx.A(Color.white, 0.9f), layer, order + 1, g.transform);
        s.Apply(0f);
        return s;
    }

    void Update()
    {
        age += unscaled ? Time.unscaledDeltaTime : Time.deltaTime;
        float k = age / life;
        if (k >= 1f) { Destroy(gameObject); return; }
        Apply(k);
    }

    void Apply(float k)
    {
        // 一瞬で広がり、ゆっくり縮む
        float grow = k < 0.15f ? k / 0.15f : 1f - (k - 0.15f) / 0.85f;
        float len = size * Mathf.Lerp(0.3f, 1f, grow);
        float w = Mathf.Max(0.02f, size * 0.07f * grow);
        float rot = 45f * k;
        Set(a, len, w, rot);
        Set(b, len * 0.75f, w, rot + 90f);
        if (core != null)
        {
            SkillFx.SetDiameter(core, size * 0.45f * grow);
            core.color = SkillFx.A(Color.white, 0.9f * grow);
        }
        Color c = SkillFx.A(color, Mathf.Clamp01(grow * 1.2f));
        if (a != null) a.color = c;
        if (b != null) b.color = c;
    }

    static void Set(SpriteRenderer sr, float len, float w, float deg)
    {
        if (sr == null || sr.sprite == null) return;
        Vector2 n = sr.sprite.bounds.size;
        sr.transform.localPosition = Vector3.zero;
        sr.transform.localRotation = Quaternion.Euler(0f, 0f, deg);
        sr.transform.localScale = new Vector3(len / n.x, w / n.y, 1f);
    }
}
