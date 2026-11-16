using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System;
using System.Collections.Generic;

// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
// ★ 図鑑画面（ホームの図鑑タブ）
//
// 画面はすべてコードで組み立てる（EncyclopediaPanelに付けるだけで動く）。
//
// 【一覧画面】
//   上部タブ：敵 / 武器 / スキル
//   名前検索・絞り込み・並び替え
//   未発見の項目は「？？？」、新しいストーリーが読める敵には赤い点
// 【詳細画面】
//   関連する敵・武器・スキル・ステージへのリンク（押すとそのページへ）
//   ステージを押すとステージ選択画面へ移動
//   「戻る」で直前のページへ
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
public class EncyclopediaUI : MonoBehaviour
{
    [Header("=== 見た目 ===")]
    [Tooltip("図鑑で使うフォント（日本語が表示できるもの）")]
    public TMP_FontAsset font;

    public Color backgroundColor = new Color(1f, 0.96f, 0.85f);
    public Color headerColor = new Color(0.42f, 0.2f, 0.06f);
    public Color textColor = new Color(0.25f, 0.14f, 0.06f);
    public Color subTextColor = new Color(0.5f, 0.4f, 0.3f);
    public Color cellColor = Color.white;
    public Color unknownColor = new Color(0.82f, 0.78f, 0.7f);
    public Color newBadgeColor = new Color(0.9f, 0.2f, 0.15f);

    enum Tab { Enemy, Weapon, Skill }

    static readonly string[] RarityLabels = { "C", "R", "SR", "SSR", "UR" };
    static readonly Color[] RarityTextColors =
    {
        new Color(0.45f, 0.45f, 0.45f),
        new Color(0.2f, 0.6f, 0.25f),
        new Color(0.2f, 0.4f, 0.85f),
        new Color(0.55f, 0.2f, 0.8f),
        new Color(0.85f, 0.6f, 0.05f),
    };

    // ─── 一覧の状態 ───
    Tab currentTab = Tab.Enemy;
    string searchText = "";

    bool enemyKnownOnly = false;
    bool enemyBossOnly = false;
    bool enemyUnreadOnly = false;
    int enemySort = 0;          // 0:図鑑順 1:名前順 2:撃破数順

    bool itemKnownOnly = false;
    int weaponElementFilter = -1; // -1:すべて
    int itemRarityFilter = -1;    // -1:すべて
    int itemSort = 0;           // 0:図鑑順 1:名前順 2:レア度順

    // ─── UIの参照 ───
    bool built = false;
    Button[] tabButtons;
    GameObject listView;
    GameObject detailView;
    TMP_InputField searchField;
    RectTransform chipRow;
    RectTransform listContent;
    ScrollRect listScroll;
    TextMeshProUGUI countText;
    TextMeshProUGUI emptyText;
    RectTransform detailContent;
    ScrollRect detailScroll;
    TextMeshProUGUI detailTitle;

    // ─── ページ履歴（「戻る」用） ───
    readonly Stack<Action> history = new Stack<Action>();
    Action currentPage;

    void OnEnable()
    {
        // 図鑑タブが開かれるたびに最新の状態で表示する
        EncyclopediaDatabase.Build();
        if (!built) BuildUI();
        ShowList();
    }

    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    // 画面の組み立て
    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    void BuildUI()
    {
        built = true;
        RectTransform root = (RectTransform)transform;

        Image panelImage = GetComponent<Image>();
        if (panelImage != null)
        {
            panelImage.sprite = null;
            panelImage.color = backgroundColor;
        }

        // Inspectorで指定されていなければ、日本語フォントを読み込む
        if (font == null) font = GameFonts.Japanese;

        if (UIArt.Get("Codex/book_page") != null && panelImage != null)
            panelImage.color = new Color(1f, 1f, 1f, 0f);   // 背景（書斎）を見せる。紙は本のページ
        // ★ 2026-10-23：書見台の上の魔物図鑑（UI/Codex）。革の本のページの上に一覧・詳細を書き、
        //   タブは本の上から垂れるしおりのリボン（敵＝赤・武器＝緑・スキル＝青）
        book = UIArt.Get("Codex/book_page") != null;
        if (book)
        {
            Image page = UIArt.Icon(root, UIArt.Get("Codex/book_page"), "Book");
            page.type = Image.Type.Sliced; page.pixelsPerUnitMultiplier = 0.3f; page.preserveAspect = false;
            Stretch(page.rectTransform, 10f, 10f, 10f, BookTop);
        }

        // ─── 上部タブ ───
        RectTransform tabBar = CreateRect("TabBar", root);
        SetTopBand(tabBar, book ? 6f : 20f, book ? 240f : 100f, 20f);
        HorizontalLayoutGroup tabLayout = tabBar.gameObject.AddComponent<HorizontalLayoutGroup>();
        tabLayout.spacing = book ? 44f : 12f;
        tabLayout.childControlWidth = tabLayout.childControlHeight = !book;
        tabLayout.childForceExpandWidth = tabLayout.childForceExpandHeight = !book;
        if (book) tabLayout.childAlignment = TextAnchor.UpperCenter;

        string[] tabNames = { "敵", "武器", "スキル" };
        tabButtons = new Button[tabNames.Length];
        for (int i = 0; i < tabNames.Length; i++)
        {
            Tab tab = (Tab)i;
            tabButtons[i] = CreateButton(tabBar, tabNames[i], 40f, () => SwitchTab(tab));
            if (book)
            {
                ((RectTransform)tabButtons[i].transform).sizeDelta = new Vector2(132f, 200f);
                TextMeshProUGUI l = tabButtons[i].GetComponentInChildren<TextMeshProUGUI>();
                if (l != null)
                {
                    l.rectTransform.anchorMin = new Vector2(0f, 0.42f); l.rectTransform.anchorMax = new Vector2(1f, 0.8f);
                    l.rectTransform.offsetMin = l.rectTransform.offsetMax = Vector2.zero;
                    l.fontStyle = FontStyles.Bold;
                    TextOutline.Set(l, 0.25f, new Color32(30, 14, 6, 255));
                }
            }
        }

        // ─── 本体 ───
        RectTransform body = CreateRect("Body", root);
        if (book) Stretch(body, 10f + 80f, 10f + 66f, 10f + 64f, BookTop + 70f);
        else Stretch(body, 20f, 20f, 20f, 136f);

        // 一覧画面
        RectTransform listRect = CreateRect("ListView", body);
        Stretch(listRect, 0f, 0f, 0f, 0f);
        listView = listRect.gameObject;

        searchField = CreateSearchField(listRect);
        RectTransform searchRect = (RectTransform)searchField.transform;
        SetTopBand(searchRect, 0f, 88f, 0f);
        searchRect.offsetMax = new Vector2(-220f, searchRect.offsetMax.y);

        countText = CreateText(listRect, "", 28f, subTextColor, TextAlignmentOptions.MidlineRight);
        RectTransform countRect = countText.rectTransform;
        countRect.anchorMin = new Vector2(1f, 1f);
        countRect.anchorMax = new Vector2(1f, 1f);
        countRect.pivot = new Vector2(1f, 1f);
        countRect.anchoredPosition = Vector2.zero;
        countRect.sizeDelta = new Vector2(210f, 88f);

        chipRow = CreateRect("ChipRow", listRect);
        SetTopBand(chipRow, 104f, 72f, 0f);
        HorizontalLayoutGroup chipLayout = chipRow.gameObject.AddComponent<HorizontalLayoutGroup>();
        chipLayout.spacing = 10f;
        chipLayout.childAlignment = TextAnchor.MiddleLeft;
        chipLayout.childControlWidth = chipLayout.childControlHeight = true;
        chipLayout.childForceExpandWidth = false;
        chipLayout.childForceExpandHeight = true;

        listScroll = CreateScrollView(listRect, out listContent);
        Stretch((RectTransform)listScroll.transform, 0f, 0f, 0f, 192f);
        GridLayoutGroup grid = listContent.gameObject.AddComponent<GridLayoutGroup>();
        grid.cellSize = new Vector2(220f, 270f);
        grid.spacing = new Vector2(16f, 16f);
        grid.padding = new RectOffset(4, 4, 8, 40);
        grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
        grid.constraintCount = 4;
        grid.childAlignment = TextAnchor.UpperCenter;

        emptyText = CreateText(listRect, "見つかりませんでした", 32f, subTextColor, TextAlignmentOptions.Center);
        Stretch(emptyText.rectTransform, 0f, 0f, 0f, 192f);

        // 詳細画面
        RectTransform detailRect = CreateRect("DetailView", body);
        Stretch(detailRect, 0f, 0f, 0f, 0f);
        detailView = detailRect.gameObject;

        // ★ 2026-10-23：背景の絵（書斎）の上では文字が読めなかったので、詳細は古い紙のページに書く
        Sprite pageSprite = book ? null : UIArt.Get("Docs/poster_sheet");
        float pageSide = 0f, pageTop = 0f, pageBottom = 0f;
        if (pageSprite != null)
        {
            Image page = UIArt.Icon(detailRect, pageSprite, "Page");
            page.preserveAspect = false;
            Stretch(page.rectTransform, -8f, -8f, -8f, -8f);
            page.transform.SetAsFirstSibling();
            pageSide = 64f; pageTop = 56f; pageBottom = 70f;
        }

        RectTransform detailBar = CreateRect("DetailBar", detailRect);
        SetTopBand(detailBar, pageTop, 96f, pageSide);

        Button backButton = CreateButton(detailBar, "＜ 戻る", 34f, GoBack);
        RectTransform backRect = (RectTransform)backButton.transform;
        backRect.anchorMin = new Vector2(0f, 0f);
        backRect.anchorMax = new Vector2(0f, 1f);
        backRect.pivot = new Vector2(0f, 0.5f);
        backRect.anchoredPosition = Vector2.zero;
        backRect.sizeDelta = new Vector2(200f, 0f);
        SetButtonColors(backButton, headerColor, Color.white);
        if (book && UIArt.Get("Codex/back_tab") != null)
        {
            Image bi = backButton.targetGraphic as Image;
            bi.sprite = UIArt.Get("Codex/back_tab"); bi.type = Image.Type.Sliced; bi.pixelsPerUnitMultiplier = 0.3f; bi.color = Color.white;
            TextMeshProUGUI bl = backButton.GetComponentInChildren<TextMeshProUGUI>();
            if (bl != null) { bl.color = UITheme.LightText; bl.text = "戻る"; bl.fontStyle = FontStyles.Bold; bl.rectTransform.offsetMin = new Vector2(30f, 0f); }
        }

        detailTitle = CreateText(detailBar, "", 36f, textColor, TextAlignmentOptions.MidlineLeft);
        Stretch(detailTitle.rectTransform, 224f, 0f, 0f, 0f);

        detailScroll = CreateScrollView(detailRect, out detailContent);
        Stretch((RectTransform)detailScroll.transform, pageSide, pageBottom, pageSide, 112f + pageTop);
        VerticalLayoutGroup detailLayout = detailContent.gameObject.AddComponent<VerticalLayoutGroup>();
        detailLayout.padding = new RectOffset(8, 8, 8, 60);
        detailLayout.spacing = 18f;
        detailLayout.childControlWidth = detailLayout.childControlHeight = true;
        detailLayout.childForceExpandWidth = true;
        detailLayout.childForceExpandHeight = false;
    }

    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    // 一覧画面
    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    void SwitchTab(Tab tab)
    {
        OpenPopups.CloseDetails();   // ★ 2026-11-01
        currentTab = tab;
        ShowList();
    }

