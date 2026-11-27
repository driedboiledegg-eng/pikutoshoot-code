using UnityEngine;
using UnityEngine.UI;
using TMPro;

// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
// ★ ショップの商品カード1枚の見た目を作る共通部品
//
// 以前は白い小さなカードに名前と「G 100」が乗っているだけで、
// 買えるのか／足りないのか／売り切れなのかが分からなかった。
// ここでは次の4つの状態を色と文字ではっきり分ける。
//   ・買える      … 白いカード＋金色の値段
//   ・お金が足りない … 灰色のカード＋赤い値段
//   ・売り切れ     … 暗い覆い＋「売り切れ」
//   ・未解放スロット … 枠だけ表示して解放方法を書く
//
// 一覧カード（ItemCardView）と同じ作りなので見た目がそろう。
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
public class ShopCardView : MonoBehaviour
{
    public struct Info
    {
        public bool locked;         // まだ解放されていないスロット
        public string lockedHint;   // 「死神ショップで解放」など

        public Sprite icon;
        public string name;
        public string typeLabel;    // 「武器」「アクセサリ」「スキル」
        public int rarity;          // 0=C 1=R 2=SR 3=SSR 4=UR
        public Color rarityColor;   // 省略可（入れた時だけ色を上書きする）

        public string priceLabel;   // 「G 100」
        public string currencyIcon; // ★ 2026-10-29 値段の前の印（Icons/icon_gold・icon_shard・icon_deathcoin）。無ければ金貨
        public bool affordable;
        public bool soldOut;
        public bool reserved;
        public bool canReserve;     // 予約枠が空いているか

        public ItemCardView.Badge[] badges;   // ★ 種類の印（装備のカードと同じ）

        public System.Action onPurchase;
        public System.Action onReserve;

        // ★ 2026-11-26 店の作り直し（docs/SCREEN_PLAN.md §17）
        public bool empty;                  // まだ開いていない枠：点線の空の枠だけ（文は出さない）
        public System.Action onTap;         // 札を押した時（入っていれば、押してすぐには買わない。予約の押し場所も無くす）
        public System.Func<string> tip;     // 長押しで出す詳細
    }

    // ★ 2026-10-22：古い紙の札。買えない＝くすんだ紙、未解放＝焼けて暗い紙
    static readonly Color CardColor     = new Color(0.97f, 0.90f, 0.74f);
    static readonly Color PoorCardColor = new Color(0.74f, 0.68f, 0.58f);
    static readonly Color LockedCard    = new Color(0.62f, 0.50f, 0.36f);

    Image background;
    Image rarityStrip;
    Image rarityFrame;
    Image iconGlow;
    Image iconImage;
    Image priceBar;
    Image soldOutCover;
    Image reservedFrame;
    Button cardButton;
    Button reserveButton;
    TextMeshProUGUI nameText;
    TextMeshProUGUI priceText;
    TextMeshProUGUI soldOutText;
    TextMeshProUGUI reserveLabel;
    TextMeshProUGUI lockedText;
    TextMeshProUGUI lockedHintText;
    TextMeshProUGUI rarityText;

    public static ShopCardView Attach(GameObject card)
    {
        ShopCardView view = card.GetComponent<ShopCardView>();
        if (view != null) return view;

        view = card.AddComponent<ShopCardView>();
        view.Build();
        return view;
    }

