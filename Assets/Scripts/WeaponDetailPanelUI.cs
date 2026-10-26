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
    private TextMeshProUGUI favoriteLabel;
    private TextMeshProUGUI lockLabel;
    private TextMeshProUGUI costLabel;
    private TextMeshProUGUI goldLabel;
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

        Button back = CreateButton(topBar, "＜ 戻る", 32f, OnBackButton,
            headerColor, Color.white);
        SetLeft((RectTransform)back.transform, 20f, 190f, 76f);

        titleText = CreateText(topBar, "", 40f, textColor, TextAlignmentOptions.Center);
        Stretch(titleText.rectTransform, 220f, 0f, 320f, 0f);

        Button favorite = CreateButton(topBar, "", 26f, OnFavoriteButton,
            cardColor, textColor);
        SetRight((RectTransform)favorite.transform, 170f, 140f, 70f);
        favoriteLabel = favorite.GetComponentInChildren<TextMeshProUGUI>();

        Button lockButton = CreateButton(topBar, "", 26f, OnLockButton,
            cardColor, textColor);
        SetRight((RectTransform)lockButton.transform, 20f, 140f, 70f);
        lockLabel = lockButton.GetComponentInChildren<TextMeshProUGUI>();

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
        bottomBar.sizeDelta = new Vector2(-40f, 120f);

        costLabel = CreateText(bottomBar, "", 30f, textColor, TextAlignmentOptions.MidlineLeft);
        SetLeft(costLabel.rectTransform, 10f, 420f, 46f);
        costLabel.rectTransform.anchoredPosition = new Vector2(10f, 24f);

        goldLabel = CreateText(bottomBar, "", 24f, subTextColor, TextAlignmentOptions.MidlineLeft);
        SetLeft(goldLabel.rectTransform, 10f, 420f, 36f);
        goldLabel.rectTransform.anchoredPosition = new Vector2(10f, -22f);

        upgradeButton = CreateButton(bottomBar, "強化", 36f, OnUpgradeButton,
            headerColor, Color.white);
        SetRight((RectTransform)upgradeButton.transform, 10f, 320f, 100f);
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

        favoriteLabel.text = currentItem.isFavorite ? "★ お気に入り" : "☆ お気に入り";
        lockLabel.text = currentItem.isLocked ? "ロック中" : "ロック";

        ClearChildren(contentRoot);

        BuildHeaderCard(data, lv, isMax);
        BuildStatsCard(data, lv, cur, next, isMax);
        BuildTargetingCard(data);
        BuildEffectsCard(data, lv, isMax);

        RefreshBottomBar(next, isMax);

        Canvas.ForceUpdateCanvases();
        if (scroll != null) scroll.verticalNormalizedPosition = 1f;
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

        // 名前とレア度
        int rarity = (int)data.rarity;
        TextMeshProUGUI name = CreateText(card, data.weaponName, 38f, textColor,
            TextAlignmentOptions.TopLeft);
        name.textWrappingMode = TextWrappingModes.NoWrap;
        name.overflowMode = TextOverflowModes.Ellipsis;
        SetBox(name.rectTransform, 240f, -24f, 520f, 48f);

        TextMeshProUGUI rarityText = CreateText(card,
            $"{RarityLabel(rarity)}　Lv {lv} / {MaxLevel}" + (isMax ? "（最大）" : ""),
            26f, RarityColor(rarity), TextAlignmentOptions.TopLeft);
        SetBox(rarityText.rectTransform, 240f, -78f, 520f, 36f);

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
            SetBox(badge.rectTransform, x, -130f, width, 50f);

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
            TextMeshProUGUI desc = CreateText(card, data.description, 24f, subTextColor,
                TextAlignmentOptions.TopLeft);
            SetBox(desc.rectTransform, 240f, -192f, 520f, 56f);
        }
    }

    // ステータス（現在 → 次のレベル）
    void BuildStatsCard(WeaponData data, int lv, WeaponLevelData cur, WeaponLevelData next, bool isMax)
    {
        AddSectionTitle(isMax ? "ステータス" : "ステータス（強化後の変化）");

        var rows = new List<(string label, string cur, string next, bool up)>
        {
            ("基礎攻撃力", $"{cur.attackPower:0.#}", $"{next.attackPower:0.#}",
                next.attackPower > cur.attackPower),
            ("攻撃参照率", $"{cur.attackReferenceRate * 100:0}%", $"{next.attackReferenceRate * 100:0}%",
                next.attackReferenceRate > cur.attackReferenceRate),
            ("基礎防御力", $"{cur.defensePower:0.#}", $"{next.defensePower:0.#}",
                next.defensePower > cur.defensePower),
            ("防御貫通率", $"{cur.defenseBreakRate * 100:0}%", $"{next.defenseBreakRate * 100:0}%",
                next.defenseBreakRate > cur.defenseBreakRate),
            ("クリティカル率", $"{cur.criticalRate * 100:0}%", $"{next.criticalRate * 100:0}%",
                next.criticalRate > cur.criticalRate),
            ("クリティカル倍率", $"{cur.criticalMultiplier:0.#}", $"{next.criticalMultiplier:0.#}",
                next.criticalMultiplier > cur.criticalMultiplier),
        };

        // ★ 2026-10-25：攻撃力（本体＋アクセサリ＋装備している武器の基礎攻撃力の合計）と、理論火力（攻撃力 × 攻撃参照率）
        //   装備している武器で変わる。装備していない武器は、装備した時の値
        int nextLv = isMax ? lv : lv + 1;
        float curTotal = AttackPowerCalc.Total(currentItem, lv), nextTotal = AttackPowerCalc.Total(currentItem, nextLv);
        float curFire = curTotal * cur.attackReferenceRate, nextFire = nextTotal * next.attackReferenceRate;
        string when = AttackPowerCalc.IsEquipped(currentItem) ? "" : "（装備した時）";
        rows.Insert(0, ("理論火力" + when, $"{curFire:0}", $"{nextFire:0}", nextFire > curFire + 0.01f));
        rows.Insert(1, ("攻撃力" + when, $"{curTotal:0}", $"{nextTotal:0}", nextTotal > curTotal + 0.01f));

        // ★ 武器の個性：攻撃の間隔と、近接なら1回の攻撃で振る回数
        float cycle = data.firingDuration + data.postFireDuration + data.chargingDuration;
        rows.Insert(2, ("攻撃の間隔", $"{cycle:0.0}秒", $"{cycle:0.0}秒", false));
        if (data.moveType == WeaponMoveType.Melee && data.weaponType == WeaponType.Attack)
        {
            int curHits = MeleeWeapon.SlashCountFor(data, lv);
            int nextHits = MeleeWeapon.SlashCountFor(data, isMax ? lv : lv + 1);
            rows.Insert(3, ("振る回数", $"{curHits}回", $"{nextHits}回", nextHits > curHits));
        }

        RectTransform card = CreateCard(rows.Count * 56f + 24f);

        float y = -16f;
        foreach (var row in rows)
        {
            TextMeshProUGUI label = CreateText(card, row.label, 26f, subTextColor,
                TextAlignmentOptions.MidlineLeft);
            SetBox(label.rectTransform, 24f, y, 320f, 48f);

            TextMeshProUGUI curText = CreateText(card, row.cur, 28f, textColor,
                TextAlignmentOptions.MidlineRight);
            SetBox(curText.rectTransform, 360f, y, 160f, 48f);

            if (!isMax)
            {
                TextMeshProUGUI arrow = CreateText(card, "→", 24f,
                    row.up ? improvedStatColor : subTextColor, TextAlignmentOptions.Center);
                SetBox(arrow.rectTransform, 530f, y, 60f, 48f);

                TextMeshProUGUI nextText = CreateText(card, row.next, 28f,
                    row.up ? improvedStatColor : subTextColor, TextAlignmentOptions.MidlineLeft);
                SetBox(nextText.rectTransform, 600f, y, 180f, 48f);
            }

            y -= 56f;
        }
    }

    // ★ 2026-10-25：狙う敵（武器ごとに選ぶ。次の戦いから効く）
    void BuildTargetingCard(WeaponData data)
    {
        if (currentItem == null) return;
        AddSectionTitle("狙う敵");
        bool defense = data.weaponType == WeaponType.Defense;
        string[] names = WeaponTargeting.Names;
        const int Columns = 3;
        int rows = (names.Length + Columns - 1) / Columns;
        float height = 24f + rows * 76f + 64f + (defense ? 80f : 0f);
        RectTransform card = CreateCard(height);

        float colWidth = 236f;
        for (int i = 0; i < names.Length; i++)
        {
            TargetPriority p = (TargetPriority)i;
            bool on = currentItem.targetPriority == p;
            Button b = CreateButton(card, names[i], 26f, () =>
            {
                currentItem.targetPriority = p;
                if (SaveManager.Instance != null) SaveManager.Instance.Save();
                RefreshAll();
            }, on ? headerColor : new Color(0.85f, 0.8f, 0.7f), on ? Color.white : textColor);
            SetBox((RectTransform)b.transform, 20f + (i % Columns) * (colWidth + 12f), -16f - (i / Columns) * 76f, colWidth, 64f);
        }

        float y = -16f - rows * 76f;
        TextMeshProUGUI note = CreateText(card, WeaponTargeting.Notes[(int)currentItem.targetPriority]
            + "。弾や斬撃は、途中に別の敵がいればそちらに当たる", 21f, subTextColor, TextAlignmentOptions.TopLeft);
        note.enableAutoSizing = true; note.fontSizeMin = 16f; note.fontSizeMax = 21f;
        SetBox(note.rectTransform, 24f, y - 4f, 740f, 56f);

        if (defense)
        {
            // ★ 2026-10-26：押すたびに「弾を先に（いつもの）→ 敵を先に → 防ぐだけ（敵を攻撃しない）」
            int mode = currentItem.blockOnly ? 2 : currentItem.enemiesBeforeBullets ? 1 : 0;
            string[] labels = { "敵の弾を先に消す（いつもの）", "敵を先に狙う（弾は敵がいない時）", "防ぐだけ（敵を攻撃しない）" };
            bool changed = mode != 0;
            Button t = CreateButton(card, labels[mode], 24f, () =>
            {
                int next = (mode + 1) % 3;
                currentItem.enemiesBeforeBullets = next == 1;
                currentItem.blockOnly = next == 2;
                if (SaveManager.Instance != null) SaveManager.Instance.Save();
                RefreshAll();
            }, changed ? headerColor : new Color(0.85f, 0.8f, 0.7f), changed ? Color.white : textColor);
            SetBox((RectTransform)t.transform, 20f, y - 64f, 520f, 64f);
            TextMeshProUGUI tn = CreateText(card, "押すと切り替わる", 20f, subTextColor, TextAlignmentOptions.MidlineLeft);
            SetBox(tn.rectTransform, 556f, y - 64f, 220f, 64f);
        }
    }

    // 固有効果（刻印）
    void BuildEffectsCard(WeaponData data, int lv, bool isMax)
    {
        AddSectionTitle("固有効果");

        // ★ 2026-10-26：刻印はレベルごとに1つずつ増える。最大レベルまでの全部を並べ、まだの物は「LvN で」
        WeaponLevelData maxLv = data.levelData != null && data.levelData.Length > 0 ? data.levelData[data.levelData.Length - 1] : null;
        List<UniqueEffect> showEffects = maxLv != null ? maxLv.uniqueEffects : null;
        List<int> unlockAt = new List<int>();
        if (showEffects != null)
            foreach (UniqueEffect e in showEffects) unlockAt.Add(UnlockLevel(data, e));

        RectTransform card = CreateCard(showEffects.Count * 64f + 24f);

        float y = -16f;
        for (int i = 0; i < showEffects.Count; i++)
        {
            UniqueEffect effect = showEffects[i];
            int at = unlockAt[i];
            bool isNew = at > lv;                    // まだ付いていない
            bool isNext = at == lv + 1;              // 次の強化で付く

            Image chip = CreateImage(card, isNew
                ? new Color(0.85f, 0.95f, 0.85f) : new Color(0.95f, 0.93f, 0.88f),
                GeneratedSprites.RoundedRect);
            chip.type = Image.Type.Sliced;
            SetBox(chip.rectTransform, 24f, y, 740f, 56f);

            // ★ 2026-10-23：能力の絵の宝石（UI/Gems）を左に。まだ付いていない能力は暗く
            Sprite gem = UIArt.Get("Gems/" + ItemCardView.GemFor(effect.effectType));
            float textLeft = 20f;
            if (gem != null)
            {
                Image g = UIArt.Icon(chip.rectTransform, gem, "Gem");
                RectTransform gr = g.rectTransform;
                gr.anchorMin = gr.anchorMax = new Vector2(0f, 0.5f);
                gr.pivot = new Vector2(0f, 0.5f);
                gr.anchoredPosition = new Vector2(6f, 0f);
                gr.sizeDelta = new Vector2(52f, 52f);
                if (isNew) g.color = new Color(0.55f, 0.55f, 0.55f, 0.9f);
                textLeft = 66f;
            }
            TextMeshProUGUI text = CreateText(chip.rectTransform,
                EffectLabel(effect), 26f,
                isNew ? (isNext ? improvedStatColor : subTextColor) : textColor, TextAlignmentOptions.MidlineLeft);
            Stretch(text.rectTransform, textLeft, 0f, 120f, 0f);

            if (isNew)
            {
                TextMeshProUGUI tag = CreateText(chip.rectTransform, isNext ? "次の強化で" : $"Lv{at}で", 22f,
                    isNext ? improvedStatColor : subTextColor, TextAlignmentOptions.MidlineRight);
                Stretch(tag.rectTransform, 0f, 0f, 16f, 0f);
            }

            y -= 64f;
        }
    }

    // 下部バー：費用と強化ボタン
    void RefreshBottomBar(WeaponLevelData next, bool isMax)
    {
        // ★ 2026-10-22：合成（同じ物の重複＋ゴールド。足りない重複はかけらで）
        Synthesis.Plan plan = Synthesis.ForWeapon(currentItem);
        int gold = GameManager.Instance != null ? GameManager.Instance.gold : 0;

        if (plan.isMax)
        {
            costLabel.text = "最大レベルです";
            costLabel.color = subTextColor;
            goldLabel.text = "";
        }
        else
        {
            costLabel.text = plan.CopiesLine;
            costLabel.color = textColor;
            goldLabel.text = plan.enoughGold
                ? $"ゴールド　{plan.gold:N0}（所持 {gold:N0}）"
                : $"ゴールド　{plan.gold:N0}（{plan.gold - gold:N0} 足りません）";
            goldLabel.color = plan.enoughGold ? subTextColor : shortGoldColor;
        }

        bool canUpgrade = !plan.isMax;   // 材料を選ぶ画面で、足りるか確かめる
        upgradeButton.interactable = canUpgrade;
        upgradeButtonLabel.text = plan.isMax ? "MAX" : "合成する";

        Image buttonImage = upgradeButton.targetGraphic as Image;
        if (buttonImage != null)
            buttonImage.color = canUpgrade ? headerColor : new Color(0.6f, 0.55f, 0.5f);
    }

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
    void AddSectionTitle(string title)
    {
        TextMeshProUGUI text = CreateText(contentRoot, "■ " + title, 30f, headerColor,
            TextAlignmentOptions.Left);
        LayoutElement layout = text.gameObject.AddComponent<LayoutElement>();
        layout.minHeight = layout.preferredHeight = 44f;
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