    void ShowList()
    {
        history.Clear();
        currentPage = null;
        listView.SetActive(true);
        detailView.SetActive(false);

        for (int i = 0; i < tabButtons.Length; i++)
        {
            bool active = (int)currentTab == i;
            if (book) { StyleRibbon(tabButtons[i], i, active); continue; }
            SetButtonColors(tabButtons[i],
                active ? headerColor : unknownColor,
                active ? Color.white : textColor);
        }

        RebuildChips();
        RefreshList();
    }

    void RebuildChips()
    {
        ClearChildren(chipRow);

        if (currentTab == Tab.Enemy)
        {
            AddToggleChip("遭遇済みのみ", enemyKnownOnly, () => enemyKnownOnly = !enemyKnownOnly);
            AddToggleChip("ボス", enemyBossOnly, () => enemyBossOnly = !enemyBossOnly);
            AddToggleChip("新着ストーリー", enemyUnreadOnly, () => enemyUnreadOnly = !enemyUnreadOnly);
            string[] sorts = { "図鑑順", "名前順", "撃破数順" };
            AddCycleChip("並び:" + sorts[enemySort], enemySort != 0,
                () => enemySort = (enemySort + 1) % sorts.Length);
        }
        else
        {
            AddToggleChip("発見済みのみ", itemKnownOnly, () => itemKnownOnly = !itemKnownOnly);

            if (currentTab == Tab.Weapon)
            {
                string[] elements = { "すべて", "物理", "魔法", "血" };
                AddCycleChip("属性:" + elements[weaponElementFilter + 1], weaponElementFilter >= 0,
                    () => weaponElementFilter = weaponElementFilter >= 2 ? -1 : weaponElementFilter + 1);
            }

            string rarity = itemRarityFilter < 0 ? "すべて" : RarityLabels[itemRarityFilter];
            AddCycleChip("レア:" + rarity, itemRarityFilter >= 0,
                () => itemRarityFilter = itemRarityFilter >= RarityLabels.Length - 1 ? -1 : itemRarityFilter + 1);

            string[] sorts = { "図鑑順", "名前順", "レア度順" };
            AddCycleChip("並び:" + sorts[itemSort], itemSort != 0,
                () => itemSort = (itemSort + 1) % sorts.Length);
        }
    }

    void AddToggleChip(string label, bool active, Action toggle)
        => AddCycleChip(label, active, toggle);

    void AddCycleChip(string label, bool active, Action onClick)
    {
        Button chip = CreateButton(chipRow, label, 28f, () =>
        {
            onClick();
            RebuildChips();
            RefreshList();
        });

        HorizontalLayoutGroup pad = chip.gameObject.AddComponent<HorizontalLayoutGroup>();
        pad.padding = new RectOffset(22, 22, 0, 0);
        pad.childControlWidth = pad.childControlHeight = true;
        pad.childForceExpandWidth = pad.childForceExpandHeight = true;

        SetButtonColors(chip, active ? headerColor : cellColor, active ? Color.white : textColor);
        Sprite brass = book ? UIArt.Get(active ? "Codex/brass_on" : "Codex/brass_off") : null;
        if (brass != null)
        {
            Image ci = chip.targetGraphic as Image;
            ci.sprite = brass; ci.type = Image.Type.Sliced; ci.pixelsPerUnitMultiplier = 0.3f; ci.color = Color.white;
            TextMeshProUGUI cl = chip.GetComponentInChildren<TextMeshProUGUI>();
            if (cl != null) { cl.color = active ? new Color(0.25f, 0.12f, 0.03f) : new Color(0.92f, 0.85f, 0.7f); cl.fontStyle = FontStyles.Bold; }
        }
    }

