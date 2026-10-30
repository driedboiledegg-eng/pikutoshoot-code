using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
// ★ アクセサリの詳細・強化（2026-10-28 作り直し。スキルの詳細と同じ部品：DetailKit）
//   ・「現在のLv／次のLv」のタブ・緑の四角の絵・白いボタンをやめ、1画面で「今 → 次」（上がる所は緑）
//   ・レア度の枠に入れたアイコン。名前・レア度・Lv（●●○○○）・説明・★と鍵
//   ・攻撃・防御・HP のボーナスは、0 でない物だけ大きなタイル
//   ・効き目：今のLvまでの効果を種類ごとに足した値（次のLvで増える所は緑）
//   ・Lvごとに付く効果は札（付いている物は茶、次のLvで付く物は緑、まだの物は灰色で「LvN」）
//   ・合成は材料の枠とゴールドだけ（長い説明は「？」）
// 画面はコードで組み立てる。シーンに置いてあった古い部品は隠す（Inspector の参照は残っていても使わない）
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
public class AccessoryDetailPanelUI : MonoBehaviour
{
    // 以前のシーンの部品（残っていても使わない。消すとシーンの参照が切れるので残す）
    [Header("=== 以前の部品（使わない） ===")]
    public TextMeshProUGUI nameText;
    public TextMeshProUGUI levelText;
    public Image iconImage;
    public Image rarityFrame;
    public Button currentLvTabButton;
    public Button nextLvTabButton;
    public TextMeshProUGUI attackBonusText;
    public TextMeshProUGUI defenseBonusText;
    public TextMeshProUGUI hpBonusText;
    public Transform effectListContent;
    public GameObject effectEntryPrefab;
    public Button upgradeButton;
    public TextMeshProUGUI upgradeButtonText;
    public Button backButton;
    public Button favoriteButton;
    public Button lockButton;
    public TextMeshProUGUI upgradeCostText;

    const int MaxLevel = 5;
    static readonly Color Brown = new Color(0.42f, 0.23f, 0.12f);
    static readonly string[] RarityLabels = { "C", "R", "SR", "SSR", "UR" };

    AccessoryInventoryItem currentItem;
    UpgradePanelUI parentUI;

    bool built;
    RectTransform content;
    ScrollRect scroll;
    RectTransform barInfo;
    Button synthButton;
    TextMeshProUGUI synthLabel;
    RectTransform closeRect;

    public void OpenDetail(AccessoryInventoryItem item, UpgradePanelUI parent)
    {
        currentItem = item;
        parentUI = parent;
        gameObject.SetActive(true);
        Build();
        RefreshUI();
    }

