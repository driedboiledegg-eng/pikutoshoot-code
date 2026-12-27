using System;
using System.Collections.Generic;
using UnityEngine;

// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
// ★ 2026-12-26 コードで描く敵が飛ばす物（矢・手斧・石）を、敵の体と同じ細かさのドットで描く
//   （開発者「飛ばす球が悪目立ちしている。目立ちすぎないけど、飛んでいるのは分かるぐらいに」）
//   ・前の赤い縁・属性の光の粒・大きいドットの絵はやめる。暗い 1 ドットの縁と明るい芯だけで見せ、赤は 1 か所だけ（敵の攻撃の色）
//   ・向きごとに描いておいた絵を差し替えて回す（絵を斜めに傾けないので、ドットがそろう）
//   ・見た目だけ。当たりの大きさ・速さ・守りの決まりは変えない
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
[DefaultExecutionOrder(100)]
public class CodeShot : MonoBehaviour
{
    public enum Kind { Arrow, Axe, Stone }
    const float Ppu = 48f;          // CodeFigureView と同じ細かさ
    const int Size = 33, Mid = 16, Turns = 24;

    Kind kind; float angle, spinDir = 1f, grow; Vector3 last; bool moved;
    WeaponProjectile wp; ArcFlight arc; ProjectileFall fall; Transform look; SpriteRenderer sr, shadow; TrailRenderer trail;
    float fallFrom;

    // 描ける物なら付けて true（ほかの弾は前の見た目のまま）
    public static bool Attach(GameObject proj, WeaponData data, EnemyController owner)
    {
        if (proj == null || data == null || owner == null || !CodeFigureView.DrawsFolk(owner)) return false;
        string n = data.weaponName ?? "";
        Kind k; if (n.Contains("手斧")) k = Kind.Axe; else if (n.Contains("投石")) k = Kind.Stone; else if (n.Contains("弓")) k = Kind.Arrow; else return false;
        SpriteRenderer main = proj.GetComponentInChildren<SpriteRenderer>(); if (main == null) return false;
        proj.AddComponent<CodeShot>().Setup(k, main); return true;
    }
    // 投石紐：溜まった石ほど、少し大きい（0〜1）
    public void Weight(float k) => grow = Mathf.Clamp01(k);

    void Setup(Kind k, SpriteRenderer main)
    {
        kind = k; main.enabled = false; wp = GetComponent<WeaponProjectile>(); last = transform.position;
        GameObject o = new GameObject("CodeShotLook"); look = o.transform; look.SetParent(transform, false);
        sr = o.AddComponent<SpriteRenderer>(); sr.sortingLayerID = main.sortingLayerID; sr.sortingOrder = main.sortingOrder;
        shadow = SkillFx.Make("CodeShotShadow", SkillFx.Glow, transform.position, 0.4f, new Color(0f, 0f, 0f, 0.3f), RenderLayers.GetName(main), main.sortingOrder - 3);
        if (kind == Kind.Stone) return;
        // 通った所に、短くうすい筋（白っぽい風。光らせない）
        trail = o.AddComponent<TrailRenderer>(); trail.time = kind == Kind.Arrow ? 0.14f : 0.12f; trail.minVertexDistance = 0.03f;
        float w = kind == Kind.Arrow ? 0.035f : 0.09f; trail.widthCurve = new AnimationCurve(new Keyframe(0f, w), new Keyframe(1f, 0f));
        Shader s = Shader.Find("Sprites/Default"); if (line == null && s != null) line = new Material(s); trail.sharedMaterial = line;
        Gradient g = new Gradient(); Color c = new Color(0.93f, 0.9f, 0.82f);
        g.SetKeys(new[] { new GradientColorKey(c, 0f), new GradientColorKey(c, 1f) }, new[] { new GradientAlphaKey(kind == Kind.Arrow ? 0.42f : 0.26f, 0f), new GradientAlphaKey(0f, 1f) });
        trail.colorGradient = g; trail.sortingLayerID = sr.sortingLayerID; trail.sortingOrder = sr.sortingOrder - 1;
        LateUpdate();
    }
    static Material line;

