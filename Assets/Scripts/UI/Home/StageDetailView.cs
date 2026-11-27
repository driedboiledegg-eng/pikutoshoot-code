using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections.Generic;

// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
// ★ 挑戦前のステージ詳細画面
//
// 【前の問題】
//  敵の名前が縦に並ぶだけで、どんな場所なのか、何が手に入るのかが
//  分からなかった。画像の枠も空のままだった。
//
// 【直した点】
//  ・ステージの絵と説明文を上に置いた
//  ・「出現する敵」と「手に入るもの」を分けて並べた
//  ・まだ会ったことのない敵や、見たことのない武器・スキルは
//    図鑑と同じ判定で「？」にする
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
public class StageDetailView : MonoBehaviour
{
    const float PanelWidth = 950f;

    StageSelectManager owner;
    bool built;

    Image stageFrame;
    Image stageImage;
    TextMeshProUGUI titleText;
    TextMeshProUGUI descriptionText;
    TextMeshProUGUI enemyHeader;
    TextMeshProUGUI dropHeader;
    RectTransform enemyGrid;
    RectTransform dropGrid;

    readonly List<GameObject> spawned = new List<GameObject>();

    public static StageDetailView Attach(GameObject panel, StageSelectManager owner)
    {
        if (panel == null) return null;

        StageDetailView view = panel.GetComponent<StageDetailView>();
        if (view == null) view = panel.AddComponent<StageDetailView>();

        view.owner = owner;
        view.Build();
        return view;
    }

    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    // 枠組みを1回だけ組み立てる
    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    void Build()
    {
        if (built) return;
        built = true;

        RectTransform root = (RectTransform)transform;
        UITheme.MakePanel(gameObject, UITheme.Panel);

        // 見出し（シーンのテキストをそのまま使う）
        titleText = Find<TextMeshProUGUI>("DetailStageName");
        if (titleText == null)
            titleText = UITheme.NewText(root, "", 44f, UITheme.Text,
                TextAlignmentOptions.Left, "DetailStageName");
        UITheme.StyleText(titleText, 44f, UITheme.Text, TextAlignmentOptions.Left);
        UITheme.PlaceTopLeft(titleText.rectTransform, 32f, 22f, 640f, 62f);

        // 閉じるボタン（右上）
        Button close = Find<Button>("CloseDetailButton");
        if (close != null)
        {
            UITheme.StyleButton(close, UITheme.PanelRaised, UITheme.Text, 34f);
            UITheme.PlaceTopRight((RectTransform)close.transform, 26f, 22f, 84f, 84f);
        }

        // ステージの絵
        stageFrame = UITheme.NewPanel(root, UITheme.PanelSunken, "StageFrame");
        UITheme.PlaceTopStretch(stageFrame.rectTransform, 30f, 104f, 320f);

        stageImage = Find<Image>("DetailStageImage");
        if (stageImage == null)
            stageImage = UITheme.NewPanel(root, Color.white, "DetailStageImage");
        stageImage.transform.SetParent(stageFrame.rectTransform, false);
        stageImage.sprite = null;
        stageImage.type = Image.Type.Simple;
        stageImage.preserveAspect = true;
        UITheme.Inset(stageImage.rectTransform, 6f, 6f, 6f, 6f);

        // 説明文
        descriptionText = UITheme.NewText(root, "", 23f, UITheme.SubText,
            TextAlignmentOptions.TopLeft, "Description");
        descriptionText.textWrappingMode = TextWrappingModes.Normal;
        descriptionText.enableAutoSizing = true;
        descriptionText.fontSizeMin = 17f;
        descriptionText.fontSizeMax = 23f;
        UITheme.PlaceTopStretch(descriptionText.rectTransform, 34f, 436f, 92f);

        // 出現する敵
        enemyHeader = UITheme.NewText(root, "出現する敵", 28f, UITheme.Text,
            TextAlignmentOptions.Left, "EnemyHeader");
        UITheme.PlaceTopLeft(enemyHeader.rectTransform, 32f, 538f, 600f, 42f);

        enemyGrid = NewGrid(root, "EnemyGrid", 584f, 258f, 4,
            new Vector2(214f, 120f));

        // 手に入るもの
        dropHeader = UITheme.NewText(root, "手に入るもの", 28f, UITheme.Text,
            TextAlignmentOptions.Left, "DropHeader");
        UITheme.PlaceTopLeft(dropHeader.rectTransform, 32f, 862f, 600f, 42f);

        dropGrid = NewGrid(root, "DropGrid", 908f, 282f, 5,
            new Vector2(168f, 200f));

        // 挑戦ボタン（下に固定）
        Button challenge = Find<Button>("ChallengeButton");
        if (challenge != null)
        {
            UITheme.StyleButton(challenge, UITheme.Accent, Color.white, 38f, "挑戦する");
            UITheme.PlaceBottomStretch(
                (RectTransform)challenge.transform, 120f, 26f, 110f);
        }

        // もう使わない古い敵リストは隠す
        Transform oldScroll = transform.Find("StageScrollView");
        if (oldScroll != null) oldScroll.gameObject.SetActive(false);
        ApplyContractArt(root, challenge, close);
        descriptionText.gameObject.SetActive(false);   // ★ 2026-11-26 依頼の文は無くした
        if (challenge != null) AddEquipButton(root, challenge);

        // ★ 2026-10-29：敵・手に入る物が多い時に枠からはみ出ていたので、枠の中でスクロールできるようにする
        enemyScroll = Scrollify(enemyGrid, false);
        dropScroll = Scrollify(dropGrid, contractLayout);   // 書類の並びでは、手に入る物は横に 1 列
    }

