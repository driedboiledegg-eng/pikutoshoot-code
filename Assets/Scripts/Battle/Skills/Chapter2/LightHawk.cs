using System.Collections.Generic;
using UnityEngine;

// ★ 2026-12-09 光の鷹（急降下）：部品（体・頭・尾・左右の羽）を組んで、羽を肩から振って羽ばたかせる
//   上から見た画面なので「高さ」は大きさで見せる（高く上がるほど大きく、降りるほど小さく）。影は呼び手が足元に置く
//   部品が無い時は丸ごとの絵 1 枚で、縦に縮めて羽ばたきの代わりにする
//   ★ 2026-12-10 実体のない魂のように（開発者「鷹を実体のない魂のような感じに」）：
//     体は敵の魔物化と同じシェーダー（Custom/SpriteColorAdjust の _Silhouette）で、明暗を淡い金色〜白の濃淡に置き換え、外側 1 ドットを光らせる。
//     透けて揺らめき（LightHawkSpirit が毎フレーム）、部品ごとに白い光の写しを少し大きく後ろに重ねる（光のにじみ）。光の粒をこぼす
public class LightHawk
{
    const float PPU = 32f;
    public readonly Transform root;
    readonly SpriteRenderer body, head, tail, wingL, wingR, whole, halo;
    readonly List<SpriteRenderer> all = new List<SpriteRenderer>();
    readonly List<SpriteRenderer> glowBack = new List<SpriteRenderer>();
    Color tint, glowColor;
    float alpha = 1f, flap, flicker = 1f, nextMote;

    // 魂の体：明暗を「光の色の濃い所 → ほぼ白」の濃淡に置き換え、外側 1 ドットを光の色で光らせる（光の色ごとに 1 つ作って使い回す）
    //   自分の鷹は魂と同じ水色、敵の鷹は金色（呼び手が glow で渡す）
    static readonly Dictionary<int, Material> spiritMats = new Dictionary<int, Material>();
    static Material haloMat;
    MaterialPropertyBlock mpb;
    Material spiritMat;
    static Material SpiritMatFor(Color glow)
    {
        Color32 c32 = glow;
        int key = (c32.r << 16) | (c32.g << 8) | c32.b;
        if (spiritMats.TryGetValue(key, out Material m) && m != null) return m;
        Shader sh = Shader.Find("Custom/SpriteColorAdjust");
        if (sh == null) return null;
        m = new Material(sh);
        m.SetFloat("_Silhouette", 1f);
        m.SetColor("_ShadowColor", new Color(glow.r * 0.72f, glow.g * 0.72f, glow.b * 0.78f, 1f));
        m.SetColor("_LightColor", Color.Lerp(glow, Color.white, 0.85f));
        m.SetFloat("_ToneGain", 1.7f);
        m.SetColor("_OutlineColor", Color.Lerp(glow, Color.white, 0.2f));
        m.SetFloat("_OutlineWidth", 1f);
        m.SetFloat("_OutlineGlow", 1.2f);
        m.SetFloat("_GlowKeep", 0f);
        spiritMats[key] = m;
        return m;
    }
    // にじむ光：形だけ白く
    static Material HaloMat
    {
        get
        {
            if (haloMat != null) return haloMat;
            Shader sh = Shader.Find("Custom/SpriteColorAdjust");
            if (sh == null) return null;
            haloMat = new Material(sh);
            haloMat.SetFloat("_Flash", 1f);
            return haloMat;
        }
    }

    public Vector3 Position { get => root.position; set => root.position = new Vector3(value.x, value.y, 0f); }
    public float Scale { get => root.localScale.x; set => root.localScale = new Vector3(value, value, 1f); }
    // 頭の位置（キラッと光らせる所）
    public Vector3 HeadPos => root.TransformPoint(new Vector3(0f, 9f / PPU, 0f));

