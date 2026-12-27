using UnityEngine;

// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
// ★ 軌道を回る武器を、茶色い地面の上でも見分けやすくする
//
// ・白っぽい縁取り：同じ絵を上下左右と斜めに少しずつずらして、白一色で後ろに重ねる（WeaponPickup と同じ作り方）
// ・足元の暗いかげ：武器の後ろに、ぼんやりした暗い丸を敷いて、地面から浮かせる
// WeaponBase.Start が自動で付ける。武器の絵・向き・表示・描画の順番は、毎フレーム本体に合わせる
// （レベルアップで絵が変わった時・攻撃の動きで伸び縮みする時も、子なので一緒に動く）。
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
[DisallowMultipleComponent]
public class WeaponOutline : MonoBehaviour
{
    [Tooltip("縁取りの色")]
    public Color outlineColor = new Color(1f, 0.97f, 0.88f, 0.85f);

    [Tooltip("縁取りの太さ（ドット）")]
    public float outlinePixels = 1.2f;

    [Tooltip("足元のかげの色")]
    public Color shadowColor = new Color(0.05f, 0.03f, 0.08f, 0.45f);

    [Tooltip("足元のかげの大きさ（武器の絵の長い辺に対する倍率）")]
    public float shadowSize = 1.25f;

    static readonly Vector2[] Directions =
    {
        Vector2.up, Vector2.down, Vector2.left, Vector2.right,
        new Vector2(0.7f, 0.7f), new Vector2(-0.7f, 0.7f), new Vector2(0.7f, -0.7f), new Vector2(-0.7f, -0.7f),
    };

    static Material whiteMaterial;

    SpriteRenderer body;
    SpriteRenderer[] outlines;
    SpriteRenderer[] darkEdges;   // ★ 2026-12-21 白い縁の外の暗い縁（BackgroundCalm.WeaponDarkEdge の時だけ。docs/BACKGROUND_READABILITY_PLAN.md）
    static readonly Color DarkEdgeColor = new Color(0.04f, 0.03f, 0.07f, 0.9f);
    SpriteRenderer shadow;
    Sprite lastSprite;

    void Start()
    {
        body = GetComponent<SpriteRenderer>();
        if (body == null)
        {
            enabled = false;
            return;
        }

        shadow = CreateChild("WeaponShadow", StolenLoot.GlowSprite());
        shadow.color = shadowColor;

        Material white = WhiteMaterial();
        outlines = new SpriteRenderer[Directions.Length];
        for (int i = 0; i < Directions.Length; i++)
        {
            SpriteRenderer o = CreateChild("WeaponOutline", body.sprite);
            if (white != null) o.material = white;
            o.color = outlineColor;
            outlines[i] = o;
        }
        if (BackgroundCalm.WeaponDarkEdge)
        {
            darkEdges = new SpriteRenderer[Directions.Length];
            for (int i = 0; i < Directions.Length; i++)
            {
                SpriteRenderer o = CreateChild("WeaponDarkEdge", body.sprite);
                if (white != null) o.material = white;
                darkEdges[i] = o;
            }
        }
        Sync(true);
    }

    SpriteRenderer CreateChild(string name, Sprite sprite)
    {
        GameObject obj = new GameObject(name);
        obj.transform.SetParent(transform, false);
        SpriteRenderer r = obj.AddComponent<SpriteRenderer>();
        r.sprite = sprite;
        return r;
    }

    // ★ 2026-12-27 コードで描く武器（WeaponLook）は自分の縁と影を持つ
    bool hidden;
    public void Hide()
    {
        if (hidden || outlines == null) return; hidden = true;
        foreach (SpriteRenderer o in outlines) o.forceRenderingOff = true; if (darkEdges != null) foreach (SpriteRenderer o in darkEdges) o.forceRenderingOff = true; shadow.forceRenderingOff = true;
    }

    void LateUpdate()
    {
        if (body == null) return;
        Sync(false);
    }

    void Sync(bool force)
    {
        bool visible = body.enabled && body.sprite != null;
        int layer = RenderLayers.Get(body);

        // 絵が変わった時（レベルアップ・別の武器のデータ）は、縁取りの絵とずらす幅を入れ直す
        if (force || body.sprite != lastSprite)
        {
            lastSprite = body.sprite;
            float pixel = body.sprite != null ? 1f / body.sprite.pixelsPerUnit : 1f / 32f;
            for (int i = 0; i < outlines.Length; i++)
            {
                outlines[i].sprite = body.sprite;
                outlines[i].transform.localPosition = Directions[i] * pixel * outlinePixels;
            }
            if (darkEdges != null)
                for (int i = 0; i < darkEdges.Length; i++)
                {
                    darkEdges[i].sprite = body.sprite;
                    darkEdges[i].transform.localPosition = Directions[i] * pixel * (outlinePixels + 1.3f);
                }
            if (body.sprite != null)
            {
                Vector2 size = body.sprite.bounds.size;
                float glowSize = Mathf.Max(shadow.sprite.bounds.size.x, 0.01f);
                shadow.transform.localScale = Vector3.one * (Mathf.Max(size.x, size.y) * shadowSize / glowSize);
            }
        }

        foreach (SpriteRenderer o in outlines)
        {
            o.enabled = visible;
            o.flipX = body.flipX;
            o.flipY = body.flipY;
            if (force || RenderLayers.Get(o) != layer) RenderLayers.Set(o, layer);
            o.sortingOrder = body.sortingOrder - 1;
            o.color = new Color(outlineColor.r, outlineColor.g, outlineColor.b, outlineColor.a * body.color.a);
        }

        if (darkEdges != null)
            foreach (SpriteRenderer o in darkEdges)
            {
                o.enabled = visible;
                o.flipX = body.flipX;
                o.flipY = body.flipY;
                if (force || RenderLayers.Get(o) != layer) RenderLayers.Set(o, layer);
                o.sortingOrder = body.sortingOrder - 2;
                o.color = new Color(DarkEdgeColor.r, DarkEdgeColor.g, DarkEdgeColor.b, DarkEdgeColor.a * body.color.a);
            }

        shadow.enabled = visible;
        if (force || RenderLayers.Get(shadow) != layer) RenderLayers.Set(shadow, layer);
        shadow.sortingOrder = body.sortingOrder - 3;
        shadow.color = new Color(shadowColor.r, shadowColor.g, shadowColor.b, shadowColor.a * body.color.a);
    }

    // 絵の形のまま白一色で描く素材（GUI/Text Shader は頂点色で塗りつぶす）
    static Material WhiteMaterial()
    {
        if (whiteMaterial == null)
        {
            Shader shader = Shader.Find("GUI/Text Shader");
            whiteMaterial = shader != null ? new Material(shader) : null;
        }
        return whiteMaterial;
    }
}
