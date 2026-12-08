using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections.Generic;

// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
// ★ 一覧の上に出す「並べ替え」「絞り込み」の帯
//
// 持ち物が増えると、入手した順にただ並ぶだけでは目当ての物を
// 探せない。レア度順・レベル順に変えたり、URだけ・装備中だけに
// 絞れるようにする。
//
// 並び順はリストの種類（武器・スキル・アクセサリ）ごとに
// 覚えておきたいわけではないので、画面ごとに1つ持たせる。
//
// スクロール領域の上に自分で場所を作り、
// スクロール側の上端をその分だけ下げる。
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
public class ItemSortBar : MonoBehaviour
{
    public enum SortMode
    {
        Acquired, // 入手順
        Rarity,   // レア度順（高い順）
        Level,    // レベル順（高い順）
        Kind,     // ★ 2026-10-29 種類順（武器：近接・遠距離・守り・属性、スキル：攻撃・回復・補助、アクセサリ：効き目の系統。同じ物はまとめる）
    }

    // ★ 2026-11-15 絞り込みを作り直した：押すたびに切り替わる札 2 つ（表示・種類）をやめ、
    //   「絞り込み」を押すと条件の札の並ぶ紙が開く。札は何個でも選べる。
    //   同じ行（距離・属性など）の中は「どれか」、違う行どうしは「全部」に合う物だけが並ぶ（例：血 かつ 近接 かつ 守り）。
    //   選んだ条件は帯に札で並び、押すと 1 つずつ外せる。絵は今ある物（UI/Build の chip_on・chip_off、UI/Kit のボタンと札）を使う
    struct Group
    {
        public string name; public string[] options;
        public Group(string name, params string[] options) { this.name = name; this.options = options; }
    }
    static readonly string[] RarityNames = { "C", "R", "SR", "SSR", "UR" };   // getRarity の番号（0〜4）の順
    const string TagEquipped = "装備中", TagFavorite = "お気に入り";

    const float BarHeight = 128f;
    const float RowTop = 12f, RowH = 100f;   // ★ 2026-12-08 1 段の札
    string[] sortNames; SortMode[] sortModes;
    const string PrefSort = "itemsort_mode", PrefReverse = "itemsort_reverse";
    const string SheetName = "ItemFilterSheet";

    SortMode sortMode = SortMode.Acquired;
    bool reverse;   // ★ 2026-10-29 逆の順にする
    System.Action onChanged;

    Button[] sortButtons = new Button[4];
    Button filterButton, reverseButton, clearButton;
    TextMeshProUGUI filterLabel, countLabel, emptyNote;
    RectTransform activeRow;
    RectTransform scrollArea;
    int lastCount;
    System.Type lastType;   // 今並べている物の型（絞り込みの行が変わる）
    readonly Dictionary<System.Type, HashSet<string>> picked = new Dictionary<System.Type, HashSet<string>>();

    // 開いている紙（条件の札の並び）。画面に 1 枚だけ。ほかの画面（装備のビルド・クイック装備）からも開く（2026-11-15）
    static GameObject sheet;
    static Button sheetApply;
    static readonly List<(Button button, string option)> sheetChips = new List<(Button, string)>();
    static HashSet<string> sheetSet;
    static System.Action sheetChanged;
    static System.Func<int> sheetCount;

    HashSet<string> Picked(System.Type t)
    {
        if (t == null) return null;
        if (!picked.TryGetValue(t, out HashSet<string> set)) picked[t] = set = new HashSet<string>();
        return set;
    }

    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    // 一覧の上に帯を作る
    //
    // listContent … カードを並べている場所（Scroll ViewのContent）
    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    public static ItemSortBar Attach(Transform listContent, System.Action onChanged)
    {
        if (listContent == null) return null;

        ScrollRect scroll = listContent.GetComponentInParent<ScrollRect>();
        if (scroll == null) return null;

        RectTransform scrollRect = (RectTransform)scroll.transform;
        Transform parent = scrollRect.parent;
        if (parent == null) return null;

        // すでに作ってあるなら作り直さない
        Transform existing = parent.Find("ItemSortBar");
        if (existing != null)
        {
            ItemSortBar found = existing.GetComponent<ItemSortBar>();
            if (found != null)
            {
                found.onChanged = onChanged;
                return found;
            }
        }

        Image bg = UITheme.NewPanel(parent, UITheme.Panel, "ItemSortBar");
        RectTransform bar = bg.rectTransform;

        // スクロール領域の上端に合わせて置く
        bar.anchorMin = new Vector2(scrollRect.anchorMin.x, scrollRect.anchorMax.y);
        bar.anchorMax = new Vector2(scrollRect.anchorMax.x, scrollRect.anchorMax.y);
        bar.pivot = new Vector2(0.5f, 1f);
        bar.offsetMin = new Vector2(scrollRect.offsetMin.x, 0f);
        bar.offsetMax = new Vector2(scrollRect.offsetMax.x, 0f);
        bar.anchoredPosition = new Vector2(
            bar.anchoredPosition.x, scrollRect.offsetMax.y);
        bar.sizeDelta = new Vector2(bar.sizeDelta.x, BarHeight);

        // 帯の分だけスクロール領域を下げる
        scrollRect.offsetMax = new Vector2(
            scrollRect.offsetMax.x, scrollRect.offsetMax.y - BarHeight - 8f);

        ItemSortBar sortBar = bg.gameObject.AddComponent<ItemSortBar>();
        sortBar.onChanged = onChanged;
        sortBar.scrollArea = scrollRect;
        sortBar.Build(bar);
        return sortBar;
    }

