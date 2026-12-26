using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections.Generic;

// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
// ★ UI の絵の入口（2026-11-26 作り直し。docs/UI_REBUILD.md §2）
//
//   絵のファイル（Assets/Resources/UI/…）はもう読まない（2026-11-29 から、刻印の玉・紋・状態の印・波の旗だけは前の絵を読む）。古い呼び方（"Icons/icon_gold" など）は
//   そのまま使えて、コードで描いた絵（PixIcons）が返る。対応する絵が無い名前は null
//   （呼ぶ側は「絵が無い時」の作りで動く。紙・木の枠・判子などはここで無くなった）。
//
//   新しく書く所は PixIcons.Get("coin") や Pix の板を直接使う。
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
public static class UIArt
{
    // 古い名前 → コードで描いた絵の名前
    static readonly Dictionary<string, string> icons = new Dictionary<string, string>
    {
        { "Icons/icon_gold", "coin" }, { "Icons/icon_shard", "shard" }, { "Icons/icon_deathcoin", "medal" },
        { "Icons/icon_lock", "lock" }, { "Icons/icon_star_on", "star" }, { "Icons/icon_star_off", "star_off" },
        { "Icons/icon_settings", "gear" },
        { "Icons/nav_strengthen", "hammer" }, { "Icons/nav_shop", "bag" }, { "Icons/nav_codex", "book" },
        { "Icons/nav_hunt", "flag" }, { "Icons/nav_achievement", "trophy" },
        { "Kit/close", "close" }, { "Kit/arrow_left", "left" }, { "Kit/arrow_right", "right" }, { "Kit/chevron_down", "down" },
        { "Types/stat_damage", "dmg" }, { "Types/stat_power", "power" }, { "Types/stat_interval", "clock" },
        { "Types/stat_area", "area" }, { "Types/stat_critical", "crit" }, { "Types/stat_duration", "hourglass" },
        { "Types/stat_heal", "heal" }, { "Types/stat_pierce", "pierce" }, { "Types/stat_defense", "shield" },
        { "Types/cost_cooldown", "clock" }, { "Types/cost_hp", "heart" }, { "Types/cost_mp", "mana" },
        { "Types/type_attack", "sword" }, { "Types/type_auto", "auto" }, { "Types/type_blood", "blood" },
        { "Types/type_defense", "shield" }, { "Types/type_magic", "magic" }, { "Types/type_manual", "hand" },
        { "Types/type_melee", "fist" }, { "Types/type_physical", "hammer" }, { "Types/type_ranged", "arrow" },
        { "Tutorial/hand_up", "hand" }, { "Tutorial/hand_press", "hand" },   // ★ 2026-12-26 抜けていて、案内の指が見えなくなっていた
        { "Loot/type_weapon", "sword" }, { "Loot/type_skill", "magic" }, { "Loot/type_accessory", "ring" },
    };

    static Dictionary<string, UniqueEffectType> gemNames;     // "gem_chain" → 刻印
    static Dictionary<string, SkillEngraveType> sealNames;    // "thrift" → 紋
    static Sprite blank;

    public static Sprite Get(string path)
    {
        if (string.IsNullOrEmpty(path)) return null;
        if (icons.TryGetValue(path, out string name)) return PixIcons.Get(name);
        // ★ 2026-11-29 刻印の玉・紋・状態の印・波の旗は前の絵の方が分かりやすい（開発者）。前の絵があればそれを使う
        if (path.StartsWith("Gems/") || path.StartsWith("Seals/") || path.StartsWith("Status/") || path == "HUD/wave_banner")
        {
            Sprite kept = Kept(path);
            if (kept != null) return kept;
        }
        if (path.StartsWith("Gems/")) return Gem(path.Substring(5));
        if (path.StartsWith("Seals/seal_")) return Seal(path.Substring(11));
        if (path.StartsWith("Target/")) return PixIcons.Get("target");
        // 背景：コードで描いた星空（画面ごとに色が違う）
        switch (path)
        {
            case "Backgrounds/home": return Pix.Backdrop(Pix.Sky.Home);
            case "Backgrounds/shop": return Pix.Backdrop(Pix.Sky.Shop);
            case "Backgrounds/forge": return Pix.Backdrop(Pix.Sky.Forge);
            case "Backgrounds/encyclopedia": return Pix.Backdrop(Pix.Sky.Codex);
            case "Backgrounds/achievement": return Pix.Backdrop(Pix.Sky.Codex);
            case "Backgrounds/deathshop": return Pix.Backdrop(Pix.Sky.Death);
            case "Title/background": return Pix.Backdrop(Pix.Sky.Title);
        }
        return null;
    }

    // 残してある前の絵（Assets/Resources/UI/…）。無ければ null
    static readonly Dictionary<string, Sprite> kept = new Dictionary<string, Sprite>();
    static Sprite Kept(string path)
    {
        if (kept.TryGetValue(path, out Sprite s)) return s;
        s = Resources.Load<Sprite>("UI/" + path);
        kept[path] = s;
        return s;
    }

