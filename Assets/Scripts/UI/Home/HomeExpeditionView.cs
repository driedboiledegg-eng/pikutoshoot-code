using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections.Generic;

// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
// ★ ホーム（討伐タブ）の上半分の中身を作る
//
// 【前の問題】
//  画面の上半分が、黄色い大きな四角2つと「装備」「出発」の
//  ボタンだけで、中身が空っぽだった。
//  今どの装備を持って、次にどのステージへ行くのかが分からない。
//
// 【直した点】
//  ・左側に「そうび」… 欄の全体を、装備中の武器が実際に回る様子のプレビューにする
//    （WeaponPreview。押すと軌道が変わる）。アクセサリ・スキルは装備画面で見る
//  ・右側に「ステージ」… 次に挑むステージの絵と名前、
//    クリア状況のバーを出す
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
public class HomeExpeditionView : MonoBehaviour
{
    const int MaxSlotIcons = 8;
    const float SlotSize = 66f;

    bool built;
    float refreshTimer;

    // そうび側
    TextMeshProUGUI weaponLabel, accessoryLabel, skillLabel;
    Image[] weaponSlots, accessorySlots, skillSlots;

    // ステージ側
    Image stageImage;
    TextMeshProUGUI stageNameText, stageProgressText;
    RectTransform progressFill;
    Image progressFillImage;

    // クイック装備のタブ
    Button[] quickTabs = new Button[3];
    QuickEquipUI quickEquip;
    StageSelectManager stageSelect;

    // 「出発」ボタン・「そうびを変える」ボタン（チュートリアルの案内で使う）
    public Button DepartButton { get; private set; }
    public Button ChangeEquipButton { get; private set; }

    // クイック装備の並び
    const float QuickGridSpacing = 12f;
    const float QuickGridPadding = 8f;
    const float QuickGridHeight = 150f;
    const int QuickColumns = 4;   // 2026-10-23 クイック装備専用の小さな札（ほぼ正方形）を4列
    const float QuickCardAspect = 63f / 60f;   // 縦÷横（クイック装備の札の絵）
    GridLayoutGroup quickGrid;
    RectTransform quickViewport;

    void OnEnable()
    {
        Build();
        Refresh();
    }

    void Update()
    {
        refreshTimer -= Time.unscaledDeltaTime;
        if (refreshTimer > 0f) return;
        refreshTimer = 0.4f;
        Refresh();
    }

    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    // 骨組みを1回だけ作る
    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    void Build()
    {
        if (built) return;
        built = true;

        BuildLoadout(transform.Find("PreviewArea"));
        BuildStage(transform.Find("MapArea"));
        StyleQuickEquip(transform.Find("QuickEquipArea"));
        BuildPoster();
    }