    LightHawk(HawkParts parts, Sprite wholeSprite, Vector3 pos, float scale, Color tint, Color glow, string layer, int order)
    {
        this.tint = tint;
        glowColor = glow;
        root = new GameObject("LightHawk").transform;
        Position = pos;
        Scale = scale;
        halo = Add("Halo", SkillFx.Glow, Vector2.zero, layer, order - 1);
        float hs = 2.2f / Mathf.Max(0.0001f, SkillFx.Glow.bounds.size.x);
        halo.transform.localScale = new Vector3(hs, hs * 0.7f, 1f);
        halo.color = SkillFx.A(glow, 0.45f);
        if (parts != null && parts.Complete)
        {
            tail = Add("Tail", parts.tail, new Vector2(0f, 13f), layer, order + 1);
            body = Add("Body", parts.body, new Vector2(0f, 0f), layer, order + 2);
            wingR = Add("WingR", parts.wingR, new Vector2(18f, 5f), layer, order + 4);
            wingL = Add("WingL", parts.wingL, new Vector2(-18.5f, 5f), layer, order + 4);
            head = Add("Head", parts.head, new Vector2(0f, 7f), layer, order + 6);
        }
        else whole = Add("Whole", wholeSprite != null ? wholeSprite : SkillFx.Glow, Vector2.zero, layer, order + 2);
        spiritMat = SpiritMatFor(glow);
        foreach (SpriteRenderer sr in all.ToArray())
        {
            if (spiritMat != null) sr.sharedMaterial = spiritMat;
            if (HaloMat != null) glowBack.Add(GlowCopy(sr, 1.16f, -10));
        }
        root.gameObject.AddComponent<LightHawkSpirit>().hawk = this;
        Apply();
    }

    public static LightHawk Create(HawkParts parts, Sprite wholeSprite, Vector3 pos, float scale, Color tint, Color glow,
                                   string layer = "Effect", int order = 60)
        => new LightHawk(parts, wholeSprite, pos, scale, tint, glow, layer, order);

    SpriteRenderer Add(string name, Sprite sp, Vector2 px, string layer, int order)
    {
        GameObject g = new GameObject(name);
        g.transform.SetParent(root, false);
        g.transform.localPosition = px / PPU;
        SpriteRenderer sr = g.AddComponent<SpriteRenderer>();
        sr.sprite = sp;
        RenderLayers.Set(sr, layer);
        sr.sortingOrder = order;
        if (name != "Halo") all.Add(sr);
        return sr;
    }

    // 白い光の写し（部品の子。部品と一緒に動く）
    SpriteRenderer GlowCopy(SpriteRenderer src, float scale, int orderOffset)
    {
        GameObject g = new GameObject(src.name + "Glow");
        g.transform.SetParent(src.transform, false);
        g.transform.localScale = new Vector3(scale, scale, 1f);
        SpriteRenderer sr = g.AddComponent<SpriteRenderer>();
        sr.sprite = src.sprite;
        sr.sharedMaterial = HaloMat;
        sr.sortingLayerID = src.sortingLayerID;
        sr.sortingOrder = src.sortingOrder + orderOffset;
        return sr;
    }

    // 揺らめき（LightHawkSpirit が毎フレーム呼ぶ）：体の透け具合が小さく揺れ、光の粒をこぼす
    public void Pulse(float time)
    {
        flicker = 0.86f + 0.08f * Mathf.Sin(time * 11f) + 0.05f * Mathf.Sin(time * 23.7f);
        Apply();
        if (alpha > 0.4f && time >= nextMote)
        {
            nextMote = time + 0.07f;
            Vector3 p = root.position + (Vector3)(Random.insideUnitCircle * 0.25f * Scale / 0.45f);
            SkillParticles.Burst(p, SkillFx.A(Color.Lerp(glowColor, Color.white, 0.4f), 0.8f * alpha), 1, 0.35f, 0.45f, 0.05f);
        }
    }

    public bool Alive => root != null;

    // 羽の角度（度。+ で上へ振り上げる、- で後ろへたたむ）
    public void Flap(float deg) => Pose(deg, 1f, 1f);