    void Build()
    {
        RectTransform root = (RectTransform)transform;

        // プレハブに元から入っていた中身は使わないので隠す
        for (int i = root.childCount - 1; i >= 0; i--)
            root.GetChild(i).gameObject.SetActive(false);

        // カード本体（タップで購入）
        background = GetComponent<Image>();
        if (background == null) background = gameObject.AddComponent<Image>();
        background.sprite = PaperSprites.Tag;
        background.type = Image.Type.Sliced;
        background.color = CardColor;
        background.raycastTarget = true;

        cardButton = GetComponent<Button>();
        if (cardButton == null) cardButton = gameObject.AddComponent<Button>();
        cardButton.targetGraphic = background;
        cardButton.transition = Selectable.Transition.ColorTint;

        // 標準の設定だと押せない時に半透明になってしまい、
        // 背景の色（買えない＝灰色）が読み取れなくなるので打ち消す
        cardButton.colors = SolidColors(new Color(0.88f, 0.88f, 0.88f), Color.white);

        // レア度の帯（上端）。色だけだと気づかないので文字も入れる
        rarityStrip = UITheme.NewPanel(root, Color.gray, "RarityStrip");
        UITheme.PlaceTopStretch(rarityStrip.rectTransform, 0f, 0f, 34f);

        rarityText = UITheme.NewText(rarityStrip.rectTransform, "", 22f,
            Color.white, TextAlignmentOptions.Center, "RarityText");
        rarityText.textWrappingMode = TextWrappingModes.NoWrap;
        UITheme.Stretch(rarityText.rectTransform);

        // アイコンの後ろに差すレア度の光
        iconGlow = UITheme.NewPanel(root, new Color(1f, 1f, 1f, 0f), "IconGlow");
        iconGlow.sprite = GeneratedSprites.RadialGlow;
        iconGlow.type = Image.Type.Simple;
        RectTransform glowRect = iconGlow.rectTransform;
        glowRect.anchorMin = new Vector2(0.02f, 0.34f);
        glowRect.anchorMax = new Vector2(0.98f, 0.98f);
        glowRect.offsetMin = glowRect.offsetMax = Vector2.zero;

        // アイコン
        iconImage = UITheme.NewPanel(root, Color.white, "Icon");
        iconImage.sprite = null;
        iconImage.type = Image.Type.Simple;
        iconImage.preserveAspect = true;
        RectTransform iconRect = iconImage.rectTransform;
        iconRect.anchorMin = new Vector2(0.14f, 0.44f);
        iconRect.anchorMax = new Vector2(0.86f, 0.88f);
        iconRect.offsetMin = iconRect.offsetMax = Vector2.zero;

        // 商品名
        nameText = UITheme.NewText(root, "", 23f, UITheme.DarkText,
            TextAlignmentOptions.Center, "Name");
        nameText.textWrappingMode = TextWrappingModes.NoWrap;
        nameText.overflowMode = TextOverflowModes.Ellipsis;
        RectTransform nameRect = nameText.rectTransform;
        nameRect.anchorMin = new Vector2(0f, 0.26f);
        nameRect.anchorMax = new Vector2(1f, 0.44f);
        nameRect.offsetMin = new Vector2(6f, 0f);
        nameRect.offsetMax = new Vector2(-6f, 0f);

        // 値段の帯（下）
        priceBar = UITheme.NewPanel(root, new Color(0.18f, 0.15f, 0.1f), "PriceBar");
        RectTransform priceRect = priceBar.rectTransform;
        priceRect.anchorMin = new Vector2(0.06f, 0.05f);
        priceRect.anchorMax = new Vector2(0.94f, 0.23f);
        priceRect.offsetMin = priceRect.offsetMax = Vector2.zero;

        priceText = UITheme.NewText(priceBar.rectTransform, "", 26f, UITheme.Gold,
            TextAlignmentOptions.Center, "Price");
        priceText.textWrappingMode = TextWrappingModes.NoWrap;
        UITheme.Stretch(priceText.rectTransform, 4f, 0f, 4f, 0f);

        // 予約ボタン（右上の小さなボタン）
        Image reserveBg = UITheme.NewPanel(root, UITheme.PanelRaised, "ReserveButton", true);
        RectTransform rbRect = reserveBg.rectTransform;
        rbRect.anchorMin = rbRect.anchorMax = new Vector2(1f, 1f);
        rbRect.pivot = new Vector2(1f, 1f);
        rbRect.anchoredPosition = new Vector2(-6f, -42f);
        rbRect.sizeDelta = new Vector2(72f, 38f);

        reserveLabel = UITheme.NewText(rbRect, "予約", 19f, UITheme.Text,
            TextAlignmentOptions.Center, "Label");
        UITheme.Stretch(reserveLabel.rectTransform, 2f, 0f, 2f, 0f);

        reserveButton = reserveBg.gameObject.AddComponent<Button>();
        reserveButton.targetGraphic = reserveBg;
        reserveButton.colors = SolidColors(
            new Color(0.85f, 0.85f, 0.85f), new Color(0.45f, 0.45f, 0.45f));

        // 予約中のしるし（カードの外枠）
        reservedFrame = UITheme.NewPanel(root, UITheme.Gold, "ReservedFrame");
        reservedFrame.sprite = GeneratedSprites.RoundedRectOutline;
        UITheme.Stretch(reservedFrame.rectTransform, -5f, -5f, -5f, -5f);

        // 売り切れの覆い
        soldOutCover = UITheme.NewPanel(root, new Color(0.05f, 0.04f, 0.08f, 0.78f), "SoldOut");
        UITheme.Stretch(soldOutCover.rectTransform);
        soldOutText = UITheme.NewText(soldOutCover.rectTransform, "売り切れ", 30f,
            new Color(0.95f, 0.5f, 0.5f), TextAlignmentOptions.Center, "Label");
        UITheme.Stretch(soldOutText.rectTransform);

        // レア度の枠（カードの縁）
        rarityFrame = UITheme.NewPanel(root, Color.gray, "RarityFrame");
        rarityFrame.sprite = GeneratedSprites.RoundedRectOutline;
        UITheme.Stretch(rarityFrame.rectTransform);

        // 未解放スロットの表示
        lockedText = UITheme.NewText(root, "未解放", 26f, UITheme.SubText,
            TextAlignmentOptions.Center, "Locked");
        RectTransform lockRect = lockedText.rectTransform;
        lockRect.anchorMin = new Vector2(0f, 0.48f);
        lockRect.anchorMax = new Vector2(1f, 0.68f);
        lockRect.offsetMin = lockRect.offsetMax = Vector2.zero;

        lockedHintText = UITheme.NewText(root, "", 19f, UITheme.Line,
            TextAlignmentOptions.Center, "LockedHint");
        lockedHintText.textWrappingMode = TextWrappingModes.Normal;
        RectTransform hintRect = lockedHintText.rectTransform;
        hintRect.anchorMin = new Vector2(0.05f, 0.24f);
        hintRect.anchorMax = new Vector2(0.95f, 0.46f);
        hintRect.offsetMin = hintRect.offsetMax = Vector2.zero;

        ApplyArt(root);

        // ★ 2026-10-23：装備のタブと同じレア度の枠のカードを、値札の上に置く
        if (UIArt.Get("Cards/card_c") != null)
        {
            RectTransform ar = UITheme.NewRect("ItemArt", root);
            ar.anchorMin = new Vector2(0f, 0.2f); ar.anchorMax = new Vector2(1f, 1f);
            ar.offsetMin = new Vector2(2f, 0f); ar.offsetMax = new Vector2(-2f, -4f);
            artCard = ItemCardView.Attach(ar.gameObject);
            ar.SetSiblingIndex(priceBar.transform.GetSiblingIndex());
            RectTransform pr = priceBar.rectTransform;
            pr.anchorMin = new Vector2(0.08f, 0.02f); pr.anchorMax = new Vector2(0.92f, 0.19f);
        }
        // ★ 予約ボタン：カードの右上の角に、ひとまわり大きく
        RectTransform rbr = (RectTransform)reserveButton.transform;
        rbr.anchorMin = rbr.anchorMax = new Vector2(1f, 1f);
        rbr.pivot = new Vector2(1f, 1f);
        rbr.anchoredPosition = new Vector2(10f, 10f);
        rbr.sizeDelta = new Vector2(100f, 56f);
        reserveLabel.fontSize = 25f;
        reserveLabel.fontStyle = FontStyles.Bold;
        reserveButton.transform.SetAsLastSibling();
        reservedFrame.transform.SetSiblingIndex(reserveButton.transform.GetSiblingIndex());
    }
    ItemCardView artCard;

