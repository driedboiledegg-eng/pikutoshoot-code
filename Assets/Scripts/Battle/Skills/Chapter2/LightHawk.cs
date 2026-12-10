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
    // ★ 2026-12-10 関節のある鷹（HawkParts.Jointed）：羽の内（腕）・外（手）、羽をたたんだ姿
    readonly SpriteRenderer wingInL, wingInR, wingOutL, wingOutR, folded, foldedGlow;
    readonly HawkParts rig;
    readonly bool jointed;
    bool foldedShown;
    // 関節のある鷹は絵が細かい（羽を広げて約 140 ドット）。呼び手の大きさの数字（0.45〜0.95）はそのまま使えるよう、ここで縮める
    const float JointedSize = 0.56f;
    float sizeMul = 1f;
    readonly List<SpriteRenderer> all = new List<SpriteRenderer>();
    readonly List<SpriteRenderer> glowBack = new List<SpriteRenderer>();
    Color tint, glowColor;
    float[] partAlpha;   // 部品ごとの見え方（組み立ての間。ふだんは 1）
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
    public float Scale { get => root.localScale.x / sizeMul; set => root.localScale = new Vector3(value * sizeMul, value * sizeMul, 1f); }
    // 頭の位置（キラッと光らせる所）
    public Vector3 HeadPos => jointed && head != null ? head.transform.position + root.up * (4f / PPU) * root.lossyScale.x : root.TransformPoint(new Vector3(0f, 9f / PPU, 0f));

    LightHawk(HawkParts parts, Sprite wholeSprite, Vector3 pos, float scale, Color tint, Color glow, string layer, int order)
    {
        this.tint = tint;
        glowColor = glow;
        root = new GameObject("LightHawk").transform;
        rig = parts;
        jointed = parts != null && parts.Jointed;
        if (jointed) sizeMul = JointedSize;
        Position = pos;
        Scale = scale;
        halo = Add("Halo", SkillFx.Glow, Vector2.zero, layer, order - 1);
        float hs = 2.2f / Mathf.Max(0.0001f, SkillFx.Glow.bounds.size.x);
        halo.transform.localScale = new Vector3(hs, hs * 0.7f, 1f);
        halo.color = SkillFx.A(glow, 0.45f);
        if (jointed)
        {
            // 並び（組み立ての番号）：0 尾・1 体・2 右の内・3 左の内・4 右の外・5 左の外・6 頭。外の羽は内の羽の上、体は羽の上
            tail = Add("Tail", parts.tail, parts.tailAt, layer, order + 1);
            body = Add("Body", parts.body, Vector2.zero, layer, order + 5);
            wingInR = Add("WingInR", parts.wingInR, parts.innerAt, layer, order + 2);
            wingInL = Add("WingInL", parts.wingInL, new Vector2(-parts.innerAt.x, parts.innerAt.y), layer, order + 2);
            wingOutR = Add("WingOutR", parts.wingOutR, parts.outerAt, layer, order + 3);
            wingOutL = Add("WingOutL", parts.wingOutL, new Vector2(-parts.outerAt.x, parts.outerAt.y), layer, order + 3);
            head = Add("Head", parts.head, parts.headAt, layer, order + 6);
            if (parts.folded != null)
            {
                folded = Add("Folded", parts.folded, Vector2.zero, layer, order + 5);
                all.Remove(folded);   // 組み立ての部品には入れない
            }
        }
        else if (parts != null && parts.Complete)
        {
            tail = Add("Tail", parts.tail, new Vector2(0f, 13f), layer, order + 1);
            body = Add("Body", parts.body, new Vector2(0f, 0f), layer, order + 2);
            wingR = Add("WingR", parts.wingR, new Vector2(18f, 5f), layer, order + 4);
            wingL = Add("WingL", parts.wingL, new Vector2(-18.5f, 5f), layer, order + 4);
            head = Add("Head", parts.head, new Vector2(0f, 7f), layer, order + 6);
        }
        else whole = Add("Whole", wholeSprite != null ? wholeSprite : SkillFx.Glow, Vector2.zero, layer, order + 2);
        partAlpha = new float[all.Count];
        for (int i = 0; i < partAlpha.Length; i++) partAlpha[i] = 1f;
        spiritMat = SpiritMatFor(glow);
        foreach (SpriteRenderer sr in all.ToArray())
        {
            if (spiritMat != null) sr.sharedMaterial = spiritMat;
            if (HaloMat != null) glowBack.Add(GlowCopy(sr, 1.16f, -10));
        }
        if (folded != null)
        {
            if (spiritMat != null) folded.sharedMaterial = spiritMat;
            if (HaloMat != null) foldedGlow = GlowCopy(folded, 1.16f, -10);
        }
        if (jointed) Pose(0f, 1f, 1f);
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

    // ★ 2026-12-10 部品を 1 つずつ動かす（召喚の組み立て。DiveStrikeSkill.PlayerSummon）
    //   毎フレーム、Flap などで形を決めた後に呼ぶ。PartHome＝形の中での本来の場所、PlacePart＝その部品を好きな所・向き・見え方に置く
    //   部品の並び：0 尾・1 体・2 右の羽・3 左の羽・4 頭（部品が無い鷹は 0 だけ）
    public int PartCount => all.Count;
    public Vector3 PartHome(int i) => i >= 0 && i < all.Count && all[i] != null ? all[i].transform.position : Position;
    public void PlacePart(int i, Vector3 world, float rotDeg, float a)
    {
        if (i < 0 || i >= all.Count || all[i] == null) return;
        Transform tr = all[i].transform;
        tr.position = new Vector3(world.x, world.y, 0f);
        tr.localRotation = Quaternion.Euler(0f, 0f, rotDeg) * tr.localRotation;
        partAlpha[i] = Mathf.Clamp01(a);
        Apply();
    }
    // 部品の見え方をみな元に戻す（組み上がった後）
    public void ResetParts()
    {
        if (partAlpha != null) for (int i = 0; i < partAlpha.Length; i++) partAlpha[i] = 1f;
        Apply();
    }

    public bool Alive => root != null;

    // 羽の角度（度。+ で上へ振り上げる、- で後ろへたたむ）
    public void Flap(float deg)
    {
        if (foldedShown) { foldedShown = false; Apply(); }
        Pose(deg, 1f, 1f);
    }

    // ★ 2026-12-10 関節のある羽の形を決める（右の羽の値で考え、左は鏡に写す）
    //   sweepIn：肩での前後の振り（度。+ で前）　elevIn・elevOut：内・外の羽の上下（度。見下ろすと幅が cos で縮む）
    //   foldOut：手首で外の羽を後ろへ折る（度。- で後ろ）　bob：体の上下（ドット）
    void PoseJointed(float sweepIn, float elevIn, float elevOut, float foldOut, float bob)
    {
        if (rig == null) return;
        float sxIn = Mathf.Max(0.35f, Mathf.Cos(elevIn * Mathf.Deg2Rad));
        float sxOut = Mathf.Max(0.25f, Mathf.Cos(elevOut * Mathf.Deg2Rad));
        Vector2 S = rig.shoulder + new Vector2(0f, bob);
        for (int side = 0; side < 2; side++)
        {
            float m = side == 0 ? 1f : -1f;   // 右 +1・左 -1
            SpriteRenderer inner = side == 0 ? wingInR : wingInL, outer = side == 0 ? wingOutR : wingOutL;
            Vector2 sh = new Vector2(S.x * m, S.y);
            float aIn = sweepIn * m;
            Quaternion rIn = Quaternion.Euler(0f, 0f, aIn);
            Vector2 inOff = rig.innerAt - rig.shoulder, wrOff = rig.wrist - rig.shoulder, outOff = rig.outerAt - rig.wrist;
            Vector2 p = sh + (Vector2)(rIn * new Vector3(inOff.x * sxIn * m, inOff.y, 0f));
            inner.transform.localPosition = p / PPU;
            inner.transform.localRotation = rIn;
            inner.transform.localScale = new Vector3(sxIn, 1f, 1f);
            Vector2 w = sh + (Vector2)(rIn * new Vector3(wrOff.x * sxIn * m, wrOff.y, 0f));
            float aOut = (sweepIn + foldOut) * m;
            Quaternion rOut = Quaternion.Euler(0f, 0f, aOut);
            Vector2 q = w + (Vector2)(rOut * new Vector3(outOff.x * sxOut * m, outOff.y, 0f));
            outer.transform.localPosition = q / PPU;
            outer.transform.localRotation = rOut;
            outer.transform.localScale = new Vector3(sxOut, 1f, 1f);
        }
        body.transform.localPosition = new Vector3(0f, Mathf.Round(bob) / PPU, 0f);
        head.transform.localPosition = (rig.headAt + new Vector2(0f, Mathf.Round(bob))) / PPU;
        tail.transform.localPosition = (rig.tailAt + new Vector2(0f, Mathf.Round(bob * 0.5f))) / PPU;
        body.transform.localRotation = head.transform.localRotation = tail.transform.localRotation = Quaternion.identity;
        body.transform.localScale = head.transform.localScale = tail.transform.localScale = Vector3.one;
    }

    // ★ 2026-12-10 羽ばたき（関節のある鷹）：phase は羽ばたきの進み（ラジアン）、amp は振りの大きさ（度）
    //   打ち下ろし：羽をいっぱいに伸ばして下へ（外の羽が少し遅れてついてくる）
    //   打ち上げ：手首を曲げて外の羽を後ろへ折りたたみながら上げる（空気を逃がす）→ 見下ろすと羽の幅が縮んで、外の羽が後ろへ流れる
    //   体は打ち下ろしで少し浮く。関節の無い鷹は今まで通り Flap(sin×amp)
    public void Beat(float phase, float amp)
    {
        if (!jointed) { Flap(Mathf.Sin(phase) * amp); return; }
        flap = Mathf.Sin(phase) * amp;
        float up = Mathf.Cos(phase);                         // + の間が打ち上げ（羽が上がっていく）
        float elevIn = Mathf.Sin(phase) * amp;               // 内の羽の高さ
        float elevOut = Mathf.Sin(phase - 0.55f) * amp * 1.35f;   // 外の羽は遅れて、大きく動く
        float fold = -Mathf.Pow(Mathf.Max(0f, up), 1.4f) * amp * 0.95f;   // 打ち上げで手首を折る
        float sweep = -Mathf.Sin(phase) * amp * 0.12f;       // 打ち下ろしで少し前へ
        PoseJointed(sweep, elevIn, elevOut, fold, -Mathf.Sin(phase) * 1.2f);
    }

    // ★ 2026-12-10 羽をしまう（0〜1）：後ろへ深く倒し、体へ寄せて細くする（突進で空気を切る形）
    //   関節のある鷹は、半分を過ぎたら羽をたたんだ姿の絵に替える
    public void Fold(float k)
    {
        k = Mathf.Clamp01(k);
        if (jointed)
        {
            bool show = folded != null && k >= 0.5f;
            if (show != foldedShown) { foldedShown = show; Apply(); }
            Pose(-70f * k, 1f, 1f);
            return;
        }
        Pose(Mathf.Lerp(-20f, -64f, k), Mathf.Lerp(1f, 0.55f, k), Mathf.Lerp(1f, 0.62f, k));
    }

    void Pose(float deg, float reach, float width)
    {
        flap = deg;
        if (root == null) return;
        if (jointed)
        {
            // 羽の角度 deg：+ は羽を上へ（見下ろすと短く見える）、- は後ろへたたむ（手首で外の羽を深く折る）
            if (deg >= 0f) PoseJointed(deg * 0.12f, deg, deg * 1.25f, 0f, 0f);
            else PoseJointed(deg * 0.35f, 0f, 0f, deg * 1.1f, 0f);
            return;
        }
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
            tail.transform.localPosition = new Vector3(0f, 13f / PPU, 0f);
            body.transform.localRotation = head.transform.localRotation = tail.transform.localRotation = Quaternion.identity;
        }
        else if (whole != null)
            whole.transform.localScale = new Vector3(1f, Mathf.Lerp(0.7f, 1.05f, (deg + 60f) / 100f), 1f);
        if (whole != null) { whole.transform.localPosition = Vector3.zero; whole.transform.localRotation = Quaternion.identity; }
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
        for (int i = 0; i < all.Count; i++)
        {
            SpriteRenderer sr = all[i];
            if (sr == null) continue;
            float pa = partAlpha != null && i < partAlpha.Length ? partAlpha[i] : 1f;
            if (foldedShown) pa = 0f;   // 羽をたたんだ姿の間は、部品を隠す
            sr.color = SkillFx.A(spiritMat != null ? Color.white : tint, bodyA * pa);
            bool edgeHere = edge && bodyA * pa >= 0.52f;
            if (i < glowBack.Count && glowBack[i] != null) glowBack[i].color = SkillFx.A(Color.white, 0.22f * alpha * flicker * pa);
            if (spiritMat != null)
            {
                sr.GetPropertyBlock(mpb);
                mpb.SetFloat("_OutlineGlow", edgeHere ? 1.2f : 0f);
                sr.SetPropertyBlock(mpb);
            }
        }

        if (folded != null)
        {
            float fa = foldedShown ? bodyA : 0f;
            folded.color = SkillFx.A(spiritMat != null ? Color.white : tint, fa);
            if (spiritMat != null) { folded.GetPropertyBlock(mpb); mpb.SetFloat("_OutlineGlow", foldedShown && edge ? 1.2f : 0f); folded.SetPropertyBlock(mpb); }
            if (foldedGlow != null) foldedGlow.color = SkillFx.A(Color.white, foldedShown ? 0.22f * alpha * flicker : 0f);
        }
        if (halo != null) { Color h = halo.color; h.a = Mathf.Min(h.a, 0.45f * alpha); halo.color = h; }
    }

    // 部品ごとの残像（降りる時の尾）
    public void Afterimage(Color c, float a, float life)
    {
        if (foldedShown && folded != null) { SkillFx.Afterimage(folded, a, life, c, -8); return; }
        foreach (SpriteRenderer sr in all) if (sr != null) SkillFx.Afterimage(sr, a, life, c, -8);
    }

    public void Destroy() { if (root != null) Object.Destroy(root.gameObject); }
}
