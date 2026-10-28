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
    }

    // 絞り込みの選び方。押すたびに順番に切り替わる
    enum FilterMode
    {
        All,        // 全部
        Equipped,   // 装備中だけ
        UR, SSR, SR, R, C,
    }

    const float BarHeight = 72f;

    SortMode sortMode = SortMode.Acquired;
    FilterMode filterMode = FilterMode.All;
    System.Action onChanged;

    Button[] sortButtons = new Button[3];
    Button filterButton;
    TextMeshProUGUI filterLabel;
    int lastCount;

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

    void Build(RectTransform bar)
    {
        TextMeshProUGUI label = UITheme.NewText(bar, "並べ替え", 20f,
            UITheme.SubText, TextAlignmentOptions.Left, "Label");
        UITheme.PlaceTopLeft(label.rectTransform, 12f, 24f, 100f, 28f);

        string[] names = { "入手順", "レア度", "レベル" };
        SortMode[] modes = { SortMode.Acquired, SortMode.Rarity, SortMode.Level };

        for (int i = 0; i < names.Length; i++)
        {
            SortMode mode = modes[i];
            Button button = NewButton(bar, names[i], 22f);
            UITheme.PlaceTopLeft((RectTransform)button.transform,
                116f + i * 134f, 10f, 128f, 52f);
            button.onClick.AddListener(() => SetSort(mode));
            sortButtons[i] = button;
        }

        filterButton = NewButton(bar, "", 22f);
        UITheme.PlaceTopRight((RectTransform)filterButton.transform,
            12f, 10f, 260f, 52f);
        filterLabel = filterButton.GetComponentInChildren<TextMeshProUGUI>(true);
        filterButton.onClick.AddListener(NextFilter);

        RefreshButtons();
    }

    Button NewButton(Transform parent, string text, float fontSize)
    {
        Image bg = UITheme.NewPanel(parent, UITheme.PanelRaised, "Button", true);
        TextMeshProUGUI label = UITheme.NewText(bg.rectTransform, text, fontSize,
            UITheme.Text, TextAlignmentOptions.Center, "Label");
        label.textWrappingMode = TextWrappingModes.NoWrap;
        UITheme.Stretch(label.rectTransform, 4f, 0f, 4f, 0f);

        Button button = bg.gameObject.AddComponent<Button>();
        button.targetGraphic = bg;
        return button;
    }

    void SetSort(SortMode mode)
    {
        sortMode = mode;
        RefreshButtons();
        if (onChanged != null) onChanged();
    }

    void NextFilter()
    {
        filterMode = (FilterMode)(((int)filterMode + 1) % 7);
        RefreshButtons();
        if (onChanged != null) onChanged();
    }

    void RefreshButtons()
    {
        SortMode[] modes = { SortMode.Acquired, SortMode.Rarity, SortMode.Level };

        for (int i = 0; i < sortButtons.Length; i++)
        {
            if (sortButtons[i] == null) continue;

            bool selected = modes[i] == sortMode;
            UIArt.Tab(sortButtons[i], selected);   // ★ 栞の形のタブ（2026-10-22）
        }

        if (filterLabel != null)
            filterLabel.text = $"表示：{FilterName(filterMode)}　{lastCount}件";

        if (filterButton != null)
        {
            Image bg = filterButton.targetGraphic as Image;
            if (bg != null)
                bg.color = filterMode == FilterMode.All
                    ? UITheme.PanelRaised : UITheme.Accent;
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

        int wantRarity = FilterRarity(filterMode);

        foreach (T item in source)
        {
            if (item == null) continue;
            if (filterMode == FilterMode.Equipped && !isEquipped(item)) continue;
            if (wantRarity >= 0 && getRarity(item) != wantRarity) continue;
            result.Add(item);
        }

        // 入手順はそのまま。それ以外は高い方を上にする
        if (sortMode == SortMode.Rarity)
            result.Sort((a, b) =>
            {
                int diff = getRarity(b).CompareTo(getRarity(a));
                return diff != 0 ? diff : getLevel(b).CompareTo(getLevel(a));
            });
        else if (sortMode == SortMode.Level)
            result.Sort((a, b) =>
            {
                int diff = getLevel(b).CompareTo(getLevel(a));
                return diff != 0 ? diff : getRarity(b).CompareTo(getRarity(a));
            });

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
