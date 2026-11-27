using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections.Generic;

// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
// ショップ画面のUI
//
// 【前の問題】
//  ・画面全体が黄緑一色で、何がどこにあるのか分からない
//  ・武器・アクセサリ・スキルの区切りに名前がなく、
//    未解放の枠はただの空白になっていた
//  ・所持ゴールドもかけらも画面に出ていない
//  ・更新ボタンの値段が分からない
//
// 【直した点】
//  ・見出し＋所持金＋更新ボタンを上にまとめた
//  ・3つの区画に名前と「2/4」のような解放数を付けた
//  ・未解放の枠は「未解放・死神ショップで解放」のカードで埋める
//  ・カードの中身は ShopCardView（装備一覧カードと同じ作り）に任せる
//
// 並びはコードでアンカー指定するので、Unity側の配置に左右されない。
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
public class ShopPanelUI : MonoBehaviour
{
    [Header("=== カードのPrefab ===")]
    [Tooltip("商品カードのPrefab（未設定ならコードで作る）")]
    public GameObject cardPrefab;

    [Header("=== カードを並べる親オブジェクト ===")]
    [Tooltip("武器カードを並べる場所")]
    public Transform weaponContainer;

    [Tooltip("アクセサリカードを並べる場所")]
    public Transform accessoryContainer;

    [Tooltip("スキルカードを並べる場所")]
    public Transform skillContainer;

    [Header("=== 通貨表示（省略可。無ければコードで作る）===")]
    public TextMeshProUGUI goldText;
    public TextMeshProUGUI skillShardText;

    [Header("=== 更新ボタン ===")]
    public Button refreshButton;
    public TextMeshProUGUI refreshCostText;

    [Header("=== 予約数表示 ===")]
    public TextMeshProUGUI reserveCountText;

    [Header("=== 死神ショップボタン（省略可）===")]
    [Tooltip("置き場所と見た目を整えるために使う")]
    public Button deathShopButton;

    // ─── 画面の並び（上からの位置。基準は1000x1640）───
    const float SideMargin    = 30f;
    const float ChipY         = 132f;
    const float ChipHeight    = 68f;
    const float SectionTop    = 232f;   // ★ 2026-11-26 1 段目（戻る＋枚）と 2 段目（予約・更新）の下。下の帯が無い分だけ画面が長い
    const float Row2Y         = 104f;
    const float Row2H         = 72f;
    const float SectionStep   = 502f;
    const float LabelHeight   = 46f;
    const float GridHeight    = 440f;   // 2026-10-23 カードをひとまわり大きく

    // コードで作る部品
    bool layoutBuilt;
    UITheme.Chip goldChip;
    UITheme.Chip shardChip;
    UITheme.Chip reserveChip;
    TextMeshProUGUI[] sectionLabels = new TextMeshProUGUI[3];
    // ★ 2026-11-26 店の 2 枚（docs/SCREEN_PLAN.md §6・§17）：1 段目・予約の数・押した時の小さな紙
    RectTransform sheetRow, modal;
    TextMeshProUGUI reserveLabel;

    private readonly List<GameObject> spawnedCards = new List<GameObject>();

    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    // 表示・非表示
    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    void OnEnable()
    {
        BuildLayout();
        BuildSheetRow();
        if (modal != null) HomeKit.Clear(modal);
        ShopSheets.SetArrival(false);   // 「入荷」の印は、店を開いたら消す

        if (refreshButton != null)
        {
            refreshButton.onClick.RemoveAllListeners();
            refreshButton.onClick.AddListener(OnRefreshButton);
        }

        if (ShopManager.Instance != null)
        {
            ShopManager.Instance.OnShopUpdated -= RefreshUI;
            ShopManager.Instance.OnShopUpdated += RefreshUI;
        }

        RefreshUI();
    }

    void OnDisable()
    {
        if (ShopManager.Instance != null)
            ShopManager.Instance.OnShopUpdated -= RefreshUI;
    }

