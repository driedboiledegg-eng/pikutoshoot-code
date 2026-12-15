using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
// ★ 結果の画面に出す中身（2026-11-19。ResultManager が作って ResultPanelView に渡す）
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
public class ResultSummary
{
    public bool cleared, firstClear, tutorial;
    public int gold, coins;
    // 初めて手に入れた物（主役。無ければ heroName は空）
    public string heroName, heroKind;
    public int heroCount;   // ★ 2026-12-08 初めて手に入れた物の数（2 つ以上なら札を横に並べ、名前の文は出さない）
    public StageData nextStage;                       // 解放されている次のステージ（無ければ null）
    public System.Action onNext, onEquip, onStrengthen, onSlotLevel;   // 押した時（出さないボタンは null）
    public bool HasHeroItem => !string.IsNullOrEmpty(heroName);
}

// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
// ★ 結果の画面の部品（2026-11-19 作り直し。docs/ADVICE_SESSION_FEEDBACK.md §6・図 docs/ui_mock_result.html）
//   主役を 1 つ大きく、ほかは小さく。文字は名前・数字・短い見出しだけ（docs/UI_SPEC.md §0）。
//   どの部品も「上からの位置 top」を受け取り、次の部品の top を返す（上から順に積む）
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
public static class ResultParts
{
    public const float Side = 60f, Gap = 14f;
    static readonly Color Dark = new Color(0.063f, 0.075f, 0.122f, 1f);    // UITheme.FillSunken と同じ紺
    static readonly Color Shade = new Color(0.063f, 0.075f, 0.122f, 0.9f);

    // ━━━ 小さな部品 ━━━
    static Image Flat(Transform parent, Color color, bool circle, string name, bool raycast = false)
    {
        RectTransform rt = UITheme.NewRect(name, parent);
        Image img = rt.gameObject.AddComponent<Image>();
        img.sprite = circle ? GeneratedSprites.Circle : GeneratedSprites.RoundedRect;
        img.type = circle ? Image.Type.Simple : Image.Type.Sliced;
        img.color = color;
        img.raycastTarget = raycast;
        return img;
    }

    static void Box(RectTransform rt, float x, float y, float w, float h) => UITheme.PlaceTopLeft(rt, x, y, w, h);

    // 上からの位置と高さ、左右は余白で
    static void Band(RectTransform rt, float left, float right, float y, float h)
    {
        rt.anchorMin = new Vector2(0f, 1f);
        rt.anchorMax = new Vector2(1f, 1f);
        rt.pivot = new Vector2(0.5f, 1f);
        rt.offsetMin = new Vector2(left, -y - h);
        rt.offsetMax = new Vector2(-right, -y);
    }

    static TextMeshProUGUI Label(Transform parent, string text, float size, Color color, TextAlignmentOptions align, string name = "Text")
    {
        TextMeshProUGUI t = UITheme.NewText(parent, text, size, color, align, name);
        t.textWrappingMode = TextWrappingModes.NoWrap;
        t.overflowMode = TextOverflowModes.Ellipsis;
        t.raycastTarget = false;
        return t;
    }

    static void AutoSize(TextMeshProUGUI t, float min, float max)
    {
        t.enableAutoSizing = true;
        t.fontSizeMin = min;
        t.fontSizeMax = max;
    }

    // 武器＝四角、スキル＝丸 の小さな印。owned=false は暗い影（まだ持っていない）
    static Image IconCell(Transform parent, Sprite icon, bool circle, bool owned, string name = "Cell")
    {
        Image back = Flat(parent, Dark, circle, name);
        if (icon != null)
        {
            Image img = UIArt.Icon(back.rectTransform, icon, "Icon");
            UITheme.Stretch(img.rectTransform, 6f, 6f, 6f, 6f);
            if (!owned) img.color = new Color(0f, 0f, 0f, 0.82f);
        }
        if (!owned) back.color = UITheme.Line;
        return back;
    }

    public static Button MakeButton(RectTransform parent, string name, string label, bool main, float size, System.Action onClick)
    {
        Image img = UITheme.NewPanel(parent, UITheme.PanelRaised, name, true);
        Button b = img.gameObject.AddComponent<Button>();
        UITheme.NewText(img.rectTransform, label, size, UITheme.Text, TextAlignmentOptions.Center, "Text");
        UITheme.StyleButton(b, main ? UITheme.Accent : UITheme.PanelRaised, main ? UITheme.LightText : UITheme.Text, size, label);
        if (onClick != null) b.onClick.AddListener(() => onClick());
        return b;
    }