    // ★ 2026-11-01 見やすく作り直し（以前は栞の形の小さな札が左に寄っていて、文字が読めなかった）
    //   上の段：「並び」＋ 入手順・レア度・レベル・種類（つながった切り替え）＋ 向き（高い順・低い順など）
    //   下の段：表示（全部・装備中・レア度）と種類の絞り込み。帯の幅いっぱいに割り付ける
    void Build(RectTransform bar)
    {
        // 前に選んだ並べ方を覚えておく
        sortMode = (SortMode)Mathf.Clamp(PlayerPrefs.GetInt(PrefSort, 0), 0, 3);
        reverse = PlayerPrefs.GetInt(PrefReverse, 0) == 1;

        string[] names = { "入手順", "レア度", "レベル", "種類" };
        SortMode[] modes = { SortMode.Acquired, SortMode.Rarity, SortMode.Level, SortMode.Kind };

        // ★ 2026-12-08 2 段をやめて 1 段に（前は高さ 52 の札が 2 段で、指で押すには低すぎた）：
        //   絞り込み ｜ 選んだ条件の札 ｜ 並び（押すたびに 入手順 → レア度 → レベル → 種類）｜ 向き ｜ 件数。押せる所は帯の上下いっぱい（HitPad）
        Button cycle = NewButton(bar, names[0] + " ▼", 28f);
        Span((RectTransform)cycle.transform, 0.5f, 0.7f, RowTop, RowH, 4f);
        cycle.onClick.AddListener(() =>
        {
            int k = System.Array.IndexOf(modes, sortMode);
            SetSort(modes[(k + 1) % modes.Length]);
        });
        sortButtons = new[] { cycle };
        sortNames = names; sortModes = modes;

        reverseButton = NewButton(bar, "高い順", 26f);
        Span((RectTransform)reverseButton.transform, 0.7f, 0.84f, RowTop, RowH, 4f);
        reverseButton.onClick.AddListener(() =>
        {
            reverse = !reverse;
            PlayerPrefs.SetInt(PrefReverse, reverse ? 1 : 0);
            RefreshButtons();
            if (onChanged != null) onChanged();
        });

        // 下の段：「絞り込み」・選んだ条件の札（横に流れる）・「全部消す」・件数
        filterButton = KitButton(bar, "絞り込み", UITheme.PanelRaised, 28f);
        Span((RectTransform)filterButton.transform, 0f, 0.2f, RowTop, RowH, 4f);
        filterLabel = filterButton.GetComponentInChildren<TextMeshProUGUI>(true);
        filterButton.onClick.AddListener(OpenSheet);

        RectTransform view = UITheme.NewRect("Active", bar);
        Span(view, 0.2f, 0.5f, RowTop, RowH, 4f);
        Image hit = view.gameObject.AddComponent<Image>();
        hit.color = new Color(1f, 1f, 1f, 0f);
        hit.gameObject.AddComponent<PaperSkinned>();
        view.gameObject.AddComponent<RectMask2D>();
        activeRow = UITheme.NewRect("Row", view);
        activeRow.anchorMin = new Vector2(0f, 0f); activeRow.anchorMax = new Vector2(0f, 1f);
        activeRow.pivot = new Vector2(0f, 0.5f);
        activeRow.offsetMin = activeRow.offsetMax = Vector2.zero;
        HorizontalLayoutGroup h = activeRow.gameObject.AddComponent<HorizontalLayoutGroup>();
        h.spacing = 6f; h.childAlignment = TextAnchor.MiddleLeft;
        h.childControlWidth = true; h.childControlHeight = true;
        h.childForceExpandWidth = false; h.childForceExpandHeight = true;
        ContentSizeFitter fit = activeRow.gameObject.AddComponent<ContentSizeFitter>();
        fit.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
        ScrollRect sr = view.gameObject.AddComponent<ScrollRect>();
        sr.viewport = view; sr.content = activeRow;
        sr.horizontal = true; sr.vertical = false;
        sr.movementType = ScrollRect.MovementType.Clamped;

        // 「全部消す」は絞り込みの紙の中にある（帯からは外した。選んだ条件の札は押すと 1 つずつ外れる）

        countLabel = UITheme.NewText(bar, "", 24f, UITheme.Text, TextAlignmentOptions.Center, "Count");
        countLabel.fontStyle = FontStyles.Bold;
        countLabel.textWrappingMode = TextWrappingModes.NoWrap;
        countLabel.enableAutoSizing = true; countLabel.fontSizeMin = 14f; countLabel.fontSizeMax = UITheme.Readable(24f);
        Span((RectTransform)countLabel.transform, 0.84f, 1f, RowTop, RowH, 2f);
        foreach (Button b in new[] { filterButton, cycle, reverseButton })
            HitPad.Add((RectTransform)b.transform, 2f, BarHeight - RowTop - RowH, 2f, RowTop);

        // 条件に合う物が無い時の一言（一覧の場所に重ねる）
        if (scrollArea != null)
        {
            emptyNote = UITheme.NewText(scrollArea.parent, "条件に合う物が無い", 30f, UITheme.SubText, TextAlignmentOptions.Center, "ItemSortEmpty");
            RectTransform er = emptyNote.rectTransform;
            er.anchorMin = scrollArea.anchorMin; er.anchorMax = scrollArea.anchorMax; er.pivot = scrollArea.pivot;
            er.offsetMin = scrollArea.offsetMin; er.offsetMax = scrollArea.offsetMax;
            emptyNote.raycastTarget = false;
            emptyNote.gameObject.SetActive(false);
        }

        RefreshButtons();
    }