    // ★ 生成AIの部品（2026-10-22）：値札・予約の札・売り切れの紙・封蝋で閉じた手紙
    Image sealedImage;
    void ApplyArt(RectTransform root)
    {
        Sprite price = UIArt.Get("Paper/price_tag");
        if (price != null)
        {
            priceBar.sprite = price; priceBar.type = Image.Type.Sliced;
            priceBar.pixelsPerUnitMultiplier = 0.4f; priceBar.color = Color.white;
            // 値段の前に金貨の印
            Sprite gold = UIArt.Get("Icons/icon_gold");
            if (gold != null)
            {
                Image g = UIArt.Icon(priceBar.rectTransform, gold, "Coin");
                RectTransform gr = g.rectTransform;
                gr.anchorMin = new Vector2(0.06f, 0.12f); gr.anchorMax = new Vector2(0.3f, 0.88f);
                gr.offsetMin = gr.offsetMax = Vector2.zero;
                RectTransform pr = priceText.rectTransform;
                pr.anchorMin = new Vector2(0.28f, 0f); pr.anchorMax = Vector2.one;
                pr.offsetMin = pr.offsetMax = Vector2.zero;
            }
        }
        Sprite reserve = UIArt.Get("Paper/reserve_tag");
        if (reserve != null)
        {
            Image rb = reserveButton.targetGraphic as Image;
            if (rb != null) { rb.sprite = reserve; rb.type = Image.Type.Simple; }
        }
        Sprite sold = UIArt.Get("Paper/sold_out");
        if (sold != null)
        {
            soldOutCover.sprite = sold; soldOutCover.type = Image.Type.Simple;
            soldOutCover.preserveAspect = true; soldOutCover.color = new Color(1f, 1f, 1f, 0.95f);
            soldOutText.color = UITheme.LightText;
            soldOutText.rectTransform.anchorMin = new Vector2(0f, 0.02f);
            soldOutText.rectTransform.anchorMax = new Vector2(1f, 0.2f);
        }
        Sprite sealedSprite = UIArt.Get("Paper/sealed");
        if (sealedSprite != null)
        {
            sealedImage = UIArt.Icon(root, sealedSprite, "Sealed");
            RectTransform sr = sealedImage.rectTransform;
            sr.anchorMin = new Vector2(0.15f, 0.42f); sr.anchorMax = new Vector2(0.85f, 0.92f);
            sr.offsetMin = sr.offsetMax = Vector2.zero;
            sealedImage.gameObject.SetActive(false);
        }
    }