    // 所持金は購入以外（強化画面など）でも減るので毎フレーム見る
    void Update()
    {
        UpdateCurrencyDisplay();
    }

    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    // 画面の骨組みを1回だけ組み立てる
    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    void BuildLayout()
    {
        if (layoutBuilt) return;
        layoutBuilt = true;

        RectTransform root = (RectTransform)transform;

        // 背景
        UITheme.MakePanel(gameObject, UITheme.Panel);   // ★ 古い紙（2026-10-22）

        // 見出し
        TextMeshProUGUI title = UITheme.NewText(root, "ショップ", 46f,
            UITheme.Text, TextAlignmentOptions.Left, "Title");
        UITheme.PlaceTopLeft(title.rectTransform, SideMargin, 18f, 520f, 58f);

        TextMeshProUGUI subtitle = UITheme.NewText(root,
            "ステージをクリアすると品ぞろえが変わる", 21f,
            UITheme.SubText, TextAlignmentOptions.Left, "Subtitle");
        UITheme.PlaceTopLeft(subtitle.rectTransform, SideMargin, 80f, 620f, 34f);

        // 所持金のチップ
        goldChip = UITheme.NewChip(root, "ゴールド", UITheme.Gold, "GoldChip");
        UITheme.PlaceTopLeft(goldChip.root.rectTransform,
            SideMargin, ChipY, 226f, ChipHeight);

        shardChip = UITheme.NewChip(root, "スキルのかけら", UITheme.Shard, "ShardChip");
        UITheme.PlaceTopLeft(shardChip.root.rectTransform,
            SideMargin + 238f, ChipY, 250f, ChipHeight);

        reserveChip = UITheme.NewChip(root, "予約枠", UITheme.Accent, "ReserveChip");
        UITheme.PlaceTopLeft(reserveChip.root.rectTransform,
            SideMargin + 500f, ChipY, 190f, ChipHeight);
        // ★ 2026-10-23：上の帯と重なるので出さない（ゴールド・かけら・予約枠）。見出しも背景の絵の上では読めないので出さない
        goldChip.root.gameObject.SetActive(false);
        shardChip.root.gameObject.SetActive(false);
        reserveChip.root.gameObject.SetActive(false);
        title.gameObject.SetActive(false);
        subtitle.gameObject.SetActive(false);

        // ★ 2026-11-26 「亡者の市」のボタンは無くす（1 段目の枚の切り替えになった）。
        //   名前も変える：HomeSceneManager.RefreshLocks が "DeathShopButton" を出し直すため
        if (deathShopButton == null)
            deathShopButton = FindChildButton("DeathShopButton");
        if (deathShopButton != null)
        {
            deathShopButton.gameObject.name = "DeathShopButtonOld";
            deathShopButton.gameObject.SetActive(false);
        }

        // 1 段目：戻る ＋ ショップ／亡者の市
        sheetRow = UITheme.NewRect("SheetRow", root);
        UITheme.PlaceTopStretch(sheetRow, 16f, 8f, EquipSheets.RowH);

        // 2 段目：予約 n/枠（左）・更新（右）
        Image reserveBox = HomeKit.Box(root, HomeKit.Paper, "ReserveBox");
        HomeKit.TL(reserveBox.rectTransform, SideMargin, Row2Y, 250f, Row2H);
        reserveLabel = HomeKit.Text(reserveBox.transform, "", 30f, HomeKit.Ink, TextAlignmentOptions.Center, "T", true);
        HomeKit.Fill(reserveLabel.rectTransform);
        EquipSheets.Protect(reserveBox.transform);

        if (refreshButton != null)
        {
            UITheme.StyleButton(refreshButton, UITheme.Accent, Color.white, 26f, "更新");
            UITheme.PlaceTopRight(
                (RectTransform)refreshButton.transform, SideMargin, Row2Y, 300f, Row2H);
        }

        // 3つの区画
        // ★ 2026-10-29：武器 → スキル → アクセサリ の順（ほかの画面のタブとそろえる）
        BuildSection(0, "武器", weaponContainer);
        BuildSection(1, "スキル", skillContainer);
        BuildSection(2, "アクセサリ", accessoryContainer);

        // 押した時の小さな紙を出す層（いちばん手前）
        modal = HomeKit.Rect(root, "ShopModal");
        HomeKit.Fill(modal);
        modal.SetAsLastSibling();
    }

