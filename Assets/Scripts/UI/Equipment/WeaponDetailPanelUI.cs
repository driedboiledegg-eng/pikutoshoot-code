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

    public void OpenDetail(InventoryItem item, UpgradePanelUI parent)
    {
        currentItem = item;
        parentUI = parent;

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

        RectTransform root = (RectTransform)detailPanel.transform;

        // 以前からシーンに置かれていた中身は使わないので隠す
        for (int i = root.childCount - 1; i >= 0; i--)
            root.GetChild(i).gameObject.SetActive(false);

        Image panelImage = detailPanel.GetComponent<Image>();
        if (panelImage == null) panelImage = detailPanel.AddComponent<Image>();
        panelImage.sprite = null;
        panelImage.color = backgroundColor;
        panelImage.raycastTarget = true; // 後ろのボタンを押せないようにする

        // ── 上部バー ──
        RectTransform topBar = CreateRect("TopBar", root);
        SetTopBand(topBar, 0f, 110f);

        Button back = CreateButton(topBar, "＜", 36f, OnBackButton,
            headerColor, Color.white);
        SetLeft((RectTransform)back.transform, 20f, 96f, 76f);

        titleText = CreateText(topBar, "", 42f, textColor, TextAlignmentOptions.MidlineLeft);
        GameFonts.UseHeavy(titleText);
        titleText.textWrappingMode = TextWrappingModes.NoWrap;
        titleText.enableAutoSizing = true; titleText.fontSizeMin = 26f; titleText.fontSizeMax = 42f;
        Stretch(titleText.rectTransform, 136f, 0f, 200f, 0f);

        topBarRect = topBar;   // ★と鍵のアイコンのボタンは、開くたびに作り直す（RefreshTopButtons）

        // ── 中身（スクロール） ──
        scroll = CreateScrollView(root, out contentRoot);
        Stretch((RectTransform)scroll.transform, 20f, 150f, 20f, 120f);

        VerticalLayoutGroup layout = contentRoot.gameObject.AddComponent<VerticalLayoutGroup>();
        layout.padding = new RectOffset(4, 4, 4, 30);
        layout.spacing = 16f;
        layout.childControlWidth = layout.childControlHeight = true;
        layout.childForceExpandWidth = true;
        layout.childForceExpandHeight = false;

        // ── 下部バー（費用と強化ボタン） ──
        RectTransform bottomBar = CreateRect("BottomBar", root);
        bottomBar.anchorMin = new Vector2(0f, 0f);
        bottomBar.anchorMax = new Vector2(1f, 0f);
        bottomBar.pivot = new Vector2(0.5f, 0f);
        bottomBar.anchoredPosition = new Vector2(0f, 10f);
        bottomBar.sizeDelta = new Vector2(-40f, 130f);

        Image barBg = DetailKit.Tile(bottomBar, DetailKit.TileStyle.Cream, "BarBack");
        UITheme.Stretch(barBg.rectTransform);
        bottomInfo = CreateRect("Info", bottomBar);   // 材料の枠・ゴールド・？（合成の状態が変わるたびに作り直す）
        Stretch(bottomInfo, 0f, 0f, 340f, 0f);

        upgradeButton = CreateButton(bottomBar, "強化", 36f, OnUpgradeButton,
            headerColor, Color.white);
        SetRight((RectTransform)upgradeButton.transform, 16f, 300f, 92f);
        GameFonts.UseHeavy(upgradeButton.GetComponentInChildren<TextMeshProUGUI>());
        upgradeButtonLabel = upgradeButton.GetComponentInChildren<TextMeshProUGUI>();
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

        BuildHeaderCard(data, lv, isMax);
        BuildStatsCard(data, lv, cur, next, isMax);
        BuildTargetingCard(data);
        BuildEffectsCard(data, lv, isMax);

        RefreshBottomBar(next, isMax);

        Canvas.ForceUpdateCanvases();
        if (scroll != null) scroll.verticalNormalizedPosition = keepScroll ? keep : 1f;
        keepScroll = false;
    }

    bool keepScroll;   // 「くわしい数値」・狙う敵を切り替えた時は、見ている所のまま

    // ★と鍵：文字をやめてアイコンのボタンに
    void RefreshTopButtons()
    {
        if (favoriteButton != null) Destroy(favoriteButton.gameObject);
        if (lockButtonRef != null) Destroy(lockButtonRef.gameObject);
        favoriteButton = DetailKit.IconButton(topBarRect, currentItem.isFavorite ? "Icons/icon_star_on" : "Icons/icon_star_off",
            currentItem.isFavorite, OnFavoriteButton);
        SetRight((RectTransform)favoriteButton.transform, 112f, 76f, 76f);
        lockButtonRef = DetailKit.IconButton(topBarRect, "Icons/icon_lock", currentItem.isLocked, OnLockButton);
        SetRight((RectTransform)lockButtonRef.transform, 20f, 76f, 76f);
    }

    // 武器の基本情報
    void BuildHeaderCard(WeaponData data, int lv, bool isMax)
    {
        RectTransform card = CreateCard(260f);

        // アイコン
        Image iconBg = CreateImage(card, new Color(0.94f, 0.91f, 0.84f),
            GeneratedSprites.RoundedRect);
        iconBg.type = Image.Type.Sliced;
        SetLeft(iconBg.rectTransform, 20f, 200f, 200f);

        Sprite icon = data.iconSprite != null ? data.iconSprite : data.weaponSprite;
        // ★ 2026-10-23：一覧と同じレア度の枠のカード（宝石つき）を大きく出す
        if (UIArt.Get("Cards/card_c") != null)
        {
            iconBg.color = new Color(0f, 0f, 0f, 0f);
            SetLeft(iconBg.rectTransform, 20f, 160f, 240f);
            RectTransform cardRect = new GameObject("BigCard", typeof(RectTransform)).GetComponent<RectTransform>();
            cardRect.SetParent(iconBg.rectTransform, false);
            Stretch(cardRect, 0f, 0f, 0f, 0f);
            ItemCardView.Attach(cardRect.gameObject).Set(new ItemCardView.Info
            {
                icon = icon,
                name = data.weaponName,
                levelLabel = $"Lv {lv}",
                rarity = (int)data.rarity,
                gems = ItemCardView.WeaponGems(data, currentItem != null ? currentItem.level : lv),
                showGems = true,   // 詳細では、穴に特殊能力の宝石
            });
            icon = null;   // 下の古い置き方はしない
        }
        if (icon != null)
        {
            Image iconImage = CreateImage(iconBg.rectTransform, Color.white, icon);
            iconImage.preserveAspect = true;
            Stretch(iconImage.rectTransform, 16f, 16f, 16f, 16f);
        }

        // レア度・Lv・Lv の点（名前は上の見出しにある）
        int rarity = (int)data.rarity;
        RectTransform pill = DetailKit.Pill(card, RarityLabel(rarity), RarityColor(rarity), Color.white, 46f, 26f);
        SetBox(pill, 240f, -26f, pill.sizeDelta.x, 46f);
        TextMeshProUGUI lvText = CreateText(card, isMax ? $"Lv {lv} MAX" : $"Lv {lv}", 36f, textColor, TextAlignmentOptions.MidlineLeft);
        GameFonts.UseHeavy(lvText);
        SetBox(lvText.rectTransform, 252f + pill.sizeDelta.x, -22f, 200f, 54f);
        float lvW = lvText.GetPreferredValues(lvText.text).x;
        RectTransform pips = DetailKit.Pips(card, lv, MaxLevel, 28f);
        SetBox(pips, 268f + pill.sizeDelta.x + lvW, -35f, pips.sizeDelta.x, 28f);

        // バッジ（属性・攻防・遠近）
        string[] labels =
        {
            data.moveType == WeaponMoveType.Melee ? "近接"
                : data.moveType == WeaponMoveType.InstantLaser ? "光線" : "遠距離",
            ElementLabel(data.element),
            data.weaponType == WeaponType.Attack ? "攻撃タイプ" : "防御タイプ",
        };
        Color[] colors =
        {
            data.moveType == WeaponMoveType.Melee ? MeleeColor : RangedColor,
            data.element == WeaponElement.Magic ? MagicColor
                : data.element == WeaponElement.Blood ? BloodColor : PhysicalColor,
            data.weaponType == WeaponType.Attack ? AttackColor : DefenseColor,
        };

        float x = 240f;
        for (int i = 0; i < labels.Length; i++)
        {
            float width = (UIArt.Get("Types/type_melee") != null ? 90f : 60f) + labels[i].Length * 25f;
            Image badge = CreateImage(card, colors[i], GeneratedSprites.RoundedRect);
            badge.type = Image.Type.Sliced;
            SetBox(badge.rectTransform, x, -96f, width, 50f);

            // ★ 種類の印の絵（2026-10-23）を文字の左に
            string[] icons =
            {
                data.moveType == WeaponMoveType.Melee ? "Types/type_melee" : "Types/type_ranged",
                data.element == WeaponElement.Magic ? "Types/type_magic"
                    : data.element == WeaponElement.Blood ? "Types/type_blood" : "Types/type_physical",
                data.weaponType == WeaponType.Attack ? "Types/type_attack" : "Types/type_defense",
            };
            Sprite mark = UIArt.Get(icons[i]);
            float textLeft = 0f;
            if (mark != null)
            {
                Image m = UIArt.Icon(badge.rectTransform, mark, "Mark");
                RectTransform mr = m.rectTransform;
                mr.anchorMin = mr.anchorMax = new Vector2(0f, 0.5f);
                mr.pivot = new Vector2(0f, 0.5f);
                mr.anchoredPosition = new Vector2(2f, 0f);
                mr.sizeDelta = new Vector2(46f, 46f);
                textLeft = 44f;
            }
            TextMeshProUGUI badgeText = CreateText(badge.rectTransform, labels[i], 24f,
                Color.white, TextAlignmentOptions.Center);
            Stretch(badgeText.rectTransform, textLeft, 0f, 0f, 0f);

            x += width + 12f;
        }

        if (!string.IsNullOrEmpty(data.description))
        {
            // 説明は1行（長い分は「…」）
            TextMeshProUGUI desc = CreateText(card, data.description, 24f, subTextColor,
                TextAlignmentOptions.TopLeft);
            desc.textWrappingMode = TextWrappingModes.NoWrap;
            desc.overflowMode = TextOverflowModes.Ellipsis;
            SetBox(desc.rectTransform, 240f, -170f, 540f, 36f);
        }
    }

    // ステータス：大事な4つを大きなタイル（今 → 次。上がる所は緑）、細かい数値は「くわしい数値 ▼」の中
    void BuildStatsCard(WeaponData data, int lv, WeaponLevelData cur, WeaponLevelData next, bool isMax)
    {
        AddSectionTitle(isMax ? "ステータス" : "強化すると");
        string N(string now, string nxt, bool up) => isMax ? now : DetailKit.ValueText(now, nxt, up);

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
            int curHits = MeleeWeapon.SlashCountFor(data, lv);
            int nextHits = MeleeWeapon.SlashCountFor(data, nextLv);
            hits = !isMax && nextHits > curHits ? $"×{curHits}→{nextHits}回" : $"×{curHits}回";
        }

        RectTransform grid = DetailKit.TileGrid(contentRoot, 2, 150f, 1000f);
        DetailKit.StatTile(grid, "Types/stat_power", "理論火力", N($"{curFire:0}", $"{nextFire:0}", nextFire > curFire + 0.01f), note: when);
        DetailKit.StatTile(grid, "Types/type_attack", "攻撃力", N($"{curTotal:0}", $"{nextTotal:0}", nextTotal > curTotal + 0.01f), note: when);
        DetailKit.StatTile(grid, "Types/stat_interval", "攻撃の間隔", $"{cycle:0.0}<size=60%>秒</size>", note: hits);
        DetailKit.StatTile(grid, "Types/stat_critical", "会心",
            N($"{cur.criticalRate * 100:0}%", $"{next.criticalRate * 100:0}%", next.criticalRate > cur.criticalRate),
            note: $"×{cur.criticalMultiplier:0.#}" + (!isMax && next.criticalMultiplier > cur.criticalMultiplier ? $"→{next.criticalMultiplier:0.#}" : ""));

        // くわしい数値（開いた時だけ。両方 0 の行は出さない）
        Button toggle = CreateButton(contentRoot, "", 26f, () => { showDetails = !showDetails; keepScroll = true; RefreshAll(); },
            new Color(1f, 0.98f, 0.94f), subTextColor);
        DetailKit.Height(toggle, 64f);
        TextMeshProUGUI tl = toggle.GetComponentInChildren<TextMeshProUGUI>();
        tl.text = "くわしい数値";
        tl.alignment = TextAlignmentOptions.MidlineLeft;
        Stretch(tl.rectTransform, 28f, 0f, 80f, 0f);
        Image chev = DetailKit.Icon(toggle.transform, "Kit/chevron_down");
        if (chev != null)
        {
            SetRight(chev.rectTransform, 24f, 36f, 36f);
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
            SetBox(label.rectTransform, 82f, y, 320f, 56f);
            bool up = row.n > row.c + 0.001f;
            TextMeshProUGUI val = CreateText(card, isMax ? row.c.ToString(row.fmt)
                : DetailKit.ValueText(row.c.ToString(row.fmt), row.n.ToString(row.fmt), up, 0.85f), 30f, textColor, TextAlignmentOptions.MidlineRight);
            val.richText = true;
            GameFonts.UseHeavy(val);
            SetBox(val.rectTransform, 400f, y, 600f, 56f);
            y -= 60f;
        }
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
            Image dot = CreateImage(card, i == index ? headerColor : new Color(0.82f, 0.77f, 0.7f), GeneratedSprites.Circle);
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
            }, changed ? headerColor : new Color(0.93f, 0.89f, 0.82f), changed ? Color.white : textColor);
            SetBox((RectTransform)t.transform, 20f, -166f, 1000f, 84f);
            ((RectTransform)t.transform).anchorMax = new Vector2(1f, 1f);
            ((RectTransform)t.transform).sizeDelta = new Vector2(-40f, 84f);
            Image bi = DetailKit.Icon(t.transform, "Target/target_bullet_clear");
            if (bi != null) SetLeft(bi.rectTransform, 12f, 64f, 64f);
            TextMeshProUGUI tl = t.GetComponentInChildren<TextMeshProUGUI>();
            tl.text = labels[mode];
            tl.alignment = TextAlignmentOptions.MidlineLeft;
            Stretch(tl.rectTransform, 92f, 0f, 120f, 0f);
            for (int i = 0; i < 3; i++)
            {
                Image dot = CreateImage(t.transform, i == mode ? (changed ? Color.white : headerColor) : new Color(0.7f, 0.65f, 0.6f, 0.7f), GeneratedSprites.Circle);
                SetRight(dot.rectTransform, 24f + (2 - i) * 26f, 14f, 14f);
            }
        }
    }

    Button ArrowButton(Transform parent, string sprite, string fallback, Action onClick)
    {
        Button b = CreateButton(parent, "", 34f, onClick, new Color(0.95f, 0.91f, 0.84f), headerColor);
        Image ic = DetailKit.Icon(b.transform, sprite);
        TextMeshProUGUI l = b.GetComponentInChildren<TextMeshProUGUI>();
        if (ic != null) { Stretch(ic.rectTransform, 22f, 30f, 22f, 30f); l.text = ""; }
        else l.text = fallback;
        return b;
    }

    // 刻印：丸を上・下・上…とジグザグに並べる。長押しで効果の吹き出し（LongPressTip）
    //   ★ 2026-10-27：一覧の文字をやめ、宝石の丸だけにした。付いている物は明るく金の光、
    //   次の強化で付く物は緑の輪、まだの物は暗く「LvN」の札
    const float GemSize = 170f, GemRise = 62f;

    void BuildEffectsCard(WeaponData data, int lv, bool isMax)
    {
        WeaponLevelData maxLv = data.levelData != null && data.levelData.Length > 0 ? data.levelData[data.levelData.Length - 1] : null;
        List<UniqueEffect> showEffects = maxLv != null ? maxLv.uniqueEffects : null;
        if (showEffects == null || showEffects.Count == 0) return;

        TextMeshProUGUI title = AddSectionTitle("刻印");
        TextMeshProUGUI hint = CreateText(title.rectTransform, "長押しで効果", 22f, subTextColor, TextAlignmentOptions.MidlineRight);
        Stretch(hint.rectTransform, 0f, 0f, 12f, 0f);   // 見出しの行の右に

        RectTransform area = CreateRect("Engravings", contentRoot);
        LayoutElement le = area.gameObject.AddComponent<LayoutElement>();
        le.minHeight = le.preferredHeight = GemSize + GemRise * 2f + 20f;

        int n = showEffects.Count;
        for (int i = 0; i < n; i++)
        {
            UniqueEffect effect = showEffects[i];
            int at = UnlockLevel(data, effect);
            bool owned = at <= lv;
            bool isNext = at == lv + 1;

            RectTransform slot = CreateRect("Engraving" + (i + 1), area);
            slot.anchorMin = slot.anchorMax = new Vector2((i + 0.5f) / n, 0.5f);
            slot.pivot = new Vector2(0.5f, 0.5f);
            slot.sizeDelta = new Vector2(GemSize, GemSize);
            slot.anchoredPosition = new Vector2(0f, i % 2 == 0 ? GemRise : -GemRise);

            // 後ろの光（付いている＝金、次で付く＝緑）
            if (owned || isNext)
            {
                Image glow = CreateImage(slot, owned ? new Color(1f, 0.78f, 0.3f, 0.55f) : new Color(0.35f, 0.85f, 0.4f, 0.6f),
                    owned ? GeneratedSprites.RadialGlow : GeneratedSprites.Circle);
                glow.raycastTarget = false;
                float pad = owned ? -GemSize * 0.22f : -8f;
                Stretch(glow.rectTransform, pad, pad, pad, pad);
            }

            // 丸い台
            Image disc = CreateImage(slot, owned ? Color.white : new Color(0.78f, 0.74f, 0.7f), null);
            Sprite round = UIArt.Get("Kit/btn_round");
            if (round != null) { disc.sprite = round; disc.preserveAspect = true; }
            else { disc.sprite = GeneratedSprites.Circle; disc.color = owned ? new Color(0.93f, 0.86f, 0.72f) : new Color(0.75f, 0.71f, 0.66f); }
            Stretch(disc.rectTransform, 0f, 0f, 0f, 0f);

            // 宝石（まだの物は暗く）
            Sprite gem = UIArt.Get("Gems/" + ItemCardView.GemFor(effect.effectType));
            if (gem != null)
            {
                Image g = UIArt.Icon(disc.rectTransform, gem, "Gem");
                g.preserveAspect = true;
                g.raycastTarget = false;
                Stretch(g.rectTransform, GemSize * 0.2f, GemSize * 0.2f, GemSize * 0.2f, GemSize * 0.2f);
                if (!owned) g.color = isNext ? new Color(0.8f, 0.8f, 0.8f, 1f) : new Color(0.42f, 0.4f, 0.4f, 0.9f);
            }

            // まだの物は「LvN」（次の強化で付く物は「次」）の札を下に
            if (!owned)
            {
                RectTransform pill = DetailKit.Pill(slot, isNext ? "次" : $"Lv{at}",
                    isNext ? improvedStatColor : new Color(0.42f, 0.36f, 0.32f), Color.white, 40f, 24f);
                pill.anchorMin = pill.anchorMax = new Vector2(0.5f, 0f);
                pill.pivot = new Vector2(0.5f, 0.5f);
                pill.anchoredPosition = new Vector2(0f, 4f);
                LayoutElement pl = pill.GetComponent<LayoutElement>();
                pill.sizeDelta = new Vector2(pl != null && pl.preferredWidth > 0f ? pl.preferredWidth : 90f, 40f);
            }

            UniqueEffect e = effect;
            LongPressTip.Add(disc, () => EffectTip(e, at, lv));
        }
    }

    // 長押しの吹き出しの文：名前・数値・どうなるか・付く時
    static string EffectTip(UniqueEffect e, int at, int lv)
    {
        string state = at <= lv ? "<color=#F2C45A>付いている</color>"
            : at == lv + 1 ? "<color=#7CE07A>次の強化で付く</color>"
            : $"<color=#B8ADA2>Lv{at}で付く</color>";
        return $"<size=34><b>{EffectLabel(e)}</b></size>\n{EffectDesc(e)}\n{state}";
    }

    static string EffectDesc(UniqueEffect e)
    {
        switch (e.effectType)
        {
            case UniqueEffectType.TripleShot: return "一度に3発撃つ";
            case UniqueEffectType.Penetrate: return "弾が敵をつらぬいて進む";
            case UniqueEffectType.Explosion: return "当たった所で爆発し、まわりの敵にもダメージ";
            case UniqueEffectType.Lifesteal: return "与えたダメージの一部だけHPが回復する";
            case UniqueEffectType.SlowEnemy: return "当てた敵の動きを遅くする";
            case UniqueEffectType.DefenseDown: return "当てた敵の防御を下げる";
            case UniqueEffectType.BulletSizeUp: return "弾が大きくなり、当てやすくなる";
            case UniqueEffectType.ExtraSlash: return "1回の攻撃で斬る回数が増える";
            case UniqueEffectType.Chain: return "当たると近くの敵へつながって当たる";
            case UniqueEffectType.Homing: return "弾が敵を追いかける";
            case UniqueEffectType.Bounce: return "弾が敵に当たってはね返り、次の敵に当たる";
            case UniqueEffectType.Reflect: return "敵の弾をはね返す";
            case UniqueEffectType.Boomerang: return "弾が手元に戻ってきて、帰りも当たる";
            case UniqueEffectType.MultiLock: return "何体もの敵を同時に狙う";
            default: return "";
        }
    }

    // 下部バー：材料の枠（集まった数）・ゴールド・「？」（長い説明はここ）・合成ボタン
    void RefreshBottomBar(WeaponLevelData next, bool isMax)
    {
        // ★ 2026-10-22：合成（同じ物の重複＋ゴールド。足りない重複はかけらで）
        Synthesis.Plan plan = Synthesis.ForWeapon(currentItem);
        ClearChildren(bottomInfo);

        if (plan.isMax)
        {
            TextMeshProUGUI m = CreateText(bottomInfo, "最大レベル", 32f, subTextColor, TextAlignmentOptions.MidlineLeft);
            GameFonts.UseHeavy(m);
            Stretch(m.rectTransform, 28f, 0f, 0f, 0f);
        }
        else
        {
            int have = Mathf.Min(plan.have, plan.need);
            RectTransform slots = DetailKit.MaterialSlots(bottomInfo, have, plan.need, 58f);
            SetBox(slots, 24f, -14f, slots.sizeDelta.x, 58f);
            TextMeshProUGUI count = CreateText(bottomInfo, $"{have}/{plan.need}", 30f,
                have >= plan.need ? improvedStatColor : shortGoldColor, TextAlignmentOptions.MidlineLeft);
            GameFonts.UseHeavy(count);
            SetBox(count.rectTransform, 32f + slots.sizeDelta.x, -14f, 120f, 58f);

            Image coin = DetailKit.Icon(bottomInfo, "Icons/icon_gold");
            if (coin != null) SetBox(coin.rectTransform, 26f, -78f, 36f, 36f);
            TextMeshProUGUI gold = CreateText(bottomInfo, $"{plan.gold:N0}", 28f,
                plan.enoughGold ? textColor : shortGoldColor, TextAlignmentOptions.MidlineLeft);
            GameFonts.UseHeavy(gold);
            SetBox(gold.rectTransform, 70f, -76f, 220f, 40f);

            Button help = DetailKit.HelpButton(bottomInfo, () => plan.CopiesLine + "\n" +
                (plan.enoughGold ? $"ゴールド {plan.gold:N0}（所持 {GoldNow():N0}）" : $"ゴールド {plan.gold:N0}（{plan.gold - GoldNow():N0} 足りない）"));
            SetRight((RectTransform)help.transform, 12f, 56f, 56f);
        }

        bool canUpgrade = !plan.isMax;   // 材料を選ぶ画面で、足りるか確かめる
        upgradeButton.interactable = canUpgrade;
        upgradeButtonLabel.text = plan.isMax ? "MAX" : "合成する";

        Image buttonImage = upgradeButton.targetGraphic as Image;
        if (buttonImage != null)
            buttonImage.color = canUpgrade ? headerColor : new Color(0.6f, 0.55f, 0.5f);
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

        // ★ 2026-10-22：材料を自分で選ぶ画面を開く（合成できたら描き直す）
        SynthesisPicker.Open(this, Synthesis.ForWeapon(currentItem), () =>
        {
            RefreshAll();
            if (parentUI != null) parentUI.RefreshListFromDetail();
        });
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
    static int UnlockLevel(WeaponData data, UniqueEffect target)
    {
        for (int i = 0; i < data.levelData.Length; i++)
        {
            WeaponLevelData l = data.levelData[i];
            if (l == null || l.uniqueEffects == null) continue;
            UniqueEffect e = l.uniqueEffects.Find(x => x.effectType == target.effectType);
            if (e != null && e.effectValue >= target.effectValue - 0.001f) return i + 1;
        }
        return data.levelData.Length;
    }

    static string EffectLabel(UniqueEffect effect)
    {
        switch (effect.effectType)
        {
            case UniqueEffectType.TripleShot: return "3連射";
            case UniqueEffectType.Penetrate: return "貫通";
            case UniqueEffectType.Explosion:
                return $"爆発　半径 {effect.effectValue:0.#}";
            case UniqueEffectType.Lifesteal:
                return $"吸血　ダメージの {effect.effectValue * 100:0}%";
            case UniqueEffectType.SlowEnemy:
                return $"鈍足　速さ -{(1f - effect.effectValue) * 100:0}% / {effect.duration:0.#}秒";
            case UniqueEffectType.DefenseDown:
                return $"防御ダウン　{effect.effectValue * 100:0}% / {effect.duration:0.#}秒";
            case UniqueEffectType.BulletSizeUp:
                return $"弾のサイズ　{effect.effectValue:0.#}倍";
            case UniqueEffectType.ExtraSlash:
                return $"斬撃回数　+{effect.effectValue:0}";
            case UniqueEffectType.Chain:
                return $"連鎖　{effect.effectValue:0}回";
            case UniqueEffectType.Homing:
                return $"追尾　強さ {effect.effectValue:0.#}";
            case UniqueEffectType.Bounce:
                return $"跳弾　{effect.effectValue:0}回";
            case UniqueEffectType.Reflect: return "反射";
            case UniqueEffectType.Boomerang: return "ブーメラン";
            case UniqueEffectType.MultiLock:
                return $"複数ロックオン　{effect.effectValue:0}体";
            default: return "なし";
        }
    }

    // ======================
    //  UI部品
    // ======================
    TextMeshProUGUI AddSectionTitle(string title)
    {
        TextMeshProUGUI text = CreateText(contentRoot, "■ " + title, 30f, headerColor,
            TextAlignmentOptions.Left);
        LayoutElement layout = text.gameObject.AddComponent<LayoutElement>();
        layout.minHeight = layout.preferredHeight = 44f;
        return text;
    }

    // 縦に積むカードを1枚作る
    RectTransform CreateCard(float height)
    {
        Image card = CreateImage(contentRoot, cardColor, GeneratedSprites.RoundedRect);
        card.type = Image.Type.Sliced;
        card.raycastTarget = false;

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
