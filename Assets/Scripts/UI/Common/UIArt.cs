using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections.Generic;

// ★ 生成AIで作ったUIの部品（2026-10-22、Assets/Resources/UI/{Icons,Paper,HUD,Title}）をまとめて読む
public static class UIArt
{
    static readonly Dictionary<string, Sprite> cache = new Dictionary<string, Sprite>();

    public static Sprite Get(string path)
    {
        if (cache.TryGetValue(path, out Sprite s) && s != null) return s;
        s = Resources.Load<Sprite>("UI/" + path);
        cache[path] = s;
        return s;
    }

    // 通貨の名前 → 印（金貨・結晶・髑髏のコイン）
    public static Sprite CurrencyIcon(string label)
    {
        if (string.IsNullOrEmpty(label)) return null;
        if (label.Contains("ゴールド")) return Get("Icons/icon_gold");
        if (label.Contains("かけら")) return Get("Icons/icon_shard");
        if (label.Contains("死神") || label.Contains("亡者")) return Get("Icons/icon_deathcoin");
        return null;
    }

    // 属性などの小札：色から近い札を選ぶ（物理＝灰緑、攻・近接＝赤橙、遠距離・防＝青、魔法＝紫、血＝紅）
    public static Sprite BadgeFor(Color c)
    {
        Color.RGBToHSV(c, out float h, out float s, out float v);
        string n;
        if (s < 0.3f) n = "badge_physical";
        else if (h > 0.55f && h < 0.72f) n = "badge_ranged";
        else if (h >= 0.72f && h < 0.9f) n = "badge_magic";
        else if ((h >= 0.9f || h < 0.03f) && v < 0.85f) n = "badge_blood";
        else n = "badge_attack";
        return Get("Paper/" + n);
    }

    // タブ（栞の形）：選んでいる＝明るい紙に赤い革、選んでいない＝くすんだ紙
    public static void Tab(Selectable button, bool selected)
    {
        if (button == null) return;
        Image img = button.targetGraphic as Image;
        Sprite s = Get(selected ? "Paper/tab_on" : "Paper/tab_off");
        if (img != null && s != null)
        {
            img.sprite = s;
            img.type = Image.Type.Sliced;
            img.pixelsPerUnitMultiplier = 0.35f;   // 札の縁をドットが見える大きさに
            img.color = Color.white;
        }
        ColorBlock c = button.colors;
        c.normalColor = c.selectedColor = Color.white;
        c.highlightedColor = new Color(1f, 0.97f, 0.9f);
        c.pressedColor = new Color(0.85f, 0.8f, 0.72f);
        c.disabledColor = Color.white;   // 選んでいるタブを押せなくしている画面でも、色はそのまま
        button.colors = c;
        TextMeshProUGUI label = button.GetComponentInChildren<TextMeshProUGUI>(true);
        if (label != null) label.color = selected ? UITheme.DarkText : UITheme.SubText;
    }

    // 面に絵を貼る（9スライス）。絵が無ければ何もしない（false）
    public static bool Skin(Image img, string path, float ppuMul = 1f)
    {
        Sprite s = img != null ? Get(path) : null;
        if (s == null) return false;
        img.sprite = s;
        img.type = Image.Type.Sliced;
        img.pixelsPerUnitMultiplier = ppuMul;
        img.color = Color.white;
        return true;
    }

    // 武器・スキル・アクセサリの印（タブなど。今ある絵の流用）
    public static Sprite KindIcon(int kind) =>
        Get(kind == 0 ? "Types/type_attack" : kind == 1 ? "Types/type_magic" : "Gems/gem_sync");

    // 絵1枚を子として置く（アイコンなど）
    public static Image Icon(Transform parent, Sprite sprite, string name = "Icon")
    {
        RectTransform rt = UITheme.NewRect(name, parent);
        Image img = rt.gameObject.AddComponent<Image>();
        img.sprite = sprite;
        img.preserveAspect = true;
        img.raycastTarget = false;
        return img;
    }
}
