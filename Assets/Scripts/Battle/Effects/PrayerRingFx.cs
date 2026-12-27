using UnityEngine;

// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
// ★ 2026-12-26 祈りの灯の輪（聖職者。docs/CHAPTER1_REWORK.md §34）
//   光の線の魔法陣をやめて、聖職者の体を巻く糸がほどけて地面を走り、相手のまわりに編まれる。糸の上の灯が範囲と残り時間を見せる
//   決まり：縦 6 割の楕円で地面に寝かせる・敵と同じ細かさ（1 ユニット 48 ドット）・光らせるのは灯だけ
//   編む（ため）→ Light：灯が糸を伝って、手前から順にともる → SetRemain：1 つずつ消える → Close：糸がほどけて消える
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
public class PrayerRingFx : MonoBehaviour
{
    const float Dot = 1f / 48f, Flat = 0.6f, RunTime = 0.22f, CatchTime = 0.45f, CloseTime = 0.4f;
    const int Lamps = 8, Chain = 44;

    Transform target, from; Vector3 fixedAt;
    bool hadTarget;
    float build, age, litAt = -1f, closeAt = -1f, remain = 1f, nextPaint, start;
    int rx, ry, w, h;
    Texture2D tex; Color32[] px; SpriteRenderer ground;
    readonly SpriteRenderer[] lamps = new SpriteRenderer[Lamps], chain = new SpriteRenderer[Chain];
    readonly bool[] lit = new bool[Lamps];
    SpriteRenderer spark;

    // target：囲む相手（付いていく。無ければ at に置く）　from：糸を出す聖職者　build：編み上がるまでの秒
    public static PrayerRingFx Spawn(Vector3 at, Transform target, Transform from, float radius, float build)
    {
        PrayerRingFx f = new GameObject("PrayerRing_Auto").AddComponent<PrayerRingFx>();
        f.target = target; f.hadTarget = target != null; f.fixedAt = at; f.from = from; f.build = Mathf.Max(0.2f, build);
        f.rx = Mathf.RoundToInt(radius * 48f * 0.96f); f.ry = Mathf.RoundToInt(f.rx * Flat); f.w = f.rx * 2 + 40; f.h = f.ry * 2 + 30;
        f.tex = new Texture2D(f.w, f.h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp }; f.px = new Color32[f.w * f.h];
        f.ground = f.Part("Thread", 2); f.ground.sprite = Sprite.Create(f.tex, new Rect(0, 0, f.w, f.h), new Vector2(0.5f, 0.5f), 48f);
        for (int i = 0; i < Lamps; i++) f.lamps[i] = f.Part("Lamp", 4);
        for (int i = 0; i < Chain; i++) { f.chain[i] = f.Part("Chain", 2); f.chain[i].sprite = Art(4); }
        f.spark = f.Part("Spark", 5); f.spark.enabled = false;
        f.Follow(); Vector2 d = from != null ? (Vector2)(FeetOf(from) - f.transform.position) : Vector2.up; f.start = Mathf.Atan2(d.y / Flat, d.x);
        f.Paint(); return f;
    }
    public bool Closing => closeAt >= 0f;
    // stay：ともった所に残す（ボスの聖職者）。そうでなければ、相手に付いていく
    public void Light(bool stay) { if (stay) { Follow(); target = null; hadTarget = false; } if (litAt < 0f) { litAt = age; build = Mathf.Min(build, Mathf.Max(0.01f, age)); } }
    public void SetRemain(float r) { remain = Mathf.Clamp01(r); }
    public void Close() { if (closeAt < 0f) closeAt = age; }

    SpriteRenderer Part(string name, int order)
    {
        SpriteRenderer sr = new GameObject(name).AddComponent<SpriteRenderer>(); sr.transform.SetParent(transform, false); RenderLayers.Set(sr, "Shadow"); sr.sortingOrder = order; return sr;
    }
    static Vector3 Snap(Vector3 p) => new Vector3(Mathf.Round(p.x / Dot) * Dot, Mathf.Round(p.y / Dot) * Dot, 0f);
    static Vector3 FeetOf(Transform t)
    {
        EnemyController e = t.GetComponent<EnemyController>(); CodeFigureView v = e != null ? CodeFigureView.For(e) : null; return v != null ? v.Feet : t.position + Vector3.down * 0.3f;
    }
    void Follow()
    {
        if (target != null) fixedAt = FeetOf(target); else if (hadTarget) Close();
        transform.position = Snap(fixedAt);
    }
    // i 番目の灯：編み始め（聖職者に近い所）から、左右へ順に
    float LampAngle(int i) => start + ((i & 1) == 0 ? -1f : 1f) * ((i + 1) / 2) * Mathf.PI * 2f / Lamps;
    Vector2 On(float a, float r = 1f) => new Vector2(Mathf.Cos(a) * rx * r, Mathf.Sin(a) * ry * r);

