using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
// ★ スキル・敵を選んだ時の、左下の情報の板（2026-10-27）
//   右の辺が斜めに切れた半透明の黒い板。上の辺に色の線（敵は脅威の色、スキルは水色）。
//   スキルカードの並びのすぐ上に置く（PlaceAboveLane）。右側には SelectionFocus が姿を出す。
//   開く時は左から少しすべり込み、名前など「ドンと置く」文字は一瞬大きく出てから縮む（AddSlam）。
//   使う側：SkillSelectionController（スキル）、EnemyTapDetail（敵）
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
public class FocusPanel : MonoBehaviour
{
    // 板の色（大事な所は透けて見えるくらい）
    public static readonly Color Back = new Color(0.03f, 0.02f, 0.06f, 0.78f);
    public static readonly Color Text = new Color(0.96f, 0.94f, 0.9f);
    public static readonly Color Sub = new Color(0.78f, 0.75f, 0.84f);
    public const string Red = "#FF5C4D";
    public const string Green = "#7CE07A";
    public static readonly Color RedColor = new Color(1f, 0.36f, 0.3f);
    public static readonly Color GreenColor = new Color(0.49f, 0.88f, 0.48f);
    public static readonly Color SkillAccent = new Color(0.24f, 0.9f, 1f);

    // 板の幅（画面の幅に対する割合）
    public const float WidthRatio = 0.66f;
    const float SideMargin = 16f, Slant = 48f, LaneGap = 12f;

    public RectTransform Rect { get; private set; }
    public CanvasGroup Group { get; private set; }
    SlantGraphic bg;
    float openTime;
    readonly List<RectTransform> slams = new List<RectTransform>();

    public static FocusPanel Create(Transform parent, string name, float height)
    {
        RectTransform rt = UITheme.NewRect(name, parent);
        rt.anchorMin = new Vector2(0f, 0f);
        rt.anchorMax = new Vector2(WidthRatio, 0f);
        rt.pivot = new Vector2(0f, 0f);
        rt.offsetMin = new Vector2(SideMargin, 0f);
        rt.offsetMax = new Vector2(0f, 0f);
        rt.sizeDelta = new Vector2(rt.sizeDelta.x, height);
        rt.anchoredPosition = new Vector2(SideMargin, 300f);

        FocusPanel p = rt.gameObject.AddComponent<FocusPanel>();
        p.Rect = rt;
        p.bg = rt.gameObject.AddComponent<SlantGraphic>();
        p.bg.color = Back;
        p.bg.slant = Slant;
        p.bg.raycastTarget = false;
        p.Group = rt.gameObject.AddComponent<CanvasGroup>();
        p.Group.blocksRaycasts = true;   // 中のボタンだけ当たる（ほかの絵は当たり判定を切る）
        return p;
    }

    // 文字の右端を、斜めに切れた辺に合わせるための余白（板の上の方ほど広い）
    public static float RightPad => Slant + 20f;

    public void SetAccent(Color c)
    {
        bg.accent = c;
        bg.SetVerticesDirty();
    }

    // 一瞬大きく出てから縮む文字（名前・大きな数字）
    public void AddSlam(RectTransform rt)
    {
        if (rt != null && !slams.Contains(rt)) slams.Add(rt);
    }

    public void Open()
    {
        if (!gameObject.activeSelf) openTime = Time.unscaledTime;
        gameObject.SetActive(true);
        transform.SetAsLastSibling();
        Animate();
    }

    // 開き直した時（中身だけ変わった時）も、文字はもう一度ドンと置く
    public void Restart()
    {
        openTime = Time.unscaledTime;
        Animate();
    }

    public void Close() => gameObject.SetActive(false);

    void Update() => Animate();

    void Animate()
    {
        float t = Time.unscaledTime - openTime;
        float k = Mathf.Clamp01(t / 0.22f);
        k = 1f - (1f - k) * (1f - k) * (1f - k);
        Group.alpha = k;
        Vector2 p = Rect.anchoredPosition;
        Rect.anchoredPosition = new Vector2(SideMargin - 60f * (1f - k), p.y);

        float s = Mathf.Clamp01((t - 0.1f) / 0.18f);
        float scale = t < 0.1f ? 0f : Mathf.Lerp(1.45f, 1f, 1f - (1f - s) * (1f - s));
        foreach (RectTransform r in slams)
            if (r != null) r.localScale = Vector3.one * scale;
    }

    // スキルカードの並びのすぐ上に置く（並びが見つからなければ画面の下から）
    public void PlaceAboveLane()
    {
        RectTransform parent = Rect.parent as RectTransform;
        if (parent == null) return;
        float y = 300f;
        float screenY = Mathf.Max(SelectionFocus.LaneTopScreenY(), HPBarUI.PanelTopScreenY);   // ★ 2026-10-31 下の専用エリアの上
        if (screenY > 0f)
        {
            Canvas c = parent.GetComponentInParent<Canvas>();
            Camera cam = c != null && c.rootCanvas.renderMode != RenderMode.ScreenSpaceOverlay ? c.rootCanvas.worldCamera : null;
            if (RectTransformUtility.ScreenPointToLocalPointInRectangle(parent, new Vector2(0f, screenY), cam, out Vector2 local))
                y = local.y - parent.rect.yMin + LaneGap;
        }
        Rect.anchoredPosition = new Vector2(Rect.anchoredPosition.x, y);
    }