    void RefreshList()
    {
        ClearChildren(listContent);
        if (book)
        {
            // 敵は横長の札を2列、武器・スキルはスキルカードの形を4列
            GridLayoutGroup g = listContent.GetComponent<GridLayoutGroup>();
            float width = ((RectTransform)listScroll.transform).rect.width;
            if (width < 10f) width = 900f;
            if (currentTab == Tab.Enemy)
            {
                float cw = Mathf.Floor((width - 8f - 16f) / 2f);
                g.constraintCount = 2; g.cellSize = new Vector2(cw, Mathf.Floor(cw / EnemyRecordCard.Aspect));
            }
            else
            {
                float cw = Mathf.Floor((width - 8f - 16f * 3f) / 4f);
                g.constraintCount = 4; g.cellSize = new Vector2(cw, cw);
            }
        }

        int shown = 0;
        int known = 0;
        int total = 0;
        string search = searchText.Trim();

        if (currentTab == Tab.Enemy)
        {
            List<EncyclopediaDatabase.EnemyEntry> list =
                new List<EncyclopediaDatabase.EnemyEntry>(EncyclopediaDatabase.Enemies);

            if (enemySort == 1)
                list.Sort((a, b) => CompareName(
                    EncyclopediaDatabase.IsKnown(a), a.displayName,
                    EncyclopediaDatabase.IsKnown(b), b.displayName));
            else if (enemySort == 2)
                list.Sort((a, b) => EncyclopediaDatabase.GetKills(b)
                    .CompareTo(EncyclopediaDatabase.GetKills(a)));

            foreach (var e in list)
            {
                bool isKnown = EncyclopediaDatabase.IsKnown(e);
                total++;
                if (isKnown) known++;

                if (enemyKnownOnly && !isKnown) continue;
                if (enemyBossOnly && !e.isBoss) continue;
                if (enemyUnreadOnly && !EncyclopediaDatabase.HasUnreadStory(e)) continue;
                if (!MatchesSearch(search, isKnown, e.displayName)) continue;

                if (book && UIArt.Get("Enemy/enemy_c") != null)
                    CreateEnemyRecordCell(e, isKnown);
                else
                CreateCell(e.order, isKnown, e.icon, e.displayName, null,
                    EncyclopediaDatabase.HasUnreadStory(e), false,
                    () => OpenFromList(() => BuildEnemyDetail(e)),
                    StoryText.GetMonsterTone(e.profile, EncyclopediaDatabase.GetKills(e)));
                shown++;
            }
        }
        else if (currentTab == Tab.Weapon)
        {
            List<EncyclopediaDatabase.WeaponEntry> list =
                new List<EncyclopediaDatabase.WeaponEntry>(EncyclopediaDatabase.Weapons);

            if (itemSort == 1)
                list.Sort((a, b) => CompareName(
                    EncyclopediaDatabase.IsKnown(a), a.data.weaponName,
                    EncyclopediaDatabase.IsKnown(b), b.data.weaponName));
            else if (itemSort == 2)
                list.Sort((a, b) => ((int)b.data.rarity).CompareTo((int)a.data.rarity));

            foreach (var w in list)
            {
                bool isKnown = EncyclopediaDatabase.IsKnown(w);
                total++;
                if (isKnown) known++;

                if (itemKnownOnly && !isKnown) continue;
                if (weaponElementFilter >= 0 && (int)w.data.element != weaponElementFilter) continue;
                if (itemRarityFilter >= 0 && (int)w.data.rarity != itemRarityFilter) continue;
                if (!MatchesSearch(search, isKnown, w.data.weaponName)) continue;

                if (book && RarityFrames.Frame(0) != null)
                    CreateFrameCell(w.order, isKnown, WeaponIcon(w.data), w.data.weaponName, (int)w.data.rarity,
                        EncyclopediaDatabase.IsOwned(w.data), () => OpenFromList(() => BuildWeaponDetail(w)));
                else
                CreateCell(w.order, isKnown, WeaponIcon(w.data), w.data.weaponName,
                    RarityColor((int)w.data.rarity), false,
                    EncyclopediaDatabase.IsOwned(w.data),
                    () => OpenFromList(() => BuildWeaponDetail(w)));
                shown++;
            }
        }
        else
        {
            List<EncyclopediaDatabase.SkillEntry> list =
                new List<EncyclopediaDatabase.SkillEntry>(EncyclopediaDatabase.Skills);

            if (itemSort == 1)
                list.Sort((a, b) => CompareName(
                    EncyclopediaDatabase.IsKnown(a), a.data.skillName,
                    EncyclopediaDatabase.IsKnown(b), b.data.skillName));
            else if (itemSort == 2)
                list.Sort((a, b) => b.data.rarity.CompareTo(a.data.rarity));

            foreach (var s in list)
            {
                bool isKnown = EncyclopediaDatabase.IsKnown(s);
                total++;
                if (isKnown) known++;

                if (itemKnownOnly && !isKnown) continue;
                if (itemRarityFilter >= 0 && s.data.rarity != itemRarityFilter) continue;
                if (!MatchesSearch(search, isKnown, s.data.skillName)) continue;

                if (book && RarityFrames.Frame(0) != null)
                    CreateFrameCell(s.order, isKnown, s.data.iconSprite, s.data.skillName, s.data.rarity,
                        EncyclopediaDatabase.IsOwned(s.data), () => OpenFromList(() => BuildSkillDetail(s)));
                else
                CreateCell(s.order, isKnown, s.data.iconSprite, s.data.skillName,
                    RarityColor(s.data.rarity), false,
                    EncyclopediaDatabase.IsOwned(s.data),
                    () => OpenFromList(() => BuildSkillDetail(s)));
                shown++;
            }
        }

        countText.text = $"発見 {known}/{total}";
        emptyText.gameObject.SetActive(shown == 0);
        listScroll.verticalNormalizedPosition = 1f;
    }

    static int CompareName(bool aKnown, string aName, bool bKnown, string bName)
    {
        // 未発見のものは名前が分からないので後ろへ回す
        if (aKnown != bKnown) return aKnown ? -1 : 1;
        return string.Compare(aName, bName, StringComparison.CurrentCulture);
    }

    // 名前検索（未発見のものは名前が分からないので検索に引っかからない）
    static bool MatchesSearch(string search, bool isKnown, string name)
    {
        if (string.IsNullOrEmpty(search)) return true;
        if (!isKnown || string.IsNullOrEmpty(name)) return false;
        return NameSearch.Matches(name, search);   // ★ 2026-11-01 ひらがな・カタカナ・ローマ字・読みでも当たる
    }

    // 一覧の1マス
    void CreateCell(int number, bool isKnown, Sprite icon, string name, Color? rarityColor,
                    bool hasNew, bool isOwned, Action onClick, float iconTone = -1f)
    {
        Button cell = CreateButton(listContent, "", 26f, isKnown ? onClick : null);
        SetButtonColors(cell, isKnown ? cellColor : unknownColor, textColor);
        RectTransform cellRect = (RectTransform)cell.transform;

        // 図鑑番号
        TextMeshProUGUI numText = CreateText(cellRect, $"No.{number}", 20f, subTextColor,
            TextAlignmentOptions.TopLeft);
        Stretch(numText.rectTransform, 12f, 8f, 12f, 8f);

        // レア度の帯
        if (isKnown && rarityColor.HasValue)
        {
            Image bar = CreateImage(cellRect, rarityColor.Value, null);
            RectTransform barRect = bar.rectTransform;
            barRect.anchorMin = new Vector2(0f, 1f);
            barRect.anchorMax = new Vector2(1f, 1f);
            barRect.pivot = new Vector2(0.5f, 1f);
            barRect.anchoredPosition = Vector2.zero;
            barRect.sizeDelta = new Vector2(0f, 6f);
        }

        // アイコン（未発見はシルエット）
        if (icon != null)
        {
            Image iconImg = CreateImage(cellRect, isKnown ? Color.white : new Color(0f, 0f, 0f, 0.45f), icon);
            iconImg.preserveAspect = true;
            if (isKnown) StoryIcon.Apply(iconImg, iconTone);
            RectTransform iconRect = iconImg.rectTransform;
            iconRect.anchorMin = new Vector2(0.12f, 0.3f);
            iconRect.anchorMax = new Vector2(0.88f, 0.88f);
            iconRect.offsetMin = iconRect.offsetMax = Vector2.zero;
        }
        else if (!isKnown)
        {
            TextMeshProUGUI q = CreateText(cellRect, "？", 80f, subTextColor, TextAlignmentOptions.Center);
            RectTransform qRect = q.rectTransform;
            qRect.anchorMin = new Vector2(0f, 0.3f);
            qRect.anchorMax = new Vector2(1f, 0.88f);
            qRect.offsetMin = qRect.offsetMax = Vector2.zero;
        }

        // 名前
        TextMeshProUGUI nameText = CreateText(cellRect, isKnown ? name : "？？？", 26f,
            isKnown ? textColor : subTextColor, TextAlignmentOptions.Center);
        nameText.overflowMode = TextOverflowModes.Ellipsis;
        nameText.textWrappingMode = TextWrappingModes.NoWrap;
        RectTransform nameRect = nameText.rectTransform;
        nameRect.anchorMin = new Vector2(0f, 0f);
        nameRect.anchorMax = new Vector2(1f, 0.28f);
        nameRect.offsetMin = new Vector2(8f, 4f);
        nameRect.offsetMax = new Vector2(-8f, 0f);

        // 所持中
        if (isKnown && isOwned)
        {
            TextMeshProUGUI owned = CreateText(cellRect, "所持", 20f, new Color(0.2f, 0.55f, 0.25f),
                TextAlignmentOptions.TopRight);
            Stretch(owned.rectTransform, 12f, 8f, 12f, 8f);
        }

        // 新しいストーリーが読める
        if (hasNew)
        {
            Image dot = CreateImage(cellRect, newBadgeColor, GeneratedSprites.Circle);
            RectTransform dotRect = dot.rectTransform;
            dotRect.anchorMin = dotRect.anchorMax = new Vector2(1f, 1f);
            dotRect.pivot = new Vector2(1f, 1f);
            dotRect.anchoredPosition = new Vector2(-8f, -8f);
            dotRect.sizeDelta = new Vector2(30f, 30f);
        }
    }

    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    // ページの移動（「戻る」の履歴つき）
    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    void OpenFromList(Action page)
    {
        history.Clear();
        currentPage = null;
        Navigate(page);
    }

    void Navigate(Action page)
    {
        if (currentPage != null) history.Push(currentPage);
        ShowPage(page);
    }

    void ShowPage(Action page)
    {
        currentPage = page;
        listView.SetActive(false);
        detailView.SetActive(true);

        ClearChildren(detailContent);
        page();

        Canvas.ForceUpdateCanvases();
        detailScroll.verticalNormalizedPosition = 1f;
    }

    void GoBack()
    {
        if (history.Count > 0)
            ShowPage(history.Pop());
        else
            ShowList();
    }

    void OpenEnemy(EncyclopediaDatabase.EnemyEntry e)
    {
        if (EncyclopediaDatabase.IsKnown(e)) Navigate(() => BuildEnemyDetail(e));
    }

    void OpenWeapon(WeaponData data)
    {
        var w = EncyclopediaDatabase.GetWeapon(data);
        if (EncyclopediaDatabase.IsKnown(w)) Navigate(() => BuildWeaponDetail(w));
    }

    void OpenSkill(SkillData data)
    {
        var s = EncyclopediaDatabase.GetSkill(data);
        if (EncyclopediaDatabase.IsKnown(s)) Navigate(() => BuildSkillDetail(s));
    }