    // ★ 2026-10-23：討伐タブ全体を「机に広げた手配書」にする（人間側が出した、自分の手配書。正体＝魔王であることは書かない）
    //   上：「手 配 書」と「生死を問わず」／左上：人相書き（今の自分）／右上：出没地帯（次のステージ）／
    //   下：所持品（装備）／いちばん下：懸賞金（これまでに倒した数で上がる）
    TextMeshProUGUI bountyText;
    void BuildPoster()
    {
        RectTransform panel = (RectTransform)transform;
        panel.localRotation = Quaternion.Euler(0f, 0f, -0.6f);   // 机に置いた紙らしく、ほんの少し傾ける
        // ★ 2026-10-23：手配書の紙の絵（生成AI、UI/Docs/poster_sheet）
        Sprite sheet = UIArt.Get("Docs/poster_sheet");
        Image panelImage = panel.GetComponent<Image>();
        if (sheet != null && panelImage != null)
        {
            panelImage.sprite = sheet; panelImage.type = Image.Type.Simple;
            panelImage.preserveAspect = false; panelImage.color = Color.white;
        }

        // ★ 2026-10-23：見出し・出没地帯・懸賞金は、読めない「この世界の文字」（RuneText）で書く。
        //   紙の縁（左右 80・上下 90 ほど）の内側に、すべて収める
        const float side = 82f;
        Color red = new Color(0.5f, 0.1f, 0.07f);
        RectTransform title = RuneText.Make(panel, 3, 92f, red, 11, "PosterTitle");
        TopCenter(title, 96f);
        // ★ 2026-10-23：懸賞金は見出しのすぐ下（いちばん下は大きな「出発」ボタンにしたため）
        Rule(panel, 248f);

        // 3つの欄は、紙に直接刷ったように（下地の紙は出さない）
        Place("PreviewArea", true, side, 264f, 440f, 540f);
        Place("MapArea", false, side, 264f, 440f, 540f);
        RectTransform quick = transform.Find("QuickEquipArea") as RectTransform;
        if (quick != null)
        {
            quick.anchorMin = Vector2.zero; quick.anchorMax = Vector2.one;
            quick.offsetMin = new Vector2(side, 320f);   // 2026-10-25：出発を上げた分、所持品の欄の下を上げる
            quick.offsetMax = new Vector2(-side, -860f);
            Clear(quick);
            TextMeshProUGUI label = UITheme.NewText(panel, "所 持 品", 30f, UITheme.Text, TextAlignmentOptions.Center, "QuickLabel");
            RectTransform lr = label.rectTransform;
            lr.anchorMin = new Vector2(0f, 1f); lr.anchorMax = new Vector2(1f, 1f);
            lr.pivot = new Vector2(0.5f, 1f);
            lr.anchoredPosition = new Vector2(0f, -816f);
            lr.sizeDelta = new Vector2(0f, 38f);
        }

        // 懸賞金：文字（読めない）＋金額。見出しの下
        RectTransform runes = RuneText.Make(panel, 3, 34f, red, 37, "BountyRunes");
        runes.anchorMin = runes.anchorMax = new Vector2(0.5f, 1f);
        runes.pivot = new Vector2(1f, 1f);
        runes.anchoredPosition = new Vector2(-20f, -196f);
        bountyText = UITheme.NewText(panel, "", 38f, red, TextAlignmentOptions.Left, "Bounty");
        bountyText.characterSpacing = 4f;
        bountyText.fontStyle = FontStyles.Bold;
        RectTransform br = bountyText.rectTransform;
        br.anchorMin = br.anchorMax = new Vector2(0.5f, 1f);
        br.pivot = new Vector2(0f, 1f);
        br.anchoredPosition = new Vector2(0f, -190f);
        br.sizeDelta = new Vector2(380f, 46f);

        // ★ 2026-10-23：「出発」は紙の下の真ん中に大きく（右上では分かりにくかった）
        if (DepartButton != null)
        {
            RectTransform d = (RectTransform)DepartButton.transform;
            d.SetParent(panel, false);
            d.anchorMin = d.anchorMax = new Vector2(0.5f, 0f);
            d.pivot = new Vector2(0.5f, 0f);
            d.anchoredPosition = new Vector2(0f, 145f);   // 2026-10-25：少し上に（所持品の欄と紙の下の縁の間の真ん中）
            d.sizeDelta = new Vector2(600f, 150f);
            UITheme.StyleButton(DepartButton, UITheme.Accent, Color.white, 56f, "出 発");
            d.SetAsLastSibling();
        }
    }

    static void TopCenter(RectTransform r, float y)
    {
        r.anchorMin = r.anchorMax = new Vector2(0.5f, 1f);
        r.pivot = new Vector2(0.5f, 1f);
        r.anchoredPosition = new Vector2(0f, -y);
    }

    void Place(string name, bool left, float x, float y, float w, float h)
    {
        RectTransform r = transform.Find(name) as RectTransform;
        if (r == null) return;
        if (left) UITheme.PlaceTopLeft(r, x, y, w, h);
        else UITheme.PlaceTopRight(r, x, y, w, h);
        Clear(r);
    }

    void Move(string name, float y)
    {
        RectTransform r = transform.Find(name) as RectTransform;
        if (r == null) return;
        r.anchoredPosition = new Vector2(r.anchoredPosition.x, y);
        Clear(r);
    }

