using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections;
using System.Collections.Generic;

// 死神コインショップのUI
// DeathShopManagerの項目を読み取って、購入カードをコードで生成する
//
// カードの中身はアンカーで配置しているので、パネルの幅が変わっても崩れない。
// 状態は「購入できる／コインが足りない／完売」の3つを色と文字で区別する。
public class DeathShopPanelUI : MonoBehaviour
{
    [Header("=== この死神ショップパネル自身 ===")]
    [Tooltip("死神ショップのパネル（開閉する対象）")]
    public GameObject deathShopPanel;

    [Header("=== カードを並べる親オブジェクト ===")]
    [Tooltip("購入項目カードを並べる場所（Vertical Layout Group推奨）")]
    public Transform itemContainer;

    [Header("=== 通貨表示 ===")]
    [Tooltip("所持死神コイン表示テキスト")]
    public TextMeshProUGUI deathCoinText;

    [Header("=== 閉じるボタン ===")]
    [Tooltip("死神ショップを閉じるボタン")]
    public Button closeButton;

    [Header("=== カードの色設定 ===")]
    [Tooltip("購入できる時のカードの色")]
    public Color normalCardColor = new Color(0.27f, 0.18f, 0.36f);

    [Tooltip("完売した項目のカードの色")]
    public Color soldOutCardColor = new Color(0.18f, 0.18f, 0.2f);

    [Tooltip("コインが足りない時のカードの色")]
    public Color cantAffordCardColor = new Color(0.22f, 0.17f, 0.26f);

    public Color textColor = Color.white;

    [Tooltip("説明文の色")]
    public Color descriptionColor = new Color(0.78f, 0.74f, 0.85f);

    [Tooltip("価格（買える時）の色")]
    public Color priceColor = new Color(1f, 0.85f, 0.35f);

    [Tooltip("価格（コインが足りない時）の色")]
    public Color priceShortColor = new Color(1f, 0.45f, 0.45f);

    [Header("=== カードのフォント ===")]
    [Tooltip("未設定の場合は日本語フォントを自動で読み込む")]
    public TMP_FontAsset cardFont;

    [Header("=== カードの大きさ ===")]
    public float cardHeight = 215f;   // ★ 2026-11-13 170→215（商品を大きく。シーンの値より小さければ Build で上げる）

    // 生成したカードを記録しておく
    private readonly List<GameObject> spawnedCards = new List<GameObject>();

    void Start()
    {
        if (closeButton != null)
        {
            closeButton.onClick.RemoveAllListeners();
            closeButton.onClick.AddListener(ClosePanel);
        }
    }

    TMP_FontAsset Font => cardFont != null ? cardFont : GameFonts.Japanese;

    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    // 開く・閉じる
    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    public void OpenPanel()
    {
        if (deathShopPanel != null)
            deathShopPanel.SetActive(true);

        BuildChrome();
        BuildHomeRow();

        if (DeathShopManager.Instance != null)
        {
            DeathShopManager.Instance.OnShopUpdated -= RefreshUI;
            DeathShopManager.Instance.OnShopUpdated += RefreshUI;
        }

        RefreshUI();
    }

    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    // ★ 2026-11-26 店の 2 枚（docs/SCREEN_PLAN.md §6・§17）：ホームでは 1 段目に「戻る＋ショップ／亡者の市」。
    //   「閉じる」と説明の文は無くし、看板・メダル・一覧を 1 段ぶん下げる
    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    RectTransform homeRow, chromeSign;
    void BuildHomeRow()
    {
        if (HomeSceneManager.Instance == null) return;
        RectTransform root = (RectTransform)PanelObject.transform;
        if (homeRow == null)
        {
            Vector2 shift = new Vector2(0f, EquipSheets.RowH + 16f);
            if (chromeSign != null) chromeSign.anchoredPosition -= shift;
            else if (chromeTitle != null) chromeTitle.rectTransform.anchoredPosition -= shift;
            if (chromeChip != null) chromeChip.root.rectTransform.anchoredPosition -= shift;
            if (chromeSubtitle != null) chromeSubtitle.gameObject.SetActive(false);
            if (closeButton != null) closeButton.gameObject.SetActive(false);
            ScrollRect scroll = itemContainer != null ? itemContainer.GetComponentInParent<ScrollRect>() : null;
            if (scroll != null)
            {
                RectTransform sr = (RectTransform)scroll.transform;
                sr.offsetMax -= new Vector2(0f, shift.y - 40f);   // 説明の文の分（40）は詰める
            }
            homeRow = UITheme.NewRect("SheetRow", root);
            UITheme.PlaceTopStretch(homeRow, 16f, 8f, EquipSheets.RowH);
        }
        homeRow.SetAsLastSibling();
        ShopSheets.BuildRow(homeRow, 1, out _, out _);
    }

    public void ClosePanel()
    {
        if (deathShopPanel != null)
            deathShopPanel.SetActive(false);

        if (DeathShopManager.Instance != null)
            DeathShopManager.Instance.OnShopUpdated -= RefreshUI;
    }

    void OnEnable()
    {
        // どこから開かれても見出しが出るようにする
        BuildChrome();
    }