    // ━━━ 組み立て（スキルの詳細と同じ形） ━━━
    void Build()
    {
        if (built) return;
        built = true;
        RectTransform root = (RectTransform)transform;
        for (int i = root.childCount - 1; i >= 0; i--) root.GetChild(i).gameObject.SetActive(false);

        Image dim = GetComponent<Image>();
        if (dim == null) dim = gameObject.AddComponent<Image>();
        dim.sprite = null;
        dim.color = new Color(0.06f, 0.03f, 0.02f, 0.72f);
        dim.raycastTarget = true;   // 後ろの一覧を押せないように

        Image card = DetailKit.Tile(root, DetailKit.TileStyle.Cream, "Card");
        card.raycastTarget = true;
        UITheme.Stretch(card.rectTransform, 20f, 20f, 20f, 20f);

        // 閉じる
        Image closeBg = UITheme.NewPanel(card.rectTransform, new Color(0.93f, 0.88f, 0.8f), "Close", true);
        closeBg.sprite = GeneratedSprites.Circle;
        Button close = closeBg.gameObject.AddComponent<Button>();
        close.targetGraphic = closeBg;
        close.onClick.AddListener(OnBackButton);
        Sprite x = UIArt.Get("Kit/close");
        if (x != null) { Image xi = UIArt.Icon(closeBg.rectTransform, x, "X"); UITheme.Stretch(xi.rectTransform, 18f, 18f, 18f, 18f); }
        else { TextMeshProUGUI xt = DetailKit.Text(closeBg.rectTransform, "×", 40f, Brown, TextAlignmentOptions.Center, true); UITheme.Stretch(xt.rectTransform); }
        RectTransform cr = closeBg.rectTransform;
        cr.anchorMin = cr.anchorMax = new Vector2(1f, 1f);
        cr.pivot = new Vector2(1f, 1f);
        cr.anchoredPosition = new Vector2(-14f, -14f);
        cr.sizeDelta = new Vector2(100f, 100f);
        closeRect = cr;

        // 中身（スクロール）
        RectTransform view = UITheme.NewRect("Scroll", card.rectTransform);
        UITheme.Stretch(view, 24f, 170f, 24f, 24f);
        Image hit = view.gameObject.AddComponent<Image>();
        hit.color = new Color(1f, 1f, 1f, 0f);
        view.gameObject.AddComponent<RectMask2D>();
        content = UITheme.NewRect("Content", view);
        content.anchorMin = new Vector2(0f, 1f); content.anchorMax = new Vector2(1f, 1f);
        content.pivot = new Vector2(0.5f, 1f);
        content.anchoredPosition = Vector2.zero; content.sizeDelta = Vector2.zero;
        VerticalLayoutGroup v = content.gameObject.AddComponent<VerticalLayoutGroup>();
        v.spacing = 16f;
        v.padding = new RectOffset(0, 0, 0, 20);
        v.childControlWidth = v.childControlHeight = true;
        v.childForceExpandWidth = true; v.childForceExpandHeight = false;
        ContentSizeFitter fit = content.gameObject.AddComponent<ContentSizeFitter>();
        fit.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
        scroll = view.gameObject.AddComponent<ScrollRect>();
        scroll.viewport = view; scroll.content = content;
        scroll.horizontal = false; scroll.scrollSensitivity = 30f;

        // 合成の欄（下に固定）
        Image bar = DetailKit.Tile(card.rectTransform, DetailKit.TileStyle.Parchment, "SynthBar");
        RectTransform br = bar.rectTransform;
        br.anchorMin = new Vector2(0f, 0f); br.anchorMax = new Vector2(1f, 0f);
        br.pivot = new Vector2(0.5f, 0f);
        br.offsetMin = new Vector2(20f, 20f); br.offsetMax = new Vector2(-20f, 150f);
        barInfo = UITheme.NewRect("Info", br);
        UITheme.Stretch(barInfo, 0f, 0f, 330f, 0f);

        Image sb = UITheme.NewPanel(br, Brown, "Synth", true);
        sb.sprite = GeneratedSprites.RoundedRect; sb.type = Image.Type.Sliced;
        synthButton = sb.gameObject.AddComponent<Button>();
        synthButton.targetGraphic = sb;
        synthButton.onClick.AddListener(OnUpgradeButton);
        RectTransform sbr = sb.rectTransform;
        sbr.anchorMin = sbr.anchorMax = new Vector2(1f, 0.5f);
        sbr.pivot = new Vector2(1f, 0.5f);
        sbr.anchoredPosition = new Vector2(-16f, 0f);
        sbr.sizeDelta = new Vector2(290f, 96f);
        synthLabel = DetailKit.Text(sbr, "合成する", 36f, new Color(1f, 0.96f, 0.88f), TextAlignmentOptions.Center, true);
        UITheme.Stretch(synthLabel.rectTransform);
        closeRect.SetAsLastSibling();   // スクロールより前に出す（押せるように）
    }

    // ━━━ 中身 ━━━
    void RefreshUI()
    {
        if (currentItem == null || currentItem.accessoryData == null) return;
        AccessoryData data = currentItem.accessoryData;
        int lv = Mathf.Clamp(currentItem.level, 1, MaxLevel);
        bool isMax = lv >= MaxLevel;

        for (int i = content.childCount - 1; i >= 0; i--) { GameObject c = content.GetChild(i).gameObject; c.SetActive(false); Destroy(c); }

        BuildHeader(data, lv);
        BuildBonuses(data, lv, isMax);
        BuildTotals(data, lv, isMax);
        BuildEffects(data, lv);
        RefreshBar();

        Canvas.ForceUpdateCanvases();
        scroll.verticalNormalizedPosition = 1f;
    }

