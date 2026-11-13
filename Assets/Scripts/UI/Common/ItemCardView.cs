using UnityEngine;
using UnityEngine.UI;
using TMPro;

// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
// ★ 武器・スキル・アクセサリの一覧カードの見た目を作る共通部品
//
// 以前は色の球だけで属性や攻防を表していて意味が分からず、
// レベルも数字だけ、レア度や装備中かどうかも分かりにくかった。
// ここで1か所にまとめることで、どの画面でも同じ見た目になる。
//
// 並べ方は2種類ある。
//   Card … 縦長の札（強化画面・装備画面のような一覧）
//   Row  … 横長の帯（クイック装備のように幅460×高さ140の枠）
// 枠の形に合わせて中身の置き方を変えないと、
// 名前が潰れたり「装備中」の帯が全体を覆ってしまう。
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
public class ItemCardView : MonoBehaviour
{
    public enum Layout
    {
        Card, // 縦長
        Row,  // 横長
        Quick, // ★ 2026-10-23：クイック装備の小さな札（UI/Quick。窓の右に印の穴が縦に3つ）
    }

    public struct Badge
    {
        public string label;
        public Color color;
        public string icon;    // ★ 2026-10-23：種類の印の絵（UI/Types）。絵があれば文字の札の代わりに出す
        public string count;   // 印の右下に重ねる数（消費MPなど）
        public Badge(string label, Color color) { this.label = label; this.color = color; icon = null; count = null; }
        public Badge(string label, Color color, string icon, string count = null) { this.label = label; this.color = color; this.icon = icon; this.count = count; }
    }

    public struct Info
    {
        public Sprite icon;
        public string name;
        public string levelLabel;   // 「Lv 3」。空なら非表示
        public int level;           // ★ 2026-10-28：強化のレベル（0 なら levelLabel の数字を使う）。高いほど豪華に光る
        public string subLabel;     // 「コスト 4」など。空なら非表示
        public string costLabel;    // ★ 2026-11-01 スキルのコスト。窓の左下に小さな札で出す（空なら非表示）
        public int rarity;          // 0=C 1=R 2=SR 3=SSR 4=UR
        public Color rarityColor;   // 省略可（入れた時だけ色を上書きする）
        public Badge[] badges;      // 属性・攻防など（最大3つ）
        public bool equipped;
        public bool favorite;
        public bool locked;
        public bool selected;
        // ★ 2026-10-23：下の縁の宝石（最大3つ）。絵の名前（UI/Gems）、null＝まだ開いていない穴、""＝空の穴
        public string[] gems;
        public bool showGems;   // 宝石を出すのは詳細の画面だけ。一覧では穴に種類の印を出す

        // ★や🔒を押せるようにしたい画面だけ入れる
        public System.Action onFavorite;
        public System.Action onLock;
    }

    // ★ 2026-10-22：古い紙の札（以前は白いカード）
    static readonly Color CardColor = new Color(0.97f, 0.90f, 0.74f);
    static readonly Color SelectedCardColor = new Color(1f, 0.93f, 0.66f);
    static readonly Color TextColor = new Color(0.2f, 0.12f, 0.05f);
    static readonly Color SubTextColor = new Color(0.45f, 0.38f, 0.3f);
    // 装備中の色は、レア度のどの色とも被らない水色にする
    //（以前の緑はレア度Rの緑とまぎらわしかった）
    // 装備中：緑の判子のような色
    static readonly Color EquippedColor = new Color(0.26f, 0.52f, 0.30f);
    static readonly Color EquippedTextColor = new Color(0.98f, 0.95f, 0.85f);
    static readonly Color LockColor = new Color(0.75f, 0.25f, 0.25f);
    static readonly Color LockOffColor = new Color(0.55f, 0.52f, 0.55f, 0.5f);
    static readonly Color FavoriteOnColor = new Color(1f, 0.8f, 0.1f);
    static readonly Color FavoriteOffColor = new Color(0.62f, 0.58f, 0.55f);

    Layout layout;
    bool equipped;
    Image background;
    Image rarityStrip;
    Image rarityFrame;
    Image rarityPill;
    Image iconGlow;
    Image iconImage;
    Image selectionFrame;
    Image levelPill;
    Image equippedRibbon;
    Image equippedFrame;
    Image favoriteBg;
    Image lockBg;
    Button favoriteButton;
    Button lockButton;
    TextMeshProUGUI levelText;
    TextMeshProUGUI nameText;
    TextMeshProUGUI subText;
    TextMeshProUGUI favoriteIcon;
    TextMeshProUGUI lockText;
    TextMeshProUGUI equippedText;
    TextMeshProUGUI rarityText;
    RectTransform badgeRow;

    // カードに貼り付ける（最初の1回だけ中身を組み立てる）
    public static ItemCardView Attach(GameObject card)
    {
        return Attach(card, Layout.Card);
    }

    public static ItemCardView Attach(GameObject card, Layout layout)
    {
        ItemCardView view = card.GetComponent<ItemCardView>();
        if (view != null) return view;

        view = card.AddComponent<ItemCardView>();
        view.layout = layout;
        view.Build();
        return view;
    }

