using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System;
using System.Collections.Generic;

// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
// ★ 武器の詳細・強化画面
//
// 画面はコードで組み立てる（アンカー配置なので重なったり潰れたりしない）。
//
// ・現在値 → 次のレベルの値 を横に並べて、上がる数値を緑で表示する
//   （以前はLvタブを切り替えて見比べる必要があり分かりにくかった）
// ・強化に必要なゴールドと所持ゴールドを常に表示する
// ・属性や攻防は色の球ではなく、文字つきのバッジで表示する
// ★ 2026-10-27：文字を減らし、数字とアイコンで見せる（DetailKit）
//   ★と鍵はアイコンのボタン、Lv は「Lv 2 ●●○○○」、大事な4つ（理論火力・攻撃力・間隔・会心）は大きなタイル、
//   細かい数値は「くわしい数値 ▼」にしまう。狙う敵は1つを大きく出して左右で切り替え。
//   合成は材料の枠とゴールドだけ（長い説明は「？」で）
// ★ 2026-10-27：画面全体を、木の枠で囲んだカード1枚にまとめる（中は濃い茶色）。
//   上に名前、真ん中に武器の絵（レア度の色の光と輪）、左上に Lv、右に種類の丸いバッジ。
//   ステータスは4つを1列、狙う敵・刻印は暗い枠の中、合成はカードの一番下。
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
public class WeaponDetailPanelUI : MonoBehaviour
{
    [Header("=== パネル ===")]
    public GameObject detailPanel; // このパネル全体

    [Header("=== 色設定 ===")]
    public Color backgroundColor = new Color(0.96f, 0.93f, 0.85f);
    public Color headerColor = new Color(0.42f, 0.2f, 0.06f);
    public Color cardColor = Color.white;
    public Color textColor = new Color(0.22f, 0.13f, 0.06f);
    public Color subTextColor = new Color(0.5f, 0.42f, 0.33f);
    public Color improvedStatColor = new Color(0.1f, 0.6f, 0.15f);
    public Color shortGoldColor = new Color(0.8f, 0.2f, 0.2f);

    // 属性・種類のバッジ色
    static readonly Color RangedColor = new Color(0.25f, 0.5f, 0.85f);
    static readonly Color MeleeColor = new Color(0.85f, 0.35f, 0.25f);
    static readonly Color PhysicalColor = new Color(0.45f, 0.5f, 0.45f);
    static readonly Color MagicColor = new Color(0.45f, 0.35f, 0.85f);
    static readonly Color BloodColor = new Color(0.8f, 0.15f, 0.2f);
    static readonly Color AttackColor = new Color(0.85f, 0.4f, 0.2f);
    static readonly Color DefenseColor = new Color(0.25f, 0.55f, 0.75f);

    static readonly string[] RarityLabels = { "C", "R", "SR", "SSR", "UR" };
    static readonly Color[] RarityColors =
    {
        new Color(0.45f, 0.45f, 0.45f),
        new Color(0.2f, 0.6f, 0.25f),
        new Color(0.2f, 0.4f, 0.85f),
        new Color(0.55f, 0.2f, 0.8f),
        new Color(0.85f, 0.6f, 0.05f),
    };

    const int MaxLevel = 5;

    // カードの中の色（シーンに保存された色ではなく、ここで決める）
    static readonly Color CardCream = new Color(0.965f, 0.91f, 0.8f);
    static readonly Color CardSub = new Color(0.75f, 0.66f, 0.55f);
    static readonly Color CardGold = new Color(0.91f, 0.72f, 0.34f);
    static readonly Color CardGoldDark = new Color(0.59f, 0.41f, 0.16f);
    static readonly Color InsetColor = new Color(0.12f, 0.075f, 0.05f, 0.9f);
    static readonly Color InsetLine = new Color(0.43f, 0.28f, 0.16f);
    static readonly Color CardGreen = new Color(0.45f, 0.88f, 0.45f);
    static readonly Color ButtonDark = new Color(0.3f, 0.17f, 0.09f);
    static readonly Color ButtonRed = new Color(0.69f, 0.27f, 0.16f);
    static readonly Color TitleShadow = new Color(0.15f, 0.07f, 0.03f);
    const string UpHexLight = "#74E074";
    const float FooterHeight = 110f;

    // 現在表示中のデータ
    private InventoryItem currentItem;
    private UpgradePanelUI parentUI;

    // 組み立てたUIの参照
    private bool built = false;
    private RectTransform contentRoot;   // スクロールの中身
    private ScrollRect scroll;
    private TextMeshProUGUI titleText;
    private RectTransform topBarRect;
    private Button favoriteButton, lockButtonRef;
    private RectTransform bottomInfo;
    private bool showDetails;   // 「くわしい数値」を開いている
    private Button upgradeButton;
    private TextMeshProUGUI upgradeButtonLabel;

    TMP_FontAsset Font => GameFonts.Japanese;

    // ======================
    //  外部から呼ぶ関数
    // ======================

    public void OpenDetail(InventoryItem item, UpgradePanelUI parent) => OpenDetail(item, parent, false);

    // ★ 2026-11-01 focusEngrave：開いた時に刻印の所までスクロールする（作業台の「刻印」から）
    public void OpenDetail(InventoryItem item, UpgradePanelUI parent, bool focusEngrave)
    {
        currentItem = item;
        parentUI = parent;
        Engravings.EnsureRolled(item);
        focusEngraveOnOpen = focusEngrave;

        // パネルが未設定なら、このスクリプトが付いているオブジェクトを使う
        if (detailPanel == null) detailPanel = gameObject;
        detailPanel.SetActive(true);

        BuildUI();
        RefreshAll();
    }

    public void CloseDetail()
    {
        if (detailPanel != null) detailPanel.SetActive(false);
    }