    void Update()
    {
        age += Time.deltaTime; Follow();
        float fade = closeAt < 0f ? 1f : 1f - (age - closeAt) / CloseTime;
        if (fade <= 0f) { Destroy(gameObject); return; }
        float k = Mathf.Clamp01(age / build), since = litAt < 0f ? -1f : age - litAt;
        // 灯：伝わってきた火が、近い所から順にともる。残り時間に合わせて、最後にともった所から消える
        int keep = Mathf.CeilToInt(remain * Lamps - 0.001f); bool changed = false;
        for (int i = 0; i < Lamps; i++)
        {
            float round = i == 0 ? 0f : (i + 1) / 2 / (Lamps * 0.5f);
            bool on = since >= RunTime * 0.7f + round * CatchTime && i < keep && closeAt < 0f;
            if (on != lit[i]) { lit[i] = on; changed = true; if (!on) WildDots.Steam(transform.position + (Vector3)(On(LampAngle(i)) * Dot) + Vector3.up * 0.2f); }
            lamps[i].enabled = k > 0.2f + round * 0.55f && fade > 0.5f;
            lamps[i].sprite = Art(on ? (int)(age * 9f + i * 1.7f) % 3 : 3);
            lamps[i].transform.localPosition = Snap((Vector3)(On(LampAngle(i)) * Dot));
        }
        Thread(k, since, fade);
        if (changed || (age >= nextPaint && (k < 1f || closeAt >= 0f))) { nextPaint = age + 1f / 15f; Paint(); }
    }

    // 聖職者の足元から輪まで、地面を這う糸。ともった後は、手繰られて消える
    void Thread(float k, float since, float fade)
    {
        bool show = from != null && closeAt < 0f && since < RunTime + 0.4f; Vector3 a = show ? FeetOf(from) : Vector3.zero, b = transform.position + (Vector3)(On(start) * Dot); float reach = Mathf.Clamp01(k / 0.18f), gone = since < RunTime ? 0f : (since - RunTime) / 0.4f;
        Vector3 At(float u) { Vector3 d = b - a; return a + d * u + new Vector3(-d.y, d.x * 0.5f, 0f).normalized * (Mathf.Sin(u * 9f + age * 1.5f) * 0.07f * Mathf.Sin(u * Mathf.PI)); }
        for (int i = 0; i < Chain; i++) { float u = (i + 0.5f) / Chain; chain[i].enabled = show && u < reach && u >= gone; if (chain[i].enabled) chain[i].transform.position = Snap(At(u)); }
        spark.enabled = show && since >= 0f && since < RunTime; if (spark.enabled) { spark.sprite = Art((int)(age * 20f) % 3); spark.transform.position = Snap(At(since / RunTime)); }
    }