    void Build()
    {
        RectTransform root = (RectTransform)transform;

        // 元々プレハブに入っていた中身は使わないので隠す
        for (int i = root.childCount - 1; i >= 0; i--)
            root.GetChild(i).gameObject.SetActive(false);

        // カード背景（元からImageが付いていればそれを使う）
        background = GetComponent<Image>();
        if (background == null) background = gameObject.AddComponent<Image>();
        background.sprite = PaperSprites.Tag;
        background.type = Image.Type.Sliced;
        background.color = CardColor;

        // 共通の部品を作る（置き場所だけ後で形に合わせて決める）
        rarityStrip = CreateImage(root, Color.gray, GeneratedSprites.RoundedRect);
        rarityStrip.type = Image.Type.Sliced;

        art = (layout == Layout.Card && UIArt.Get("Cards/card_c") != null)
           || (layout == Layout.Quick && UIArt.Get("Quick/quick_c") != null);
        if (layout == Layout.Quick && !art) layout = Layout.Card;
        if (art)
        {
            artRoot = CreateRect("CardArt", root);
            Stretch(artRoot, 0f, 0f, 0f, 0f);
            AspectRatioFitter fit = artRoot.gameObject.AddComponent<AspectRatioFitter>();
            fit.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
            fit.aspectRatio = Body;
            // ★ 装備中：カードの後ろから緑の光（2026-10-23。小さな判子だけでは分かりにくかった）
            equipGlow = CreateImage(artRoot, new Color(0.35f, 1f, 0.45f, 0f), CommonEffectSprites.Glow);
            equipGlow.rectTransform.anchorMin = new Vector2(-0.35f, -0.25f);
            equipGlow.rectTransform.anchorMax = new Vector2(1.35f, 1.25f);
            equipGlow.rectTransform.offsetMin = equipGlow.rectTransform.offsetMax = Vector2.zero;
            equipGlow.gameObject.SetActive(false);
            windowBack = CreateImage(artRoot, CardColor, null);
        }

        // アイコンの後ろに差すレア度の光（アイコンより先に作って後ろに置く）
        iconGlow = CreateImage(root, new Color(1f, 1f, 1f, 0f),
            GeneratedSprites.RadialGlow);

        iconImage = CreateImage(root, Color.white, null);
        iconImage.preserveAspect = true;
        IconTilt.Attach(iconImage);   // 細長い武器の絵は斜めにして大きく

        if (art)
        {
            iconGlow.transform.SetParent(artRoot, false);
            iconImage.transform.SetParent(artRoot, false);
            artFrame = CreateImage(artRoot, Color.white, null);
            gemImages = new Image[3];
            socketCounts = new TextMeshProUGUI[3];
            for (int i = 0; i < 3; i++)
            {
                gemImages[i] = CreateImage(artRoot, Color.white, null);
                gemImages[i].preserveAspect = true;
                socketCounts[i] = CreateText(gemImages[i].rectTransform, "", 22f, Color.white, TextAlignmentOptions.BottomRight);
                socketCounts[i].enableAutoSizing = true; socketCounts[i].fontSizeMin = 12f; socketCounts[i].fontSizeMax = 26f;
                socketCounts[i].fontStyle = FontStyles.Bold;
                TextOutline.Set(socketCounts[i], 0.3f, new Color32(20, 10, 5, 255));
                Stretch(socketCounts[i].rectTransform, -10f, -8f, -8f, 0f);
            }
        }

        levelPill = CreateImage(root, new Color(0.25f, 0.18f, 0.1f, 0.85f),
            GeneratedSprites.RoundedRect);
        levelPill.type = Image.Type.Sliced;
        levelText = CreateText(levelPill.rectTransform, "", 22f, Color.white,
            TextAlignmentOptions.Center);
        Stretch(levelText.rectTransform, 0f, 0f, 0f, 0f);

        equippedRibbon = CreateImage(root, EquippedColor, GeneratedSprites.RoundedRect);
        equippedRibbon.type = Image.Type.Sliced;
        equippedText = CreateText(equippedRibbon.rectTransform, "装備中", 22f, Color.white,
            TextAlignmentOptions.Center);
        Stretch(equippedText.rectTransform, 0f, 0f, 0f, 0f);

        nameText = CreateText(root, "", 24f, TextColor, TextAlignmentOptions.Center);
        nameText.textWrappingMode = TextWrappingModes.NoWrap;
        nameText.overflowMode = TextOverflowModes.Ellipsis;

        badgeRow = CreateRect("Badges", root);
        HorizontalLayoutGroup badgeLayout = badgeRow.gameObject.AddComponent<HorizontalLayoutGroup>();
        badgeLayout.spacing = 4f;
        badgeLayout.childControlWidth = badgeLayout.childControlHeight = true;
        badgeLayout.childForceExpandWidth = true;
        badgeLayout.childForceExpandHeight = true;

        subText = CreateText(root, "", 20f, SubTextColor, TextAlignmentOptions.Center);
        subText.textWrappingMode = TextWrappingModes.NoWrap;
        subText.overflowMode = TextOverflowModes.Ellipsis;

        // ★（押せる画面では押せるようにする）
        favoriteBg = CreateImage(root, new Color(0f, 0f, 0f, 0f), GeneratedSprites.Circle);
        favoriteBg.raycastTarget = true;
        favoriteButton = favoriteBg.gameObject.AddComponent<Button>();
        favoriteButton.targetGraphic = favoriteBg;
        favoriteIcon = CreateText(favoriteBg.rectTransform, "★", 30f, FavoriteOnColor,
            TextAlignmentOptions.Center);
        Stretch(favoriteIcon.rectTransform, 0f, 0f, 0f, 0f);

        // ロック
        lockBg = CreateImage(root, LockColor, GeneratedSprites.RoundedRect);
        lockBg.type = Image.Type.Sliced;
        lockBg.raycastTarget = true;
        lockButton = lockBg.gameObject.AddComponent<Button>();
        lockButton.targetGraphic = lockBg;
        lockText = CreateText(lockBg.rectTransform, "ロック", 18f, Color.white,
            TextAlignmentOptions.Center);
        Stretch(lockText.rectTransform, 2f, 0f, 2f, 0f);

        // レア度の文字（C / R / SR / SSR / UR）
        rarityPill = CreateImage(root, Color.gray, GeneratedSprites.RoundedRect);
        rarityPill.type = Image.Type.Sliced;
        rarityText = CreateText(rarityPill.rectTransform, "", 22f, Color.white,
            TextAlignmentOptions.Center);
        rarityText.textWrappingMode = TextWrappingModes.NoWrap;
        Stretch(rarityText.rectTransform, 2f, 0f, 2f, 0f);

        // レア度の枠（カードの縁をレア度の色で囲う）
        rarityFrame = CreateImage(root, Color.gray,
            GeneratedSprites.RoundedRectOutline);
        rarityFrame.type = Image.Type.Sliced;
        Stretch(rarityFrame.rectTransform, 0f, 0f, 0f, 0f);

        // 装備中の太い枠（カードの縁をぐるりと囲うので遠目でも分かる）
        equippedFrame = CreateImage(root, EquippedColor,
            GeneratedSprites.RoundedRectThickOutline);
        equippedFrame.type = Image.Type.Sliced;
        // 少し外側に出すと、レア度の帯を隠さずに枠だけが足される
        Stretch(equippedFrame.rectTransform, -6f, -6f, -6f, -6f);

        // 選択中の枠（中が透明なので、カードの中身を隠さない）
        selectionFrame = CreateImage(root, new Color(1f, 0.8f, 0.2f),
            GeneratedSprites.RoundedRectOutline);
        selectionFrame.type = Image.Type.Sliced;
        // 装備中の枠のさらに外側に出す（両方光っても重ならない）
        Stretch(selectionFrame.rectTransform, -16f, -16f, -16f, -16f);

        if (layout == Layout.Row) PlaceRow();
        else PlaceCard();
        ApplyArt();
        if (art)
        {
            // 絵の枠に重ねる物は、枠と同じ入れ物へ（この順で前に出る）
            foreach (Transform t in new Transform[] { badgeRow, nameText.transform, subText.transform, levelPill.transform,
                         favoriteBg.transform, lockBg.transform, equippedRibbon.transform })
                t.SetParent(artRoot, false);
            rarityPill.gameObject.SetActive(false);
            rarityStrip.gameObject.SetActive(false);
            HorizontalLayoutGroup h = badgeRow.GetComponent<HorizontalLayoutGroup>();
            h.childControlWidth = false; h.childControlHeight = true;
            h.childForceExpandWidth = false; h.childForceExpandHeight = true;
            h.childAlignment = TextAnchor.MiddleLeft;
            h.spacing = 2f;
        }
    }

    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    // ★ 2026-10-23：レア度ごとの縦長の枠の絵（UI/Cards）。下の縁に宝石の穴が3つ
    //   枠の体（いちばん素朴な C の枠の縦横）をカードの中に収め、上の飾り（UR の光輪など）は上にはみ出す
    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    bool art;
    RectTransform artRoot;
    Image costPill;            // ★ 2026-11-01 スキルのコストの札
    TextMeshProUGUI costText;
    // ★ ほかの部品（ショップの予約ボタンなど）を、絵の窓の角に置くため
    public RectTransform ArtRoot => artRoot;
    public Vector2 WindowTopLeft { get; private set; }   // ArtRoot の中の位置（0〜1）
    Image windowBack, artFrame, equipGlow;
    Image[] gemImages;
    TextMeshProUGUI[] socketCounts;
    const float BodyAspect = 64f / 100f;   // 横÷縦（C の枠）
    const float QuickBodyAspect = 60f / 63f;
    float Body => layout == Layout.Quick ? QuickBodyAspect : BodyAspect;
    Image quickTag, quickGlow;