    ScrollRect enemyScroll, dropScroll;

    // ★ 2026-11-26 「装備」：挑戦するの左。装備の画面を上に重ねて開き、戻るとこの詳細に帰る
    Button equipButton;

    void AddEquipButton(RectTransform root, Button challenge)
    {
        const float width = 190f, gap = 16f;
        RectTransform c = (RectTransform)challenge.transform;
        float y = c.anchoredPosition.y, h = c.sizeDelta.y;
        float side = contractLayout ? 130f : 120f;
        UITheme.PlaceBottomStretch(c, side, y, h);
        c.offsetMin = new Vector2(side + width + gap, c.offsetMin.y);

        RectTransform rt = UITheme.NewRect("EquipButton", root);
        rt.gameObject.AddComponent<Image>();
        equipButton = rt.gameObject.AddComponent<Button>();
        TextMeshProUGUI label = UITheme.NewText(rt, "装備", 34f, UITheme.Text, TextAlignmentOptions.Center);
        UITheme.Stretch(label.rectTransform);
        UITheme.StyleButton(equipButton, UITheme.PanelRaised, UITheme.Text, 34f, "装備");
        rt.anchorMin = rt.anchorMax = new Vector2(0f, 0f);
        rt.pivot = new Vector2(0f, 0f);
        rt.anchoredPosition = new Vector2(side, y);
        rt.sizeDelta = new Vector2(width, h);
        rt.SetAsLastSibling();
        equipButton.onClick.AddListener(OpenEquip);
    }

    void OpenEquip()
    {
        EquipmentPanelUI equip = FindObjectOfType<EquipmentPanelUI>(true);
        if (equip == null || equip.equipmentPanel == null) return;
        equip.equipmentPanel.transform.SetAsLastSibling();   // マップの画面より上に出す
        equip.OpenPanel();
    }

    // 一覧（Grid）を、同じ場所・大きさのスクロールの枠に入れる。一覧は中身の高さに合わせて伸びる
    static ScrollRect Scrollify(RectTransform grid, bool sideways)
    {
        if (grid == null) return null;
        RectTransform view = UITheme.NewRect(grid.name + "Scroll", grid.parent);
        view.SetSiblingIndex(grid.GetSiblingIndex());
        view.anchorMin = grid.anchorMin; view.anchorMax = grid.anchorMax; view.pivot = grid.pivot;
        view.anchoredPosition = grid.anchoredPosition; view.sizeDelta = grid.sizeDelta;
        Image hit = view.gameObject.AddComponent<Image>();
        hit.color = new Color(1f, 1f, 1f, 0f);   // 指で引っぱれるように（見えない）
        view.gameObject.AddComponent<RectMask2D>();

        grid.SetParent(view, false);
        ContentSizeFitter fit = grid.gameObject.AddComponent<ContentSizeFitter>();
        if (sideways)
        {
            grid.anchorMin = new Vector2(0f, 0f); grid.anchorMax = new Vector2(0f, 1f); grid.pivot = new Vector2(0f, 0.5f);
            grid.anchoredPosition = Vector2.zero; grid.sizeDelta = Vector2.zero;
            fit.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
        }
        else
        {
            grid.anchorMin = new Vector2(0f, 1f); grid.anchorMax = new Vector2(1f, 1f); grid.pivot = new Vector2(0.5f, 1f);
            grid.anchoredPosition = Vector2.zero; grid.sizeDelta = Vector2.zero;
            fit.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
        }

        ScrollRect sr = view.gameObject.AddComponent<ScrollRect>();
        sr.viewport = view; sr.content = grid;
        sr.horizontal = sideways; sr.vertical = !sideways;
        sr.movementType = ScrollRect.MovementType.Clamped;
        sr.scrollSensitivity = 30f;
        return sr;
    }

    // ★ 2026-10-23：依頼の書類の絵（生成AI、UI/Docs）に合わせて並べ直す（2回目）
    //   ・ステージの絵を大きく
    //   ・「出現する敵」「手に入るもの」はタブで切り替え（同じ場所に出す）
    //   ・見出しの飾りの線に文字が重なっていたので、線は使わない
    //   ・挑戦するボタンは紙の下（封蝋とリボンの外）
    //   ・閉じるボタンは紙の右上の角に大きく（暗い丸の上に×）
    Button enemyTab, dropTab;
    Image enemyBack, dropBack;
    bool contractLayout;                 // 書類の絵の並び（2026-11-22：手に入る物を上に大きく、敵は下。タブはやめた）
    TextMeshProUGUI dropCountText;       // 「持っている数／全部」
    static readonly Color Ink = new Color(0.27f, 0.16f, 0.08f);
    static readonly Color Gold = new Color(1f, 0.82f, 0.3f);