    void LateUpdate()
    {
        if (look == null) return;
        Vector3 at = transform.position, d = at - last; last = at;
        if (arc == null) arc = GetComponent<ArcFlight>();
        if (fall == null) { fall = GetComponent<ProjectileFall>(); if (fall != null) fallFrom = transform.eulerAngles.z; }
        float size = 0f;
        if (fall != null) { angle += Mathf.DeltaAngle(fallFrom, transform.eulerAngles.z); fallFrom = transform.eulerAngles.z; }
        else if (kind == Kind.Arrow) { Vector2 v = wp != null && !moved ? wp.Heading : (Vector2)d; if (v.sqrMagnitude > 1e-6f) angle = Mathf.Atan2(v.y, v.x) * Mathf.Rad2Deg; if (d.sqrMagnitude > 1e-6f) moved = true; }
        else { if (Mathf.Abs(d.x) > 0.001f) spinDir = d.x > 0f ? -1f : 1f; angle += spinDir * (kind == Kind.Axe ? 780f : 260f) * Time.deltaTime; }
        if (kind == Kind.Stone) size = grow + (arc != null ? arc.Lift01 * 0.9f : 0f);
        sr.sprite = Frame(kind, Mathf.RoundToInt(Mathf.Repeat(angle, 360f) / 360f * Turns) % Turns, kind == Kind.Stone ? Mathf.Clamp(Mathf.RoundToInt(size * 2f), 0, 4) : 0);
        look.rotation = Quaternion.identity;
        Vector3 p = transform.lossyScale; look.localScale = new Vector3(1f / Mathf.Max(0.01f, Mathf.Abs(p.x)), 1f / Mathf.Max(0.01f, Mathf.Abs(p.y)), 1f);
        look.position = new Vector3(Mathf.Round(at.x * Ppu) / Ppu, Mathf.Round(at.y * Ppu) / Ppu, at.z);
        if (shadow == null) return;
        bool show = arc == null && fall == null;   // 山なりの石は ArcFlight の影を使う
        shadow.enabled = show; if (!show) return;
        shadow.transform.position = at + new Vector3(0f, -0.28f, 0f);
        float w = kind == Kind.Arrow ? 0.12f + 0.2f * Mathf.Abs(Mathf.Cos(angle * Mathf.Deg2Rad)) : 0.36f;
        Vector3 b = shadow.sprite != null ? shadow.sprite.bounds.size : Vector3.one;
        shadow.transform.localScale = new Vector3(w / Mathf.Max(0.01f, b.x), 0.13f / Mathf.Max(0.01f, b.y), 1f);
    }
    void OnDestroy() { if (shadow != null) Destroy(shadow.gameObject); }

    // ─── 絵 ───
    static readonly Dictionary<int, Sprite> frames = new Dictionary<int, Sprite>();
    static Sprite Frame(Kind k, int turn, int size)
    {
        int key = (int)k * 1000 + size * 100 + turn;
        if (frames.TryGetValue(key, out Sprite s) && s != null) return s;
        Color32[] px = new Color32[Size * Size]; double a = Math.PI * 2 * turn / Turns, c = Math.Cos(a), n = Math.Sin(a);
        for (int y = 0; y < Size; y++) for (int x = 0; x < Size; x++)
        {
            double dx = x - Mid, dy = y - Mid;
            px[y * Size + x] = k == Kind.Arrow ? Arrow(dx * c + dy * n, -dx * n + dy * c) : k == Kind.Axe ? Axe(dx * c + dy * n, -dx * n + dy * c) : Stone(dx * c + dy * n, -dx * n + dy * c, dx, dy, 3.4 + size * .8);
        }
        Color32 dark = k == Kind.Arrow ? new Color32(34, 24, 24, 245) : new Color32(26, 20, 24, 235);   // 暗い 1 ドットの縁
        Color32[] o = (Color32[])px.Clone();
        for (int y = 1; y < Size - 1; y++) for (int x = 1; x < Size - 1; x++) { int i = y * Size + x; if (px[i].a == 0 && (px[i - 1].a > 0 || px[i + 1].a > 0 || px[i - Size].a > 0 || px[i + Size].a > 0)) o[i] = dark; }
        Texture2D t = new Texture2D(Size, Size, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.HideAndDontSave };
        t.SetPixels32(o); t.Apply(false, true);
        s = Sprite.Create(t, new Rect(0, 0, Size, Size), new Vector2((Mid + .5f) / Size, (Mid + .5f) / Size), Ppu, 0, SpriteMeshType.FullRect); s.hideFlags = HideFlags.HideAndDontSave;
        frames[key] = s; return s;
    }
    static readonly Color32 None = new Color32(0, 0, 0, 0), Wood = new Color32(186, 156, 112, 255), Tip = new Color32(214, 214, 202, 255), Red = new Color32(196, 84, 58, 255), RedDark = new Color32(142, 58, 46, 255),
        Haft = new Color32(150, 116, 78, 255), Steel = new Color32(134, 138, 138, 255), Edge = new Color32(220, 222, 210, 255);
    // u＝進む向き、w＝横
    static Color32 Arrow(double u, double w)
    {
        double a = Math.Abs(w);
        if (u >= 5 && u < 9 && a < (9.4 - u) * .5) return Tip;
        if (u >= -9 && u < -4.5 && a < 1.6) return a < .55 ? RedDark : Red;   // 矢羽根
        return u >= -9 && u < 6 && a < .62 ? Wood : None;
    }
    static Color32 Axe(double u, double w)
    {
        if (u > 3.2 - Math.Max(0, w) * .22 && u < 9 + Math.Max(0, w) * .16 && w > -1.8 && w < 7) return w > 5.4 ? Edge : Steel;
        if (Math.Abs(w) < 1.05 && u > -11 && u < 10) return u < -7.5 ? Red : Haft;   // 柄の端の、すり切れた赤い布
        return None;
    }
    static Color32 Stone(double u, double w, double dx, double dy, double r)
    {
        double a = Math.Atan2(w, u), edge = r * (1 + .10 * Math.Cos(a * 3 + .6) + .06 * Math.Cos(a * 5 + 2)); if (dx * dx + dy * dy > edge * edge) return None;
        double l = (-dx * .55 + dy * .85) / r + .22 * Math.Cos(u * 1.7 + w * .9);   // 光は左上から（回っても変わらない）
        return l > .5 ? new Color32(212, 206, 190, 255) : l > -.1 ? new Color32(160, 152, 140, 255) : l > -.6 ? new Color32(116, 106, 102, 255) : new Color32(84, 72, 74, 255);
    }
}