    // ━━━ 稼ぎの帯（お金の印と数字だけ。数字は ResultPanelView が数え上げる）。右の端は「亡者の市」のボタンの所 ━━━
    public const float RewardsH = 100f;
    public static float Rewards(RectTransform root, float top, int gold, int coins, out TextMeshProUGUI goldLabel, out TextMeshProUGUI coinLabel)
    {
        coinLabel = null;
        Image plate = HomeKit.Plate(root, Pix.Shape.Well, UITheme.PanelSunken, "Rewards");
        Band(plate.rectTransform, Side, Side, top, RewardsH);
        float x = 26f;
        goldLabel = Reward(plate.rectTransform, ref x, "Icons/icon_gold", UITheme.Gold, gold);
        if (coins > 0)
        {
            x += 30f;
            coinLabel = Reward(plate.rectTransform, ref x, "Icons/icon_deathcoin", UITheme.DeathCoin, coins);
        }
        return top + RewardsH + Gap;
    }

    static TextMeshProUGUI Reward(RectTransform row, ref float x, string icon, Color fallback, int amount)
    {
        Sprite s = UIArt.Get(icon);
        Image img = s != null ? UIArt.Icon(row, s, "Icon") : Flat(row, fallback, true, "Icon");
        RectTransform ir = img.rectTransform;
        ir.anchorMin = ir.anchorMax = new Vector2(0f, 0.5f);
        ir.pivot = new Vector2(0f, 0.5f);
        ir.anchoredPosition = new Vector2(x, 0f);
        ir.sizeDelta = new Vector2(56f, 56f);
        x += 66f;
        string full = "+" + UITheme.FormatNumber(amount);
        TextMeshProUGUI t = Label(row, full, 46f, amount > 0 ? UITheme.Text : UITheme.Dim, TextAlignmentOptions.MidlineLeft, "Amount");
        t.overflowMode = TextOverflowModes.Overflow;
        t.fontStyle = FontStyles.Bold;
        float w = Mathf.Ceil(t.GetPreferredValues(full).x) + 8f;
        RectTransform tr = t.rectTransform;
        tr.anchorMin = new Vector2(0f, 0f);
        tr.anchorMax = new Vector2(0f, 1f);
        tr.pivot = new Vector2(0f, 0.5f);
        tr.anchoredPosition = new Vector2(x, 0f);
        tr.sizeDelta = new Vector2(w, 0f);
        x += w;
        return t;
    }

    // ━━━ ステージで手に入る物の印（持っていない物は暗い影）━━━
    static int LootRow(RectTransform row, StageData stage, float size, int max, bool center)
    {
        StageInfo.Drops(stage, out List<WeaponData> weapons, out List<SkillData> skills, out List<AccessoryData> accessories);
        // ★ 2026-11-22：奪い損ねて上がっている確率（+n%）を、印の下の端に小さく
        Dictionary<Object, float> pity = StageInfo.PityBonuses(stage);
        float P(Object o) => pity.TryGetValue(o, out float v) ? v : 0f;
        var cells = new List<(Sprite icon, bool circle, bool owned, float pity)>();
        foreach (WeaponData w in weapons) cells.Add((w.iconSprite != null ? w.iconSprite : w.weaponSprite, false, ItemTips.IsOwned(w), P(w)));
        foreach (SkillData s in skills) cells.Add((s.iconSprite, true, ItemTips.IsOwned(s), P(s)));
        foreach (AccessoryData a in accessories) cells.Add((a.iconSprite, false, ItemTips.IsOwned(a), P(a)));
        int n = Mathf.Min(max, cells.Count);
        const float gap = 10f;
        float total = n * size + Mathf.Max(0, n - 1) * gap;
        for (int i = 0; i < n; i++)
        {
            Image cell = IconCell(row, cells[i].icon, cells[i].circle, cells[i].owned);
            RectTransform rt = cell.rectTransform;
            if (center)
            {
                rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
                rt.pivot = new Vector2(0f, 0.5f);
                rt.anchoredPosition = new Vector2(-total * 0.5f + i * (size + gap), 0f);
            }
            else
            {
                rt.anchorMin = rt.anchorMax = new Vector2(1f, 0.5f);
                rt.pivot = new Vector2(1f, 0.5f);
                rt.anchoredPosition = new Vector2(-(n - 1 - i) * (size + gap), 0f);
            }
            rt.sizeDelta = new Vector2(size, size);
            if (cells[i].pity > 0f)
            {
                TextMeshProUGUI pt = Label(rt, $"+{Mathf.RoundToInt(cells[i].pity * 100f)}%", size * 0.3f, new Color(1f, 0.82f, 0.3f), TextAlignmentOptions.Center, "Pity");
                pt.fontStyle = FontStyles.Bold;
                TextOutline.Set(pt, 0.3f, new Color32(30, 16, 8, 255));
                RectTransform tr = pt.rectTransform;
                tr.anchorMin = new Vector2(0f, 0f); tr.anchorMax = new Vector2(1f, 0f); tr.pivot = new Vector2(0.5f, 0.5f);
                tr.anchoredPosition = new Vector2(0f, 2f); tr.sizeDelta = new Vector2(20f, size * 0.36f);
            }
        }
        return n;
    }