    // ★ 2026-11-13 holes：右の3つの穴の中心（x は横の割合、y は下からの割合。枠の絵を測った値）。印はこの穴に収める
    static readonly FrameLayout[] QuickFrames =
    {
        new FrameLayout { sprite = "Quick/quick_c",   window = Rect.MinMaxRect(0.167f, 0.286f, 0.7f, 0.825f),   plateY0 = 0.048f, plateY1 = 0.222f, holesX = 0.84f, holesY = new[] { 0.755f, 0.54f, 0.325f } },
        new FrameLayout { sprite = "Quick/quick_r",   window = Rect.MinMaxRect(0.177f, 0.284f, 0.677f, 0.791f), plateY0 = 0.09f,  plateY1 = 0.224f, holesX = 0.835f, holesY = new[] { 0.731f, 0.515f, 0.313f } },
        new FrameLayout { sprite = "Quick/quick_sr",  window = Rect.MinMaxRect(0.169f, 0.254f, 0.695f, 0.761f), plateY0 = 0.06f,  plateY1 = 0.194f, holesX = 0.843f, holesY = new[] { 0.701f, 0.5f, 0.291f } },
        new FrameLayout { sprite = "Quick/quick_ssr", window = Rect.MinMaxRect(0.167f, 0.25f, 0.7f, 0.75f),     plateY0 = 0.059f, plateY1 = 0.191f, holesX = 0.843f, holesY = new[] { 0.701f, 0.5f, 0.291f } },
        new FrameLayout { sprite = "Quick/quick_ur",  window = Rect.MinMaxRect(0.167f, 0.224f, 0.7f, 0.671f),   plateY0 = 0.026f, plateY1 = 0.184f, holesX = 0.843f, holesY = new[] { 0.701f, 0.5f, 0.291f } },
    };

    struct FrameLayout { public string sprite; public Rect window; public float plateY0, plateY1; public float holesX; public float[] holesY; }
    static readonly FrameLayout[] Frames =
    {
        new FrameLayout { sprite = "Cards/card_c",   window = Rect.MinMaxRect(0.156f, 0.37f, 0.844f, 0.86f),  plateY0 = 0.2f,   plateY1 = 0.36f },
        new FrameLayout { sprite = "Cards/card_r",   window = Rect.MinMaxRect(0.182f, 0.369f, 0.833f, 0.845f), plateY0 = 0.204f, plateY1 = 0.359f },
        new FrameLayout { sprite = "Cards/card_sr",  window = Rect.MinMaxRect(0.182f, 0.359f, 0.833f, 0.835f), plateY0 = 0.194f, plateY1 = 0.359f },
        new FrameLayout { sprite = "Cards/card_ssr", window = Rect.MinMaxRect(0.167f, 0.346f, 0.833f, 0.804f), plateY0 = 0.187f, plateY1 = 0.327f },
        new FrameLayout { sprite = "Cards/card_ur",  window = Rect.MinMaxRect(0.179f, 0.316f, 0.836f, 0.735f), plateY0 = 0.171f, plateY1 = 0.316f },
    };

    void ApplyCardArt(int rarity, Info info)
    {
        bool quick = layout == Layout.Quick;
        FrameLayout f = (quick ? QuickFrames : Frames)[Mathf.Clamp(rarity, 0, 4)];
        Sprite sp = UIArt.Get(f.sprite);
        if (sp == null) return;
        // 枠の縦の長さ ÷ 体の縦の長さ（1 より大きい分、上にはみ出す）
        float r = (sp.rect.height / sp.rect.width) / (1f / Body);

        artFrame.sprite = sp;
        artFrame.preserveAspect = false;
        Box(artFrame.rectTransform, 0f, 0f, 1f, 1f, r);

        Rect w = f.window;
        WindowTopLeft = new Vector2(w.xMin, w.yMax * r);
        Box(windowBack.rectTransform, w.xMin, w.yMin, w.xMax, w.yMax, r);
        windowBack.color = Color.Lerp(RarityTint(rarity), new Color(0.3f, 0.22f, 0.15f), 0.15f);
        Box(iconGlow.rectTransform, w.xMin, w.yMin, w.xMax, w.yMax, r);
        float ix = (w.xMax - w.xMin) * 0.1f, iy = (w.yMax - w.yMin) * 0.1f;
        Box(iconImage.rectTransform, w.xMin + ix, w.yMin + iy, w.xMax - ix, w.yMax - iy, r);

        // 名前：枠の名札
        Box(nameText.rectTransform, w.xMin, f.plateY0, w.xMax, f.plateY1, r);
        nameText.enableAutoSizing = true; nameText.fontSizeMin = 16f; nameText.fontSizeMax = 32f;
        nameText.fontStyle = FontStyles.Bold;
        nameText.color = TextColor;

        // ★ 下の縁の3つの穴：一覧では種類の印（武器：物理/魔法/血・攻/防・近接/遠距離、スキル：自動/選択・消費）を
        //   大きくはめる。詳細の画面（showGems）では特殊能力の宝石。位置は決め打ちなので、押し直しても動かない
        badgeRow.gameObject.SetActive(false);
        float bh = 0.2f * sp.rect.width / sp.rect.height;
        bool hasBadges = info.badges != null && info.badges.Length > 0;
        Box(subText.rectTransform, w.xMin, w.yMin, w.xMax, w.yMin + bh, r);
        subText.color = TextColor;
        subText.gameObject.SetActive(!hasBadges && !info.showGems && !string.IsNullOrEmpty(info.subLabel));

        float gy = (0.02f + f.plateY0) * 0.5f;
        float gr = 0.135f, gh = gr * sp.rect.width / sp.rect.height;
        float[] gx = { 0.235f, 0.5f, 0.765f };
        float[] gys = { gy, gy, gy };
        if (quick)
        {
            // 小さな札：窓の右の縦に3つ。★ 2026-11-13 穴より大きく（幅の0.2）て縁にはみ出していたので、穴の内側（0.16）に収め、中心も枠の絵の実測に
            gr = 0.0925f; gh = gr * sp.rect.width / sp.rect.height;   // 0.08 は小さく見にくかったので少し大きく（穴のリングに少し掛かる）
            float cx = f.holesX > 0f ? f.holesX : (w.xMax + 0.97f) * 0.5f;
            gx = new[] { cx, cx, cx };
            if (f.holesY != null && f.holesY.Length == 3) gys = f.holesY;
            else { float hgt = w.yMax - w.yMin; gys = new[] { w.yMax - hgt / 6f, w.yMax - hgt / 2f, w.yMax - hgt * 5f / 6f }; }
        }
        for (int i = 0; i < 3; i++)
        {
            Sprite gs = null;
            string count = "";
            if (info.showGems)
            {
                string g = info.gems != null && i < info.gems.Length ? info.gems[i] : "";
                gs = g == null ? UIArt.Get("Gems/gem_locked") : (g.Length > 0 ? UIArt.Get("Gems/" + g) : null);
            }
            else if (hasBadges && i < info.badges.Length && !string.IsNullOrEmpty(info.badges[i].icon))
            {
                gs = UIArt.Get(info.badges[i].icon);
                count = info.badges[i].count ?? "";
            }
            gemImages[i].sprite = gs;
            gemImages[i].enabled = gs != null;
            socketCounts[i].text = count;
            socketCounts[i].gameObject.SetActive(gs != null && count.Length > 0);
            Box(gemImages[i].rectTransform, gx[i] - gr, gys[i] - gh, gx[i] + gr, gys[i] + gh, r);
        }

        // 窓の角：左上にレベル、右上に★、左の下にロック、右の下に装備中の判子
        Corner(levelPill.rectTransform, w.xMin, w.yMax, r, new Vector2(0f, 1f), new Vector2(4f, -4f), new Vector2(76f, 34f));
        levelText.fontSize = 24f;
        Corner(favoriteBg.rectTransform, w.xMax, w.yMax, r, new Vector2(1f, 1f), new Vector2(-2f, -2f), new Vector2(42f, 42f));
        Corner(lockBg.rectTransform, w.xMax, w.yMax, r, new Vector2(1f, 1f), new Vector2(-6f, -50f), new Vector2(34f, 40f));   // ★ のすぐ下
        Corner(equippedRibbon.rectTransform, w.xMax, w.yMin, r, new Vector2(1f, 0f), new Vector2(2f, 2f), new Vector2(58f, 58f));
        equippedRibbon.rectTransform.localRotation = Quaternion.Euler(0f, 0f, -12f);

        if (quick)
        {
            // 小さな札：レベルは窓の左上、★と錠前は窓の右上の内側、装備中は左上に掛けた赤い札＋金の光
            Corner(levelPill.rectTransform, w.xMin, w.yMax, r, new Vector2(0f, 1f), new Vector2(2f, -2f), new Vector2(64f, 28f));
            levelText.fontSize = 20f;
            Corner(favoriteBg.rectTransform, w.xMax, w.yMax, r, new Vector2(1f, 1f), new Vector2(-2f, -2f), new Vector2(34f, 34f));
            Corner(lockBg.rectTransform, w.xMax, w.yMax, r, new Vector2(1f, 1f), new Vector2(-4f, -38f), new Vector2(26f, 32f));
            equippedRibbon.gameObject.SetActive(false);
            if (quickGlow == null)
            {
                quickGlow = CreateImage(artRoot, Color.white, UIArt.Get("Quick/quick_selected"));
                quickGlow.transform.SetAsFirstSibling();
                quickTag = CreateImage(artRoot, Color.white, UIArt.Get("Quick/quick_equipped"));
                quickTag.preserveAspect = true;
            }
            quickGlow.gameObject.SetActive(info.selected);   // 選んだ時の金の縁（装備中は緑の光）
            quickGlow.color = Color.white;
            Box(quickGlow.rectTransform, -0.04f, 0.2f, 1.04f, 1.04f, r);
            quickTag.gameObject.SetActive(info.equipped);
            Corner(quickTag.rectTransform, 0.06f, 1f, r, new Vector2(0.5f, 0.75f), Vector2.zero, new Vector2(40f, 64f));
            quickTag.transform.SetAsLastSibling();
            nameText.fontSizeMax = 26f;
        }

        // ★ 2026-11-01 スキルのコスト：窓の左下の札（装備のコストの上限を見ながら選べるように）
        bool hasCost = !string.IsNullOrEmpty(info.costLabel);
        if (hasCost && costPill == null)
        {
            costPill = CreateImage(artRoot, new Color(0.3f, 0.2f, 0.42f, 0.92f), GeneratedSprites.RoundedRect);
            costPill.type = Image.Type.Sliced;
            costPill.raycastTarget = false;
            costText = CreateText(costPill.rectTransform, "", 20f, new Color(1f, 0.95f, 0.85f), TextAlignmentOptions.Center);
            costText.textWrappingMode = TextWrappingModes.NoWrap;
            costText.fontStyle = FontStyles.Bold;
            RectTransform ct = costText.rectTransform;
            ct.anchorMin = Vector2.zero; ct.anchorMax = Vector2.one; ct.offsetMin = ct.offsetMax = Vector2.zero;
        }
        if (costPill != null)
        {
            costPill.gameObject.SetActive(hasCost);
            if (hasCost)
            {
                costText.text = info.costLabel;
                costText.fontSize = quick ? 18f : 22f;
                float cw = costText.GetPreferredValues(info.costLabel).x + 16f;
                Corner(costPill.rectTransform, w.xMin, w.yMin, r, new Vector2(0f, 0f), new Vector2(3f, 3f), new Vector2(cw, quick ? 26f : 32f));
                costPill.transform.SetAsLastSibling();
            }
        }

        if (equipGlow != null) equipGlow.gameObject.SetActive(info.equipped);

        // 古い飾り（色の縁取り・緑の太枠・下地）は使わない
        if (rarityFrame != null) rarityFrame.gameObject.SetActive(false);
        if (equippedFrame != null) equippedFrame.gameObject.SetActive(false);
        background.sprite = null;
        background.color = new Color(1f, 1f, 1f, 0f);   // 押せる範囲だけ残す
    }

