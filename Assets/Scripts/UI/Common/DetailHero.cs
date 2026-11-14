using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
// ★ スキル・アクセサリの詳細の上の部分（2026-11-01）
//   武器の詳細と同じ形：暗い窓の真ん中に大きな絵（光と輪）、左上に Lv の点・Lv・レア度、右に種類の印、
//   左下に★と鍵。名前は窓の上、説明は窓の下に全文
//   以前は小さな札の絵（220x290）の横に文字が並び、絵が見にくかった
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
public static class DetailHero
{
    public struct Mark { public string icon; public string label; public Color color; }

    static readonly Color Cream = new Color(0.965f, 0.91f, 0.8f);
    static readonly Color Shadow = new Color(0.15f, 0.07f, 0.03f);
    static readonly Color Back = new Color(0.24f, 0.16f, 0.1f);

    public static void Build(RectTransform content, Sprite icon, string name, int rarity, string rarityLabel, Color rarityColor,
        int lv, int maxLv, List<Mark> marks, bool favorite, bool locked, Action onFavorite, Action onLock, string description)
    {
        // 名前（右の×の分をあける）
        RectTransform nameRow = UITheme.NewRect("NameRow", content);
        DetailKit.Height(nameRow, 72f);
        TextMeshProUGUI n = DetailKit.Text(nameRow, name, 50f, DetailKit.Ink, TextAlignmentOptions.MidlineLeft, true, "Name");
        n.enableAutoSizing = true; n.fontSizeMin = 30f; n.fontSizeMax = 50f;
        UITheme.Stretch(n.rectTransform, 8f, 0f, 120f, 0f);

        // 暗い窓
        Image hero = UITheme.NewPanel(content, Back, "Hero");
        hero.sprite = GeneratedSprites.RoundedRect; hero.type = Image.Type.Sliced;
        hero.raycastTarget = false;
        RectTransform h = hero.rectTransform;
        DetailKit.Height(h, 420f);

        Color warm = Color.Lerp(new Color(0.62f, 0.45f, 0.28f), rarityColor, 0.4f);
        Vector2 center = new Vector2(0.5f, 0.5f);
        Image glow = Img(h, new Color(warm.r, warm.g, warm.b, 0.6f), GeneratedSprites.RadialGlow);
        Center(glow.rectTransform, center, 540f);
        foreach (float size in new[] { 150f, 250f, 350f })
            Center(Img(h, new Color(0.85f, 0.7f, 0.46f, 0.28f), WeaponDetailPanelUI.Ring).rectTransform, center, size);
        if (icon != null)
        {
            Center(Img(h, new Color(1f, 0.86f, 0.6f, 0.35f), GeneratedSprites.RadialGlow).rectTransform, center, 300f);
            Image ic = Img(h, Color.white, icon);
            ic.preserveAspect = true;
            Center(ic.rectTransform, center, 300f);
        }

        // 左上：Lv の点・「Lv 2 / 5」・レア度（最大なら MAX）
        RectTransform pips = DetailKit.Pips(h, lv, maxLv, 28f);
        TL(pips, 18f, 16f, pips.sizeDelta.x, 28f);
        TextMeshProUGUI lvText = DetailKit.Text(h,
            $"<size=50%><color=#BFA88C>Lv </color></size>{lv}<size=50%><color=#BFA88C> / {maxLv}</color></size>",
            60f, Cream, TextAlignmentOptions.BottomLeft, true, "Lv");
        TL(lvText.rectTransform, 18f, 48f, 300f, 76f);
        TextOutline.Set(lvText, 0.2f, Shadow);
        RectTransform pill = DetailKit.Pill(h, rarityLabel, rarityColor, Color.white, 40f, 24f);
        TL(pill, 18f, 132f, pill.sizeDelta.x, 40f);
        if (lv >= maxLv)
        {
            RectTransform max = DetailKit.Pill(h, "MAX", new Color(0.86f, 0.66f, 0.26f), new Color(0.3f, 0.17f, 0.04f), 40f, 24f);
            TL(max, 28f + pill.sizeDelta.x, 132f, max.sizeDelta.x, 40f);
        }

        // 右：種類の印を縦に
        if (marks != null)
            for (int i = 0; i < marks.Count && i < 3; i++)
            {
                float top = 14f + i * 128f;
                Image m = string.IsNullOrEmpty(marks[i].icon) ? null : DetailKit.Icon(h, marks[i].icon);
                if (m == null) { m = Img(h, marks[i].color, GeneratedSprites.Circle); }
                TR(m.rectTransform, 22f, top, 84f, 84f);
                TextMeshProUGUI l = DetailKit.Text(h, marks[i].label, 24f, Cream, TextAlignmentOptions.Center, true);
                l.enableAutoSizing = true; l.fontSizeMin = 16f; l.fontSizeMax = 24f;
                TR(l.rectTransform, 4f, top + 84f, 120f, 34f);
                TextOutline.Set(l, 0.25f, Shadow);
            }

        // 左下：★と鍵
        Button fav = DetailKit.IconButton(h, favorite ? "Icons/icon_star_on" : "Icons/icon_star_off", favorite, onFavorite, 64f);
        BL((RectTransform)fav.transform, 18f, 18f, 64f);
        Button lk = DetailKit.IconButton(h, "Icons/icon_lock", locked, onLock, 64f);
        BL((RectTransform)lk.transform, 94f, 18f, 64f);

        // 説明（全文を折り返す）
        if (!string.IsNullOrEmpty(description))
        {
            TextMeshProUGUI d = DetailKit.Text(content, description, 26f, DetailKit.Sub, TextAlignmentOptions.TopLeft, false, "Desc");
            d.textWrappingMode = TextWrappingModes.Normal;
            d.overflowMode = TextOverflowModes.Overflow;
            d.margin = new Vector4(8f, 4f, 8f, 4f);
        }
    }