    void BuildHeader(AccessoryData data, int lv)
    {
        RectTransform head = UITheme.NewRect("Header", content);
        DetailKit.Height(head, 300f);

        GameObject frame = SkillFrameCard.Create(head, data.iconSprite, data.accessoryName, data.rarity, true, null);
        DetailKit.PlaceTL((RectTransform)frame.transform, 0f, 0f, 220f, 290f);

        TextMeshProUGUI name = DetailKit.Text(head, data.accessoryName, 50f, DetailKit.Ink, TextAlignmentOptions.MidlineLeft, true, "Name");
        name.enableAutoSizing = true; name.fontSizeMin = 30f; name.fontSizeMax = 50f;
        DetailKit.PlaceTL(name.rectTransform, 244f, 8f, 600f, 64f);

        int r = Mathf.Clamp(data.rarity, 0, RarityLabels.Length - 1);
        RectTransform pill = DetailKit.Pill(head, RarityLabels[r], RarityColor(r), Color.white, 44f, 24f);
        DetailKit.PlaceTL(pill, 244f, 84f, pill.sizeDelta.x, 44f);
        TextMeshProUGUI lvText = DetailKit.Text(head, lv >= MaxLevel ? $"Lv {lv} MAX" : $"Lv {lv}", 34f, DetailKit.Ink, TextAlignmentOptions.MidlineLeft, true, "Lv");
        float lvW = lvText.GetPreferredValues(lvText.text).x;
        DetailKit.PlaceTL(lvText.rectTransform, 256f + pill.sizeDelta.x, 80f, lvW + 10f, 52f);
        RectTransform pips = DetailKit.Pips(head, lv, MaxLevel, 26f);
        DetailKit.PlaceTL(pips, 276f + pill.sizeDelta.x + lvW, 93f, pips.sizeDelta.x, 26f);

        TextMeshProUGUI desc = DetailKit.Text(head, data.description, 25f, DetailKit.Sub, TextAlignmentOptions.TopLeft, false, "Desc");
        desc.textWrappingMode = TextWrappingModes.Normal;
        desc.overflowMode = TextOverflowModes.Ellipsis;
        desc.rectTransform.anchorMin = new Vector2(0f, 1f); desc.rectTransform.anchorMax = new Vector2(1f, 1f);
        desc.rectTransform.pivot = new Vector2(0f, 1f);
        desc.rectTransform.offsetMin = new Vector2(244f, -232f); desc.rectTransform.offsetMax = new Vector2(-90f, -144f);

        Button fav = DetailKit.IconButton(head, currentItem.isFavorite ? "Icons/icon_star_on" : "Icons/icon_star_off", currentItem.isFavorite, () =>
        {
            if (InventoryManager.Instance != null) InventoryManager.Instance.ToggleAccessoryFavorite(currentItem.uniqueId);
            RefreshUI();
        }, 64f);
        DetailKit.PlaceTL((RectTransform)fav.transform, 244f, 236f, 64f, 64f);
        Button lk = DetailKit.IconButton(head, "Icons/icon_lock", currentItem.isLocked, () =>
        {
            if (InventoryManager.Instance != null) InventoryManager.Instance.ToggleAccessoryLock(currentItem.uniqueId);
            RefreshUI();
        }, 64f);
        DetailKit.PlaceTL((RectTransform)lk.transform, 320f, 236f, 64f, 64f);
    }

    // 攻撃・防御・HP のボーナス（そのLvの値。0 の物は出さない）
    void BuildBonuses(AccessoryData data, int lv, bool isMax)
    {
        AccessoryLevelData cur = data.GetLevelData(lv);
        AccessoryLevelData next = isMax ? cur : data.GetLevelData(lv + 1) ?? cur;
        if (cur == null) return;
        var tiles = new List<(string icon, string label, string value)>();
        void Add(string icon, string label, float now, float nxt)
        {
            if (now <= 0f && nxt <= 0f) return;
            tiles.Add((icon, label, isMax ? $"+{now:0}" : DetailKit.ValueText($"+{now:0}", $"+{nxt:0}", nxt > now + 0.01f, 0.6f)));
        }
        Add("Types/stat_damage", "攻撃力", cur.attackBonus, next.attackBonus);
        Add("Types/stat_defense", "防御力", cur.defenseBonus, next.defenseBonus);
        Add("Types/stat_heal", "最大HP", cur.hpBonus, next.hpBonus);
        if (tiles.Count == 0) return;

        Section(isMax ? "ステータス" : "次のLvで");
        RectTransform grid = DetailKit.TileGrid(content, Mathf.Min(tiles.Count, 3), 150f, 1000f);
        foreach (var t in tiles) DetailKit.StatTile(grid, t.icon, t.label, t.value, DetailKit.TileStyle.Highlight, 46f);
    }