    // ======================
    //  画面の組み立て
    // ======================
    void BuildUI()
    {
        if (built) return;
        built = true;

        // カードの中の色にそろえる（文字は明るく、強調は金、上がる所は明るい緑）
        textColor = CardCream;
        subTextColor = CardSub;
        improvedStatColor = CardGreen;
        shortGoldColor = new Color(0.95f, 0.62f, 0.35f);
        cardColor = InsetColor;
        headerColor = CardGold;

        RectTransform root = (RectTransform)detailPanel.transform;

        // 以前からシーンに置かれていた中身は使わないので隠す
        for (int i = root.childCount - 1; i >= 0; i--)
            root.GetChild(i).gameObject.SetActive(false);

        Image panelImage = detailPanel.GetComponent<Image>();
        if (panelImage == null) panelImage = detailPanel.AddComponent<Image>();
        panelImage.sprite = null;
        panelImage.color = backgroundColor;
        panelImage.raycastTarget = true; // 後ろのボタンを押せないようにする

        // ── カード（木の枠と、濃い茶色の中身）──
        RectTransform card = CreateRect("Card", root);
        Stretch(card, 14f, 10f, 14f, 8f);
        Image frame = CreateImage(card, Color.white, UIArt.Get("Kit/frame_wood"));
        if (frame.sprite != null) { frame.type = Image.Type.Sliced; frame.pixelsPerUnitMultiplier = 0.42f; }
        else { frame.sprite = GeneratedSprites.RoundedRect; frame.type = Image.Type.Sliced; frame.color = new Color(0.36f, 0.22f, 0.12f); }
        Stretch(frame.rectTransform, 0f, 0f, 0f, 0f);
        Image inner = CreateImage(card, Color.white, CardGradient);
        Stretch(inner.rectTransform, 28f, 28f, 28f, 28f);

        // ── 見出し（戻る・名前・鍵・★）──
        RectTransform topBar = CreateRect("TopBar", card);
        SetTopBand(topBar, 44f, 76f);
        topBar.offsetMin = new Vector2(44f, topBar.offsetMin.y);
        topBar.offsetMax = new Vector2(-44f, topBar.offsetMax.y);

        Button back = CreateButton(topBar, "＜", 34f, OnBackButton, ButtonDark, CardCream);
        SetLeft((RectTransform)back.transform, 0f, 76f, 76f);
        AddRim(back.transform, CardGoldDark);

        titleText = CreateText(topBar, "", 48f, CardCream, TextAlignmentOptions.Center);
        GameFonts.UseHeavy(titleText);
        titleText.textWrappingMode = TextWrappingModes.NoWrap;
        titleText.enableAutoSizing = true; titleText.fontSizeMin = 26f; titleText.fontSizeMax = 48f;
        Stretch(titleText.rectTransform, 180f, 0f, 180f, 0f);
        TextOutline.Set(titleText, 0.22f, TitleShadow);

        topBarRect = topBar;   // ★と鍵のアイコンのボタンは、開くたびに作り直す（RefreshTopButtons）

        // 金の飾り線（真ん中にひし形）
        Image line = CreateImage(card, CardGoldDark, null);
        SetTopBand(line.rectTransform, 132f, 3f);
        line.rectTransform.offsetMin = new Vector2(44f, line.rectTransform.offsetMin.y);
        line.rectTransform.offsetMax = new Vector2(-44f, line.rectTransform.offsetMax.y);
        Image diamond = CreateImage(card, CardGold, null);
        diamond.rectTransform.anchorMin = diamond.rectTransform.anchorMax = new Vector2(0.5f, 1f);
        diamond.rectTransform.pivot = new Vector2(0.5f, 0.5f);
        diamond.rectTransform.anchoredPosition = new Vector2(0f, -133.5f);
        diamond.rectTransform.sizeDelta = new Vector2(16f, 16f);
        diamond.rectTransform.localEulerAngles = new Vector3(0f, 0f, 45f);

        // ── 中身（スクロール） ──
        scroll = CreateScrollView(card, out contentRoot);
        Stretch((RectTransform)scroll.transform, 40f, FooterHeight + 50f, 40f, 146f);

        VerticalLayoutGroup layout = contentRoot.gameObject.AddComponent<VerticalLayoutGroup>();
        layout.padding = new RectOffset(4, 4, 4, 24);
        layout.spacing = 12f;
        layout.childControlWidth = layout.childControlHeight = true;
        layout.childForceExpandWidth = true;
        layout.childForceExpandHeight = false;

        // ── カードの一番下（材料・ゴールド・合成ボタン） ──
        RectTransform bottomBar = CreateRect("BottomBar", card);
        bottomBar.anchorMin = new Vector2(0f, 0f);
        bottomBar.anchorMax = new Vector2(1f, 0f);
        bottomBar.pivot = new Vector2(0.5f, 0f);
        bottomBar.anchoredPosition = new Vector2(0f, 38f);
        bottomBar.sizeDelta = new Vector2(-88f, FooterHeight);

        Image barBg = CreateImage(bottomBar, new Color(0.27f, 0.16f, 0.09f), GeneratedSprites.RoundedRect);
        barBg.type = Image.Type.Sliced;
        Stretch(barBg.rectTransform, 0f, 0f, 0f, 0f);
        AddRim(bottomBar, CardGoldDark);
        bottomInfo = CreateRect("Info", bottomBar);   // 材料の枠・ゴールド・？（合成の状態が変わるたびに作り直す）
        Stretch(bottomInfo, 0f, 0f, 320f, 0f);

        upgradeButton = CreateButton(bottomBar, "強化", 34f, OnUpgradeButton, ButtonRed, CardCream);
        SetRight((RectTransform)upgradeButton.transform, 12f, 290f, FooterHeight - 24f);
        AddRim(upgradeButton.transform, CardGoldDark);
        GameFonts.UseHeavy(upgradeButton.GetComponentInChildren<TextMeshProUGUI>());
        upgradeButtonLabel = upgradeButton.GetComponentInChildren<TextMeshProUGUI>();
        TextOutline.Set(upgradeButtonLabel, 0.18f, TitleShadow);
    }

