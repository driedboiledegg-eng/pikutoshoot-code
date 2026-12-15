using UnityEngine;

// ★ 2026-12-14 剣と太陽の紋章（号令。開発者 案 a。docs/SKILL_FX_PLAN.md「号令」・MAGIC_CIRCLE_PLAN「組み上がって出す」）
//   村長の家「剣と太陽の家」の紋を魔法陣にする。コードで描くドット（1/32）
//   ① 30%：真ん中の太陽の円を光のペンが一周なぞる
//   ② 50%：光の筋（12 本。長い・短いを交互に）が時計回りに 1 本ずつ、カチッ、カチッと伸びる
//   ③ 20%：光の剣が真上から落ちてきて、真ん中にどんと突き立つ（OnSlam を呼ぶ）。外の輪が一瞬で閉じる
//   Flare：紋章が燃え上がる（白く光って筋が伸びる）。Close：薄れて消える
public class SunCrestFx : MonoBehaviour
{
    const int PPU = 32;
    int size;
    Texture2D tex;
    SpriteRenderer sr, shade, glow, sword, swordGlow;
    Color32[] buf;
    float[] key;      // 現れる時（0〜1。build に対する割合）
    byte[] kind;      // 1 太陽 2 筋 3 外の輪
    float d, build, t, flash, closeAt = -1f, flareT = -1f;
    int lastRay = -1;
    bool slammed;
    Color color;
    Transform follow; Vector3 offset;
    public System.Action OnSlam;
    public System.Action<int> OnRay;
    const float DiskEnd = 0.3f, RaysEnd = 0.8f;
    const int Rays = 12;

    public static SunCrestFx Spawn(Transform follow, Vector3 offset, float diameter, Color color, float buildTime, string layer = "Shadow", int order = 2)
    {
        GameObject g = new GameObject("SunCrest");
        g.transform.position = (follow != null ? follow.position : Vector3.zero) + offset;
        SunCrestFx fx = g.AddComponent<SunCrestFx>();
        fx.follow = follow; fx.offset = offset;
        fx.Init(diameter, color, buildTime, layer, order);
        return fx;
    }

