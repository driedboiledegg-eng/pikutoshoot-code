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
    public void OpenDetail(InventoryItem item, UpgradePanelUI parent, bool focusEngrave) => OpenDetail(item, parent, focusEngrave, 0);

    // ★ 2026-11-12 changedFrom：限界突破の直後に開く時、前の段（level）を渡すと「前 → 今」で変わった所を緑で出す
    int compareFromLevel;
    public void OpenDetail(InventoryItem item, UpgradePanelUI parent, bool focusEngrave, int changedFrom)
    {
        currentItem = item;
        parentUI = parent;
        Engravings.EnsureRolled(item);
        focusEngraveOnOpen = focusEngrave;
        swapHere = focusEngrave;
        compareFromLevel = changedFrom > 0 && changedFrom < item.level ? changedFrom : 0;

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
        if (compareFromLevel > 0)
        {
            // ★ 2026-11-12 限界突破の直後：「前 → 今」で、上がった所を緑で
            RectTransform note = CreateCard(60f);
            TextMeshProUGUI nt = CreateText(note, $"<color=#F2C45A>限界突破した！</color>　{LevelCaps.BreakLabel(compareFromLevel)} → {LevelCaps.BreakLabel(lv)}　<color={UpHexLight}>緑の値</color>が上がった所", 24f, CardCream, TextAlignmentOptions.Center);
            nt.richText = true;
            Stretch(nt.rectTransform, 12f, 0f, 12f, 0f);
            BuildStatsCard(data, compareFromLevel, data.GetLevelData(compareFromLevel), cur, false);
        }
        else BuildStatsCard(data, lv, cur, next, isMax);
        BuildTargetingCard(data);
        BuildEffectsCard(data, lv, isMax);

        RefreshBottomBar(next, isMax);

        Canvas.ForceUpdateCanvases();
        if (scroll != null) scroll.verticalNormalizedPosition = keepScroll ? keep : 1f;
        keepScroll = false;
        if (focusEngraveOnOpen) { focusEngraveOnOpen = false; StartCoroutine(ScrollToEngrave()); }
    }

    bool focusEngraveOnOpen;
    // ★ 2026-11-26：刻印の付け替えは、作業台の「刻印」から開いた時だけ（普通に開いた紙は読むだけ。する事は「強化 ＞」から）
    bool swapHere;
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
            TextMeshProUGUI desc = CreateText(contentRoot, StoryText.ItemText(data.description), 24f, CardSub, TextAlignmentOptions.Top);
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

    // ★ 2026-11-04 作り直し（docs/UI_SPEC.md §7-2）
    //   基本：理論火力（攻撃の回数）・攻撃の間隔・射程（近接は斬撃の半径）・会心 の4マス ＋ 軌道の図（この1本だけ）と、軌道・攻撃力・同時に狙う数
    //   くわしく：攻撃／軌道・動き／仕組み／入手 の4段
    int detailTab;
    static readonly string[] DetailTabs = { "攻撃", "軌道・動き", "仕組み", "入手" };

    void BuildStatsCard(WeaponData data, int lv, WeaponLevelData cur, WeaponLevelData next, bool isMax)
    {
        RectTransform head = AddSectionTitle(compareFromLevel > 0 ? "強化で変わった所（前 → 今）" : isMax ? "ステータス" : "強化すると", 170f);
        string N(string now, string nxt, bool up) => isMax ? now : DetailKit.ValueText(now, nxt, up, 0.5f, UpHexLight);

        int nextLv = isMax ? lv : lv + 1;
        float curTotal = AttackPowerCalc.Total(currentItem, lv), nextTotal = AttackPowerCalc.Total(currentItem, nextLv);
        float curFire = curTotal * cur.attackReferenceRate, nextFire = nextTotal * next.attackReferenceRate;
        string when = AttackPowerCalc.IsEquipped(currentItem) ? null : "装備時";
        bool melee = data.moveType == WeaponMoveType.Melee;
        bool guard = data.weaponType == WeaponType.Defense;

        // 攻撃の回数（近接＝斬撃の数（刻印込み）、遠距離＝連射の数）
        List<UniqueEffect> eng = Engravings.Effective(currentItem);
        int hitsNow = melee ? MeleeWeapon.SlashCountFor(data, eng) : Mathf.Max(1, data.burstCount);
        string hits = hitsNow > 1 ? (melee ? $"×{hitsNow}回" : $"×{hitsNow}発") : null;

        float cycle = data.firingDuration + data.postFireDuration + data.chargingDuration;
        RectTransform statRow = CreateCard(178f);
        string power = N($"{curFire:0}", $"{nextFire:0}", nextFire > curFire + 0.01f);
        string crit = N($"{cur.criticalRate * 100:0}<size=55%>%</size>", $"{next.criticalRate * 100:0}%", next.criticalRate > cur.criticalRate);
        string critNote = $"×{cur.criticalMultiplier:0.#}" + (!isMax && next.criticalMultiplier > cur.criticalMultiplier ? $"→{next.criticalMultiplier:0.#}" : "");
        StatCell(statRow, 0, "Types/stat_power", guard ? "守り" : "理論火力", guard ? $"{cur.defensePower:0.#}" : power, guard ? when : (hits ?? when));
        StatCell(statRow, 1, "Types/stat_interval", "攻撃の間隔", $"{cycle:0.0}<size=55%>秒</size>", null);
        StatCell(statRow, 2, "Types/stat_area", melee ? "斬撃の半径" : "射程", melee ? $"{data.slashRadius:0.0}" : $"{data.attackRange:0.0}", null);
        StatCell(statRow, 3, "Types/stat_critical", "会心", crit, critNote);

        // 軌道の図（この1本だけ）と、軌道・攻撃力・同時に狙う数
        BuildOrbitCard(data, cur, next, isMax, curTotal, nextTotal, when);

        // 「くわしく ▼」は見出しの右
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

        // 段の切り替え
        RectTransform tabs = CreateRect("DetailTabs", contentRoot);
        LayoutElement tabsLayout = tabs.gameObject.AddComponent<LayoutElement>();
        tabsLayout.minHeight = tabsLayout.preferredHeight = 56f;
        for (int i = 0; i < DetailTabs.Length; i++)
        {
            int idx = i;
            bool on = detailTab == i;
            Button b = CreateButton(tabs, DetailTabs[i], 22f, () => { detailTab = idx; keepScroll = true; RefreshAll(); },
                on ? CardGold : ButtonDark, on ? ButtonDark : CardCream);
            RectTransform br = (RectTransform)b.transform;
            br.anchorMin = new Vector2(i / (float)DetailTabs.Length, 0f); br.anchorMax = new Vector2((i + 1) / (float)DetailTabs.Length, 1f);
            br.offsetMin = new Vector2(i == 0 ? 0f : 4f, 4f); br.offsetMax = new Vector2(i == DetailTabs.Length - 1 ? 0f : -4f, -4f);
        }

        List<(string label, string value)> rows = new List<(string, string)>();
        string V(float c, float n, string fmt) => isMax || Mathf.Approximately(c, n) ? c.ToString(fmt) : DetailKit.ValueText(c.ToString(fmt), n.ToString(fmt), n > c + 0.001f, 0.85f, UpHexLight);
        switch (detailTab)
        {
            case 0:
                rows.Add(("基礎攻撃力", V(cur.attackPower, next.attackPower, "0.#")));
                rows.Add(("攻撃参照率", V(cur.attackReferenceRate * 100f, next.attackReferenceRate * 100f, "0'%'")));
                if (cur.defensePower > 0f || next.defensePower > 0f) rows.Add(("基礎防御力（守りの強さ）", V(cur.defensePower, next.defensePower, "0.#")));
                if (cur.defenseBreakRate > 0f || next.defenseBreakRate > 0f) rows.Add(("敵の防御を貫く", V(cur.defenseBreakRate * 100f, next.defenseBreakRate * 100f, "0'%'")));
                rows.Add(("会心率", V(cur.criticalRate * 100f, next.criticalRate * 100f, "0'%'")));
                rows.Add(("会心の倍率", V(cur.criticalMultiplier, next.criticalMultiplier, "0.#'倍'")));
                rows.Add((melee ? "斬撃の数（刻印込み）" : "弾の数（連射）", $"×{hitsNow}"));
                if (melee) rows.Add(("斬撃の半径", $"{data.slashRadius:0.0}"));
                rows.Add(("ノックバック", $"{data.hitKnockback:0.0}"));
                if (data.twinStrike) rows.Add(("二連撃", "あり"));
                if (cur.maxTargetCount > 0 || next.maxTargetCount > 0) rows.Add(("同時に狙う数", V(cur.maxTargetCount, next.maxTargetCount, "0")));
                if (cur.maxBulletIntercept > 0 || next.maxBulletIntercept > 0) rows.Add(("防げる弾の数", V(cur.maxBulletIntercept, next.maxBulletIntercept, "0")));
                if (cur.maxDamagePercent < 100f) rows.Add(("1発の上限（敵のHPの）", V(cur.maxDamagePercent, next.maxDamagePercent, "0'%'")));
                break;
            case 1:
                rows.Add(("軌道の半径（通常 → 長押し）", $"{data.defaultRadius:0.0} → {data.altRadius:0.0}"));
                rows.Add(("回る速さ（通常 → 長押し）", $"{data.orbitSpeed:0} → {data.orbitSpeedAtMax:0}"));
                rows.Add(("軌道の形", data.orbitShape == OrbitShape.Circle ? "円" : $"楕円（縦 {data.orbitEllipseRatio:0.0}）"));
                if (Mathf.Abs(data.orbitPrecessionSpeed) > 0.01f) rows.Add(("軌道の回転（歳差）", $"{data.orbitPrecessionSpeed:0}"));
                rows.Add(("切り替えの時間", $"{data.radiusChangeTime:0.0}秒"));
                rows.Add((melee ? "届く距離" : "射程", $"{data.attackRange:0.0}"));
                if (!melee) rows.Add(("弾の速さ", $"{data.projectileSpeed:0}"));
                if (data.burstCount > 1) rows.Add(("連射の間", $"{data.burstInterval:0.00}秒 ×{data.burstCount}"));
                rows.Add(("撃つ／休み／溜め", $"{data.firingDuration:0.0} / {data.postFireDuration:0.0} / {data.chargingDuration:0.0}秒"));
                if (melee) rows.Add(("突進の速さ", $"{data.dashSpeed:0}"));
                rows.Add((melee ? "振り方" : "構え", melee ? data.meleeMotion.ToString() : data.rangedMotion.ToString()));
                break;
            case 2:
                foreach (string line in MechanicLines(data)) rows.Add(("・", line));
                if (eng != null) foreach (UniqueEffect e in eng) if (e != null) rows.Add(("刻印", $"{Engravings.Label(e)}　{Engravings.Desc(e.effectType)}"));
                if (rows.Count == 0) rows.Add(("", "この武器だけの仕組みは無い（説明の通り）"));
                break;
            default:
                {
                    EncyclopediaDatabase.Build();
                    EncyclopediaDatabase.WeaponEntry we = EncyclopediaDatabase.GetWeapon(data);
                    List<string> from = new List<string>();
                    if (we != null) foreach (var en in we.droppedBy) if (en != null && EncyclopediaDatabase.IsKnown(en)) from.Add(en.displayName);
                    rows.Add(("落とす敵", from.Count > 0 ? string.Join("・", from) : "—"));
                    List<string> st = new List<string>();
                    if (we != null) foreach (StageData sd in we.dropStages) if (sd != null && StageProgress.IsUnlocked(sd)) st.Add(sd.stageName);
                    rows.Add(("出る場所", st.Count > 0 ? string.Join("・", st) : "—"));
                    rows.Add(("ショップ", we != null && we.inShop ? $"並ぶことがある（{ShopManager.WeaponPrice(data):N0} G）" : "並ばない"));
                    if (data.stealResult != null) rows.Add(("敵から奪うと", data.stealResult.weaponName));
                    rows.Add(("分解すると", $"ゴールド +{DecomposeGold(lv):N0}　かけら +{DecomposeShards(lv)}" + (Engravings.OpenSlots(currentItem) > 0 ? "　刻印のカケラ" : "")));
                    rows.Add(("レア度", RarityLabels[Mathf.Clamp((int)data.rarity, 0, 4)]));
                }
                break;
        }
        KeyValueCard(rows);
    }

    static int DecomposeGold(int level) => level switch { 1 => 50, 2 => 120, 3 => 250, 4 => 450, 5 => 700, _ => 50 };
    static int DecomposeShards(int level) => level switch { 1 => 1, 2 => 3, 3 => 6, 4 => 10, 5 => 15, _ => 1 };

    // 名前と値の行を積んだ暗い枠（値が長い時は折り返す）
    void KeyValueCard(List<(string label, string value)> rows)
    {
        float lineH = 58f;
        List<float> heights = new List<float>();
        float total = 20f;
        foreach (var r in rows)
        {
            bool longText = r.value.Length > 22;
            float h = longText ? lineH + 30f : lineH;
            heights.Add(h); total += h;
        }
        RectTransform card = CreateCard(total);
        float y = -10f;
        for (int i = 0; i < rows.Count; i++)
        {
            var r = rows[i];
            bool longText = heights[i] > lineH;
            TextMeshProUGUI label = CreateText(card, r.label, 24f, CardSub, TextAlignmentOptions.MidlineLeft);
            SetBox(label.rectTransform, 24f, y, 330f, lineH);
            TextMeshProUGUI val = CreateText(card, r.value, 26f, CardCream, longText ? TextAlignmentOptions.TopLeft : TextAlignmentOptions.MidlineRight);
            val.richText = true;
            val.textWrappingMode = longText ? TextWrappingModes.Normal : TextWrappingModes.NoWrap;
            val.rectTransform.anchorMin = new Vector2(0f, 1f); val.rectTransform.anchorMax = new Vector2(1f, 1f);
            val.rectTransform.pivot = new Vector2(1f, 1f);
            val.rectTransform.offsetMin = new Vector2(longText ? 24f : 340f, y - heights[i] + 4f); val.rectTransform.offsetMax = new Vector2(-24f, longText ? y - 30f : y);
            if (!longText) { val.enableAutoSizing = true; val.fontSizeMin = 16f; val.fontSizeMax = 26f; }
            if (longText) { label.alignment = TextAlignmentOptions.TopLeft; SetBox(label.rectTransform, 24f, y, 600f, 30f); }
            Image line = CreateImage(card, InsetLine, null);
            line.rectTransform.anchorMin = new Vector2(0f, 1f); line.rectTransform.anchorMax = new Vector2(1f, 1f);
            line.rectTransform.offsetMin = new Vector2(20f, y - heights[i] - 1f); line.rectTransform.offsetMax = new Vector2(-20f, y - heights[i] + 1f);
            y -= heights[i];
        }
    }

    // 軌道の図：この1本だけの軌道（通常＝金、長押し＝薄い金。楕円もそのまま）と、右に軌道・攻撃力・同時に狙う数
    void BuildOrbitCard(WeaponData data, WeaponLevelData cur, WeaponLevelData next, bool isMax, float curTotal, float nextTotal, string when)
    {
        RectTransform card = CreateCard(250f);
        Image win = CreateImage(card, new Color(0.06f, 0.04f, 0.03f, 1f), GeneratedSprites.RoundedRect);
        win.type = Image.Type.Sliced;
        SetBox(win.rectTransform, 12f, -12f, 226f, 226f);
        float yRatio = data.orbitShape == OrbitShape.Ellipse ? data.orbitEllipseRatio : 1f;
        float fit = Mathf.Max(data.altRadius, data.defaultRadius) * Mathf.Max(1f, yRatio) + 0.4f;
        float ppu = 113f / Mathf.Max(0.5f, fit);
        HomeKit.RingImage(win.transform, new Color(0.88f, 0.70f, 0.25f, 0.35f), data.altRadius * 2f * ppu, "Alt", yRatio);
        HomeKit.RingImage(win.transform, new Color(0.88f, 0.70f, 0.25f, 0.95f), data.defaultRadius * 2f * ppu, "Orbit", yRatio);
        Image me = HomeKit.Dot(win.transform, new Color(0.31f, 0.82f, 0.91f), 18f, "Me");
        HomeKit.Center(me.rectTransform, 14f, 20f);
        Image dot = HomeKit.Dot(win.transform, new Color(0.95f, 0.85f, 0.55f), 14f, "Weapon");
        HomeKit.Center(dot.rectTransform, 14f, 14f, data.defaultRadius * ppu, 0f);
        TextMeshProUGUI cap = CreateText(win.transform, "軌道（薄い輪＝長押し）", 16f, CardSub, TextAlignmentOptions.Bottom);
        Stretch(cap.rectTransform, 6f, 6f, 6f, 6f);

        List<(string label, string value)> rows = new List<(string, string)>();
        rows.Add(("軌道", $"{data.defaultRadius:0.0} → {data.altRadius:0.0}"));
        rows.Add(("攻撃力" + (when != null ? "（装備時）" : ""), isMax || Mathf.Approximately(curTotal, nextTotal) ? $"{curTotal:0}" : DetailKit.ValueText($"{curTotal:0}", $"{nextTotal:0}", nextTotal > curTotal + 0.01f, 0.7f, UpHexLight)));
        if (cur.maxTargetCount > 0) rows.Add(("同時に狙う数", $"{cur.maxTargetCount}体"));
        if (cur.maxBulletIntercept > 0) rows.Add(("防げる弾", $"{cur.maxBulletIntercept}発"));
        rows.Add(("回る速さ", $"{data.orbitSpeed:0} → {data.orbitSpeedAtMax:0}"));
        float y = -14f;
        foreach (var r in rows)
        {
            TextMeshProUGUI label = CreateText(card, r.label, 22f, CardSub, TextAlignmentOptions.MidlineLeft);
            SetBox(label.rectTransform, 256f, y, 220f, 44f);
            TextMeshProUGUI val = CreateText(card, r.value, 26f, CardCream, TextAlignmentOptions.MidlineRight);
            val.richText = true;
            val.rectTransform.anchorMin = new Vector2(0f, 1f); val.rectTransform.anchorMax = new Vector2(1f, 1f);
            val.rectTransform.pivot = new Vector2(1f, 1f);
            val.rectTransform.offsetMin = new Vector2(470f, y - 44f); val.rectTransform.offsetMax = new Vector2(-24f, y);
            y -= 46f;
        }
    }

    // その武器だけの仕組み（WeaponData の値から）
    static List<string> MechanicLines(WeaponData d)
    {
        List<string> lines = new List<string>();
        if (d.HasBloom) lines.Add($"花が咲く：{d.bloomDuration:0.#}秒・半径 {d.bloomRadius:0.#}・{d.bloomDamageRate * 100f:0}%");
        if (d.armorShred > 0f) lines.Add($"鎧を削る：{d.armorShred * 100f:0}%（砕くと ×{d.shatterBonus:0.#}）");
        if (d.stunOnHit > 0f) lines.Add($"当たると止める：{d.stunOnHit:0.#}秒");
        if (d.releaseShockwave > 0f) lines.Add($"離すと衝撃波：{d.releaseShockwave:0.#}");
        if (d.fissureSeconds > 0f) lines.Add($"地割れ：{d.fissureSeconds:0.#}秒・半径 {d.fissureRadius:0.#}・{d.fissureDamageRate * 100f:0}%");
        if (d.spinRounds > 0) lines.Add($"回転：{d.spinRounds}回" + (d.spinPull > 0f ? $"・引き寄せ {d.spinPull:0.#}" : ""));
        if (d.blockStackBonus > 0f) lines.Add($"防ぐたびに強くなる：+{d.blockStackBonus * 100f:0}%");
        if (d.spinGuardSeconds > 0f) lines.Add($"回転の守り：{d.spinGuardSeconds:0.#}秒");
        if (d.fuseSeconds > 0f) lines.Add($"導火線：{d.fuseSeconds:0.#}秒・半径 {d.fuseRadius:0.#}");
        if (d.releaseVolley > 0) lines.Add($"離すと一斉射：{d.releaseVolley}発");
        if (d.bannerSeconds > 0f) lines.Add($"旗：{d.bannerSeconds:0.#}秒・半径 {d.bannerRadius:0.#}・×{d.bannerPower:0.##}");
        if (d.pullDistance > 0f) lines.Add($"引き寄せ：{d.pullDistance:0.#}");
        if (d.bigShotEvery > 0) lines.Add($"{d.bigShotEvery}本に1本が大きな弾：×{d.bigShotPower:0.#}" + (d.bigShotPierce ? "・貫く" : ""));
        if (d.distancePowerMax > 1f) lines.Add($"遠い敵ほど強い：射程いっぱいで×{d.distancePowerMax:0.#}");
        if (d.smallTargetBonus > 1f) lines.Add($"小さい敵に×{d.smallTargetBonus:0.#}（最大HP {d.smallTargetHpMax:0}以下）");
        if (d.spreadCount > 1) lines.Add($"扇にばらまく：{d.spreadCount}発");
        if (d.hitboxGrowScale > 1f) lines.Add($"当てた敵の当たり判定が大きくなる：×{d.hitboxGrowScale:0.#}・{d.hitboxGrowSeconds:0.#}秒");
        if (d.allAroundStrike) lines.Add("一振りで周り全方位に当たる");
        if (d.backstabBonus > 1f) lines.Add($"背後（画面の上側）から当てると×{d.backstabBonus:0.#}");
        if (d.alwaysPierce) lines.Add("弾がいつも敵を貫く");
        if (d.mirrorTwin) lines.Add("公転の反対側に分身がもう1本");
        if (d.preferDamagedBullets) lines.Add("削り残した弾を先に狙う");
        if (d.boomerangFlight) lines.Add("手元へ戻る" + (d.returnPower != 1f ? $"（帰りは×{d.returnPower:0.#}）" : ""));
        if (d.placeGuardSeconds > 0f) lines.Add($"回る守りを置く：{d.placeGuardSeconds:0.#}秒" + (d.placeGuardReflect ? "・弾を敵へ返す" : ""));
        if (d.missPlaceSeconds > 0f) lines.Add($"外れた弾が結晶の柱に：{d.missPlaceSeconds:0.#}秒");
        if (d.impactShockRadius > 0f) lines.Add($"着弾で衝撃波：半径 {d.impactShockRadius:0.#}・{d.impactShockRate * 100f:0}%");
        if (d.lastBurstCrit) lines.Add("連射の最後は必ず会心");
        if (d.burstGuardRadius > 0f) lines.Add($"敵の弾に触れると破裂：半径 {d.burstGuardRadius:0.#}");
        if (d.armorPowerRate > 0f) lines.Add($"敵の防御力1につき+{d.armorPowerRate * 100f:0}%");
        if (d.floatingOrb) lines.Add("宝珠が漂って弾を消す（尽きると戻って満たす）");
        if (d.resonanceRate > 0f) lines.Add($"印の付いた敵（{d.resonanceMarks}体まで）へ共鳴：{d.resonanceRate * 100f:0}%");
        if (d.altProjectileSprite != null) lines.Add("赤と青を交互に（両方付くと弾ける）");
        if (d.stoppedTargetBonus > 1f) lines.Add($"動けない敵に×{d.stoppedTargetBonus:0.#}");
        if (d.countPowerPerHit > 0f) lines.Add($"当てた数だけ次が強い：+{d.countPowerPerHit * 100f:0}%/体（上限+{d.countPowerMax * 100f:0}%）");
        if (d.comboBonus > 0f) lines.Add($"他の近接が直前に当てた敵に+{d.comboBonus * 100f:0}%（連携）");
        if (d.growHits > 0) lines.Add($"他の武器が{d.growHits}回当てると大結晶弾（×{d.growPower:0.#}）");
        if (d.laneGuardSeconds > 0f) lines.Add($"光の帯を敷く：{d.laneGuardSeconds:0.#}秒・長さ {d.laneGuardLength:0.#}");
        if (d.splitGuardCount > 0) lines.Add($"敵の弾に当たると{d.splitGuardCount}つの片に砕けて散る");
        if (d.attackDelaySeconds > 0f) lines.Add($"当てた敵の次の攻撃を{d.attackDelaySeconds:0.#}秒遅らせる");
        if (d.loneTargetBonus > 1f) lines.Add($"周りに敵がいない1体に×{d.loneTargetBonus:0.#}（一騎打ち）");
        if (d.pincerShot) lines.Add("敵の背後からも刃が出る（挟撃。背後の刃は守りを無視）");
        if (d.stickySeconds > 0f) lines.Add($"札が貼り付き{d.stickySeconds:0.#}秒後に爆ぜる（倒れたら隣へ）");
        if (d.orbitBoostPerHit > 0f) lines.Add($"当てるたびに全武器の公転が速く：+{d.orbitBoostPerHit * 100f:0}%（上限+{d.orbitBoostMax * 100f:0}%）");
        if (d.chainWall) lines.Add("一番近い敵との間に鎖を張って弾を削る（切れると張り直し）");
        if (d.bleedPerHit > 0f) lines.Add($"出血を重ねる（3つまで。守り無視で毎秒{d.bleedPerHit * 100f:0}%）");
        if (d.ringGuardCount > 0) lines.Add($"{d.ringGuardCount}つの環が周りを回って弾を削る");
        if (d.spinGuardPooled) lines.Add("回る環は防ぐ力の総量が尽きるまで（尽きると叩きつけ）");
        if (d.hookPullRadius > 0f) lines.Add($"近くの弾を鉤へ引き寄せる：半径 {d.hookPullRadius:0.#}");
        if (d.miasmaSeconds > 0f) lines.Add($"瘴気の雲：{d.miasmaSeconds:0.#}秒・毎秒 最大HPの{d.miasmaRate * 100f:0.#}%");
        if (d.curseMoveRate > 0f) lines.Add($"呪いの棘：動いた分だけ削る（{d.curseSeconds:0.#}秒）");
        if (d.bloodCostPerBulletHp > 0f) lines.Add("消した弾のHPに比例してHPを払う（0.5〜3%）");
        if (d.finisherPower > 1f) lines.Add($"最後の1発が×{d.finisherPower:0.#}");
        if (d.attackDownRate > 0f) lines.Add($"当てた敵の攻撃力を{d.attackDownRate * 100f:0}%下げる（{d.attackDownSeconds:0.#}秒）");
        if (d.barrierPooled) lines.Add("壁はHPが尽きるまで残る（絵が3段階）");
        if (d.enemyAttackPowerRate > 0f) lines.Add($"敵の攻撃力1につき+{d.enemyAttackPowerRate * 100f:0}%");
        if (d.fullHpPower > 0f) lines.Add($"自分のHPが満タンで×{d.fullHpPower:0.#}、減るほど弱る（0で×{d.lowHpPower:0.#}）");
        if (d.bloodCostOnHit) lines.Add("HPの払いは当てた時だけ");
        if (d.oathShieldMax > 0f) lines.Add($"消した弾のHP分のシールド（上限 一撃×{d.oathShieldMax:0.#}）");
        // ★ 2026-11-09 9章
        if (d.strongHoming > 0f) lines.Add("しっかり曲がって敵を追い、追いながら速くなる");
        if (d.sizePowerRate > 0f) lines.Add($"大きい敵ほど威力が上がる（大きさ1段階ごとに+{d.sizePowerRate * 100f:0}%）");
        if (d.crackAnySize && d.crackHits > 0) lines.Add($"同じ敵に{d.crackHits}回で殻が割れ、全部の武器のダメージ×1.5（大きい敵ほど長く）");
        if (d.skyBoltRadius > 0f) lines.Add($"敵が一番固まっている所へ{d.skyBoltDelay:0.#}秒後に落雷（半径{d.skyBoltRadius:0.#}）");
        if (d.hpRatioHits > 0) lines.Add($"相手の残りHPが多いほど振る回数が多い（満タン{d.hpRatioHits}回・瀕死1回）");
        // ★ 2026-11-09 10章
        if (d.fragmentCount > 0) lines.Add($"当たると破片{d.fragmentCount}個に割れて周りに散る（破片 一撃×{d.fragmentRate:0.#}）");
        if (d.trailSeconds > 0f) lines.Add($"通った道に尾が{d.trailSeconds:0.#}秒残り、触れた敵を削る");
        if (d.fallFromAbove) lines.Add("狙った敵の頭上から落ちる（守りの弾に触れない）");
        if (d.moonCycleSeconds > 0f) lines.Add($"守りの倍率が{d.moonCycleSeconds:0}秒で満ち欠け（新月{d.moonMinMultiplier:0.#}〜満月{d.blockMultiplier:0.#}）");
        if (d.afterimageSeconds > 0f) lines.Add($"刃の残像が{d.afterimageSeconds:0.#}秒残り、触れた敵にもう一度当たる");
        if (d.twinOrbitGuard) lines.Add($"珠2つが内と外の軌道で回って弾を削る（各 一撃×{d.blockMultiplier:0.#}）");
        if (d.grindOrbitRadius > 0f) lines.Add($"敵の周りを{d.grindSeconds:0.#}秒回って当たり続け、倒れると近くの敵へ移る");
        if (d.placeGuardTrap) lines.Add("環の間に入った弾は進めず削られ続ける");
        if (d.laneFlow) lines.Add("流れの上の弾は環へ流されて削られ、敵は遅くなる");
        if (d.talismanReflect) lines.Add("削り切った弾を血の弾にして撃ち返す（敵の守りを抜ける）");
        if (d.percentMaxHpDamage > 0f) lines.Add($"当てた敵の最大HPの{d.percentMaxHpDamage * 100f:0.#}%も削る（大きい敵は1/3）");
        // ★ 2026-11-09 11章
        if (d.twinTargetShot) lines.Add($"近い敵2体を同時に狙って1本ずつ（各 一撃×{d.twinTargetRate:0.#}）");
        if (d.wideShotScale > 1f) lines.Add("横に広い弾（並んだ弾をまとめて消す）");
        if (d.unyielding) lines.Add("HPが0になった時、1ステージに1回だけHP3割で立ち上がる");
        if (d.killGrowthPer > 0) lines.Add($"ステージで倒れた敵{d.killGrowthPer}体ごとに威力+1割（上限+{d.killGrowthMax * 100f:0}%）");
        if (d.soulLinkSeconds > 0f) lines.Add($"斬った2体を鎖で繋ぎ、受けたダメージの{d.soulLinkRate * 100f:0}%を分け合う（{d.soulLinkSeconds:0.#}秒）");
        if (d.targetStrongest) lines.Add($"攻撃力が一番高い敵を優先して狙い、その敵に+{d.strongestBonus * 100f:0}%");
        if (d.orbitLapGuard) lines.Add($"輪が自分の周りを1周して戻り、円周上の弾を削る（一撃×{d.blockMultiplier:0.#}）");
        if (d.silenceSeconds > 0f) lines.Add($"消した弾を撃った敵は{d.silenceSeconds:0.#}秒、次を撃てない");
        if (d.executeByOwnHp) lines.Add("当てた敵の残りHPが自分の残りHPより少なければ倒す（大きい敵は残りHPの1割）");
        if (d.payShortfall) lines.Add("防ぐ力で足りない分をHPで払って必ず消す（弾HP100につき1%）");
        // ★ 2026-11-09 12章
        if (d.windJumps > 0) lines.Add($"貫いた敵から次の敵へ風に乗って跳ぶ（最大{d.windJumps}体・威力そのまま）");
        if (d.barrierBreakRate > 0f) lines.Add("壁が削り切られると砕けて周りの敵にダメージ");
        if (d.starfallAll) lines.Add("射程内の敵全員に一度に星の光が降る");
        if (d.shadowSinkSeconds > 0f) lines.Add($"触れた弾を影に沈めて{d.shadowSinkSeconds:0.#}秒削る（3発まで。削り切れなければ戻る）");
        if (d.bloodMarkSeconds > 0f) lines.Add($"当てた敵に血の印：血の武器からのダメージ+{d.bloodMarkRate * 100f:0}%（{d.bloodMarkSeconds:0.#}秒）");
        if (d.hpRatioTempo) lines.Add("自分のHPが多いほど速く軽く、減るほど遅く重い");
        if (d.blockToPower) lines.Add("払った弾のHPの分だけ次の一振りが重くなる");
        if (d.pierceBehind > 0f) lines.Add($"後ろまで貫く：{d.pierceBehind:0.#}");
        if (d.steamBurstRadius > 0f) lines.Add($"蒸気の爆発：半径 {d.steamBurstRadius:0.#}");
        if (d.rampPerHit > 0f) lines.Add($"当てるほど強く：+{d.rampPerHit * 100f:0}%");
        if (d.grindSeconds > 0f) lines.Add($"削り続ける：{d.grindSeconds:0.#}秒");
        return lines;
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

    // ★ 2026-10-25：狙う敵。2026-11-04：武器ごとに決まっている物を見せるだけ（選べない。矢印・防御のスイッチをやめた）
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
        AddSectionTitle("狙う敵");
        int index = Mathf.Clamp((int)data.targetPriority, 0, WeaponTargeting.Names.Length - 1);
        RectTransform card = CreateCard(130f);

        Image ic = DetailKit.Icon(card, "Target/" + TargetIcons[index]);
        if (ic != null) SetBox(ic.rectTransform, 24f, -10f, 110f, 110f);
        string title = WeaponTargeting.Names[index];
        if (data.weaponType == WeaponType.Defense)
            title += data.blockOnly ? "（防ぐだけ）" : data.enemiesBeforeBullets ? "（敵を先に）" : "（敵の弾を先に消す）";
        TextMeshProUGUI name = CreateText(card, title, 38f, textColor, TextAlignmentOptions.MidlineLeft);
        GameFonts.UseHeavy(name);
        name.textWrappingMode = TextWrappingModes.NoWrap;
        name.enableAutoSizing = true; name.fontSizeMin = 22f; name.fontSizeMax = 38f;
        SetBox(name.rectTransform, 150f, -16f, 780f, 56f);
        TextMeshProUGUI note = CreateText(card, TargetShort[index], 24f, subTextColor, TextAlignmentOptions.MidlineLeft);
        SetBox(note.rectTransform, 152f, -72f, 780f, 36f);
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
        bool canSwap = Engravings.SwapUnlocked && swapHere;   // ★ 2026-11-01 付け替えは2章の案内から
        TextMeshProUGUI hint = CreateText(head, canSwap ? $"押して効果・付け替え　カケラ {Engravings.TotalFragments}" : "押して効果", 22f, CardSub, TextAlignmentOptions.MidlineRight);
        SetRight(hint.rectTransform, 0f, 300f, 40f);

        var resonances = Engravings.ActiveResonances(currentItem);
        float resoH = resonances.Count > 0 ? 12f + resonances.Count * 36f : 0f;   // ★ 2026-11-12 共鳴が無い時の注意書きはやめた
        RectTransform area = CreateCard(MainSize + 70f + resoH);
        EngraveInfoPopup.Close();
        area.name = "Engravings";
        engraveSlots.Clear();

        List<UniqueEffectType> fav = Engravings.Favorites(data);
        for (int i = 0; i < Engravings.Slots; i++)
        {
            bool main = i == Engravings.MainSlot;
            float size = main ? MainSize : SubSize;
            bool isOpen = Engravings.IsOpen(currentItem, i);   // ★ 2026-11-12 枠ごとに判定（メイン・便利・サブ3）
            bool exists = Engravings.SlotExists(currentItem, i);
            UniqueEffect e = currentItem.engravings != null && i < currentItem.engravings.Length ? currentItem.engravings[i] : null;
            int at = Engravings.OpenLevel(data.rarity, i);
            bool isNext = !isOpen && exists && at == lv + 1;
            bool justOpened = compareFromLevel > 0 && isOpen && e != null && at > compareFromLevel && at <= lv;   // ★ 2026-11-12 この突破で開いた枠
            UniqueEffectType predicted = main && !isOpen ? Engravings.PredictMain(currentItem) : UniqueEffectType.None;   // メインの予告

            RectTransform slot = CreateRect("EngraveSlot" + i, area);
            // ★ 2026-11-12 5つとも同じ大きさ。横の位置は札の幅の割合で決める（幅が変わってもはみ出さない）
            float fx = (i + 0.5f) / Engravings.Slots;
            slot.anchorMin = new Vector2(fx, 1f); slot.anchorMax = new Vector2(fx, 1f);
            slot.pivot = new Vector2(0.5f, 1f);
            slot.sizeDelta = new Vector2(size, size);
            slot.anchoredPosition = new Vector2(0f, -22f);
            engraveSlots.Add(slot);

            // 後ろの光（付いている＝金、次の強化で開く＝緑、この突破で開いた＝緑の輪、メインは金の輪）
            if (e != null || isNext)
            {
                Image glow = CreateImage(slot, justOpened ? new Color(0.35f, 0.85f, 0.4f, 0.75f) : e != null ? new Color(1f, 0.78f, 0.3f, main ? 0.6f : 0.4f) : new Color(0.35f, 0.85f, 0.4f, 0.6f),
                    e != null && !justOpened ? GeneratedSprites.RadialGlow : GeneratedSprites.Circle);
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

            if (e != null || predicted != UniqueEffectType.None)
            {
                UniqueEffectType shown = e != null ? e.effectType : predicted;
                Sprite gem = UIArt.Get("Gems/" + ItemCardView.GemFor(shown));
                if (gem != null)
                {
                    // ★ 2026-11-12 宝石の絵は台座ごと描いてあるので、枠と同じ大きさにして丸い台（disc）は隠す
                    Image g = UIArt.Icon(disc.rectTransform, gem, "Gem");
                    g.preserveAspect = true;
                    g.raycastTarget = false;
                    if (e == null) g.color = new Color(1f, 1f, 1f, 0.35f);   // まだ付いていないメインは薄く
                    else disc.color = new Color(1f, 1f, 1f, 0f);
                    Stretch(g.rectTransform, 0f, 0f, 0f, 0f);
                }
                else
                {
                    TextMeshProUGUI t = CreateText(disc.rectTransform, Engravings.Name(shown, data), 20f, e == null ? new Color(textColor.r, textColor.g, textColor.b, 0.4f) : textColor, TextAlignmentOptions.Center);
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
            string tag = main ? "メイン" : i == Engravings.UtilSlot ? "便利" : "サブ";
            Color tagBg = main ? CardGoldDark : i == Engravings.UtilSlot ? new Color(0.25f, 0.5f, 0.35f) : new Color(0.42f, 0.36f, 0.32f);
            if (!isOpen) { tag = !exists ? "突破で" : isNext ? "次" : $"突破{at - 1}"; tagBg = isNext ? improvedStatColor : new Color(0.42f, 0.36f, 0.32f); }
            else if (justOpened) { tag = "新"; tagBg = improvedStatColor; }
            else if (main && e != null && fav.Contains(e.effectType)) { tag = "得意 ×1.5"; tagBg = new Color(0.72f, 0.42f, 0.1f); }
            RectTransform pill = DetailKit.Pill(slot, tag, tagBg, Color.white, 34f, 20f);
            pill.anchorMin = pill.anchorMax = new Vector2(0.5f, 0f);
            pill.pivot = new Vector2(0.5f, 0.5f);
            pill.anchoredPosition = new Vector2(0f, -6f);
            LayoutElement pl = pill.GetComponent<LayoutElement>();
            pill.sizeDelta = new Vector2(pl != null && pl.preferredWidth > 0f ? pl.preferredWidth : 90f, 34f);

            int slotIndex = i;
            UniqueEffect ee = e;
            bool openNow = isOpen;
            // ★ 2026-11-12 ワンタップで説明の札（長押しをやめた）。開いている枠は、札の中の「付け替える」で EngravePicker
            disc.raycastTarget = true;
            Button b = disc.gameObject.AddComponent<Button>();
            b.targetGraphic = disc;
            b.transition = Selectable.Transition.None;
            b.onClick.AddListener(() =>
            {
                bool canSwap = openNow && Engravings.SwapUnlocked && swapHere;
                string body = EffectTip(slotIndex, ee, openNow, at, lv);
                if (openNow && !Engravings.SwapUnlocked) body += $"\n<color=#B8ADA2>{Engravings.LockedMessage}</color>";
                EngraveInfoPopup.Open(transform, Engravings.SlotCaption(slotIndex), body, canSwap,
                    () => EngravePicker.Open(currentItem, slotIndex, transform, () => { keepScroll = true; RefreshAll(); QuickEquipUI.RefreshAll(); }));
            });
        }

        // 共鳴（効いている物だけ。★ 2026-11-12 無い時の注意書きはやめた）
        float ry = -(MainSize + 50f);
        foreach (var (r, sub) in resonances)
            {
                TextMeshProUGUI t = CreateText(area, $"<color=#F2C45A>共鳴「{r.name}」</color>　{Engravings.Name(r.main, data)} × {Engravings.Name(r.sub, data)}：{r.desc}", 22f, CardCream, TextAlignmentOptions.MidlineLeft);
                t.richText = true;
                t.enableAutoSizing = true; t.fontSizeMin = 14f; t.fontSizeMax = 22f;
                SetBox(t.rectTransform, 24f, ry, 980f, 34f);
                ry -= 36f;
            }
    }

    const float MainSize = 132f, SubSize = 132f;   // ★ 2026-11-12 5つとも同じ大きさ（メインは金の輪で区別）
    readonly List<RectTransform> engraveSlots = new List<RectTransform>();
    public RectTransform EngraveSlot(int i) => i >= 0 && i < engraveSlots.Count ? engraveSlots[i] : null;   // チュートリアルが使う
    public RectTransform EngraveCard => engraveSlots.Count > 0 ? (RectTransform)engraveSlots[0].parent : null;

    // 長押しの吹き出しの文：名前・数値（効き目を計算した値）・どうなるか・枠の状態・共鳴の候補
    string EffectTip(int slot, UniqueEffect e, bool isOpen, int at, int lv)
    {
        WeaponData wd = currentItem.weaponData;
        string where = Engravings.SlotCaption(slot);
        if (!isOpen)
        {
            if (!Engravings.SlotExists(currentItem, slot)) return $"<size=34><b>{where}</b></size>\n<color=#B8ADA2>限界突破でレアリティが上がると、この枠が増える</color>";
            string when = at == lv + 1 ? "<color=#7CE07A>次の突破で開く</color>" : $"<color=#B8ADA2>突破{at - 1}で開く</color>";
            if (slot == Engravings.MainSlot)
            {
                UniqueEffectType pm = Engravings.PredictMain(currentItem);
                return $"<size=34><b>{where}</b></size>\n{when}\n<color=#B8ADA2>開くと「{Engravings.Name(pm, wd)}」が付く：{Engravings.Desc(pm, wd)}</color>";   // ★ 2026-11-12 メインの予告
            }
            return $"<size=34><b>{where}</b></size>\n{when}";
        }
        if (e == null) return $"<size=34><b>{where}</b></size>\n" + (Engravings.SwapUnlocked && swapHere ? "空いている。「付け替える」から、カケラで刻印を付ける" : "空いている");
        UniqueEffect eff = Engravings.EffectiveAt(currentItem, slot) ?? e;
        string body = $"<size=34><b>{Engravings.Label(eff, wd)}</b></size>\n{Engravings.Desc(e.effectType, wd)}\n<color=#B8ADA2>{where}</color>";
        if (slot == Engravings.MainSlot && Engravings.IsFavorite(wd, e.effectType)) body += "　<color=#F2C45A>この武器の得意な刻印 ×1.5</color>";
        // 共鳴の候補
        List<string> res = new List<string>();
        if (slot == Engravings.MainSlot)
        {
            foreach (Engravings.Resonance r in Engravings.Resonances)
                if (r.main == e.effectType) res.Add($"{Engravings.Name(r.sub, wd)}（{Engravings.KindName(Engravings.KindOfType(r.sub))}）→「{r.name}」{r.desc}");
        }
        else if (currentItem.engravings[Engravings.MainSlot] != null)
        {
            Engravings.Resonance r = Engravings.Find(currentItem.engravings[Engravings.MainSlot].effectType, e.effectType);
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
            TextMeshProUGUI m = CreateText(bottomInfo, $"上限 Lv{plan.cap}<size=70%><color=#BFA88C>　亡者の市で解放</color></size>", 32f, CardGold, TextAlignmentOptions.MidlineLeft);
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
        upgradeButtonLabel.text = plan.capped ? "上限" : plan.isMax ? "MAX" : "強化 ＞";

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