    // 帯の幅の割合（a〜b）で横に置く。pad は左右の隙間、12 は帯の両端の余白
    static void Span(RectTransform rt, float a, float b, float top, float height, float pad = 0f)
    {
        rt.anchorMin = new Vector2(a, 1f);
        rt.anchorMax = new Vector2(b, 1f);
        rt.pivot = new Vector2(0.5f, 1f);
        rt.offsetMin = new Vector2((a <= 0f ? 12f : 0f) + pad, -top - height);
        rt.offsetMax = new Vector2(-(b >= 1f ? 12f : 0f) - pad, -top);
    }

    // 並べ替えの札（選んでいる＝濃い木の札、ほか＝紙の札。UI/Build の chip_on・chip_off）
    static Button NewButton(Transform parent, string text, float fontSize)
    {
        RectTransform rt = UITheme.NewRect("Button", parent);
        Image bg = rt.gameObject.AddComponent<Image>();
        bg.gameObject.AddComponent<PaperSkinned>();   // 紙の塗り直しで形を変えられないように
        TextMeshProUGUI label = UITheme.NewText(rt, text, fontSize,
            UITheme.Text, TextAlignmentOptions.Center, "Label");
        label.textWrappingMode = TextWrappingModes.NoWrap;
        label.enableAutoSizing = true; label.fontSizeMin = 16f; label.fontSizeMax = fontSize;
        UITheme.Stretch(label.rectTransform, 10f, 0f, 10f, 0f);

        Button button = bg.gameObject.AddComponent<Button>();
        button.targetGraphic = bg;
        Style(button, false);
        return button;
    }

    // ふつうのボタン（UI/Kit の btn_normal・btn_primary）
    static Button KitButton(Transform parent, string text, Color color, float fontSize)
    {
        RectTransform rt = UITheme.NewRect("Button", parent);
        rt.gameObject.AddComponent<Image>();
        rt.gameObject.AddComponent<PaperSkinned>();
        Button b = rt.gameObject.AddComponent<Button>();
        TextMeshProUGUI t = UITheme.NewText(rt, text, fontSize, UITheme.Text, TextAlignmentOptions.Center, "Label");
        UITheme.StyleButton(b, color, color == UITheme.Accent ? Color.white : UITheme.Text, fontSize, text);
        t.textWrappingMode = TextWrappingModes.NoWrap;
        t.enableAutoSizing = true; t.fontSizeMin = 14f; t.fontSizeMax = fontSize;
        return b;
    }

    // 選んでいる札：濃い木に明るい文字。選んでいない札：紙に墨の文字
    static void Style(Button b, bool on)
    {
        if (b == null) return;
        Image img = b.targetGraphic as Image;
        if (img != null && !UIArt.Skin(img, on ? "Build/chip_on" : "Build/chip_off"))
        {
            // 絵が無い時だけ、紙の札に色を掛ける
            img.sprite = UITheme.SpriteFor(UITheme.PanelRaised); img.type = Image.Type.Sliced;
            img.color = on ? UITheme.Line : UITheme.PanelRaised;
        }
        ColorBlock c = b.colors;
        c.normalColor = c.selectedColor = Color.white;
        c.highlightedColor = new Color(0.92f, 0.95f, 1f);
        c.pressedColor = new Color(0.75f, 0.8f, 0.92f);
        c.disabledColor = Color.white;
        b.colors = c;
        TextMeshProUGUI t = b.GetComponentInChildren<TextMeshProUGUI>(true);
        if (t != null) { t.color = on ? UITheme.LightText : UITheme.Text; t.fontStyle = on ? FontStyles.Bold : FontStyles.Normal; }
    }

