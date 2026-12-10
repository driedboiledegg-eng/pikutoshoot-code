using UnityEngine;

// ★ 1章のスキルの簡単な見た目（2026-10-22）。専用の絵ができるまでは、共通の光（Glow）と輪で描く
//   2026-11-14 Burst・Beam・Afterimage は SkillFxPool の物を使い回す（出すたびに作って捨てない。同時に出す数に上限）
//   2026-12-09 輪はドットの輪（PixelRing）。なめらかな光の輪（ShockwaveRing.png）は UI 用の SoftRing だけに残す
public static class SkillFx
{
    static Sprite glow, softRing;
    public static Sprite Glow => glow != null ? glow : (glow = Resources.Load<Sprite>("Effects/Common/Glow"));
    public static Sprite Ring => PixelRing.Base(PixelRing.Style.Edge);         // 段のふち：ふつうの輪・衝撃の波・範囲
    public static Sprite TargetRing => PixelRing.Base(PixelRing.Style.Dash);   // 回る刻み：狙っている相手の印
    public static Sprite DiskRing => PixelRing.Base(PixelRing.Style.Disk);     // 満ちる中身（予告）
    public static Sprite SoftRing => softRing != null ? softRing : (softRing = Resources.Load<Sprite>("Effects/Common/ShockwaveRing"));

    // ★ 2026-12-09 予告の色：スキルの色を残しつつ、危ない色（橙）へ 3.5 割寄せる
    public static readonly Color WarnOrange = new Color(1f, 0.5f, 0.16f, 1f);
    public static Color WarnColor(Color c) { Color w = Color.Lerp(c, WarnOrange, 0.35f); w.a = c.a; return w; }

    // 絵を1枚置く。diameter：見た目の直径（ワールド単位）。呼び手が自分で消す（プールは使わない）
    public static SpriteRenderer Make(string name, Sprite sprite, Vector3 pos, float diameter, Color color,
                                      string layer = "Effect", int order = 5, Transform parent = null)
    {
        GameObject obj = new GameObject(name);
        if (parent != null) obj.transform.SetParent(parent, false);
        obj.transform.position = new Vector3(pos.x, pos.y, 0f);
        SpriteRenderer sr = obj.AddComponent<SpriteRenderer>();
        Fill(sr, sprite, pos, diameter, color, layer, order);
        return sr;
    }

    static void Fill(SpriteRenderer sr, Sprite sprite, Vector3 pos, float diameter, Color color, string layer, int order)
    {
        sr.transform.position = new Vector3(pos.x, pos.y, 0f);
        sr.sprite = sprite;
        sr.color = color;
        RenderLayers.Set(sr, layer);
        sr.sortingOrder = order;
        SetDiameter(sr, diameter);
    }

    // 絵の長い方の辺を size（ワールド単位）に合わせる。縦長・横長の絵（槍・弓など）を枠に収める時用
    public static void SetLongestSide(SpriteRenderer sr, float size)
    {
        if (sr == null) return;
        PixelRingSprite.Plain(sr);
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
        PixelRingSprite.Fit(sr, diameter);   // ★ ドットの輪なら、この大きさに合った絵へ
        float native = sr.sprite != null ? Mathf.Max(0.0001f, sr.sprite.bounds.size.x) : 1f;
        float s = diameter / native;
        Vector3 parentScale = sr.transform.parent != null ? sr.transform.parent.lossyScale : Vector3.one;
        sr.transform.localScale = new Vector3(s / Mathf.Max(0.0001f, Mathf.Abs(parentScale.x)),
                                              s / Mathf.Max(0.0001f, Mathf.Abs(parentScale.y)), 1f);
    }