    void JumpToStage(StageData stage)
    {
        if (!StageProgress.IsUnlocked(stage)) return;   // ★ 2026-10-29 まだ行けないステージへは飛ばない
        if (HomeSceneManager.Instance != null)
            HomeSceneManager.Instance.OpenStageSelectAt(stage);
    }

    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    // 詳細画面：敵
    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    void BuildEnemyDetail(EncyclopediaDatabase.EnemyEntry e)
    {
        // ★ 物語データ（EnemyProfile）がある敵は、物語仕様の見せ方にする
        if (e.profile != null)
        {
            BuildStoryEnemyDetail(e);
            return;
        }

        detailTitle.text = "敵図鑑";
        int kills = EncyclopediaDatabase.GetKills(e);
        EnemyController ec = e.controller;

        AddHeader(e.icon, e.displayName, textColor,
            $"No.{e.order}　{(e.isBoss ? "ボス　" : "")}倒した数 {kills}", -1f, e.isBoss);

        if (!string.IsNullOrEmpty(e.info.description))
            AddParagraph(e.info.description, 30f, textColor);

        AddStats(ec);

        // 使う武器・スキル
        AddSectionTitle("技");
        List<LinkData> uses = new List<LinkData>();
        foreach (WeaponData w in e.useWeapons)
            uses.Add(ItemLink(w));
        foreach (SkillData s in e.useSkills)
            uses.Add(ItemLink(s));
        AddLinks(uses, "―");

        // 落とすもの
        AddSectionTitle("落とす");
        List<LinkData> drops = new List<LinkData>();
        foreach (WeaponData w in e.dropWeapons)
            drops.Add(ItemLink(w));
        foreach (SkillData s in e.dropSkills)
            drops.Add(ItemLink(s));
        AddLinks(drops, "―");
        if (drops.Count > 0)
            AddParagraph($"ドロップ率 {ec.dropRate * 100f:0.#}%", 24f, subTextColor);

        // 出現ステージ
        AddSectionTitle("出現ステージ");
        List<LinkData> stages = new List<LinkData>();
        foreach (StageData st in e.stages)
            stages.Add(StageLink(st));
        AddLinks(stages, "なし");

        // ストーリー
        AddSectionTitle("ストーリー");
        List<EnemyStoryEntry> stories = e.info.stories;
        if (stories == null || stories.Count == 0)
        {
            AddParagraph("まだ記録がありません", 26f, subTextColor);
        }
        else
        {
            for (int i = 0; i < stories.Count; i++)
            {
                EnemyStoryEntry story = stories[i];
                if (story == null) continue;

                if (kills >= story.requiredKills)
                    AddStoryBox($"{i + 1}. {story.title}", story.text, true);
                else
                    AddStoryBox($"{i + 1}. ？？？",
                        $"あと{story.requiredKills - kills}体倒すと解放", false);
            }
        }

        // ★ 読んだストーリー数を記録して、新着表示を消す
        int unlocked = EncyclopediaDatabase.GetUnlockedStoryCount(e);
        if (unlocked > EncyclopediaProgress.GetReadStoryCount(e.id))
        {
            EncyclopediaProgress.MarkStoriesRead(e.id, unlocked);
            if (SaveManager.Instance != null) SaveManager.Instance.Save();
        }
    }

    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    // ★ 詳細画面：敵（物語仕様。docs/STORY_IMPL.md §3）
    //
    //   図鑑Lv1：落とす物・使う物　Lv2：ステータス
    //   システムメモ：章の進行で開く（文字化け・黒塗りで隠す）
    //   Lv3：物語の断片　Lv4：名前・所属・故郷（どちらも知覚の崩壊後）
    // 崩壊前は、Lv3以上の欄があること自体を見せない（ネタバレ防止）
    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    void BuildStoryEnemyDetail(EncyclopediaDatabase.EnemyEntry e)
    {
        EnemyProfile p = e.profile;
        EnemyController ec = e.controller;
        int kills = EncyclopediaDatabase.GetKills(e);
        int level = StoryText.GetLevel(p, kills);
        bool broken = StoryProgress.IsBroken;
        int chapter = StoryProgress.ReachedChapter;
        float reveal = StoryText.GetRevealRatio(p, kills);

        detailTitle.text = broken ? "記録" : "脅威記録";

        // ★ 2026-10-27：名前の下は「脅威の札・倒した数・記録Lv（●●○○○）」の1行に
        AddHeader(e.icon, e.displayName, textColor, $"No.{e.order}", StoryText.GetMonsterTone(p, kills),
            e.isBoss || p.enemyClass == EnemyClass.S || p.enemyClass == EnemyClass.A);
        int cap = broken ? StoryText.MaxLevel : StorySettings.Instance.levelCapBeforeBroken;
        RectTransform info = DetailKit.Row(detailContent, 48f, 16f, TextAnchor.MiddleCenter);
        DetailKit.Pill(info, $"脅威 {p.enemyClass}", FocusPanel.ThreatColor(p.enemyClass), Color.white, 44f, 24f);
        TextMeshProUGUI killText = DetailKit.Text(info, StoryText.GetKillsLabel(p, kills), 26f, subTextColor);
        killText.gameObject.AddComponent<LayoutElement>().preferredWidth = killText.GetPreferredValues(killText.text).x + 4f;
        RectTransform pips = DetailKit.Pips(info, level, cap, 26f);
        LayoutElement pl = pips.gameObject.AddComponent<LayoutElement>();
        pl.preferredWidth = pips.sizeDelta.x; pl.preferredHeight = 26f;
        // 次のLvまで（崩壊前は上限のLvまで）
        if (level < cap)
        {
            int need = StoryText.GetKillsForLevel(p, level + 1) - kills;
            TextMeshProUGUI nx = DetailKit.Text(detailContent, $"次のLvまで あと{Mathf.Max(need, 1)}", 22f, subTextColor, TextAlignmentOptions.Center);
            DetailKit.Height(nx, 30f);
        }

        // ── Lv2：ステータス（大きな数字のタイル3つ）──
        if (level >= 2)
            AddStats(ec);
        else
            AddParagraph("ステータス：未解析（図鑑Lv2で開く）", 24f, subTextColor);

        // ── Lv1：使う物・落とす物 ──
        AddSectionTitle("技");
        List<LinkData> uses = new List<LinkData>();
        foreach (WeaponData w in e.useWeapons) uses.Add(ItemLink(w));
        foreach (SkillData s in e.useSkills) uses.Add(ItemLink(s));
        AddLinks(uses, "―");

        AddSectionTitle("落とす");
        List<LinkData> drops = new List<LinkData>();
        foreach (WeaponData w in e.dropWeapons) drops.Add(ItemLink(w));
        foreach (SkillData s in e.dropSkills) drops.Add(ItemLink(s));
        AddLinks(drops, "―");

        // ── システムメモ（章の進行で開く）──
        AddSectionTitle("システムメモ");
        List<EnemyMemo> memos = p.GetAllMemos();
        int shown = 0;
        for (int i = 0; i < memos.Count; i++)
        {
            EnemyMemo memo = memos[i];
            if (memo == null || string.IsNullOrEmpty(memo.text) || memo.fromChapter > chapter) continue;
            string text = StoryText.Redact(memo.text, reveal, StoryText.SeedFor(e.id, "memo" + i));
            AddParagraph(text, 26f, textColor);
            shown++;
        }
        if (shown == 0) AddParagraph("記録なし", 26f, subTextColor);

        // ── 崩壊後だけ：Lv3 物語の断片、Lv4 個体情報 ──
        if (!broken) return;

        AddSectionTitle("記録の断片");
        if (level >= 3 && p.fragments.Count > 0)
        {
            for (int i = 0; i < p.fragments.Count; i++)
            {
                string text = StoryText.Redact(p.fragments[i], reveal, StoryText.SeedFor(e.id, "fragment" + i));
                AddStoryBox($"{i + 1}.", text, true);
            }
        }
        else
        {
            AddParagraph(level >= 3 ? "記録なし" : $"図鑑Lv3で開く", 26f, subTextColor);
        }

        AddSectionTitle("個体情報");
        if (level >= 4)
        {
            AddParagraph($"名前：{Or(p.trueName)}", 28f, textColor);
            AddParagraph($"所属：{Or(p.affiliation)}", 26f, textColor);
            AddParagraph($"故郷：{Or(p.hometown)}", 26f, textColor);
        }
        else
        {
            AddParagraph("図鑑Lv4で開く", 26f, subTextColor);
        }
    }