    void ApplyContractArt(RectTransform root, Button challenge, Button close)
    {
        Sprite sheet = UIArt.Get("Docs/contract_sheet");
        if (sheet == null) return;
        contractLayout = true;
        Image bg = root.GetComponent<Image>();
        if (bg != null) { bg.sprite = sheet; bg.type = Image.Type.Simple; bg.color = Color.white; bg.preserveAspect = false; }

        // 書類は 950x1400。上の飾りは 120 まで、下の 23%（1075 から）はリボンと封蝋
        const float side = 96f;
        // ステージ名：絵の上の端に、見出しの帯（Kit/ribbon_heading）をかけて書く
        Sprite ribbon = UIArt.Get("Kit/ribbon_heading");
        Transform rb = root.Find("TitleRibbon");
        Image ribbonImg = rb != null ? rb.GetComponent<Image>() : (ribbon != null ? UIArt.Icon(root, ribbon, "TitleRibbon") : null);
        if (ribbonImg != null)
        {
            ribbonImg.type = Image.Type.Sliced; ribbonImg.pixelsPerUnitMultiplier = 0.25f; ribbonImg.preserveAspect = false;
            UITheme.PlaceTopStretch(ribbonImg.rectTransform, side + 110f, 118f, 96f);
        }
        UITheme.PlaceTopStretch(titleText.rectTransform, side + 150f, 126f, 74f);
        titleText.alignment = TextAlignmentOptions.Center;
        titleText.enableAutoSizing = true; titleText.fontSizeMin = 30f; titleText.fontSizeMax = 50f;
        titleText.fontStyle = FontStyles.Bold;
        titleText.color = ribbonImg != null ? UITheme.LightText : new Color(0.3f, 0.12f, 0.06f);
        TextOutline.Set(titleText, 0.2f, new Color32(50, 14, 8, 255));

        if (close != null)
        {
            Image ci = close.targetGraphic as Image;
            if (ci != null)
            {
                ci.sprite = GeneratedSprites.Circle; ci.type = Image.Type.Simple; ci.preserveAspect = true;
                ci.color = new Color(0.16f, 0.09f, 0.05f, 0.92f);
            }
            close.transition = Selectable.Transition.ColorTint;
            ColorBlock c = close.colors; c.normalColor = c.selectedColor = Color.white; c.pressedColor = new Color(0.7f, 0.7f, 0.7f); close.colors = c;
            foreach (TextMeshProUGUI t in close.GetComponentsInChildren<TextMeshProUGUI>(true)) t.gameObject.SetActive(false);
            Transform xt = close.transform.Find("X");
            Sprite x = UIArt.Get("Kit/close");
            if (xt == null && x != null)
            {
                Image xi = UIArt.Icon(close.transform, x, "X");
                UITheme.Inset(xi.rectTransform, 14f, 14f, 14f, 14f);
            }
            UITheme.PlaceTopRight((RectTransform)close.transform, 18f, 22f, 112f, 112f);
            close.transform.SetAsLastSibling();
        }

        // 絵：枠なしで大きく（帯の下から）
        stageFrame.sprite = null; stageFrame.color = new Color(1f, 1f, 1f, 0f);
        UITheme.PlaceTopStretch(stageFrame.rectTransform, side - 20f, 150f, 318f);
        stageImage.preserveAspect = true;
        UITheme.Inset(stageImage.rectTransform, 0f, 0f, 0f, 0f);
        if (ribbonImg != null) ribbonImg.transform.SetAsLastSibling();   // 帯は絵の上の端に重ねる
        titleText.transform.SetAsLastSibling();

        // ★ 2026-11-22：手に入る物を、依頼の文より上・大きく（絵のすぐ下に横 1 列。持っていない物から並ぶ）
        //   上から：絵 150〜468 ／ 見出し 474 ／ 手に入る物 518〜718 ／ 見出し 730 ／ 敵 770〜1072（依頼の文は 2026-11-26 に無くした）
        StyleHeader(dropHeader, side, 474f, 34f);
        dropCountText = UITheme.NewText(root, "", 30f, Ink, TextAlignmentOptions.Right, "DropCount");
        dropCountText.fontStyle = FontStyles.Bold;
        UITheme.PlaceTopRight(dropCountText.rectTransform, side + 12f, 474f, 220f, 42f);
        dropBack = PlaceGrid(root, dropGrid, "DropGridBack", 518f, 200f, side, new Vector2(164f, 164f), 1);
        GridLayoutGroup dg = dropGrid.GetComponent<GridLayoutGroup>();
        if (dg != null)
        {
            dg.constraint = GridLayoutGroup.Constraint.FixedRowCount; dg.constraintCount = 1;
            dg.childAlignment = TextAnchor.MiddleLeft;
            dg.padding = new RectOffset(18, 18, 18, 18); dg.spacing = new Vector2(12f, 0f);
        }

        UITheme.PlaceTopStretch(descriptionText.rectTransform, side + 10f, 722f, 46f);
        descriptionText.fontSizeMax = 22f; descriptionText.fontSizeMin = 15f;
        descriptionText.alignment = TextAlignmentOptions.Center;
        descriptionText.color = new Color(Ink.r, Ink.g, Ink.b, 0.85f);

        StyleHeader(enemyHeader, side, 730f, 28f);
        // 敵の札は横長（縦横 2.7）なので2列
        enemyBack = PlaceGrid(root, enemyGrid, "EnemyGridBack", 770f, 302f, side, new Vector2(352f, 130f), 2);

        if (challenge != null)
        {
            UITheme.PlaceBottomStretch((RectTransform)challenge.transform, 230f, -118f, 104f);
            challenge.transform.SetAsLastSibling();
        }
    }