    // ★ 2026-12-10 羽をしまう（0〜1）：後ろへ深く倒し、体へ寄せて細くする（突進で空気を切る形）
    public void Fold(float k)
    {
        k = Mathf.Clamp01(k);
        Pose(Mathf.Lerp(-20f, -64f, k), Mathf.Lerp(1f, 0.55f, k), Mathf.Lerp(1f, 0.62f, k));
    }

    void Pose(float deg, float reach, float width)
    {
        flap = deg;
        if (root == null) return;
        if (wingR != null)
        {
            Vector2 shoulderR = new Vector2(4f, 5f), shoulderL = new Vector2(-4f, 5f);
            float r = deg * Mathf.Deg2Rad;
            wingR.transform.localPosition = (shoulderR + new Vector2(Mathf.Cos(r), Mathf.Sin(r)) * 14f * reach) / PPU;
            wingR.transform.localRotation = Quaternion.Euler(0f, 0f, deg);
            wingR.transform.localScale = new Vector3(width, 1f, 1f);
            wingL.transform.localPosition = (shoulderL + new Vector2(-Mathf.Cos(r), Mathf.Sin(r)) * 14.5f * reach) / PPU;
            wingL.transform.localRotation = Quaternion.Euler(0f, 0f, -deg);
            wingL.transform.localScale = new Vector3(width, 1f, 1f);
            // 羽を振り上げた時は体が少し沈み、振り下ろすと浮く
            float lift = -Mathf.Sin(r) * 1.5f;
            body.transform.localPosition = new Vector3(0f, Mathf.Round(lift) / PPU, 0f);
            head.transform.localPosition = new Vector3(0f, (7f + Mathf.Round(lift)) / PPU, 0f);
        }
        else if (whole != null)
            whole.transform.localScale = new Vector3(1f, Mathf.Lerp(0.7f, 1.05f, (deg + 60f) / 100f), 1f);
    }

    // 頭を向ける（度。0 で頭が上）
    public void Tilt(float deg) { if (root != null) root.rotation = Quaternion.Euler(0f, 0f, deg); }

    public void SetAlpha(float a) { alpha = Mathf.Clamp01(a); Apply(); }
    public void SetTint(Color c) { tint = c; Apply(); }
    public void SetGlow(Color c, float a) { if (halo != null) halo.color = SkillFx.A(c, a * alpha); }

    void Apply()
    {
        // 体は透ける（0.55〜0.8 で揺らめく）。色は魂のシェーダーが決める
        //   シェーダーは「半分より透けた画素」を縁として塗るので、体がそれより透ける間（現れ始め・消える時）は縁を止める（止めないと黄色い塊に見える）
        float bodyA = tint.a * alpha * 0.8f * flicker;
        bool edge = bodyA >= 0.52f;
        if (mpb == null) mpb = new MaterialPropertyBlock();
        foreach (SpriteRenderer sr in all)
        {
            if (sr == null) continue;
            sr.color = SkillFx.A(spiritMat != null ? Color.white : tint, bodyA);
            if (spiritMat != null)
            {
                sr.GetPropertyBlock(mpb);
                mpb.SetFloat("_OutlineGlow", edge ? 1.2f : 0f);
                sr.SetPropertyBlock(mpb);
            }
        }
        foreach (SpriteRenderer sr in glowBack) if (sr != null) sr.color = SkillFx.A(Color.white, 0.22f * alpha * flicker);
        if (halo != null) { Color h = halo.color; h.a = Mathf.Min(h.a, 0.45f * alpha); halo.color = h; }
    }

    // 部品ごとの残像（降りる時の尾）
    public void Afterimage(Color c, float a, float life)
    {
        foreach (SpriteRenderer sr in all) if (sr != null) SkillFx.Afterimage(sr, a, life, c, -8);
    }

    public void Destroy() { if (root != null) Object.Destroy(root.gameObject); }
}