    // 欄の下地を消す（紙に直接刷った見た目）
    static void Clear(RectTransform r)
    {
        Image img = r.GetComponent<Image>();
        if (img != null) img.color = new Color(1f, 1f, 1f, 0f);
    }

    // 墨の横線
    void Rule(RectTransform panel, float y, bool thin = false, bool bottom = false)
    {
        Image rule = UITheme.NewPanel(panel, UITheme.Line, "Rule");
        rule.sprite = PaperSprites.Rule; rule.type = Image.Type.Sliced;
        Sprite divider = UIArt.Get("Docs/poster_divider");   // ★ 飾りの付いた墨の線（2026-10-23）
        if (divider != null)
        {
            rule.sprite = divider; rule.type = Image.Type.Simple; rule.color = Color.white; rule.preserveAspect = false;
            RectTransform d = rule.rectTransform;
            d.anchorMin = new Vector2(0f, bottom ? 0f : 1f); d.anchorMax = new Vector2(1f, bottom ? 0f : 1f);
            d.pivot = new Vector2(0.5f, 0.5f);
            d.anchoredPosition = new Vector2(0f, -y);
            d.sizeDelta = new Vector2(-140f, 34f);
            return;
        }
        RectTransform r = rule.rectTransform;
        r.anchorMin = new Vector2(0f, bottom ? 0f : 1f); r.anchorMax = new Vector2(1f, bottom ? 0f : 1f);
        r.pivot = new Vector2(0.5f, 0.5f);
        r.anchoredPosition = new Vector2(0f, bottom ? -y : -y);
        r.sizeDelta = new Vector2(-60f, thin ? 6f : 10f);
    }

    // ─── 左：そうび ───
    void BuildLoadout(Transform area)
    {
        if (area == null) return;

        UITheme.MakePanel(area.gameObject, UITheme.Panel);

        // ★ 欄の全体（下の「そうびを変える」ボタンの上まで）を、武器が実際に回る様子のプレビューにする
        Image previewFrame = UITheme.NewPanel(area, UITheme.Window, "PreviewFrame", true);
        UITheme.Stretch(previewFrame.rectTransform, 16f, 20f + 84f + 14f, 16f, 16f);
        WeaponPreview.Attach(previewFrame.rectTransform, 4f);
        // ★ 人相書きの額（2026-10-23、UI/Docs/poster_portrait。中は空いているので、プレビューの上に重ねる）
        Sprite portrait = UIArt.Get("Docs/poster_portrait");
        if (portrait != null)
        {
            Image pf = UIArt.Icon(previewFrame.rectTransform, portrait, "PortraitFrame");
            pf.preserveAspect = false; pf.type = Image.Type.Sliced; pf.pixelsPerUnitMultiplier = 0.3f;
            UITheme.Stretch(pf.rectTransform, -10f, -10f, -10f, -10f);
            pf.transform.SetAsLastSibling();
        }

        // 左上に「武器 2/3」の数だけ重ねて出す（武器のアイコンの段は使わない。数を数えるために作って隠す）
        weaponLabel = NewGroupLabel(area, 24f);
        UITheme.PlaceTopLeft(weaponLabel.rectTransform, 30f, 24f, 300f, 34f);
        weaponSlots = NewSlotRow(area, 102f);
        weaponSlots[0].transform.parent.parent.gameObject.SetActive(false);
        // アクセサリ・スキルの段は出さない（accessorySlots・skillSlots は空のまま）

        // 「装備」ボタンを下に固定する
        Button button = FindFirstButton(area);
        ChangeEquipButton = button;
        if (button != null)
        {
            UITheme.StyleButton(button, UITheme.PanelRaised,
                UITheme.Text, 28f, "そうびを変える");
            UITheme.PlaceBottomStretch(
                (RectTransform)button.transform, 20f, 20f, 84f);
        }
    }