    // 広がりながら消える（輪・光）。プールの物を使う
    public static void Burst(Vector3 pos, float fromDiameter, float toDiameter, Color color, float duration,
                             Sprite sprite = null, string layer = "Effect", int order = 6)
    {
        SpriteRenderer sr = SkillFxPool.GetSprite("SkillBurst_Auto");
        Fill(sr, sprite != null ? sprite : Ring, pos, fromDiameter, color, layer, order);
        SkillFxAnim anim = sr.GetComponent<SkillFxAnim>();
        if (anim == null) anim = sr.gameObject.AddComponent<SkillFxAnim>();
        anim.Play(fromDiameter, toDiameter, duration);
    }

    // 光の筋：from から to へ一瞬で伸びて消える。プールの物を使う
    public static void Beam(Vector3 from, Vector3 to, Color color, float duration, float width = 0.35f)
    {
        Vector3 d = to - from;
        SpriteRenderer sr = SkillFxPool.GetSprite("SkillBeam_Auto");
        Fill(sr, Glow, (from + to) * 0.5f, 1f, color, "Effect", 8);
        sr.transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg);
        float native = sr.sprite != null ? sr.sprite.bounds.size.x : 1f;
        sr.transform.localScale = new Vector3(d.magnitude / native * 1.2f, width / native, 1f);
        SkillBeamFade f = sr.GetComponent<SkillBeamFade>();
        if (f == null) f = sr.gameObject.AddComponent<SkillBeamFade>();
        f.Begin(duration);
    }

    // ★ 2026-11-14 絵の写しの残像（§2-3）：その絵をそのまま写して、その場に置き、薄くなって消える（幻猪・脱兎）
    public static SpriteRenderer Afterimage(SpriteRenderer source, float alpha, float life, Color? tint = null, int orderOffset = -1)
    {
        if (source == null || source.sprite == null) return null;
        SpriteRenderer sr = SkillFxPool.GetSprite("SkillAfterimage_Auto");
        sr.sprite = source.sprite;
        sr.flipX = source.flipX; sr.flipY = source.flipY;
        sr.transform.position = source.transform.position;
        sr.transform.rotation = source.transform.rotation;
        sr.transform.localScale = source.transform.lossyScale;
        sr.sortingLayerID = source.sortingLayerID;
        sr.sortingOrder = source.sortingOrder + orderOffset;
        Color c = tint ?? source.color; c.a = alpha;
        sr.color = c;
        SkillFxAnim anim = sr.GetComponent<SkillFxAnim>();
        if (anim == null) anim = sr.gameObject.AddComponent<SkillFxAnim>();
        anim.PlayFade(life);   // ★ 大きさは元の絵のまま（以前は幅で縦横を伸ばしていて、長い武器の残像が巨大になっていた）
        return sr;
    }

    // ★ 2026-11-14 地面の範囲の円（§1-10）：構えの間に「届く範囲」をはっきり出す。Close で閉じる
    public static SkillRangeMark GroundRing(Vector3 pos, float radius, Color color, float duration, Transform follow = null)
        => SkillRangeMark.Spawn(pos, radius, color, duration, follow);

    // ★ 2026-12-09 予告の円：外の輪で範囲、中が真ん中から windup 秒で満ち、満ちたら白く光る。Close で閉じる（来なければ満ちてから 0.6 秒で閉じる）
    public static SkillRangeMark WarnRing(Vector3 pos, float radius, Color color, float windup, Transform follow = null)
        => SkillRangeMark.SpawnWarn(pos, radius, color, windup, follow);

    // ★ 2026-11-14 白い四角（画面を暗くする板・窓など）
    static Sprite square;
    public static Sprite Square
    {
        get
        {
            if (square != null) return square;
            Texture2D tex = new Texture2D(4, 4, TextureFormat.RGBA32, false);
            Color32[] px = new Color32[16];
            for (int i = 0; i < 16; i++) px[i] = new Color32(255, 255, 255, 255);
            tex.SetPixels32(px); tex.Apply();
            square = Sprite.Create(tex, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f), 4f);
            return square;
        }
    }

    // 色を少し変える（a：透明度）
    public static Color A(Color c, float a) { c.a = a; return c; }
}