    static string Or(string text) => string.IsNullOrEmpty(text) ? "不明" : text;

    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    // 詳細画面：武器
    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    void BuildWeaponDetail(EncyclopediaDatabase.WeaponEntry w)
    {
        detailTitle.text = "武器図鑑";
        WeaponData d = w.data;
        int rarity = (int)d.rarity;

        // ★ 2026-10-27：名前の下は札の1行（レア度・属性・攻防・遠近・所持）
        AddHeader(WeaponIcon(d), d.weaponName, RarityColor(rarity), $"No.{w.order}");
        RectTransform tags = DetailKit.Row(detailContent, 48f, 10f, TextAnchor.MiddleCenter);
        DetailKit.Pill(tags, RarityLabel(rarity), RarityTextColors[Mathf.Clamp(rarity, 0, RarityTextColors.Length - 1)], Color.white);
        DetailKit.Pill(tags, ElementLabel(d.element), new Color(0.45f, 0.5f, 0.45f), Color.white);
        DetailKit.Pill(tags, d.weaponType == WeaponType.Attack ? "攻" : "防", d.weaponType == WeaponType.Attack ? new Color(0.8f, 0.38f, 0.2f) : new Color(0.25f, 0.5f, 0.72f), Color.white);
        DetailKit.Pill(tags, MoveTypeLabel(d.moveType), new Color(0.55f, 0.42f, 0.3f), Color.white);
        if (EncyclopediaDatabase.IsOwned(d)) DetailKit.Pill(tags, "所持", new Color(0.2f, 0.55f, 0.28f), Color.white);

        if (!string.IsNullOrEmpty(d.description))
            AddParagraph(StoryText.ItemText(d.description), 28f, textColor);

        AddObtainSections(w.droppedBy, w.dropStages, w.inShop);

        AddSectionTitle("使う敵");
        AddFaceLinks(w.usedBy);
    }

    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    // 詳細画面：スキル
    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    void BuildSkillDetail(EncyclopediaDatabase.SkillEntry s)
    {
        detailTitle.text = "スキル図鑑";
        SkillData d = s.data;

        // ★ 2026-10-27：名前の下は札の1行（レア度・MP・CT・コスト・所持）
        AddHeader(d.iconSprite, d.skillName, RarityColor(d.rarity), $"No.{s.order}");
        RectTransform tags = DetailKit.Row(detailContent, 48f, 10f, TextAnchor.MiddleCenter);
        DetailKit.Pill(tags, RarityLabel(d.rarity), RarityTextColors[Mathf.Clamp(d.rarity, 0, RarityTextColors.Length - 1)], Color.white);
        DetailKit.Pill(tags, $"MP {d.mpCost}", new Color(0.24f, 0.43f, 0.78f), Color.white);
        DetailKit.Pill(tags, $"CT {d.cooldown:0.#}秒", new Color(0.43f, 0.35f, 0.66f), Color.white);
        DetailKit.Pill(tags, $"コスト {d.skillCost}", new Color(0.55f, 0.42f, 0.3f), Color.white);
        if (EncyclopediaDatabase.IsOwned(d)) DetailKit.Pill(tags, "所持", new Color(0.2f, 0.55f, 0.28f), Color.white);

        if (!string.IsNullOrEmpty(d.description))
            AddParagraph(StoryText.ItemText(d.description), 28f, textColor);

        AddObtainSections(s.droppedBy, s.dropStages, s.inShop);

        AddSectionTitle("使う敵");
        AddFaceLinks(s.usedBy);
    }

    // 武器・スキル共通：入手方法
    void AddObtainSections(List<EncyclopediaDatabase.EnemyEntry> droppedBy,
                           List<StageData> dropStages, bool inShop)
    {
        AddSectionTitle("手に入れる");

        if (droppedBy.Count == 0 && !inShop)
        {
            // ★ 2026-10-27：分からない時は「？ まだ分からない」の1行
            RectTransform row = DetailKit.Row(detailContent, 64f, 14f);
            RectTransform q = UITheme.NewRect("Unknown", row);
            Image qi = UITheme.NewPanel(q, Color.white, "Q");
            Sprite qs = UIArt.Get("Kit/btn_round");
            if (qs != null) { qi.sprite = qs; qi.type = Image.Type.Simple; qi.preserveAspect = true; }
            UITheme.Stretch(qi.rectTransform);
            TextMeshProUGUI qt = DetailKit.Text(q, "？", 28f, headerColor, TextAlignmentOptions.Center, true);
            UITheme.Stretch(qt.rectTransform);
            LayoutElement ql = q.gameObject.AddComponent<LayoutElement>();
            ql.preferredWidth = ql.minWidth = 56f; ql.preferredHeight = 56f;
            TextMeshProUGUI t = DetailKit.Text(row, "まだ分からない", 28f, subTextColor);
            t.gameObject.AddComponent<LayoutElement>().preferredWidth = 400f;
            return;
        }

        if (droppedBy.Count > 0)
        {
            AddParagraph("落とす敵", 22f, subTextColor);
            AddFaceLinks(droppedBy);
            List<LinkData> stages = new List<LinkData>();
            foreach (StageData st in dropStages) stages.Add(StageLink(st));
            AddLinks(stages, "―");
        }

        if (inShop)
            AddParagraph("ショップに並ぶことがある", 26f, textColor);
    }

    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    // 詳細画面のパーツ
    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    struct LinkData
    {
        public string label;
        public Sprite icon;
        public Color labelColor;
        public Action onClick; // nullなら押せない
    }

    LinkData EnemyLink(EncyclopediaDatabase.EnemyEntry e)
    {
        bool known = EncyclopediaDatabase.IsKnown(e);
        return new LinkData
        {
            label = known ? e.displayName : "？？？（未遭遇）",
            icon = known ? e.icon : null,
            labelColor = known ? textColor : subTextColor,
            onClick = known ? () => OpenEnemy(e) : (Action)null,
        };
    }

    LinkData ItemLink(WeaponData w)
    {
        // ★ 敵用の武器は図鑑に無いので、奪うと手に入るプレイヤー用の武器で出す（2026-10-25）
        if (w != null && w.stealResult != null && !EncyclopediaDatabase.ShowInCodex(w)) w = w.stealResult;
        var entry = EncyclopediaDatabase.GetWeapon(w);
        bool known = EncyclopediaDatabase.IsKnown(entry);
        return new LinkData
        {
            label = known ? w.weaponName : "？？？",
            icon = known ? WeaponIcon(w) : null,
            labelColor = known ? RarityColor((int)w.rarity) : subTextColor,
            onClick = known ? () => OpenWeapon(w) : (Action)null,
        };
    }

    LinkData ItemLink(SkillData s)
    {
        var entry = EncyclopediaDatabase.GetSkill(s);
        bool known = EncyclopediaDatabase.IsKnown(entry);
        return new LinkData
        {
            label = known ? s.skillName : "？？？",
            icon = known ? s.iconSprite : null,
            labelColor = known ? RarityColor(s.rarity) : subTextColor,
            onClick = known ? () => OpenSkill(s) : (Action)null,
        };
    }

    LinkData StageLink(StageData st)
    {
        // ★ 2026-10-29：まだ行けないステージは、名前も絵も伏せて「未開放」。押してもステージへ飛ばない
        //   （前は名前の後に「（未解放）」と付くだけで、押すとそのステージを選んで挑戦できてしまった）
        bool unlocked = StageProgress.IsUnlocked(st);
        return new LinkData
        {
            label = unlocked ? st.stageName : "？？？（未開放）",
            icon = unlocked ? st.stageImage : null,
            labelColor = unlocked ? textColor : subTextColor,
            onClick = unlocked ? () => JumpToStage(st) : (Action)null,
        };
    }

    // iconTone：★ 物語仕様の敵のアイコンに掛ける魔物化の強さ（0＝元の色〜1＝紫の濃淡。負なら掛けない）
    void AddHeader(Sprite icon, string title, Color titleColor, string subtitle, float iconTone = -1f, bool boss = false)
    {
        if (book && UIArt.Get("Codex/specimen_frame") != null) { AddSpecimenHeader(icon, title, subtitle, iconTone, boss); return; }
        RectTransform row = CreateRect("Header", detailContent);
        HorizontalLayoutGroup h = row.gameObject.AddComponent<HorizontalLayoutGroup>();
        h.spacing = 24f;
        h.childAlignment = TextAnchor.MiddleLeft;
        h.childControlWidth = h.childControlHeight = true;
        h.childForceExpandWidth = h.childForceExpandHeight = false;

        Image iconBg = CreateImage(row, cellColor, GeneratedSprites.RoundedRect);
        iconBg.type = Image.Type.Sliced;
        LayoutElement iconLayout = iconBg.gameObject.AddComponent<LayoutElement>();
        iconLayout.minWidth = iconLayout.preferredWidth = 180f;
        iconLayout.minHeight = iconLayout.preferredHeight = 180f;

        if (icon != null)
        {
            Image iconImg = CreateImage(iconBg.rectTransform, Color.white, icon);
            iconImg.preserveAspect = true;
            IconTilt.Attach(iconImg);
            Stretch(iconImg.rectTransform, 16f, 16f, 16f, 16f);
            StoryIcon.Apply(iconImg, iconTone);
        }

        RectTransform texts = CreateRect("Texts", row);
        VerticalLayoutGroup v = texts.gameObject.AddComponent<VerticalLayoutGroup>();
        v.spacing = 8f;
        v.childAlignment = TextAnchor.MiddleLeft;
        v.childControlWidth = v.childControlHeight = true;
        v.childForceExpandWidth = true;
        v.childForceExpandHeight = false;
        LayoutElement textsLayout = texts.gameObject.AddComponent<LayoutElement>();
        textsLayout.flexibleWidth = 1f;

        CreateText(texts, title, 46f, titleColor, TextAlignmentOptions.Left);
        CreateText(texts, subtitle, 26f, subTextColor, TextAlignmentOptions.Left);
    }

