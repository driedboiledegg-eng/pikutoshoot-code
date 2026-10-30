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
    const float SectionTop    = 118f;   // 2026-10-23 上の札を消したので詰める
    const float SectionStep   = 502f;
    const float LabelHeight   = 46f;
    const float GridHeight    = 440f;   // 2026-10-23 カードをひとまわり大きく

    // コードで作る部品
    bool layoutBuilt;
    UITheme.Chip goldChip;
    UITheme.Chip shardChip;
    UITheme.Chip reserveChip;
    TextMeshProUGUI[] sectionLabels = new TextMeshProUGUI[3];

    private readonly List<GameObject> spawnedCards = new List<GameObject>();

    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    // 表示・非表示
    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    void OnEnable()
    {
        BuildLayout();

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

        // 死神ショップボタン（右上）
        if (deathShopButton == null)
            deathShopButton = FindChildButton("DeathShopButton");
        if (deathShopButton != null)
        {
            UITheme.StyleButton(deathShopButton, UITheme.PanelRaised,
                UITheme.Text, 28f);
            UITheme.PlaceTopRight(
                (RectTransform)deathShopButton.transform, 26f, 18f, 300f, 88f);
        }

        // 更新ボタン（所持金の右）
        if (refreshButton != null)
        {
            UITheme.StyleButton(refreshButton, UITheme.Accent, Color.white, 26f, "更新");
            // ★ 死神ショップの左に並べる
            UITheme.PlaceTopRight(
                (RectTransform)refreshButton.transform, 26f + 300f + 16f, 18f, 250f, 88f);
        }

        // 3つの区画
        // ★ 2026-10-29：武器 → スキル → アクセサリ の順（ほかの画面のタブとそろえる）
        BuildSection(0, "武器", weaponContainer);
        BuildSection(1, "スキル", skillContainer);
        BuildSection(2, "アクセサリ", accessoryContainer);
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
            shop.unlockedWeaponSlots, shop.maxWeaponSlots,
            "死神ショップで\n武器の枠を解放");

        CreateCards(shop.AccessoryStock, accessoryContainer,
            shop.unlockedAccessorySlots, shop.maxAccessorySlots,
            "死神ショップで\nアクセサリの枠を解放");

        CreateCards(shop.SkillStock, skillContainer,
            shop.unlockedSkillSlots, shop.maxSkillSlots,
            "死神ショップで\nスキルの枠を解放");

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
        int unlockedSlots, int maxSlots, string lockedHint)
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

        // 未解放の枠
        for (; shown < maxSlots; shown++)
        {
            GameObject card = NewCard(container);
            ShopCardView.Attach(card).Set(new ShopCardView.Info
            {
                locked = true,
                lockedHint = lockedHint,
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
        else ShopCardView.Attach(card).Set(BuildInfo(entry));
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