    TextMeshProUGUI NewGroupLabel(Transform area, float y)
    {
        // 暗い窓（武器のプレビュー）の上に重なるので、明るい文字
        TextMeshProUGUI text = UITheme.NewText(area, "", 22f,
            SkillFx.A(UITheme.LightText, 0.8f), TextAlignmentOptions.Left, "GroupLabel");
        UITheme.PlaceTopLeft(text.rectTransform, 20f, y, 400f, 34f);
        return text;
    }

    // アイコンを並べる1行（空き枠も含めて先に作っておく）
    Image[] NewSlotRow(Transform area, float y)
    {
        RectTransform row = UITheme.NewRect("SlotRow", area);
        UITheme.PlaceTopStretch(row, 20f, y, SlotSize + 6f);

        HorizontalLayoutGroup layout = row.gameObject.AddComponent<HorizontalLayoutGroup>();
        layout.spacing = 8f;
        layout.childAlignment = TextAnchor.MiddleLeft;
        layout.childControlWidth = layout.childControlHeight = true;
        layout.childForceExpandWidth = layout.childForceExpandHeight = false;

        Image[] slots = new Image[MaxSlotIcons];
        for (int i = 0; i < MaxSlotIcons; i++)
        {
            Image slot = UITheme.NewPanel(row, UITheme.PanelSunken, "Slot");

            LayoutElement element = slot.gameObject.AddComponent<LayoutElement>();
            element.preferredWidth = SlotSize;
            element.preferredHeight = SlotSize;

            Image icon = UITheme.NewPanel(slot.rectTransform, Color.white, "Icon");
            icon.sprite = null;
            icon.type = Image.Type.Simple;
            icon.preserveAspect = true;
            UITheme.Inset(icon.rectTransform, 6f, 6f, 6f, 6f);
            icon.gameObject.SetActive(false);

            slots[i] = icon;
        }
        return slots;
    }

