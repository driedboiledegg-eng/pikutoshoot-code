using System.Collections.Generic;
using UnityEngine;

// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
// ★ 2026-12-27 自機の武器を、敵と同じ細かさのドットで描いて出す（絵は WeaponArt。docs/PLAYER_LOOK_PLAN.md）
//   ・前の絵（SpriteRenderer）は残して、描画だけ止める（大きさ・向き・当たり・動きはそのまま前の部品が決める）
//   ・武器が回っても絵は傾けず、向きごとに描き直す。光はいつも左上から
//   ・白い縁はやめ、暗い 1 ドットの縁と、地面に落ちる武器の形の影で見分ける（溜まった時・強化中は縁の色が変わる）
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
[DefaultExecutionOrder(200)]
public class WeaponLook : MonoBehaviour
{
    public static bool On = true;
    public static float Ppu = 48f;            // CodeFigureView と同じ細かさ
    const float Drawn = 48f; const int Size = 144;   // WeaponArt の 1 ドットは 1/48 ユニット
    const float Turn = 5f;                    // 向きの刻み（度）
    static readonly Color32 Edge = new Color32(20, 18, 24, 255);

    WeaponBase weapon; WeaponArt.Kind kind; SpriteRenderer body, sr, shadow; WeaponOutline outline; Color plain; Texture2D tex; Color32[] px; long key = long.MinValue; float wide;
    float open, flip = 1f, next; Sprite lastSprite;
    public static double CostMs; public static int Draws;

    public static bool Attach(WeaponBase w)
    {
        if (!On || w == null || w.weaponData == null || w.GetComponent<WeaponLook>() != null) return false;
        WeaponArt.Kind k = WeaponArt.For(w.weaponData.name); SpriteRenderer b = w.GetComponent<SpriteRenderer>(); if (k == WeaponArt.Kind.None || b == null) return false;
        WeaponLook l = w.gameObject.AddComponent<WeaponLook>(); l.weapon = w; l.kind = k; l.body = b; l.wide = Mathf.Max(0.01f, Mathf.Abs(w.weaponData.weaponScale.x) * WeaponBase.SizeMultiplier); return true;
    }

    void Start()
    {
        tex = new Texture2D(Size, Size, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp }; px = new Color32[Size * Size];
        Sprite s = Sprite.Create(tex, new Rect(0, 0, Size, Size), new Vector2(0.5f, 0.5f), Ppu, 0, SpriteMeshType.FullRect);
        sr = Child("WeaponLookBody", s); shadow = Child("WeaponLookShadow", s);
        outline = GetComponent<WeaponOutline>(); if (outline != null) plain = outline.outlineColor;
    }
    SpriteRenderer Child(string n, Sprite s) { GameObject o = new GameObject(n); o.transform.SetParent(transform, false); SpriteRenderer r = o.AddComponent<SpriteRenderer>(); r.sprite = s; return r; }
    void OnDestroy() { if (sr != null && sr.sprite != null) Destroy(sr.sprite); if (tex != null) Destroy(tex); }

