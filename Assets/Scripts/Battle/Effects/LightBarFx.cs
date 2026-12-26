using UnityEngine;

// ★ 2026-12-25 はっきりした光の帯・光の柱（渡らずの縄の杭・仕上げ）
//   一瞬で伸び、太く光ってから細くなって消える。SkillFx.Beam（ぼんやりした筋）は明るい背景で見えなかったので、色の帯と白い芯で描く
public class LightBarFx : MonoBehaviour
{
    SpriteRenderer core, body, glow; Vector3 from, to; Color color; float width, time, t;
    public static void Spawn(Vector3 from, Vector3 to, Color color, float time, float width, bool fadeEnd = false)
    {
        LightBarFx f = new GameObject("LightBar_Auto").AddComponent<LightBarFx>();
        f.from = from; f.to = to; f.color = color; f.time = Mathf.Max(0.05f, time); f.width = width;
        f.glow = SkillFx.Make("Glow", SkillFx.Glow, from, 0.1f, SkillFx.A(color, 0f), "Effect", 7, f.transform);
        f.body = SkillFx.Make("Body", fadeEnd ? FadeSprite : SkillFx.Square, from, 0.1f, SkillFx.A(color, 0f), "Effect", 8, f.transform);
        f.core = SkillFx.Make("Core", fadeEnd ? FadeSprite : SkillFx.Square, from, 0.1f, SkillFx.A(color, 0f), "Effect", 9, f.transform);
        f.Draw();
    }
    void Update() { t += Time.deltaTime; if (t >= time) { Destroy(gameObject); return; } Draw(); }
    void Draw()
    {
        float k = t / time, grow = UiFx.OutCubic(Mathf.Clamp01(k / 0.2f)), thin = k < 0.2f ? 1.15f : Mathf.Pow(1f - (k - 0.2f) / 0.8f, 1.6f);
        Vector3 d = to - from, end = Vector3.Lerp(from, to, grow);
        Quaternion q = Quaternion.Euler(0f, 0f, Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg); float len = Mathf.Max(0.01f, d.magnitude * grow);
        Vector3 mid = (from + end) * 0.5f;
        void Set(SpriteRenderer s, float w, float l, Color c)
        {
            Vector3 n = s.sprite != null ? s.sprite.bounds.size : Vector3.one;
            s.transform.position = mid; s.transform.rotation = q; s.transform.localScale = new Vector3(l / Mathf.Max(0.001f, n.x), Mathf.Max(0.001f, w) / Mathf.Max(0.001f, n.y), 1f); s.color = c;
        }
        Set(glow, width * 3.2f * thin, len * 1.3f, SkillFx.A(color, 0.7f * thin));
        Set(body, width * thin, len, SkillFx.A(color, 0.6f * Mathf.Clamp01(thin)));
        Set(core, width * 0.42f * thin, len, SkillFx.A(Color.Lerp(color, Color.white, 0.85f), 0.95f));
    }

    // 光の柱：根元は濃く、先（右）へ向けて段々に薄くなる
    static Sprite fade;
    static Sprite FadeSprite
    {
        get
        {
            if (fade != null) return fade;
            Texture2D tex = new Texture2D(16, 1, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            for (int x = 0; x < 16; x++) tex.SetPixel(x, 0, new Color(1f, 1f, 1f, x < 7 ? 1f : Mathf.Pow(1f - (x - 6) / 10f, 1.3f)));
            tex.Apply();
            return fade = Sprite.Create(tex, new Rect(0, 0, 16, 1), new Vector2(0.5f, 0.5f), 16f);
        }
    }
}