    // ─── 右：ステージ ───
    void BuildStage(Transform area)
    {
        if (area == null) return;

        UITheme.MakePanel(area.gameObject, UITheme.Panel);

        // ★ 見出しは読めない文字（2026-10-23）
        RectTransform header = RuneText.Make(area, 4, 30f, UITheme.Text, 53, "Header");
        header.anchorMin = header.anchorMax = new Vector2(0.5f, 1f);
        header.pivot = new Vector2(0.5f, 1f);
        header.anchoredPosition = new Vector2(0f, -20f);

        Image frame = UITheme.NewPanel(area, UITheme.PanelSunken, "StageFrame");
        UITheme.PlaceTopStretch(frame.rectTransform, 20f, 66f, 280f);

        stageImage = UITheme.NewPanel(frame.rectTransform, Color.white, "StageImage");
        stageImage.sprite = null;
        stageImage.type = Image.Type.Simple;
        stageImage.preserveAspect = true;
        UITheme.Inset(stageImage.rectTransform, 6f, 6f, 6f, 6f);

        stageNameText = UITheme.NewText(area, "", 30f, UITheme.Text,
            TextAlignmentOptions.Center, "StageName");
        stageNameText.textWrappingMode = TextWrappingModes.NoWrap;
        stageNameText.overflowMode = TextOverflowModes.Ellipsis;
        UITheme.PlaceTopStretch(stageNameText.rectTransform, 16f, 358f, 48f);

        stageProgressText = UITheme.NewText(area, "", 21f, UITheme.SubText,
            TextAlignmentOptions.Center, "StageProgress");
        UITheme.PlaceTopStretch(stageProgressText.rectTransform, 16f, 408f, 32f);

        Image barBack = UITheme.NewPanel(area, UITheme.PanelSunken, "ProgressBar");
        UITheme.PlaceTopStretch(barBack.rectTransform, 30f, 446f, 18f);

        progressFillImage = UITheme.NewPanel(barBack.rectTransform,
            UITheme.Gold, "Fill");
        progressFill = progressFillImage.rectTransform;
        progressFill.anchorMin = new Vector2(0f, 0f);
        progressFill.anchorMax = new Vector2(0f, 1f);
        progressFill.pivot = new Vector2(0f, 0.5f);
        progressFill.anchoredPosition = Vector2.zero;
        progressFill.sizeDelta = new Vector2(0f, 0f);

        Button departFound = FindFirstButton(area);   // 依頼書のボタンを作る前に、シーンの「出発」ボタンを見つけておく
        // ★ 2026-10-23：前回挑んだステージ（無ければ次のステージ）の依頼書。押すとそのステージを開く
        Sprite quest = UIArt.Get("Docs/quest_front");
        if (quest != null)
        {
            header.gameObject.SetActive(false);
            frame.gameObject.SetActive(false);
            barBack.gameObject.SetActive(false);
            RectTransform doc = UITheme.NewRect("QuestDoc", area);
            UITheme.Stretch(doc);
            doc.localRotation = Quaternion.Euler(0f, 0f, 2f);
            AspectRatioFitter fit = doc.gameObject.AddComponent<AspectRatioFitter>();
            fit.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
            fit.aspectRatio = quest.rect.width / quest.rect.height;
            Image paper = doc.gameObject.AddComponent<Image>();
            paper.sprite = quest;
            Button open = doc.gameObject.AddComponent<Button>();
            open.onClick.AddListener(() =>
            {
                if (shownStage != null && HomeSceneManager.Instance != null) HomeSceneManager.Instance.OpenStageSelectAt(shownStage);
            });
            stageImage.transform.SetParent(doc, false);
            QuestBox(stageImage.rectTransform, 0.16f, 0.4f, 0.82f, 0.83f);
            stageImage.preserveAspect = false;
            stageNameText.transform.SetParent(doc, false);
            QuestBox(stageNameText.rectTransform, 0.16f, 0.15f, 0.83f, 0.27f);
            stageNameText.enableAutoSizing = true; stageNameText.fontSizeMin = 18f; stageNameText.fontSizeMax = UITheme.Readable(32f);
            stageNameText.fontStyle = FontStyles.Bold;
            stageProgressText.transform.SetParent(doc, false);
            QuestBox(stageProgressText.rectTransform, 0.16f, 0.29f, 0.83f, 0.38f);
            questStamp = UITheme.NewRect("Stamp", doc);
            questStamp.anchorMin = questStamp.anchorMax = new Vector2(0.68f, 0.48f);
            questStamp.sizeDelta = new Vector2(150f, 64f);
            questStamp.localRotation = Quaternion.Euler(0f, 0f, 14f);
            StageDocument.MakeStamp(questStamp, "討伐済", "Stamps/stamp_rect", 28f);
        }

        Button button = departFound;
        DepartButton = button;
        if (button != null)
        {
            UITheme.StyleButton(button, UITheme.Accent, Color.white, 32f, "出発");
            UITheme.PlaceBottomStretch(
                (RectTransform)button.transform, 20f, 20f, 100f);
        }
    }