    void BuildSheetRow()
    {
        if (sheetRow == null) return;
        ShopSheets.BuildRow(sheetRow, 0, out _, out _);
    }

    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    // ★ 札を押した時の小さな紙：買う／予約（押してすぐには買わない）
    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    void OpenBuyPaper(ShopItemEntry entry)
    {
        if (entry == null || entry.isSoldOut || modal == null || ShopManager.Instance == null) return;
        HomeKit.Clear(modal);
        modal.SetAsLastSibling();

        RectTransform paper = HomeKit.Rect(modal, "BuyPaper");
        HomeKit.Fill(paper);
        void Close() { if (paper != null) { paper.gameObject.SetActive(false); Destroy(paper.gameObject); } }

        Image dim = HomeKit.Flat(paper, HomeKit.Dim, "Dim", true);
        HomeKit.Fill(dim.rectTransform);
        Button dimBtn = dim.gameObject.AddComponent<Button>();
        dimBtn.transition = Selectable.Transition.None;
        dimBtn.onClick.AddListener(Close);

        Image card = HomeKit.Box(paper, HomeKit.Paper, "Card", true);
        HomeKit.Center(card.rectTransform, 860f, 380f);
        Button eat = card.gameObject.AddComponent<Button>();   // 紙の中を押しても閉じない
        eat.transition = Selectable.Transition.None;

        ShopCardView.Info info = BuildInfo(entry);

        RectTransform icon = HomeKit.IconFrame(card.transform, entry.GetIcon(), RarityOf(entry), 150f);
        HomeKit.TL(icon, 36f, 36f, 150f, 150f);

        TextMeshProUGUI name = HomeKit.Text(card.transform, entry.GetItemName(), 38f, HomeKit.Ink, TextAlignmentOptions.MidlineLeft, "Name", true);
        HomeKit.Top(name.rectTransform, 40f, 64f, 214f, 30f);
        name.enableAutoSizing = true; name.fontSizeMin = 24f; name.fontSizeMax = 38f;

        Sprite coin = UIArt.Get(string.IsNullOrEmpty(info.currencyIcon) ? "Icons/icon_gold" : info.currencyIcon);
        if (coin != null)
        {
            Image c = HomeKit.Picture(card.transform, coin, "Coin");
            HomeKit.TL(c.rectTransform, 214f, 116f, 52f, 52f);
        }
        TextMeshProUGUI price = HomeKit.Text(card.transform, info.priceLabel, 40f,
            info.affordable ? HomeKit.Ink : HomeKit.Bad, TextAlignmentOptions.MidlineLeft, "Price", true);
        HomeKit.Top(price.rectTransform, 110f, 64f, 276f, 30f);

        RectTransform row = HomeKit.HRow(card.transform, 96f, 16f, TextAnchor.MiddleCenter, 0, 0, "Buttons");
        HomeKit.Bottom(row, 28f, 96f, 30f, 30f);

        bool canReserve = info.reserved || info.canReserve;
        Button reserve = HomeKit.Button(row, info.reserved ? "予約を外す" : "予約", HomeKit.Btn.Normal, () =>
        {
            Close();
            if (ShopManager.Instance != null) ShopManager.Instance.ToggleReserve(entry);
        }, 30f, "ReserveButton");
        HomeKit.Size(reserve, -1f, 96f, 1f);
        Dim(reserve, !canReserve);

        Button buy = HomeKit.Button(row, "買う", HomeKit.Btn.Primary, () =>
        {
            Close();
            if (ShopManager.Instance != null) ShopManager.Instance.PurchaseItem(entry);
        }, 34f, "BuyButton");
        HomeKit.Size(buy, -1f, 96f, 1.4f);
        Dim(buy, !info.affordable);

        EquipSheets.Protect(paper);
    }

    static void Dim(Button b, bool off)
    {
        if (!off) return;
        b.interactable = false;
        CanvasGroup g = b.gameObject.AddComponent<CanvasGroup>();
        g.alpha = 0.45f;
    }