    void SetSort(SortMode mode)
    {
        sortMode = mode;
        PlayerPrefs.SetInt(PrefSort, (int)mode);
        RefreshButtons();
        if (onChanged != null) onChanged();
    }

    // ━━━ 絞り込み（2026-11-15）━━━
    void Toggle(string option)
    {
        HashSet<string> set = Picked(lastType);
        if (set == null) return;
        if (!set.Remove(option)) set.Add(option);
        Sound.Play(Sound.UiTap);
        Changed();
    }

    void ClearAll()
    {
        HashSet<string> set = Picked(lastType);
        if (set == null || set.Count == 0) return;
        set.Clear();
        Sound.Play(Sound.UiTap);
        Changed();
    }

    // 条件が変わった：一覧を並べ直してもらい（その中で件数が入る）、帯と紙の見た目を合わせる
    void Changed()
    {
        if (onChanged != null) onChanged();   // 並べ直しの中で RefreshButtons が呼ばれる
        else RefreshButtons();
        RefreshSheet();
    }

    void OpenSheet()
    {
        if (lastType == null) return;
        OpenSheet(transform, lastType, Picked(lastType), () => { if (onChanged != null) onChanged(); else RefreshButtons(); }, () => lastCount);
    }

    // ━━━ ほかの画面からも使う入口（2026-11-15。装備のビルド・クイック装備）━━━
    //   set：その画面が持つ「選んだ条件」。紙の札を押すと set を書き換えて changed を呼ぶ（一覧の並べ直しは呼んだ側）
    //   count：今の条件に合う数（「n件を見る」）
    public static void OpenSheet(Transform inCanvas, System.Type type, HashSet<string> set, System.Action changed, System.Func<int> count)
    {
        CloseSheet();
        Canvas canvas = inCanvas != null ? inCanvas.GetComponentInParent<Canvas>() : null;
        if (canvas == null || type == null || set == null) return;
        Sound.Play(Sound.UiTap);
        Transform root = canvas.rootCanvas.transform;
        sheetSet = set; sheetChanged = changed; sheetCount = count;

        Image dim = UITheme.NewPanel(root, new Color(0.02f, 0.03f, 0.07f, 0.65f), SheetName, true);
        dim.sprite = null; dim.type = Image.Type.Simple;
        dim.gameObject.AddComponent<PaperSkinned>();
        UITheme.Stretch(dim.rectTransform);
        Button dimBtn = dim.gameObject.AddComponent<Button>();
        dimBtn.transition = Selectable.Transition.None;
        dimBtn.onClick.AddListener(CloseSheet);
        sheet = dim.gameObject;

        Group[] groups = GroupsFor(type);
        const float rowH = 92f, headH = 96f, footH = 150f;
        float height = headH + rowH * groups.Length + footH;

        // 紙（UI/Kit の tile_parchment）を画面の下から出す
        Image paper = DetailKit.Tile(dim.rectTransform, DetailKit.TileStyle.Parchment, "Paper");
        paper.raycastTarget = true;
        paper.gameObject.AddComponent<PaperSkinned>();
        RectTransform pr = paper.rectTransform;
        pr.anchorMin = new Vector2(0f, 0f); pr.anchorMax = new Vector2(1f, 0f);
        pr.pivot = new Vector2(0.5f, 0f);
        pr.offsetMin = new Vector2(16f, 0f); pr.offsetMax = new Vector2(-16f, 0f);
        pr.anchoredPosition = new Vector2(0f, 24f);
        pr.sizeDelta = new Vector2(pr.sizeDelta.x, height);
        Button eat = paper.gameObject.AddComponent<Button>();   // 紙の中を押しても閉じない
        eat.transition = Selectable.Transition.None;

        TextMeshProUGUI title = UITheme.NewText(pr, $"絞り込み（{TypeName(type)}）", 36f, UITheme.Text, TextAlignmentOptions.Center, "Title");
        title.fontStyle = FontStyles.Bold;
        UITheme.PlaceTopStretch(title.rectTransform, 30f, 22f, 52f);
        TextMeshProUGUI how = UITheme.NewText(pr, "同じ行はどれか、違う行は全部に合う物が並ぶ", 20f, UITheme.SubText, TextAlignmentOptions.Center, "How");
        UITheme.PlaceTopStretch(how.rectTransform, 30f, 70f, 26f);

        sheetChips.Clear();
        for (int gi = 0; gi < groups.Length; gi++)
        {
            Group g = groups[gi];
            float top = headH + rowH * gi;
            TextMeshProUGUI gl = UITheme.NewText(pr, g.name, 26f, UITheme.SubText, TextAlignmentOptions.MidlineLeft, "Group_" + g.name);
            gl.fontStyle = FontStyles.Bold;
            RectTransform glr = gl.rectTransform;
            glr.anchorMin = glr.anchorMax = new Vector2(0f, 1f); glr.pivot = new Vector2(0f, 1f);
            glr.anchoredPosition = new Vector2(36f, -top); glr.sizeDelta = new Vector2(130f, rowH - 12f);

            RectTransform row = UITheme.NewRect("Chips_" + g.name, pr);
            row.anchorMin = new Vector2(0f, 1f); row.anchorMax = new Vector2(1f, 1f); row.pivot = new Vector2(0.5f, 1f);
            row.offsetMin = new Vector2(170f, 0f); row.offsetMax = new Vector2(-30f, 0f);
            row.anchoredPosition = new Vector2(row.anchoredPosition.x, -top);
            row.sizeDelta = new Vector2(row.sizeDelta.x, rowH - 12f);
            HorizontalLayoutGroup h = row.gameObject.AddComponent<HorizontalLayoutGroup>();
            h.spacing = 10f; h.childAlignment = TextAnchor.MiddleLeft;
            h.childControlWidth = true; h.childControlHeight = true;
            h.childForceExpandWidth = false; h.childForceExpandHeight = true;

            foreach (string option in g.options)
            {
                string opt = option;
                Button chip = Chip(row, opt, 28f, IconFor(opt));
                chip.onClick.AddListener(() => SheetToggle(opt));
                Style(chip, set.Contains(opt));
                sheetChips.Add((chip, opt));
            }
        }

        Button clear = KitButton(pr, "全部消す", UITheme.PanelRaised, 28f);
        PlaceFoot((RectTransform)clear.transform, 0.04f, 0.36f);
        clear.onClick.AddListener(SheetClear);
        sheetApply = KitButton(pr, "", UITheme.Accent, 30f);
        PlaceFoot((RectTransform)sheetApply.transform, 0.40f, 0.96f);
        sheetApply.onClick.AddListener(() => { Sound.Play(Sound.UiTap); CloseSheet(); });
        RefreshSheet();
    }

