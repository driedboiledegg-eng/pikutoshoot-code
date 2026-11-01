using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections.Generic;

// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
// ★ 一覧の上に出す「並べ替え」「絞り込み」の帯
//
// 持ち物が増えると、入手した順にただ並ぶだけでは目当ての物を
// 探せない。レア度順・レベル順に変えたり、URだけ・装備中だけに
// 絞れるようにする。
//
// 並び順はリストの種類（武器・スキル・アクセサリ）ごとに
// 覚えておきたいわけではないので、画面ごとに1つ持たせる。
//
// スクロール領域の上に自分で場所を作り、
// スクロール側の上端をその分だけ下げる。
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
public class ItemSortBar : MonoBehaviour
{
    public enum SortMode
    {
        Acquired, // 入手順
        Rarity,   // レア度順（高い順）
        Level,    // レベル順（高い順）
        Kind,     // ★ 2026-10-29 種類順（武器：近接・遠距離・守り・属性、スキル：攻撃・回復・補助、アクセサリ：効き目の系統。同じ物はまとめる）
    }

    // 絞り込みの選び方。押すたびに順番に切り替わる
    enum FilterMode
    {
        All,        // 全部
        Equipped,   // 装備中だけ
        UR, SSR, SR, R, C,
    }

    // ★ 2026-10-29：2段にした（上：並べ替え＋逆順、下：レア度などの絞り込み＋種類の絞り込み）
    const float BarHeight = 128f;
    const string PrefSort = "itemsort_mode", PrefReverse = "itemsort_reverse";

    SortMode sortMode = SortMode.Acquired;
    bool reverse;   // ★ 2026-10-29 逆の順にする
    FilterMode filterMode = FilterMode.All;
    System.Action onChanged;

    Button[] sortButtons = new Button[4];
    Button filterButton, reverseButton, kindButton;
    TextMeshProUGUI filterLabel, kindLabel;
    int lastCount;
    System.Type lastType;   // 今並べている物の型（種類の絞り込みの選び方が変わる）
    readonly Dictionary<System.Type, int> kindFilter = new Dictionary<System.Type, int>();

    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    // 一覧の上に帯を作る
    //
    // listContent … カードを並べている場所（Scroll ViewのContent）
    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    public static ItemSortBar Attach(Transform listContent, System.Action onChanged)
    {
        if (listContent == null) return null;

        ScrollRect scroll = listContent.GetComponentInParent<ScrollRect>();
        if (scroll == null) return null;

        RectTransform scrollRect = (RectTransform)scroll.transform;
        Transform parent = scrollRect.parent;
        if (parent == null) return null;

        // すでに作ってあるなら作り直さない
        Transform existing = parent.Find("ItemSortBar");
        if (existing != null)
        {
            ItemSortBar found = existing.GetComponent<ItemSortBar>();
            if (found != null)
            {
                found.onChanged = onChanged;
                return found;
            }
        }

        Image bg = UITheme.NewPanel(parent, UITheme.Panel, "ItemSortBar");
        RectTransform bar = bg.rectTransform;

        // スクロール領域の上端に合わせて置く
        bar.anchorMin = new Vector2(scrollRect.anchorMin.x, scrollRect.anchorMax.y);
        bar.anchorMax = new Vector2(scrollRect.anchorMax.x, scrollRect.anchorMax.y);
        bar.pivot = new Vector2(0.5f, 1f);
        bar.offsetMin = new Vector2(scrollRect.offsetMin.x, 0f);
        bar.offsetMax = new Vector2(scrollRect.offsetMax.x, 0f);
        bar.anchoredPosition = new Vector2(
            bar.anchoredPosition.x, scrollRect.offsetMax.y);
        bar.sizeDelta = new Vector2(bar.sizeDelta.x, BarHeight);

        // 帯の分だけスクロール領域を下げる
        scrollRect.offsetMax = new Vector2(
            scrollRect.offsetMax.x, scrollRect.offsetMax.y - BarHeight - 8f);

        ItemSortBar sortBar = bg.gameObject.AddComponent<ItemSortBar>();
        sortBar.onChanged = onChanged;
        sortBar.Build(bar);
        return sortBar;
    }