    // スキルの印：自動・選択・常時、消費（MP・HP）、コスト
    public static List<Mark> SkillMarks(SkillData data, SkillInventoryItem item = null)
    {
        List<Mark> list = new List<Mark>();
        foreach (ItemCardView.Badge b in ItemCardView.SkillBadges(data))
            list.Add(new Mark { icon = b.icon, label = string.IsNullOrEmpty(b.count) ? b.label : $"{b.label} {b.count}", color = b.color });
        // ★ 2026-11-14 持ち物なら、突破・紋で下がった後のコスト
        if (data != null) list.Add(new Mark { icon = null, label = $"コスト {(item != null ? SkillEngravings.CostOf(item) : data.skillCost)}", color = new Color(0.45f, 0.3f, 0.6f) });
        return list;
    }

    static Image Img(Transform parent, Color c, Sprite s)
    {
        Image img = UITheme.NewPanel(parent, c, "Img");
        img.sprite = s;
        img.type = Image.Type.Simple;
        img.raycastTarget = false;
        return img;
    }

    static void Center(RectTransform rt, Vector2 anchor, float size)
    {
        rt.anchorMin = rt.anchorMax = anchor;
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = Vector2.zero;
        rt.sizeDelta = new Vector2(size, size);
    }

    static void TL(RectTransform rt, float x, float y, float w, float hgt)
    {
        rt.anchorMin = rt.anchorMax = new Vector2(0f, 1f);
        rt.pivot = new Vector2(0f, 1f);
        rt.anchoredPosition = new Vector2(x, -y);
        rt.sizeDelta = new Vector2(w, hgt);
    }

    static void TR(RectTransform rt, float x, float y, float w, float hgt)
    {
        rt.anchorMin = rt.anchorMax = new Vector2(1f, 1f);
        rt.pivot = new Vector2(1f, 1f);
        rt.anchoredPosition = new Vector2(-x, -y);
        rt.sizeDelta = new Vector2(w, hgt);
    }

    static void BL(RectTransform rt, float x, float y, float size)
    {
        rt.anchorMin = rt.anchorMax = new Vector2(0f, 0f);
        rt.pivot = new Vector2(0f, 0f);
        rt.anchoredPosition = new Vector2(x, y);
        rt.sizeDelta = new Vector2(size, size);
    }
}