    static void PlaceFoot(RectTransform rt, float a, float b)
    {
        rt.anchorMin = new Vector2(a, 0f); rt.anchorMax = new Vector2(b, 0f);
        rt.pivot = new Vector2(0.5f, 0f);
        rt.offsetMin = rt.offsetMax = Vector2.zero;
        rt.anchoredPosition = new Vector2(0f, 34f);
        rt.sizeDelta = new Vector2(0f, 92f);
    }

    static void SheetToggle(string option)
    {
        if (sheetSet == null) return;
        if (!sheetSet.Remove(option)) sheetSet.Add(option);
        Sound.Play(Sound.UiTap);
        sheetChanged?.Invoke();
        RefreshSheet();
    }

    static void SheetClear()
    {
        if (sheetSet == null || sheetSet.Count == 0) return;
        sheetSet.Clear();
        Sound.Play(Sound.UiTap);
        sheetChanged?.Invoke();
        RefreshSheet();
    }

    public static void CloseSheet()
    {
        if (sheet != null) Destroy(sheet);
        sheet = null; sheetApply = null; sheetSet = null; sheetChanged = null; sheetCount = null;
        sheetChips.Clear();
    }

    void OnDisable() { CloseSheet(); }

    public static void RefreshSheet()
    {
        if (sheet == null) return;
        foreach ((Button button, string option) in sheetChips)
            if (button != null) Style(button, sheetSet != null && sheetSet.Contains(option));
        if (sheetApply != null)
        {
            int n = sheetCount != null ? sheetCount() : 0;
            TextMeshProUGUI t = sheetApply.GetComponentInChildren<TextMeshProUGUI>(true);
            if (t != null) t.text = n > 0 ? $"{n}件を見る" : "条件に合う物が無い";
        }
    }

    // 型（武器・スキル・アクセサリ）
    public static System.Type TypeOfTab(int tab) =>
        tab == 0 ? typeof(InventoryItem) : tab == 1 ? typeof(SkillInventoryItem) : typeof(AccessoryInventoryItem);

    // 選んだ条件を、紙に並ぶ順で返す（帯に札で並べる時）
    public static List<string> ActiveOptions(System.Type type, HashSet<string> set)
    {
        List<string> list = new List<string>();
        if (set == null || set.Count == 0) return list;
        foreach (Group g in GroupsFor(type))
            foreach (string option in g.options)
                if (set.Contains(option)) list.Add(option);
        return list;
    }