    static void StyleHeader(TextMeshProUGUI t, float side, float y, float size)
    {
        if (t == null) return;
        t.gameObject.SetActive(true);
        t.fontSize = size; t.fontStyle = FontStyles.Bold; t.color = Ink;
        t.alignment = TextAlignmentOptions.Left;
        UITheme.PlaceTopLeft(t.rectTransform, side + 12f, y, 480f, 42f);
    }

    Button NewTab(RectTransform root, string name, float side, int index)
    {
        Transform t = root.Find(name);
        if (t != null) return t.GetComponent<Button>();
        RectTransform rt = UITheme.NewRect(name, root);
        rt.gameObject.AddComponent<Image>();
        Button b = rt.gameObject.AddComponent<Button>();
        TextMeshProUGUI label = UITheme.NewText(rt, "", 28f, UITheme.Text, TextAlignmentOptions.Center, "Label");
        UITheme.Stretch(label.rectTransform);
        // 左右に半分ずつ
        rt.anchorMin = new Vector2(index == 0 ? 0f : 0.5f, 1f);
        rt.anchorMax = new Vector2(index == 0 ? 0.5f : 1f, 1f);
        rt.pivot = new Vector2(0.5f, 1f);
        rt.offsetMin = new Vector2(index == 0 ? side : 6f, 0f);
        rt.offsetMax = new Vector2(index == 0 ? -6f : -side, 0f);
        rt.anchoredPosition = new Vector2(rt.anchoredPosition.x, -700f);
        rt.sizeDelta = new Vector2(rt.sizeDelta.x, 64f);
        b.onClick.AddListener(() => SelectTab(index));
        return b;
    }

    void SetTabLabel(Button tab, string text)
    {
        TextMeshProUGUI l = tab.GetComponentInChildren<TextMeshProUGUI>(true);
        if (l != null) l.text = text;
    }

    void SelectTab(int index)
    {
        if (enemyTab == null || dropTab == null) return;
        bool enemies = index == 0;
        if (enemyScroll != null) enemyScroll.gameObject.SetActive(enemies);
        if (dropScroll != null) dropScroll.gameObject.SetActive(!enemies);
        enemyGrid.gameObject.SetActive(enemies);
        if (enemyBack != null) enemyBack.gameObject.SetActive(enemies);
        dropGrid.gameObject.SetActive(!enemies);
        if (dropBack != null) dropBack.gameObject.SetActive(!enemies);
        StyleTab(enemyTab, enemies);
        StyleTab(dropTab, !enemies);
    }

    // ★ 栞の形のタブ（UI/Paper/tab_on・tab_off）。黄色一色の箱だったのを、ほかの画面のタブとそろえる
    static void StyleTab(Button tab, bool selected)
    {
        Image img = tab.GetComponent<Image>();
        if (img != null) tab.targetGraphic = img;
        tab.transition = Selectable.Transition.ColorTint;
        UIArt.Tab(tab, selected);
        TextMeshProUGUI l = tab.GetComponentInChildren<TextMeshProUGUI>(true);
        if (l != null)
        {
            l.fontSize = selected ? 28f : 25f;
            l.fontStyle = selected ? FontStyles.Bold : FontStyles.Normal;
            l.alignment = TextAlignmentOptions.Center;
        }
        RectTransform rt = (RectTransform)tab.transform;
        rt.localScale = Vector3.one * (selected ? 1f : 0.94f);
    }

    Image PlaceGrid(RectTransform root, RectTransform grid, string backName, float y, float h, float side, Vector2 cell, int columns)
    {
        UITheme.PlaceTopStretch(grid, side, y, h);
        GridLayoutGroup g = grid.GetComponent<GridLayoutGroup>();
        if (g != null) { g.cellSize = cell; g.padding = new RectOffset(16, 16, 16, 16); g.spacing = new Vector2(8f, 8f); g.childAlignment = TextAnchor.UpperCenter; g.constraintCount = columns; }
        Transform back = root.Find(backName);
        if (back == null) return null;
        UITheme.PlaceTopStretch((RectTransform)back, side, y, h);
        Image bi = back.GetComponent<Image>();
        Sprite box = UIArt.Get("Docs/contract_list");
        if (bi != null && box != null) { bi.sprite = box; bi.type = Image.Type.Sliced; bi.pixelsPerUnitMultiplier = 0.35f; bi.color = Color.white; }
        return bi;
    }

