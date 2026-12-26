using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
// ★ 戦闘の詳細の土台（2026-12-25。開発者「仕切られた表示が出てくるのではなく、画面を邪魔せず、キャラクターとその情報が自然と表示される」）
//   枠も板も無い。画面の横の端から暗さが溶けるように広がり、その上に大きな姿・線・文字を直接のせる。
//   反対の端は戦闘がそのまま見える。右の端に出す時は、姿と線（PutEdge）は左右を入れ替え、文字（Put）は並びを変えずに右へ寄せる
//   使う側：SkillDetailCard（スキル）。敵の詳細（EnemyTapDetail）は画面いっぱいで、暗さの描き方（Dither）だけ同じ
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
public class BattleAside : MonoBehaviour
{
    public const float Width = 720f;
    const float OpenTime = 0.26f, CloseTime = 0.14f;

    public RectTransform Root { get; private set; }
    public RectTransform Figure { get; private set; }   // 大きな姿（影の上、文字の下）
    public RectTransform Info { get; private set; }     // 線・文字
    public bool Right { get; private set; }

    CanvasGroup group;
    Image shade, veil;
    float changed = -10f, veilTop, veilHeight, height;
    bool closing;

    // 文字の並びの右の端（左に出ている時の x）。右に出る時は、ここが画面の端の手前に来る
    public float TextRight = 600f;
    const float Margin = 40f;
    struct Item { public RectTransform rt; public float x, y, w, h; public bool edge; }
    readonly List<Item> items = new List<Item>();

    public static BattleAside Create(Transform parent, string name)
    {
        RectTransform rt = UITheme.NewRect(name, parent);
        BattleAside a = rt.gameObject.AddComponent<BattleAside>();
        a.Root = rt;
        a.group = rt.gameObject.AddComponent<CanvasGroup>();
        BattleHudFade.Keep(a.group);
        a.shade = BattleSkin.Picture(rt, null, "Shade");
        a.Figure = Layer(rt, "Figure");
        a.veil = BattleSkin.Picture(rt, null, "Veil");   // 姿の下の方を暗さに溶かす（上に文字がのる）
        a.Info = Layer(rt, "Info");
        rt.gameObject.SetActive(false);
        return a;
    }

    static RectTransform Layer(RectTransform parent, string name)
    {
        RectTransform r = UITheme.NewRect(name, parent);
        UITheme.Stretch(r);
        return r;
    }

    // ─── 置く（x・y は、左に出ている時の左上から）───
    public void Put(RectTransform rt, float x, float y, float w, float h) => Put(rt, x, y, w, h, false);
    public void PutEdge(RectTransform rt, float x, float y, float w, float h) => Put(rt, x, y, w, h, true);
    void Put(RectTransform rt, float x, float y, float w, float h, bool edge)
    {
        Item it = new Item { rt = rt, x = x, y = y, w = w, h = h, edge = edge };
        int i = items.FindIndex(e => e.rt == rt);
        if (i >= 0) items[i] = it; else items.Add(it);
        Place(it);
    }
    public void Forget(RectTransform rt) => items.RemoveAll(e => e.rt == rt);   // ほかの部品の中に入れた物
    void Place(in Item it)
    {
        float x = !Right ? it.x : it.edge ? Width - it.x - it.w : it.x + Width - Margin - TextRight;
        BattleSkin.TopLeft(it.rt, x, it.y, it.w, it.h);
    }

    public TextMeshProUGUI Label(float size, float x, float y, float w, float h, bool heavy = false, bool wrap = false)
    {
        TextMeshProUGUI t = UITheme.NewTextExact(Info, "", size, BattleSkin.Text, wrap ? TextAlignmentOptions.TopLeft : TextAlignmentOptions.Left, "Text");
        t.richText = true; t.raycastTarget = false;
        t.textWrappingMode = wrap ? TextWrappingModes.Normal : TextWrappingModes.NoWrap;
        t.enableAutoSizing = true; t.fontSizeMin = size * 0.6f; t.fontSizeMax = size;
        if (heavy) GameFonts.UseHeavy(t);
        TextOutline.Set(t, 0.24f, BattleSkin.Ink);
        Put(t.rectTransform, x, y, w, h);
        return t;
    }