    void AddSectionTitle(string title)
    {
        if (book && UIArt.Get("Docs/poster_divider") != null)
        {
            // 見出し：真ん中に太い墨の字、下に飾りの線
            RectTransform row = CreateRect("Section", detailContent);
            LayoutElement le = row.gameObject.AddComponent<LayoutElement>();
            le.minHeight = le.preferredHeight = 86f;
            TextMeshProUGUI tt = CreateText(row, title, 34f, headerColor, TextAlignmentOptions.Bottom);
            tt.fontStyle = FontStyles.Bold;
            Stretch(tt.rectTransform, 0f, 26f, 0f, 0f);
            Image line = UIArt.Icon(row, UIArt.Get("Docs/poster_divider"), "Line");
            line.preserveAspect = false;
            RectTransform lr = line.rectTransform;
            lr.anchorMin = new Vector2(0.12f, 0f); lr.anchorMax = new Vector2(0.88f, 0f);
            lr.pivot = new Vector2(0.5f, 0f); lr.anchoredPosition = new Vector2(0f, 2f); lr.sizeDelta = new Vector2(0f, 24f);
            return;
        }
        TextMeshProUGUI t = CreateText(detailContent, "■ " + title, 34f, headerColor,
            TextAlignmentOptions.Left);
        t.margin = new Vector4(0f, 16f, 0f, 0f);
    }

    void AddParagraph(string text, float size, Color color)
    {
        CreateText(detailContent, text, size, color, TextAlignmentOptions.Left);
    }

    void AddLinks(List<LinkData> links, string emptyLabel)
    {
        if (links.Count == 0)
        {
            AddParagraph(emptyLabel, 26f, subTextColor);
            return;
        }

        RectTransform gridRect = CreateRect("Links", detailContent);
        GridLayoutGroup grid = gridRect.gameObject.AddComponent<GridLayoutGroup>();
        grid.cellSize = new Vector2(462f, 92f);
        grid.spacing = new Vector2(12f, 12f);
        grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
        grid.constraintCount = 2;

        foreach (LinkData link in links)
        {
            Button b = CreateButton(gridRect, "", 28f, link.onClick);
            SetButtonColors(b, link.onClick != null ? cellColor : unknownColor, textColor);
            Sprite strip = book ? UIArt.Get("Paper/strip") : null;
            if (strip != null)
            {
                Image si = b.targetGraphic as Image;
                si.sprite = strip; si.type = Image.Type.Sliced; si.pixelsPerUnitMultiplier = 0.4f;
                si.color = link.onClick != null ? Color.white : new Color(0.75f, 0.7f, 0.62f);
            }
            RectTransform bRect = (RectTransform)b.transform;

            float textLeft = 20f;
            if (link.icon != null)
            {
                Image icon = CreateImage(bRect, Color.white, link.icon);
                icon.preserveAspect = true;
                RectTransform iconRect = icon.rectTransform;
                iconRect.anchorMin = new Vector2(0f, 0f);
                iconRect.anchorMax = new Vector2(0f, 1f);
                iconRect.pivot = new Vector2(0f, 0.5f);
                iconRect.anchoredPosition = new Vector2(12f, 0f);
                iconRect.sizeDelta = new Vector2(68f, -16f);
                textLeft = 92f;
            }

            TextMeshProUGUI label = CreateText(bRect, link.label, 28f, link.labelColor,
                TextAlignmentOptions.MidlineLeft);
            label.overflowMode = TextOverflowModes.Ellipsis;
            label.textWrappingMode = TextWrappingModes.NoWrap;
            Stretch(label.rectTransform, textLeft, 0f, link.onClick != null ? 48f : 16f, 0f);

            if (link.onClick != null)
            {
                TextMeshProUGUI arrow = CreateText(bRect, "›", 40f, subTextColor,
                    TextAlignmentOptions.MidlineRight);
                Stretch(arrow.rectTransform, 0f, 0f, 16f, 0f);
            }
        }
    }

    void AddStoryBox(string title, string body, bool unlocked)
    {
        if (book && UIArt.Get("Codex/letter_open") != null) { AddLetter(title, body, unlocked); return; }
        Image box = CreateImage(detailContent, unlocked ? cellColor : unknownColor,
            GeneratedSprites.RoundedRect);
        box.type = Image.Type.Sliced;
        VerticalLayoutGroup v = box.gameObject.AddComponent<VerticalLayoutGroup>();
        v.padding = new RectOffset(24, 24, 20, 20);
        v.spacing = 10f;
        v.childControlWidth = v.childControlHeight = true;
        v.childForceExpandWidth = true;
        v.childForceExpandHeight = false;

        CreateText(box.rectTransform, title, 30f, unlocked ? headerColor : subTextColor,
            TextAlignmentOptions.Left);
        CreateText(box.rectTransform, body, 28f, unlocked ? textColor : subTextColor,
            TextAlignmentOptions.Left);
    }

    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    // ★ 2026-10-23：本の形の部品
    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    bool book;
    const float BookTop = 190f;   // 本のページの上の端（その上にしおりが垂れる）
    static readonly string[] RibbonColors = { "red", "green", "blue" };

    void StyleRibbon(Button tab, int index, bool active)
    {
        Image img = tab.targetGraphic as Image;
        Sprite sp = UIArt.Get($"Codex/ribbon_{RibbonColors[index]}_{(active ? "on" : "off")}");
        if (img != null && sp != null) { img.sprite = sp; img.type = Image.Type.Simple; img.preserveAspect = false; img.color = Color.white; }
        RectTransform rt = (RectTransform)tab.transform;
        rt.sizeDelta = new Vector2(132f, active ? 236f : 160f);   // 選んでいるしおりは長く垂れて、ページに掛かる
        TextMeshProUGUI l = tab.GetComponentInChildren<TextMeshProUGUI>();
        if (l != null) { l.color = active ? Color.white : new Color(0.85f, 0.8f, 0.72f); l.fontSize = active ? 38f : 32f; }
    }

    // 一覧：押せる透明な入れ物
    Button CreateCardButton(Action onClick)
    {
        Button b = CreateButton(listContent, "", 26f, onClick);
        Image bg = b.targetGraphic as Image;
        bg.sprite = null; bg.color = new Color(1f, 1f, 1f, 0f);
        return b;
    }

    void CreateEnemyRecordCell(EncyclopediaDatabase.EnemyEntry e, bool isKnown)
    {
        Button b = CreateCardButton(isKnown ? () => OpenFromList(() => BuildEnemyDetail(e)) : (Action)null);
        RectTransform r = (RectTransform)b.transform;
        int kills = EncyclopediaDatabase.GetKills(e);
        GameObject card = EnemyRecordCard.Create(r, e, isKnown, isKnown ? $"No.{e.order}　撃破 {kills}" : $"No.{e.order}");
        Stretch((RectTransform)card.transform, 0f, 0f, 0f, 0f);
        if (EncyclopediaDatabase.HasUnreadStory(e)) NewDot(r);
    }

    void CreateFrameCell(int number, bool isKnown, Sprite icon, string name, int rarity, bool owned, Action onClick)
    {
        Button b = CreateCardButton(isKnown ? onClick : null);
        RectTransform r = (RectTransform)b.transform;
        GameObject card = SkillFrameCard.Create(r, icon, name, rarity, isKnown, isKnown && owned ? "所持" : null);
        Stretch((RectTransform)card.transform, 0f, 0f, 0f, 0f);
        TextMeshProUGUI no = CreateText(r, $"No.{number}", 20f, UITheme.LightText, TextAlignmentOptions.TopLeft);
        TextOutline.Set(no, 0.3f, new Color32(20, 10, 5, 255));
        Stretch(no.rectTransform, 8f, 0f, 0f, 4f);
    }

    void NewDot(RectTransform r)
    {
        Image dot = CreateImage(r, newBadgeColor, GeneratedSprites.Circle);
        RectTransform d = dot.rectTransform;
        d.anchorMin = d.anchorMax = new Vector2(1f, 1f);
        d.pivot = new Vector2(1f, 1f);
        d.anchoredPosition = new Vector2(-4f, -4f);
        d.sizeDelta = new Vector2(28f, 28f);
    }