    void OnDisable()
    {
        if (DeathShopManager.Instance != null)
            DeathShopManager.Instance.OnShopUpdated -= RefreshUI;
    }

    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    // 画面の外枠を1回だけ組み立てる
    //
    // 以前は紫一色の板に行が並ぶだけで、他の画面に比べて寂しかった。
    // 見出し・所持コイン・区切り線・ただよう光を足して場を作る。
    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    GameObject PanelObject =>
        deathShopPanel != null ? deathShopPanel : gameObject;

    static readonly Color DeepPurple   = new Color(0.10f, 0.06f, 0.16f);
    static readonly Color CardPurple   = new Color(0.22f, 0.16f, 0.34f);
    static readonly Color CardSoldOut  = new Color(0.15f, 0.13f, 0.19f);
    static readonly Color CardPoor     = new Color(0.17f, 0.14f, 0.23f);
    static readonly Color CoinColor    = new Color(0.85f, 0.45f, 0.95f);

    bool chromeBuilt;
    TextMeshProUGUI chromeTitle, chromeSubtitle;
    UITheme.Chip chromeChip;
    Image chromeGlow, chromeLine;
    RectTransform[] ambientSparkles;
    float[] ambientSpeed;
    float[] ambientPhase;

    // ★ 2026-11-13 シーンに保存された行の高さ（170）が残っていても、215 より小さければ上げる
    void EnsureCardHeight() { if (cardHeight < 215f) cardHeight = 215f; }

    void BuildChrome()
    {
        if (chromeBuilt) return;
        chromeBuilt = true;

        RectTransform root = (RectTransform)PanelObject.transform;
        UITheme.MakePanel(PanelObject, DeepPurple);

        // 上から差す光
        Image glow = UITheme.NewPanel(root,
            new Color(0.7f, 0.4f, 1f, 0.22f), "TopGlow");
        glow.sprite = GeneratedSprites.RadialGlow;
        glow.type = Image.Type.Simple;
        RectTransform glowRect = glow.rectTransform;
        glowRect.anchorMin = new Vector2(0f, 1f);
        glowRect.anchorMax = new Vector2(1f, 1f);
        glowRect.pivot = new Vector2(0.5f, 1f);
        glowRect.offsetMin = new Vector2(-120f, 0f);
        glowRect.offsetMax = new Vector2(120f, 0f);
        glowRect.anchoredPosition = new Vector2(0f, 220f);
        glowRect.sizeDelta = new Vector2(glowRect.sizeDelta.x, 620f);

        // ただよう光（飾り）
        CreateAmbientSparkles(root);
        EnsureCloseButton(root);   // 光の飾りより上に

        // 見出し
        TextMeshProUGUI title = UITheme.NewText(root, "亡者の市", 46f,
            new Color(0.95f, 0.8f, 1f), TextAlignmentOptions.Left, "Title");
        UITheme.PlaceTopLeft(title.rectTransform, 34f, 22f, 520f, 60f);

        TextMeshProUGUI subtitle = UITheme.NewText(root,
            "亡者のメダルで、ずっと続く強化を買う", 28f,
            new Color(0.68f, 0.6f, 0.8f), TextAlignmentOptions.Left, "Subtitle");
        UITheme.PlaceTopLeft(subtitle.rectTransform, 34f, 86f, 620f, 34f);

        // 所持コイン（数字だけ浮いていたのをラベル付きの札に入れる）
        UITheme.Chip chip = UITheme.NewChip(root, "亡者のメダル", CoinColor, "CoinChip");
        UITheme.PlaceTopRight(chip.root.rectTransform, 130f, 26f, 290f, 86f);

        if (deathCoinText != null)
        {
            chip.value.gameObject.SetActive(false);
            RectTransform valueRect = chip.value.rectTransform;
            deathCoinText.transform.SetParent(chip.root.rectTransform, false);
            UITheme.StyleText(deathCoinText, 32f, UITheme.Text,
                TextAlignmentOptions.Left);
            deathCoinText.overflowMode = TextOverflowModes.Overflow;
            RectTransform tr = deathCoinText.rectTransform;
            tr.anchorMin = valueRect.anchorMin;
            tr.anchorMax = valueRect.anchorMax;
            tr.offsetMin = valueRect.offsetMin;
            tr.offsetMax = valueRect.offsetMax;
        }

        // 区切り線
        Image line = UITheme.NewPanel(root,
            new Color(0.55f, 0.35f, 0.75f, 0.6f), "Divider");
        UITheme.PlaceTopStretch(line.rectTransform, 30f, 152f, 3f);
        chromeTitle = title; chromeSubtitle = subtitle; chromeChip = chip; chromeGlow = glow; chromeLine = line;

        // 閉じるボタン（★ 2026-10-26：見えていなかった。無ければ作り、必ずこの画面のいちばん上に置く）
        EnsureCloseButton(root);
        if (closeButton != null)
        {
            UITheme.StyleButton(closeButton, CardPurple,
                new Color(0.95f, 0.85f, 1f), 36f);
            UITheme.PlaceTopRight(
                (RectTransform)closeButton.transform, 30f, 26f, 86f, 86f);
        }

        // 一覧は見出しの下へ
        if (itemContainer != null)
        {
            ScrollRect scroll = itemContainer.GetComponentInParent<ScrollRect>();
            if (scroll != null)
            {
                UITheme.Inset((RectTransform)scroll.transform, 30f, 176f, 30f, 28f);

                Image scrollImage = scroll.GetComponent<Image>();
                if (scrollImage != null)
                    scrollImage.color = new Color(0f, 0f, 0f, 0f);

                // ★ Viewportの画像はMaskが切り抜きに使っている。
                //   透明にすると中身がまるごと消えてしまうので、
                //   不透明のまま（描画はされない設定）にしておく。
                Transform viewport = scroll.transform.Find("Viewport");
                if (viewport != null)
                {
                    Image viewportImage = viewport.GetComponent<Image>();
                    if (viewportImage != null)
                        viewportImage.color = Color.white;

                    Mask mask = viewport.GetComponent<Mask>();
                    if (mask != null) mask.showMaskGraphic = false;
                }
            }
        }

        ApplyChromeArt(root, chromeTitle, chromeSubtitle, chromeChip, chromeGlow, chromeLine);
    }

