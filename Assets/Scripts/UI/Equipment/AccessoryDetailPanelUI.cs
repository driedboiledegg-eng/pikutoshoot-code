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
    static readonly string[] RarityLabels = { "C", "R", "SR", "SSR", "UR" };

    AccessoryInventoryItem currentItem;
    UpgradePanelUI parentUI;

    bool built;
    RectTransform content;
    ScrollRect scroll;
    DetailShell shell;   // 枠・見出し（＜ 名前 鍵 ★）・下の帯（材料・強化・装備する）

    public void OpenDetail(AccessoryInventoryItem item, UpgradePanelUI parent)
    {
        currentItem = item;
        parentUI = parent;
        gameObject.SetActive(true);
        Build();
        RefreshUI();
        shell.PlayOpen();
    }

    // ━━━ 組み立て（スキルの詳細と同じ形） ━━━
    void Build()
    {
        if (built) return;
        built = true;
        // ★ 2026-11-27 枠・見出し・下の帯は 3 つの紙で同じ物（DetailShell）
        shell = DetailShell.Build(gameObject, OnBackButton, OnUpgradeButton);
        content = shell.content;
        scroll = shell.scroll;
    }

    // ━━━ 中身 ━━━
    void RefreshUI()
    {
        if (currentItem == null || currentItem.accessoryData == null) return;
        AccessoryData data = currentItem.accessoryData;
        int lv = Mathf.Clamp(currentItem.level, 1, MaxLevel);
        bool isMax = lv >= MaxLevel;

        for (int i = content.childCount - 1; i >= 0; i--) { GameObject c = content.GetChild(i).gameObject; c.SetActive(false); Destroy(c); }

        shell.SetHead(data.accessoryName, currentItem.isFavorite, currentItem.isLocked,
            () => { if (InventoryManager.Instance != null) InventoryManager.Instance.ToggleAccessoryFavorite(currentItem.uniqueId); RefreshUI(); },
            () => { if (InventoryManager.Instance != null) InventoryManager.Instance.ToggleAccessoryLock(currentItem.uniqueId); RefreshUI(); });
        BuildHeader(data, lv);
        BuildBonuses(data, lv, isMax);
        BuildTotals(data, lv, isMax);
        BuildEffects(data, lv);
        shell.SetUpgrade(Synthesis.ForAccessory(currentItem));

        Canvas.ForceUpdateCanvases();
        scroll.verticalNormalizedPosition = 1f;
    }

    // ★ 2026-11-01 武器の詳細と同じ形に（大きな絵の窓）。DetailHero
    void BuildHeader(AccessoryData data, int lv)
    {
        int r = Mathf.Clamp(data.rarity, 0, RarityLabels.Length - 1);
        DetailHero.Build(content, data.iconSprite, RarityLabels[r], RarityColor(r), lv, MaxLevel, null,
            data.description, currentItem.isEquipped);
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

        Section(isMax ? "ステータス" : "次の突破で");
        RectTransform grid = DetailKit.TileGrid(content, Mathf.Min(tiles.Count, 3), 150f);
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
            if (!isMax && (!has || !Mathf.Approximately(a, b))) text += $"<color=#5FD27A>　→ {EffectValue(type, b)}</color>";

            RectTransform row = UITheme.NewRect("Row", box.rectTransform);
            DetailKit.Height(row, 44f);
            TextMeshProUGUI l = DetailKit.Text(row, EffectName(type), 26f, DetailKit.Sub, TextAlignmentOptions.MidlineLeft, false, "Label");
            l.rectTransform.anchorMin = new Vector2(0f, 0f); l.rectTransform.anchorMax = new Vector2(0.45f, 1f);
            l.rectTransform.offsetMin = l.rectTransform.offsetMax = Vector2.zero;
            TextMeshProUGUI val = DetailKit.Text(row, text, 28f, DetailKit.Ink, TextAlignmentOptions.MidlineRight, true, "Value");
            val.enableAutoSizing = true; val.fontSizeMin = 18f; val.fontSizeMax = UITheme.Readable(28f);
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
            Color bg = !have ? (isNext ? new Color(0.2f, 0.6f, 0.28f) : UITheme.Disabled) : UITheme.PanelSunken;
            string label = $"{LevelCaps.BreakLabel(at)}　{EffectName(e.effectType)}　{EffectValue(e.effectType, e.effectValue)}".TrimEnd() + (have ? "" : isNext ? "　（次の突破で付く）" : "");
            DetailKit.WideTag(flow, label, bg, Color.white, content.rect.width > 1f ? content.rect.width : 940f);   // ★ 2026-11-01 長い文は折り返す
        }
    }

    void Section(string title)
    {
        DetailKit.Section(content, title);
    }

    // ━━━ 文字 ━━━
    // レア度の色（どの画面も同じ 1 つの表から。2026-11-27）
    static Color RarityColor(int r) => HomeKit.RarityColor(r);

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