    // ─── 下：クイック装備 ───
    void StyleQuickEquip(Transform area)
    {
        if (area == null) return;

        UITheme.MakePanel(area.gameObject, UITheme.Panel);
        quickEquip = area.GetComponent<QuickEquipUI>();

        string[] names = { "WeaponTabButton", "SkillTabButton", "AccessoryTabButton" };   // ★ 2026-10-29 武器 → スキル → アクセサリ
        for (int i = 0; i < names.Length; i++)
        {
            Transform t = area.Find(names[i]);
            if (t == null) continue;

            Button button = t.GetComponent<Button>();
            if (button == null) continue;

            quickTabs[i] = button;
            UITheme.StyleButton(button, UITheme.PanelRaised, UITheme.Text, 26f);
            UITheme.PlaceTopLeft((RectTransform)t,
                16f + i * 206f, 14f, 196f, 66f);
        }

        // 装備数の表示（右上）
        Transform count = area.Find("SrotCuntText");
        if (count != null)
        {
            TextMeshProUGUI tmp = count.GetComponent<TextMeshProUGUI>();
            if (tmp != null)
            {
                UITheme.StyleText(tmp, 26f, UITheme.Gold, TextAlignmentOptions.Right);
                UITheme.PlaceTopRight(tmp.rectTransform, 18f, 26f, 200f, 44f);
            }
        }

        // ★ 2026-11-04 絞り込みの札（全部の持ち物を載せるので）。タブの下の1段
        quickChips = UITheme.NewRect("QuickChips", area);
        UITheme.PlaceTopStretch(quickChips, 16f, 86f, 48f);

        // リストはタブの下いっぱいに広げる
        Transform scroll = area.Find("Scroll View");
        if (scroll == null) return;

        UITheme.Inset((RectTransform)scroll, 14f, 140f, 14f, 14f);

        // 灰色のままだった土台を、画面の色に合わせる
        // 灰色だった土台はスクロール本体の画像なので、ここを塗る
        Image scrollImage = scroll.GetComponent<Image>();
        if (scrollImage != null)
        {
            scrollImage.sprite = GeneratedSprites.RoundedRect;
            scrollImage.type = Image.Type.Sliced;
            scrollImage.color = UITheme.PanelSunken;
            // ★ 紙に刷った枠（2026-10-23）。明るい板が浮いて見えたので、中は透かす
            Sprite box = UIArt.Get("Docs/contract_list");
            if (box != null)
            {
                scrollImage.sprite = box; scrollImage.pixelsPerUnitMultiplier = 0.35f;
                scrollImage.color = new Color(1f, 1f, 1f, 1f);
            }
        }

        Transform viewport = scroll.Find("Viewport");
        if (viewport == null) return;

        // ★ Viewportの画像はMaskが切り抜きに使うので、透明にしてはいけない
        Image viewportImage = viewport.GetComponent<Image>();
        if (viewportImage != null) viewportImage.color = Color.white;

        Mask viewportMask = viewport.GetComponent<Mask>();
        if (viewportMask != null) viewportMask.showMaskGraphic = false;

        Transform content = viewport.Find("Content");
        if (content == null) return;

        Image contentImage = content.GetComponent<Image>();
        if (contentImage != null)
            contentImage.color = new Color(0f, 0f, 0f, 0f);

        quickGrid = content.GetComponent<GridLayoutGroup>();
        quickViewport = (RectTransform)viewport;

        if (quickGrid != null)
        {
            quickGrid.spacing = new Vector2(QuickGridSpacing, QuickGridSpacing);
            quickGrid.padding = new RectOffset(
                (int)QuickGridPadding, (int)QuickGridPadding,
                (int)QuickGridPadding, (int)QuickGridPadding);
            quickGrid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            quickGrid.constraintCount = QuickColumns;   // ★ 2026-10-23：縦長のレア度の枠のカードを並べる
            quickGrid.childAlignment = TextAnchor.UpperCenter;
        }
    }

    // カード2枚が、左右の余りを同じにしてぴったり並ぶ幅を計算する
    //（決め打ちの幅だと、右側にだけ灰色の帯が残って不揃いに見えた）
    void FitQuickGrid()
    {
        if (quickGrid == null || quickViewport == null) return;

        float width = quickViewport.rect.width;
        if (width <= 1f) return;

        // 縦のスクロールバーが出ている分を引く
        float usable = width - QuickGridPadding * 2f - QuickGridSpacing * (QuickColumns - 1);
        float cell = Mathf.Floor(usable / QuickColumns);
        if (cell < 60f) return;

        Vector2 size = new Vector2(cell, Mathf.Floor(cell * QuickCardAspect));
        if (quickGrid.cellSize != size)
            quickGrid.cellSize = size;
    }

    Button FindFirstButton(Transform area)
    {
        return area.GetComponentInChildren<Button>(true);
    }

    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    // 中身を最新にする
    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    void Refresh()
    {
        FitQuickGrid();
        RefreshLoadout();
        RefreshStage();
        RefreshQuickTabs();
        if (bountyText != null)
            bountyText.text = $"{EncyclopediaProgress.TotalKills() * 100:N0}";   // 倒した数×100【仮】
    }

