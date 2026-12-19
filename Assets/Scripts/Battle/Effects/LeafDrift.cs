using UnityEngine;

// ★ 2026-12-19 舞う葉（2 章の武器の動き：葉擦れの短剣・葉守りの短剣・世界樹の弓など）。
//   葉の絵（HareDodgeSkill.LeafSprite）を飛ばし、くるくる回りながら遅くなって、ひらひら落ちて消える。寿命で必ず消える
public class LeafDrift : MonoBehaviour
{
    Vector2 vel;
    float spin, life, age;
    SpriteRenderer sr;
    Color baseColor;

    public static void Spawn(Vector3 at, Vector2 dir, float speed, int count = 1, Color? tint = null, float life = 0.7f, Sprite sprite = null)
    {
        for (int i = 0; i < count; i++)
        {
            Vector2 d = dir.sqrMagnitude > 0.0001f ? dir.normalized : Random.insideUnitCircle.normalized;
            float a = Random.Range(-40f, 40f) * Mathf.Deg2Rad;
            d = new Vector2(d.x * Mathf.Cos(a) - d.y * Mathf.Sin(a), d.x * Mathf.Sin(a) + d.y * Mathf.Cos(a));
            SpriteRenderer s = SkillFx.Make("LeafDrift", sprite != null ? sprite : HareDodgeSkill.LeafSprite, at, 1f, tint ?? Color.white, "Effect", 12);
            s.transform.localScale = Vector3.one * Random.Range(0.9f, 1.3f);   // ドットのままの大きさ
            s.transform.rotation = Quaternion.Euler(0f, 0f, Random.Range(0f, 360f));
            LeafDrift f = s.gameObject.AddComponent<LeafDrift>();
            f.sr = s; f.baseColor = s.color;
            f.vel = d * speed * Random.Range(0.7f, 1.2f);
            f.spin = Random.Range(-540f, 540f);
            f.life = life * Random.Range(0.8f, 1.2f);
            Destroy(s.gameObject, f.life + 0.1f);
        }
    }

    // ★ 2026-12-19 ボスの倒れる芝居（2 章）：花びら（桃色）と、色を付けられる白い葉（光の葉）
    static Sprite petal, paleLeaf;
    public static Sprite Petal => petal != null ? petal : (petal = Draw(new[] { ".ab.", "abcb", "bccb", ".bb." },
        new Color32(220, 120, 160, 255), new Color32(255, 175, 205, 255), new Color32(255, 225, 238, 255)));
    public static Sprite PaleLeaf => paleLeaf != null ? paleLeaf : (paleLeaf = Draw(new[] { "..aab..", ".abbcb.", "abccccb", ".bcbcb.", "..bb..." },
        new Color32(170, 170, 170, 255), new Color32(225, 225, 225, 255), new Color32(255, 255, 255, 255)));

    static Sprite Draw(string[] rows, Color32 a, Color32 b, Color32 c)
    {
        int h = rows.Length, w = rows[0].Length;
        Color32[] px = new Color32[w * h];
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                char ch = rows[h - 1 - y][x];
                px[y * w + x] = ch == 'a' ? a : ch == 'b' ? b : ch == 'c' ? c : new Color32(0, 0, 0, 0);
            }
        Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
        tex.SetPixels32(px); tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 32f);
    }

    void Update()
    {
        float dt = Time.deltaTime;
        age += dt;
        vel *= Mathf.Exp(-4f * dt);
        vel.y -= 0.9f * dt;   // ひらひら落ちる
        Vector2 sway = new Vector2(Mathf.Sin(age * 9f + spin) * 0.25f, 0f);
        transform.position += (Vector3)((vel + sway) * dt);
        transform.Rotate(0f, 0f, spin * dt);
        spin *= Mathf.Exp(-1.5f * dt);
        if (sr != null) { Color c = baseColor; c.a *= Mathf.Clamp01((life - age) / (life * 0.4f)); sr.color = c; }
    }
}