    // ━━━ 「次」の帯：次のステージの名前と、そこで手に入る物。下のボタンのすぐ上に置く（bottom＝下からの位置。次の物の bottom を返す）━━━
    public static float NextStrip(RectTransform root, float bottom, StageData next, out RectTransform strip)
    {
        strip = null;
        if (next == null) return bottom;
        const float H = 104f;
        Image panel = UITheme.NewPanel(root, UITheme.PanelSunken, "NextStrip");
        strip = panel.rectTransform;
        strip.anchorMin = new Vector2(0f, 0f);
        strip.anchorMax = new Vector2(1f, 0f);
        strip.pivot = new Vector2(0.5f, 0f);
        strip.offsetMin = new Vector2(Side, bottom);
        strip.offsetMax = new Vector2(-Side, bottom + H);

        Image pill = UITheme.NewPill(panel.rectTransform, "次", UITheme.Accent, UITheme.LightText, 28f);
        RectTransform pr = pill.rectTransform;
        pr.anchorMin = pr.anchorMax = new Vector2(0f, 0.5f);
        pr.pivot = new Vector2(0f, 0.5f);
        pr.anchoredPosition = new Vector2(20f, 0f);
        pr.sizeDelta = new Vector2(64f, 48f);

        RectTransform loot = UITheme.NewRect("Loot", panel.rectTransform);
        loot.anchorMin = new Vector2(0f, 0f); loot.anchorMax = new Vector2(1f, 1f);
        loot.offsetMin = new Vector2(20f, 0f); loot.offsetMax = new Vector2(-20f, 0f);
        int n = LootRow(loot, next, 64f, 5, false);

        TextMeshProUGUI name = Label(panel.rectTransform, next.stageName, 34f, UITheme.Text, TextAlignmentOptions.MidlineLeft, "Name");
        name.fontStyle = FontStyles.Bold;
        AutoSize(name, 22f, 34f);
        RectTransform nr = name.rectTransform;
        nr.anchorMin = new Vector2(0f, 0f); nr.anchorMax = new Vector2(1f, 1f);
        nr.offsetMin = new Vector2(100f, 0f);
        nr.offsetMax = new Vector2(-(28f + n * 74f), 0f);
        return bottom + H + Gap;
    }

    // ━━━ 勝ち A：初めて手に入れた物（主役）。札そのものは ResultManager が slot に入れる ━━━
    public static float HeroItem(RectTransform root, float top, ResultSummary s, out RectTransform slot)
    {
        const float H = 344f;
        Image rim = Flat(root, UITheme.Gold, false, "HeroItem");
        Band(rim.rectTransform, Side, Side, top, H);
        Image panel = UITheme.NewPanel(rim.rectTransform, UITheme.PanelSunken, "Inner");
        UITheme.Stretch(panel.rectTransform, 6f, 6f, 6f, 6f);

        slot = UITheme.NewRect("CardSlot", panel.rectTransform);
        if (s.heroCount > 1)
        {
            // 札を横に並べる（NEW は左上に小さく）
            UITheme.Stretch(slot, 30f, 12f, 30f, 46f);   // 左・下・右・上
            Image many = UITheme.NewPill(panel.rectTransform, $"NEW ×{s.heroCount}", UITheme.Gold, UITheme.DarkText, 24f);
            Box(many.rectTransform, 30f, 6f, 150f, 34f);
            return top + H + Gap;
        }
        slot.anchorMin = slot.anchorMax = new Vector2(0f, 0.5f);
        slot.pivot = new Vector2(0f, 0.5f);
        slot.anchoredPosition = new Vector2(30f, 0f);
        slot.sizeDelta = new Vector2(196f, 306f);

        Image pill = UITheme.NewPill(panel.rectTransform, "NEW", UITheme.Gold, UITheme.DarkText, 30f);
        Box(pill.rectTransform, 256f, 62f, 120f, 50f);

        TextMeshProUGUI name = UITheme.NewText(panel.rectTransform, s.heroName, 50f, UITheme.Text, TextAlignmentOptions.TopLeft, "Name");
        name.fontStyle = FontStyles.Bold;
        name.raycastTarget = false;
        AutoSize(name, 28f, 50f);
        Band(name.rectTransform, 256f, 24f, 128f, 124f);

        TextMeshProUGUI kind = Label(panel.rectTransform, s.heroKind, 28f, UITheme.SubText, TextAlignmentOptions.TopLeft, "Kind");
        Band(kind.rectTransform, 256f, 24f, 258f, 40f);
        return top + H + Gap;
    }

