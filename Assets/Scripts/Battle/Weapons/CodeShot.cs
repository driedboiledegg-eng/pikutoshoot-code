using System;
using System.Collections.Generic;
using UnityEngine;

// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
// ★ 2026-12-26 コードで描く敵が飛ばす物（矢・手斧・石）を、敵の体と同じ細かさのドットで描く
//   （開発者「飛ばす球が悪目立ちしている。目立ちすぎないけど、飛んでいるのは分かるぐらいに」）
//   ・前の赤い縁・属性の光の粒・大きいドットの絵はやめる。暗い 1 ドットの縁と明るい芯だけで見せ、赤は 1 か所だけ（敵の攻撃の色）
//   ・向きごとに描いておいた絵を差し替えて回す（絵を斜めに傾けないので、ドットがそろう）
//   ★ 2026-12-26 描き込みを増やし（絵は FolkArms。持っている武器と同じ）、大きくして、飛ぶ速さを少し落とした
//     （開発者「球ものっぺりしている。馴染んではいるけど、やはり見にくい」）。石は石畳より明るい骨の色。当たりの大きさ・威力は変えない
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
[DefaultExecutionOrder(100)]
public class CodeShot : MonoBehaviour
{
    public enum Kind { Arrow, Axe, Stone, Spear, Leaf, Harpoon }
    const float Ppu = 48f;          // CodeFigureView と同じ細かさ
    const int Size = 65, Mid = 32, Turns = 32;
    public static float Zoom = 1f, Pace = 0.65f;   // 絵の大きさ・飛ぶ速さ（武器の速さに掛ける）

    bool great;   // 門番の 3 本目の大槍（太く長い。通った所の筋も太い）
    Kind kind; float angle, spinDir = 1f, grow; Vector3 last; bool moved;
    WeaponProjectile wp; ArcFlight arc; ProjectileFall fall; Transform look; SpriteRenderer sr, shadow; TrailRenderer trail;
    float fallFrom;

    // 描ける物なら付けて true（ほかの弾は前の見た目のまま）
    public static bool Attach(GameObject proj, WeaponData data, EnemyController owner, bool great = false)
    {
        if (proj == null || data == null || owner == null) return false;
        string n = data.weaponName ?? ""; bool gate = CodeFigureView.IsGate(owner) && n.Contains("槍");   // 門番の投げる槍：持っている槍と同じ絵
        bool leaf = CodeFigureView.IsTamer(owner);   // ★ 2026-12-27 獣使いの手引書：ページからはがれた葉の球
        if (!gate && !leaf && !CodeFigureView.DrawsFolk(owner)) return false;
        Kind k; if (gate) k = Kind.Spear; else if (leaf) { k = Kind.Leaf; TamerFx.Page(proj.transform.position); } else if (n.Contains("手斧")) k = Kind.Axe; else if (n.Contains("銛")) k = Kind.Harpoon; else if (n.Contains("投石")) k = Kind.Stone; else if (n.Contains("弓")) k = Kind.Arrow; else return false;
        SpriteRenderer main = proj.GetComponentInChildren<SpriteRenderer>(); if (main == null) return false;
        CodeShot shot = proj.AddComponent<CodeShot>(); shot.great = great && gate; shot.Setup(k, main); if (k == Kind.Harpoon) HarpoonLine.Begin(shot, owner); return true;
    }
    // ★ 2026-12-27 自機の武器の弾（docs/PLAYER_LOOK_PLAN.md）。形は敵の弾と同じ。赤い所は使わない（赤は敵の攻撃の色）
    bool mine, rough;   // rough：粗末な弓の矢
    public static bool AttachMine(GameObject proj, WeaponData data, bool big = false)
    {
        if (!WeaponLook.On || proj == null || data == null) return false; WeaponArt.Kind w = WeaponArt.For(data.name); if (WeaponArt.NoShot(w)) return false;
        SpriteRenderer main = proj.GetComponentInChildren<SpriteRenderer>(); if (main == null) return false;
        CodeShot s = proj.AddComponent<CodeShot>(); s.mine = true; s.rough = w == WeaponArt.Kind.CrudeBow; s.great = big && w == WeaponArt.Kind.TideSpear; s.Setup(WeaponArt.IsBow(w) ? Kind.Arrow : w == WeaponArt.Kind.HandAxe ? Kind.Axe : w == WeaponArt.Kind.TideSpear ? Kind.Spear : w == WeaponArt.Kind.Harpoon ? Kind.Harpoon : w == WeaponArt.Kind.BeastBook ? Kind.Leaf : Kind.Stone, main); return true;
    }
    // 投石紐：溜まった石ほど、少し大きい（0〜1）
    public bool Slows => kind != Kind.Spear;   // 門番の槍は大きくて目で追えるので、武器の速さのまま
    public void Weight(float k) => grow = Mathf.Clamp01(k);