    // 枠の中の位置（0〜1、左下が0）を、カードの中の位置に直して置く
    static void Box(RectTransform rt, float x0, float y0, float x1, float y1, float r)
    {
        rt.anchorMin = new Vector2(x0, y0 * r);
        rt.anchorMax = new Vector2(x1, y1 * r);
        rt.offsetMin = rt.offsetMax = Vector2.zero;
    }

    static void Corner(RectTransform rt, float x, float y, float r, Vector2 pivot, Vector2 offset, Vector2 size)
    {
        rt.anchorMin = rt.anchorMax = new Vector2(x, y * r);
        rt.pivot = pivot;
        rt.anchoredPosition = offset;
        rt.sizeDelta = size;
    }

    // ★ スキルの印：自動（歯車）か選んで使う（指）か、消費（MP は青いしずく＋数、HP は赤いハート＋％）
    public static Badge[] SkillBadges(SkillData data)
    {
        SkillBase sb = data != null && data.skillPrefab != null ? data.skillPrefab.GetComponent<SkillBase>() : null;
        bool auto = sb != null && sb.IsAuto;
        bool passive = sb != null && sb.IsPassive;   // ★ 2026-10-28 常時（アイコンは自動と同じ）
        Badge kind = passive ? new Badge("常時", PhysicalColor, "Types/type_auto")
                   : auto ? new Badge("自動", PhysicalColor, "Types/type_auto") : new Badge("選択", AttackColor, "Types/type_manual");
        if (sb != null && sb.hpCostRatio > 0f)
            return new[] { kind, new Badge("HP", BloodColor, "Types/cost_hp", Mathf.RoundToInt(sb.hpCostRatio * 100f) + "%") };
        int mp = data != null && !passive ? data.mpCost : 0;
        if (mp <= 0) return new[] { kind };
        return new[] { kind, new Badge("MP", RangedColor, "Types/cost_mp", mp.ToString()) };
    }

    // ★ 武器の特殊能力を宝石の名前に
    // 強化のレベル（info.level が無ければ「Lv 3」の数字を読む。読めなければ 1）
    static int LevelOf(Info info)
    {
        if (info.level > 0) return info.level;
        if (string.IsNullOrEmpty(info.levelLabel)) return 1;
        int n = 0; bool found = false;
        foreach (char ch in info.levelLabel)
        {
            if (ch >= '0' && ch <= '9') { n = n * 10 + (ch - '0'); found = true; }
            else if (found) break;
        }
        return found ? n : 1;
    }