    // 長押しで出す詳細
    static string TipOf(ShopItemEntry entry)
    {
        switch (entry.itemType)
        {
            case ShopItemEntry.ShopItemType.Weapon: return entry.weaponData != null ? ItemTips.Weapon(entry.weaponData) : "";
            case ShopItemEntry.ShopItemType.Skill: return entry.skillData != null ? ItemTips.Skill(entry.skillData) : "";
            case ShopItemEntry.ShopItemType.Accessory: return entry.accessoryData != null ? ItemTips.Accessory(entry.accessoryData) : "";
        }
        return "";
    }

    void BuildSection(int index, string label, Transform container)
    {
        RectTransform root = (RectTransform)transform;
        float top = SectionTop + index * SectionStep;

        TextMeshProUGUI text = UITheme.NewText(root, label, 30f,
            UITheme.Text, TextAlignmentOptions.Left, label + "Label");
        UITheme.PlaceTopLeft(text.rectTransform,
            SideMargin, top, 600f, LabelHeight);
        sectionLabels[index] = text;

        if (container == null) return;

        // カードを置く場所を区画の形に整える
        RectTransform rect = (RectTransform)container;
        UITheme.PlaceTopStretch(rect, SideMargin, top + LabelHeight + 6f, GridHeight);
        Image containerImage = container.GetComponent<Image>();   // ★ 2026-11-27 シーンに残った灰色の板を消す
        if (containerImage != null) { containerImage.sprite = null; containerImage.color = new Color(0f, 0f, 0f, 0f); containerImage.raycastTarget = false; }

        // 一段へこんだ背景を敷いて、区画の区切りを分かりやすくする
        Image back = UITheme.NewPanel(root, UITheme.PanelSunken, label + "Back");
        UITheme.PlaceTopStretch(back.rectTransform,
            SideMargin, top + LabelHeight + 6f, GridHeight);
        back.transform.SetSiblingIndex(rect.GetSiblingIndex());
        // ★ 2026-10-23：灰色の板の代わりに木の棚（UI/Shop/shop_shelf）、区画の名前は鎖で吊るした木の札
        Sprite shelf = UIArt.Get("Shop/shop_shelf");
        if (shelf != null)
        {
            back.sprite = shelf; back.type = Image.Type.Sliced; back.pixelsPerUnitMultiplier = 0.45f; back.color = Color.white;
            Sprite sign = UIArt.Get("Shop/shop_sign");
            if (sign != null)
            {
                Image si = UIArt.Icon(root, sign, label + "Sign");
                si.preserveAspect = true;
                UITheme.PlaceTopLeft(si.rectTransform, SideMargin + 40f, top - 50f, 250f, 120f);
                si.transform.SetSiblingIndex(text.transform.GetSiblingIndex());
                UITheme.PlaceTopLeft(text.rectTransform, SideMargin + 40f, top + 6f, 250f, 56f);
                text.alignment = TextAlignmentOptions.Center;
                text.color = UITheme.LightText;
                text.fontStyle = FontStyles.Bold;
                text.enableAutoSizing = true; text.fontSizeMin = 18f; text.fontSizeMax = 30f;
                TextOutline.Set(text, 0.2f, new Color32(40, 18, 8, 255));
            }
        }

        // 4枠を横に並べる
        GridLayoutGroup grid = container.GetComponent<GridLayoutGroup>();
        if (grid == null) grid = container.gameObject.AddComponent<GridLayoutGroup>();
        grid.padding = shelf != null ? new RectOffset(30, 30, 20, 40) : new RectOffset(14, 14, 14, 14);   // 棚の柱と前の板の内側
        grid.spacing = new Vector2(10f, 0f);
        grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
        grid.constraintCount = 4;
        grid.childAlignment = TextAnchor.UpperCenter;
        grid.startAxis = GridLayoutGroup.Axis.Horizontal;
        grid.cellSize = new Vector2(222f, GridHeight - 28f);
    }

