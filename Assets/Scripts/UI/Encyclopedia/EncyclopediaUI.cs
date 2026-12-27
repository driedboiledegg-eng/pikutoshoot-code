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
// ★ 2026-11-26 作り直し（docs/SCREEN_PLAN.md §11・§18）
// 【1 段目】戻る ＋ しおり 5（敵／武器／スキル／アクセサリ／記録）
// 【一覧】発見 n/total、「並び・絞り込み」（1 つの紙。名前検索もこの中）、マス（NEW の印・未発見は ？）
// 【詳細】関連する敵・武器・スキル・ステージへのリンク（押すとそのページへ）。「戻る」で直前のページへ
//   敵：脅威・撃破数・Lv と細いゲージ・技・落とす物と率・出現ステージ・「記録 n/total」
// 【記録】実績（章ごとに メインの実績の札・受け取る）／統計／物語（章ごとの題。見ていない物は ？？？）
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

    enum Tab { Enemy, Weapon, Skill, Accessory, Record }
    static readonly string[] TabNames = { "敵", "武器", "スキル", "アクセサリ", "記録" };

    static readonly string[] RarityLabels = { "C", "R", "SR", "SSR", "UR" };

    // ─── 一覧の状態 ───
    Tab currentTab = Tab.Enemy;
    string searchText = "";

    bool enemyKnownOnly = false;
    bool enemyBossOnly = false;
    int enemySort = 0;          // 0:図鑑順 1:名前順 2:撃破数順

    bool itemKnownOnly = false;
    int weaponElementFilter = -1; // -1:すべて
    int itemRarityFilter = -1;    // -1:すべて
    int itemSort = 0;           // 0:図鑑順 1:名前順 2:レア度順

    // ─── UIの参照 ───
    bool built = false;
    RectTransform sheetRow, modalLayer;
    HomeKit.Frame filterSheet;
    Button filterButton;
    GameObject filterMark;
    GameObject listView;
    GameObject detailView;
    GameObject recordView;
    RectTransform recordSegRow, recordContent;
    ScrollRect recordScroll;
    int recordPage;             // 0:実績 1:統計 2:物語（2026-11-30 実績を足した）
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
        // ★ 2026-11-27：色は UITheme の物だけ（シーンに残った紙の色を使わない）
        backgroundColor = UITheme.Fill; headerColor = UITheme.Gold; textColor = UITheme.Text; subTextColor = UITheme.SubText;
        cellColor = UITheme.FillRaised; unknownColor = UITheme.PanelSunken; newBadgeColor = UITheme.Danger;
        if (!built) BuildUI();
        ShowList();
    }

    // 図鑑を離れる時：開いていたしおりの物を「見た」にして、NEW の印を消す
    void OnDisable()
    {
        if (!built) return;
        if (filterSheet != null) HomeKit.CloseSheet(filterSheet);
        MarkTabSeen(currentTab);
        if (SaveManager.Instance != null) SaveManager.Instance.Save();
    }

    static bool RecordOpen => HomeSceneManager.IsTabOpen(HomeTab.Achievement);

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
            panelImage.color = new Color(0f, 0f, 0f, 0f);   // 星空の背景を見せる
            panelImage.raycastTarget = false;
        }

        // Inspectorで指定されていなければ、日本語フォントを読み込む
        font = GameFonts.Japanese;   // ★ 2026-11-28 いつもほかの画面と同じ字（シーンに別の太い書体が入っていた）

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

        // ─── 1 段目：戻る ＋ しおり（中身は ShowList のたびに作り直す）───
        sheetRow = CreateRect("SheetRow", root);
        UITheme.PlaceTopStretch(sheetRow, 16f, 8f, EquipSheets.RowH);

        // ─── 本体 ───
        RectTransform body = CreateRect("Body", root);
        if (book) Stretch(body, 10f + 80f, 10f + 66f, 10f + 64f, BookTop + 70f);
        else Stretch(body, 20f, 20f, 20f, BookTop + 10f);

        // 一覧画面
        RectTransform listRect = CreateRect("ListView", body);
        Stretch(listRect, 0f, 0f, 0f, 0f);
        listView = listRect.gameObject;

        countText = CreateText(listRect, "", 30f, subTextColor, TextAlignmentOptions.MidlineLeft);
        SetTopBand(countText.rectTransform, 0f, ListTop - 12f, 0f);
        countText.rectTransform.offsetMin += new Vector2(8f, 0f);
        countText.rectTransform.offsetMax -= new Vector2(330f, 0f);

        filterButton = HomeKit.Button(listRect, "並び・絞り込み", HomeKit.Btn.Normal, OpenFilterSheet, 28f, "FilterButton");
        RectTransform fr = (RectTransform)filterButton.transform;
        fr.anchorMin = fr.anchorMax = new Vector2(1f, 1f);
        fr.pivot = new Vector2(1f, 1f);
        fr.anchoredPosition = Vector2.zero;
        fr.sizeDelta = new Vector2(310f, ListTop - 12f);
        HitPad.Add(fr, 12f, 12f, 0f, 0f);   // ★ 2026-12-08 押せる所を広げる（下の一覧との隙間まで）
        EquipSheets.Protect(filterButton.transform);

        listScroll = CreateScrollView(listRect, out listContent);
        Stretch((RectTransform)listScroll.transform, 0f, 0f, 0f, ListTop);
        GridLayoutGroup grid = listContent.gameObject.AddComponent<GridLayoutGroup>();
        grid.cellSize = new Vector2(220f, 270f);
        grid.spacing = new Vector2(16f, 16f);
        grid.padding = new RectOffset(4, 4, 8, 40);
        grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
        grid.constraintCount = 4;
        grid.childAlignment = TextAnchor.UpperCenter;

        emptyText = CreateText(listRect, "見つかりませんでした", 32f, subTextColor, TextAlignmentOptions.Center);
        Stretch(emptyText.rectTransform, 0f, 0f, 0f, ListTop);

        // 詳細画面
        RectTransform detailRect = CreateRect("DetailView", body);
        Stretch(detailRect, 0f, 0f, 0f, 0f);
        detailView = detailRect.gameObject;

        // ★ 2026-10-23：背景の絵（書斎）の上では文字が読めなかったので、詳細は古い紙のページに書く
        Sprite pageSprite = book ? null : UIArt.Get("Docs/poster_sheet");
        float pageSide = 0f, pageTop = 0f, pageBottom = 0f;
        if (pageSprite == null && !book)
        {
            // ★ 2026-11-28 詳細は紺の紙の上に（前は星空の上に字だけで読みにくかった。装備の詳細の紙と同じ色）
            Image paperImg = detailRect.gameObject.AddComponent<Image>();
            Pix.Apply(paperImg, Pix.Shape.Frame, UITheme.Panel);
            PixFit.Add(paperImg);
            paperImg.raycastTarget = false;
            pageSide = 24f; pageTop = 8f; pageBottom = 16f;
        }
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

        detailTitle = CreateText(detailBar, "", 36f, textColor, TextAlignmentOptions.MidlineLeft);
        Stretch(detailTitle.rectTransform, 8f, 0f, 0f, 0f);

        detailScroll = CreateScrollView(detailRect, out detailContent);
        Stretch((RectTransform)detailScroll.transform, pageSide, pageBottom, pageSide, 112f + pageTop);
        VerticalLayoutGroup detailLayout = detailContent.gameObject.AddComponent<VerticalLayoutGroup>();
        detailLayout.padding = new RectOffset(8, 8, 8, 60);
        detailLayout.spacing = 18f;
        detailLayout.childControlWidth = detailLayout.childControlHeight = true;
        detailLayout.childForceExpandWidth = true;
        detailLayout.childForceExpandHeight = false;

        // 記録（統計／物語）
        RectTransform recordRect = CreateRect("RecordView", body);
        Stretch(recordRect, 0f, 0f, 0f, 0f);
        recordView = recordRect.gameObject;
        recordSegRow = CreateRect("Pages", recordRect);
        SetTopBand(recordSegRow, 0f, 64f, 0f);
        recordScroll = CreateScrollView(recordRect, out recordContent);
        Stretch((RectTransform)recordScroll.transform, 0f, 0f, 0f, 80f);
        VerticalLayoutGroup recordLayout = recordContent.gameObject.AddComponent<VerticalLayoutGroup>();
        recordLayout.padding = new RectOffset(8, 8, 8, 60);
        recordLayout.spacing = 18f;
        recordLayout.childControlWidth = recordLayout.childControlHeight = true;
        recordLayout.childForceExpandWidth = true;
        recordLayout.childForceExpandHeight = false;
        recordView.SetActive(false);

        // 重ねて出す紙（並び・絞り込み）の層
        modalLayer = CreateRect("Modal", root);
        Stretch(modalLayer, 0f, 0f, 0f, 0f);
    }

    const float ListTop = 88f;   // 一覧の上の帯（発見の数と「並び・絞り込み」）

    // 1 段目：戻る ＋ しおり 5
    void BuildTopRow()
    {
        HomeKit.Clear(sheetRow);
        Button back = HomeKit.Button(sheetRow, "戻る", HomeKit.Btn.Normal, OnBack, 30f, "BackButton");
        RectTransform br = (RectTransform)back.transform;
        br.anchorMin = new Vector2(0f, 0f); br.anchorMax = new Vector2(0f, 1f); br.pivot = new Vector2(0f, 0.5f);
        br.offsetMin = Vector2.zero; br.offsetMax = new Vector2(150f, 0f);

        RectTransform area = HomeKit.Rect(sheetRow, "Sheets");
        HomeKit.Fill(area, 162f, 0f, 0f, 0f);
        Button[] segs = HomeKit.Segments(area, TabNames, (int)currentTab, i => SwitchTab((Tab)i), EquipSheets.RowH, 26f);
        HomeKit.Fill((RectTransform)segs[0].transform.parent);
        if (!RecordOpen) { CanvasGroup g = segs[(int)Tab.Record].gameObject.AddComponent<CanvasGroup>(); g.alpha = 0.45f; }
        EquipSheets.Protect(sheetRow);
    }

    // 詳細を見ている時は 1 つ前へ、一覧の時はホームへ
    void OnBack()
    {
        if (detailView.activeSelf) { GoBack(); return; }
        if (HomeSceneManager.Instance != null) HomeSceneManager.Instance.SwitchTab(HomeTab.Expedition);
    }

    void MarkTabSeen(Tab tab)
    {
        switch (tab)
        {
            case Tab.Enemy: foreach (var e in EncyclopediaDatabase.Enemies) EncyclopediaDatabase.MarkSeen(e); break;
            case Tab.Weapon: foreach (var w in EncyclopediaDatabase.Weapons) EncyclopediaDatabase.MarkSeen(w); break;
            case Tab.Skill: foreach (var s in EncyclopediaDatabase.Skills) EncyclopediaDatabase.MarkSeen(s); break;
            case Tab.Accessory: foreach (var a in EncyclopediaDatabase.Accessories) EncyclopediaDatabase.MarkSeen(a); break;
        }
    }

    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    // 一覧画面
    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    void SwitchTab(Tab tab)
    {
        if (tab == Tab.Record && !RecordOpen)
        {
            StoryUI.Ensure();
            StoryUI.Whisper(FeatureUnlock.LockedMessage(FeatureUnlock.Feature.Achievement));
            return;
        }
        OpenPopups.CloseDetails();   // ★ 2026-11-01
        if (tab != currentTab) MarkTabSeen(currentTab);
        currentTab = tab;
        ShowList();
    }

    void ShowList()
    {
        history.Clear();
        currentPage = null;
        bool record = currentTab == Tab.Record;
        listView.SetActive(!record);
        detailView.SetActive(false);
        recordView.SetActive(record);
        BuildTopRow();

        if (record) BuildRecord();
        else RefreshList();
    }

    // ━━━ 並び・絞り込み（1 つの紙。名前検索もこの中）━━━
    bool FilterActive
    {
        get
        {
            if (!string.IsNullOrEmpty(searchText.Trim())) return true;
            if (currentTab == Tab.Enemy) return enemyKnownOnly || enemyBossOnly || enemySort != 0;
            return itemKnownOnly || itemRarityFilter >= 0 || itemSort != 0
                || (currentTab == Tab.Weapon && weaponElementFilter >= 0);
        }
    }

    void OpenFilterSheet()
    {
        if (filterSheet != null && filterSheet.root != null) return;
        filterSheet = HomeKit.Sheet(modalLayer, "並び・絞り込み", 0.62f, () => filterSheet = null, false, "FilterSheet");
        BuildFilterBody();
    }

    void BuildFilterBody()
    {
        if (filterSheet == null || filterSheet.body == null) return;
        HomeKit.Clear(filterSheet.body);
        RectTransform list = HomeKit.VList(filterSheet.body, 12f, 12, "Filters");
        list.anchorMin = new Vector2(0f, 1f); list.anchorMax = new Vector2(1f, 1f); list.pivot = new Vector2(0.5f, 1f);
        list.offsetMin = list.offsetMax = Vector2.zero;
        bool enemy = currentTab == Tab.Enemy;

        // 名前（キーボードに隠れないよう、いちばん上）
        HomeKit.Section(list, "名前");
        TMP_InputField field = CreateSearchField(list);
        HomeKit.Size(field, -1f, 84f);
        field.SetTextWithoutNotify(searchText);

        HomeKit.Section(list, "並び");
        string[] sorts = enemy ? new[] { "図鑑順", "名前順", "撃破数順" } : new[] { "図鑑順", "名前順", "レア度順" };
        HomeKit.Segments(list, sorts, enemy ? enemySort : itemSort, i =>
        {
            if (enemy) enemySort = i; else itemSort = i;
            FilterChanged();
        }, 64f, 28f);

        HomeKit.Section(list, "絞り込み");
        RectTransform chips = HomeKit.HRow(list, HomeKit.ChipH, 10f);
        if (enemy)
        {
            HomeKit.Chip(chips, "遭遇済み", enemyKnownOnly, () => { enemyKnownOnly = !enemyKnownOnly; FilterChanged(); });
            HomeKit.Chip(chips, "ボス", enemyBossOnly, () => { enemyBossOnly = !enemyBossOnly; FilterChanged(); });
        }
        else
        {
            HomeKit.Chip(chips, "発見済み", itemKnownOnly, () => { itemKnownOnly = !itemKnownOnly; FilterChanged(); });
            if (currentTab == Tab.Weapon)
            {
                string[] elements = { "すべて", "物理", "魔法", "血" };
                HomeKit.Chip(chips, "属性 " + elements[weaponElementFilter + 1], weaponElementFilter >= 0, () =>
                {
                    weaponElementFilter = weaponElementFilter >= 2 ? -1 : weaponElementFilter + 1;
                    FilterChanged();
                });
            }
            string rarity = itemRarityFilter < 0 ? "すべて" : RarityLabels[itemRarityFilter];
            HomeKit.Chip(chips, "レア " + rarity, itemRarityFilter >= 0, () =>
            {
                itemRarityFilter = itemRarityFilter >= RarityLabels.Length - 1 ? -1 : itemRarityFilter + 1;
                FilterChanged();
            });
        }
        EquipSheets.Protect(filterSheet.root);
    }

    void FilterChanged()
    {
        BuildFilterBody();
        RefreshList();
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
                if (!MatchesSearch(search, isKnown, e.displayName)) continue;

                if (book && UIArt.Get("Enemy/enemy_c") != null)
                    CreateEnemyRecordCell(e, isKnown);
                else
                CreateCell(e.order, isKnown, e.icon, EnemyBookHero.Name(e), null,
                    EncyclopediaDatabase.IsNew(e), false,
                    () => OpenFromList(() => BuildEnemyDetail(e)),
                    EnemyBookHero.Tone(e), e);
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
                        EncyclopediaDatabase.IsOwned(w.data), () => OpenFromList(() => BuildWeaponDetail(w)), EncyclopediaDatabase.IsNew(w));
                else
                CreateCell(w.order, isKnown, WeaponIcon(w.data), w.data.weaponName,
                    RarityColor((int)w.data.rarity), EncyclopediaDatabase.IsNew(w),
                    EncyclopediaDatabase.IsOwned(w.data),
                    () => OpenFromList(() => BuildWeaponDetail(w)));
                shown++;
            }
        }
        else if (currentTab == Tab.Accessory)
        {
            List<EncyclopediaDatabase.AccessoryEntry> list =
                new List<EncyclopediaDatabase.AccessoryEntry>(EncyclopediaDatabase.Accessories);

            if (itemSort == 1)
                list.Sort((a, b) => CompareName(
                    EncyclopediaDatabase.IsKnown(a), a.data.accessoryName,
                    EncyclopediaDatabase.IsKnown(b), b.data.accessoryName));
            else if (itemSort == 2)
                list.Sort((a, b) => b.data.rarity.CompareTo(a.data.rarity));

            foreach (var a in list)
            {
                bool isKnown = EncyclopediaDatabase.IsKnown(a);
                total++;
                if (isKnown) known++;

                if (itemKnownOnly && !isKnown) continue;
                if (itemRarityFilter >= 0 && a.data.rarity != itemRarityFilter) continue;
                if (!MatchesSearch(search, isKnown, a.data.accessoryName)) continue;

                if (book && RarityFrames.Frame(0) != null)
                    CreateFrameCell(a.order, isKnown, a.data.iconSprite, a.data.accessoryName, a.data.rarity,
                        EncyclopediaDatabase.IsOwned(a.data), () => OpenFromList(() => BuildAccessoryDetail(a)), EncyclopediaDatabase.IsNew(a));
                else
                CreateCell(a.order, isKnown, a.data.iconSprite, a.data.accessoryName,
                    RarityColor(a.data.rarity), EncyclopediaDatabase.IsNew(a),
                    EncyclopediaDatabase.IsOwned(a.data),
                    () => OpenFromList(() => BuildAccessoryDetail(a)));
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
                        EncyclopediaDatabase.IsOwned(s.data), () => OpenFromList(() => BuildSkillDetail(s)), EncyclopediaDatabase.IsNew(s));
                else
                CreateCell(s.order, isKnown, s.data.iconSprite, s.data.skillName,
                    RarityColor(s.data.rarity), EncyclopediaDatabase.IsNew(s),
                    EncyclopediaDatabase.IsOwned(s.data),
                    () => OpenFromList(() => BuildSkillDetail(s)));
                shown++;
            }
        }

        countText.text = $"発見 {known}/{total}";
        // 並び・絞り込みが掛かっている時は、ボタンに印
        bool active = FilterActive;
        if (active && filterMark == null) filterMark = EquipSheets.Mark(filterButton.transform, "");
        else if (!active && filterMark != null) { Destroy(filterMark); filterMark = null; }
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
                    bool hasNew, bool isOwned, Action onClick, float iconTone = -1f, EncyclopediaDatabase.EnemyEntry enemy = null)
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
            Image iconImg = CreateImage(cellRect, isKnown ? Color.white : new Color(0f, 0f, 0f, 0.6f), icon);
            iconImg.preserveAspect = true;
            if (enemy != null) EnemyBookIcon.Set(iconImg, enemy);   // ★ 今の戦いの姿（1 コマに 1 枚ずつ）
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
            TextMeshProUGUI owned = CreateText(cellRect, "所持", 20f, UITheme.Good,
                TextAlignmentOptions.TopRight);
            Stretch(owned.rectTransform, 12f, 8f, 12f, 8f);
        }

        if (hasNew) NewDot(cellRect);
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
        recordView.SetActive(false);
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

    void OpenAccessory(AccessoryData data)
    {
        var a = EncyclopediaDatabase.GetAccessory(data);
        if (EncyclopediaDatabase.IsKnown(a)) Navigate(() => BuildAccessoryDetail(a));
    }

    void JumpToStage(StageData stage)
    {
        if (!StageProgress.IsUnlocked(stage)) return;   // ★ 2026-10-29 まだ行けないステージへは飛ばない
        if (HomeSceneManager.Instance != null)
            HomeSceneManager.Instance.OpenStageSelectAt(stage);
    }

    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    // 詳細画面：敵（2026-11-26 作り直し。docs/SCREEN_PLAN.md §11）
    //   名前・脅威・撃破数・Lv と細いゲージ → 数値（Lv2 から）→ 所属・故郷（崩壊後の Lv4）
    //   → 技 → 落とす物と率 → 出現ステージ → 「記録 n/total」
    //   「あと n 体」「Lv○で開く」の文は出さない。記録の本文は「記録」のページへ
    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    void BuildEnemyDetail(EncyclopediaDatabase.EnemyEntry e)
    {
        EncyclopediaDatabase.MarkSeen(e);
        EnemyProfile p = e.profile;
        EnemyController ec = e.controller;
        int kills = EncyclopediaDatabase.GetKills(e);
        bool broken = StoryProgress.IsBroken;
        int level = p != null ? StoryText.GetLevel(p, kills) : StoryText.MaxLevel;

        detailTitle.text = "敵";
        // ★ 2026-12-27 今の戦いの姿と、ボスは奥に本当の姿（EnemyBookHero）。コードで描かない敵は前の札
        bool hero = EnemyBookHero.TryCreate(detailContent, e);
        if (hero) { headerTexts = null; detailTitle.text = $"No.{e.order}"; }
        else AddHeader(e.icon, e.displayName, textColor, $"No.{e.order}",
            p != null ? StoryText.GetMonsterTone(p, kills) : -1f,
            e.isBoss || (p != null && Threat.IsBoss(p.enemyClass)));

        RectTransform info = TagRow(16f);
        if (hero) { }
        else if (p != null) DetailKit.Pill(info, $"脅威 {p.enemyClass}", FocusPanel.ThreatColor(p.enemyClass), Color.white, 44f, 24f);
        else if (e.isBoss) DetailKit.Pill(info, "ボス", new Color(0.55f, 0.2f, 0.16f), Color.white, 44f, 24f);
        string killLabel = p != null ? StoryText.GetKillsLabel(p, kills) : $"撃破 {kills}";
        TextMeshProUGUI killText = DetailKit.Text(info, killLabel, 26f, subTextColor);
        killText.gameObject.AddComponent<LayoutElement>().preferredWidth = killText.GetPreferredValues(killLabel).x + 4f;

        // 図鑑Lv：数字と細いゲージだけ
        if (p != null)
        {
            int cap = broken ? StoryText.MaxLevel : StorySettings.Instance.levelCapBeforeBroken;
            string lvLabel = $"Lv{level}";
            TextMeshProUGUI lv = DetailKit.Text(info, lvLabel, 26f, headerColor, TextAlignmentOptions.MidlineLeft, true);
            lv.gameObject.AddComponent<LayoutElement>().preferredWidth = lv.GetPreferredValues(lvLabel).x + 4f;

            float ratio = 1f;
            if (level < cap)
            {
                int from = StoryText.GetKillsForLevel(p, level);
                int to = StoryText.GetKillsForLevel(p, level + 1);
                ratio = to > from ? Mathf.Clamp01((kills - from) / (float)(to - from)) : 1f;
            }
            RectTransform meterRow = DetailKit.Row(headerTexts != null ? headerTexts : detailContent, 10f, 0f, TextAnchor.MiddleLeft);
            Image fill = HomeKit.Meter(meterRow, 10f, HomeKit.Gold, "LvMeter");
            HomeKit.Size(fill.transform.parent, 420f, 10f);
            HomeKit.SetMeter(fill, ratio);
        }

        if (level >= 2) AddStats(ec);

        if (p != null && broken && level >= StoryText.MaxLevel)
        {
            AddSectionTitle("所属・故郷");
            if (!string.IsNullOrEmpty(p.trueName)) AddParagraph(p.trueName, 30f, textColor);
            AddParagraph($"所属　{Or(p.affiliation)}", 26f, textColor);
            AddParagraph($"故郷　{Or(p.hometown)}", 26f, textColor);
        }

        AddSectionTitle("技");
        List<LinkData> uses = new List<LinkData>();
        foreach (WeaponData w in e.useWeapons) uses.Add(ItemLink(w));
        foreach (SkillData s in e.useSkills) uses.Add(ItemLink(s));
        AddLinks(uses, "―");

        if (e.dropWeapons.Count + e.dropSkills.Count + e.holdAccessories.Count > 0) AddSectionTitle("落とす");
        List<LinkData> drops = new List<LinkData>();
        foreach (WeaponData w in e.dropWeapons) drops.Add(ItemLink(w));
        foreach (SkillData s in e.dropSkills) drops.Add(ItemLink(s));
        if (drops.Count > 0) AddLinks(drops, "―");
        if (drops.Count > 0 && ec != null)
            AddParagraph($"ドロップ率 {ec.dropRate * 100f:0.#}%", 24f, subTextColor);
        if (e.holdAccessories.Count > 0)
        {
            List<LinkData> held = new List<LinkData>();
            foreach (AccessoryData a in e.holdAccessories) held.Add(ItemLink(a));
            AddLinks(held, "―");
        }

        AddSectionTitle("出現ステージ");
        List<LinkData> stages = new List<LinkData>();
        foreach (StageData st in e.stages) stages.Add(StageLink(st));
        AddLinks(stages, "―");

        RecordCount(e, out int have, out int total);
        if (total > 0)
        {
            AddSectionTitle("記録");
            AddLinks(new List<LinkData> { RecordLink(e, $"記録 {have}/{total}", have, false) }, "―");
        }
    }

    // その敵の記録（メモ・断片・物語）の「読める数／全部の数」。崩壊前は、断片があること自体を数えない
    void RecordCount(EncyclopediaDatabase.EnemyEntry e, out int have, out int total)
    {
        have = 0; total = 0;
        int kills = EncyclopediaDatabase.GetKills(e);
        EnemyProfile p = e.profile;
        if (p != null)
        {
            int chapter = StoryProgress.ReachedChapter;
            foreach (EnemyMemo memo in p.GetAllMemos())
            {
                if (memo == null || string.IsNullOrEmpty(memo.text)) continue;
                total++;
                if (memo.fromChapter <= chapter) have++;
            }
            if (StoryProgress.IsBroken && p.fragments != null)
            {
                total += p.fragments.Count;
                if (StoryText.GetLevel(p, kills) >= 3) have += p.fragments.Count;
            }
        }
        if (e.info != null && e.info.stories != null)
            foreach (EnemyStoryEntry story in e.info.stories)
            {
                if (story == null) continue;
                total++;
                if (kills >= story.requiredKills) have++;
            }
    }

    LinkData RecordLink(EncyclopediaDatabase.EnemyEntry e, string label, int have, bool fromList)
    {
        bool can = have > 0;
        return new LinkData
        {
            label = label,
            icon = fromList ? EnemyBookHero.Icon(e) : null,
            labelColor = can ? textColor : subTextColor,
            onClick = can ? () => { if (fromList) OpenFromList(() => BuildEnemyRecord(e)); else Navigate(() => BuildEnemyRecord(e)); } : (Action)null,
        };
    }

    // 敵の記録を読むページ。まだ読めない物は「？？？」
    void BuildEnemyRecord(EncyclopediaDatabase.EnemyEntry e)
    {
        EnemyProfile p = e.profile;
        int kills = EncyclopediaDatabase.GetKills(e);
        detailTitle.text = "記録";
        AddSectionTitle(e.displayName);

        if (p != null)
        {
            int chapter = StoryProgress.ReachedChapter;
            float reveal = StoryText.GetRevealRatio(p, kills);
            List<EnemyMemo> memos = p.GetAllMemos();
            for (int i = 0; i < memos.Count; i++)
            {
                EnemyMemo memo = memos[i];
                if (memo == null || string.IsNullOrEmpty(memo.text)) continue;
                if (memo.fromChapter > chapter) { AddParagraph("？？？", 26f, subTextColor); continue; }
                AddParagraph(StoryText.Redact(memo.text, reveal, StoryText.SeedFor(e.id, "memo" + i)), 26f, textColor);
            }
            if (StoryProgress.IsBroken && p.fragments != null)
            {
                bool open = StoryText.GetLevel(p, kills) >= 3;
                for (int i = 0; i < p.fragments.Count; i++)
                {
                    if (!open) { AddParagraph("？？？", 26f, subTextColor); continue; }
                    AddStoryBox($"{i + 1}.", StoryText.Redact(p.fragments[i], reveal, StoryText.SeedFor(e.id, "fragment" + i)), true);
                }
            }
        }

        List<EnemyStoryEntry> stories = e.info != null ? e.info.stories : null;
        if (stories != null)
            for (int i = 0; i < stories.Count; i++)
            {
                EnemyStoryEntry story = stories[i];
                if (story == null) continue;
                if (kills >= story.requiredKills) AddStoryBox($"{i + 1}. {story.title}", story.text, true);
                else AddParagraph("？？？", 26f, subTextColor);
            }

        // 読んだ数を覚える
        int unlocked = EncyclopediaDatabase.GetUnlockedStoryCount(e);
        if (unlocked > EncyclopediaProgress.GetReadStoryCount(e.id))
        {
            EncyclopediaProgress.MarkStoriesRead(e.id, unlocked);
            if (SaveManager.Instance != null) SaveManager.Instance.Save();
        }
    }

    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    // 記録のしおり：統計／物語
    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    void BuildRecord()
    {
        HomeKit.Clear(recordSegRow);
        Button[] segs = HomeKit.Segments(recordSegRow, new[] { "実績", "統計", "物語" }, recordPage,
            i => { recordPage = i; BuildRecord(); }, 64f, 30f);
        HomeKit.Fill((RectTransform)segs[0].transform.parent);
        EquipSheets.Protect(recordSegRow);

        ClearChildren(recordContent);
        // 詳細のページと同じ部品で書く（部品は detailContent に足すので、その間だけ差し替える）
        RectTransform keep = detailContent;
        detailContent = recordContent;
        try
        {
            if (recordPage == 0) BuildAchievements();
            else if (recordPage == 1) BuildStats();
            else BuildStories();
        }
        finally { detailContent = keep; }

        Canvas.ForceUpdateCanvases();
        recordScroll.verticalNormalizedPosition = 1f;
    }

    // ━━━ 実績（2026-11-30。docs/ACHIEVEMENT_PLAN.md §4）：着いた章ごとに、見出し（n/m）とメインの実績の札 ━━━
    //   札：印・名前・ごほうびの印と数・右に「受け取る」（満たしている）／金の印（受け取った）／暗い（まだ）
    //   まだ会っていないボスの名前は「？？？」
    void BuildAchievements()
    {
        int reached = StoryProgress.ReachedChapter;
        var byChapter = new SortedDictionary<int, List<Achievements.Def>>();
        foreach (Achievements.Def d in Achievements.All)
        {
            if (d.chapter > reached) continue;
            if (!byChapter.TryGetValue(d.chapter, out var list)) byChapter[d.chapter] = list = new List<Achievements.Def>();
            list.Add(d);
        }
        foreach (var kv in byChapter)
        {
            int got = 0;
            foreach (Achievements.Def d in kv.Value) if (Achievements.IsClaimed(d)) got++;
            ContinentData c = kv.Value[0].continent;
            AddSectionTitle($"{kv.Key}章　{(c != null ? c.continentName : "")}　{got}/{kv.Value.Count}");
            foreach (Achievements.Def d in kv.Value) AddAchievementRow(d);
        }
    }

    void AddAchievementRow(Achievements.Def d)
    {
        bool claimed = Achievements.IsClaimed(d);
        bool met = claimed || Achievements.IsMet(d);
        bool known = met || d.kind != Achievements.Kind.Boss;
        if (!known)
        {
            EncyclopediaDatabase.EnemyEntry boss = StageInfo.BossOf(d.stage);
            known = boss != null && EncyclopediaDatabase.IsKnown(boss);
        }

        Image row = CreateImage(detailContent, UITheme.PanelSunken, null);
        Pix.Apply(row, Pix.Shape.Well, claimed ? UITheme.PanelSunken : met ? UITheme.Gold : UITheme.PanelSunken); PixFit.Add(row);
        LayoutElement le = row.gameObject.AddComponent<LayoutElement>();
        le.minHeight = le.preferredHeight = 132f;
        RectTransform rr = row.rectTransform;

        Image ic = HomeKit.Picture(rr, PixIcons.Get(Achievements.Icon(d)), "Icon");
        RectTransform ir = ic.rectTransform;
        ir.anchorMin = ir.anchorMax = new Vector2(0f, 0.5f); ir.pivot = new Vector2(0f, 0.5f);
        ir.anchoredPosition = new Vector2(24f, 0f); ir.sizeDelta = new Vector2(68f, 68f);
        if (!met) ic.color = new Color(1f, 1f, 1f, 0.3f);

        // ★ 2026-12-01 ユニーク：「？？？」→（章の踏破の後）ヒント →（満たした後）全文
        string label = d.kind == Achievements.Kind.Unique ? Achievements.UniqueText(d) : known ? Achievements.Title(d) : "？？？";
        TextMeshProUGUI name = CreateText(rr, label, 38f, met ? textColor : subTextColor, TextAlignmentOptions.TopLeft);
        name.fontStyle = FontStyles.Bold;
        Stretch(name.rectTransform, 108f, 62f, 230f, 12f);   // 左・下・右・上
        name.enableAutoSizing = true; name.fontSizeMin = 24f; name.fontSizeMax = 38f;

        // ごほうび：小さな印と数を横に
        RectTransform gifts = HomeKit.HRow(rr, 48f, 18f, TextAnchor.MiddleLeft, 0, 0, "Gifts");
        Stretch(gifts, 108f, 12f, 230f, 72f);
        if (d.kind == Achievements.Kind.Chapter)
        {
            Gift(gifts, "heart", "+" + ChapterClearBonus.HpPerChapter, met);
            Gift(gifts, "mana", "+" + ChapterClearBonus.MpPerChapter, met);
            Gift(gifts, "magic", "+" + ChapterClearBonus.SkillCostPerChapter, met);
            Gift(gifts, "power", "+" + Mathf.RoundToInt(ChapterClearBonus.AttackRatePerChapter * 100f) + "%", met);
        }
        if (d.kind == Achievements.Kind.Unique) Gift(gifts, "book", "+1", met);   // サブストーリー 1 話
        if (d.weaponSlots > 0) Gift(gifts, "sword", "+" + d.weaponSlots, met);
        if (d.medals > 0) Gift(gifts, "medal", "+" + d.medals, met);

        SubStories.Part story = claimed && d.kind == Achievements.Kind.Unique ? StoryOf(d) : null;
        if (story != null)
        {
            // ★ 2026-12-01 受け取ったユニークは「読む」（受け取った順ではなく、表の順で 1 話目から当てる）
            Button read = HomeKit.Button(rr, "読む", HomeKit.Btn.Normal, () => SubStories.Open(story), 30f, "Read");
            RectTransform tr = (RectTransform)read.transform;
            tr.anchorMin = tr.anchorMax = new Vector2(1f, 0.5f); tr.pivot = new Vector2(1f, 0.5f);
            tr.anchoredPosition = new Vector2(-18f, 0f); tr.sizeDelta = new Vector2(196f, 80f);
        }
        else if (claimed)
        {
            Image chk = HomeKit.Picture(rr, PixIcons.Get("check"), "Done");
            RectTransform cr = chk.rectTransform;
            cr.anchorMin = cr.anchorMax = new Vector2(1f, 0.5f); cr.pivot = new Vector2(1f, 0.5f);
            cr.anchoredPosition = new Vector2(-40f, 0f); cr.sizeDelta = new Vector2(56f, 56f);
            chk.color = UITheme.Gold;
        }
        else if (met)
        {
            Button take = HomeKit.Button(rr, "受け取る", HomeKit.Btn.Primary, () =>
            {
                AchievementClaimCard.Show(new List<Achievements.Def> { d }, () => { if (this != null) BuildRecord(); });
            }, 30f, "Take");
            RectTransform tr = (RectTransform)take.transform;
            tr.anchorMin = tr.anchorMax = new Vector2(1f, 0.5f); tr.pivot = new Vector2(1f, 0.5f);
            tr.anchoredPosition = new Vector2(-18f, 0f); tr.sizeDelta = new Vector2(196f, 80f);
        }
    }

    // 受け取ったユニークの札に当てる話：その章の受け取ったユニークのうち、表の順で何番目か
    static SubStories.Part StoryOf(Achievements.Def d)
    {
        int k = 0;
        foreach (Achievements.Def x in Achievements.All)
        {
            if (x.kind != Achievements.Kind.Unique || x.chapter != d.chapter || !Achievements.IsClaimed(x)) continue;
            if (x == d) return SubStories.Get(d.chapter, k);
            k++;
        }
        return null;
    }

    void Gift(RectTransform row, string icon, string text, bool bright)
    {
        RectTransform g = HomeKit.HRow(row, 48f, 4f, TextAnchor.MiddleLeft, 0, 0, "Gift");
        Image i = HomeKit.Picture(g, PixIcons.Get(icon), "Icon");
        HomeKit.Size(i, 38f, 38f);
        if (!bright) i.color = new Color(1f, 1f, 1f, 0.4f);
        TextMeshProUGUI t = HomeKit.Text(g, text, 30f, bright ? UITheme.Good : subTextColor, TextAlignmentOptions.Left, "Num", true);
        HomeKit.Size(t, t.preferredWidth + 2f, 48f);
    }

    void BuildStats()
    {
        AddStatRow(null, "倒した敵", UITheme.FormatNumber(EncyclopediaProgress.TotalKills()));
        AddStatRow(null, "出会った敵の種類", EncyclopediaProgress.GetEncounteredList().Count.ToString());
        AddStatRow(null, "挑戦した回数", UITheme.FormatNumber(StatSum(x => x.attempts)));
        AddStatRow(null, "クリアした回数", UITheme.FormatNumber(StatSum(x => x.clears)));
        AddStatRow(null, "倒れた回数", UITheme.FormatNumber(StatSum(x => x.defeats)));
        AddStatRow(null, "到達した章", StoryProgress.ReachedChapter + "章");
        AddStatRow(null, "クリアした章", StoryProgress.ClearedChapters + "章");
    }

    static int StatSum(Func<StageStats.Entry, int> pick)
    {
        int n = 0;
        foreach (StageStats.Entry x in StageStats.All) if (x != null) n += pick(x);
        return n;
    }

    // 物語：章ごとの見出しと題。見ていない物は「？？？」、題を押すと読む
    void BuildStories()
    {
        int reached = StoryProgress.ReachedChapter;
        int cleared = StoryProgress.ClearedChapters;
        for (int c = 0; c <= reached; c++)
        {
            ContinentData continent = EncyclopediaDatabase.GetContinent(c);
            if (continent == null) continue;
            AddSectionTitle($"{c}章　{continent.continentName}");

            List<LinkData> links = new List<LinkData>();
            foreach (var e in EncyclopediaDatabase.Enemies)
            {
                if (e.chapter != c) continue;
                bool known = EncyclopediaDatabase.IsKnown(e);

                // ボスの言葉（文が入っている敵だけ）
                if (HasWords(e))
                    links.Add(new LinkData
                    {
                        label = known ? $"{e.displayName}の言葉" : "？？？",
                        icon = known ? EnemyBookHero.Icon(e) : null,
                        labelColor = known ? textColor : subTextColor,
                        onClick = known ? () => OpenFromList(() => BuildBossWords(e)) : (Action)null,
                    });

                RecordCount(e, out int have, out int total);
                if (total == 0) continue;
                if (!known) { links.Add(new LinkData { label = "？？？", labelColor = subTextColor }); continue; }
                links.Add(RecordLink(e, $"{e.displayName} {have}/{total}", have, true));
            }

            // ★ 2026-12-01 サブストーリー（ユニークの実績で 1 話ずつ開く）。開いていない話は「？？？」
            if (SubStories.HasChapter(c))
                for (int k = 0; k < SubStories.PartsPerChapter; k++)
                {
                    SubStories.Part part = SubStories.Get(c, k);
                    if (part == null) continue;
                    bool open = SubStories.IsOpen(part);
                    links.Add(new LinkData
                    {
                        label = open ? SubStories.Heading(part) : "？？？",
                        icon = open ? PixIcons.Get("book") : null,
                        labelColor = open ? textColor : subTextColor,
                        onClick = open ? () => SubStories.Open(part) : (Action)null,
                    });
                }

            if (c >= 1)
            {
                int chapter = c;
                bool done = c <= cleared;
                bool ending = c >= 12;
                links.Add(new LinkData
                {
                    label = done ? (ending ? InfoTexts.EndingTitle : InfoTexts.ChapterEndTitle(c)) : "？？？",
                    labelColor = done ? textColor : subTextColor,
                    onClick = done
                        ? () => { if (ending) InfoPanel.Open(InfoTexts.EndingTitle, InfoTexts.Ending); else InfoPanel.Open(InfoTexts.ChapterEndTitle(chapter), InfoTexts.ChapterEnd(chapter)); }
                        : (Action)null,
                });
            }
            AddLinks(links, "―");
        }
    }

    static bool HasWords(EncyclopediaDatabase.EnemyEntry e)
    {
        if (e.profile == null || e.profile.bossDialogue == null) return false;
        foreach (string line in e.profile.bossDialogue)
            if (!string.IsNullOrEmpty(line)) return true;
        return false;
    }

    void BuildBossWords(EncyclopediaDatabase.EnemyEntry e)
    {
        detailTitle.text = "記録";
        AddSectionTitle(e.displayName);
        foreach (string line in e.profile.bossDialogue)
            if (!string.IsNullOrEmpty(line)) AddParagraph(line, 28f, textColor);
    }

    static string Or(string text) => string.IsNullOrEmpty(text) ? "不明" : text;

    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    // 詳細画面：武器
    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    void BuildWeaponDetail(EncyclopediaDatabase.WeaponEntry w)
    {
        EncyclopediaDatabase.MarkSeen(w);
        detailTitle.text = "武器";
        WeaponData d = w.data;
        int rarity = (int)d.rarity;

        // ★ 2026-10-27：名前の下は札の1行（レア度・属性・攻防・遠近・所持）
        AddHeader(WeaponIcon(d), d.weaponName, RarityColor(rarity), $"No.{w.order}");
        RectTransform tags = TagRow();
        DetailKit.Pill(tags, RarityLabel(rarity), HomeKit.RarityColor(rarity), Color.white);
        DetailKit.Pill(tags, ElementLabel(d.element), new Color(0.45f, 0.5f, 0.45f), Color.white);
        DetailKit.Pill(tags, d.weaponType == WeaponType.Attack ? "攻" : "防", d.weaponType == WeaponType.Attack ? new Color(0.8f, 0.38f, 0.2f) : new Color(0.25f, 0.5f, 0.72f), Color.white);
        DetailKit.Pill(tags, MoveTypeLabel(d.moveType), new Color(0.55f, 0.42f, 0.3f), Color.white);
        if (EncyclopediaDatabase.IsOwned(d)) DetailKit.Pill(tags, "所持", new Color(0.2f, 0.55f, 0.28f), Color.white);

        if (!string.IsNullOrEmpty(d.description))
            AddNote(StoryText.ItemText(d.description));

        AddObtainSections(w.droppedBy, w.dropStages, w.inShop);

        AddSectionTitle("使う敵");
        AddFaceLinks(w.usedBy);
    }

    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    // 詳細画面：スキル
    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    void BuildSkillDetail(EncyclopediaDatabase.SkillEntry s)
    {
        EncyclopediaDatabase.MarkSeen(s);
        detailTitle.text = "スキル";
        SkillData d = s.data;

        // ★ 2026-10-27：名前の下は札の1行（レア度・MP・CT・コスト・所持）
        AddHeader(d.iconSprite, d.skillName, RarityColor(d.rarity), $"No.{s.order}");
        RectTransform tags = TagRow();
        DetailKit.Pill(tags, RarityLabel(d.rarity), HomeKit.RarityColor(d.rarity), Color.white);
        DetailKit.Pill(tags, $"MP {d.mpCost}", new Color(0.24f, 0.43f, 0.78f), Color.white);
        DetailKit.Pill(tags, $"CT {d.cooldown:0.#}秒", new Color(0.43f, 0.35f, 0.66f), Color.white);
        DetailKit.Pill(tags, $"コスト {d.skillCost}", new Color(0.55f, 0.42f, 0.3f), Color.white);
        if (EncyclopediaDatabase.IsOwned(d)) DetailKit.Pill(tags, "所持", new Color(0.2f, 0.55f, 0.28f), Color.white);

        if (!string.IsNullOrEmpty(d.description))
            AddNote(StoryText.ItemText(d.description));

        AddObtainSections(s.droppedBy, s.dropStages, s.inShop);

        AddSectionTitle("使う敵");
        AddFaceLinks(s.usedBy);
    }

    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    // 詳細画面：アクセサリ（2026-11-26）
    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    void BuildAccessoryDetail(EncyclopediaDatabase.AccessoryEntry a)
    {
        EncyclopediaDatabase.MarkSeen(a);
        detailTitle.text = "アクセサリ";
        AccessoryData d = a.data;

        AddHeader(d.iconSprite, d.accessoryName, RarityColor(d.rarity), $"No.{a.order}");
        RectTransform tags = TagRow();
        DetailKit.Pill(tags, RarityLabel(d.rarity), HomeKit.RarityColor(d.rarity), Color.white);
        var main = HomeKinds.AccessoryMain(d, 1);
        if (!string.IsNullOrEmpty(main.value))
            DetailKit.Pill(tags, $"{main.label} {main.value}", new Color(0.55f, 0.42f, 0.3f), Color.white);
        if (EncyclopediaDatabase.IsOwned(d)) DetailKit.Pill(tags, "所持", new Color(0.2f, 0.55f, 0.28f), Color.white);

        if (!string.IsNullOrEmpty(d.description))
            AddNote(StoryText.ItemText(d.description));

        AddObtainSections(a.heldBy, a.stages, a.inShop);
    }

    // 武器・スキル・アクセサリ共通：入手方法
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
        {
            // ★ 2026-11-28 ステージと同じ形の行（袋の印・「店」）
            // ★ 2026-12-07 押すと店へ（ステージの行と同じく、図鑑から行き先へ 1 回で飛べる）
            Action toShop = null;
            if (FeatureUnlock.IsOpen(FeatureUnlock.Feature.Shop) && HomeSceneManager.Instance != null)
                toShop = () => HomeSceneManager.Instance.SwitchTab(HomeTab.Shop);
            AddLinks(new List<LinkData> { new LinkData { label = "店", icon = PixIcons.Get("bag"), labelColor = textColor, onClick = toShop } }, "―");
        }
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
            icon = known ? EnemyBookHero.Icon(e) : null,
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

    LinkData ItemLink(AccessoryData a)
    {
        var entry = EncyclopediaDatabase.GetAccessory(a);
        bool known = EncyclopediaDatabase.IsKnown(entry);
        return new LinkData
        {
            label = known ? a.accessoryName : "？？？",
            icon = known ? a.iconSprite : null,
            labelColor = known ? RarityColor(a.rarity) : subTextColor,
            onClick = known ? () => OpenAccessory(a) : (Action)null,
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
        // ★ 2026-11-28 左に大きな絵の窓（縁＝名前の色＝レア度）、右に 名前・番号・札の行（札は名前の下に左ぞろえ）
        RectTransform row = CreateRect("Header", detailContent);
        HorizontalLayoutGroup h = row.gameObject.AddComponent<HorizontalLayoutGroup>();
        h.spacing = 24f;
        h.childAlignment = TextAnchor.MiddleLeft;
        h.childControlWidth = h.childControlHeight = true;
        h.childForceExpandWidth = h.childForceExpandHeight = false;

        Image iconBg = CreateImage(row, Color.white, null);
        Pix.Apply(iconBg, Pix.Shape.Slot, boss ? new Color(0.85f, 0.3f, 0.25f) : titleColor);
        PixFit.Add(iconBg);
        LayoutElement iconLayout = iconBg.gameObject.AddComponent<LayoutElement>();
        iconLayout.minWidth = iconLayout.preferredWidth = 220f;
        iconLayout.minHeight = iconLayout.preferredHeight = 220f;

        if (icon != null)
        {
            Image iconImg = CreateImage(iconBg.rectTransform, Color.white, icon);
            iconImg.preserveAspect = true;
            IconTilt.Attach(iconImg);
            Stretch(iconImg.rectTransform, 22f, 22f, 22f, 22f);
            StoryIcon.Apply(iconImg, iconTone);
        }

        RectTransform texts = CreateRect("Texts", row);
        VerticalLayoutGroup v = texts.gameObject.AddComponent<VerticalLayoutGroup>();
        v.spacing = 10f;
        v.childAlignment = TextAnchor.MiddleLeft;
        v.childControlWidth = v.childControlHeight = true;
        v.childForceExpandWidth = true;
        v.childForceExpandHeight = false;
        LayoutElement textsLayout = texts.gameObject.AddComponent<LayoutElement>();
        textsLayout.flexibleWidth = 1f;

        TextMeshProUGUI nameText = CreateText(texts, title, 46f, textColor, TextAlignmentOptions.Left);   // 名前は読める色（レア度は窓の縁と札で）
        nameText.fontStyle = FontStyles.Bold;
        nameText.enableAutoSizing = true; nameText.fontSizeMin = 28f; nameText.fontSizeMax = 46f;
        CreateText(texts, subtitle, 26f, subTextColor, TextAlignmentOptions.Left);
        headerTexts = texts;
    }

    RectTransform headerTexts;   // ★ 2026-11-28 札の行は名前の下へ（AddHeader の右側）
    RectTransform TagRow(float spacing = 8f) => DetailKit.Row(headerTexts != null ? headerTexts : detailContent, 48f, spacing, TextAnchor.MiddleLeft);

    // 説明の文（暗い窓の中）
    void AddNote(string text)
    {
        Image box = CreateImage(detailContent, Color.white, null);
        Pix.Apply(box, Pix.Shape.Well, UITheme.PanelSunken);
        PixFit.Add(box);
        VerticalLayoutGroup v = box.gameObject.AddComponent<VerticalLayoutGroup>();
        v.padding = new RectOffset(24, 24, 18, 18);
        v.childControlWidth = v.childControlHeight = true;
        v.childForceExpandWidth = true; v.childForceExpandHeight = false;
        CreateText(box.rectTransform, text, 28f, textColor, TextAlignmentOptions.Left);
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
        DetailKit.Section(detailContent, title);   // ★ 2026-11-28 装備の詳細の紙と同じ見出し（金の字＋線）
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
        grid.cellSize = new Vector2(444f, 92f);   // ★ 2026-12-27 右の札の端が切れていた
        grid.spacing = new Vector2(12f, 12f);
        grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
        grid.constraintCount = 2;

        foreach (LinkData link in links)
        {
            Button b = CreateButton(gridRect, "", 28f, link.onClick);
            SetButtonColors(b, link.onClick != null ? cellColor : unknownColor, textColor);
            if (!book)
            {
                Image bi = b.targetGraphic as Image;   // ★ 2026-11-28 ドットの札
                Pix.Apply(bi, link.onClick != null ? Pix.Shape.Raised : Pix.Shape.Well, link.onClick != null ? HomeKit.Card : UITheme.PanelSunken);
                PixFit.Add(bi);
            }
            Sprite strip = book ? UIArt.Get("Paper/strip") : null;
            if (strip != null)
            {
                Image si = b.targetGraphic as Image;
                si.sprite = strip; si.type = Image.Type.Sliced; si.pixelsPerUnitMultiplier = 0.4f;
                si.color = link.onClick != null ? Color.white : UITheme.Dim;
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
                Image arrow = CreateImage(bRect, UITheme.SubText, PixIcons.Get("right"));
                arrow.preserveAspect = true;
                RectTransform ar = arrow.rectTransform;
                ar.anchorMin = ar.anchorMax = new Vector2(1f, 0.5f); ar.pivot = new Vector2(1f, 0.5f);
                ar.anchoredPosition = new Vector2(-14f, 0f); ar.sizeDelta = new Vector2(30f, 30f);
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
    const float BookTop = 104f;   // 本のページの上の端（その上に 1 段目：戻る＋しおり）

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
        if (EncyclopediaDatabase.IsNew(e)) NewDot(r);
    }

    void CreateFrameCell(int number, bool isKnown, Sprite icon, string name, int rarity, bool owned, Action onClick, bool isNew)
    {
        Button b = CreateCardButton(isKnown ? onClick : null);
        RectTransform r = (RectTransform)b.transform;
        GameObject card = SkillFrameCard.Create(r, icon, name, rarity, isKnown, isKnown && owned ? "所持" : null);
        Stretch((RectTransform)card.transform, 0f, 0f, 0f, 0f);
        TextMeshProUGUI no = CreateText(r, $"No.{number}", 20f, UITheme.LightText, TextAlignmentOptions.TopLeft);
        TextOutline.Set(no, 0.3f, new Color32(20, 10, 5, 255));
        Stretch(no.rectTransform, 8f, 0f, 0f, 4f);
        if (isNew) NewDot(r);
    }

    // 「NEW」の札（見つけたけれど、まだ図鑑で見ていない物）
    void NewDot(RectTransform r)
    {
        Image tag = CreateImage(r, newBadgeColor, GeneratedSprites.RoundedRect);
        tag.type = Image.Type.Sliced;
        RectTransform d = tag.rectTransform;
        d.anchorMin = d.anchorMax = new Vector2(1f, 1f);
        d.pivot = new Vector2(1f, 1f);
        d.anchoredPosition = new Vector2(-4f, -4f);
        d.sizeDelta = new Vector2(72f, 32f);
        TextMeshProUGUI t = CreateText(d, "NEW", 20f, Color.white, TextAlignmentOptions.Center);
        t.fontStyle = FontStyles.Bold;
        Stretch(t.rectTransform, 0f, 0f, 0f, 0f);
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
        Image back = CreateImage(frame, UITheme.FillSunken, null);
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
        TextMeshProUGUI pt = CreateText(frame, plate, 26f, UITheme.SubText, TextAlignmentOptions.Center);
        pt.fontStyle = FontStyles.Bold;
        pt.enableAutoSizing = true; pt.fontSizeMin = 12f; pt.fontSizeMax = UITheme.Readable(26f);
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
            else { Pix.Apply(bg, known ? Pix.Shape.Raised : Pix.Shape.Well, known ? HomeKit.Card : UITheme.PanelSunken); PixFit.Add(bg); }   // ★ 2026-11-28 ドットの札
            // 窓（上の方）に顔
            Image back = CreateImage(r, UITheme.FillSunken, null);
            Anchor(back.rectTransform, Rect.MinMaxRect(0.17f, 0.32f, 0.82f, 0.85f));
            if (known && EnemyBookHero.Icon(e) != null)
            {
                Image face = CreateImage(r, Color.white, EnemyBookHero.Icon(e));
                face.preserveAspect = true;
                StoryIcon.Apply(face, EnemyBookHero.Tone(e));
                Anchor(face.rectTransform, Rect.MinMaxRect(0.21f, 0.35f, 0.78f, 0.82f));
            }
            else
            {
                TextMeshProUGUI q = CreateText(r, "？", 50f, UITheme.Dim, TextAlignmentOptions.Center);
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
            n.enableAutoSizing = true; n.fontSizeMin = 12f; n.fontSizeMax = UITheme.Readable(20f);
            Anchor(n.rectTransform, Rect.MinMaxRect(0.12f, 0.07f, 0.88f, 0.23f));
        }
    }

    void AddStatRow(string icon, string label, string value)
    {
        Image row = CreateImage(detailContent, UITheme.PanelSunken, null);
        Pix.Apply(row, Pix.Shape.Well, UITheme.PanelSunken); PixFit.Add(row);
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
            Image env = CreateImage(row, UITheme.Dim, PixIcons.Get("lock"));
            env.preserveAspect = true;
            RectTransform er = env.rectTransform;
            er.anchorMin = new Vector2(0f, 0f); er.anchorMax = new Vector2(0f, 1f); er.pivot = new Vector2(0f, 0.5f);
            er.anchoredPosition = new Vector2(10f, 0f); er.sizeDelta = new Vector2(220f, 0f);
            TextMeshProUGUI t = CreateText(row, title + "\n" + body, 26f, subTextColor, TextAlignmentOptions.MidlineLeft);
            Stretch(t.rectTransform, 250f, 0f, 10f, 0f);
            return;
        }
        Image box = CreateImage(detailContent, UITheme.Panel, null);
        Pix.Apply(box, Pix.Shape.Frame, UITheme.Panel); PixFit.Add(box);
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

    static Color RarityColor(int r) => HomeKit.RarityColor(r);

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
        if (font != null) { t.font = font; if (font.material != null) t.fontSharedMaterial = font.material; }   // ★ 2026-11-28 ほかの画面と同じマテリアル（無いと字が太く見えた）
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