    // その物が、選んだ条件に合うか（同じ行はどれか、違う行は全部）
    static readonly List<string> passTags = new List<string>();
    public static bool Pass(object item, HashSet<string> set)
    {
        if (item == null) return false;
        if (set == null || set.Count == 0) return true;
        passTags.Clear();
        KindOf(item, passTags, out _, out _);
        int r = HomeKinds.RarityOf(item);
        if (r >= 0 && r < RarityNames.Length) passTags.Add(RarityNames[r]);
        if (HomeKinds.EquippedOf(item)) passTags.Add(TagEquipped);
        return Match(GroupsFor(item.GetType()), passTags, set);
    }

    static bool Match(Group[] groups, List<string> tags, HashSet<string> set)
    {
        foreach (Group g in groups)
        {
            bool any = false, hit = false;
            foreach (string option in g.options)
            {
                if (!set.Contains(option)) continue;
                any = true;
                if (tags.Contains(option)) { hit = true; break; }
            }
            if (any && !hit) return false;
        }
        return true;
    }

    // 条件の札（幅は文字に合わせる。印の絵がある物は左に付ける）
    static Button Chip(Transform parent, string text, float fontSize, Sprite icon = null)
    {
        Button b = NewButton(parent, text, fontSize);
        TextMeshProUGUI t = b.GetComponentInChildren<TextMeshProUGUI>(true);
        t.enableAutoSizing = false; t.fontSize = fontSize;
        float left = 18f;
        if (icon != null)
        {
            Image ic = UIArt.Icon(b.transform, icon);
            RectTransform ir = ic.rectTransform;
            ir.anchorMin = ir.anchorMax = new Vector2(0f, 0.5f); ir.pivot = new Vector2(0f, 0.5f);
            float size = fontSize * 1.5f;
            ir.anchoredPosition = new Vector2(12f, 0f); ir.sizeDelta = new Vector2(size, size);
            left = 12f + size + 6f;
        }
        UITheme.Stretch(t.rectTransform, left, 0f, 18f, 0f);
        LayoutElement le = b.gameObject.AddComponent<LayoutElement>();
        le.preferredWidth = le.minWidth = Mathf.Max(96f, t.GetPreferredValues(text).x + left + 18f);
        return b;
    }

    // 条件の印（UI/Types の今ある絵。無い物は文字だけ）
    static Sprite IconFor(string option)
    {
        switch (option)
        {
            case "近接": return UIArt.Get("Types/type_melee");
            case "遠距離": return UIArt.Get("Types/type_ranged");
            case "物理": return UIArt.Get("Types/type_physical");
            case "魔法": return UIArt.Get("Types/type_magic");
            case "血": return UIArt.Get("Types/type_blood");
            case "攻撃": return UIArt.Get("Types/type_attack");
            case "守り": return UIArt.Get("Types/type_defense");
            case "回復": return UIArt.Get("Types/stat_heal");
            case "選んで使う": return UIArt.Get("Types/type_manual");
            case "自動": return UIArt.Get("Types/type_auto");
            case TagFavorite: return UIArt.Get("Icons/icon_star_on");
            default: return null;
        }
    }

    static string TypeName(System.Type t) =>
        t == typeof(InventoryItem) ? "武器" : t == typeof(SkillInventoryItem) ? "スキル" : t == typeof(AccessoryInventoryItem) ? "アクセサリ" : "";