    RectTransform NewGrid(RectTransform root, string name, float y, float height,
        int columns, Vector2 cell)
    {
        Image back = UITheme.NewPanel(root, UITheme.PanelSunken, name + "Back");
        UITheme.PlaceTopStretch(back.rectTransform, 30f, y, height);

        RectTransform grid = UITheme.NewRect(name, root);
        UITheme.PlaceTopStretch(grid, 30f, y, height);

        GridLayoutGroup layout = grid.gameObject.AddComponent<GridLayoutGroup>();
        layout.padding = new RectOffset(12, 12, 12, 12);
        layout.spacing = new Vector2(10f, 10f);
        layout.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
        layout.constraintCount = columns;
        layout.childAlignment = TextAnchor.UpperLeft;
        layout.cellSize = cell;

        return grid;
    }

    T Find<T>(string name) where T : Component
    {
        Transform t = transform.Find(name);
        return t != null ? t.GetComponent<T>() : null;
    }

    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    // 中身を入れ替える
    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    public void Show(StageData stage)
    {
        Build();
        if (stage == null) return;

        // 図鑑の情報を最新にしてから「？」の判定をする
        EncyclopediaDatabase.Build();

        // ★ 2026-11-26 番号と名前
        int number = owner != null ? owner.StageNumber(stage) : 0;
        if (titleText != null) titleText.text = number > 0 ? $"{number}　{stage.stageName}" : stage.stageName;
        if (equipButton != null) equipButton.gameObject.SetActive(StoryProgress.TutorialDone);   // 0 章の案内の間は出さない

        if (stageImage != null)
        {
            stageImage.sprite = stage.stageImage;
            stageImage.enabled = stage.stageImage != null;
        }

        if (descriptionText != null)
            descriptionText.text = string.IsNullOrEmpty(stage.description)
                ? "このあたりの話は、まだ分かっていない。"
                : stage.description;

        foreach (GameObject obj in spawned)
            if (obj != null) { obj.SetActive(false); Destroy(obj); }
        spawned.Clear();

        List<EncyclopediaDatabase.EnemyEntry> enemies = BuildEnemyList(stage,
            out List<int> counts);

        if (enemyHeader != null)
            enemyHeader.text = contractLayout ? $"出現する敵　{enemies.Count}" : $"出現する敵　{enemies.Count}種";

        for (int i = 0; i < enemies.Count; i++)
        {
            EncyclopediaDatabase.EnemyEntry en = enemies[i];
            bool known = EncyclopediaDatabase.IsKnown(en);
            GameObject card = CreateEnemyCard(en, counts[i]);
            AddTip(card, () => EnemyTip(en, known));   // ★ 長押しで中身
            spawned.Add(card);
        }

        if (enemies.Count == 0)
            spawned.Add(CreateEmptyNote(enemyGrid, "情報なし"));

        int dropCount = BuildDropList(stage);
        if (dropHeader != null)
            dropHeader.text = contractLayout ? "手に入るもの" : dropCount > 0
                ? $"手に入るもの　{dropCount}種" : "手に入るもの";
        if (dropCountText != null)
        {
            // 持っている数／全部。そろったら金色
            dropCountText.text = dropCount > 0 ? $"{ownedCount}/{dropCount}" : "";
            dropCountText.color = ownedCount >= dropCount ? new Color(0.72f, 0.5f, 0.05f) : Ink;
        }

        if (dropCount == 0)
            spawned.Add(CreateEmptyNote(dropGrid, "手に入る物はない"));

        // ★ タブの文字（数つき）。開くたびに「出現する敵」から
        if (enemyTab != null) SetTabLabel(enemyTab, $"出現する敵　{enemies.Count}");
        if (dropTab != null) SetTabLabel(dropTab, $"手に入るもの　{dropCount}");
        SelectTab(0);
        // 開くたびに一番上から
        if (enemyScroll != null) enemyScroll.verticalNormalizedPosition = 1f;
        if (dropScroll != null) { dropScroll.verticalNormalizedPosition = 1f; dropScroll.horizontalNormalizedPosition = 0f; }
        enemyGrid.anchoredPosition = Vector2.zero; dropGrid.anchoredPosition = Vector2.zero;
    }

    // ─── 出現する敵を集める（ウェーブの設定が正） ───
    List<EncyclopediaDatabase.EnemyEntry> BuildEnemyList(
        StageData stage, out List<int> counts)
    {
        List<EncyclopediaDatabase.EnemyEntry> result =
            new List<EncyclopediaDatabase.EnemyEntry>();
        counts = new List<int>();

        Dictionary<string, int> total = new Dictionary<string, int>();
        List<string> order = new List<string>();

        if (stage.waves != null)
        {
            foreach (WaveData wave in stage.waves)
            {
                if (wave == null || wave.enemyEntries == null) continue;
                foreach (EnemySpawnEntry entry in wave.enemyEntries)
                {
                    if (entry == null || entry.enemyPrefab == null) continue;

                    string id = entry.enemyPrefab.name;
                    if (!total.ContainsKey(id))
                    {
                        total[id] = 0;
                        order.Add(id);
                    }
                    total[id] += Mathf.Max(1, entry.count);
                }
            }
        }

        // ★ 2026-10-29：脅威の高い順（S → A → B → C …）。同じ脅威の中は出てくる順
        List<(EncyclopediaDatabase.EnemyEntry e, int n, int rank, int at)> list = new List<(EncyclopediaDatabase.EnemyEntry, int, int, int)>();
        foreach (string id in order)
        {
            EncyclopediaDatabase.EnemyEntry entry =
                EncyclopediaDatabase.GetEnemy(id);
            if (entry == null) continue;
            list.Add((entry, total[id], ThreatRank(entry), list.Count));
        }
        list.Sort((a, b) => a.rank != b.rank ? a.rank.CompareTo(b.rank) : a.at.CompareTo(b.at));
        foreach (var x in list) { result.Add(x.e); counts.Add(x.n); }

        return result;
    }