    void Setup(Kind k, SpriteRenderer main)
    {
        kind = k; main.enabled = false; wp = GetComponent<WeaponProjectile>(); last = transform.position;
        GameObject o = new GameObject("CodeShotLook"); look = o.transform; look.SetParent(transform, false);
        sr = o.AddComponent<SpriteRenderer>(); sr.sortingLayerID = main.sortingLayerID; sr.sortingOrder = main.sortingOrder;
        shadow = SkillFx.Make("CodeShotShadow", SkillFx.Glow, transform.position, 0.4f, new Color(0f, 0f, 0f, 0.42f), RenderLayers.GetName(main), main.sortingOrder - 3);
        // 通った所に、短くうすい筋（白っぽい風。光らせない）
        trail = o.AddComponent<TrailRenderer>(); trail.time = great ? 0.24f : kind == Kind.Arrow ? 0.2f : 0.15f; trail.minVertexDistance = 0.03f;
        float w = (kind == Kind.Spear ? (great ? 0.2f : 0.1f) : kind == Kind.Arrow ? 0.055f : kind == Kind.Axe ? 0.13f : 0.12f) * Zoom; trail.widthCurve = new AnimationCurve(new Keyframe(0f, w), new Keyframe(1f, 0f));
        Shader s = Shader.Find("Sprites/Default"); if (line == null && s != null) line = new Material(s); trail.sharedMaterial = line;
        Gradient g = new Gradient(); Color c = new Color(0.93f, 0.9f, 0.82f);
        g.SetKeys(new[] { new GradientColorKey(c, 0f), new GradientColorKey(c, 1f) }, new[] { new GradientAlphaKey(kind == Kind.Spear ? 0.32f : kind == Kind.Arrow ? 0.5f : kind == Kind.Axe ? 0.3f : 0.24f, 0f), new GradientAlphaKey(0f, 1f) });
        trail.colorGradient = g; trail.sortingLayerID = sr.sortingLayerID; trail.sortingOrder = sr.sortingOrder - 1;
        if (mine) { trail.enabled = false; ShotTail.Begin(this, sr, kind, great); }   // ★ 2026-12-27 自機の弾：軌道の分かる尾
        LateUpdate();
    }
    static Material line;