    void RefreshLoadout()
    {
        if (weaponSlots == null) return;

        InventoryManager inv = InventoryManager.Instance;

        // 武器
        int weaponMax = GameManager.WeaponEquipSlots;
        List<Sprite> weaponIcons = new List<Sprite>();
        if (inv != null)
            foreach (InventoryItem item in inv.GetEquippedWeapons())
                if (item.weaponData != null)
                    weaponIcons.Add(item.weaponData.iconSprite != null
                        ? item.weaponData.iconSprite : item.weaponData.weaponSprite);

        SetRow(weaponSlots, weaponIcons, weaponMax);
        if (weaponLabel != null)
            weaponLabel.text = $"武器   {weaponIcons.Count}/{weaponMax}";

        // アクセサリ
        int accessoryMax = GameManager.Instance != null
            ? GameManager.Instance.maxAccessorySlots : 3;
        List<Sprite> accessoryIcons = new List<Sprite>();
        if (inv != null)
            foreach (AccessoryInventoryItem item in inv.AccessoryInventory)
                if (item.isEquipped && item.accessoryData != null)
                    accessoryIcons.Add(item.accessoryData.iconSprite);

        SetRow(accessorySlots, accessoryIcons, accessoryMax);
        if (accessoryLabel != null)
            accessoryLabel.text = $"アクセサリ   {accessoryIcons.Count}/{accessoryMax}";

        // スキル（枠ではなくコストの上限で管理している）
        List<Sprite> skillIcons = new List<Sprite>();
        if (inv != null)
            foreach (SkillInventoryItem item in inv.SkillInventory)
                if (item.isEquipped && item.skillData != null)
                    skillIcons.Add(item.skillData.iconSprite);

        SetRow(skillSlots, skillIcons, Mathf.Max(skillIcons.Count, 4));

        int usedCost = inv != null ? inv.GetTotalEquippedSkillCost() : 0;
        int maxCost = GameManager.SkillCostLimit;
        if (skillLabel != null)
            skillLabel.text = $"スキル   コスト {usedCost}/{maxCost}";
    }

    // アイコンを並べ、残りは空き枠として見せる
    void SetRow(Image[] slots, List<Sprite> icons, int slotCount)
    {
        if (slots == null) return;

        slotCount = Mathf.Clamp(slotCount, 0, MaxSlotIcons);

        for (int i = 0; i < slots.Length; i++)
        {
            Transform slot = slots[i].transform.parent;
            bool show = i < slotCount;
            slot.gameObject.SetActive(show);
            if (!show) continue;

            bool hasIcon = i < icons.Count && icons[i] != null;
            slots[i].gameObject.SetActive(hasIcon);
            if (hasIcon) slots[i].sprite = icons[i];
            IconTilt.Attach(slots[i]);
        }
    }

    StageData shownStage;
    RectTransform questStamp;

    static void QuestBox(RectTransform rt, float x0, float y0, float x1, float y1)
    {
        rt.anchorMin = new Vector2(x0, y0); rt.anchorMax = new Vector2(x1, y1);
        rt.offsetMin = rt.offsetMax = Vector2.zero;
    }