    // ━━━ 勝ち B：初めてのクリア（新しい物なし）。主役＝解放された次のステージと「討伐」の判子 ━━━
    public static float HeroNextStage(RectTransform root, float top, ResultSummary s)
    {
        const float H = 320f;
        Image rim = Flat(root, UITheme.Gold, false, "HeroNext");
        Band(rim.rectTransform, Side, Side, top, H);
        Image panel = UITheme.NewPanel(rim.rectTransform, UITheme.PanelSunken, "Inner");
        UITheme.Stretch(panel.rectTransform, 6f, 6f, 6f, 6f);

        Image pill = UITheme.NewPill(panel.rectTransform, "解放", UITheme.Good, Color.white, 28f);
        Box(pill.rectTransform, 24f, 22f, 110f, 48f);

        TextMeshProUGUI name = Label(panel.rectTransform, s.nextStage.stageName, 56f, UITheme.Text, TextAlignmentOptions.Center, "Name");
        name.fontStyle = FontStyles.Bold;
        AutoSize(name, 30f, 56f);
        Band(name.rectTransform, 24f, 24f, 84f, 84f);

        RectTransform loot = UITheme.NewRect("Loot", panel.rectTransform);
        Band(loot, 24f, 24f, 188f, 96f);
        LootRow(loot, s.nextStage, 88f, 7, true);

        // 「討伐」の判子（右上に少し傾けて）
        if (UIArt.Get("Stamps/stamp_rect") != null)
        {
            RectTransform stamp = UITheme.NewRect("ClearStamp", panel.rectTransform);
            stamp.anchorMin = stamp.anchorMax = new Vector2(1f, 1f);
            stamp.pivot = new Vector2(0.5f, 0.5f);
            stamp.anchoredPosition = new Vector2(-104f, -50f);
            stamp.sizeDelta = new Vector2(168f, 72f);
            stamp.localRotation = Quaternion.Euler(0f, 0f, -10f);
            StageDocument.MakeStamp(stamp, "討伐", "Stamps/stamp_rect", 34f);
        }
        return top + H + Gap;
    }

    // ━━━ 負け：やられた敵の札（主役）。ボスが何体かいれば横に並べる。押すと武器・スキルの一覧 ━━━
    public static float Foes(RectTransform root, float top, System.Action<DefeatRecord.Foe> onTap)
    {
        List<DefeatRecord.Foe> foes = DefeatRecord.Foes;
        if (!DefeatRecord.Captured || foes.Count == 0) return top;
        bool single = foes.Count == 1;
        float H = single ? 420f : 432f;
        RectTransform row = UITheme.NewRect("Foes", root);
        Band(row, Side, Side, top, H);
        const float gap = 12f;
        int n = foes.Count;
        for (int i = 0; i < n; i++)
        {
            DefeatRecord.Foe foe = foes[i];
            Image card = UITheme.NewPanel(row, UITheme.PanelSunken, "FoeCard", true);
            RectTransform rt = card.rectTransform;
            float a0 = (float)i / n, a1 = (float)(i + 1) / n;
            rt.anchorMin = new Vector2(a0, 0f); rt.anchorMax = new Vector2(a1, 1f);
            rt.offsetMin = new Vector2(i == 0 ? 0f : gap * 0.5f, 0f);
            rt.offsetMax = new Vector2(i == n - 1 ? 0f : -gap * 0.5f, 0f);
            Button b = card.gameObject.AddComponent<Button>();
            b.transition = Selectable.Transition.None;
            if (onTap != null) b.onClick.AddListener(() => onTap(foe));

            Image bar = Flat(rt, foe.accent, false, "Accent");
            Band(bar.rectTransform, 10f, 10f, 8f, 8f);

            if (single) FoeWide(rt, foe);
            else FoeNarrow(rt, foe, n);
        }
        return top + H + Gap;
    }

    static string LeftText(DefeatRecord.Foe f)
    {
        if (f.dead) return "討伐";
        return $"あと {Mathf.Clamp(Mathf.CeilToInt(f.hp * 100f), 1, 100)}%";
    }