    public static string GemFor(UniqueEffectType t)
    {
        switch (t)
        {
            case UniqueEffectType.TripleShot: return "gem_triple";
            case UniqueEffectType.Penetrate: return "gem_penetrate";
            case UniqueEffectType.Explosion: return "gem_explosion";
            case UniqueEffectType.Lifesteal: return "gem_lifesteal";
            case UniqueEffectType.SlowEnemy: return "gem_slow";
            case UniqueEffectType.DefenseDown: return "gem_defdown";
            case UniqueEffectType.BulletSizeUp: return "gem_bigshot";
            case UniqueEffectType.ExtraSlash: return "gem_extraslash";
            case UniqueEffectType.Chain: return "gem_chain";
            case UniqueEffectType.Homing: return "gem_homing";
            case UniqueEffectType.Bounce: return "gem_bounce";
            case UniqueEffectType.Reflect: return "gem_reflect";
            case UniqueEffectType.Boomerang: return "gem_boomerang";
            case UniqueEffectType.MultiLock: return "gem_multilock";
            // ★ 2026-11-12 作り直しで増えた刻印の宝石（docs/UI_PROMPTS_2026-11-12.md。4枚のシートから切り出した）
            case UniqueEffectType.FollowShot: return "gem_followshot";
            case UniqueEffectType.SideShot: return "gem_sideshot";
            case UniqueEffectType.Retarget: return "gem_retarget";
            case UniqueEffectType.ShieldBreak: return "gem_shieldbreak";
            case UniqueEffectType.Stock: return "gem_stock";
            case UniqueEffectType.QuickDraw: return "gem_quickdraw";
            case UniqueEffectType.Overkill: return "gem_overkill";
            case UniqueEffectType.SlashWave: return "gem_slashwave";
            case UniqueEffectType.MissRecover: return "gem_missrecover";
            case UniqueEffectType.Focus: return "gem_focus";
            case UniqueEffectType.Stance: return "gem_stance";
            case UniqueEffectType.Devour: return "gem_devour";
            case UniqueEffectType.DoubleGuard: return "gem_doubleguard";
            case UniqueEffectType.Riposte: return "gem_riposte";
            case UniqueEffectType.ChainBlock: return "gem_chainblock";
            case UniqueEffectType.ReverseOrbit: return "gem_reverseorbit";
            case UniqueEffectType.WideOrbit: return "gem_wideorbit";
            case UniqueEffectType.FastOrbit: return "gem_fastorbit";
            case UniqueEffectType.RangeUp: return "gem_rangeup";
            case UniqueEffectType.StepIn: return "gem_stepin";
            case UniqueEffectType.RapidFire: return "gem_rapidfire";
            case UniqueEffectType.Intercept: return "gem_intercept";
            case UniqueEffectType.AimFar: return "gem_aimfar";
            case UniqueEffectType.AimWeak: return "gem_aimweak";
            case UniqueEffectType.AimBig: return "gem_aimbig";
            case UniqueEffectType.AimShooter: return "gem_aimshooter";
            case UniqueEffectType.PreferBigBullet: return "gem_preferbig";
            case UniqueEffectType.PreferNearBullet: return "gem_prefernear";
            case UniqueEffectType.CritUp: return "gem_critup";
            case UniqueEffectType.FirstStrike: return "gem_firststrike";
            case UniqueEffectType.Finisher: return "gem_finisher";
            case UniqueEffectType.AntiShooter: return "gem_antishooter";
            case UniqueEffectType.ManaOnHit: return "gem_manaonhit";
            case UniqueEffectType.GoldOnHit: return "gem_goldonhit";
            case UniqueEffectType.Desperation: return "gem_desperation";
            case UniqueEffectType.CastSpeed: return "gem_castspeed";
            case UniqueEffectType.Sync: return "gem_sync";
            case UniqueEffectType.Bulwark: return "gem_bulwark";
            case UniqueEffectType.HealGuard: return "gem_healguard";
            case UniqueEffectType.Persist: return "gem_persist";
            case UniqueEffectType.BlockStack: return "gem_blockstack";
            case UniqueEffectType.Tenacity: return "gem_tenacity";
            case UniqueEffectType.Stasis: return "gem_stasis";
            case UniqueEffectType.Repel: return "gem_repel";
            case UniqueEffectType.ManaOnBlock: return "gem_manaonblock";
            case UniqueEffectType.Retribution: return "gem_retribution";
            case UniqueEffectType.BloodPact: return "gem_bloodpact";
            case UniqueEffectType.BloodFrenzy: return "gem_bloodfrenzy";
            case UniqueEffectType.BloodContract: return "gem_bloodcontract";
            case UniqueEffectType.BloodThrift: return "gem_bloodthrift";
            case UniqueEffectType.BloodReturn: return "gem_bloodreturn";
            case UniqueEffectType.BloodRecover: return "gem_bloodrecover";
            case UniqueEffectType.BloodHaste: return "gem_bloodhaste";
            default: return "";
        }
    }

    // 武器の宝石：今のレベルで付いている能力は宝石、合成すると付く能力は錠前、付かない穴は空
    // ★ 2026-11-01 刻印は持ち物の1本ずつに付く（Engravings）。札の穴は3つなので、メインと最初のサブ2つを見せる
    //   level：その時のレベルで見る（強化した後の札。省略すると今のレベル）
    public static string[] WeaponGems(InventoryItem item, int level = -1)
    {
        string[] gems = { "", "", "" };
        if (item == null || item.weaponData == null) return gems;
        Engravings.EnsureRolled(item);
        int lv = level > 0 ? level : item.level;
        // ★ 2026-11-12 穴は3つ：メイン・便利・サブ1
        int[] slots = { Engravings.MainSlot, Engravings.UtilSlot, Engravings.SubFirst };
        for (int i = 0; i < 3; i++)
        {
            int s = slots[i];
            UniqueEffect e = item.engravings != null && s < item.engravings.Length ? item.engravings[s] : null;
            bool open = (Engravings.SlotExists(item.weaponData, lv, s) && Engravings.OpenLevel(item.weaponData.rarity, s) <= lv) || e != null;
            if (e != null) gems[i] = GemFor(e.effectType);
            else gems[i] = open ? "" : null;   // 開いているが空＝空の穴、まだ＝錠前
        }
        return gems;
    }

    public static string[] WeaponGems(WeaponData data, int level)
    {
        string[] gems = { "", "", "" };
        if (data == null) return gems;
        WeaponLevelData cur = data.GetLevelData(level);
        int have = cur != null && cur.uniqueEffects != null ? cur.uniqueEffects.Count : 0;
        for (int i = 0; i < 3 && i < have; i++) gems[i] = GemFor(cur.uniqueEffects[i].effectType);
        return gems;
    }

    // ★ 生成AIの部品を当てる（2026-10-22）：星・錠前・装備中の判子・横長の札
    Image starImage;
    void ApplyArt()
    {
        // お気に入り：★の文字の代わりに星の絵
        Sprite starOn = UIArt.Get("Icons/icon_star_on");
        if (starOn != null && favoriteBg != null)
        {
            starImage = UIArt.Icon(favoriteBg.rectTransform, starOn, "Star");
            Stretch(starImage.rectTransform, 2f, 2f, 2f, 2f);
            favoriteIcon.gameObject.SetActive(false);
        }
        // ロック：錠前の絵（文字は出さない）
        Sprite lockSprite = UIArt.Get("Icons/icon_lock");
        if (lockSprite != null && lockBg != null)
        {
            lockBg.sprite = lockSprite;
            lockBg.type = Image.Type.Simple;
            lockBg.preserveAspect = true;
            lockText.gameObject.SetActive(false);
            RectTransform lr = lockBg.rectTransform;
            lr.sizeDelta = new Vector2(Mathf.Min(lr.sizeDelta.x, 40f), 46f);
        }
        // 装備中：赤い封蝋の判子に「装」
        Sprite stamp = UIArt.Get("Paper/stamp");
        if (stamp != null && equippedRibbon != null)
        {
            equippedRibbon.sprite = stamp;
            equippedRibbon.type = Image.Type.Simple;
            equippedRibbon.preserveAspect = true;
            equippedText.text = "装";
            equippedText.fontSize = 26f;
            RectTransform er = equippedRibbon.rectTransform;
            er.anchorMin = er.anchorMax = new Vector2(1f, 0f);
            er.pivot = new Vector2(1f, 0f);
            er.anchoredPosition = layout == Layout.Row ? new Vector2(-8f, 6f) : new Vector2(-6f, 40f);
            er.sizeDelta = new Vector2(58f, 58f);
            er.localRotation = Quaternion.Euler(0f, 0f, -12f);
            equippedRibbon.transform.SetAsLastSibling();
        }
        // 横長の札（クイック装備の一覧など）：破れた紙の帯
        if (layout == Layout.Row && UIArt.Get("Paper/strip") != null)
        {
            background.sprite = UIArt.Get("Paper/strip");
            background.pixelsPerUnitMultiplier = 0.4f;
        }
    }