    void RefreshStage()
    {
        if (stageNameText == null) return;

        if (stageSelect == null)
            stageSelect = GetComponentInChildren<StageSelectManager>(true);

        StageSelectManager select = stageSelect;
        if (select == null || select.continents == null) return;

        int total = 0;
        int cleared = 0;
        StageData next = null;
        StageData last = null;

        foreach (ContinentData continent in select.continents)
        {
            if (continent == null || continent.stages == null) continue;
            foreach (StageData stage in continent.stages)
            {
                if (stage == null) continue;
                total++;
                last = stage;

                bool isCleared = StageProgress.IsCleared(stage);
                if (isCleared) cleared++;

                if (next == null && !isCleared && StageProgress.IsUnlocked(stage))
                    next = stage;
            }
        }

        if (next == null) next = last;
        // ★ 前回挑んだステージ（このプレイ中に挑戦した物）があれば、そちらの依頼書
        if (GameManager.Instance != null && GameManager.Instance.currentStageData != null)
            next = GameManager.Instance.currentStageData;
        shownStage = next;
        if (questStamp != null) questStamp.gameObject.SetActive(next != null && StageProgress.IsCleared(next));
        // ★ 0章の間は白紙の依頼書（押しても何も起きない。2026-10-23）
        if (!StoryProgress.TutorialDone)
        {
            shownStage = null;
            if (questStamp != null) questStamp.gameObject.SetActive(false);
            stageImage.gameObject.SetActive(false);
            stageNameText.text = "";
            stageProgressText.text = "";
            return;
        }

        if (next != null)
        {
            stageNameText.text = next.stageName;
            stageImage.sprite = next.stageImage;
            stageImage.gameObject.SetActive(next.stageImage != null);
        }

        stageProgressText.text = total > 0
            ? $"クリア {cleared}/{total}" : "";

        if (progressFill != null)
        {
            float ratio = total > 0 ? (float)cleared / total : 0f;
            progressFill.anchorMax = new Vector2(ratio, 1f);
            progressFillImage.enabled = ratio > 0f;
        }
    }

    RectTransform quickChips;
    QuickEquipUI.QuickEquipTab chipsTab = (QuickEquipUI.QuickEquipTab)(-1);
    int chipsVersion = -1;

    void RefreshQuickChips(QuickEquipUI.QuickEquipTab tab)
    {
        if (quickChips == null || quickEquip == null) return;
        if (tab == chipsTab && quickEquip.FilterVersion == chipsVersion) return;
        chipsTab = tab; chipsVersion = quickEquip.FilterVersion;
        for (int i = quickChips.childCount - 1; i >= 0; i--) { GameObject g = quickChips.GetChild(i).gameObject; g.SetActive(false); Destroy(g); }
        RectTransform row = HomeKit.HRow(quickChips, 44f, 4f, TextAnchor.MiddleLeft, 0, 0, "Row");
        HomeKit.Fill(row);
        int idx = tab == QuickEquipUI.QuickEquipTab.Weapon ? 0 : tab == QuickEquipUI.QuickEquipTab.Skill ? 1 : 2;
        // 「絞り込み」を押すと条件の紙が開く。選んだ条件は右に札で並び、押すと外れる（2026-11-15。強化の画面と同じ紙）
        HashSet<string> set = quickEquip.Picks;
        bool any = set.Count > 0;
        Button open = HomeKit.Chip(row, any ? $"絞り込み {set.Count}" : "絞り込み", any, () => quickEquip.OpenFilter(), null, 16f);
        HomeKit.Size(open, -1f, 44f);
        // 幅が狭いので札は 3 つまで。残りは「ほか n」（押すと紙が開く）
        List<string> active = ItemSortBar.ActiveOptions(ItemSortBar.TypeOfTab(idx), set);
        for (int i = 0; i < active.Count; i++)
        {
            if (i == 3)
            {
                Button more = HomeKit.Chip(row, $"ほか {active.Count - 3}", true, () => quickEquip.OpenFilter(), null, 16f);
                HomeKit.Size(more, -1f, 44f);
                break;
            }
            string name = active[i];
            Button b = HomeKit.Chip(row, name + " ×", true, () => quickEquip.RemoveFilter(name), null, 16f);
            HomeKit.Size(b, -1f, 44f);
        }
    }

    void RefreshQuickTabs()
    {
        if (quickEquip == null) return;

        QuickEquipUI.QuickEquipTab tab = quickEquip.CurrentTab;
        RefreshQuickChips(tab);
        QuickEquipUI.QuickEquipTab[] order =
        {
            QuickEquipUI.QuickEquipTab.Weapon,
            QuickEquipUI.QuickEquipTab.Skill,
            QuickEquipUI.QuickEquipTab.Accessory
        };

        for (int i = 0; i < quickTabs.Length; i++)
        {
            if (quickTabs[i] == null) continue;

            bool selected = order[i] == tab;
            UIArt.Tab(quickTabs[i], selected);   // ★ 栞の形のタブ（2026-10-22）
        }
    }
}