    // 脅威の順位（小さいほど強い）。物語のデータが無い敵は、ボスなら A、ほかは C と同じ
    static int ThreatRank(EncyclopediaDatabase.EnemyEntry e)
    {
        if (e.profile != null) return (int)e.profile.enemyClass;
        return e.isBoss ? (int)EnemyClass.A : (int)EnemyClass.C;
    }

    // ─── 長押しの説明（2026-10-29）───
    static string EnemyTip(EncyclopediaDatabase.EnemyEntry e, bool known)
    {
        if (!known) return "まだ出会っていない敵";
        System.Text.StringBuilder b = new System.Text.StringBuilder();
        b.Append($"<b>{e.displayName}</b>");
        if (e.profile != null) b.Append($"　脅威{e.profile.enemyClass}");
        if (e.controller != null) b.Append($"\nHP {e.controller.maxHP:0}　攻撃 {e.controller.basePower:0}");
        List<string> w = new List<string>();
        foreach (WeaponData d in e.useWeapons) if (d != null) w.Add(d.stealResult != null ? d.stealResult.weaponName : d.weaponName);
        if (w.Count > 0) b.Append("\n武器：" + string.Join("・", w));
        List<string> sk = new List<string>();
        foreach (SkillData d in e.useSkills) if (d != null) sk.Add(d.skillName);
        if (sk.Count > 0) b.Append("\nスキル：" + string.Join("・", sk));
        return b.ToString();
    }

    static void AddTip(GameObject card, System.Func<string> text)
    {
        if (card == null) return;
        Graphic g = card.GetComponent<Graphic>();
        if (g == null) g = card.GetComponentInChildren<Graphic>();
        if (g != null) LongPressTip.Add(g, text);
    }

    // ─── 出現する敵から、手に入るものを集める ───
    // ★ 2026-10-23：実際に手に入る物を、出てくる敵の中身から集める（以前は「追加のドロップ」だけで、ほとんど空だった）
    //   ・敵が持っている武器を倒して奪う（奪うと手に入る武器 stealResult）
    //   ・敵のスキルを倒して奪う（奪える確率がある物）
    //   ・確率で落とす物（dropItems / dropSkills）
    //   ・ステージに落ちている武器（weaponPickups）
    int ownedCount;

    int BuildDropList(StageData stage)
    {
        StageInfo.Drops(stage, out List<WeaponData> weapons, out List<SkillData> skills, out List<AccessoryData> accessories);
        Dictionary<Object, float> pity = StageInfo.PityBonuses(stage);   // 奪い損ねて上がっている確率

        // ★ 2026-11-22：持っていない物を先に並べる（同じ中では 武器 → スキル → アクセサリ の順のまま）
        var list = new List<(bool owned, System.Func<GameObject> make, Object item)>();
        foreach (WeaponData w in weapons)
        {
            WeaponData d = w;
            list.Add((ItemTips.IsOwned(d), () =>
            {
                bool known = EncyclopediaDatabase.IsKnown(EncyclopediaDatabase.GetWeapon(d));
                GameObject card = CreateDropCard(known ? d.weaponName : "？", known ? d.iconSprite : null, (int)d.rarity, "武器", known);
                AddTip(card, () => ItemTips.Weapon(d, known));   // ★ 長押しで中身
                return card;
            }, d));
        }
        foreach (SkillData sk in skills)
        {
            SkillData d = sk;
            list.Add((ItemTips.IsOwned(d), () =>
            {
                bool known = EncyclopediaDatabase.IsKnown(EncyclopediaDatabase.GetSkill(d));
                GameObject card = CreateDropCard(known ? d.skillName : "？", known ? d.iconSprite : null, d.rarity, "スキル", known);
                AddTip(card, () => ItemTips.Skill(d, known));
                return card;
            }, d));
        }
        foreach (AccessoryData ac in accessories)
        {
            AccessoryData d = ac;
            bool known = ItemTips.IsOwned(d);   // アクセサリは図鑑が無いので、持っていれば見せる
            list.Add((known, () =>
            {
                GameObject card = CreateDropCard(known ? d.accessoryName : "？", known ? d.iconSprite : null, d.rarity, "アクセサリ", known);
                AddTip(card, () => ItemTips.Accessory(d, known));
                return card;
            }, d));
        }

        ownedCount = 0;
        for (int pass = 0; pass < 2; pass++)
            foreach (var x in list)
            {
                if (x.owned != (pass == 1)) continue;
                GameObject card = x.make();
                if (x.owned) { ownedCount++; AddOwnedMark(card); }   // ★ 2026-11-01 持っている物に印
                else if (contractLayout) NewItemMark.Attach(card);    // ★ 2026-11-22 持っていない物：金の光ときらめき
                if (pity.TryGetValue(x.item, out float bonus)) AddPityMark(card, bonus);
                spawned.Add(card);
            }
        return list.Count;
    }

