using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
// ★ 図鑑の敵のページのいちばん上（2026-12-27）。戦闘中の敵の詳細（EnemyTapDetail）と同じ見せ方
//   手前＝今の戦いの姿（コードで描く・動く）。ボスは奥に本当の姿の 1 枚（9 章までは黒塗り）。右下に脅威と名前
//   一覧と面の情報の小さな絵は Icon（戦いの姿の上半分。前の人型の絵は出さない）
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
public class EnemyBookHero : MonoBehaviour
{
    public const float High = 700f;

    CodeFigurePortrait portrait;
    BossPortrait art;

    static readonly Dictionary<string, Sprite> icons = new Dictionary<string, Sprite>();

    // 図鑑の 1 件の中で、コードで描ける名前（無ければ null ＝ 前の絵のまま）
    public static string DrawnId(EncyclopediaDatabase.EnemyEntry e)
    {
        if (e == null) return null;
        if (e.prefab != null)
        {
            string own = EncyclopediaDatabase.GetEnemyId(e.prefab);
            if (CodeFigureView.InBook(own)) return own;
        }
        foreach (string id in e.memberIds) if (CodeFigureView.InBook(id)) return id;
        return null;
    }

    // 名前に脅威が入っている時は、札と二重にしない（EnemyTapDetail と同じ）
    public static string Name(EncyclopediaDatabase.EnemyEntry e)
    {
        string n = e.displayName;
        if (e.profile != null) n = n.Replace($"脅威{e.profile.enemyClass}", "").Trim();
        return string.IsNullOrEmpty(n) ? e.displayName : n;   // D は「脅威D」だけなので、そのまま
    }

    // 小さな絵に掛ける紫の濃淡。今の戦いの姿には掛けない（負＝掛けない）
    public static float Tone(EncyclopediaDatabase.EnemyEntry e)
        => DrawnId(e) != null || e.profile == null ? -1f : StoryText.GetMonsterTone(e.profile, EncyclopediaDatabase.GetKills(e));

    // すぐ出せるか（前の絵のままの敵と、もう描いた敵）
    public static bool IconReady(EncyclopediaDatabase.EnemyEntry e)
    {
        string id = DrawnId(e);
        return id == null || icons.TryGetValue(id, out Sprite s) && s != null;
    }

    public static Sprite Icon(EncyclopediaDatabase.EnemyEntry e)
    {
        string id = DrawnId(e);
        if (id == null) return e != null ? e.icon : null;
        if (icons.TryGetValue(id, out Sprite s) && s != null) return s;
        CodeFigurePortrait p = CodeFigureView.BookPortrait(id);
        RectInt b = p.Body;
        // 小さい敵（うさぎ・鴉など）は窓を狭めて大きく見せる
        int IconW = 84, IconH = 78;
        if (b.width <= 42 && b.height <= 39) { IconW = 42; IconH = 39; }
        else if (b.width <= 56 && b.height <= 52) { IconW = 56; IconH = 52; }
        Texture2D from = p.Sprite.texture, to = new Texture2D(IconW, IconH, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.DontSave };
        // 上（頭）をそろえる。背の低い敵は、足元をそろえて真ん中に
        int x0 = b.x + b.width / 2 - IconW / 2, y0 = b.height > IconH ? b.yMax - IconH : b.y - (IconH - b.height) / 2;
        Color32[] src = from.GetPixels32(), dst = new Color32[IconW * IconH];
        for (int y = 0; y < IconH; y++)
            for (int x = 0; x < IconW; x++)
            {
                int sx = x0 + x, sy = y0 + y;
                if (sx >= 0 && sy >= 0 && sx < from.width && sy < from.height) dst[y * IconW + x] = src[sy * from.width + sx];
            }
        to.SetPixels32(dst); to.Apply(false, false);
        p.Dispose();
        s = Sprite.Create(to, new Rect(0, 0, IconW, IconH), new Vector2(0.5f, 0.5f), 1f, 0, SpriteMeshType.FullRect);
        s.hideFlags = HideFlags.DontSave;
        icons[id] = s;
        return s;
    }

    public static bool TryCreate(RectTransform parent, EncyclopediaDatabase.EnemyEntry e)
    {
        string id = DrawnId(e);
        if (id == null) return false;
        RectTransform root = UITheme.NewRect("Hero", parent);
        LayoutElement size = root.gameObject.AddComponent<LayoutElement>();
        size.minHeight = size.preferredHeight = High;
        root.gameObject.AddComponent<RectMask2D>();
        root.gameObject.AddComponent<EnemyBookHero>().Build(root, e, id);
        return true;
    }