    // ★ 2026-11-01 見やすく作り直し（以前は栞の形の小さな札が左に寄っていて、文字が読めなかった）
    //   上の段：「並び」＋ 入手順・レア度・レベル・種類（つながった切り替え）＋ 向き（高い順・低い順など）
    //   下の段：表示（全部・装備中・レア度）と種類の絞り込み。帯の幅いっぱいに割り付ける
    void Build(RectTransform bar)
    {
        // 前に選んだ並べ方を覚えておく
        sortMode = (SortMode)Mathf.Clamp(PlayerPrefs.GetInt(PrefSort, 0), 0, 3);
        reverse = PlayerPrefs.GetInt(PrefReverse, 0) == 1;

        string[] names = { "入手順", "レア度", "レベル", "種類" };
        SortMode[] modes = { SortMode.Acquired, SortMode.Rarity, SortMode.Level, SortMode.Kind };

        TextMeshProUGUI head = UITheme.NewText(bar, "並び", 24f, UITheme.SubText, TextAlignmentOptions.Center, "SortLabel");
        Span((RectTransform)head.transform, 0f, 0.1f, 8f, 52f);

        const float x0 = 0.1f, x1 = 0.84f;
        for (int i = 0; i < names.Length; i++)
        {
            SortMode mode = modes[i];
            Button button = NewButton(bar, names[i], 24f);
            float a = Mathf.Lerp(x0, x1, i / (float)names.Length), b = Mathf.Lerp(x0, x1, (i + 1) / (float)names.Length);
            Span((RectTransform)button.transform, a, b, 8f, 52f, 2f);
            button.onClick.AddListener(() => SetSort(mode));
            sortButtons[i] = button;
        }

        reverseButton = NewButton(bar, "高い順", 22f);
        Span((RectTransform)reverseButton.transform, x1, 1f, 8f, 52f, 6f);
        reverseButton.onClick.AddListener(() =>
        {
            reverse = !reverse;
            PlayerPrefs.SetInt(PrefReverse, reverse ? 1 : 0);
            RefreshButtons();
            if (onChanged != null) onChanged();
        });

        filterButton = NewButton(bar, "", 22f);
        Span((RectTransform)filterButton.transform, 0f, 0.5f, 68f, 52f, 6f);
        filterLabel = filterButton.GetComponentInChildren<TextMeshProUGUI>(true);
        filterButton.onClick.AddListener(NextFilter);

        kindButton = NewButton(bar, "", 22f);
        Span((RectTransform)kindButton.transform, 0.5f, 1f, 68f, 52f, 6f);
        kindLabel = kindButton.GetComponentInChildren<TextMeshProUGUI>(true);
        kindButton.onClick.AddListener(NextKind);

        RefreshButtons();
    }

    // 帯の幅の割合（a〜b）で横に置く。pad は左右の隙間、12 は帯の両端の余白
    static void Span(RectTransform rt, float a, float b, float top, float height, float pad = 0f)
    {
        rt.anchorMin = new Vector2(a, 1f);
        rt.anchorMax = new Vector2(b, 1f);
        rt.pivot = new Vector2(0.5f, 1f);
        rt.offsetMin = new Vector2((a <= 0f ? 12f : 0f) + pad, -top - height);
        rt.offsetMax = new Vector2(-(b >= 1f ? 12f : 0f) - pad, -top);
    }

    Button NewButton(Transform parent, string text, float fontSize)
    {
        Image bg = UITheme.NewPanel(parent, UITheme.PanelRaised, "Button", true);
        bg.sprite = GeneratedSprites.RoundedRect;
        bg.type = Image.Type.Sliced;
        bg.gameObject.AddComponent<PaperSkinned>();   // 紙の塗り直しで形を変えられないように
        TextMeshProUGUI label = UITheme.NewText(bg.rectTransform, text, fontSize,
            UITheme.Text, TextAlignmentOptions.Center, "Label");
        label.textWrappingMode = TextWrappingModes.NoWrap;
        label.enableAutoSizing = true; label.fontSizeMin = 16f; label.fontSizeMax = fontSize;
        UITheme.Stretch(label.rectTransform, 6f, 0f, 6f, 0f);

        Button button = bg.gameObject.AddComponent<Button>();
        button.targetGraphic = bg;
        return button;
    }