    // ★ 2026-11-22 奪い損ねて上がっている確率（+2% ずつ、最大 +30%）を、札の左下に小さく
    static void AddPityMark(GameObject card, float bonus)
    {
        if (card == null || bonus <= 0f) return;
        Image pill = UITheme.NewPill(card.transform, $"+{Mathf.RoundToInt(bonus * 100f)}%", new Color(UITheme.FillSunken.r, UITheme.FillSunken.g, UITheme.FillSunken.b, 0.94f), UITheme.Gold, 20f);
        foreach (Graphic g in pill.GetComponentsInChildren<Graphic>()) g.raycastTarget = false;
        TextMeshProUGUI t = pill.GetComponentInChildren<TextMeshProUGUI>();
        if (t != null) t.fontStyle = FontStyles.Bold;
        RectTransform p = pill.rectTransform;
        p.anchorMin = p.anchorMax = new Vector2(0f, 1f);
        p.pivot = new Vector2(0f, 1f);
        p.anchoredPosition = new Vector2(-2f, 4f);
        p.sizeDelta = new Vector2(70f, 30f);
        pill.transform.SetAsLastSibling();
    }

    // ★ 2026-11-01 持っている物の印（カードの右上の緑の札。カードも少し暗くする）
    static void AddOwnedMark(GameObject card)
    {
        if (card == null) return;
        RectTransform rt = (RectTransform)card.transform;
        Transform frame = rt.Find("Frame");   // 持っている物は札を少し沈める（持っていない物を目立たせる）
        if (frame != null) { CanvasGroup cg = frame.gameObject.AddComponent<CanvasGroup>(); cg.alpha = 0.55f; }
        Image pill = UITheme.NewPill(rt, "所持", UITheme.Good, UITheme.DarkText, 18f);
        pill.raycastTarget = false;
        foreach (UnityEngine.UI.Graphic g in pill.GetComponentsInChildren<UnityEngine.UI.Graphic>()) g.raycastTarget = false;
        RectTransform p = pill.rectTransform;
        p.anchorMin = p.anchorMax = new Vector2(1f, 1f);
        p.pivot = new Vector2(1f, 1f);
        p.anchoredPosition = new Vector2(-2f, -2f);
        p.sizeDelta = new Vector2(62f, 30f);
        pill.transform.SetAsLastSibling();
    }

    // ─── 敵カード ───
    GameObject CreateEnemyCard(EncyclopediaDatabase.EnemyEntry entry, int count)
    {
        bool known = EncyclopediaDatabase.IsKnown(entry);
        if (UIArt.Get("Enemy/enemy_c") != null) return EnemyRecordCard.Create(enemyGrid, entry, known, $"×{count}");

        Image card = UITheme.NewPanel(enemyGrid,
            known ? UITheme.PanelRaised : UITheme.PanelSunken, "EnemyCard");
        // ★ 書類の小さな枠（2026-10-23）
        Sprite slot = UIArt.Get("Docs/contract_slot");
        if (slot != null) { card.sprite = slot; card.type = Image.Type.Sliced; card.pixelsPerUnitMultiplier = 0.3f; card.color = known ? Color.white : new Color(0.55f, 0.48f, 0.4f); }

        Image icon = UITheme.NewPanel(card.rectTransform, Color.white, "Icon");
        icon.sprite = known ? entry.icon : null;
        // ★ 物語仕様の敵は、戦闘中と同じ紫の濃淡で正体の色を隠す（崩壊後は図鑑Lvで色が戻る）
        StoryIcon.Apply(icon, StoryText.GetMonsterTone(entry.profile, EncyclopediaDatabase.GetKills(entry)));
        icon.type = Image.Type.Simple;
        icon.preserveAspect = true;
        icon.enabled = known && entry.icon != null;
        RectTransform iconRect = icon.rectTransform;
        iconRect.anchorMin = iconRect.anchorMax = new Vector2(0f, 0.5f);
        iconRect.pivot = new Vector2(0f, 0.5f);
        iconRect.anchoredPosition = new Vector2(8f, 0f);
        iconRect.sizeDelta = new Vector2(66f, 66f);

        if (!known || entry.icon == null)
        {
            TextMeshProUGUI mark = UITheme.NewText(card.rectTransform, "？", 40f,
                UITheme.Line, TextAlignmentOptions.Center, "Mark");
            RectTransform markRect = mark.rectTransform;
            markRect.anchorMin = markRect.anchorMax = new Vector2(0f, 0.5f);
            markRect.pivot = new Vector2(0f, 0.5f);
            markRect.anchoredPosition = new Vector2(8f, 0f);
            markRect.sizeDelta = new Vector2(66f, 66f);
        }

        TextMeshProUGUI name = UITheme.NewText(card.rectTransform,
            known ? entry.displayName : "？", 26f,
            known ? UITheme.Text : UITheme.SubText,
            TextAlignmentOptions.Left, "Name");
        name.textWrappingMode = TextWrappingModes.NoWrap;
        name.overflowMode = TextOverflowModes.Ellipsis;
        name.enableAutoSizing = true; name.fontSizeMin = 17f; name.fontSizeMax = 26f;
        RectTransform nameRect = name.rectTransform;
        nameRect.anchorMin = new Vector2(0f, 0.46f);
        nameRect.anchorMax = new Vector2(1f, 1f);
        nameRect.offsetMin = new Vector2(80f, 0f);
        nameRect.offsetMax = new Vector2(-8f, -10f);

        TextMeshProUGUI countText = UITheme.NewText(card.rectTransform,
            $"×{count}", 26f, new Color(0.55f, 0.3f, 0.05f), TextAlignmentOptions.Left, "Count");
        RectTransform countRect = countText.rectTransform;
        countRect.anchorMin = new Vector2(0f, 0f);
        countRect.anchorMax = new Vector2(1f, 0.46f);
        countRect.offsetMin = new Vector2(82f, 8f);
        countRect.offsetMax = new Vector2(-8f, 0f);

        // ボスは分かるようにする
        if (entry.isBoss)
        {
            Image pill = UITheme.NewPill(card.rectTransform, "ボス",
                new Color(0.8f, 0.2f, 0.25f), Color.white, 17f);
            RectTransform pillRect = pill.rectTransform;
            pillRect.anchorMin = pillRect.anchorMax = new Vector2(1f, 1f);
            pillRect.pivot = new Vector2(1f, 1f);
            pillRect.anchoredPosition = new Vector2(-6f, -6f);
            pillRect.sizeDelta = new Vector2(58f, 26f);
        }

        return card.gameObject;
    }