    // 効き目：今のLvまでに付いた効果を、種類ごとに足した値（次のLvで変わる所は「→ 次」を緑で）
    void BuildTotals(AccessoryData data, int lv, bool isMax)
    {
        List<(AccessoryEffectType type, float value)> now = Totals(data, lv);
        List<(AccessoryEffectType type, float value)> after = isMax ? now : Totals(data, lv + 1);
        var types = new List<AccessoryEffectType>();
        foreach (var t in now) types.Add(t.type);
        foreach (var t in after) if (!types.Contains(t.type)) types.Add(t.type);
        if (types.Count == 0) return;

        Section("効き目");
        Image box = DetailKit.Tile(content, DetailKit.TileStyle.Parchment, "Info");
        VerticalLayoutGroup v = box.gameObject.AddComponent<VerticalLayoutGroup>();
        v.padding = new RectOffset(28, 28, 18, 18);
        v.spacing = 4f;
        v.childControlWidth = v.childControlHeight = true;
        v.childForceExpandWidth = true; v.childForceExpandHeight = false;
        ContentSizeFitter fit = box.gameObject.AddComponent<ContentSizeFitter>();
        fit.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        foreach (AccessoryEffectType type in types)
        {
            bool has = now.Exists(t => t.type == type);
            float a = has ? now.Find(t => t.type == type).value : 0f;
            float b = after.Exists(t => t.type == type) ? after.Find(t => t.type == type).value : a;
            string text = has ? EffectValue(type, a) : "―";
            if (!isMax && (!has || !Mathf.Approximately(a, b))) text += $"<color=#1E9438>　→ {EffectValue(type, b)}</color>";

            RectTransform row = UITheme.NewRect("Row", box.rectTransform);
            DetailKit.Height(row, 44f);
            TextMeshProUGUI l = DetailKit.Text(row, EffectName(type), 26f, DetailKit.Sub, TextAlignmentOptions.MidlineLeft, false, "Label");
            l.rectTransform.anchorMin = new Vector2(0f, 0f); l.rectTransform.anchorMax = new Vector2(0.45f, 1f);
            l.rectTransform.offsetMin = l.rectTransform.offsetMax = Vector2.zero;
            TextMeshProUGUI val = DetailKit.Text(row, text, 28f, DetailKit.Ink, TextAlignmentOptions.MidlineRight, true, "Value");
            val.enableAutoSizing = true; val.fontSizeMin = 18f; val.fontSizeMax = 28f;
            val.rectTransform.anchorMin = new Vector2(0.45f, 0f); val.rectTransform.anchorMax = new Vector2(1f, 1f);
            val.rectTransform.offsetMin = val.rectTransform.offsetMax = Vector2.zero;
        }
    }

    // Lv1〜指定Lvの効果を、種類ごとに足す（出てきた順）
    static List<(AccessoryEffectType type, float value)> Totals(AccessoryData data, int lv)
    {
        var list = new List<(AccessoryEffectType type, float value)>();
        foreach (AccessoryUniqueEffect e in data.GetAllEffects(Mathf.Clamp(lv, 1, MaxLevel)))
        {
            if (e == null) continue;
            int i = list.FindIndex(t => t.type == e.effectType);
            if (i < 0) list.Add((e.effectType, e.effectValue));
            else list[i] = (e.effectType, list[i].value + e.effectValue);
        }
        return list;
    }