    void LateUpdate()
    {
        if (body == null || sr == null) return;
        body.forceRenderingOff = true; bool show = body.enabled && body.sprite != null && body.color.a > 0.01f; sr.enabled = shadow.enabled = show; if (!show) return;
        WeaponArt.State s = default; s.loaded = weapon.SinceShot > 0.5f;
        if (kind == WeaponArt.Kind.HuntingBow) { s.pull = Mathf.Round(weapon.RangedWind * 12f) / 12f; s.nocked = weapon.RangedWind > 0.15f; }
        if (kind == WeaponArt.Kind.BeastBook)
        {
            Sprite[] pages = weapon.weaponData.pageFrames; bool turning = pages != null && pages.Length > 1 && body.sprite == pages[1]; if (turning && lastSprite != body.sprite) flip = 0f; lastSprite = body.sprite;
            bool wide01 = turning || body.sprite == weapon.weaponData.attackSprite; open = Mathf.MoveTowards(open, wide01 ? 1f : 0f, Time.deltaTime / 0.22f); flip = Mathf.MoveTowards(flip, 1f, Time.deltaTime / 0.24f);
            s.open = Mathf.Round(Mathf.SmoothStep(0f, 1f, open) * 14f) / 14f; s.flip = open > 0.9f ? Mathf.Round(flip * 10f) / 10f : 0;
        }
        Vector3 scale = transform.lossyScale; float grow = Mathf.Round(Mathf.Abs(scale.x) / wide * 25f) / 25f, angle = Mathf.Repeat(Mathf.Round(transform.eulerAngles.z / Turn) * Turn, 360f); bool mirror = body.flipX != scale.x < 0f;
        Color32 rim = Edge; if (outline != null) { outline.Hide(); if (outline.outlineColor != plain) { Color c = outline.outlineColor; rim = new Color(c.r, c.g, c.b, 1f); } }
        long k = (long)angle + 400L * (long)Mathf.RoundToInt(grow * 25f) + 400L * 200 * (mirror ? 1 : 0) + 160000L * ((long)Mathf.Round((float)s.pull * 12f) + 13L * (s.nocked ? 1 : 0) + 26L * (long)Mathf.Round((float)s.open * 14f) + 26L * 15 * (long)Mathf.Round((float)s.flip * 10f) + 4300L * (s.loaded ? 1 : 0)) + ((long)(rim.r >> 3) << 40) + ((long)(rim.g >> 3) << 45) + ((long)(rim.b >> 3) << 50);
        if (k != key && Time.time >= next) { key = k; next = Time.time + 0.03f; Paint(s, angle, grow, mirror, rim); }
        // 傾けず、大きさは 1 ドット＝1/48 ユニットのまま
        Transform t = sr.transform; t.rotation = Quaternion.identity; Vector3 inv = new Vector3(1f / Mathf.Max(0.01f, Mathf.Abs(scale.x)), 1f / Mathf.Max(0.01f, Mathf.Abs(scale.y)), 1f);
        SetWorld(t, transform.position, 1f, 1f); SetWorld(shadow.transform, transform.position + new Vector3(0.05f, -0.24f, 0f), 1f, 0.8f);
        sr.color = body.color; shadow.color = new Color(0f, 0f, 0f, 0.36f * body.color.a);
        sr.sharedMaterial = body.sharedMaterial;
        if (RenderLayers.Get(sr) != RenderLayers.Get(body)) { RenderLayers.Set(sr, RenderLayers.Get(body)); RenderLayers.Set(shadow, RenderLayers.Get(body)); }
        sr.sortingOrder = body.sortingOrder; shadow.sortingOrder = body.sortingOrder - 3;
    }
    // 回っている親の下でも、まっすぐ・決まった大きさで出す
    void SetWorld(Transform t, Vector3 at, float w, float h)
    {
        t.position = new Vector3(Mathf.Round(at.x * Ppu) / Ppu, Mathf.Round(at.y * Ppu) / Ppu, at.z); t.rotation = Quaternion.identity; Vector3 p = transform.lossyScale, s = t.localScale;
        float g = 1f / Mathf.Max(0.01f, Mathf.Abs(p.x)); t.localScale = new Vector3(w * g * Mathf.Sign(p.x), h * g * Mathf.Sign(p.y), 1f);
    }