    // 透けない色合い（押せない時も背景の色がそのまま読めるようにする）
    static ColorBlock SolidColors(Color pressed, Color disabled)
    {
        ColorBlock block = ColorBlock.defaultColorBlock;
        block.normalColor      = Color.white;
        block.highlightedColor = Color.white;
        block.pressedColor     = pressed;
        block.selectedColor    = Color.white;
        block.disabledColor    = disabled;
        block.fadeDuration     = 0.06f;
        return block;
    }

    public void Set(Info info)
    {
        // ─── 未解放のスロット ───
        if (sealedImage != null) sealedImage.gameObject.SetActive(info.locked);
        if (artCard != null) artCard.gameObject.SetActive(!info.locked);
        if (emptyFrame != null) emptyFrame.gameObject.SetActive(info.locked && info.empty);
        if (info.locked && info.empty)
        {
            // ★ まだ開いていない枠：点線の枠だけ。押すと亡者の市へ（onTap）
            if (sealedImage != null) sealedImage.gameObject.SetActive(false);
            EnsureEmptyFrame();
            emptyFrame.gameObject.SetActive(true);
            background.color = new Color(0f, 0f, 0f, 0.14f);
            cardButton.interactable = info.onTap != null;
            cardButton.transition = Selectable.Transition.None;
            cardButton.onClick.RemoveAllListeners();
            if (info.onTap != null) cardButton.onClick.AddListener(() => info.onTap());
            rarityStrip.gameObject.SetActive(false);
            iconImage.gameObject.SetActive(false);
            nameText.gameObject.SetActive(false);
            priceBar.gameObject.SetActive(false);
            reserveButton.gameObject.SetActive(false);
            reservedFrame.gameObject.SetActive(false);
            soldOutCover.gameObject.SetActive(false);
            lockedText.gameObject.SetActive(false);
            lockedHintText.gameObject.SetActive(false);
            rarityFrame.gameObject.SetActive(false);
            iconGlow.gameObject.SetActive(false);
            if (reserveZone != null) reserveZone.gameObject.SetActive(false);
            CardRarityEffect.Apply(gameObject, 0, Color.white);
            return;
        }
        if (info.locked)
        {
            background.color = LockedCard;
            if (sealedImage != null)
            {
                // 未解放：封蝋で閉じた手紙の下に「未解放」と書く
                lockedText.rectTransform.anchorMin = new Vector2(0f, 0.26f);
                lockedText.rectTransform.anchorMax = new Vector2(1f, 0.42f);
                lockedHintText.rectTransform.anchorMin = new Vector2(0.05f, 0.04f);
                lockedHintText.rectTransform.anchorMax = new Vector2(0.95f, 0.26f);
            }
            cardButton.interactable = false;
            rarityStrip.gameObject.SetActive(false);
            iconImage.gameObject.SetActive(false);
            nameText.gameObject.SetActive(false);
            priceBar.gameObject.SetActive(false);
            reserveButton.gameObject.SetActive(false);
            reservedFrame.gameObject.SetActive(false);
            soldOutCover.gameObject.SetActive(false);
            lockedText.gameObject.SetActive(true);
            lockedHintText.gameObject.SetActive(true);
            lockedHintText.text = info.lockedHint ?? "";
            rarityFrame.gameObject.SetActive(false);
            iconGlow.gameObject.SetActive(false);
            CardRarityEffect.Apply(gameObject, 0, Color.white);
            return;
        }

        lockedText.gameObject.SetActive(false);
        lockedHintText.gameObject.SetActive(false);
        rarityStrip.gameObject.SetActive(true);
        nameText.gameObject.SetActive(true);
        priceBar.gameObject.SetActive(true);

        // ─── 中身 ───
        iconImage.gameObject.SetActive(info.icon != null);
        iconImage.sprite = info.icon;

        nameText.text = info.name ?? "";

        // ─── レア度 ───
        int rarity = Mathf.Clamp(info.rarity, 0, 4);
        Color rarityCol = info.rarityColor.a > 0f
            ? info.rarityColor : ItemCardView.RarityColor(rarity);

        rarityStrip.color = rarityCol;
        rarityText.text = ItemCardView.RarityLabel(rarity);
        rarityText.color = (rarityCol.r * 0.299f + rarityCol.g * 0.587f
            + rarityCol.b * 0.114f) > 0.62f
            ? new Color(0.14f, 0.1f, 0.03f) : Color.white;

        rarityFrame.color = rarityCol;
        rarityFrame.gameObject.SetActive(rarity > 0);

        float glow = rarity >= 4 ? 0.52f : rarity == 3 ? 0.4f
                   : rarity == 2 ? 0.28f : 0f;
        iconGlow.color = new Color(rarityCol.r, rarityCol.g, rarityCol.b, glow);
        iconGlow.gameObject.SetActive(glow > 0f);

        CardRarityEffect.Apply(gameObject, info.soldOut || artCard != null ? 0 : rarity, rarityCol);   // 枠の絵のカードは自分で光る

        if (artCard != null)
        {
            artCard.Set(new ItemCardView.Info
            {
                icon = info.icon,
                name = info.name,
                rarity = rarity,
                badges = info.badges,
            });
            // 自分の古い部品（色の帯・絵・名前・縁）は隠し、紙の下地も透かす
            rarityStrip.gameObject.SetActive(false);
            iconImage.gameObject.SetActive(false);
            nameText.gameObject.SetActive(false);
            iconGlow.gameObject.SetActive(false);
            rarityFrame.gameObject.SetActive(false);
        }

        // ★ 予約ボタン：カードの絵の窓の左上（2026-10-23）
        if (artCard != null && artCard.ArtRoot != null)
        {
            RectTransform rbr = (RectTransform)reserveButton.transform;
            if (rbr.parent != artCard.ArtRoot) rbr.SetParent(artCard.ArtRoot, false);
            // ★ 2026-10-25：絵の窓に重ならないよう、カードの左上の角の外寄りに（以前は武器の絵にかぶっていた）
            rbr.anchorMin = rbr.anchorMax = new Vector2(0f, 1f);
            rbr.pivot = new Vector2(0f, 1f);
            rbr.anchoredPosition = new Vector2(-14f, 18f);
            rbr.sizeDelta = new Vector2(120f, 66f);
            rbr.SetAsLastSibling();
            reserveLabel.fontSize = 30f;
        }

        priceText.text = info.priceLabel ?? "";
        Transform coinT = priceBar.transform.Find("Coin");
        Image coinImg = coinT != null ? coinT.GetComponent<Image>() : null;
        Sprite coinSprite = UIArt.Get(string.IsNullOrEmpty(info.currencyIcon) ? "Icons/icon_gold" : info.currencyIcon);
        if (coinImg != null && coinSprite != null) coinImg.sprite = coinSprite;
        priceText.color = info.affordable ? new Color(1f, 0.85f, 0.4f) : new Color(1f, 0.55f, 0.5f);

        // ─── 状態ごとの見た目 ───
        background.color = info.affordable || info.soldOut
            ? ItemCardView.RarityTint(rarity) : PoorCardColor;
        if (artCard != null)
        {
            background.sprite = null;
            background.color = new Color(1f, 1f, 1f, 0f);   // 押せる範囲だけ残す
            // 買えない時はカード全体を少し暗く
            CanvasGroup cg = artCard.GetComponent<CanvasGroup>();
            if (cg == null) cg = artCard.gameObject.AddComponent<CanvasGroup>();
            cg.alpha = info.affordable || info.soldOut ? 1f : 0.6f;
            cg.blocksRaycasts = false;   // タップは下の札（購入）へ
        }

        soldOutCover.gameObject.SetActive(info.soldOut);
        reservedFrame.gameObject.SetActive(info.reserved && !info.soldOut);

        cardButton.interactable = !info.soldOut && info.affordable;
        cardButton.onClick.RemoveAllListeners();
        if (info.onPurchase != null)
            cardButton.onClick.AddListener(() => info.onPurchase());

        // ★ 2026-11-26 長押しで詳細（吹き出し）
        if (info.tip != null)
        {
            if (tip == null) tip = LongPressTip.Add(background, info.tip);
            else tip.text = info.tip;
        }

        // ★ 2026-11-26 押すと小さな紙（買う／予約）を出す形：札のどこを押しても onTap。予約は印だけ
        if (info.onTap != null)
        {
            cardButton.interactable = !info.soldOut;
            cardButton.onClick.RemoveAllListeners();
            cardButton.onClick.AddListener(() => Tap(info));
            if (reserveZone != null) reserveZone.gameObject.SetActive(false);
            bool mark = info.reserved && !info.soldOut;
            reserveButton.gameObject.SetActive(mark);
            if (mark)
            {
                reserveLabel.text = "予約";
                reserveLabel.color = UITheme.DarkText;
                Image tag = reserveButton.targetGraphic as Image;
                if (tag != null)
                    tag.color = tag.sprite == UIArt.Get("Paper/reserve_tag") ? new Color(1f, 0.85f, 0.5f) : UITheme.Gold;
                reserveButton.interactable = true;
                reserveButton.onClick.RemoveAllListeners();
                reserveButton.onClick.AddListener(() => Tap(info));
            }
            return;
        }

        // ★ 2026-10-25：カードの上半分を押すと予約、下半分を押すと購入。
        //   以前は予約の札をカードの絵の中に置いていて、絵がタップを通す設定のため札が押せなかった
        EnsureReserveZone();
        reserveZone.gameObject.SetActive(!info.soldOut && info.onReserve != null);
        reserveZone.onClick.RemoveAllListeners();
        if (info.onReserve != null)
            reserveZone.onClick.AddListener(() =>
            {
                if (info.reserved || info.canReserve) info.onReserve();
                else StartCoroutine(Shake((RectTransform)reserveButton.transform));   // 予約枠がいっぱい
            });

        // 予約ボタン
        bool showReserve = !info.soldOut;
        reserveButton.gameObject.SetActive(showReserve);
        if (showReserve)
        {
            reserveLabel.text = info.reserved ? "予約中" : "予約";
            reserveLabel.color = info.reserved ? UITheme.DarkText : UITheme.Text;
            Image bg = reserveButton.targetGraphic as Image;
            if (bg != null)
                bg.color = bg.sprite == UIArt.Get("Paper/reserve_tag")
                    ? (info.reserved ? new Color(1f, 0.85f, 0.5f) : Color.white)
                    : (info.reserved ? UITheme.Gold : UITheme.PanelRaised);

            // 予約枠が埋まっている時は、新しく予約できないので押せなくする
            reserveButton.interactable = info.reserved || info.canReserve;

            reserveButton.onClick.RemoveAllListeners();
            if (info.onReserve != null)
                reserveButton.onClick.AddListener(() => info.onReserve());
        }
    }