    // ━━━ ★ 2026-10-25：生成AIの絵（UI/DeathShop）━━━
    //   背景＝骨と蝋燭の屋台に紫の布、見出し＝鎖で吊るした看板（死神と大鎌）、閉じる＝×、所持コイン＝革袋
    static Sprite DS(string name) => UIArt.Get("DeathShop/" + name);

    void ApplyChromeArt(RectTransform root, TextMeshProUGUI title, TextMeshProUGUI subtitle, UITheme.Chip chip, Image glow, Image line)
    {
        Sprite stall = DS("stall"), header = DS("header");
        if (stall == null || header == null) return;

        Image stallImg = CreateImage(root, Color.white, stall);
        stallImg.type = Image.Type.Sliced;
        stallImg.pixelsPerUnitMultiplier = 1f / 4f;   // 上の垂れ幕・柱・床は縁（伸ばさない）。真ん中の布だけ伸びる
        RectTransform sr = stallImg.rectTransform;
        sr.anchorMin = Vector2.zero; sr.anchorMax = Vector2.one;
        sr.offsetMin = new Vector2(-10f, -10f); sr.offsetMax = new Vector2(10f, 60f);
        stallImg.transform.SetSiblingIndex(0);
        if (glow != null) glow.gameObject.SetActive(false);
        if (line != null) line.gameObject.SetActive(false);

        // 看板：上の真ん中に、絵の縦横のまま
        const float headerWidth = 760f;
        float headerHeight = headerWidth * header.rect.height / header.rect.width;
        Image sign = CreateImage(root, Color.white, header);
        sign.preserveAspect = true;
        RectTransform hr = sign.rectTransform;
        hr.anchorMin = hr.anchorMax = new Vector2(0.5f, 1f);
        hr.pivot = new Vector2(0.5f, 1f);
        hr.anchoredPosition = new Vector2(0f, 10f);
        hr.sizeDelta = new Vector2(headerWidth, headerHeight);
        chromeSign = hr;

        // 見出しの文字は、看板の板の上に
        title.transform.SetParent(hr, false);
        RectTransform tr = title.rectTransform;
        tr.anchorMin = new Vector2(0.18f, 0.18f);
        tr.anchorMax = new Vector2(0.82f, 0.62f);
        tr.offsetMin = tr.offsetMax = Vector2.zero;
        title.alignment = TextAlignmentOptions.Center;
        title.color = new Color(1f, 0.92f, 0.78f);
        title.fontSize = 50f;
        title.outlineWidth = 0.2f;
        title.outlineColor = new Color32(30, 12, 8, 255);

        float below = headerHeight + 10f;
        UITheme.PlaceTopLeft(subtitle.rectTransform, 112f, below + 2f, 560f, 48f);   // 屋台の柱（左右 約100）の内側
        subtitle.color = new Color(0.9f, 0.82f, 1f);

        // 所持コイン：革袋の絵を左に
        UITheme.PlaceTopRight(chip.root.rectTransform, 112f, below - 12f, 280f, 86f);
        Sprite pouch = DS("pouch");
        Transform dot = chip.root.transform.Find("Dot");
        if (pouch != null && dot != null)
        {
            Image d = dot.GetComponent<Image>();
            d.sprite = pouch; d.color = Color.white; d.preserveAspect = true;
            ((RectTransform)dot).sizeDelta = new Vector2(64f, 52f);
        }

        // 閉じる：×の印（★ 2026-11-13 暗い屋台の上で見えなかったので、紙の丸い台に載せて「閉じる」の字も添える）
        EnsureCloseButton(root);   // 背景の屋台・看板を足した後に、もう一度いちばん上へ
        StyleCloseButton();

        // 一覧は、看板と所持コインの下から
        if (itemContainer != null)
        {
            ScrollRect scroll = itemContainer.GetComponentInParent<ScrollRect>();
            if (scroll != null) UITheme.Inset((RectTransform)scroll.transform, 108f, below + 90f, 116f, 130f);
        }
    }