    // ─── 一覧・装備・落ちた武器・残像に使う、まっすぐ立てた絵（戦闘と同じ大きさ・同じ中心）───
    static readonly Dictionary<WeaponArt.Kind, Sprite> pictures = new Dictionary<WeaponArt.Kind, Sprite>();
    public static Sprite Picture(WeaponData d)
    {
        WeaponArt.Kind k = On && d != null ? WeaponArt.For(d.name) : WeaponArt.Kind.None; if (k == WeaponArt.Kind.None) return null;
        if (pictures.TryGetValue(k, out Sprite s) && s != null) return s;
        Color32[] all = new Color32[Size * Size]; Fill(all, k, new WeaponArt.State { loaded = true }, 0f, 1f, false, Edge);
        int l = Size, r = -1, b = Size, t = -1; for (int y = 0; y < Size; y++) for (int x = 0; x < Size; x++) if (all[y * Size + x].a != 0) { l = Mathf.Min(l, x); r = Mathf.Max(r, x); b = Mathf.Min(b, y); t = Mathf.Max(t, y); }
        int w = r - l + 1, h = t - b + 1; Color32[] cut = new Color32[w * h]; for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) { cut[y * w + x] = all[(y + b) * Size + x + l]; if (cut[y * w + x].a != 0) cut[y * w + x].a = 255; }
        Texture2D tx = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.HideAndDontSave }; tx.SetPixels32(cut); tx.Apply(false);
        s = Sprite.Create(tx, new Rect(0, 0, w, h), new Vector2((Size / 2 - l) / (float)w, (Size / 2 - b) / (float)h), Ppu, 0, SpriteMeshType.FullRect); s.hideFlags = HideFlags.HideAndDontSave; pictures[k] = s; return s;
    }

    static readonly System.Diagnostics.Stopwatch watch = new System.Diagnostics.Stopwatch();
    void Paint(in WeaponArt.State s, float angle, float grow, bool mirror, Color32 rim)
    {
        watch.Restart(); System.Array.Clear(px, 0, px.Length); Fill(px, kind, s, angle, grow, mirror, rim);
        tex.SetPixels32(px); tex.Apply(false); watch.Stop(); CostMs += watch.Elapsed.TotalMilliseconds; Draws++;
    }
    static void Fill(Color32[] px, WeaponArt.Kind kind, in WeaponArt.State s, float angle, float grow, bool mirror, Color32 rim)
    {
        WeaponArt.Begin(kind, s); WeaponArt.Reach(kind, s, out double x0, out double x1, out double y0, out double y1);
        double z = Drawn / Ppu / Mathf.Max(0.1f, grow), a = angle * Mathf.Deg2Rad, c = System.Math.Cos(a), n = System.Math.Sin(a), f = mirror ? -1 : 1;
        double lx = (-.55 * c + .83 * n) * f, ly = .55 * n + .83 * c;   // 左上の光を、武器の向きへ
        const int M = Size / 2;
        double rx = System.Math.Max(System.Math.Abs(x0), System.Math.Abs(x1)), ry = System.Math.Max(System.Math.Abs(y0), System.Math.Abs(y1)); int bx = Mathf.Min(M - 2, (int)((System.Math.Abs(c) * rx + System.Math.Abs(n) * ry) / z) + 2), by = Mathf.Min(M - 2, (int)((System.Math.Abs(n) * rx + System.Math.Abs(c) * ry) / z) + 2);
        for (int y = -by; y < by; y++) for (int x = -bx; x < bx; x++)
        {
            double X = (x + .5) * z, Y = (y + .5) * z, u = (X * c + Y * n) * f, v = -X * n + Y * c; if (u < x0 || u > x1 || v < y0 || v > y1) continue;
            FolkArms.Ink i = WeaponArt.At(u, v, lx, ly); if (i.a != 0) px[(y + M) * Size + x + M] = new Color32(i.r, i.g, i.b, 255);
        }
        for (int y = M - by - 1; y <= M + by; y++) for (int x = M - bx - 1; x <= M + bx; x++)   // 暗い 1 ドットの縁
        {
            int i = y * Size + x; if (px[i].a != 0) continue;
            if (px[i - 1].a == 255 || px[i + 1].a == 255 || px[i - Size].a == 255 || px[i + Size].a == 255) px[i] = new Color32(rim.r, rim.g, rim.b, 254);
        }
    }
}