    // ─── 縦長の札（強化画面・装備画面） ───
    void PlaceCard()
    {
        // レア度は細い帯ではなく、文字の入った太い帯にする
        //（細い色帯だけでは、並べたときに差が目に入らなかった）
        rarityStrip.gameObject.SetActive(false);

        RectTransform rarityRect = rarityPill.rectTransform;
        rarityRect.anchorMin = new Vector2(0f, 1f);
        rarityRect.anchorMax = new Vector2(1f, 1f);
        rarityRect.pivot = new Vector2(0.5f, 1f);
        rarityRect.anchoredPosition = Vector2.zero;
        rarityRect.sizeDelta = new Vector2(0f, 34f);
        rarityText.fontSize = 23f;

        RectTransform glowRect = iconGlow.rectTransform;
        glowRect.anchorMin = new Vector2(0.02f, 0.24f);
        glowRect.anchorMax = new Vector2(0.98f, 1f);
        glowRect.offsetMin = glowRect.offsetMax = Vector2.zero;

        RectTransform iconRect = iconImage.rectTransform;
        iconRect.anchorMin = new Vector2(0.14f, 0.36f);
        iconRect.anchorMax = new Vector2(0.86f, 0.9f);
        iconRect.offsetMin = iconRect.offsetMax = Vector2.zero;

        RectTransform pillRect = levelPill.rectTransform;
        pillRect.anchorMin = pillRect.anchorMax = new Vector2(0f, 1f);
        pillRect.pivot = new Vector2(0f, 1f);
        pillRect.anchoredPosition = new Vector2(8f, -76f);
        pillRect.sizeDelta = new Vector2(76f, 34f);

        RectTransform favRect = favoriteBg.rectTransform;
        favRect.anchorMin = favRect.anchorMax = new Vector2(1f, 1f);
        favRect.pivot = new Vector2(1f, 1f);
        favRect.anchoredPosition = new Vector2(-6f, -72f);
        favRect.sizeDelta = new Vector2(46f, 46f);

        // 装備中の帯（レア度の帯のすぐ下。太くして文字も大きくする）
        RectTransform ribbonRect = equippedRibbon.rectTransform;
        ribbonRect.anchorMin = new Vector2(0f, 1f);
        ribbonRect.anchorMax = new Vector2(1f, 1f);
        ribbonRect.pivot = new Vector2(0.5f, 1f);
        ribbonRect.anchoredPosition = new Vector2(0f, -36f);
        ribbonRect.sizeDelta = new Vector2(-16f, 44f);
        equippedText.fontSize = 26f;

        RectTransform nameRect = nameText.rectTransform;
        nameText.alignment = TextAlignmentOptions.Center;
        nameRect.anchorMin = new Vector2(0f, 0.18f);
        nameRect.anchorMax = new Vector2(1f, 0.36f);
        nameRect.offsetMin = new Vector2(8f, 0f);
        nameRect.offsetMax = new Vector2(-8f, 0f);

        badgeRow.anchorMin = new Vector2(0f, 0.04f);
        badgeRow.anchorMax = new Vector2(1f, 0.18f);
        badgeRow.offsetMin = new Vector2(6f, 0f);
        badgeRow.offsetMax = new Vector2(-6f, 0f);
        badgeRow.GetComponent<HorizontalLayoutGroup>().childAlignment =
            TextAnchor.MiddleCenter;

        RectTransform subRect = subText.rectTransform;
        subText.alignment = TextAlignmentOptions.Center;
        subRect.anchorMin = new Vector2(0f, 0.04f);
        subRect.anchorMax = new Vector2(1f, 0.18f);
        subRect.offsetMin = new Vector2(8f, 0f);
        subRect.offsetMax = new Vector2(-8f, 0f);

        RectTransform lockRect = lockBg.rectTransform;
        lockRect.anchorMin = lockRect.anchorMax = new Vector2(0f, 0f);
        lockRect.pivot = new Vector2(0f, 0f);
        lockRect.anchoredPosition = new Vector2(8f, 8f);
        lockRect.sizeDelta = new Vector2(70f, 28f);
    }

    // ─── 横長の帯（クイック装備） ───
    //
    // 幅460×高さ140のような枠では、縦長用の割合で置くと
    // 名前の行が20px程度に潰れて読めなくなる。
    // 左にアイコン、右を2行（名前／バッジ）に分けて並べる。
    void PlaceRow()
    {
        // レア度は左端の太い縦帯にする
        RectTransform stripRect = rarityStrip.rectTransform;
        stripRect.anchorMin = new Vector2(0f, 0f);
        stripRect.anchorMax = new Vector2(0f, 1f);
        stripRect.pivot = new Vector2(0f, 0.5f);
        stripRect.anchoredPosition = Vector2.zero;
        stripRect.sizeDelta = new Vector2(18f, 0f);

        // レア度の文字（アイコンの左下に重ねる）
        RectTransform rarityRect = rarityPill.rectTransform;
        rarityRect.anchorMin = rarityRect.anchorMax = new Vector2(0f, 0f);
        rarityRect.pivot = new Vector2(0f, 0f);
        rarityRect.anchoredPosition = new Vector2(22f, 10f);
        rarityRect.sizeDelta = new Vector2(70f, 32f);
        rarityText.fontSize = 21f;

        // アイコンの後ろの光
        RectTransform glowRect = iconGlow.rectTransform;
        glowRect.anchorMin = glowRect.anchorMax = new Vector2(0f, 0.5f);
        glowRect.pivot = new Vector2(0.5f, 0.5f);
        glowRect.anchoredPosition = new Vector2(78f, 0f);
        glowRect.sizeDelta = new Vector2(148f, 148f);

        // アイコン（左）
        RectTransform iconRect = iconImage.rectTransform;
        iconRect.anchorMin = iconRect.anchorMax = new Vector2(0f, 0.5f);
        iconRect.pivot = new Vector2(0f, 0.5f);
        iconRect.anchoredPosition = new Vector2(30f, 0f);
        iconRect.sizeDelta = new Vector2(96f, 96f);

        // レベル（アイコンの左上に重ねる）
        RectTransform pillRect = levelPill.rectTransform;
        pillRect.anchorMin = pillRect.anchorMax = new Vector2(0f, 1f);
        pillRect.pivot = new Vector2(0f, 1f);
        pillRect.anchoredPosition = new Vector2(22f, -10f);
        pillRect.sizeDelta = new Vector2(70f, 32f);

        // ★（右上）
        RectTransform favRect = favoriteBg.rectTransform;
        favRect.anchorMin = favRect.anchorMax = new Vector2(1f, 1f);
        favRect.pivot = new Vector2(1f, 1f);
        favRect.anchoredPosition = new Vector2(-8f, -8f);
        favRect.sizeDelta = new Vector2(48f, 48f);

        // 装備中（右下の小さな札。帯にすると全体を覆ってしまう）
        RectTransform ribbonRect = equippedRibbon.rectTransform;
        ribbonRect.anchorMin = ribbonRect.anchorMax = new Vector2(1f, 0f);
        ribbonRect.pivot = new Vector2(1f, 0f);
        ribbonRect.anchoredPosition = new Vector2(-10f, 10f);
        ribbonRect.sizeDelta = new Vector2(98f, 42f);
        equippedText.fontSize = 22f;

        // 名前（上の行・左寄せ）
        nameText.alignment = TextAlignmentOptions.Left;
        nameText.fontSize = 26f;
        RectTransform nameRect = nameText.rectTransform;
        nameRect.anchorMin = new Vector2(0f, 0.5f);
        nameRect.anchorMax = new Vector2(1f, 1f);
        nameRect.offsetMin = new Vector2(138f, 2f);
        nameRect.offsetMax = new Vector2(-62f, -10f);

        // バッジ（下の行・左寄せ）
        badgeRow.anchorMin = new Vector2(0f, 0f);
        badgeRow.anchorMax = new Vector2(1f, 0.5f);
        badgeRow.offsetMin = new Vector2(138f, 12f);
        badgeRow.offsetMax = new Vector2(-104f, -4f);
        HorizontalLayoutGroup badgeLayout = badgeRow.GetComponent<HorizontalLayoutGroup>();
        badgeLayout.childAlignment = TextAnchor.MiddleLeft;
        badgeLayout.childForceExpandWidth = false;
        badgeLayout.spacing = 6f;

        // サブ情報（バッジが無いスキル・アクセサリ用）
        subText.alignment = TextAlignmentOptions.Left;
        subText.fontSize = 21f;
        RectTransform subRect = subText.rectTransform;
        subRect.anchorMin = new Vector2(0f, 0f);
        subRect.anchorMax = new Vector2(1f, 0.5f);
        subRect.offsetMin = new Vector2(138f, 10f);
        subRect.offsetMax = new Vector2(-104f, -4f);

        // ロック（右端のまん中。★と装備中の間）
        RectTransform lockRect = lockBg.rectTransform;
        lockRect.anchorMin = lockRect.anchorMax = new Vector2(1f, 0.5f);
        lockRect.pivot = new Vector2(1f, 0.5f);
        lockRect.anchoredPosition = new Vector2(-10f, 0f);
        lockRect.sizeDelta = new Vector2(62f, 28f);
    }

