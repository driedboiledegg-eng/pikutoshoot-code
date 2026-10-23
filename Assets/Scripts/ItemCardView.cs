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
    }

    public struct Badge
    {
        public string label;
        public Color color;
        public Badge(string label, Color color) { this.label = label; this.color = color; }
    }

    public struct Info
    {
        public Sprite icon;
        public string name;
        public string levelLabel;   // 「Lv 3」。空なら非表示
        public string subLabel;     // 「コスト 4」など。空なら非表示
        public int rarity;          // 0=C 1=R 2=SR 3=SSR 4=UR
        public Color rarityColor;   // 省略可（入れた時だけ色を上書きする）
        public Badge[] badges;      // 属性・攻防など（最大3つ）
        public bool equipped;
        public bool favorite;
        public bool locked;
        public bool selected;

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

        // アイコンの後ろに差すレア度の光（アイコンより先に作って後ろに置く）
        iconGlow = CreateImage(root, new Color(1f, 1f, 1f, 0f),
            GeneratedSprites.RadialGlow);

        iconImage = CreateImage(root, Color.white, null);
        iconImage.preserveAspect = true;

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
        CardRarityEffect.Apply(gameObject, rarity, rarityCol);

        if (selectionFrame != null)
            selectionFrame.gameObject.SetActive(info.selected);

        equipped = info.equipped;
        if (equippedRibbon != null)
        {
            equippedRibbon.gameObject.SetActive(info.equipped);
            equippedText.color = EquippedTextColor;
        }
        if (equippedFrame != null)
            equippedFrame.gameObject.SetActive(info.equipped);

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
    }

    // 装備中の枠をゆっくり明滅させる
    void Update()
    {
        if (!equipped || equippedFrame == null) return;

        float pulse = (Mathf.Sin(Time.unscaledTime * 2.6f) + 1f) * 0.5f;
        equippedFrame.color = new Color(
            EquippedColor.r, EquippedColor.g, EquippedColor.b,
            Mathf.Lerp(0.6f, 1f, pulse));
    }

    void RebuildBadges(Badge[] badges)
    {
        for (int i = badgeRow.childCount - 1; i >= 0; i--)
        {
            GameObject child = badgeRow.GetChild(i).gameObject;
            child.SetActive(false);
            Destroy(child);
        }

        foreach (Badge badge in badges)
        {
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
            case WeaponElement.Magic: return new Badge("魔法", MagicColor);
            case WeaponElement.Blood: return new Badge("血", BloodColor);
            default: return new Badge("物理", PhysicalColor);
        }
    }

    public static Badge MoveTypeBadge(WeaponMoveType moveType)
    {
        switch (moveType)
        {
            case WeaponMoveType.Melee: return new Badge("近接", MeleeColor);
            case WeaponMoveType.InstantLaser: return new Badge("光線", RangedColor);
            default: return new Badge("遠距離", RangedColor);
        }
    }

    public static Badge WeaponTypeBadge(WeaponType type)
        => type == WeaponType.Attack
            ? new Badge("攻", AttackColor) : new Badge("防", DefenseColor);
}