    void Build(RectTransform root, EncyclopediaDatabase.EnemyEntry e, string id)
    {
        Image back = BattleSkin.Picture(root, BattleSkin.White, "Back");
        back.color = BattleSkin.Ink;
        UITheme.Stretch(back.rectTransform);

        // 奥：本当の姿。上半分だけを見せる
        Texture2D picture = BossPortrait.Find(id);
        if (picture != null)
        {
            art = BossPortrait.Create(root);
            float h = 1120f;
            art.Show(id, picture, new Vector2(picture.width, picture.height) * (h / picture.height), StoryProgress.Perception);
            Put(art.Rect, 0.6f, High - h - 12f);
            // 手前の姿の後ろは暗く沈める
            Image glow = BattleSkin.Picture(root, BattleAside.Dither(200, 200, (u, v) => 0.9f * (1f - BattleAside.Smooth(Mathf.Sqrt((u - 0.5f) * (u - 0.5f) + (v - 0.42f) * (v - 0.42f)) * 2.2f))), "Glow");
            glow.rectTransform.sizeDelta = new Vector2(640f, 640f);
            Put(glow.rectTransform, 0.21f, -40f);
        }
        Image veil = BattleSkin.Picture(root, BattleAside.Dither(244, 80, (u, v) => 0.95f * (1f - BattleAside.Smooth(v))), "Veil");
        veil.rectTransform.anchorMin = Vector2.zero; veil.rectTransform.anchorMax = new Vector2(1f, 0f);
        veil.rectTransform.pivot = new Vector2(0.5f, 0f); veil.rectTransform.sizeDelta = new Vector2(0f, 320f);

        // 手前：戦いの姿。1 ドットを整数の大きさに
        portrait = CodeFigureView.BookPortrait(id);
        RectInt b = portrait.Body;
        float dot = Mathf.Clamp(Mathf.Floor(Mathf.Min((picture != null ? 470f : 600f) / b.height, (picture != null ? 430f : 560f) / b.width)), 2f, 8f);
        Image figure = BattleSkin.Picture(root, portrait.Sprite, "Figure");
        RectTransform r = figure.rectTransform;
        r.anchorMin = r.anchorMax = new Vector2(picture != null ? 0.22f : 0.34f, 0f);
        r.pivot = new Vector2(CodeFigure.CenterX / (float)CodeFigure.W, (CodeFigure.H - CodeFigure.GroundY) / (float)CodeFigure.H);
        r.sizeDelta = new Vector2(CodeFigure.W, CodeFigure.H) * dot;
        r.localScale = new Vector3(-1f, 1f, 1f);   // 絵は左向き。名前の方を向かせる
        r.anchoredPosition = new Vector2((b.x + b.width * 0.5f - CodeFigure.CenterX) * dot, 34f + Mathf.Max(0, CodeFigure.H - CodeFigure.GroundY - b.y) * dot);

        // 右下：脅威と名前。足元の線は脅威の色
        EnemyProfile p = e.profile;
        Color accent = FocusPanel.ThreatColor(p != null ? p.enemyClass : e.isBoss ? EnemyClass.A : EnemyClass.C);
        Image line = BattleSkin.Picture(root, BattleSkin.White, "Line");
        line.color = accent;
        line.rectTransform.anchorMin = Vector2.zero; line.rectTransform.anchorMax = new Vector2(1f, 0f);
        line.rectTransform.pivot = new Vector2(0.5f, 0f); line.rectTransform.sizeDelta = new Vector2(0f, 8f);
        Label(root, Name(e), 64f, BattleSkin.Text, 28f, 20f, 620f, 88f, true);
        if (p != null)
        {
            string c = p.enemyClass.ToString();
            TextMeshProUGUI big = Label(root, c, 84f, Color.Lerp(accent, Color.white, 0.22f), 28f, 104f, 300f, 96f, true);
            Label(root, "脅威", 32f, new Color32(198, 208, 200, 255), 28f + big.GetPreferredValues(c, 9999f, 9999f).x + 16f, 116f, 120f, 48f, false);
        }

        foreach (Graphic g in GetComponentsInChildren<Graphic>(true)) g.raycastTarget = false;
    }

    static void Put(RectTransform r, float x, float y)
    {
        r.anchorMin = r.anchorMax = new Vector2(x, 0f); r.pivot = new Vector2(0.5f, 0f);
        r.anchoredPosition = new Vector2(0f, y);
    }

    static TextMeshProUGUI Label(RectTransform root, string text, float size, Color color, float right, float y, float w, float h, bool strong)
    {
        TextMeshProUGUI t = UITheme.NewText(root, text, size, color, TextAlignmentOptions.Right, "Label");
        if (strong) t.fontStyle = FontStyles.Bold;
        t.enableAutoSizing = true; t.fontSizeMin = 24f; t.fontSizeMax = size;
        t.textWrappingMode = TextWrappingModes.NoWrap;
        TextOutline.Set(t, 0.24f, BattleSkin.Ink);
        RectTransform r = t.rectTransform;
        r.anchorMin = r.anchorMax = r.pivot = new Vector2(1f, 0f);
        r.anchoredPosition = new Vector2(-right, y); r.sizeDelta = new Vector2(w, h);
        return t;
    }

    void Update()
    {
        portrait?.Tick(Time.unscaledDeltaTime);
        if (art != null) art.Tick(Time.unscaledDeltaTime);
    }

    void OnDestroy() { portrait?.Dispose(); portrait = null; }
}