    // 表示内容を反映する
    public void Set(Info info)
    {
        if (iconImage != null)
        {
            iconImage.sprite = info.icon;
            iconImage.enabled = info.icon != null;
            iconImage.type = Image.Type.Simple;   // ★ 縦横の比率を保つ（他の処理に札の形式へ変えられても戻す）
            iconImage.preserveAspect = true;
        }

        if (nameText != null) nameText.text = info.name ?? "";

        bool hasLevel = !string.IsNullOrEmpty(info.levelLabel);
        if (levelPill != null) levelPill.gameObject.SetActive(hasLevel);
        if (hasLevel && levelText != null) levelText.text = info.levelLabel;

        // ─── レア度（カードで一番目立つ情報にする）───
        int rarity = Mathf.Clamp(info.rarity, 0, 4);
        Color rarityCol = info.rarityColor.a > 0f
            ? info.rarityColor : RarityColor(rarity);

        if (rarityStrip != null) rarityStrip.color = rarityCol;

        if (rarityPill != null)
        {
            rarityPill.color = rarityCol;
            rarityText.text = RarityLabel(rarity);
            // 明るい色の上では白文字が読めないので黒文字にする
            rarityText.color = Luminance(rarityCol) > 0.62f
                ? new Color(0.14f, 0.1f, 0.03f) : Color.white;
        }

        if (rarityFrame != null)
        {
            rarityFrame.color = rarityCol;
            rarityFrame.gameObject.SetActive(rarity > 0);
        }

        if (iconGlow != null)
        {
            float glow = GlowAlpha(rarity);
            iconGlow.color = new Color(rarityCol.r, rarityCol.g, rarityCol.b, glow);
            iconGlow.gameObject.SetActive(glow > 0f);
        }

        if (background != null)
            background.color = info.selected
                ? SelectedCardColor : RarityTint(rarity);
        // ★ 横長の札：装備中は緑の封蝋が押された帯
        if (layout == Layout.Row && background != null)
        {
            Sprite strip = UIArt.Get(info.equipped ? "Paper/strip_equipped" : "Paper/strip");
            if (strip != null) { background.sprite = strip; background.color = info.selected ? SelectedCardColor : Color.white; }
        }

        // SR以上は光らせる・きらめかせる
        CardRarityEffect.Apply(gameObject, rarity, rarityCol, LevelOf(info));

        if (selectionFrame != null)
            selectionFrame.gameObject.SetActive(info.selected);

        equipped = info.equipped;
        if (equippedRibbon != null)
        {
            equippedRibbon.gameObject.SetActive(info.equipped);
            equippedText.color = EquippedTextColor;
        }
        if (equippedFrame != null)
            equippedFrame.gameObject.SetActive(info.equipped && !art);

        // ★：押せる画面では常に出す（金色＝お気に入り）
        if (favoriteBg != null)
        {
            bool tappable = info.onFavorite != null;
            favoriteBg.gameObject.SetActive(info.favorite || tappable);
            favoriteBg.color = tappable
                ? new Color(0.15f, 0.12f, 0.1f, 0.18f) : new Color(0f, 0f, 0f, 0f);
            favoriteIcon.color = info.favorite ? FavoriteOnColor : FavoriteOffColor;
            if (starImage != null)
            {
                Sprite s = UIArt.Get(info.favorite ? "Icons/icon_star_on" : "Icons/icon_star_off");
                if (s != null) starImage.sprite = s;
                favoriteBg.color = new Color(0f, 0f, 0f, 0f);
            }

            // 押せない時はタップを通す（カード本体のタップを邪魔しない）
            favoriteBg.raycastTarget = tappable;
            favoriteButton.interactable = tappable;
            favoriteButton.onClick.RemoveAllListeners();
            if (tappable) favoriteButton.onClick.AddListener(() => info.onFavorite());
        }

        // ロック：押せる画面では常に出す（赤＝ロック中）
        if (lockBg != null)
        {
            bool tappable = info.onLock != null;
            lockBg.gameObject.SetActive(info.locked || tappable);
            lockBg.color = info.locked ? LockColor : LockOffColor;
            if (lockBg.sprite == UIArt.Get("Icons/icon_lock"))
                lockBg.color = info.locked ? Color.white : new Color(1f, 1f, 1f, 0.3f);

            lockBg.raycastTarget = tappable;
            lockButton.interactable = tappable;
            lockButton.onClick.RemoveAllListeners();
            if (tappable) lockButton.onClick.AddListener(() => info.onLock());
        }

        // バッジとサブ情報は片方だけ表示する
        bool hasBadges = info.badges != null && info.badges.Length > 0;
        if (badgeRow != null) badgeRow.gameObject.SetActive(hasBadges);
        if (subText != null)
        {
            subText.gameObject.SetActive(!hasBadges && !string.IsNullOrEmpty(info.subLabel));
            subText.text = info.subLabel ?? "";
        }

        if (hasBadges) RebuildBadges(info.badges);
        if (art) ApplyCardArt(rarity, info);   // 最後に（上で出した札・下地を、絵の枠の置き方で上書きする）
    }