    void Init(float dia, Color c, float b, string layer, int order)
    {
        d = dia; color = c; build = Mathf.Max(0.3f, b);
        size = Mathf.CeilToInt(dia * PPU) | 1;
        tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
        buf = new Color32[size * size]; key = new float[size * size]; kind = new byte[size * size];
        float R = size * 0.5f, cx = R, cy = R;
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float dx = x + 0.5f - cx, dy = y + 0.5f - cy;
                float r = Mathf.Sqrt(dx * dx + dy * dy) / R;
                float ang = Mathf.Repeat(90f - Mathf.Atan2(dy, dx) * Mathf.Rad2Deg, 360f);   // 上から時計回り
                int id = y * size + x;
                float px = 1f / R;
                // 太陽の円（二重）と真ん中の小さな印
                bool disk = Mathf.Abs(r - 0.3f) < px * 1.1f || Mathf.Abs(r - 0.24f) < px * 0.6f || (r < 0.07f && r > 0.07f - px * 1.2f);
                if (disk) { kind[id] = 1; key[id] = DiskEnd * ang / 360f; continue; }
                // 光の筋：先のとがった三角。長い（偶数）・短い（奇数）
                float seg = 360f / Rays;
                int ri = Mathf.RoundToInt(ang / seg) % Rays;
                float off = Mathf.DeltaAngle(ang, ri * seg);
                bool longRay = ri % 2 == 0;
                float r0 = 0.36f, r1 = longRay ? 0.9f : 0.68f;
                if (r >= r0 && r <= r1)
                {
                    float k = (r - r0) / (r1 - r0);
                    float half = Mathf.Lerp(longRay ? 7.5f : 6f, 0.6f, k) * (0.36f / Mathf.Max(0.2f, r));
                    if (Mathf.Abs(off) <= half)
                    {
                        kind[id] = 2;
                        key[id] = DiskEnd + (RaysEnd - DiskEnd) * (ri / (float)Rays) + 0.035f * k;
                        continue;
                    }
                }
                // 外の輪（剣が突き立つと閉じる）
                if (Mathf.Abs(r - 0.96f) < px * 0.8f) { kind[id] = 3; key[id] = 1f; }
            }
        Sprite spr = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), PPU);
        glow = SkillFx.Make("CrestGlow", SkillFx.Glow, transform.position, dia * 0.9f, SkillFx.A(c, 0f), layer, order - 2, transform);
        shade = SkillFx.Make("CrestShade", spr, transform.position + Vector3.down / PPU, 1f, new Color(0.12f, 0.05f, 0f, 0.75f), layer, order - 1, transform);
        shade.transform.localScale = Vector3.one;
        sr = SkillFx.Make("Crest", spr, transform.position, 1f, Color.white, layer, order, transform);
        sr.transform.localScale = Vector3.one;
        // 光の剣（真上から落ちてくる。先が下）
        sword = SkillFx.Make("Sword", SwordSprite, transform.position, 1f, SkillFx.A(Color.white, 0f), "Effect", 14, transform);
        sword.transform.localScale = Vector3.one * (dia / 3f);
        swordGlow = SkillFx.Make("SwordGlow", SkillFx.Glow, transform.position, 1.2f, SkillFx.A(c, 0f), "Effect", 13, transform);
    }

    public void Flare() { flareT = 0f; flash = 1f; }
    public void Close() { if (closeAt < 0f) closeAt = t; }

    void Update()
    {
        float dt = Time.deltaTime;
        t += dt;
        if (follow != null) transform.position = follow.position + offset;
        float prog = t / build;
        float fade = closeAt >= 0f ? 1f - Mathf.Clamp01((t - closeAt) / 0.4f) : 1f;
        // 筋が 1 本伸びるたびに知らせる（カチッ）
        int ray = Mathf.FloorToInt((prog - DiskEnd) / (RaysEnd - DiskEnd) * Rays);
        while (lastRay < Mathf.Min(ray, Rays - 1)) { lastRay++; if (lastRay >= 0) { OnRay?.Invoke(lastRay); flash = Mathf.Max(flash, 0.25f); } }
        // 剣：真上から加速して落ちる
        float sk = Mathf.Clamp01((prog - RaysEnd) / (1f - RaysEnd));
        if (sword != null)
        {
            float fall = sk * sk * sk;
            float h = Mathf.Lerp(d * 1.1f, 0f, fall);
            sword.transform.localPosition = new Vector3(0f, h, 0f);
            float a = slammed ? 1f : Mathf.Clamp01(sk * 4f);
            sword.color = SkillFx.A(Color.Lerp(Color.white, Color.Lerp(color, Color.white, 0.5f), slammed ? Mathf.Clamp01((t - build) * 3f) : 0f), a * fade);
            swordGlow.transform.localPosition = new Vector3(0f, h + d * 0.18f, 0f);
            swordGlow.color = SkillFx.A(color, 0.5f * a * fade);
        }
        if (!slammed && prog >= 1f)
        {
            slammed = true; flash = 1f;
            OnSlam?.Invoke();
        }
        if (flareT >= 0f) flareT += dt;
        float flare = flareT >= 0f ? Mathf.Clamp01(1f - flareT / 0.5f) : 0f;
        flash = Mathf.Max(0f, flash - dt * 3f);
        // 絵：出来た所だけ。出来たては白く光る
        bool busy = prog < 1.3f || flash > 0f || flare > 0f || closeAt >= 0f;
        if (busy)
        {
            Color baseC = Color.Lerp(color, Color.white, 0.15f), sun = Color.Lerp(color, Color.white, 0.4f);
            for (int i = 0; i < buf.Length; i++)
            {
                int k = kind[i];
                if (k == 0 || prog < key[i]) { buf[i] = new Color32(0, 0, 0, 0); continue; }
                float age = (prog - key[i]) * build;
                float hot = Mathf.Clamp01(1f - age / 0.2f);
                Color c = k == 1 ? sun : baseC;
                c = Color.Lerp(c, Color.white, Mathf.Max(hot, flash * 0.8f, flare * (k == 2 ? 1f : 0.5f)));
                c.a = fade;
                buf[i] = c;
            }
            tex.SetPixels32(buf); tex.Apply(false);
        }
        float s = 1f + 0.12f * flare;
        sr.transform.localScale = shade.transform.localScale = Vector3.one * s;
        if (glow != null) glow.color = SkillFx.A(Color.Lerp(color, Color.white, flash * 0.5f), (0.25f * Mathf.Clamp01(prog) + 0.5f * Mathf.Max(flash, flare)) * fade);
        if (closeAt >= 0f && fade <= 0f) Destroy(gameObject);
    }

    // 剣の絵（ドット。先が下・柄が上）。ピボットは先
    static Sprite swordSprite;
    static Sprite SwordSprite
    {
        get
        {
            if (swordSprite != null) return swordSprite;
            string[] rows =
            {
                "....###....",
                "....#o#....",
                "....###....",
                ".....#.....",
                ".....#.....",
                ".#########.",
                "##ooooooo##",
                ".#########.",
                "....#w#....",
                "....#w#....",
                "....#w#....",
                "....#w#....",
                "....#w#....",
                "....#w#....",
                "....#w#....",
                "....#w#....",
                "....#w#....",
                "....#w#....",
                "....#w#....",
                "....#w#....",
                ".....#.....",
                ".....#.....",
            };
            int w = rows[0].Length, h = rows.Length;
            Texture2D tx = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };
            Color32[] px = new Color32[w * h];
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    char ch = rows[y][x];
                    px[(h - 1 - y) * w + x] = ch == '#' ? new Color32(255, 236, 190, 255) : ch == 'w' ? new Color32(255, 255, 255, 255) : ch == 'o' ? new Color32(255, 170, 80, 255) : new Color32(0, 0, 0, 0);
                }
            tx.SetPixels32(px); tx.Apply();
            swordSprite = Sprite.Create(tx, new Rect(0, 0, w, h), new Vector2(0.5f, 0f), 16f);
            return swordSprite;
        }
    }

    void OnDestroy() { if (tex != null) Destroy(tex); }
}