    Button FindChildButton(string name)
    {
        Transform t = transform.Find(name);
        return t != null ? t.GetComponent<Button>() : null;
    }

    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    // 全体を描き直す
    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    void RefreshUI()
    {
        if (ShopManager.Instance == null) return;
        ShopManager shop = ShopManager.Instance;

        BuildLayout();

        foreach (GameObject card in spawnedCards)
            if (card != null) { card.SetActive(false); Destroy(card); }
        spawnedCards.Clear();

        CreateCards(shop.WeaponStock, weaponContainer,
            shop.unlockedWeaponSlots, shop.maxWeaponSlots);

        CreateCards(shop.AccessoryStock, accessoryContainer,
            shop.unlockedAccessorySlots, shop.maxAccessorySlots);

        CreateCards(shop.SkillStock, skillContainer,
            shop.unlockedSkillSlots, shop.maxSkillSlots);

        SetSectionLabel(0, "武器", shop.unlockedWeaponSlots, shop.maxWeaponSlots);
        SetSectionLabel(1, "スキル", shop.unlockedSkillSlots, shop.maxSkillSlots);
        SetSectionLabel(2, "アクセサリ", shop.unlockedAccessorySlots, shop.maxAccessorySlots);

        UpdateCurrencyDisplay();

        // 更新ボタンに値段を出す（押す前に分かるように）
        if (refreshButton != null)
        {
            TextMeshProUGUI label =
                refreshButton.GetComponentInChildren<TextMeshProUGUI>(true);
            if (label != null) label.text = $"更新  {shop.refreshCost} G";

            bool canAfford = GameManager.Instance != null
                && GameManager.Instance.gold >= shop.refreshCost;
            refreshButton.interactable = canAfford;
        }

        if (refreshCostText != null)
            refreshCostText.text = shop.refreshCost.ToString();

        if (reserveLabel != null)
            reserveLabel.text = $"予約 {shop.GetReservedCount()}/{shop.unlockedReserveSlots}";

        if (reserveCountText != null)
            reserveCountText.text =
                $"予約 {shop.GetReservedCount()}/{shop.unlockedReserveSlots}";
    }

    void SetSectionLabel(int index, string name, int unlocked, int max)
    {
        if (sectionLabels[index] == null) return;
        sectionLabels[index].text = $"{name}   {unlocked}/{max}";
    }

    void UpdateCurrencyDisplay()
    {
        if (GameManager.Instance == null) return;

        string gold = UITheme.FormatNumber(GameManager.Instance.gold);
        string shard = UITheme.FormatNumber(GameManager.Instance.skillPoints);

        if (goldChip != null)  goldChip.value.text = gold;
        if (shardChip != null) shardChip.value.text = shard;

        if (reserveChip != null && ShopManager.Instance != null)
            reserveChip.value.text =
                $"{ShopManager.Instance.GetReservedCount()}" +
                $"/{ShopManager.Instance.unlockedReserveSlots}";

        if (goldText != null)       goldText.text = gold;
        if (skillShardText != null) skillShardText.text = shard;
    }

    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    // カードを並べる
    //
    // 解放済みの枠は商品、未解放の枠は「未解放」のカードで埋める。
    // 空白のままだと、品切れなのか未解放なのか分からないため。
    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    void CreateCards(List<ShopItemEntry> stock, Transform container,
        int unlockedSlots, int maxSlots)
    {
        if (container == null) return;

        int shown = 0;

        if (stock != null)
        {
            foreach (ShopItemEntry entry in stock)
            {
                GameObject card = NewCard(container);
                ApplyEntry(card, entry);
                spawnedCards.Add(card);
                shown++;
            }
        }

        // 解放済みなのに在庫が無い分（通常は起きないが保険）
        for (; shown < unlockedSlots; shown++)
        {
            GameObject card = NewCard(container);
            ShopCardView.Attach(card).Set(new ShopCardView.Info
            {
                locked = true,
                lockedHint = "品切れ",
            });
            spawnedCards.Add(card);
        }

        // まだ開いていない枠：点線の空の枠だけ。押すと亡者の市の枚へ（★ 2026-11-26）
        for (; shown < maxSlots; shown++)
        {
            GameObject card = NewCard(container);
            ShopCardView.Attach(card).Set(new ShopCardView.Info
            {
                locked = true,
                empty = true,
                onTap = () => ShopSheets.Go(1),
            });
            spawnedCards.Add(card);
        }
    }