    // ★ 2026-11-13 閉じるボタンの見た目：紙色の丸い台 ＋ × ＋ 下に「閉じる」
    void StyleCloseButton()
    {
        if (closeButton == null) return;
        RectTransform rt = (RectTransform)closeButton.transform;
        Image img = closeButton.GetComponent<Image>();
        if (img != null)
        {
            img.sprite = GeneratedSprites.Circle; img.type = Image.Type.Simple; img.preserveAspect = true;
            img.color = new Color(0.95f, 0.9f, 0.82f);
        }
        foreach (TextMeshProUGUI t in closeButton.GetComponentsInChildren<TextMeshProUGUI>(true)) if (t.name != "Label" && t.name != "X") t.gameObject.SetActive(false);
        closeButton.transition = Selectable.Transition.ColorTint;
        UITheme.PlaceTopRight(rt, 28f, 24f, 112f, 112f);
        if (rt.Find("X") == null)
        {
            Sprite x = UIArt.Get("Kit/close");
            if (x != null) { Image xi = UIArt.Icon(rt, x, "X"); UITheme.Stretch(xi.rectTransform, 20f, 20f, 20f, 20f); }
            else { TextMeshProUGUI xt = UITheme.NewText(rt, "×", 64f, new Color(0.25f, 0.1f, 0.1f), TextAlignmentOptions.Center, "X"); xt.raycastTarget = false; UITheme.Stretch(xt.rectTransform); }
            TextMeshProUGUI label = UITheme.NewText(rt, "閉じる", 24f, new Color(1f, 0.92f, 0.78f), TextAlignmentOptions.Center, "Label");
            label.fontStyle = FontStyles.Bold; label.raycastTarget = false;
            TextOutline.Set(label, 0.25f, new Color32(30, 12, 8, 255));
            RectTransform lr = label.rectTransform;
            lr.anchorMin = new Vector2(0f, 0f); lr.anchorMax = new Vector2(1f, 0f); lr.pivot = new Vector2(0.5f, 1f);
            lr.anchoredPosition = new Vector2(0f, -2f); lr.sizeDelta = new Vector2(40f, 32f);
        }
    }

    // ★ 閉じるボタン：無ければ作る。この画面（root）の直下・いちばん上に置き、表示して押せるようにする
    //   （以前は別の親の下にあり、屋台の背景の後ろに隠れて押せなかった）
    void EnsureCloseButton(RectTransform root)
    {
        if (closeButton == null)
        {
            Image img = UITheme.NewPanel(root, Color.white, "CloseButton", true);
            img.sprite = UIArt.Get("Kit/close");
            img.type = Image.Type.Simple;
            img.preserveAspect = true;
            closeButton = img.gameObject.AddComponent<Button>();
            closeButton.onClick.AddListener(ClosePanel);
            UITheme.PlaceTopRight((RectTransform)closeButton.transform, 34f, 34f, 92f, 92f);
        }
        if (closeButton.transform.parent != root) closeButton.transform.SetParent(root, true);
        closeButton.gameObject.SetActive(true);
        closeButton.interactable = true;
        Graphic g = closeButton.targetGraphic != null ? closeButton.targetGraphic : closeButton.GetComponent<Graphic>();
        if (g != null) g.raycastTarget = true;
        closeButton.transform.SetAsLastSibling();
    }