    // 長押しの吹き出しを閉じた直後の「押した」は数えない
    LongPressTip tip;
    void Tap(Info info)
    {
        if (tip != null && Time.unscaledTime - tip.LastHiddenAt < 0.15f) return;
        info.onTap?.Invoke();
    }

    // 点線の枠（短い線を辺に並べる）
    RectTransform emptyFrame;
    void EnsureEmptyFrame()
    {
        if (emptyFrame != null) return;
        emptyFrame = UITheme.NewRect("EmptyFrame", transform);
        emptyFrame.anchorMin = Vector2.zero; emptyFrame.anchorMax = Vector2.one;
        emptyFrame.offsetMin = new Vector2(8f, 8f); emptyFrame.offsetMax = new Vector2(-8f, -8f);
        Color c = new Color(0.95f, 0.87f, 0.68f, 0.75f);
        const float thick = 5f;
        const int across = 5, down = 9;
        for (int i = 0; i < across; i++)
            for (int side = 0; side < 2; side++)
            {
                Image d = UITheme.NewPanel(emptyFrame, c, "Dash");
                d.raycastTarget = false;
                RectTransform r = d.rectTransform;
                float a = (i + 0.2f) / across, b = (i + 0.8f) / across;
                r.anchorMin = new Vector2(a, side); r.anchorMax = new Vector2(b, side);
                r.pivot = new Vector2(0.5f, side);
                r.offsetMin = r.offsetMax = Vector2.zero;
                r.sizeDelta = new Vector2(0f, thick);
            }
        for (int i = 0; i < down; i++)
            for (int side = 0; side < 2; side++)
            {
                Image d = UITheme.NewPanel(emptyFrame, c, "Dash");
                d.raycastTarget = false;
                RectTransform r = d.rectTransform;
                float a = (i + 0.2f) / down, b = (i + 0.8f) / down;
                r.anchorMin = new Vector2(side, a); r.anchorMax = new Vector2(side, b);
                r.pivot = new Vector2(side, 0.5f);
                r.offsetMin = r.offsetMax = Vector2.zero;
                r.sizeDelta = new Vector2(thick, 0f);
            }
    }

    // 上半分の見えない押し場所（予約）
    Button reserveZone;
    void EnsureReserveZone()
    {
        if (reserveZone != null) return;
        RectTransform z = UITheme.NewRect("ReserveZone", transform);
        z.anchorMin = new Vector2(0f, 0.5f);
        z.anchorMax = Vector2.one;
        z.offsetMin = z.offsetMax = Vector2.zero;
        Image hit = z.gameObject.AddComponent<Image>();
        hit.color = new Color(1f, 1f, 1f, 0f);
        reserveZone = z.gameObject.AddComponent<Button>();
        reserveZone.transition = Selectable.Transition.None;
        z.SetAsLastSibling();
    }

    System.Collections.IEnumerator Shake(RectTransform rt)
    {
        Vector2 basePos = rt.anchoredPosition;
        for (float t = 0f; t < 0.3f; t += Time.unscaledDeltaTime)
        {
            rt.anchoredPosition = basePos + new Vector2(Mathf.Sin(t * 60f) * 6f * (1f - t / 0.3f), 0f);
            yield return null;
        }
        rt.anchoredPosition = basePos;
    }
}