    GameObject NewCard(Transform container)
    {
        if (cardPrefab != null)
            return Instantiate(cardPrefab, container);

        GameObject card = new GameObject("ShopCard", typeof(RectTransform));
        card.transform.SetParent(container, false);
        return card;
    }

    void ApplyEntry(GameObject card, ShopItemEntry entry)
    {
        if (entry == null) return;

        // Prefabに元から付いているスクリプトにも商品を伝えておく
        ShopItemCardUI legacy = card.GetComponent<ShopItemCardUI>();
        if (legacy != null) legacy.Setup(entry);

        // ★ 2026-11-26 押すと小さな紙（買う／予約）。長押しで詳細
        ShopCardView.Info info = BuildInfo(entry);
        info.onTap = () => OpenBuyPaper(entry);
        info.tip = () => TipOf(entry);
        ShopCardView.Attach(card).Set(info);
    }

    // 商品1件分の表示内容を作る（ShopItemCardUI からも使う）
    public static ShopCardView.Info BuildInfo(ShopItemEntry entry)
    {
        ShopItemEntry.Currency pay = entry.PayWith;
        int held = GameManager.Instance == null ? 0
            : pay == ShopItemEntry.Currency.Gold ? GameManager.Instance.gold
            : pay == ShopItemEntry.Currency.Shard ? GameManager.Instance.skillPoints
            : GameManager.Instance.deathCoins;

        int reserved = ShopManager.Instance != null
            ? ShopManager.Instance.GetReservedCount() : 0;
        int reserveSlots = ShopManager.Instance != null
            ? ShopManager.Instance.unlockedReserveSlots : 0;

        return new ShopCardView.Info
        {
            icon = entry.GetIcon(),
            name = entry.GetItemName(),
            badges = BadgesOf(entry),
            rarity = RarityOf(entry),
            priceLabel = $"{entry.price:N0}",   // ★ 2026-10-29 何で払うかは値段の前の印で見せる（アクセサリは死神コイン）
            currencyIcon = pay == ShopItemEntry.Currency.Gold ? "Icons/icon_gold"
                : pay == ShopItemEntry.Currency.Shard ? "Icons/icon_shard" : "Icons/icon_deathcoin",
            affordable = held >= entry.price,
            soldOut = entry.isSoldOut,
            reserved = entry.isReserved,
            canReserve = reserved < reserveSlots,
            onPurchase = () =>
            {
                if (ShopManager.Instance != null)
                    ShopManager.Instance.PurchaseItem(entry);
            },
            onReserve = () =>
            {
                if (ShopManager.Instance != null)
                    ShopManager.Instance.ToggleReserve(entry);
            },
        };
    }

    // ★ 種類の印（装備のカードと同じ。2026-10-23）
    static ItemCardView.Badge[] BadgesOf(ShopItemEntry entry)
    {
        if (entry.itemType == ShopItemEntry.ShopItemType.Weapon && entry.weaponData != null)
            return new[]
            {
                ItemCardView.ElementBadge(entry.weaponData.element),
                ItemCardView.WeaponTypeBadge(entry.weaponData.weaponType),
                ItemCardView.MoveTypeBadge(entry.weaponData.moveType),
            };
        if (entry.itemType == ShopItemEntry.ShopItemType.Skill && entry.skillData != null)
            return ItemCardView.SkillBadges(entry.skillData);
        return null;
    }

    static int RarityOf(ShopItemEntry entry)
    {
        switch (entry.itemType)
        {
            case ShopItemEntry.ShopItemType.Weapon:
                return entry.weaponData != null ? (int)entry.weaponData.rarity : 0;
            case ShopItemEntry.ShopItemType.Accessory:
                return entry.accessoryData != null ? entry.accessoryData.rarity : 0;
            case ShopItemEntry.ShopItemType.Skill:
                return entry.skillData != null ? entry.skillData.rarity : 0;
        }
        return 0;
    }

    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    // 更新ボタン
    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    void OnRefreshButton()
    {
        if (ShopManager.Instance == null) return;

        if (!ShopManager.Instance.ManualRefresh())
            Debug.Log("🏪 更新できません（ゴールド不足）");
    }
}