    // 詳細のいちばん上：標本の額（ボスは黒い鉄と髑髏）に絵、下の名札に番号、その下に名前と一言
    void AddSpecimenHeader(Sprite icon, string title, string subtitle, float iconTone, bool boss)
    {
        RectTransform block = CreateRect("Specimen", detailContent);
        LayoutElement le = block.gameObject.AddComponent<LayoutElement>();
        le.minHeight = le.preferredHeight = 520f;

        Sprite fs = UIArt.Get(boss ? "Codex/specimen_frame_boss" : "Codex/specimen_frame");
        RectTransform frame = CreateRect("Frame", block);
        frame.anchorMin = frame.anchorMax = new Vector2(0.5f, 1f);
        frame.pivot = new Vector2(0.5f, 1f);
        frame.anchoredPosition = Vector2.zero;
        frame.sizeDelta = new Vector2(380f, 380f * fs.rect.height / fs.rect.width);

        Rect win = boss ? Rect.MinMaxRect(0.158f, 0.178f, 0.842f, 0.802f) : Rect.MinMaxRect(0.162f, 0.165f, 0.848f, 0.814f);
        Image back = CreateImage(frame, new Color(0.2f, 0.15f, 0.11f), null);
        Anchor(back.rectTransform, win);
        if (icon != null)
        {
            Image ic = CreateImage(frame, Color.white, icon);
            ic.preserveAspect = true;
            StoryIcon.Apply(ic, iconTone);
            Anchor(ic.rectTransform, Rect.MinMaxRect(win.xMin + 0.05f, win.yMin + 0.04f, win.xMax - 0.05f, win.yMax - 0.04f));
        }
        Image fi = CreateImage(frame, Color.white, fs);
        Stretch(fi.rectTransform, 0f, 0f, 0f, 0f);

        // 名札：番号など短い文字
        string plate = subtitle != null && subtitle.StartsWith("No.") ? subtitle.Split('　')[0] : "";
        TextMeshProUGUI pt = CreateText(frame, plate, 26f, new Color(0.3f, 0.16f, 0.04f), TextAlignmentOptions.Center);
        pt.fontStyle = FontStyles.Bold;
        pt.enableAutoSizing = true; pt.fontSizeMin = 12f; pt.fontSizeMax = 26f;
        Anchor(pt.rectTransform, Rect.MinMaxRect(0.31f, 0.04f, 0.69f, 0.155f));

        TextMeshProUGUI name = CreateText(block, title, 50f, textColor, TextAlignmentOptions.Center);
        name.fontStyle = FontStyles.Bold;
        name.textWrappingMode = TextWrappingModes.NoWrap;
        name.enableAutoSizing = true; name.fontSizeMin = 30f; name.fontSizeMax = 50f;
        RectTransform nr = name.rectTransform;
        nr.anchorMin = new Vector2(0f, 0f); nr.anchorMax = new Vector2(1f, 0f);
        nr.pivot = new Vector2(0.5f, 0f); nr.anchoredPosition = new Vector2(0f, 50f); nr.sizeDelta = new Vector2(0f, 66f);

        string rest = plate.Length > 0 && subtitle.Length > plate.Length ? subtitle.Substring(plate.Length).Trim('　', ' ') : subtitle;
        TextMeshProUGUI sub = CreateText(block, rest, 26f, subTextColor, TextAlignmentOptions.Center);
        RectTransform sr = sub.rectTransform;
        sr.anchorMin = new Vector2(0f, 0f); sr.anchorMax = new Vector2(1f, 0f);
        sr.pivot = new Vector2(0.5f, 0f); sr.anchoredPosition = Vector2.zero; sr.sizeDelta = new Vector2(0f, 44f);
    }

    static void Anchor(RectTransform rt, Rect r)
    {
        rt.anchorMin = new Vector2(r.xMin, r.yMin);
        rt.anchorMax = new Vector2(r.xMax, r.yMax);
        rt.offsetMin = rt.offsetMax = Vector2.zero;
    }

    // 数値：★ 2026-10-27 アイコン付きの大きな数字のタイルを3つ横に（点線の長い行をやめる）
    void AddStats(EnemyController ec)
    {
        if (ec == null) return;
        RectTransform grid = DetailKit.TileGrid(detailContent, 3, 150f, 1000f);
        DetailKit.StatTile(grid, "Types/cost_hp", "HP", $"{ec.maxHP:0}", DetailKit.TileStyle.Parchment, 52f, new Color(0.78f, 0.22f, 0.18f));
        DetailKit.StatTile(grid, "Types/type_attack", "攻撃", $"{ec.basePower:0}", DetailKit.TileStyle.Parchment, 52f, new Color(0.62f, 0.32f, 0.14f));
        DetailKit.StatTile(grid, "Types/type_defense", "防御", $"{ec.defensePower:0}", DetailKit.TileStyle.Parchment, 52f, new Color(0.24f, 0.43f, 0.66f));
    }

    // ★ 2026-10-27：敵の顔の札を横に並べる（押すとその敵の記録へ。会っていない敵は ？）
    void AddFaceLinks(List<EncyclopediaDatabase.EnemyEntry> enemies)
    {
        if (enemies == null || enemies.Count == 0) { AddParagraph("―", 30f, subTextColor); return; }
        RectTransform gridRect = CreateRect("Faces", detailContent);
        GridLayoutGroup grid = gridRect.gameObject.AddComponent<GridLayoutGroup>();
        grid.cellSize = new Vector2(168f, 214f);
        grid.spacing = new Vector2(16f, 16f);
        grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
        grid.constraintCount = 5;
        Sprite frame = UIArt.Get("Kit/medal_frame");
        foreach (var e in enemies)
        {
            bool known = EncyclopediaDatabase.IsKnown(e);
            Button b = CreateButton(gridRect, "", 22f, known ? () => OpenEnemy(e) : (Action)null);
            Image bg = b.targetGraphic as Image;
            RectTransform r = (RectTransform)b.transform;
            if (frame != null) { bg.sprite = null; bg.color = new Color(1f, 1f, 1f, 0f); }   // 押せる範囲だけ。枠は顔の上に重ねる
            // 窓（上の方）に顔
            Image back = CreateImage(r, new Color(0.18f, 0.13f, 0.1f), null);
            Anchor(back.rectTransform, Rect.MinMaxRect(0.17f, 0.32f, 0.82f, 0.85f));
            if (known && e.icon != null)
            {
                Image face = CreateImage(r, Color.white, e.icon);
                face.preserveAspect = true;
                StoryIcon.Apply(face, e.profile != null ? StoryText.GetMonsterTone(e.profile, EncyclopediaDatabase.GetKills(e)) : -1f);
                Anchor(face.rectTransform, Rect.MinMaxRect(0.21f, 0.35f, 0.78f, 0.82f));
            }
            else
            {
                TextMeshProUGUI q = CreateText(r, "？", 50f, new Color(0.8f, 0.72f, 0.6f), TextAlignmentOptions.Center);
                Anchor(q.rectTransform, Rect.MinMaxRect(0.19f, 0.33f, 0.8f, 0.84f));
            }
            if (frame != null)
            {
                Image fi = CreateImage(r, known ? Color.white : new Color(0.7f, 0.66f, 0.6f), frame);
                Stretch(fi.rectTransform, 0f, 0f, 0f, 0f);
            }
            // 名札
            string label = known ? e.displayName : "？？？";
            TextMeshProUGUI n = CreateText(r, label, 20f, textColor, TextAlignmentOptions.Center);
            n.textWrappingMode = TextWrappingModes.NoWrap;
            n.enableAutoSizing = true; n.fontSizeMin = 12f; n.fontSizeMax = 20f;
            Anchor(n.rectTransform, Rect.MinMaxRect(0.12f, 0.07f, 0.88f, 0.23f));
        }
    }

    void AddStatRow(string icon, string label, string value)
    {
        Image row = CreateImage(detailContent, Color.white, UIArt.Get("Codex/stat_row"));
        row.type = Image.Type.Sliced; row.pixelsPerUnitMultiplier = 0.3f;
        LayoutElement le = row.gameObject.AddComponent<LayoutElement>();
        le.minHeight = le.preferredHeight = 64f;
        Sprite ic = UIArt.Get("Types/" + icon);
        if (ic != null)
        {
            Image i = CreateImage(row.rectTransform, Color.white, ic);
            i.preserveAspect = true;
            RectTransform ir = i.rectTransform;
            ir.anchorMin = ir.anchorMax = new Vector2(0f, 0.5f); ir.pivot = new Vector2(0f, 0.5f);
            ir.anchoredPosition = new Vector2(30f, 0f); ir.sizeDelta = new Vector2(52f, 52f);
        }
        TextMeshProUGUI l = CreateText(row.rectTransform, label, 28f, textColor, TextAlignmentOptions.MidlineLeft);
        Stretch(l.rectTransform, 96f, 0f, 200f, 0f);
        TextMeshProUGUI v = CreateText(row.rectTransform, value, 32f, headerColor, TextAlignmentOptions.MidlineRight);
        v.fontStyle = FontStyles.Bold;
        Stretch(v.rectTransform, 200f, 0f, 30f, 0f);
    }