    // 刻印の玉（前の絵。無ければコードの絵）
    public static Sprite GemOf(UniqueEffectType t)
    {
        string n = ItemCardView.GemFor(t);
        Sprite s = n.Length > 0 ? Kept("Gems/" + n) : null;
        return s != null ? s : PixIcons.Gem(t);
    }
    public static Sprite GemEmpty { get { Sprite s = Kept("Gems/gem_empty"); return s != null ? s : PixIcons.GemEmpty; } }
    public static Sprite GemLocked { get { Sprite s = Kept("Gems/gem_locked"); return s != null ? s : PixIcons.GemLocked; } }

    static Sprite Gem(string name)
    {
        if (name == "gem_empty") return PixIcons.GemEmpty;
        if (name == "gem_locked") return PixIcons.GemLocked;
        if (gemNames == null)
        {
            gemNames = new Dictionary<string, UniqueEffectType>();
            foreach (UniqueEffectType t in System.Enum.GetValues(typeof(UniqueEffectType)))
            {
                string n = ItemCardView.GemFor(t);
                if (n.Length > 0 && !gemNames.ContainsKey(n)) gemNames[n] = t;
            }
        }
        return gemNames.TryGetValue(name, out UniqueEffectType type) ? PixIcons.Gem(type) : null;
    }

    static Sprite Seal(string name)
    {
        if (sealNames == null)
        {
            sealNames = new Dictionary<string, SkillEngraveType>();
            foreach (SkillEngraveType t in System.Enum.GetValues(typeof(SkillEngraveType)))
                if (t != SkillEngraveType.None) sealNames[t.ToString().ToLowerInvariant()] = t;
        }
        return sealNames.TryGetValue(name, out SkillEngraveType type) ? PixIcons.Seal(type) : null;
    }

    // 何も描かない絵（絵が無い所の Image に入れておく。sprite が null だと白い四角になるため）
    public static Sprite Blank
    {
        get
        {
            if (blank != null) return blank;
            Texture2D tex = new Texture2D(4, 4, TextureFormat.RGBA32, false);
            tex.hideFlags = HideFlags.HideAndDontSave;
            tex.SetPixels32(new Color32[16]);
            tex.Apply();
            blank = Sprite.Create(tex, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f), 100f);
            blank.name = "pix_blank";
            blank.hideFlags = HideFlags.HideAndDontSave;
            return blank;
        }
    }

    // 通貨の名前 → 印（金貨・結晶・メダル）
    public static Sprite CurrencyIcon(string label)
    {
        if (string.IsNullOrEmpty(label)) return null;
        if (label.Contains("ゴールド")) return PixIcons.Get("coin");
        if (label.Contains("かけら")) return PixIcons.Get("shard");
        if (label.Contains("死神") || label.Contains("亡者")) return PixIcons.Get("medal");
        return null;
    }

    // 属性などの小札：絵は無い（色の板に文字で出す）
    public static Sprite BadgeFor(Color c) => null;

    // タブ：選んでいる＝金の縁の板に明るい字、選んでいない＝暗い縁の板にくすんだ字
    public static void Tab(Selectable button, bool selected)
    {
        if (button == null) return;
        Image img = button.targetGraphic as Image;
        if (img != null)
        {
            Pix.Apply(img, selected ? Pix.Shape.Raised : Pix.Shape.Frame, selected ? UITheme.Gold : UITheme.Panel);
            Pix.Fit(img);
        }
        ColorBlock c = button.colors;
        c.normalColor = c.selectedColor = c.highlightedColor = Color.white;
        c.pressedColor = new Color(0.8f, 0.8f, 0.8f);
        c.disabledColor = Color.white;   // 選んでいるタブを押せなくしている画面でも、色はそのまま
        button.colors = c;
        TextMeshProUGUI label = button.GetComponentInChildren<TextMeshProUGUI>(true);
        if (label != null) label.color = selected ? UITheme.LightText : UITheme.SubText;
    }

    // 面に絵を貼る：絵はもう無いので何もしない（false。呼ぶ側の「絵が無い時」の作りが動く）
    public static bool Skin(Image img, string path, float ppuMul = 1f)
    {
        Sprite s = img != null ? Get(path) : null;
        if (s == null) return false;
        img.sprite = s;
        img.type = Image.Type.Simple;
        img.preserveAspect = true;
        img.color = Color.white;
        return true;
    }

    // 武器・スキル・アクセサリの印（タブなど）
    public static Sprite KindIcon(int kind) =>
        PixIcons.Get(kind == 0 ? "sword" : kind == 1 ? "magic" : "ring");

    // 絵1枚を子として置く（アイコンなど）。絵が無い時は何も描かない
    public static Image Icon(Transform parent, Sprite sprite, string name = "Icon")
    {
        RectTransform rt = UITheme.NewRect(name, parent);
        Image img = rt.gameObject.AddComponent<Image>();
        img.sprite = sprite != null ? sprite : Blank;
        img.preserveAspect = true;
        img.raycastTarget = false;
        return img;
    }
}