    void RefreshButtons()
    {
        SortMode[] modes = { SortMode.Acquired, SortMode.Rarity, SortMode.Level, SortMode.Kind };

        // ★ 2026-12-08 並びは 1 つの札（今の並べ方 ▼）
        if (sortButtons.Length > 0 && sortButtons[0] != null && sortNames != null)
        {
            int k = Mathf.Max(0, System.Array.IndexOf(sortModes, sortMode));
            Style(sortButtons[0], false);
            TextMeshProUGUI sl = sortButtons[0].GetComponentInChildren<TextMeshProUGUI>(true);
            if (sl != null) sl.text = sortNames[k] + " ▼";
        }

        // 逆順：今の向きを文字で見せる（入手順は「新しい順／古い順」、ほかは「高い順／低い順」）
        if (reverseButton != null)
        {
            TextMeshProUGUI rl = reverseButton.GetComponentInChildren<TextMeshProUGUI>(true);
            if (rl != null)
                rl.text = sortMode == SortMode.Acquired ? (reverse ? "新しい順" : "古い順")
                        : sortMode == SortMode.Kind ? (reverse ? "逆順" : "通常")
                        : (reverse ? "低い順" : "高い順");
            Style(reverseButton, reverse);
        }

        // 絞り込み：選んだ条件を札で並べる（押すと外れる）
        HashSet<string> set = Picked(lastType);
        int n = set != null ? set.Count : 0;
        if (filterLabel != null) filterLabel.text = n > 0 ? $"絞り込み {n}" : "絞り込み";
        if (clearButton != null) clearButton.gameObject.SetActive(n > 0);
        if (countLabel != null) countLabel.text = $"{TypeName(lastType)} {lastCount}件";
        if (emptyNote != null) emptyNote.gameObject.SetActive(n > 0 && lastCount == 0);
        if (activeRow != null)
        {
            for (int i = activeRow.childCount - 1; i >= 0; i--)
            {
                GameObject old = activeRow.GetChild(i).gameObject;
                old.SetActive(false);
                Destroy(old);
            }
            if (set != null && lastType != null)
                foreach (Group g in GroupsFor(lastType))
                    foreach (string option in g.options)
                    {
                        if (!set.Contains(option)) continue;
                        string opt = option;
                        Button chip = Chip(activeRow, opt + " ×", 22f);
                        Style(chip, true);
                        chip.onClick.AddListener(() => Toggle(opt));
                    }
        }
    }

    // ━━━ 種類（2026-10-29）━━━
    // 絞り込みの行（同じ型の中で、札の名前は重ならないようにする）
    static Group[] GroupsFor(System.Type t)
    {
        Group rarity = new Group("レア度", "UR", "SSR", "SR", "R", "C");
        Group state = new Group("状態", TagEquipped, TagFavorite);
        if (t == typeof(InventoryItem))
            return new[] { new Group("距離", "近接", "遠距離"), new Group("属性", "物理", "魔法", "血"), new Group("役割", "攻撃", "守り"), rarity, state };
        if (t == typeof(SkillInventoryItem))
            return new[] { new Group("役割", "攻撃", "回復", "補助"), new Group("使い方", "選んで使う", "自動", "常時"), rarity, state };
        if (t == typeof(AccessoryInventoryItem))
            return new[] { new Group("系統", "攻撃", "守り", "スキル", "その他"), rarity, state };
        return new[] { rarity, state };
    }

    // 種類の印（絞り込みで使う）と、種類順の並びの番号
    static void KindOf(object item, List<string> tags, out int order, out string name)
    {
        order = 0; name = "";
        if (item is InventoryItem w && w.weaponData != null)
        {
            WeaponData d = w.weaponData;
            bool melee = d.moveType == WeaponMoveType.Melee;
            bool guard = d.weaponType == WeaponType.Defense;
            bool magic = d.element == WeaponElement.Magic;
            tags.Add(melee ? "近接" : "遠距離"); tags.Add(guard ? "守り" : "攻撃");
            tags.Add(d.element == WeaponElement.Blood ? "血" : magic ? "魔法" : "物理");
            if (w.isFavorite) tags.Add(TagFavorite);
            order = (melee ? 0 : 1) * 4 + (guard ? 2 : 0) + (magic ? 1 : 0);
            name = d.weaponName;
        }
        else if (item is SkillInventoryItem sk && sk.skillData != null)
        {
            SkillData d = sk.skillData;
            SkillBase sb = d.skillPrefab != null ? d.skillPrefab.GetComponent<SkillBase>() : null;
            SkillLevelData lv = d.GetLevelData(1);
            BlessingSkill bless = sb as BlessingSkill;
            bool heal = (lv != null && lv.baseHeal > 0f) || (bless != null && (bless.instantHealRatio > 0f || bless.regen > 0f || bless.mpRestoreRatio > 0f))
                        || sb is LifeSeedSkill;
            bool attack = !heal && lv != null && (lv.baseDamage > 0f || lv.attackReferenceRate > 0f);
            string cat = heal ? "回復" : attack ? "攻撃" : "補助";
            string use = sb != null && sb.IsPassive ? "常時" : sb != null && sb.IsAuto ? "自動" : "選んで使う";
            tags.Add(cat); tags.Add(use);
            if (sk.isFavorite) tags.Add(TagFavorite);
            order = (attack ? 0 : heal ? 1 : 2) * 3 + (use == "選んで使う" ? 0 : use == "自動" ? 1 : 2);
            name = d.skillName;
        }
        else if (item is AccessoryInventoryItem a && a.accessoryData != null)
        {
            AccessoryLevelData lv = a.accessoryData.GetLevelData(1);
            AccessoryEffectType? first = lv != null && lv.unlockedEffects != null && lv.unlockedEffects.Count > 0 && lv.unlockedEffects[0] != null
                ? lv.unlockedEffects[0].effectType : (AccessoryEffectType?)null;
            string cat = first == null ? "その他" : AccessoryGroup(first.Value);
            tags.Add(cat);
            if (a.isFavorite) tags.Add(TagFavorite);
            order = System.Array.IndexOf(new[] { "攻撃", "守り", "スキル", "その他" }, cat) * 100 + (first != null ? (int)first.Value : 0);
            name = a.accessoryData.accessoryName;
        }
    }