    // 選んでいる札：濃い茶に白い文字。選んでいない札：紙の色に墨の文字
    static void Style(Button b, bool on, Color onColor)
    {
        if (b == null) return;
        Image img = b.targetGraphic as Image;
        if (img != null) img.color = on ? onColor : UITheme.PanelRaised;
        ColorBlock c = b.colors;
        c.normalColor = c.selectedColor = Color.white;
        c.highlightedColor = new Color(1f, 0.97f, 0.9f);
        c.pressedColor = new Color(0.85f, 0.8f, 0.72f);
        c.disabledColor = Color.white;
        b.colors = c;
        TextMeshProUGUI t = b.GetComponentInChildren<TextMeshProUGUI>(true);
        if (t != null) { t.color = on ? UITheme.LightText : UITheme.Text; t.fontStyle = on ? FontStyles.Bold : FontStyles.Normal; }
    }

    void SetSort(SortMode mode)
    {
        sortMode = mode;
        PlayerPrefs.SetInt(PrefSort, (int)mode);
        RefreshButtons();
        if (onChanged != null) onChanged();
    }

    void NextFilter()
    {
        filterMode = (FilterMode)(((int)filterMode + 1) % 7);
        RefreshButtons();
        if (onChanged != null) onChanged();
    }

    void NextKind()
    {
        if (lastType == null) return;
        string[] options = KindOptions(lastType);
        int now = kindFilter.TryGetValue(lastType, out int k) ? k : 0;
        kindFilter[lastType] = (now + 1) % options.Length;
        RefreshButtons();
        if (onChanged != null) onChanged();
    }

    void RefreshButtons()
    {
        SortMode[] modes = { SortMode.Acquired, SortMode.Rarity, SortMode.Level, SortMode.Kind };

        for (int i = 0; i < sortButtons.Length; i++)
            Style(sortButtons[i], modes[i] == sortMode, UITheme.Line);

        // 逆順：今の向きを文字で見せる（入手順は「新しい順／古い順」、ほかは「高い順／低い順」）
        if (reverseButton != null)
        {
            TextMeshProUGUI rl = reverseButton.GetComponentInChildren<TextMeshProUGUI>(true);
            if (rl != null)
                rl.text = sortMode == SortMode.Acquired ? (reverse ? "新しい順" : "古い順")
                        : sortMode == SortMode.Kind ? (reverse ? "逆順" : "通常")
                        : (reverse ? "低い順" : "高い順");
            Style(reverseButton, reverse, UITheme.Line);
        }

        if (filterLabel != null)
            filterLabel.text = $"表示：{FilterName(filterMode)}　<size=80%>{lastCount}件</size>";
        Style(filterButton, filterMode != FilterMode.All, UITheme.Accent);

        int kind = lastType != null && kindFilter.TryGetValue(lastType, out int kk) ? kk : 0;
        string[] opts = lastType != null ? KindOptions(lastType) : new[] { "全部" };
        if (kindLabel != null) kindLabel.text = $"種類：{opts[Mathf.Clamp(kind, 0, opts.Length - 1)]}";
        if (kindButton != null)
        {
            kindButton.gameObject.SetActive(opts.Length > 1);
            Style(kindButton, kind != 0, UITheme.Accent);
        }
    }

    // ━━━ 種類（2026-10-29）━━━
    static string[] KindOptions(System.Type t)
    {
        if (t == typeof(InventoryItem)) return new[] { "全部", "近接", "遠距離", "攻撃", "守り", "物理", "魔法" };
        if (t == typeof(SkillInventoryItem)) return new[] { "全部", "攻撃", "回復", "補助", "選んで使う", "自動", "常時" };
        if (t == typeof(AccessoryInventoryItem)) return new[] { "全部", "攻撃", "守り", "スキル", "その他" };
        return new[] { "全部" };
    }