    // ─── 開く・閉じる ───
    // hold：端からここまで（幅の割合）は暗いまま、そこから先が溶ける。bottom：下の端の高さ（親の下から）。veilFrom：この高さから下は、姿を暗さに溶かす
    public void Open(bool right, float bottom, float tall, float veilFrom, float hold)
    {
        bool same = gameObject.activeSelf && !closing && Right == right;
        Right = right; height = tall; veilTop = veilFrom; veilHeight = Mathf.Min(tall - veilFrom, 360f);
        Root.anchorMin = Root.anchorMax = Root.pivot = new Vector2(right ? 1f : 0f, 0f);
        Root.sizeDelta = new Vector2(Width, tall);
        Root.anchoredPosition = new Vector2(0f, bottom);
        const float Over = 80f;   // 暗さは、中身より上下に少し広い
        shade.sprite = Shade(tall + Over * 2f, 0.26f, 0.05f, hold);
        BattleSkin.TopLeft(shade.rectTransform, 0f, -Over, Width, tall + Over * 2f);
        veil.sprite = Shade(veilHeight, 0.5f, 0.35f, hold);
        BattleSkin.TopLeft(veil.rectTransform, 0f, veilTop, Width, veilHeight);
        foreach (Image i in new[] { shade, veil })
        {
            i.rectTransform.pivot = new Vector2(0.5f, 1f);
            i.rectTransform.anchoredPosition += new Vector2(Width * 0.5f, 0f);
            i.rectTransform.localScale = new Vector3(right ? -1f : 1f, 1f, 1f);
        }
        items.RemoveAll(e => e.rt == null);
        foreach (Item it in items) Place(it);
        closing = false;
        gameObject.SetActive(true);
        SkillHandLayout.PutBehind(Root);
        BattleHudFade.Set(this, true);
        if (!same) changed = Time.unscaledTime;
        Animate();
    }

    public void Close()
    {
        if (closing || !gameObject.activeSelf) return;
        closing = true; changed = Time.unscaledTime;
        BattleHudFade.Set(this, false);
    }

    void Update() => Animate();

    // 端から静かに流れ込む。姿は文字より大きく動く（奥行き）
    void Animate()
    {
        float t = Time.unscaledTime - changed, away = Right ? 1f : -1f;
        if (closing)
        {
            float c = Mathf.Clamp01(t / CloseTime);
            group.alpha = 1f - c;
            if (c >= 1f) { closing = false; gameObject.SetActive(false); }
            return;
        }
        float k = Mathf.Clamp01(t / OpenTime), late = Mathf.Clamp01((t - 0.05f) / OpenTime);
        k = 1f - (1f - k) * (1f - k) * (1f - k); late = 1f - (1f - late) * (1f - late) * (1f - late);
        group.alpha = k;
        Figure.anchoredPosition = new Vector2(Mathf.Round(away * 160f * (1f - k)), 0f);
        Info.anchoredPosition = new Vector2(Mathf.Round(away * 60f * (1f - late)), 0f);
    }

    // 画面の点を、親の下からの高さに直す
    public static float HeightOf(RectTransform parent, float screenY)
    {
        Canvas c = parent.GetComponentInParent<Canvas>();
        Camera cam = c != null && c.rootCanvas.renderMode != RenderMode.ScreenSpaceOverlay ? c.rootCanvas.worldCamera : null;
        return RectTransformUtility.ScreenPointToLocalPointInRectangle(parent, new Vector2(0f, screenY), cam, out Vector2 p) ? p.y - parent.rect.yMin : 420f;
    }

    // ─── 溶ける暗さ：端が濃く、反対の端・上・下で消える。段は背景と同じ粗さの点で混ぜる ───
    static readonly Dictionary<(int, int, int), Sprite> shades = new Dictionary<(int, int, int), Sprite>();
    static readonly int[] Bayer = { 0, 8, 2, 10, 12, 4, 14, 6, 3, 11, 1, 9, 15, 7, 13, 5 };
    static Sprite Shade(float tall, float top, float bottom, float hold)
    {
        int w = Mathf.RoundToInt(Width / BattleSkin.Dot), h = Mathf.CeilToInt(tall / BattleSkin.Dot / 8f) * 8;   // 近い高さは使い回す
        (int, int, int) key = (h, Mathf.RoundToInt(top * 100f), Mathf.RoundToInt(hold * 100f));
        if (shades.TryGetValue(key, out Sprite s) && s != null) return s;
        return shades[key] = Dither(w, h, (u, v) => 0.9f * Smooth(v / bottom) * Smooth((1f - v) / top) * (1f - Smooth((u - hold) / (1f - hold))));
    }

    public static float Smooth(float t) => Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t));

    // 濃さの決まり（u＝左から、v＝下から。0〜1）を、段と点の混ぜた暗さの絵にする
    public static Sprite Dither(int w, int h, System.Func<float, float, float> depth, bool white = false)
    {
        const float Steps = 12f;
        Color32[] px = new Color32[w * h];
        for (int y = 0; y < h; y++)
        {
            for (int x = 0; x < w; x++)
            {
                float a = Mathf.Floor(Mathf.Clamp01(depth((x + 0.5f) / w, (y + 0.5f) / h)) * Steps + (Bayer[(y & 3) * 4 + (x & 3)] + 0.5f) / 16f) / Steps;
                px[y * w + x] = new Color32((byte)(white ? 255 : 7), (byte)(white ? 255 : 14), (byte)(white ? 255 : 17), (byte)(Mathf.Clamp01(a) * 255f));
            }
        }
        Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { name = "AsideShade", filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.DontSave };
        tex.SetPixels32(px); tex.Apply();
        Sprite s = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 100f);
        s.hideFlags = HideFlags.DontSave;
        return s;
    }
}