    static string AccessoryGroup(AccessoryEffectType t)
    {
        switch (t)
        {
            case AccessoryEffectType.AttackUp: case AccessoryEffectType.AttackSpeedUp: case AccessoryEffectType.RangedAttackSpeedUp:
            case AccessoryEffectType.CriticalRateUp: case AccessoryEffectType.CriticalDamageUp: case AccessoryEffectType.WeaponSlowChance:
            case AccessoryEffectType.WeaponDefDownChance: case AccessoryEffectType.LifestealRate: case AccessoryEffectType.ExplosionOnHit:
            case AccessoryEffectType.FlameTrail:
                return "攻撃";
            case AccessoryEffectType.DefenseUp: case AccessoryEffectType.HPUp: case AccessoryEffectType.DamageNullifyChance:
            case AccessoryEffectType.HPRegenPerWave: case AccessoryEffectType.HealBoost:
                return "守り";
            case AccessoryEffectType.MaxMPUp: case AccessoryEffectType.MPRecoveryUp: case AccessoryEffectType.CooldownDown:
            case AccessoryEffectType.MPCostDown:
                return "スキル";
            default: return "その他";
        }
    }

    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    // 一覧に並べ替えと絞り込みをかける
    //
    // 武器・スキル・アクセサリで型が違うので、
    // 「レア度の取り出し方」などを渡してもらう形にする
    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    public List<T> Apply<T>(
        List<T> source,
        System.Func<T, int> getRarity,
        System.Func<T, int> getLevel,
        System.Func<T, bool> isEquipped,
        System.Func<T, bool> pinFirst = null)   // ★ 上に並べる物（省略すると今装備している物）
    {
        List<T> result = new List<T>();
        if (source == null) return result;

        lastType = typeof(T);
        Group[] groups = GroupsFor(lastType);
        HashSet<string> set = Picked(lastType);
        Dictionary<T, (int order, string name)> kinds = new Dictionary<T, (int, string)>();
        List<string> tags = new List<string>();

        foreach (T item in source)
        {
            if (item == null) continue;
            tags.Clear();
            KindOf(item, tags, out int order, out string name);
            if (set.Count > 0)
            {
                int r = getRarity(item);
                if (r >= 0 && r < RarityNames.Length) tags.Add(RarityNames[r]);
                if (isEquipped(item)) tags.Add(TagEquipped);
                // 行ごとに：その行で選んだ札が1つでもあれば、どれかに合っていること
                if (!Match(groups, tags, set)) continue;
            }
            kinds[item] = (order, name);
            result.Add(item);
        }

        // 入手順はそのまま。それ以外は高い方を上にする（同じ値の中は、同じ物どうしをまとめる）
        System.Comparison<T> byName = (a, b) => string.CompareOrdinal(kinds[a].name, kinds[b].name);
        if (sortMode == SortMode.Rarity)
            result.Sort((a, b) =>
            {
                int diff = getRarity(b).CompareTo(getRarity(a));
                if (diff == 0) diff = byName(a, b);
                return diff != 0 ? diff : getLevel(b).CompareTo(getLevel(a));
            });
        else if (sortMode == SortMode.Level)
            result.Sort((a, b) =>
            {
                int diff = getLevel(b).CompareTo(getLevel(a));
                if (diff == 0) diff = getRarity(b).CompareTo(getRarity(a));
                return diff != 0 ? diff : byName(a, b);
            });
        else if (sortMode == SortMode.Kind)
            result.Sort((a, b) =>
            {
                int diff = kinds[a].order.CompareTo(kinds[b].order);
                if (diff == 0) diff = getRarity(b).CompareTo(getRarity(a));
                if (diff == 0) diff = byName(a, b);
                return diff != 0 ? diff : getLevel(b).CompareTo(getLevel(a));
            });
        if (reverse) result.Reverse();   // ★ 2026-10-29 逆順

        // ★ 2026-10-28：装備しているものを一番上に（それぞれの中の順番はそのまま）
        //   装備の画面では「タブを開いた時に装備していた物」を渡す（装備を変えても並びが動かない）
        System.Func<T, bool> pin = pinFirst ?? isEquipped;
        List<T> equipped = result.FindAll(i => pin(i));
        if (equipped.Count > 0 && equipped.Count < result.Count)
        {
            result.RemoveAll(i => pin(i));
            result.InsertRange(0, equipped);
        }

        lastCount = result.Count;
        RefreshButtons();
        return result;
    }
}