    // 種類の印（絞り込みで使う）と、種類順の並びの番号
    static void KindOf(object item, List<string> tags, out int order, out string name)
    {
        order = 0; name = "";
        if (item is InventoryItem w && w.weaponData != null)
        {
            WeaponData d = w.weaponData;
            bool melee = d.moveType == WeaponMoveType.Melee;
            bool guard = d.weaponType == WeaponType.Defense;
            bool magic = d.element == WeaponElement.Magic;
            tags.Add(melee ? "近接" : "遠距離"); tags.Add(guard ? "守り" : "攻撃"); tags.Add(magic ? "魔法" : "物理");
            order = (melee ? 0 : 1) * 4 + (guard ? 2 : 0) + (magic ? 1 : 0);
            name = d.weaponName;
        }
        else if (item is SkillInventoryItem sk && sk.skillData != null)
        {
            SkillData d = sk.skillData;
            SkillBase sb = d.skillPrefab != null ? d.skillPrefab.GetComponent<SkillBase>() : null;
            SkillLevelData lv = d.GetLevelData(1);
            BlessingSkill bless = sb as BlessingSkill;
            bool heal = (lv != null && lv.baseHeal > 0f) || (bless != null && (bless.instantHealRatio > 0f || bless.regen > 0f || bless.mpRestoreRatio > 0f))
                        || sb is LifeSeedSkill;
            bool attack = !heal && lv != null && (lv.baseDamage > 0f || lv.attackReferenceRate > 0f);
            string cat = heal ? "回復" : attack ? "攻撃" : "補助";
            string use = sb != null && sb.IsPassive ? "常時" : sb != null && sb.IsAuto ? "自動" : "選んで使う";
            tags.Add(cat); tags.Add(use);
            order = (attack ? 0 : heal ? 1 : 2) * 3 + (use == "選んで使う" ? 0 : use == "自動" ? 1 : 2);
            name = d.skillName;
        }
        else if (item is AccessoryInventoryItem a && a.accessoryData != null)
        {
            AccessoryLevelData lv = a.accessoryData.GetLevelData(1);
            AccessoryEffectType? first = lv != null && lv.unlockedEffects != null && lv.unlockedEffects.Count > 0 && lv.unlockedEffects[0] != null
                ? lv.unlockedEffects[0].effectType : (AccessoryEffectType?)null;
            string cat = first == null ? "その他" : AccessoryGroup(first.Value);
            tags.Add(cat);
            order = System.Array.IndexOf(new[] { "攻撃", "守り", "スキル", "その他" }, cat) * 100 + (first != null ? (int)first.Value : 0);
            name = a.accessoryData.accessoryName;
        }
    }

    static string AccessoryGroup(AccessoryEffectType t)
    {
        switch (t)
        {
            case AccessoryEffectType.AttackUp: case AccessoryEffectType.AttackSpeedUp: case AccessoryEffectType.RangedAttackSpeedUp:
            case AccessoryEffectType.CriticalRateUp: case AccessoryEffectType.CriticalDamageUp: case AccessoryEffectType.WeaponSlowChance:
            case AccessoryEffectType.WeaponDefDownChance: case AccessoryEffectType.LifestealRate: case AccessoryEffectType.ExplosionOnHit:
            case AccessoryEffectType.FlameTrail:
                return "攻撃";
            case AccessoryEffectType.DefenseUp: case AccessoryEffectType.HPUp: case AccessoryEffectType.DamageNullifyChance:
            case AccessoryEffectType.HPRegenPerWave: case AccessoryEffectType.HealBoost:
                return "守り";
            case AccessoryEffectType.MaxMPUp: case AccessoryEffectType.MPRecoveryUp: case AccessoryEffectType.CooldownDown:
            case AccessoryEffectType.MPCostDown:
                return "スキル";
            default: return "その他";
        }
    }