    // 背景にただよう光を作る（豪華さを出すための飾り）
    void CreateAmbientSparkles(RectTransform root)
    {
        const int count = 7;
        ambientSparkles = new RectTransform[count];
        ambientSpeed = new float[count];
        ambientPhase = new float[count];

        for (int i = 0; i < count; i++)
        {
            Image img = UITheme.NewPanel(root,
                new Color(0.85f, 0.65f, 1f, 0.5f), "Ambient");
            img.sprite = GeneratedSprites.Sparkle;
            img.type = Image.Type.Simple;

            RectTransform rt = img.rectTransform;
            rt.anchorMin = rt.anchorMax = new Vector2(
                Random.Range(0.08f, 0.92f), 0f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = Vector2.one * Random.Range(14f, 30f);
            rt.anchoredPosition = new Vector2(0f, Random.Range(0f, 1600f));

            ambientSparkles[i] = rt;
            ambientSpeed[i] = Random.Range(18f, 46f);
            ambientPhase[i] = Random.Range(0f, 6.28f);
        }
    }

    void Update()
    {
        if (ambientSparkles == null) return;

        RectTransform root = (RectTransform)PanelObject.transform;
        float height = root.rect.height;
        if (height <= 1f) return;

        for (int i = 0; i < ambientSparkles.Length; i++)
        {
            RectTransform rt = ambientSparkles[i];
            if (rt == null) continue;

            Vector2 pos = rt.anchoredPosition;
            pos.y += ambientSpeed[i] * Time.unscaledDeltaTime;
            if (pos.y > height + 40f) pos.y = -40f;
            rt.anchoredPosition = pos;

            // ゆっくり明滅させる
            Image img = rt.GetComponent<Image>();
            if (img == null) continue;
            float a = 0.18f + 0.32f *
                (Mathf.Sin(Time.unscaledTime * 1.3f + ambientPhase[i]) + 1f) * 0.5f;
            img.color = new Color(0.85f, 0.65f, 1f, a);
            rt.localRotation = Quaternion.Euler(0f, 0f,
                Time.unscaledTime * 18f + ambientPhase[i] * 30f);
        }
    }

    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    // 全体を描き直す
    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    void RefreshUI()
    {
        EnsureCardHeight();
        if (DeathShopManager.Instance == null) return;

        EnsureContainerLayout();

        foreach (GameObject card in spawnedCards)
            if (card != null) Destroy(card);
        spawnedCards.Clear();

        foreach (DeathShopItemData item in DeathShopManager.Instance.shopItems)
        {
            if (item == null) continue;
            spawnedCards.Add(CreateOneCard(item));
        }

        if (GameManager.Instance != null && deathCoinText != null)
            deathCoinText.text = GameManager.Instance.deathCoins.ToString("N0");
    }

    // カードを並べる場所のレイアウトを整える
    // （子の幅を親に合わせないと、カードの幅が0になって見えなくなる）
    void EnsureContainerLayout()
    {
        if (itemContainer == null) return;

        FixScrollLayout();

        VerticalLayoutGroup layout =
            itemContainer.GetComponent<VerticalLayoutGroup>();
        if (layout == null)
            layout = itemContainer.gameObject.AddComponent<VerticalLayoutGroup>();

        layout.childControlWidth = true;
        layout.childForceExpandWidth = true;
        layout.childControlHeight = true;
        layout.childForceExpandHeight = false;

        ContentSizeFitter fitter =
            itemContainer.GetComponent<ContentSizeFitter>();
        if (fitter == null)
            fitter = itemContainer.gameObject.AddComponent<ContentSizeFitter>();

        // ★ 横は親に合わせる（中身に合わせると幅が潰れてしまう）
        //   縦だけカードの数に応じて伸ばす
        fitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
        fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
    }

    // ★ スクロール領域の形を直す
    //
    //   戦闘シーン側の死神ショップは、プレハブの設定が
    //   上書きされてViewportとContentの幅がつぶれていたため、
    //   カードが細い帯になっていた。ここで毎回直す。
    void FixScrollLayout()
    {
        ScrollRect scroll = itemContainer.GetComponentInParent<ScrollRect>();
        if (scroll == null) return;

        scroll.horizontal = false;

        RectTransform viewport = scroll.viewport != null
            ? scroll.viewport
            : scroll.transform.Find("Viewport") as RectTransform;

        if (viewport != null)
        {
            viewport.anchorMin = Vector2.zero;
            viewport.anchorMax = Vector2.one;
            viewport.pivot = new Vector2(0f, 1f);
            viewport.offsetMin = Vector2.zero;
            viewport.offsetMax = Vector2.zero;
        }

        RectTransform content = (RectTransform)itemContainer;
        content.anchorMin = new Vector2(0f, 1f);
        content.anchorMax = new Vector2(1f, 1f);
        content.pivot = new Vector2(0.5f, 1f);
        content.offsetMin = new Vector2(0f, content.offsetMin.y);
        content.offsetMax = new Vector2(0f, content.offsetMax.y);

        // 横スクロールバーは使わない
        Transform horizontal = scroll.transform.Find("Scrollbar Horizontal");
        if (horizontal != null) horizontal.gameObject.SetActive(false);
    }

    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    // 購入カードを1枚作る
    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    GameObject CreateOneCard(DeathShopItemData item)
    {
        DeathShopManager mgr = DeathShopManager.Instance;

        bool isSoldOut = mgr.IsSoldOut(item);
        bool chapterLocked = mgr.IsChapterLocked(item);   // ★ 2026-10-28：今の章ではここまで（章が進むと買える）
        int price = mgr.GetCurrentPrice(item);
        int count = mgr.GetPurchaseCount(item);
        int coins = GameManager.Instance != null ? GameManager.Instance.deathCoins : 0;
        bool canAfford = coins >= price;
        bool canBuy = !isSoldOut && !chapterLocked && canAfford;

        // -- カード本体 --
        GameObject card = new GameObject("DeathShopCard", typeof(RectTransform));
        card.transform.SetParent(itemContainer, false);

        Image bg = card.AddComponent<Image>();
        bg.sprite = GeneratedSprites.RoundedRect;
        bg.type = Image.Type.Sliced;
        bg.color = isSoldOut ? CardSoldOut : canAfford ? CardPurple : CardPoor;

        // ★ 2026-10-25：骨の飾りの木の札（売り切れは灰色の布をかけた札）。左の丸にアイコン
        Sprite rowArt = DS(isSoldOut ? "row_soldout" : "row");
        bool art = rowArt != null;
        if (art)
        {
            bg.sprite = rowArt;
            bg.pixelsPerUnitMultiplier = rowArt.rect.height / cardHeight;
            bg.color = canAfford || isSoldOut ? Color.white : new Color(0.75f, 0.72f, 0.78f);
        }

        RectTransform cardRect = (RectTransform)card.transform;
        cardRect.sizeDelta = new Vector2(0f, cardHeight);

        LayoutElement layout = card.AddComponent<LayoutElement>();
        layout.minHeight = cardHeight;
        layout.preferredHeight = cardHeight;

        // -- 今すぐ買える物は金の枠で囲う（どれが買えるか一目で分かる）--
        if (canBuy && !art)
        {
            Image frame = CreateImage(cardRect, new Color(1f, 0.78f, 0.3f, 0.9f),
                GeneratedSprites.RoundedRectOutline);
            frame.type = Image.Type.Sliced;
            RectTransform frameRect = frame.rectTransform;
            frameRect.anchorMin = Vector2.zero;
            frameRect.anchorMax = Vector2.one;
            frameRect.offsetMin = Vector2.zero;
            frameRect.offsetMax = Vector2.zero;
        }

        // -- 左端の帯 --
        Image accent = CreateImage(cardRect,
            isSoldOut ? new Color(0.4f, 0.4f, 0.45f)
                      : new Color(0.75f, 0.45f, 1f),
            GeneratedSprites.RoundedRect);
        accent.type = Image.Type.Sliced;
        RectTransform accentRect = accent.rectTransform;
        accentRect.anchorMin = new Vector2(0f, 0f);
        accentRect.anchorMax = new Vector2(0f, 1f);
        accentRect.pivot = new Vector2(0f, 0.5f);
        accentRect.anchoredPosition = Vector2.zero;
        accentRect.sizeDelta = new Vector2(14f, 0f);
        accent.gameObject.SetActive(!art);

        float textLeft = 38f;

        // -- アイコン（左）--
        // ★ 絵の札には左に丸い台があるので、アイコンが無い項目も死神コインの印を入れる
        Sprite iconSprite = item.icon != null ? item.icon : (art ? UIArt.Get("Icons/icon_deathcoin") : null);
        if (art) textLeft = 226f;
        if (iconSprite != null)
        {
            Image iconGlow = CreateImage(cardRect,
                new Color(0.8f, 0.55f, 1f, isSoldOut || art ? 0f : 0.3f),
                GeneratedSprites.RadialGlow);
            RectTransform glowRect = iconGlow.rectTransform;
            glowRect.anchorMin = glowRect.anchorMax = new Vector2(0f, 0.5f);
            glowRect.pivot = new Vector2(0f, 0.5f);
            glowRect.anchoredPosition = new Vector2(18f, 0f);
            glowRect.sizeDelta = new Vector2(170f, 170f);

            Image icon = CreateImage(cardRect, isSoldOut ? new Color(0.6f, 0.6f, 0.6f) : Color.white, iconSprite);
            icon.preserveAspect = true;
            RectTransform iconRect = icon.rectTransform;
            iconRect.anchorMin = iconRect.anchorMax = new Vector2(0f, 0.5f);
            iconRect.pivot = new Vector2(0f, 0.5f);
            iconRect.anchoredPosition = new Vector2(art ? 44f : 34f, 0f);
            iconRect.sizeDelta = art ? new Vector2(122f, 122f) : new Vector2(130f, 130f);
            textLeft = art ? 226f : 190f;
        }

        // -- 右側：購入ボタン（または強化ずみ）--
        const float buyWidth = 236f;

        if (chapterLocked)
        {
            Image wait = CreateImage(cardRect, new Color(0.3f, 0.3f, 0.36f), GeneratedSprites.RoundedRect);
            wait.type = Image.Type.Sliced;
            Sprite waitArt = DS("buy_disabled");
            if (waitArt != null) { wait.sprite = waitArt; wait.color = Color.white; wait.pixelsPerUnitMultiplier = waitArt.rect.height / 76f; }
            PlaceRight(wait.rectTransform, buyWidth, 0f, 90f);
            int next = mgr.NextChapterFor(item);
            TextMeshProUGUI waitText = CreateText(wait.rectTransform, next > 0 ? $"{next - 1}章クリアで" : "まだ買えない", 30f,
                new Color(0.86f, 0.82f, 0.92f), TextAlignmentOptions.Center);
            waitText.textWrappingMode = TextWrappingModes.NoWrap;
            StretchIn(waitText.rectTransform);
        }
        else if (isSoldOut)
        {
            Image done = CreateImage(cardRect, new Color(0.3f, 0.3f, 0.36f),
                GeneratedSprites.RoundedRect);
            done.type = Image.Type.Sliced;
            Sprite doneArt = DS("buy_disabled");
            if (doneArt != null) { done.sprite = doneArt; done.color = Color.white; done.pixelsPerUnitMultiplier = doneArt.rect.height / 76f; }
            PlaceRight(done.rectTransform, buyWidth, 0f, 90f);

            TextMeshProUGUI doneText = CreateText(done.rectTransform, "上限", 32f,
                new Color(0.78f, 0.78f, 0.84f), TextAlignmentOptions.Center);
            StretchIn(doneText.rectTransform);
        }
        else
        {
            Image buyBg = CreateImage(cardRect,
                canAfford ? new Color(0.55f, 0.3f, 0.75f)
                          : new Color(0.26f, 0.22f, 0.32f),
                GeneratedSprites.RoundedRect);
            buyBg.type = Image.Type.Sliced;
            buyBg.raycastTarget = true;
            Sprite buyArt = DS(canAfford ? "buy" : "buy_disabled");
            if (buyArt != null) { buyBg.sprite = buyArt; buyBg.color = Color.white; buyBg.pixelsPerUnitMultiplier = buyArt.rect.height / 100f; }
            PlaceRight(buyBg.rectTransform, buyWidth, 14f, 100f);

            TextMeshProUGUI priceTextUI = CreateText(buyBg.rectTransform,
                price.ToString("N0"), 46f,
                canAfford ? priceColor : priceShortColor,
                TextAlignmentOptions.Center);
            priceTextUI.textWrappingMode = TextWrappingModes.NoWrap;
            StretchIn(priceTextUI.rectTransform);

            // ★ 2026-11-26 買えない理由だけ、値段の下に（「タップで購入」は消した）
            if (!canAfford)
            {
                TextMeshProUGUI caption = CreateText(cardRect, "メダルが足りない", 25f,
                    priceShortColor, TextAlignmentOptions.Center);
                caption.textWrappingMode = TextWrappingModes.NoWrap;
                PlaceRight(caption.rectTransform, buyWidth + 20f, -56f, 34f);
            }

            if (canBuy)
            {
                Button buy = buyBg.gameObject.AddComponent<Button>();
                buy.targetGraphic = buyBg;
                DeathShopItemData captured = item;
                buy.onClick.AddListener(() => OnCardTapped(captured));
            }
        }

        // -- 項目名 --
        TextMeshProUGUI title = CreateText(cardRect, item.itemName, 36f,
            isSoldOut ? (art ? new Color(0.25f, 0.22f, 0.24f) : new Color(0.72f, 0.72f, 0.78f)) : textColor,
            TextAlignmentOptions.TopLeft);
        title.textWrappingMode = TextWrappingModes.NoWrap;
        title.overflowMode = TextOverflowModes.Overflow;
        title.enableAutoSizing = true; title.fontSizeMin = 24f; title.fontSizeMax = 36f;   // ★ 2026-11-13 全部出す（長い名前は少し小さく）
        RectTransform titleRect = title.rectTransform;
        titleRect.anchorMin = new Vector2(0f, 1f);
        titleRect.anchorMax = new Vector2(1f, 1f);
        titleRect.pivot = new Vector2(0f, 1f);
        titleRect.offsetMin = new Vector2(textLeft, 0f);
        titleRect.offsetMax = new Vector2(-(buyWidth + 40f), -16f);
        // 1行ぶんより少し高くしておく。ぎりぎりだと文字がまるごと消える
        titleRect.sizeDelta = new Vector2(titleRect.sizeDelta.x, 60f);

        // -- 説明文 --
        // ★ 2026-11-26 説明の文をやめて「今 ＞ 次」の数字（上限まで買った物は今の数字だけ）
        TextMeshProUGUI desc = CreateText(cardRect, NowNext(item, isSoldOut), 40f,
            isSoldOut && art ? new Color(0.32f, 0.28f, 0.3f) : descriptionColor, TextAlignmentOptions.Left);
        desc.textWrappingMode = TextWrappingModes.NoWrap;
        desc.enableAutoSizing = true; desc.fontSizeMin = 24f; desc.fontSizeMax = 40f;
        RectTransform descRect = desc.rectTransform;
        descRect.anchorMin = new Vector2(0f, 0f);
        descRect.anchorMax = new Vector2(1f, 1f);
        descRect.offsetMin = new Vector2(textLeft, 18f);
        descRect.offsetMax = new Vector2(-(buyWidth + 46f), -82f);

        return card;
    }

    // ━━━ ★ 2026-11-26 「今 ＞ 次」：買うと何がいくつになるか ━━━
    static string NowNext(DeathShopItemData item, bool atMax)
    {
        float v = item.effectValue;
        ShopManager shop = ShopManager.Instance;
        GameManager gm = GameManager.Instance;
        string Pair(float now, float next, string format = "0", string head = "", string tail = "")
        {
            string a = head + now.ToString(format) + tail;
            return atMax ? a : a + " ＞ " + head + next.ToString(format) + tail;
        }
        switch (item.effectType)
        {
            case DeathShopItemData.EffectType.UnlockWeaponSlot:
                return shop != null ? Pair(shop.unlockedWeaponSlots, shop.unlockedWeaponSlots + 1) : "";
            case DeathShopItemData.EffectType.UnlockAccessorySlot:
                return shop != null ? Pair(shop.unlockedAccessorySlots, shop.unlockedAccessorySlots + 1) : "";
            case DeathShopItemData.EffectType.UnlockSkillSlot:
                return shop != null ? Pair(shop.unlockedSkillSlots, shop.unlockedSkillSlots + 1) : "";
            case DeathShopItemData.EffectType.UnlockReserveSlot:
                return shop != null ? Pair(shop.unlockedReserveSlots, shop.unlockedReserveSlots + 1) : "";
            case DeathShopItemData.EffectType.IncreaseMaxSkillCost:
                return Pair(GameManager.SkillCostLimit, GameManager.SkillCostLimit + Mathf.RoundToInt(v));
            case DeathShopItemData.EffectType.IncreaseGoldMultiplier:
                return gm != null ? Pair(gm.goldMultiplier * 100f, (gm.goldMultiplier + v) * 100f, "0", "", "%") : "";
            case DeathShopItemData.EffectType.IncreaseAccessorySlot:
                return gm != null ? Pair(gm.maxAccessorySlots, gm.maxAccessorySlots + Mathf.RoundToInt(v)) : "";
            case DeathShopItemData.EffectType.IncreaseWeaponEquipSlot:
                return Pair(GameManager.WeaponEquipSlots, GameManager.WeaponEquipSlots + Mathf.RoundToInt(v));
            case DeathShopItemData.EffectType.IncreaseWeaponLevelCap:
            case DeathShopItemData.EffectType.IncreaseSkillLevelCap:
            case DeathShopItemData.EffectType.IncreaseAccessoryLevelCap:
            {
                int now = Mathf.Clamp(1 + Mathf.RoundToInt(DeathShopManager.SumEffect(item.effectType)), 0, LevelCaps.MaxBreaks);   // LevelCaps.Breaks と同じ式（限界突破が開く前でも数字を出す）
                return Pair(now, Mathf.Min(LevelCaps.MaxBreaks, now + Mathf.RoundToInt(v)), "0", "突破");
            }
            case DeathShopItemData.EffectType.BaseAttackUp:
            {
                float now = DeathShopManager.SumEffect(item.effectType);
                return Pair(now, now + v, "0.#", "+");
            }
            case DeathShopItemData.EffectType.BaseHpUp:
            {
                float now = HomeKinds.BaseHp + DeathShopManager.SumEffect(item.effectType);
                return Pair(now, now + v);
            }
            case DeathShopItemData.EffectType.BaseMpUp:
            {
                float now = HomeKinds.BaseMp + DeathShopManager.SumEffect(item.effectType);
                return Pair(now, now + v);
            }
            case DeathShopItemData.EffectType.ShopLevelUp:
                return Pair(ShopManager.ShopLevel, ShopManager.ShopLevel + Mathf.RoundToInt(v), "0", "Lv ");
        }
        return "";
    }

    // 右側に置く（カードの右端から内側へ）
    static void PlaceRight(RectTransform rt, float width, float offsetY, float height)
    {
        rt.anchorMin = rt.anchorMax = new Vector2(1f, 0.5f);
        rt.pivot = new Vector2(1f, 0.5f);
        rt.anchoredPosition = new Vector2(-24f, offsetY);
        rt.sizeDelta = new Vector2(width, height);
    }

    static void StretchIn(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = new Vector2(4f, 0f);
        rt.offsetMax = new Vector2(-4f, 0f);
    }

    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    // 購入
    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    void OnCardTapped(DeathShopItemData item)
    {
        if (DeathShopManager.Instance == null) return;

        // 購入に成功するとOnShopUpdatedでカードが作り直されるので、
        // 光らせる演出はパネル側（消えないオブジェクト）で再生する
        if (DeathShopManager.Instance.PurchaseItem(item))
            StartCoroutine(PlayPurchaseFlash());
    }

    // 購入できた時に画面を一瞬光らせる
    IEnumerator PlayPurchaseFlash()
    {
        if (deathShopPanel == null) yield break;

        Image flash = CreateImage((RectTransform)deathShopPanel.transform,
            new Color(1f, 0.9f, 0.5f, 0.35f), GeneratedSprites.RoundedRect);
        flash.type = Image.Type.Sliced;
        flash.transform.SetAsLastSibling();

        RectTransform rt = flash.rectTransform;
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;

        float duration = 0.25f;
        float t = 0f;
        Color start = flash.color;

        while (t < duration)
        {
            t += Time.unscaledDeltaTime;
            flash.color = new Color(start.r, start.g, start.b,
                Mathf.Lerp(start.a, 0f, t / duration));
            yield return null;
        }

        Destroy(flash.gameObject);
    }

    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    // UI部品
    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    static Image CreateImage(Transform parent, Color color, Sprite sprite)
    {
        GameObject obj = new GameObject("Image", typeof(RectTransform));
        obj.transform.SetParent(parent, false);

        Image img = obj.AddComponent<Image>();
        img.sprite = sprite;
        img.color = color;
        img.raycastTarget = false;
        return img;
    }

    TextMeshProUGUI CreateText(Transform parent, string text, float size, Color color,
                               TextAlignmentOptions align)
    {
        GameObject obj = new GameObject("Text", typeof(RectTransform));
        obj.transform.SetParent(parent, false);

        TextMeshProUGUI tmp = obj.AddComponent<TextMeshProUGUI>();
        if (Font != null) tmp.font = Font;
        tmp.text = text;
        tmp.fontSize = size;
        tmp.color = color;
        tmp.alignment = align;
        tmp.raycastTarget = false;
        return tmp;
    }
}