    // 物語：読める話は開いた手紙、まだの話は封をした手紙
    void AddLetter(string title, string body, bool unlocked)
    {
        if (!unlocked)
        {
            RectTransform row = CreateRect("Sealed", detailContent);
            LayoutElement le = row.gameObject.AddComponent<LayoutElement>();
            le.minHeight = le.preferredHeight = 130f;
            Image env = CreateImage(row, Color.white, UIArt.Get("Codex/letter_sealed"));
            env.preserveAspect = true;
            RectTransform er = env.rectTransform;
            er.anchorMin = new Vector2(0f, 0f); er.anchorMax = new Vector2(0f, 1f); er.pivot = new Vector2(0f, 0.5f);
            er.anchoredPosition = new Vector2(10f, 0f); er.sizeDelta = new Vector2(220f, 0f);
            TextMeshProUGUI t = CreateText(row, title + "\n" + body, 26f, subTextColor, TextAlignmentOptions.MidlineLeft);
            Stretch(t.rectTransform, 250f, 0f, 10f, 0f);
            return;
        }
        Image box = CreateImage(detailContent, Color.white, UIArt.Get("Codex/letter_open"));
        box.type = Image.Type.Sliced; box.pixelsPerUnitMultiplier = 0.3f;
        VerticalLayoutGroup v = box.gameObject.AddComponent<VerticalLayoutGroup>();
        v.padding = new RectOffset(48, 48, 70, 40);
        v.spacing = 10f;
        v.childControlWidth = v.childControlHeight = true;
        v.childForceExpandWidth = true;
        v.childForceExpandHeight = false;
        TextMeshProUGUI head = CreateText(box.rectTransform, title, 30f, headerColor, TextAlignmentOptions.Left);
        head.fontStyle = FontStyles.Bold;
        CreateText(box.rectTransform, body, 28f, textColor, TextAlignmentOptions.Left);
    }

    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    // 表示用の文字・色
    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    static Sprite WeaponIcon(WeaponData w)
        => w.iconSprite != null ? w.iconSprite : w.weaponSprite;

    static string RarityLabel(int r)
        => r >= 0 && r < RarityLabels.Length ? RarityLabels[r] : "-";

    static Color RarityColor(int r)
        => r >= 0 && r < RarityTextColors.Length ? RarityTextColors[r] : RarityTextColors[0];

    static string ElementLabel(WeaponElement e)
    {
        switch (e)
        {
            case WeaponElement.Magic: return "魔法";
            case WeaponElement.Blood: return "血";
            default: return "物理";
        }
    }

    static string MoveTypeLabel(WeaponMoveType m)
    {
        switch (m)
        {
            case WeaponMoveType.Melee: return "近接";
            case WeaponMoveType.InstantLaser: return "光線";
            default: return "遠距離";
        }
    }

    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    // UI部品を作る共通処理
    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    static RectTransform CreateRect(string name, Transform parent)
    {
        GameObject obj = new GameObject(name, typeof(RectTransform));
        obj.transform.SetParent(parent, false);
        return (RectTransform)obj.transform;
    }

    // 親いっぱいに広げる（left, bottom, right, top の余白）
    static void Stretch(RectTransform rt, float left, float bottom, float right, float top)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.offsetMin = new Vector2(left, bottom);
        rt.offsetMax = new Vector2(-right, -top);
    }

    // 親の上端から topOffset 下がった位置に、高さ height の帯を置く
    static void SetTopBand(RectTransform rt, float topOffset, float height, float sidePadding)
    {
        rt.anchorMin = new Vector2(0f, 1f);
        rt.anchorMax = new Vector2(1f, 1f);
        rt.pivot = new Vector2(0.5f, 1f);
        rt.offsetMin = new Vector2(sidePadding, -topOffset - height);
        rt.offsetMax = new Vector2(-sidePadding, -topOffset);
    }

    static Image CreateImage(Transform parent, Color color, Sprite sprite)
    {
        RectTransform rt = CreateRect("Image", parent);
        Image img = rt.gameObject.AddComponent<Image>();
        img.sprite = sprite;
        img.color = color;
        img.raycastTarget = false;
        return img;
    }

    TextMeshProUGUI CreateText(Transform parent, string text, float size, Color color,
                               TextAlignmentOptions align)
    {
        RectTransform rt = CreateRect("Text", parent);
        TextMeshProUGUI t = rt.gameObject.AddComponent<TextMeshProUGUI>();
        if (font != null) t.font = font;
        t.text = text;
        t.fontSize = size;
        t.color = color;
        t.alignment = align;
        t.raycastTarget = false;
        t.textWrappingMode = TextWrappingModes.Normal;
        return t;
    }

    Button CreateButton(Transform parent, string label, float fontSize, Action onClick)
    {
        RectTransform rt = CreateRect("Button", parent);
        Image bg = rt.gameObject.AddComponent<Image>();
        bg.sprite = GeneratedSprites.RoundedRect;
        bg.type = Image.Type.Sliced;
        bg.color = cellColor;

        Button button = rt.gameObject.AddComponent<Button>();
        button.targetGraphic = bg;
        if (onClick != null)
            button.onClick.AddListener(() => onClick());
        else
            button.interactable = false;

        // 押せないボタンも色が薄くならないよう、ボタン側の色変化は最小限にする
        ColorBlock colors = button.colors;
        colors.disabledColor = Color.white;
        colors.pressedColor = new Color(0.85f, 0.85f, 0.85f);
        button.colors = colors;

        if (!string.IsNullOrEmpty(label))
        {
            TextMeshProUGUI t = CreateText(rt, label, fontSize, textColor, TextAlignmentOptions.Center);
            t.textWrappingMode = TextWrappingModes.NoWrap;
            Stretch(t.rectTransform, 0f, 0f, 0f, 0f);
        }

        return button;
    }

    static void SetButtonColors(Button button, Color bg, Color text)
    {
        Image img = button.targetGraphic as Image;
        if (img != null) img.color = bg;

        TextMeshProUGUI label = button.GetComponentInChildren<TextMeshProUGUI>();
        if (label != null && label.transform.parent == button.transform)
            label.color = text;
    }

    TMP_InputField CreateSearchField(Transform parent)
    {
        RectTransform rt = CreateRect("SearchField", parent);
        rt.gameObject.SetActive(false); // 部品を揃えてから有効にする

        Image bg = rt.gameObject.AddComponent<Image>();
        bg.sprite = GeneratedSprites.RoundedRect;
        bg.type = Image.Type.Sliced;
        bg.color = cellColor;

        RectTransform textArea = CreateRect("TextArea", rt);
        Stretch(textArea, 24f, 8f, 24f, 8f);
        // ★ 虫眼鏡の付いた付箋（UI/Codex/search_slip）。文字は虫眼鏡の右から
        Sprite slip = book ? UIArt.Get("Codex/search_slip") : null;
        if (slip != null)
        {
            bg.sprite = slip; bg.type = Image.Type.Sliced; bg.pixelsPerUnitMultiplier = 0.3f; bg.color = Color.white;
            Stretch(textArea, 96f, 8f, 30f, 8f);
        }
        textArea.gameObject.AddComponent<RectMask2D>();

        TextMeshProUGUI placeholder = CreateText(textArea, "名前で検索", 32f, subTextColor,
            TextAlignmentOptions.MidlineLeft);
        placeholder.fontStyle = FontStyles.Italic;
        placeholder.textWrappingMode = TextWrappingModes.NoWrap;
        Stretch(placeholder.rectTransform, 0f, 0f, 0f, 0f);

        TextMeshProUGUI text = CreateText(textArea, "", 32f, textColor,
            TextAlignmentOptions.MidlineLeft);
        text.textWrappingMode = TextWrappingModes.NoWrap;
        Stretch(text.rectTransform, 0f, 0f, 0f, 0f);

        TMP_InputField input = rt.gameObject.AddComponent<TMP_InputField>();
        input.targetGraphic = bg;
        input.textViewport = textArea;
        input.textComponent = text;
        input.placeholder = placeholder;
        if (font != null) input.fontAsset = font;
        input.pointSize = 32f;
        input.lineType = TMP_InputField.LineType.SingleLine;
        input.onValueChanged.AddListener(value =>
        {
            searchText = value ?? "";
            RefreshList();
        });

        rt.gameObject.SetActive(true);
        return input;
    }

    static ScrollRect CreateScrollView(Transform parent, out RectTransform content)
    {
        RectTransform rt = CreateRect("ScrollView", parent);
        Image hitArea = rt.gameObject.AddComponent<Image>();
        hitArea.color = new Color(1f, 1f, 1f, 0f); // ドラッグを受けるための透明な面
        rt.gameObject.AddComponent<RectMask2D>();

        content = CreateRect("Content", rt);
        content.anchorMin = new Vector2(0f, 1f);
        content.anchorMax = new Vector2(1f, 1f);
        content.pivot = new Vector2(0.5f, 1f);
        content.anchoredPosition = Vector2.zero;
        content.sizeDelta = Vector2.zero;
        ContentSizeFitter fitter = content.gameObject.AddComponent<ContentSizeFitter>();
        fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        ScrollRect scroll = rt.gameObject.AddComponent<ScrollRect>();
        scroll.viewport = rt;
        scroll.content = content;
        scroll.horizontal = false;
        scroll.vertical = true;
        scroll.movementType = ScrollRect.MovementType.Elastic;
        scroll.scrollSensitivity = 30f;
        return scroll;
    }

    static void ClearChildren(Transform parent)
    {
        for (int i = parent.childCount - 1; i >= 0; i--)
        {
            GameObject child = parent.GetChild(i).gameObject;
            child.SetActive(false); // Destroyはフレームの最後なので、先にレイアウトから外す
            Destroy(child);
        }
    }
}