    // 1 体：左に顔、右に名前・「あと n%」・残りHPの棒、下に武器・スキルの印
    static void FoeWide(RectTransform card, DefeatRecord.Foe f)
    {
        Image face = IconCell(card, f.icon, false, true, "Face");
        Box(face.rectTransform, 24f, 34f, 220f, 220f);

        TextMeshProUGUI name = Label(card, f.name, 40f, UITheme.Text, TextAlignmentOptions.MidlineLeft, "Name");
        name.fontStyle = FontStyles.Bold;
        AutoSize(name, 24f, 40f);
        Band(name.rectTransform, 268f, 24f, 34f, 56f);

        bool boss = DefeatRecord.BossWave;
        string big = boss ? LeftText(f) : $"Wave {DefeatRecord.Wave + 1} / {Mathf.Max(DefeatRecord.WaveCount, DefeatRecord.Wave + 1)}";
        TextMeshProUGUI left = Label(card, big, boss ? 88f : 64f, UITheme.Danger, TextAlignmentOptions.MidlineLeft, "Left");
        left.fontStyle = FontStyles.Bold;
        AutoSize(left, 36f, boss ? 88f : 64f);
        Band(left.rectTransform, 268f, 24f, 94f, 104f);

        RectTransform barArea = UITheme.NewRect("Bar", card);
        Band(barArea, 268f, 24f, 212f, 32f);
        if (boss) HpBar(barArea, f);
        else Pips(barArea, DefeatRecord.Wave, Mathf.Max(DefeatRecord.WaveCount, DefeatRecord.Wave + 1));

        RectTransform icons = UITheme.NewRect("Abilities", card);
        Band(icons, 24f, 24f, 286f, 104f);
        AbilityIcons(icons, f, 96f, 9, false);
    }

    // 何体か：縦に 顔・名前・「あと n%」・棒・印。倒したボスは薄くして「討伐」
    static void FoeNarrow(RectTransform card, DefeatRecord.Foe f, int count)
    {
        if (f.dead) card.gameObject.AddComponent<CanvasGroup>().alpha = 0.5f;
        float face = count >= 4 ? 120f : 150f;
        Image img = IconCell(card, f.icon, false, true, "Face");
        RectTransform fr = img.rectTransform;
        fr.anchorMin = fr.anchorMax = new Vector2(0.5f, 1f);
        fr.pivot = new Vector2(0.5f, 1f);
        fr.anchoredPosition = new Vector2(0f, -28f);
        fr.sizeDelta = new Vector2(face, face);

        TextMeshProUGUI name = Label(card, f.name, 30f, UITheme.Text, TextAlignmentOptions.Center, "Name");
        name.fontStyle = FontStyles.Bold;
        AutoSize(name, 16f, 30f);
        Band(name.rectTransform, 10f, 10f, 186f, 44f);

        TextMeshProUGUI left = Label(card, LeftText(f), 50f, UITheme.Danger, TextAlignmentOptions.Center, "Left");
        left.fontStyle = FontStyles.Bold;
        AutoSize(left, 22f, 50f);
        Band(left.rectTransform, 10f, 10f, 232f, 62f);

        RectTransform barArea = UITheme.NewRect("Bar", card);
        Band(barArea, 16f, 16f, 302f, 24f);
        HpBar(barArea, f);

        RectTransform icons = UITheme.NewRect("Abilities", card);
        Band(icons, 12f, 12f, 342f, 72f);
        AbilityIcons(icons, f, 64f, count >= 3 ? 3 : 5, true);
    }