    static string FilterName(FilterMode mode)
    {
        switch (mode)
        {
            case FilterMode.Equipped: return "装備中";
            case FilterMode.UR:  return "UR";
            case FilterMode.SSR: return "SSR";
            case FilterMode.SR:  return "SR";
            case FilterMode.R:   return "R";
            case FilterMode.C:   return "C";
            default: return "全部";
        }
    }

    // そのレア度だけを見たい時の番号。全部／装備中なら -1
    static int FilterRarity(FilterMode mode)
    {
        switch (mode)
        {
            case FilterMode.UR:  return 4;
            case FilterMode.SSR: return 3;
            case FilterMode.SR:  return 2;
            case FilterMode.R:   return 1;
            case FilterMode.C:   return 0;
            default: return -1;
        }
    }

    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    // 一覧に並べ替えと絞り込みをかける
    //
    // 武器・スキル・アクセサリで型が違うので、
    // 「レア度の取り出し方」などを渡してもらう形にする
    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    public List<T> Apply<T>(
        List<T> source,
        System.Func<T, int> getRarity,
        System.Func<T, int> getLevel,
        System.Func<T, bool> isEquipped,
        System.Func<T, bool> pinFirst = null)   // ★ 上に並べる物（省略すると今装備している物）
    {
        List<T> result = new List<T>();
        if (source == null) return result;

        lastType = typeof(T);
        string[] options = KindOptions(lastType);
        int kindIdx = kindFilter.TryGetValue(lastType, out int ki) ? Mathf.Clamp(ki, 0, options.Length - 1) : 0;
        string wantKind = kindIdx > 0 ? options[kindIdx] : null;

        int wantRarity = FilterRarity(filterMode);
        Dictionary<T, (int order, string name)> kinds = new Dictionary<T, (int, string)>();
        List<string> tags = new List<string>();

        foreach (T item in source)
        {
            if (item == null) continue;
            if (filterMode == FilterMode.Equipped && !isEquipped(item)) continue;
            if (wantRarity >= 0 && getRarity(item) != wantRarity) continue;
            tags.Clear();
            KindOf(item, tags, out int order, out string name);
            if (wantKind != null && !tags.Contains(wantKind)) continue;
            kinds[item] = (order, name);
            result.Add(item);
        }

        // 入手順はそのまま。それ以外は高い方を上にする（同じ値の中は、同じ物どうしをまとめる）
        System.Comparison<T> byName = (a, b) => string.CompareOrdinal(kinds[a].name, kinds[b].name);
        if (sortMode == SortMode.Rarity)
            result.Sort((a, b) =>
            {
                int diff = getRarity(b).CompareTo(getRarity(a));
                if (diff == 0) diff = byName(a, b);
                return diff != 0 ? diff : getLevel(b).CompareTo(getLevel(a));
            });
        else if (sortMode == SortMode.Level)
            result.Sort((a, b) =>
            {
                int diff = getLevel(b).CompareTo(getLevel(a));
                if (diff == 0) diff = getRarity(b).CompareTo(getRarity(a));
                return diff != 0 ? diff : byName(a, b);
            });
        else if (sortMode == SortMode.Kind)
            result.Sort((a, b) =>
            {
                int diff = kinds[a].order.CompareTo(kinds[b].order);
                if (diff == 0) diff = getRarity(b).CompareTo(getRarity(a));
                if (diff == 0) diff = byName(a, b);
                return diff != 0 ? diff : getLevel(b).CompareTo(getLevel(a));
            });
        if (reverse) result.Reverse();   // ★ 2026-10-29 逆順

        // ★ 2026-10-28：装備しているものを一番上に（それぞれの中の順番はそのまま）
        //   装備の画面では「タブを開いた時に装備していた物」を渡す（装備を変えても並びが動かない）
        System.Func<T, bool> pin = pinFirst ?? isEquipped;
        List<T> equipped = result.FindAll(i => pin(i));
        if (equipped.Count > 0 && equipped.Count < result.Count)
        {
            result.RemoveAll(i => pin(i));
            result.InsertRange(0, equipped);
        }

        lastCount = result.Count;
        RefreshButtons();
        return result;
    }
}