    // カードの中身の下地（上が少し明るい濃い茶色）
    static Sprite cardGradient;
    static Sprite CardGradient
    {
        get
        {
            if (cardGradient != null) return cardGradient;
            const int h = 64;
            Texture2D tex = new Texture2D(4, h, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            Color top = new Color(0.26f, 0.165f, 0.11f), bottom = new Color(0.155f, 0.095f, 0.06f);
            for (int y = 0; y < h; y++)
                for (int x = 0; x < 4; x++)
                    tex.SetPixel(x, y, Color.Lerp(bottom, top, y / (h - 1f)));
            tex.Apply();
            cardGradient = Sprite.Create(tex, new Rect(0, 0, 4, h), new Vector2(0.5f, 0.5f), 100f);
            return cardGradient;
        }
    }

    // 武器の絵の後ろの細い輪
    static Sprite ringSprite;
    internal static Sprite Ring   // ★ 2026-11-01 スキル・アクセサリの詳細（DetailHero）でも使う
    {
        get
        {
            if (ringSprite != null) return ringSprite;
            const int n = 256;
            Texture2D tex = new Texture2D(n, n, TextureFormat.RGBA32, false);
            float c = (n - 1) * 0.5f, r = n * 0.5f - 3f;
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float d = Mathf.Abs(Mathf.Sqrt((x - c) * (x - c) + (y - c) * (y - c)) - r);
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, Mathf.Clamp01(2f - d)));
                }
            tex.Apply();
            ringSprite = Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), 100f);
            return ringSprite;
        }
    }

    // 細い縁取り（ボタン・暗い枠）
    static void AddRim(Transform parent, Color color)
    {
        Image rim = CreateImage(parent, color, GeneratedSprites.RoundedRectOutline);
        rim.type = Image.Type.Sliced;
        rim.name = "Rim";
        Stretch(rim.rectTransform, 0f, 0f, 0f, 0f);
    }

    // ======================
    //  内容の更新
    // ======================
    void RefreshAll()
    {
        if (currentItem == null || currentItem.weaponData == null) return;

        WeaponData data = currentItem.weaponData;
        int lv = currentItem.level;
        bool isMax = lv >= MaxLevel;

        WeaponLevelData cur = data.GetLevelData(lv);
        WeaponLevelData next = isMax ? cur : data.GetLevelData(lv + 1);

        titleText.text = data.weaponName;

        RefreshTopButtons();

        float keep = scroll != null ? scroll.verticalNormalizedPosition : 1f;
        ClearChildren(contentRoot);

        BuildHero(data, lv, isMax);
        BuildStatsCard(data, lv, cur, next, isMax);
        BuildTargetingCard(data);
        BuildEffectsCard(data, lv, isMax);

        RefreshBottomBar(next, isMax);

        Canvas.ForceUpdateCanvases();
        if (scroll != null) scroll.verticalNormalizedPosition = keepScroll ? keep : 1f;
        keepScroll = false;
        if (focusEngraveOnOpen) { focusEngraveOnOpen = false; StartCoroutine(ScrollToEngrave()); }
    }

    bool focusEngraveOnOpen;
    System.Collections.IEnumerator ScrollToEngrave()
    {
        yield return null;
        Canvas.ForceUpdateCanvases();
        RectTransform card = EngraveCard;
        if (card == null || scroll == null || contentRoot == null) yield break;
        float contentH = contentRoot.rect.height, viewH = ((RectTransform)scroll.transform).rect.height;
        if (contentH <= viewH) yield break;
        float top = -card.anchoredPosition.y - 60f;   // 枠の上の辺（中身の上からの距離）
        scroll.verticalNormalizedPosition = Mathf.Clamp01(1f - top / (contentH - viewH));
    }

    bool keepScroll;   // 「くわしい数値」・狙う敵を切り替えた時は、見ている所のまま

    // ★と鍵：文字をやめてアイコンのボタンに
    void RefreshTopButtons()
    {
        if (favoriteButton != null) Destroy(favoriteButton.gameObject);
        if (lockButtonRef != null) Destroy(lockButtonRef.gameObject);
        favoriteButton = DetailKit.IconButton(topBarRect, currentItem.isFavorite ? "Icons/icon_star_on" : "Icons/icon_star_off",
            currentItem.isFavorite, OnFavoriteButton);
        SetRight((RectTransform)favoriteButton.transform, 0f, 76f, 76f);
        lockButtonRef = DetailKit.IconButton(topBarRect, "Icons/icon_lock", currentItem.isLocked, OnLockButton);
        SetRight((RectTransform)lockButtonRef.transform, 92f, 76f, 76f);
        foreach (Button b in new[] { favoriteButton, lockButtonRef })
        {
            Image bg = b.targetGraphic as Image;
            bool on = b == favoriteButton ? currentItem.isFavorite : currentItem.isLocked;
            if (bg != null) bg.color = on ? new Color(0.55f, 0.38f, 0.14f) : ButtonDark;
            AddRim(b.transform, CardGoldDark);
        }
    }

    // 武器の絵の場所：レア度の色の光と輪、左上に Lv、右に種類の丸いバッジ、下に説明1行
    void BuildHero(WeaponData data, int lv, bool isMax)
    {
        // ★ 2026-11-01 釣り合いを直す：下の枠と同じ暗い枠に入れ、絵を真ん中に。輪と絵を少し小さく、左の Lv・レア度を大きく
        RectTransform hero = CreateCard(400f);
        hero.name = "Hero";

        int rarity = (int)data.rarity;
        Color warm = Color.Lerp(new Color(0.62f, 0.45f, 0.28f), RarityColor(rarity), 0.35f);
        Vector2 center = new Vector2(0.5f, 0.5f);

        Image glow = CreateImage(hero, new Color(warm.r, warm.g, warm.b, 0.6f), GeneratedSprites.RadialGlow);
        PlaceCentered(glow.rectTransform, center, Vector2.zero, 480f);
        foreach (float size in new[] { 140f, 230f, 320f })
        {
            Image ring = CreateImage(hero, new Color(0.85f, 0.7f, 0.46f, 0.28f), Ring);
            PlaceCentered(ring.rectTransform, center, Vector2.zero, size);
        }

        Sprite art = data.weaponSprite != null ? data.weaponSprite : data.iconSprite;
        if (art != null)
        {
            Image shine = CreateImage(hero, new Color(1f, 0.86f, 0.6f, 0.35f), GeneratedSprites.RadialGlow);
            PlaceCentered(shine.rectTransform, center, Vector2.zero, 260f);
            Image w = CreateImage(hero, Color.white, art);
            w.preserveAspect = true;
            PlaceCentered(w.rectTransform, center, Vector2.zero, 310f);
            // 縦に長い絵（弓・槍など）は少し傾けて、大きく見せる
            if (art.rect.height > art.rect.width * 1.6f) w.rectTransform.localEulerAngles = new Vector3(0f, 0f, -28f);
        }

        // 左上：Lv の点・「Lv 3 / 5」・レア度（最大なら MAX）
        RectTransform pips = DetailKit.Pips(hero, lv, MaxLevel, 30f);
        SetBox(pips, 24f, -22f, pips.sizeDelta.x, 30f);
        TextMeshProUGUI lvText = CreateText(hero,
            $"<size=50%><color=#BFA88C>Lv </color></size>{lv}<size=50%><color=#BFA88C> / {MaxLevel}</color></size>",
            64f, CardCream, TextAlignmentOptions.BottomLeft);
        lvText.richText = true;
        GameFonts.UseHeavy(lvText);
        SetBox(lvText.rectTransform, 24f, -56f, 300f, 80f);
        TextOutline.Set(lvText, 0.2f, TitleShadow);
        RectTransform pill = DetailKit.Pill(hero, RarityLabel(rarity), RarityColor(rarity), Color.white, 48f, 30f);
        SetBox(pill, 24f, -146f, Mathf.Max(pill.sizeDelta.x, 84f), 48f);
        if (isMax)
        {
            RectTransform max = DetailKit.Pill(hero, "MAX", CardGold, new Color(0.3f, 0.17f, 0.04f), 48f, 28f);
            SetBox(max, 36f + Mathf.Max(pill.sizeDelta.x, 84f), -146f, max.sizeDelta.x, 48f);
        }
        // 左下：装備中かどうか
        if (currentItem != null && currentItem.isEquipped)
        {
            RectTransform eq = DetailKit.Pill(hero, "装備中", new Color(0.26f, 0.52f, 0.30f), Color.white, 40f, 22f);
            eq.anchorMin = eq.anchorMax = new Vector2(0f, 0f);
            eq.pivot = new Vector2(0f, 0f);
            eq.anchoredPosition = new Vector2(24f, 20f);
        }

        // 右：種類の丸いバッジ（遠近・属性・攻防）を縦に
        string[] labels =
        {
            data.moveType == WeaponMoveType.Melee ? "近接"
                : data.moveType == WeaponMoveType.InstantLaser ? "光線" : "遠距離",
            ElementLabel(data.element),
            data.weaponType == WeaponType.Attack ? "攻撃" : "防御",
        };
        string[] icons =
        {
            data.moveType == WeaponMoveType.Melee ? "Types/type_melee" : "Types/type_ranged",
            data.element == WeaponElement.Magic ? "Types/type_magic"
                : data.element == WeaponElement.Blood ? "Types/type_blood" : "Types/type_physical",
            data.weaponType == WeaponType.Attack ? "Types/type_attack" : "Types/type_defense",
        };
        Color[] colors =
        {
            data.moveType == WeaponMoveType.Melee ? MeleeColor : RangedColor,
            data.element == WeaponElement.Magic ? MagicColor
                : data.element == WeaponElement.Blood ? BloodColor : PhysicalColor,
            data.weaponType == WeaponType.Attack ? AttackColor : DefenseColor,
        };
        for (int i = 0; i < labels.Length; i++)
        {
            float top = 22f + i * 122f;   // ★ 2026-11-01 枠の高さ 400 に合わせて等間隔
            Image mark = DetailKit.Icon(hero, icons[i]);
            if (mark == null) { mark = CreateImage(hero, colors[i], GeneratedSprites.Circle); }
            PlaceTopRight(mark.rectTransform, 26f, top, 80f, 80f);
            TextMeshProUGUI l = CreateText(hero, labels[i], 24f, CardCream, TextAlignmentOptions.Center);
            PlaceTopRight(l.rectTransform, 12f, top + 78f, 108f, 32f);
            TextOutline.Set(l, 0.25f, TitleShadow);
        }

        // 下：説明（★ 2026-11-01 1行で「…」と切っていたのをやめ、絵の下に全文を折り返して出す）
        if (!string.IsNullOrEmpty(data.description))
        {
            TextMeshProUGUI desc = CreateText(contentRoot, data.description, 24f, CardSub, TextAlignmentOptions.Top);
            desc.textWrappingMode = TextWrappingModes.Normal;
            desc.overflowMode = TextOverflowModes.Overflow;
            desc.margin = new Vector4(16f, 0f, 16f, 6f);
        }
    }

    static void PlaceCentered(RectTransform rt, Vector2 anchor, Vector2 offset, float size)
    {
        rt.anchorMin = rt.anchorMax = anchor;
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = offset;
        rt.sizeDelta = new Vector2(size, size);
    }

    static void PlaceTopRight(RectTransform rt, float right, float top, float width, float height)
    {
        rt.anchorMin = rt.anchorMax = new Vector2(1f, 1f);
        rt.pivot = new Vector2(1f, 1f);
        rt.anchoredPosition = new Vector2(-right, -top);
        rt.sizeDelta = new Vector2(width, height);
    }

    // ステータス：大事な4つを大きなタイル（今 → 次。上がる所は緑）、細かい数値は「くわしい数値 ▼」の中
    void BuildStatsCard(WeaponData data, int lv, WeaponLevelData cur, WeaponLevelData next, bool isMax)
    {
        RectTransform head = AddSectionTitle(isMax ? "ステータス" : "強化すると", 170f);
        string N(string now, string nxt, bool up) => isMax ? now : DetailKit.ValueText(now, nxt, up, 0.5f, UpHexLight);

        // ★ 攻撃力（本体＋アクセサリ＋装備している武器の基礎攻撃力の合計）と、理論火力（攻撃力 × 攻撃参照率）
        //   装備している武器で変わる。装備していない武器は、装備した時の値（タイルの右上に「装備時」）
        int nextLv = isMax ? lv : lv + 1;
        float curTotal = AttackPowerCalc.Total(currentItem, lv), nextTotal = AttackPowerCalc.Total(currentItem, nextLv);
        float curFire = curTotal * cur.attackReferenceRate, nextFire = nextTotal * next.attackReferenceRate;
        string when = AttackPowerCalc.IsEquipped(currentItem) ? null : "装備時";

        float cycle = data.firingDuration + data.postFireDuration + data.chargingDuration;
        string hits = null;
        if (data.moveType == WeaponMoveType.Melee && data.weaponType == WeaponType.Attack)
        {
            List<UniqueEffect> eng = Engravings.Effective(currentItem);   // ★ 2026-11-01 この1本の刻印
            int curHits = MeleeWeapon.SlashCountFor(data, eng);
            int nextHits = curHits;
            hits = !isMax && nextHits > curHits ? $"×{curHits}→{nextHits}回" : $"×{curHits}回";
        }

        RectTransform statRow = CreateCard(178f);
        string power = N($"{curFire:0}", $"{nextFire:0}", nextFire > curFire + 0.01f);
        string attack = N($"{curTotal:0}", $"{nextTotal:0}", nextTotal > curTotal + 0.01f);
        string crit = N($"{cur.criticalRate * 100:0}<size=55%>%</size>", $"{next.criticalRate * 100:0}%", next.criticalRate > cur.criticalRate);
        string critNote = $"×{cur.criticalMultiplier:0.#}" + (!isMax && next.criticalMultiplier > cur.criticalMultiplier ? $"→{next.criticalMultiplier:0.#}" : "");
        StatCell(statRow, 0, "Types/stat_power", "理論火力", power, when);
        StatCell(statRow, 1, "Types/type_attack", "攻撃力", attack, when);
        StatCell(statRow, 2, "Types/stat_interval", "攻撃の間隔", $"{cycle:0.0}<size=55%>秒</size>", hits);
        StatCell(statRow, 3, "Types/stat_critical", "会心", crit, critNote);

        // 「くわしく ▼」は見出しの右（開いた時だけ細かい数値。両方 0 の行は出さない）
        Button toggle = CreateButton(head, "", 24f, () => { showDetails = !showDetails; keepScroll = true; RefreshAll(); },
            new Color(0f, 0f, 0f, 0f), CardSub);
        SetRight((RectTransform)toggle.transform, 8f, 180f, 48f);
        TextMeshProUGUI tl = toggle.GetComponentInChildren<TextMeshProUGUI>();
        tl.text = "くわしく";
        tl.alignment = TextAlignmentOptions.MidlineRight;
        Stretch(tl.rectTransform, 0f, 0f, 44f, 0f);
        Image chev = DetailKit.Icon(toggle.transform, "Kit/chevron_down");
        if (chev != null)
        {
            SetRight(chev.rectTransform, 6f, 34f, 34f);
            chev.color = CardGold;
            chev.rectTransform.localEulerAngles = showDetails ? new Vector3(0f, 0f, 180f) : Vector3.zero;
        }
        if (!showDetails) return;

        var rows = new List<(string icon, string label, float c, float n, string fmt)>
        {
            ("Types/type_attack", "基礎攻撃力", cur.attackPower, next.attackPower, "0.#"),
            ("Types/type_attack", "攻撃参照率", cur.attackReferenceRate * 100f, next.attackReferenceRate * 100f, "0'%'"),
            ("Types/type_defense", "基礎防御力", cur.defensePower, next.defensePower, "0.#"),
            ("Types/stat_pierce", "防御貫通", cur.defenseBreakRate * 100f, next.defenseBreakRate * 100f, "0'%'"),
        };
        rows.RemoveAll(r => Mathf.Approximately(r.c, 0f) && Mathf.Approximately(r.n, 0f));
        RectTransform card = CreateCard(rows.Count * 60f + 20f);
        float y = -10f;
        foreach (var row in rows)
        {
            Image ic = DetailKit.Icon(card, row.icon);
            if (ic != null) SetBox(ic.rectTransform, 24f, y - 6f, 44f, 44f);
            TextMeshProUGUI label = CreateText(card, row.label, 26f, subTextColor, TextAlignmentOptions.MidlineLeft);
            SetBox(label.rectTransform, 82f, y, 300f, 56f);
            bool up = row.n > row.c + 0.001f;
            TextMeshProUGUI val = CreateText(card, isMax ? row.c.ToString(row.fmt)
                : DetailKit.ValueText(row.c.ToString(row.fmt), row.n.ToString(row.fmt), up, 0.85f, UpHexLight), 30f, textColor, TextAlignmentOptions.MidlineRight);
            val.richText = true;
            GameFonts.UseHeavy(val);
            // ★ 2026-10-28：右の端から置く（以前は左からの位置で、カードの右からはみ出していた）
            val.rectTransform.anchorMin = new Vector2(0f, 1f); val.rectTransform.anchorMax = new Vector2(1f, 1f);
            val.rectTransform.pivot = new Vector2(1f, 1f);
            val.rectTransform.offsetMin = new Vector2(330f, y - 56f); val.rectTransform.offsetMax = new Vector2(-24f, y);
            val.enableAutoSizing = true; val.fontSizeMin = 18f; val.fontSizeMax = 30f;
            y -= 60f;
        }
    }

    // ステータスの1マス（4つを横に並べる）：上にアイコンと名前、真ん中に大きな数字、下に小さな注記
    void StatCell(RectTransform row, int index, string icon, string label, string value, string note)
    {
        RectTransform cell = CreateRect("Stat" + index, row);
        cell.anchorMin = new Vector2(index / 4f, 0f);
        cell.anchorMax = new Vector2((index + 1) / 4f, 1f);
        cell.offsetMin = cell.offsetMax = Vector2.zero;
        if (index > 0)
        {
            Image sep = CreateImage(cell, InsetLine, null);
            sep.rectTransform.anchorMin = new Vector2(0f, 0f);
            sep.rectTransform.anchorMax = new Vector2(0f, 1f);
            sep.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            sep.rectTransform.offsetMin = new Vector2(-1f, 20f);
            sep.rectTransform.offsetMax = new Vector2(1f, -20f);
        }
        Image ic = DetailKit.Icon(cell, icon);
        if (ic != null) SetBox(ic.rectTransform, 12f, -14f, 40f, 40f);
        TextMeshProUGUI l = CreateText(cell, label, 21f, CardSub, TextAlignmentOptions.MidlineLeft);
        l.textWrappingMode = TextWrappingModes.NoWrap;
        l.enableAutoSizing = true; l.fontSizeMin = 14f; l.fontSizeMax = 21f;
        BandFromTop(l.rectTransform, 14f, 40f, 56f, 6f);
        TextMeshProUGUI v = CreateText(cell, value, 50f, CardCream, TextAlignmentOptions.Center);
        v.richText = true;
        v.textWrappingMode = TextWrappingModes.NoWrap;
        v.enableAutoSizing = true; v.fontSizeMin = 24f; v.fontSizeMax = 50f;
        GameFonts.UseHeavy(v);
        BandFromTop(v.rectTransform, 58f, 66f, 6f, 6f);
        if (!string.IsNullOrEmpty(note))
        {
            TextMeshProUGUI n = CreateText(cell, note, 20f, CardSub, TextAlignmentOptions.Center);
            n.textWrappingMode = TextWrappingModes.NoWrap;
            BandFromTop(n.rectTransform, 128f, 32f, 4f, 4f);
        }
    }

    // 親の上から top の位置に、左右いっぱい（left・right を空ける）の帯
    static void BandFromTop(RectTransform rt, float top, float height, float left, float right)
    {
        rt.anchorMin = new Vector2(0f, 1f);
        rt.anchorMax = new Vector2(1f, 1f);
        rt.pivot = new Vector2(0.5f, 1f);
        rt.offsetMin = new Vector2(left, -top - height);
        rt.offsetMax = new Vector2(-right, -top);
    }

    // ★ 2026-10-25：狙う敵（武器ごとに選ぶ。次の戦いから効く）
    //   2026-10-27：7つ並べず、選んでいる1つを大きく（アイコン・名前・短い説明）。左右の矢印で切り替え
    static readonly string[] TargetIcons =
    {
        "target_nearest", "target_farthest", "target_hp_high", "target_hp_low", "target_threat", "target_near_player", "target_shooter",
    };
    static readonly string[] TargetShort =
    {
        "武器にいちばん近い敵", "射程でいちばん遠い敵", "HPがいちばん多い敵", "HPが少ない敵にとどめ",
        "脅威がいちばん高い敵", "自分に近い敵（身を守る）", "弓・投げる敵を先に",
    };

    void BuildTargetingCard(WeaponData data)
    {
        if (currentItem == null) return;
        AddSectionTitle("狙う敵");
        bool defense = data.weaponType == WeaponType.Defense;
        int count = WeaponTargeting.Names.Length;
        int index = (int)currentItem.targetPriority;

        RectTransform card = CreateCard(defense ? 270f : 170f);
        void Pick(int i)
        {
            currentItem.targetPriority = (TargetPriority)((i % count + count) % count);
            if (SaveManager.Instance != null) SaveManager.Instance.Save();
            keepScroll = true;
            RefreshAll();
        }
        Button left = ArrowButton(card, "Kit/arrow_left", "◀", () => Pick(index - 1));
        SetBox((RectTransform)left.transform, 16f, -30f, 90f, 110f);
        Button right = ArrowButton(card, "Kit/arrow_right", "▶", () => Pick(index + 1));
        SetBox((RectTransform)right.transform, 934f, -30f, 90f, 110f);
        ((RectTransform)right.transform).anchorMin = ((RectTransform)right.transform).anchorMax = new Vector2(1f, 1f);
        ((RectTransform)right.transform).pivot = new Vector2(1f, 1f);
        ((RectTransform)right.transform).anchoredPosition = new Vector2(-16f, -30f);

        Image ic = DetailKit.Icon(card, "Target/" + TargetIcons[Mathf.Clamp(index, 0, TargetIcons.Length - 1)]);
        if (ic != null) SetBox(ic.rectTransform, 130f, -20f, 120f, 120f);
        TextMeshProUGUI name = CreateText(card, WeaponTargeting.Names[index], 40f, textColor, TextAlignmentOptions.MidlineLeft);
        GameFonts.UseHeavy(name);
        SetBox(name.rectTransform, 270f, -26f, 560f, 60f);
        TextMeshProUGUI note = CreateText(card, TargetShort[Mathf.Clamp(index, 0, TargetShort.Length - 1)], 24f, subTextColor, TextAlignmentOptions.MidlineLeft);
        SetBox(note.rectTransform, 272f, -86f, 560f, 36f);
        // 何番目か（小さな点。選んでいる所だけ光る）
        for (int i = 0; i < count; i++)
        {
            Image dot = CreateImage(card, i == index ? CardGold : new Color(0.43f, 0.31f, 0.22f), GeneratedSprites.Circle);
            SetBox(dot.rectTransform, 272f + i * 26f, -132f, 14f, 14f);
        }

        if (defense)
        {
            // ★ 2026-10-26：押すたびに「弾を先に（いつもの）→ 敵を先に → 防ぐだけ（敵を攻撃しない）」
            int mode = currentItem.blockOnly ? 2 : currentItem.enemiesBeforeBullets ? 1 : 0;
            string[] labels = { "敵の弾を先に消す", "敵を先に狙う", "防ぐだけ（攻撃しない）" };
            bool changed = mode != 0;
            Button t = CreateButton(card, "", 28f, () =>
            {
                int next = (mode + 1) % 3;
                currentItem.enemiesBeforeBullets = next == 1;
                currentItem.blockOnly = next == 2;
                if (SaveManager.Instance != null) SaveManager.Instance.Save();
                keepScroll = true;
                RefreshAll();
            }, changed ? ButtonRed : new Color(0.24f, 0.15f, 0.09f), CardCream);
            SetBox((RectTransform)t.transform, 20f, -166f, 1000f, 84f);
            ((RectTransform)t.transform).anchorMax = new Vector2(1f, 1f);
            ((RectTransform)t.transform).sizeDelta = new Vector2(-40f, 84f);
            AddRim(t.transform, InsetLine);
            Image bi = DetailKit.Icon(t.transform, "Target/target_bullet_clear");
            if (bi != null) SetLeft(bi.rectTransform, 12f, 64f, 64f);
            TextMeshProUGUI tl = t.GetComponentInChildren<TextMeshProUGUI>();
            tl.text = labels[mode];
            tl.alignment = TextAlignmentOptions.MidlineLeft;
            Stretch(tl.rectTransform, 92f, 0f, 120f, 0f);
            for (int i = 0; i < 3; i++)
            {
                Image dot = CreateImage(t.transform, i == mode ? (changed ? Color.white : CardGold) : new Color(0.5f, 0.4f, 0.32f, 0.8f), GeneratedSprites.Circle);
                SetRight(dot.rectTransform, 24f + (2 - i) * 26f, 14f, 14f);
            }
        }
    }

    Button ArrowButton(Transform parent, string sprite, string fallback, Action onClick)
    {
        Button b = CreateButton(parent, "", 34f, onClick, new Color(0.24f, 0.15f, 0.09f), CardGold);
        Image ic = DetailKit.Icon(b.transform, sprite);
        TextMeshProUGUI l = b.GetComponentInChildren<TextMeshProUGUI>();
        if (ic != null) { Stretch(ic.rectTransform, 22f, 30f, 22f, 30f); l.text = ""; }
        else l.text = fallback;
        return b;
    }

    // 刻印：丸を上・下・上…とジグザグに並べる。長押しで効果の吹き出し（LongPressTip）
    //   ★ 2026-10-27：一覧の文字をやめ、宝石の丸だけにした。付いている物は明るく金の光、
    //   次の強化で付く物は緑の輪、まだの物は暗く「LvN」の札
    const float GemSize = 140f, GemRise = 54f;



    // 長押しの吹き出しの文：名前・数値・どうなるか・付く時




    void BuildEffectsCard(WeaponData data, int lv, bool isMax)
    {
        // ★ 2026-11-01 刻印の新しい仕組み（Engravings）：メイン1つ＋サブ3つ。枠はレア度と強化で開く
        //   押すと付け替え（カケラ。EngravePicker）、長押しで効果の吹き出し。下に効いている共鳴
        RectTransform head = AddSectionTitle("刻印", 300f);
        bool canSwap = Engravings.SwapUnlocked;   // ★ 2026-11-01 付け替えは2章の案内から
        TextMeshProUGUI hint = CreateText(head, canSwap ? $"押して付け替え　カケラ {Engravings.TotalFragments}" : "長押しで効果", 22f, CardSub, TextAlignmentOptions.MidlineRight);
        SetRight(hint.rectTransform, 0f, 300f, 40f);

        var resonances = Engravings.ActiveResonances(currentItem);
        float resoH = resonances.Count > 0 ? 12f + resonances.Count * 36f : 40f;
        RectTransform area = CreateCard(MainSize + 70f + resoH);
        area.name = "Engravings";
        engraveSlots.Clear();

        int open = Engravings.OpenSlots(currentItem);
        List<UniqueEffectType> fav = Engravings.Favorites(data);
        for (int i = 0; i < Engravings.Slots; i++)
        {
            bool main = i == 0;
            float size = main ? MainSize : SubSize;
            bool isOpen = i < open;
            UniqueEffect e = currentItem.engravings != null && i < currentItem.engravings.Length ? currentItem.engravings[i] : null;
            int at = Engravings.OpenLevel(data.rarity, i);
            bool isNext = !isOpen && at == lv + 1;

            RectTransform slot = CreateRect("EngraveSlot" + i, area);
            slot.anchorMin = slot.anchorMax = new Vector2(0f, 1f);
            slot.pivot = new Vector2(0.5f, 1f);
            slot.sizeDelta = new Vector2(size, size);
            float x = main ? 30f + MainSize * 0.5f : 60f + MainSize + 36f + (i - 1) * (SubSize + 44f) + SubSize * 0.5f;
            slot.anchoredPosition = new Vector2(x, main ? -22f : -22f - (MainSize - SubSize) * 0.5f);
            engraveSlots.Add(slot);

            // 後ろの光（付いている＝金、次の強化で開く＝緑、メインは金の輪）
            if (e != null || isNext)
            {
                Image glow = CreateImage(slot, e != null ? new Color(1f, 0.78f, 0.3f, main ? 0.6f : 0.4f) : new Color(0.35f, 0.85f, 0.4f, 0.6f),
                    e != null ? GeneratedSprites.RadialGlow : GeneratedSprites.Circle);
                glow.raycastTarget = false;
                float pad = e != null ? -size * 0.22f : -8f;
                Stretch(glow.rectTransform, pad, pad, pad, pad);
            }
            if (main)
            {
                Image ring = CreateImage(slot, CardGold, Ring);
                ring.raycastTarget = false;
                Stretch(ring.rectTransform, -10f, -10f, -10f, -10f);
            }

            Image disc = CreateImage(slot, isOpen ? Color.white : new Color(0.78f, 0.74f, 0.7f), null);
            Sprite round = UIArt.Get("Kit/btn_round");
            if (round != null) { disc.sprite = round; disc.preserveAspect = true; }
            else { disc.sprite = GeneratedSprites.Circle; disc.color = isOpen ? new Color(0.93f, 0.86f, 0.72f) : new Color(0.75f, 0.71f, 0.66f); }
            Stretch(disc.rectTransform, 0f, 0f, 0f, 0f);

            if (e != null)
            {
                Sprite gem = UIArt.Get("Gems/" + ItemCardView.GemFor(e.effectType));
                if (gem != null)
                {
                    Image g = UIArt.Icon(disc.rectTransform, gem, "Gem");
                    g.preserveAspect = true;
                    g.raycastTarget = false;
                    Stretch(g.rectTransform, size * 0.2f, size * 0.2f, size * 0.2f, size * 0.2f);
                }
                else
                {
                    TextMeshProUGUI t = CreateText(disc.rectTransform, Engravings.Name(e.effectType), 20f, textColor, TextAlignmentOptions.Center);
                    t.enableAutoSizing = true; t.fontSizeMin = 12f; t.fontSizeMax = 20f;
                    Stretch(t.rectTransform, 8f, 8f, 8f, 8f);
                }
            }
            else if (isOpen && canSwap)
            {
                TextMeshProUGUI plus = CreateText(disc.rectTransform, "＋", 40f, CardSub, TextAlignmentOptions.Center);
                plus.raycastTarget = false;
                Stretch(plus.rectTransform, 0f, 0f, 0f, 0f);
            }

            // 下の札：メイン／サブ、まだの枠は「LvN」（次の強化で開く物は「次」）、得意な物は「得意」
            string tag = main ? "メイン" : "サブ";
            Color tagBg = main ? CardGoldDark : new Color(0.42f, 0.36f, 0.32f);
            if (!isOpen) { tag = isNext ? "次" : $"Lv{at}"; tagBg = isNext ? improvedStatColor : new Color(0.42f, 0.36f, 0.32f); }
            else if (main && e != null && fav.Contains(e.effectType)) { tag = "得意 ×1.5"; tagBg = new Color(0.72f, 0.42f, 0.1f); }
            RectTransform pill = DetailKit.Pill(slot, tag, tagBg, Color.white, 34f, 20f);
            pill.anchorMin = pill.anchorMax = new Vector2(0.5f, 0f);
            pill.pivot = new Vector2(0.5f, 0.5f);
            pill.anchoredPosition = new Vector2(0f, -6f);
            LayoutElement pl = pill.GetComponent<LayoutElement>();
            pill.sizeDelta = new Vector2(pl != null && pl.preferredWidth > 0f ? pl.preferredWidth : 90f, 34f);

            int slotIndex = i;
            UniqueEffect ee = e;
            LongPressTip tip = LongPressTip.Add(disc, () => EffectTip(slotIndex, ee, isOpen, at, lv));
            if (isOpen)
            {
                Button b = disc.gameObject.AddComponent<Button>();
                b.targetGraphic = disc;
                b.transition = Selectable.Transition.None;
                b.onClick.AddListener(() =>
                {
                    if (tip != null && Time.unscaledTime - tip.LastHiddenAt < 0.15f) return;   // 長押しの吹き出しを閉じた指では開かない
                    if (!Engravings.SwapUnlocked) { StoryUI.Ensure(); StoryUI.Whisper(Engravings.LockedMessage); return; }
                    EngravePicker.Open(currentItem, slotIndex, transform, () => { keepScroll = true; RefreshAll(); QuickEquipUI.RefreshAll(); });
                });
            }
        }

        // 共鳴
        float ry = -(MainSize + 50f);
        if (resonances.Count == 0)
        {
            TextMeshProUGUI none = CreateText(area, canSwap ? "共鳴：メインとサブの組み合わせで効き目が増す（長押しで調べる）" : "刻印は強化すると開く。付け替えは2章を進めると使える", 20f, CardSub, TextAlignmentOptions.MidlineLeft);
            none.enableAutoSizing = true; none.fontSizeMin = 14f; none.fontSizeMax = 20f;
            SetBox(none.rectTransform, 24f, ry, 980f, 34f);
        }
        else
            foreach (var (r, sub) in resonances)
            {
                TextMeshProUGUI t = CreateText(area, $"<color=#F2C45A>共鳴「{r.name}」</color>　{Engravings.Name(r.main)} × {Engravings.Name(r.sub)}：{r.desc}", 22f, CardCream, TextAlignmentOptions.MidlineLeft);
                t.richText = true;
                t.enableAutoSizing = true; t.fontSizeMin = 14f; t.fontSizeMax = 22f;
                SetBox(t.rectTransform, 24f, ry, 980f, 34f);
                ry -= 36f;
            }
    }

    const float MainSize = 150f, SubSize = 112f;
    readonly List<RectTransform> engraveSlots = new List<RectTransform>();
    public RectTransform EngraveSlot(int i) => i >= 0 && i < engraveSlots.Count ? engraveSlots[i] : null;   // チュートリアルが使う
    public RectTransform EngraveCard => engraveSlots.Count > 0 ? (RectTransform)engraveSlots[0].parent : null;

    // 長押しの吹き出しの文：名前・数値（効き目を計算した値）・どうなるか・枠の状態・共鳴の候補
    string EffectTip(int slot, UniqueEffect e, bool isOpen, int at, int lv)
    {
        string where = slot == 0 ? "メインの枠（100%）" : $"サブの枠{slot}（{Engravings.SubRate * 100:0}%）";
        if (!isOpen) return $"<size=34><b>{where}</b></size>\n{(at == lv + 1 ? "<color=#7CE07A>次の強化で開く</color>" : $"<color=#B8ADA2>Lv{at}で開く</color>")}";
        if (e == null) return $"<size=34><b>{where}</b></size>\n" + (Engravings.SwapUnlocked ? "空いている。押して、カケラで刻印を付ける" : "空いている");
        UniqueEffect eff = Engravings.EffectiveAt(currentItem, slot) ?? e;
        string body = $"<size=34><b>{Engravings.Label(eff)}</b></size>\n{Engravings.Desc(e.effectType)}\n<color=#B8ADA2>{where}</color>";
        if (slot == 0 && Engravings.IsFavorite(currentItem.weaponData, e.effectType)) body += "　<color=#F2C45A>この武器の得意な刻印 ×1.5</color>";
        // 共鳴の候補
        List<string> res = new List<string>();
        if (slot == 0)
        {
            foreach (Engravings.Resonance r in Engravings.Resonances)
                if (r.main == e.effectType) res.Add($"{Engravings.Name(r.sub)}（サブ）→「{r.name}」{r.desc}");
        }
        else if (currentItem.engravings[0] != null)
        {
            Engravings.Resonance r = Engravings.Find(currentItem.engravings[0].effectType, e.effectType);
            if (r != null) res.Add($"<color=#F2C45A>共鳴中「{r.name}」</color>{r.desc}");
        }
        if (res.Count > 0) body += "\n" + string.Join("\n", res);
        return body;
    }

    // 下部バー：材料の枠（集まった数）・ゴールド・「？」（長い説明はここ）・合成ボタン
    void RefreshBottomBar(WeaponLevelData next, bool isMax)
    {
        // ★ 2026-10-22：合成（同じ物の重複＋ゴールド。足りない重複はかけらで）
        Synthesis.Plan plan = Synthesis.ForWeapon(currentItem);
        ClearChildren(bottomInfo);

        if (plan.capped)
        {
            // ★ 2026-10-28：上限（死神ショップで上げる）
            TextMeshProUGUI m = CreateText(bottomInfo, $"上限 Lv{plan.cap}<size=70%><color=#BFA88C>　死神ショップで解放</color></size>", 32f, CardGold, TextAlignmentOptions.MidlineLeft);
            m.richText = true;
            GameFonts.UseHeavy(m);
            Stretch(m.rectTransform, 28f, 0f, 0f, 0f);
        }
        else if (plan.isMax)
        {
            TextMeshProUGUI m = CreateText(bottomInfo, "最大レベル", 32f, subTextColor, TextAlignmentOptions.MidlineLeft);
            GameFonts.UseHeavy(m);
            Stretch(m.rectTransform, 28f, 0f, 0f, 0f);
        }
        else
        {
            // 1行に：材料の枠・集まった数・ゴールド・？
            int have = Mathf.Min(plan.have, plan.need);
            float slotSize = plan.need > 3 ? 44f : 54f;
            RectTransform slots = DetailKit.MaterialSlots(bottomInfo, have, plan.need, slotSize);
            float x = 20f;
            SetLeft(slots, x, slots.sizeDelta.x, slotSize);
            x += slots.sizeDelta.x + 6f;
            TextMeshProUGUI count = CreateText(bottomInfo, $"{have}/{plan.need}", 30f,
                have >= plan.need ? improvedStatColor : shortGoldColor, TextAlignmentOptions.MidlineLeft);
            GameFonts.UseHeavy(count);
            count.textWrappingMode = TextWrappingModes.NoWrap;
            SetLeft(count.rectTransform, x, 90f, 50f);
            x += count.GetPreferredValues().x + 18f;

            Image coin = DetailKit.Icon(bottomInfo, "Icons/icon_gold");
            if (coin != null) { SetLeft(coin.rectTransform, x, 34f, 34f); x += 40f; }
            TextMeshProUGUI gold = CreateText(bottomInfo, $"{plan.gold:N0}", 28f,
                plan.enoughGold ? textColor : shortGoldColor, TextAlignmentOptions.MidlineLeft);
            GameFonts.UseHeavy(gold);
            gold.textWrappingMode = TextWrappingModes.NoWrap;
            SetLeft(gold.rectTransform, x, 170f, 50f);

            Button help = DetailKit.HelpButton(bottomInfo, () => plan.CopiesLine + "\n" +
                (plan.enoughGold ? $"ゴールド {plan.gold:N0}（所持 {GoldNow():N0}）" : $"ゴールド {plan.gold:N0}（{plan.gold - GoldNow():N0} 足りない）"));
            SetRight((RectTransform)help.transform, 8f, 52f, 52f);
        }

        bool canUpgrade = !plan.isMax;   // 材料を選ぶ画面で、足りるか確かめる
        upgradeButton.interactable = canUpgrade;
        upgradeButtonLabel.text = plan.capped ? "上限" : plan.isMax ? "MAX" : "合成する";

        Image buttonImage = upgradeButton.targetGraphic as Image;
        if (buttonImage != null)
            buttonImage.color = canUpgrade ? ButtonRed : new Color(0.4f, 0.36f, 0.32f);
    }

    static int GoldNow() => GameManager.Instance != null ? GameManager.Instance.gold : 0;

    // ======================
    //  ボタンのイベント
    // ======================
    public void OnFavoriteButton()
    {
        if (InventoryManager.Instance == null || currentItem == null) return;
        InventoryManager.Instance.ToggleFavorite(currentItem.uniqueId);
        RefreshAll();
    }

    public void OnLockButton()
    {
        if (InventoryManager.Instance == null || currentItem == null) return;
        InventoryManager.Instance.ToggleLock(currentItem.uniqueId);
        RefreshAll();
    }

    public void OnUpgradeButton()
    {
        if (InventoryManager.Instance == null || currentItem == null) return;
        // ★ 2026-10-28：強化タブの作業台に、この武器を置いた状態で移る（以前はここで材料を選ぶ画面を開いていた）
        UpgradePanelUI.OpenOnBench(currentItem);
    }

    public void OnBackButton()
    {
        CloseDetail();
        if (parentUI != null) parentUI.ShowListPanel();
    }

    // 以前のLvタブ用（シーンのボタンが残っていても動くように残しておく）
    public void OnCurrentLvTab() { }
    public void OnNextLvTab() { }

    // ======================
    //  表示用の文字
    // ======================
    static string RarityLabel(int r)
        => r >= 0 && r < RarityLabels.Length ? RarityLabels[r] : "-";

    static Color RarityColor(int r)
        => r >= 0 && r < RarityColors.Length ? RarityColors[r] : RarityColors[0];

    static string ElementLabel(WeaponElement e)
    {
        switch (e)
        {
            case WeaponElement.Magic: return "魔法";
            case WeaponElement.Blood: return "血";
            default: return "物理";
        }
    }

    // その刻印が付くレベル（斬撃回数+ は、今の数に届いたレベル）




    // ======================
    //  UI部品
    // ======================
    // 見出し：金の文字と、右へのびる細い線（rightReserve の分は右に空ける。「くわしく」などを置く）
    RectTransform AddSectionTitle(string title, float rightReserve = 0f)
    {
        RectTransform row = CreateRect("Section_" + title, contentRoot);
        LayoutElement layout = row.gameObject.AddComponent<LayoutElement>();
        layout.minHeight = layout.preferredHeight = 52f;

        TextMeshProUGUI text = CreateText(row, title, 30f, CardGold, TextAlignmentOptions.BottomLeft);
        text.textWrappingMode = TextWrappingModes.NoWrap;
        Stretch(text.rectTransform, 4f, 4f, 0f, 0f);
        float w = text.GetPreferredValues(title).x;

        Image line = CreateImage(row, InsetLine, null);
        line.rectTransform.anchorMin = new Vector2(0f, 0f);
        line.rectTransform.anchorMax = new Vector2(1f, 0f);
        line.rectTransform.pivot = new Vector2(0.5f, 0f);
        line.rectTransform.offsetMin = new Vector2(w + 20f, 18f);
        line.rectTransform.offsetMax = new Vector2(-(rightReserve > 0f ? rightReserve + 12f : 0f), 20f);
        return row;
    }

    // 縦に積む暗い枠を1つ作る（細い縁取りつき）
    RectTransform CreateCard(float height)
    {
        Image card = CreateImage(contentRoot, InsetColor, GeneratedSprites.RoundedRect);
        card.type = Image.Type.Sliced;
        card.raycastTarget = false;
        AddRim(card.transform, InsetLine);

        LayoutElement layout = card.gameObject.AddComponent<LayoutElement>();
        layout.minHeight = layout.preferredHeight = height;

        return card.rectTransform;
    }

    static RectTransform CreateRect(string name, Transform parent)
    {
        GameObject obj = new GameObject(name, typeof(RectTransform));
        obj.transform.SetParent(parent, false);
        return (RectTransform)obj.transform;
    }

    static void Stretch(RectTransform rt, float left, float bottom, float right, float top)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = new Vector2(left, bottom);
        rt.offsetMax = new Vector2(-right, -top);
    }

    static void SetTopBand(RectTransform rt, float topOffset, float height)
    {
        rt.anchorMin = new Vector2(0f, 1f);
        rt.anchorMax = new Vector2(1f, 1f);
        rt.pivot = new Vector2(0.5f, 1f);
        rt.offsetMin = new Vector2(0f, -topOffset - height);
        rt.offsetMax = new Vector2(0f, -topOffset);
    }

    static void SetLeft(RectTransform rt, float left, float width, float height)
    {
        rt.anchorMin = new Vector2(0f, 0.5f);
        rt.anchorMax = new Vector2(0f, 0.5f);
        rt.pivot = new Vector2(0f, 0.5f);
        rt.anchoredPosition = new Vector2(left, 0f);
        rt.sizeDelta = new Vector2(width, height);
    }

    static void SetRight(RectTransform rt, float right, float width, float height)
    {
        rt.anchorMin = new Vector2(1f, 0.5f);
        rt.anchorMax = new Vector2(1f, 0.5f);
        rt.pivot = new Vector2(1f, 0.5f);
        rt.anchoredPosition = new Vector2(-right, 0f);
        rt.sizeDelta = new Vector2(width, height);
    }

    // カードの左上からの位置で配置する
    static void SetBox(RectTransform rt, float x, float y, float width, float height)
    {
        rt.anchorMin = new Vector2(0f, 1f);
        rt.anchorMax = new Vector2(0f, 1f);
        rt.pivot = new Vector2(0f, 1f);
        rt.anchoredPosition = new Vector2(x, y);
        rt.sizeDelta = new Vector2(width, height);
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
        TextMeshProUGUI tmp = rt.gameObject.AddComponent<TextMeshProUGUI>();
        if (Font != null) tmp.font = Font;
        tmp.text = text;
        tmp.fontSize = size;
        tmp.color = color;
        tmp.alignment = align;
        tmp.raycastTarget = false;
        return tmp;
    }

    Button CreateButton(Transform parent, string label, float fontSize, Action onClick,
                        Color bgColor, Color labelColor)
    {
        RectTransform rt = CreateRect("Button", parent);

        Image bg = rt.gameObject.AddComponent<Image>();
        bg.sprite = GeneratedSprites.RoundedRect;
        bg.type = Image.Type.Sliced;
        bg.color = bgColor;

        Button button = rt.gameObject.AddComponent<Button>();
        button.targetGraphic = bg;
        button.onClick.AddListener(() => onClick());

        TextMeshProUGUI text = CreateText(rt, label, fontSize, labelColor,
            TextAlignmentOptions.Center);
        Stretch(text.rectTransform, 4f, 0f, 4f, 0f);

        return button;
    }

    static ScrollRect CreateScrollView(Transform parent, out RectTransform content)
    {
        RectTransform rt = CreateRect("ScrollView", parent);
        Image hitArea = rt.gameObject.AddComponent<Image>();
        hitArea.color = new Color(1f, 1f, 1f, 0f);
        rt.gameObject.AddComponent<RectMask2D>();

        content = CreateRect("Content", rt);
        content.anchorMin = new Vector2(0f, 1f);
        content.anchorMax = new Vector2(1f, 1f);
        content.pivot = new Vector2(0.5f, 1f);
        content.anchoredPosition = Vector2.zero;
        content.sizeDelta = Vector2.zero;

        ContentSizeFitter fitter = content.gameObject.AddComponent<ContentSizeFitter>();
        fitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
        fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        ScrollRect scrollRect = rt.gameObject.AddComponent<ScrollRect>();
        scrollRect.viewport = rt;
        scrollRect.content = content;
        scrollRect.horizontal = false;
        scrollRect.vertical = true;
        scrollRect.scrollSensitivity = 30f;
        return scrollRect;
    }

    static void ClearChildren(Transform parent)
    {
        for (int i = parent.childCount - 1; i >= 0; i--)
        {
            GameObject child = parent.GetChild(i).gameObject;
            child.SetActive(false);
            Destroy(child);
        }
    }
}