    // ━━━ 部品づくりの手伝い ━━━
    public TextMeshProUGUI NewText(string name, float size, Color color, bool heavy = false,
        TextAlignmentOptions align = TextAlignmentOptions.TopLeft)
    {
        TextMeshProUGUI t = UITheme.NewText(Rect, "", size, color, align, name);
        if (heavy) GameFonts.UseHeavy(t);
        t.textWrappingMode = TextWrappingModes.NoWrap;
        t.raycastTarget = false;
        return t;
    }

    // 太い縁取り（にぎやかな盤面の上でも読める）
    //   非表示のまま作った文字は描画の準備がまだで、すぐ縁取りを付けると止まる（NullReference）。
    //   その時は表示された時に付ける（TextOutline）
    public static void Outline(TextMeshProUGUI t, float width, Color color)
    {
        TextOutline.Set(t, width, color);
    }

    // 左上から置く（拡大は左下を中心に）
    public static void Place(RectTransform rt, float x, float y, float w, float h)
    {
        UITheme.PlaceTopLeft(rt, x, y, w, h);
        rt.pivot = new Vector2(0f, 1f);
    }

    // 左下から置く
    public static void PlaceBottom(RectTransform rt, float x, float y, float w, float h)
    {
        rt.anchorMin = rt.anchorMax = new Vector2(0f, 0f);
        rt.pivot = new Vector2(0f, 0f);
        rt.anchoredPosition = new Vector2(x, y);
        rt.sizeDelta = new Vector2(w, h);
    }

    // 左右いっぱい（右は斜めの辺の分を空ける）で、上から y の位置
    public static void PlaceRow(RectTransform rt, float y, float h, float left = 28f)
    {
        rt.anchorMin = new Vector2(0f, 1f);
        rt.anchorMax = new Vector2(1f, 1f);
        rt.pivot = new Vector2(0f, 1f);
        rt.offsetMin = new Vector2(left, -y - h);
        rt.offsetMax = new Vector2(-RightPad, -y);
    }

    // 脅威の色（敵の板の線・右の斜めの帯）
    public static Color ThreatColor(EnemyClass c)
    {
        switch (c)
        {
            case EnemyClass.SSS: return new Color(0.95f, 0.72f, 0.2f);   // ★ 2026-12-25 12 章のラスボス：金
            case EnemyClass.S: return new Color(0.62f, 0.2f, 0.85f);
            case EnemyClass.A: return new Color(0.82f, 0.16f, 0.24f);
            case EnemyClass.B: return new Color(0.9f, 0.5f, 0.14f);
            case EnemyClass.C: return new Color(0.36f, 0.52f, 0.72f);
            default: return new Color(0.45f, 0.45f, 0.5f);
        }
    }
}

// 右の辺が斜めに切れた板と、上の辺の色の線・斜めの辺の細い線
public class SlantGraphic : MaskableGraphic
{
    public float slant = 48f;
    public Color accent = Color.white;
    const float TopLine = 6f, EdgeLine = 3f;

    protected override void OnPopulateMesh(VertexHelper vh)
    {
        vh.Clear();
        Rect r = GetPixelAdjustedRect();
        float x0 = r.xMin, x1 = r.xMax, y0 = r.yMin, y1 = r.yMax;
        // 上は右端まで、下は斜めの分だけ短い
        Quad(vh, new Vector2(x0, y0), new Vector2(x0, y1), new Vector2(x1, y1), new Vector2(x1 - slant, y0), color);
        Quad(vh, new Vector2(x0, y1 - TopLine), new Vector2(x0, y1), new Vector2(x1, y1),
            new Vector2(x1 - slant * TopLine / Mathf.Max(r.height, 1f), y1 - TopLine), accent);
        Color edge = new Color(accent.r, accent.g, accent.b, accent.a * 0.6f);
        Quad(vh, new Vector2(x1 - slant - EdgeLine, y0), new Vector2(x1 - EdgeLine, y1), new Vector2(x1, y1),
            new Vector2(x1 - slant, y0), edge);
    }

    static void Quad(VertexHelper vh, Vector2 a, Vector2 b, Vector2 c, Vector2 d, Color col)
    {
        int i = vh.currentVertCount;
        UIVertex v = UIVertex.simpleVert;
        v.color = col;
        v.position = a; vh.AddVert(v);
        v.position = b; vh.AddVert(v);
        v.position = c; vh.AddVert(v);
        v.position = d; vh.AddVert(v);
        vh.AddTriangle(i, i + 1, i + 2);
        vh.AddTriangle(i, i + 2, i + 3);
    }
}