    // 装備中の枠をゆっくり明滅させる
    void Update()
    {
        if (art)
        {
            // 装備中の緑の光をゆっくり脈打たせる
            if (equipped && equipGlow != null)
            {
                float k = (Mathf.Sin(Time.unscaledTime * 2.6f) + 1f) * 0.5f;
                equipGlow.color = new Color(0.35f, 1f, 0.45f, Mathf.Lerp(0.45f, 0.85f, k));
            }
            return;
        }
        if (!equipped || equippedFrame == null) return;

        float pulse = (Mathf.Sin(Time.unscaledTime * 2.6f) + 1f) * 0.5f;
        equippedFrame.color = new Color(
            EquippedColor.r, EquippedColor.g, EquippedColor.b,
            Mathf.Lerp(0.6f, 1f, pulse));
    }

    void RebuildBadges(Badge[] badges)
    {
        if (art) return;   // 絵の枠では、下の縁の穴に出す（ApplyCardArt）
        for (int i = badgeRow.childCount - 1; i >= 0; i--)
        {
            GameObject child = badgeRow.GetChild(i).gameObject;
            child.SetActive(false);
            Destroy(child);
        }

        foreach (Badge badge in badges)
        {
            Sprite iconSprite = art && !string.IsNullOrEmpty(badge.icon) ? UIArt.Get(badge.icon) : null;
            if (iconSprite != null)
            {
                Image ic = CreateImage(badgeRow, Color.white, iconSprite);
                ic.preserveAspect = true;
                AspectRatioFitter af = ic.gameObject.AddComponent<AspectRatioFitter>();
                af.aspectMode = AspectRatioFitter.AspectMode.HeightControlsWidth;
                af.aspectRatio = 1f;
                if (!string.IsNullOrEmpty(badge.count))
                {
                    TextMeshProUGUI n = CreateText(ic.rectTransform, badge.count, 20f, Color.white, TextAlignmentOptions.BottomRight);
                    n.enableAutoSizing = true; n.fontSizeMin = 10f; n.fontSizeMax = 22f;
                    n.fontStyle = FontStyles.Bold;
                    TextOutline.Set(n, 0.3f, new Color32(20, 10, 5, 255));
                    Stretch(n.rectTransform, -4f, -6f, -6f, 0f);
                }
                continue;
            }
            // ★ 属性の小札（2026-10-22）：色の近い札の絵（無ければ角丸）
            Sprite badgeSprite = UIArt.BadgeFor(badge.color);
            Image bg = CreateImage(badgeRow, badgeSprite != null ? Color.white : badge.color,
                badgeSprite != null ? badgeSprite : GeneratedSprites.RoundedRect);
            bg.type = Image.Type.Sliced;
            if (badgeSprite != null) bg.pixelsPerUnitMultiplier = 0.4f;

            TextMeshProUGUI text = CreateText(bg.rectTransform, badge.label, 18f,
                Color.white, TextAlignmentOptions.Center);
            text.textWrappingMode = TextWrappingModes.NoWrap;
            Stretch(text.rectTransform, 2f, 0f, 2f, 0f);

            // 横長の帯では幅が自動で広がらないので、文字数から決める
            if (layout == Layout.Row)
            {
                LayoutElement element = bg.gameObject.AddComponent<LayoutElement>();
                element.preferredWidth = 18f + badge.label.Length * 18f;
                element.preferredHeight = 32f;
            }
        }
    }

    // ─── UI部品 ───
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

    static Image CreateImage(Transform parent, Color color, Sprite sprite)
    {
        RectTransform rt = CreateRect("Image", parent);
        Image img = rt.gameObject.AddComponent<Image>();
        img.sprite = sprite;
        img.color = color;
        img.raycastTarget = false;
        return img;
    }

    static TextMeshProUGUI CreateText(Transform parent, string text, float size, Color color,
                                      TextAlignmentOptions align)
    {
        RectTransform rt = CreateRect("Text", parent);
        TextMeshProUGUI tmp = rt.gameObject.AddComponent<TextMeshProUGUI>();
        if (GameFonts.Japanese != null) tmp.font = GameFonts.Japanese;
        tmp.text = text;
        tmp.fontSize = size;
        tmp.color = color;
        tmp.alignment = align;
        tmp.raycastTarget = false;
        return tmp;
    }

    // ─── 色の定義（他の画面と合わせる） ───
    public static readonly Color RangedColor = new Color(0.25f, 0.5f, 0.85f);
    public static readonly Color MeleeColor = new Color(0.85f, 0.35f, 0.25f);
    public static readonly Color PhysicalColor = new Color(0.45f, 0.5f, 0.45f);
    public static readonly Color MagicColor = new Color(0.45f, 0.35f, 0.85f);
    public static readonly Color BloodColor = new Color(0.8f, 0.15f, 0.2f);
    public static readonly Color AttackColor = new Color(0.85f, 0.4f, 0.2f);
    public static readonly Color DefenseColor = new Color(0.25f, 0.55f, 0.75f);

    static readonly Color[] RarityColors =
    {
        new Color(0.6f, 0.6f, 0.6f),
        new Color(0.2f, 0.65f, 0.3f),
        new Color(0.2f, 0.45f, 0.85f),
        new Color(0.6f, 0.25f, 0.85f),
        new Color(0.9f, 0.65f, 0.1f),
    };

    public static Color RarityColor(int rarity)
        => rarity >= 0 && rarity < RarityColors.Length
            ? RarityColors[rarity] : RarityColors[0];

    static readonly string[] RarityLabels = { "C", "R", "SR", "SSR", "UR" };

    public static string RarityLabel(int rarity)
        => rarity >= 0 && rarity < RarityLabels.Length
            ? RarityLabels[rarity] : RarityLabels[0];

    // カードの下地をレア度でうっすら染める
    //   ★ 古い紙の色に、レア度の色をほんのり混ぜる
    static readonly Color[] RarityTints =
    {
        new Color(0.97f, 0.90f, 0.74f),
        new Color(0.90f, 0.93f, 0.72f),
        new Color(0.86f, 0.89f, 0.86f),
        new Color(0.93f, 0.85f, 0.86f),
        new Color(1f, 0.90f, 0.62f),
    };

    public static Color RarityTint(int rarity)
        => rarity >= 0 && rarity < RarityTints.Length
            ? RarityTints[rarity] : RarityTints[0];

    // アイコンの後ろの光の濃さ（レア度が高いほど強く）
    static float GlowAlpha(int rarity)
    {
        switch (rarity)
        {
            case 2: return 0.28f;
            case 3: return 0.4f;
            case 4: return 0.52f;
            default: return 0f;
        }
    }

    static float Luminance(Color c)
        => c.r * 0.299f + c.g * 0.587f + c.b * 0.114f;

    public static Badge ElementBadge(WeaponElement element)
    {
        switch (element)
        {
            case WeaponElement.Magic: return new Badge("魔法", MagicColor, "Types/type_magic");
            case WeaponElement.Blood: return new Badge("血", BloodColor, "Types/type_blood");
            default: return new Badge("物理", PhysicalColor, "Types/type_physical");
        }
    }

    public static Badge MoveTypeBadge(WeaponMoveType moveType)
    {
        switch (moveType)
        {
            case WeaponMoveType.Melee: return new Badge("近接", MeleeColor, "Types/type_melee");
            case WeaponMoveType.InstantLaser: return new Badge("光線", RangedColor, "Types/type_ranged");
            default: return new Badge("遠距離", RangedColor, "Types/type_ranged");
        }
    }

    public static Badge WeaponTypeBadge(WeaponType type)
        => type == WeaponType.Attack
            ? new Badge("攻", AttackColor, "Types/type_attack") : new Badge("防", DefenseColor, "Types/type_defense");
}