    void LateUpdate()
    {
        if (look == null) return;
        Vector3 at = transform.position, d = at - last; last = at;
        if (arc == null) arc = GetComponent<ArcFlight>();
        if (fall == null) { fall = GetComponent<ProjectileFall>(); if (fall != null) { fallFrom = transform.eulerAngles.z; if (kind == Kind.Harpoon && !mine) { sr.enabled = shadow.enabled = false; trail.emitting = false; } } }   // 弾かれた銛も、綱でたぐり戻す（HarpoonLine が描く）
        float size = 0f;
        if (fall != null) { angle += Mathf.DeltaAngle(fallFrom, transform.eulerAngles.z); fallFrom = transform.eulerAngles.z; }
        else if (kind == Kind.Arrow || kind == Kind.Spear || kind == Kind.Harpoon) { Vector2 v = wp != null && !moved ? wp.Heading : (Vector2)d; if (v.sqrMagnitude > 1e-6f) angle = Mathf.Atan2(v.y, v.x) * Mathf.Rad2Deg; if (d.sqrMagnitude > 1e-6f) moved = true; }
        else { if (Mathf.Abs(d.x) > 0.001f) spinDir = d.x > 0f ? -1f : 1f; angle += spinDir * (kind == Kind.Axe ? 780f : kind == Kind.Leaf ? 520f : 260f) * Time.deltaTime; }
        if (kind == Kind.Stone) size = grow + (arc != null ? arc.Lift01 * 0.9f : 0f);
        sr.sprite = rough ? Frame(kind, Mathf.RoundToInt(Mathf.Repeat(angle, 360f) / 360f * Turns) % Turns, 1, true) : mine && kind == Kind.Spear ? Frame(kind, Mathf.RoundToInt(Mathf.Repeat(angle, 360f) / 360f * Turns) % Turns, great ? 1 : 0, true) : kind == Kind.Spear ? SpearFrame(Mathf.RoundToInt(Mathf.Repeat(angle, 360f) / 360f * SpearTurns) % SpearTurns, great) : Frame(kind, Mathf.RoundToInt(Mathf.Repeat(angle, 360f) / 360f * Turns) % Turns, kind == Kind.Stone ? Mathf.Clamp(Mathf.RoundToInt(size * 2f), 0, 4) : 0, mine);
        look.rotation = Quaternion.identity;
        Vector3 p = transform.lossyScale; look.localScale = new Vector3(1f / Mathf.Max(0.01f, Mathf.Abs(p.x)), 1f / Mathf.Max(0.01f, Mathf.Abs(p.y)), 1f);
        look.position = new Vector3(Mathf.Round(at.x * Ppu) / Ppu, Mathf.Round(at.y * Ppu) / Ppu, at.z);
        if (shadow == null) return;
        bool show = arc == null && fall == null;   // 山なりの石は ArcFlight の影を使う
        shadow.enabled = show; if (!show) return;
        shadow.transform.position = at + new Vector3(0f, -0.32f, 0f);
        float w = kind == Kind.Spear ? 0.3f + (great ? 2.7f : 2f) * Mathf.Abs(Mathf.Cos(angle * Mathf.Deg2Rad)) : kind == Kind.Arrow || kind == Kind.Harpoon ? ((kind == Kind.Harpoon ? 0.2f : 0.14f) + (kind == Kind.Harpoon ? 0.8f : 0.36f) * Mathf.Abs(Mathf.Cos(angle * Mathf.Deg2Rad))) * Zoom : 0.42f * Zoom;
        Vector3 b = shadow.sprite != null ? shadow.sprite.bounds.size : Vector3.one;
        shadow.transform.localScale = new Vector3(w / Mathf.Max(0.01f, b.x), (great ? 0.22f : 0.15f) * Zoom / Mathf.Max(0.01f, b.y), 1f);
    }
    void OnDestroy()
    {
        if (shadow != null) Destroy(shadow.gameObject);
        PlayerController p = great && !mine && fall == null && gameObject.scene.isLoaded ? PlayerController.Current : null;   // 大槍：当たった・防がれた所で、重い手ごたえ
        if (p != null && Vector2.Distance(p.transform.position, transform.position) < 2.6f) BellToll.GreatHit(last, wp != null ? wp.Heading : Vector2.down);
    }

    // ─── 門番の槍（絵は GatekeeperFigure の槍そのもの）───
    const int SpearTurns = 96;
    static readonly Dictionary<int, Sprite> spears = new Dictionary<int, Sprite>(); static GatekeeperFigure smith;
    // 門番の手の槍の絵（まっすぐ上・まっすぐ右）。落ちて割れる時に細かく切れるように、まわりの余白を除く
    static readonly Sprite[] helds = new Sprite[2];
    public static Sprite HeldSpear(bool upright)
    {
        int k = upright ? 1 : 0; if (helds[k] != null) return helds[k];
        const int L = 150, T = 26; int w = upright ? T : L, h = upright ? L : T;
        helds[k] = Sprite.Create(SpearFrame(upright ? SpearTurns / 4 : 0).texture, new Rect((CodeFigure.W - w) / 2, (CodeFigure.H - h) / 2, w, h), new Vector2(0.5f, 0.5f), Ppu, 0, SpriteMeshType.FullRect); helds[k].hideFlags = HideFlags.HideAndDontSave;
        return helds[k];
    }
    static Sprite SpearFrame(int turn, bool great = false)
    {
        int key = turn + (great ? 1000 : 0); if (spears.TryGetValue(key, out Sprite s) && s != null) return s;
        if (smith == null) smith = new GatekeeperFigure();
        smith.DrawSpear(System.Math.PI * 2 * turn / SpearTurns, great);
        Texture2D t = new Texture2D(CodeFigure.W, CodeFigure.H, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.HideAndDontSave };
        t.LoadRawTextureData(smith.Pixels); t.Apply(false, true);
        s = Sprite.Create(t, new Rect(0, 0, CodeFigure.W, CodeFigure.H), new Vector2(0.5f, 0.5f), Ppu, 0, SpriteMeshType.FullRect); s.hideFlags = HideFlags.HideAndDontSave;
        spears[key] = s; return s;
    }