    // Lvごとに付く効果（札）
    void BuildEffects(AccessoryData data, int lv)
    {
        var list = new List<(AccessoryUniqueEffect e, int at)>();
        for (int l = 1; l <= MaxLevel; l++)
        {
            AccessoryLevelData d = data.GetLevelData(l);
            if (d == null || d.unlockedEffects == null) continue;
            foreach (AccessoryUniqueEffect e in d.unlockedEffects) if (e != null) list.Add((e, l));
        }
        if (list.Count == 0) return;

        Section("Lvごとに付く効果");
        // ★ 2026-10-29：3列の札だと、横にはみ出て見切れていた。幅いっぱいの札を縦に並べる
        RectTransform flow = UITheme.NewRect("Effects", content);
        VerticalLayoutGroup v = flow.gameObject.AddComponent<VerticalLayoutGroup>();
        v.spacing = 10f;
        v.childControlWidth = true; v.childForceExpandWidth = true;
        v.childControlHeight = true; v.childForceExpandHeight = false;
        foreach (var (e, at) in list)
        {
            bool have = at <= lv, isNext = at == lv + 1;
            Color bg = !have ? (isNext ? new Color(0.2f, 0.6f, 0.28f) : new Color(0.62f, 0.58f, 0.54f)) : new Color(0.45f, 0.36f, 0.28f);
            string label = $"Lv{at}　{EffectName(e.effectType)}　{EffectValue(e.effectType, e.effectValue)}".TrimEnd() + (have ? "" : isNext ? "　（次のLvで付く）" : "");
            RectTransform p = DetailKit.Pill(flow, label, bg, Color.white, 64f, 26f);
            LayoutElement le = p.GetComponent<LayoutElement>();
            if (le == null) le = p.gameObject.AddComponent<LayoutElement>();
            le.preferredHeight = 64f; le.minHeight = 64f;
            le.preferredWidth = -1f; le.minWidth = -1f; le.flexibleWidth = 1f;   // 幅いっぱい
            TextMeshProUGUI t = p.GetComponentInChildren<TextMeshProUGUI>();
            if (t != null) { t.enableAutoSizing = true; t.fontSizeMin = 18f; t.fontSizeMax = 26f; t.alignment = TextAlignmentOptions.MidlineLeft; t.margin = new Vector4(24f, 0f, 16f, 0f); }
        }
    }

    void Section(string title)
    {
        TextMeshProUGUI t = DetailKit.Text(content, title, 28f, Brown, TextAlignmentOptions.BottomLeft, true, "Section");
        DetailKit.Height(t, 48f);
    }

    // ━━━ 合成の欄 ━━━
    void RefreshBar()
    {
        Synthesis.Plan plan = Synthesis.ForAccessory(currentItem);
        for (int i = barInfo.childCount - 1; i >= 0; i--) Destroy(barInfo.GetChild(i).gameObject);

        if (plan.isMax)
        {
            TextMeshProUGUI m = DetailKit.Text(barInfo, plan.capped ? $"上限 Lv{plan.cap}<size=70%><color=#8C7660>　死神ショップで解放</color></size>" : "最大レベル",
                32f, plan.capped ? DetailKit.Ink : DetailKit.Sub, TextAlignmentOptions.MidlineLeft, true);
            UITheme.Stretch(m.rectTransform, 28f, 0f, 0f, 0f);
        }
        else
        {
            int have = Mathf.Min(plan.have, plan.need);
            RectTransform slots = DetailKit.MaterialSlots(barInfo, have, plan.need, 56f);
            DetailKit.PlaceTL(slots, 24f, 14f, slots.sizeDelta.x, 56f);
            TextMeshProUGUI count = DetailKit.Text(barInfo, $"{have}/{plan.need}", 30f, have >= plan.need ? DetailKit.Up : DetailKit.Red, TextAlignmentOptions.MidlineLeft, true);
            DetailKit.PlaceTL(count.rectTransform, 32f + slots.sizeDelta.x, 14f, 120f, 56f);
            Image coin = DetailKit.Icon(barInfo, "Icons/icon_gold");
            if (coin != null) DetailKit.PlaceTL(coin.rectTransform, 26f, 80f, 34f, 34f);
            TextMeshProUGUI gold = DetailKit.Text(barInfo, $"{plan.gold:N0}", 28f, plan.enoughGold ? DetailKit.Ink : DetailKit.Red, TextAlignmentOptions.MidlineLeft, true);
            DetailKit.PlaceTL(gold.rectTransform, 68f, 78f, 220f, 38f);
            int now = GameManager.Instance != null ? GameManager.Instance.gold : 0;
            Button help = DetailKit.HelpButton(barInfo, () => plan.CopiesLine + "\n" +
                (plan.enoughGold ? $"ゴールド {plan.gold:N0}（所持 {now:N0}）" : $"ゴールド {plan.gold:N0}（{plan.gold - now:N0} 足りない）"));
            RectTransform hr = (RectTransform)help.transform;
            hr.anchorMin = hr.anchorMax = new Vector2(1f, 0.5f);
            hr.pivot = new Vector2(1f, 0.5f);
            hr.anchoredPosition = new Vector2(-8f, 0f);
        }
        synthButton.interactable = !plan.isMax;
        synthLabel.text = plan.capped ? "上限" : plan.isMax ? "MAX" : "合成する";
        ((Image)synthButton.targetGraphic).color = plan.isMax ? new Color(0.6f, 0.55f, 0.5f) : Brown;
    }