    static readonly Color32 Pale = new Color32(202, 186, 158, 255), Mid = new Color32(158, 140, 114, 255), Dark = new Color32(58, 46, 36, 190), Thin = new Color32(176, 158, 128, 235);
    static readonly int[] Bayer = { 0, 8, 2, 10, 12, 4, 14, 6, 3, 11, 1, 9, 15, 7, 13, 5 };
    void Paint()
    {
        System.Array.Clear(px, 0, px.Length);
        float k = Mathf.Clamp01(age / build), fade = closeAt < 0f ? 1f : Mathf.Clamp01(1f - (age - closeAt) / CloseTime);
        for (int i = 0; i < Lamps; i++) if (lit[i]) Pool(On(LampAngle(i)));
        // 中の糸：灯から灯へ渡した 2 つの四角（祈りの紋）
        for (int i = 0; i < Lamps; i++)
        {
            float u = Mathf.Clamp01((k - 0.45f - i * 0.04f) / 0.22f); if (u <= 0f) continue;
            float a = start + i * Mathf.PI * 2f / Lamps; Vector2 p = On(a, 0.98f), q = On(a + Mathf.PI * 0.5f, 0.98f); int n = Mathf.CeilToInt((q - p).magnitude * u);
            for (int s = 0; s <= n; s++) { Vector2 c = Vector2.Lerp(p, q, s / Mathf.Max(1f, (q - p).magnitude)); if (s % 9 == 8) continue; Put(c.x, c.y - 1f, Dark); Put(c.x, c.y, Thin); if (s % 9 < 2) Put(c.x, c.y + 1f, Pale); }
        }
        // 外の輪：2 本の糸をより合わせる。編み始めから左右へ伸びて、反対側で結ぶ
        float ring = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((k - 0.15f) / 0.6f)) * Mathf.PI; int steps = Mathf.CeilToInt(ring * rx * 1.1f);
        for (int side = -1; side <= 1; side += 2) for (int s = 0; s <= steps; s++)
        {
            float d = steps == 0 ? 0f : ring * s / steps, a = start + side * d, twist = Mathf.Sin(d * 22f) * 1.6f; Vector2 c = On(a);
            Put(c.x, c.y - 2.4f, Dark); Put(c.x, c.y - twist, Mid); Put(c.x, c.y - twist - 1f, Mid); Put(c.x, c.y + twist, Pale); Put(c.x + 1f, c.y + twist, Pale);
        }
        // 終わり：ほどけて、まばらに消える
        if (fade < 1f) for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) if (Bayer[(y & 3) * 4 + (x & 3)] >= fade * 16f) px[y * w + x] = default;
        tex.SetPixels32(px); tex.Apply(false);
    }
    void Put(float x, float y, Color32 c)
    {
        int ix = Mathf.RoundToInt(x) + w / 2, iy = Mathf.RoundToInt(y) + h / 2; if (ix >= 0 && iy >= 0 && ix < w && iy < h) px[iy * w + ix] = c;
    }
    // 灯が地面に落とす明かり：2 段の楕円。境目は市松
    void Pool(Vector2 at)
    {
        for (int y = -9; y <= 9; y++) for (int x = -16; x <= 16; x++)
        {
            float r = Mathf.Sqrt(x * x / 256f + y * y / 81f); if (r > 1f || (r > 0.72f && ((x + y) & 1) == 0)) continue;
            Put(at.x + x, at.y + y, r < 0.45f ? new Color32(255, 186, 96, 96) : new Color32(240, 150, 70, 54));
        }
    }
    void OnDestroy() { if (ground != null && ground.sprite != null) Destroy(ground.sprite); if (tex != null) Destroy(tex); }

    // ─── 灯の絵：0〜2＝ともっている、3＝消えている、4＝糸のひと目 ───
    static readonly string[][] LampArt = {
        new[] { "...b...", "...b...", "..bcb..", "..bcb..", ".bcdcb.", ".bcdcb.", ".bddcb.", "..bdb..", "..eee..", "..eef..", ".feeff." },
        new[] { "..b....", "..bb...", "..bcb..", ".bccb..", ".bcdcb.", ".bddcb.", ".bcdcb.", "..bdb..", "..eee..", "..eef..", ".feeff." },
        new[] { "....b..", "...bb..", "..bcb..", "..bccb.", ".bcdcb.", ".bcddb.", ".bcdcb.", "..bdb..", "..eee..", "..eef..", ".feeff." },
        new[] { "...f...", "..eee..", "..eef..", ".feeff." },
        new[] { "ee.", ".ff" } };
    static readonly Color32[] Ink = { new Color32(150, 70, 30, 255), new Color32(226, 126, 50, 255), new Color32(255, 196, 104, 255), new Color32(255, 242, 206, 255), new Color32(206, 192, 166, 255), new Color32(128, 112, 90, 255) };
    public static Sprite Fire(int n) => Art(((n % 3) + 3) % 3);   // 同じ灯を、登場の芝居でも使う
    static Sprite[] art;
    static Sprite Art(int n)
    {
        if (art == null || art[0] == null)
        {
            art = new Sprite[LampArt.Length];
            for (int i = 0; i < art.Length; i++)
            {
                string[] a = LampArt[i]; int ah = a.Length, aw = a[0].Length; Color32[] c = new Color32[aw * ah];
                for (int y = 0; y < ah; y++) for (int x = 0; x < aw; x++) if (a[y][x] != '.') c[(ah - 1 - y) * aw + x] = Ink[a[y][x] - 'a'];
                Texture2D t = new Texture2D(aw, ah, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.DontSave }; t.SetPixels32(c); t.Apply(false, true);
                art[i] = Sprite.Create(t, new Rect(0, 0, aw, ah), new Vector2(0.5f, i == 4 ? 0.5f : 0.1f), 48f); art[i].hideFlags = HideFlags.DontSave;
            }
        }
        return art[n];
    }
}