    // 残りHPの棒。白い線＝これまでのいちばん良い時
    static void HpBar(RectTransform area, DefeatRecord.Foe f)
    {
        Image back = Flat(area, Dark, false, "Back");
        UITheme.Stretch(back.rectTransform);
        if (f.hp > 0f)
        {
            Image fill = Flat(back.rectTransform, UITheme.Danger, false, "Fill");
            RectTransform rt = fill.rectTransform;
            rt.anchorMin = new Vector2(0f, 0f); rt.anchorMax = new Vector2(Mathf.Clamp01(f.hp), 1f);
            rt.offsetMin = new Vector2(3f, 3f); rt.offsetMax = new Vector2(-3f, -3f);
        }
        if (f.best >= 0f)
        {
            Image line = UITheme.NewRect("Best", area).gameObject.AddComponent<Image>();
            line.color = Color.white;
            line.raycastTarget = false;
            RectTransform rt = line.rectTransform;
            rt.anchorMin = new Vector2(Mathf.Clamp01(f.best), 0f); rt.anchorMax = new Vector2(Mathf.Clamp01(f.best), 1f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.offsetMin = new Vector2(-3f, -7f); rt.offsetMax = new Vector2(3f, 7f);
        }
    }

    // ウェーブの進み具合の丸（済み＝緑、倒れた所＝赤、その先＝暗い）
    static void Pips(RectTransform area, int wave, int count)
    {
        float size = Mathf.Clamp(560f / Mathf.Max(1, count) - 10f, 10f, 30f);
        for (int i = 0; i < count; i++)
        {
            Color c = i < wave ? UITheme.Good : i == wave ? UITheme.Danger : new Color(0.36f, 0.29f, 0.22f, 1f);
            Image pip = Flat(area, c, true, "Pip");
            RectTransform rt = pip.rectTransform;
            rt.anchorMin = rt.anchorMax = new Vector2(0f, 0.5f);
            rt.pivot = new Vector2(0f, 0.5f);
            rt.anchoredPosition = new Vector2(i * (size + 10f), 0f);
            rt.sizeDelta = new Vector2(size, size);
        }
    }

    static void AbilityIcons(RectTransform row, DefeatRecord.Foe f, float size, int max, bool center)
    {
        int n = Mathf.Min(max, f.abilities.Count);
        const float gap = 8f;
        float total = n * size + Mathf.Max(0, n - 1) * gap;
        for (int i = 0; i < n; i++)
        {
            DefeatRecord.Ability a = f.abilities[i];
            Image cell = IconCell(row, a.icon, a.isSkill, true, "Ability");
            RectTransform rt = cell.rectTransform;
            rt.anchorMin = rt.anchorMax = new Vector2(center ? 0.5f : 0f, 0.5f);
            rt.pivot = new Vector2(0f, 0.5f);
            rt.anchoredPosition = new Vector2((center ? -total * 0.5f : 0f) + i * (size + gap), 0f);
            rt.sizeDelta = new Vector2(size, size);
        }
    }

    // ━━━ E：敵の札を押した時。その敵の武器・スキルの一覧（印・名前・種類か CT）。行の長押しでいつもの詳細 ━━━
    public static void ShowFoeDetail(RectTransform root, DefeatRecord.Foe f)
    {
        if (root == null || f == null) return;
        Transform old = root.Find("FoeDetail");
        if (old != null) Object.Destroy(old.gameObject);

        RectTransform overlay = UITheme.NewRect("FoeDetail", root);
        UITheme.Stretch(overlay);
        overlay.SetAsLastSibling();
        void Close() { if (overlay != null) Object.Destroy(overlay.gameObject); }

        Image dim = UITheme.NewRect("Dim", overlay).gameObject.AddComponent<Image>();
        dim.color = new Color(0f, 0f, 0f, 0.62f);
        UITheme.Stretch(dim.rectTransform);
        Button dimButton = dim.gameObject.AddComponent<Button>();
        dimButton.transition = Selectable.Transition.None;
        dimButton.onClick.AddListener(Close);

        const float RowH = 108f, HeadH = 150f, FootH = 120f;
        int rows = Mathf.Min(8, f.abilities.Count);
        float h = HeadH + rows * RowH + FootH;
        Image sheet = UITheme.NewPanel(overlay, UITheme.Panel, "Sheet", true);
        RectTransform sr = sheet.rectTransform;
        sr.anchorMin = new Vector2(0f, 0.5f); sr.anchorMax = new Vector2(1f, 0.5f);
        sr.pivot = new Vector2(0.5f, 0.5f);
        sr.offsetMin = new Vector2(Side, -h * 0.5f); sr.offsetMax = new Vector2(-Side, h * 0.5f);

        Image bar = Flat(sr, f.accent, false, "Accent");
        Band(bar.rectTransform, 10f, 10f, 8f, 8f);
        Image face = IconCell(sr, f.icon, false, true, "Face");
        Box(face.rectTransform, 24f, 30f, 100f, 100f);
        TextMeshProUGUI name = Label(sr, f.name, 40f, UITheme.Text, TextAlignmentOptions.MidlineLeft, "Name");
        name.fontStyle = FontStyles.Bold;
        AutoSize(name, 24f, 40f);
        Band(name.rectTransform, 144f, 24f, 30f, 100f);

        for (int i = 0; i < rows; i++)
        {
            DefeatRecord.Ability a = f.abilities[i];
            Image row = UITheme.NewPanel(sr, UITheme.PanelSunken, "Row", true);
            Band(row.rectTransform, 20f, 20f, HeadH + i * RowH, RowH - 10f);
            Image cell = IconCell(row.rectTransform, a.icon, a.isSkill, true);
            RectTransform cr = cell.rectTransform;
            cr.anchorMin = cr.anchorMax = new Vector2(0f, 0.5f);
            cr.pivot = new Vector2(0f, 0.5f);
            cr.anchoredPosition = new Vector2(12f, 0f);
            cr.sizeDelta = new Vector2(80f, 80f);

            TextMeshProUGUI sub = Label(row.rectTransform, a.sub, 28f, UITheme.SubText, TextAlignmentOptions.MidlineRight, "Sub");
            RectTransform ur = sub.rectTransform;
            ur.anchorMin = new Vector2(1f, 0f); ur.anchorMax = new Vector2(1f, 1f);
            ur.pivot = new Vector2(1f, 0.5f);
            ur.anchoredPosition = new Vector2(-18f, 0f);
            ur.sizeDelta = new Vector2(190f, 0f);

            TextMeshProUGUI an = Label(row.rectTransform, a.name, 34f, UITheme.Text, TextAlignmentOptions.MidlineLeft, "Name");
            AutoSize(an, 20f, 34f);
            RectTransform ar = an.rectTransform;
            ar.anchorMin = new Vector2(0f, 0f); ar.anchorMax = new Vector2(1f, 1f);
            ar.offsetMin = new Vector2(108f, 0f); ar.offsetMax = new Vector2(-216f, 0f);

            WeaponData w = a.weapon; SkillData sk = a.skill;
            if (w != null) LongPressTip.Add(row, () => ItemTips.Weapon(w));
            else if (sk != null) LongPressTip.Add(row, () => ItemTips.Skill(sk));
        }

        Button close = MakeButton(sr, "CloseButton", "閉じる", false, 30f, Close);
        RectTransform br = (RectTransform)close.transform;
        br.anchorMin = br.anchorMax = new Vector2(0.5f, 0f);
        br.pivot = new Vector2(0.5f, 0f);
        br.anchoredPosition = new Vector2(0f, 22f);
        br.sizeDelta = new Vector2(300f, 80f);
    }

    // ━━━ 負け：おすすめ 1 つ（印・名前・短い言葉・「装備」か「強化」）。長押しで詳細 ━━━
    public static float Recommend(RectTransform root, float top, ResultSummary s)
    {
        if (!GameOverAdvice.HasAdvice) return top;
        GameOverAdvice.Advice a = GameOverAdvice.Current;

        // 持っていて装備していない物 → 装備中の物 → まだ持っていない物 の順に 1 つ
        WeaponData weapon = null; SkillData skill = null; int best = -1;
        if (a.weapons != null)
            foreach (WeaponData w in a.weapons)
            {
                int score = !ItemTips.IsOwned(w) ? 0 : Equipped(w) ? 1 : 2;
                if (score > best) { best = score; weapon = w; skill = null; }
            }
        if (a.skills != null)
            foreach (SkillData sk in a.skills)
            {
                int score = !ItemTips.IsOwned(sk) ? 0 : Equipped(sk) ? 1 : 2;
                if (score > best) { best = score; skill = sk; weapon = null; }
            }
        if (best < 0) return top;

        const float H = 124f;
        Image panel = UITheme.NewPanel(root, UITheme.PanelSunken, "Recommend", true);
        Band(panel.rectTransform, Side, Side, top, H);

        Sprite icon = weapon != null ? (weapon.iconSprite != null ? weapon.iconSprite : weapon.weaponSprite) : skill.iconSprite;
        Image cell = IconCell(panel.rectTransform, icon, skill != null, true);
        RectTransform cr = cell.rectTransform;
        cr.anchorMin = cr.anchorMax = new Vector2(0f, 0.5f);
        cr.pivot = new Vector2(0f, 0.5f);
        cr.anchoredPosition = new Vector2(16f, 0f);
        cr.sizeDelta = new Vector2(92f, 92f);

        System.Action act = best == 2 ? s.onEquip : best == 1 ? s.onStrengthen : null;
        // ★ 2026-12-07 「装備 ＞」は、すすめた物を選んだ状態で装備の画面を開く（一覧で探さなくてよい）
        if (best == 2 && act != null)
        {
            object pickData = weapon != null ? (object)weapon : skill;
            System.Action open = act;
            act = () => { ResultReturn.SetPick(pickData, null); open(); };
        }
        float right = 20f;
        if (act != null)
        {
            Button b = MakeButton(panel.rectTransform, "RecButton", best == 2 ? "装備 ＞" : "強化 ＞", false, 30f, act);
            RectTransform br = (RectTransform)b.transform;
            br.anchorMin = br.anchorMax = new Vector2(1f, 0.5f);
            br.pivot = new Vector2(1f, 0.5f);
            br.anchoredPosition = new Vector2(-16f, 0f);
            br.sizeDelta = new Vector2(210f, 84f);
            right = 240f;
        }

        string itemName = weapon != null ? weapon.weaponName : skill.skillName;
        string word = weapon != null ? AdviceRecommend.Word(weapon, a.wants) : AdviceRecommend.Word(skill, a.wants);
        TextMeshProUGUI name = Label(panel.rectTransform, itemName, 34f, UITheme.Text, TextAlignmentOptions.BottomLeft, "Name");
        name.fontStyle = FontStyles.Bold;
        AutoSize(name, 20f, 34f);
        Band(name.rectTransform, 124f, right, 14f, 52f);
        TextMeshProUGUI sub = Label(panel.rectTransform, word, 26f, UITheme.SubText, TextAlignmentOptions.TopLeft, "Word");
        Band(sub.rectTransform, 124f, right, 70f, 40f);

        WeaponData wd = weapon; SkillData sd = skill;
        if (wd != null) LongPressTip.Add(panel, () => ItemTips.Weapon(wd));
        else LongPressTip.Add(panel, () => ItemTips.Skill(sd));
        return top + H + Gap;
    }

    // ★ 2026-12-15 負けた画面の「強くなるには」（開発者「そこで武器の強化、枠のレベルアップについて確認できるように」）
    //   見出し＋ボタン 2 つ（武器の強化 ＞・枠のレベルアップ ＞）。押すとホームのその画面へ
    public static float Grow(RectTransform root, float top, ResultSummary s)
    {
        var acts = new List<(string label, System.Action act)>();
        if (s.onStrengthen != null) acts.Add(("武器の強化 ＞", s.onStrengthen));
        if (s.onSlotLevel != null) acts.Add(("枠のレベルアップ ＞", s.onSlotLevel));
        if (acts.Count == 0) return top;
        const float H = 190f;
        Image panel = UITheme.NewPanel(root, UITheme.PanelSunken, "Grow", true);
        Band(panel.rectTransform, Side, Side, top, H);
        TextMeshProUGUI head = Label(panel.rectTransform, "強くなるには", 28f, UITheme.Gold, TextAlignmentOptions.MidlineLeft, "Head");
        head.fontStyle = FontStyles.Bold;
        AutoSize(head, 22f, 32f);   // 高さが足りないと「…」で全部消える
        Band(head.rectTransform, 22f, 22f, 6f, 62f);
        for (int i = 0; i < acts.Count; i++)
        {
            Button b = MakeButton(panel.rectTransform, "GrowButton" + i, acts[i].label, false, 28f, acts[i].act);
            RectTransform br = (RectTransform)b.transform;
            float w = 1f / acts.Count;
            br.anchorMin = new Vector2(i * w, 0f); br.anchorMax = new Vector2((i + 1) * w, 0f);
            br.pivot = new Vector2(0.5f, 0f);
            br.offsetMin = new Vector2(i == 0 ? 16f : 8f, 16f); br.offsetMax = new Vector2(i == acts.Count - 1 ? -16f : -8f, 16f + 96f);
        }
        return top + H + Gap;
    }

    static bool Equipped(WeaponData w)
    {
        InventoryManager inv = InventoryManager.Instance;
        if (inv == null) return false;
        foreach (InventoryItem i in inv.WeaponInventory)
            if (i != null && i.weaponData == w && i.isEquipped) return true;
        return false;
    }

    static bool Equipped(SkillData s)
    {
        InventoryManager inv = InventoryManager.Instance;
        if (inv == null) return false;
        foreach (SkillInventoryItem i in inv.SkillInventory)
            if (i != null && i.skillData == s && i.isEquipped) return true;
        return false;
    }

    // ━━━ 下のボタンを左から並べる（weight の大きい物が主役）━━━
    public static void PlaceRow(List<(RectTransform rt, float weight)> row, float bottom, float height)
    {
        const float margin = Side, gap = 16f;
        float total = 0f;
        foreach ((RectTransform rt, float weight) in row) total += weight;
        if (total <= 0f) return;
        float acc = 0f;
        for (int i = 0; i < row.Count; i++)
        {
            RectTransform rt = row[i].rt;
            float f0 = acc / total;
            acc += row[i].weight;
            float f1 = acc / total;
            rt.anchorMin = new Vector2(f0, 0f);
            rt.anchorMax = new Vector2(f1, 0f);
            rt.pivot = new Vector2(0.5f, 0f);
            rt.offsetMin = new Vector2(margin * (1f - 2f * f0) + (i == 0 ? 0f : gap * 0.5f), bottom);
            rt.offsetMax = new Vector2(margin * (1f - 2f * f1) - (i == row.Count - 1 ? 0f : gap * 0.5f), bottom + height);
            rt.gameObject.SetActive(true);
        }
    }
}