    // ━━━ 文字 ━━━
    // レア度の色（スキル・武器の札と同じ落ち着いた色。データの色は白・純色で文字が読みにくいため）
    static Color RarityColor(int r)
    {
        switch (r)
        {
            case 1: return new Color(0.25f, 0.6f, 0.3f);
            case 2: return new Color(0.2f, 0.42f, 0.8f);
            case 3: return new Color(0.55f, 0.28f, 0.8f);
            case 4: return new Color(0.85f, 0.6f, 0.1f);
            default: return new Color(0.5f, 0.46f, 0.42f);
        }
    }

    static string EffectName(AccessoryEffectType type)
    {
        switch (type)
        {
            case AccessoryEffectType.AttackUp: return "攻撃力";
            case AccessoryEffectType.DefenseUp: return "防御力";
            case AccessoryEffectType.HPUp: return "最大HP";
            case AccessoryEffectType.MaxMPUp: return "最大MP";
            case AccessoryEffectType.MPRecoveryUp: return "MPの回復";
            case AccessoryEffectType.AttackSpeedUp: return "攻撃の速さ";
            case AccessoryEffectType.CriticalRateUp: return "会心率";
            case AccessoryEffectType.CriticalDamageUp: return "会心の倍率";
            case AccessoryEffectType.GoldUp: return "ゴールド";
            case AccessoryEffectType.CooldownDown: return "スキルのCT";
            case AccessoryEffectType.MPCostDown: return "スキルのMP";
            case AccessoryEffectType.WeaponSlowChance: return "遅くする確率";
            case AccessoryEffectType.WeaponDefDownChance: return "防御を下げる確率";
            case AccessoryEffectType.DamageNullifyChance: return "ダメージを無くす確率";
            case AccessoryEffectType.LifestealRate: return "吸血";
            case AccessoryEffectType.HPRegenPerWave: return "Wave開始の回復";
            case AccessoryEffectType.ExplosionOnHit: return "当たると爆発";
            case AccessoryEffectType.FlameTrail: return "弾の通った所に炎";
            case AccessoryEffectType.RangedAttackSpeedUp: return "遠距離の攻撃の速さ";
            case AccessoryEffectType.HealBoost: return "受ける回復";
            default: return type.ToString();
        }
    }

    static string EffectValue(AccessoryEffectType type, float v)
    {
        switch (type)
        {
            case AccessoryEffectType.AttackUp:
            case AccessoryEffectType.DefenseUp:
            case AccessoryEffectType.HPUp:
            case AccessoryEffectType.MaxMPUp:
            case AccessoryEffectType.HPRegenPerWave:
                return $"+{v:0}";
            case AccessoryEffectType.MPRecoveryUp: return $"+{v:0.#}/秒";
            case AccessoryEffectType.CriticalDamageUp: return $"+{v:0.#}倍";
            case AccessoryEffectType.CooldownDown:
            case AccessoryEffectType.MPCostDown:
                return $"-{v * 100f:0}%";
            case AccessoryEffectType.FlameTrail: return "";
            case AccessoryEffectType.AttackSpeedUp:
            case AccessoryEffectType.CriticalRateUp:
            case AccessoryEffectType.GoldUp:
            case AccessoryEffectType.LifestealRate:
            case AccessoryEffectType.RangedAttackSpeedUp:
            case AccessoryEffectType.HealBoost:
                return $"+{v * 100f:0}%";
            default: return $"{v * 100f:0}%";
        }
    }

    // ━━━ ボタン ━━━
    void OnUpgradeButton()
    {
        if (currentItem == null) return;
        UpgradePanelUI.OpenOnBench(currentItem);   // 強化タブの作業台に、このアクセサリを置いた状態で移る
    }

    void OnBackButton()
    {
        gameObject.SetActive(false);
        if (parentUI != null) parentUI.ShowListPanel();
    }
}