    // 綱でたぐり戻す銛（HarpoonLine）：飛んでいる時と同じ絵
    public bool Fallen => fall != null;
    public Vector3 Spot => look != null ? look.position : transform.position;
    public float Angle => angle;
    public static Sprite HarpoonFrame(float degrees) => Frame(Kind.Harpoon, Mathf.RoundToInt(Mathf.Repeat(degrees, 360f) / 360f * Turns) % Turns, 0);

    // ─── 絵 ───
    static readonly Dictionary<int, Sprite> frames = new Dictionary<int, Sprite>();
    static Sprite Frame(Kind k, int turn, int size, bool mine = false)
    {
        int key = (int)k * 1000 + size * 100 + turn + (mine ? 100000 : 0);
        if (frames.TryGetValue(key, out Sprite s) && s != null) return s;
        int Size = mine && (k == Kind.Spear || k == Kind.Harpoon) ? 129 : CodeShot.Size, Mid = Size / 2; FolkArms.Ink[] px = new FolkArms.Ink[Size * Size]; double a = Math.PI * 2 * turn / Turns, c = Math.Cos(a), n = Math.Sin(a);
        double z = Zoom * (mine ? k == Kind.Arrow ? 1.3 : k == Kind.Axe ? .74 : k == Kind.Spear ? (size > 0 ? 1.35 : 1) : k == Kind.Harpoon ? 1.2 : 1.15 : 1), ld = -.55 * c + .83 * n, lw = .55 * n + .83 * c, r = (4.6 + size * .9) * z;   // 光は左上から（回っても変わらない）
        for (int y = 0; y < Size; y++) for (int x = 0; x < Size; x++)
        {
            double dx = x - Mid, dy = y - Mid, u = dx * c + dy * n, w = -dx * n + dy * c;
            px[y * Size + x] = mine ? k == Kind.Arrow ? size > 0 ? WeaponArt.Twig(u / z, w / z, ld, lw) : WeaponArt.Shaft(u / z, w / z, ld, lw) : k == Kind.Axe ? WeaponArt.Axe(w / z, u / z, lw, ld) : k == Kind.Spear ? WeaponArt.Spear(u / z, w / z, ld, lw, size > 0) : k == Kind.Harpoon ? FolkArms.Harpoon(u / z + 2.5, w / z, ld, lw) : k == Kind.Stone ? FolkArms.Stone(u / r, w / r, ld, lw) : WeaponArt.Leaf(u / z, w / z, ld, lw) : k == Kind.Arrow ? FolkArms.Arrow(u / z, w / z, ld, lw) : k == Kind.Axe ? FolkArms.Axe(u / z + 8, w / z + 1, ld, lw) : k == Kind.Harpoon ? FolkArms.Harpoon(u / z + 2.5, w / z, ld, lw) : k == Kind.Leaf ? FolkArms.LeafBall(u / z, w / z, ld, lw) : FolkArms.Stone(u / r, w / r, ld, lw);
        }
        // 暗い 1 ドットの縁と、その外にうすい影の縁（地面の模様から切り離す）
        Color32[] o = new Color32[Size * Size]; bool Solid(int q) => px[q].a != 0;
        for (int y = 2; y < Size - 2; y++) for (int x = 2; x < Size - 2; x++)
        {
            int q = y * Size + x; FolkArms.Ink v = px[q];
            if (v.a != 0) o[q] = new Color32(v.r, v.g, v.b, 255);
            else if (Solid(q - 1) || Solid(q + 1) || Solid(q - Size) || Solid(q + Size)) o[q] = new Color32(26, 19, 22, 250);
            else if (Solid(q - 2) || Solid(q + 2) || Solid(q - 2 * Size) || Solid(q + 2 * Size) || Solid(q - Size - 1) || Solid(q - Size + 1) || Solid(q + Size - 1) || Solid(q + Size + 1)) o[q] = new Color32(26, 19, 22, 96);
        }
        Texture2D t = new Texture2D(Size, Size, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.HideAndDontSave };
        t.SetPixels32(o); t.Apply(false, true);
        s = Sprite.Create(t, new Rect(0, 0, Size, Size), new Vector2((Mid + .5f) / Size, (Mid + .5f) / Size), Ppu, 0, SpriteMeshType.FullRect); s.hideFlags = HideFlags.HideAndDontSave;
        frames[key] = s; return s;
    }
}