    // ─── ドロップ品カード ───
    GameObject CreateDropCard(string name, Sprite icon, int rarity,
        string typeLabel, bool known)
    {
        if (RarityFrames.Frame(0) != null) return SkillFrameCard.Create(dropGrid, icon, name, rarity, known, typeLabel);   // ★ 戦闘中のスキルカードと同じ見た目（2026-10-23）
        Color accent = known
            ? ItemCardView.RarityColor(rarity) : UITheme.Line;

        Image card = UITheme.NewPanel(dropGrid,
            known ? UITheme.PanelRaised : new Color(0.14f, 0.13f, 0.18f), "DropCard");
        Sprite slot = UIArt.Get("Docs/contract_slot");
        if (slot != null) { card.sprite = slot; card.type = Image.Type.Sliced; card.pixelsPerUnitMultiplier = 0.3f; card.color = known ? Color.white : new Color(0.55f, 0.48f, 0.4f); }

        Image strip = UITheme.NewPanel(card.rectTransform, accent, "Strip");
        UITheme.PlaceTopStretch(strip.rectTransform, 0f, 0f, 8f);

        Image iconImage = UITheme.NewPanel(card.rectTransform, Color.white, "Icon");
        iconImage.sprite = icon;
        iconImage.type = Image.Type.Simple;
        iconImage.preserveAspect = true;
        iconImage.enabled = icon != null;
        RectTransform iconRect = iconImage.rectTransform;
        iconRect.anchorMin = new Vector2(0.14f, 0.36f);
        iconRect.anchorMax = new Vector2(0.86f, 0.88f);
        iconRect.offsetMin = iconRect.offsetMax = Vector2.zero;

        if (icon == null)
        {
            TextMeshProUGUI mark = UITheme.NewText(card.rectTransform, "？", 44f,
                UITheme.Line, TextAlignmentOptions.Center, "Mark");
            RectTransform markRect = mark.rectTransform;
            markRect.anchorMin = new Vector2(0f, 0.36f);
            markRect.anchorMax = new Vector2(1f, 0.88f);
            markRect.offsetMin = markRect.offsetMax = Vector2.zero;
        }

        TextMeshProUGUI nameText = UITheme.NewText(card.rectTransform, name, 22f,
            known ? UITheme.Text : UITheme.SubText,
            TextAlignmentOptions.Center, "Name");
        nameText.textWrappingMode = TextWrappingModes.NoWrap;
        nameText.overflowMode = TextOverflowModes.Ellipsis;
        RectTransform nameRect = nameText.rectTransform;
        nameRect.anchorMin = new Vector2(0f, 0.16f);
        nameRect.anchorMax = new Vector2(1f, 0.36f);
        nameRect.offsetMin = new Vector2(4f, 0f);
        nameRect.offsetMax = new Vector2(-4f, 0f);

        Image typePill = UITheme.NewPill(card.rectTransform, typeLabel,
            known ? accent : UITheme.Line,
            known ? UITheme.DarkText : UITheme.Text, 16f);
        RectTransform typeRect = typePill.rectTransform;
        typeRect.anchorMin = new Vector2(0.18f, 0.03f);
        typeRect.anchorMax = new Vector2(0.82f, 0.15f);
        typeRect.offsetMin = typeRect.offsetMax = Vector2.zero;

        return card.gameObject;
    }

    GameObject CreateEmptyNote(RectTransform grid, string message)
    {
        TextMeshProUGUI note = UITheme.NewText(grid, message, 21f,
            UITheme.SubText, TextAlignmentOptions.Center, "Note");
        return note.gameObject;
    }
}
