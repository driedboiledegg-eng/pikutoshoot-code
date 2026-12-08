using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
// ★ 詳細の紙のいちばん上（武器・スキル・アクセサリ共通。2026-11-01／2026-11-27 作り直し）
//   暗い窓の真ん中に大きな絵（光と輪）、左上に Lv の点・Lv・レア度、左下に「装備中」、右に種類の印。
//   窓の下に説明の全文。名前・★・鍵は紙の上の帯（DetailShell）へ移した（3 つの紙で同じ場所に）
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
public static class DetailHero
{
    // glyph：絵が無い印の、板の中に書く短い字（コストの数など）
    public struct Mark { public string icon; public string label; public Color color; public string glyph; }

    static readonly Color Cream = UITheme.Text;
    static readonly Color Shadow = new Color(0.02f, 0.03f, 0.07f);
    static readonly Color Back = UITheme.FillSunken;
    public const float Height = 340f;

    // 戻り値：真ん中の絵（開いた時に弾ませる。絵が無ければ null）
    public static RectTransform Build(RectTransform content, Sprite icon, string rarityLabel, Color rarityColor,
        int lv, int maxLv, List<Mark> marks, string description, bool equipped = false, bool tiltTall = false)
    {
        // 暗い窓
        Image hero = UITheme.NewPanel(content, Back, "Hero");
        Pix.Apply(hero, Pix.Shape.Well, Back);
        hero.raycastTarget = false;
        RectTransform h = hero.rectTransform;
        DetailKit.Height(h, Height);

        Color warm = Color.Lerp(new Color(0.3f, 0.38f, 0.62f), rarityColor, 0.4f);
        Vector2 center = new Vector2(0.5f, 0.5f);
        Image glow = Img(h, new Color(warm.r, warm.g, warm.b, 0.6f), GeneratedSprites.RadialGlow);
        Center(glow.rectTransform, center, 460f);
        foreach (float size in new[] { 126f, 210f, 294f })
            Center(Img(h, new Color(0.6f, 0.7f, 0.95f, 0.28f), WeaponDetailPanelUI.Ring).rectTransform, center, size);
        RectTransform art = null;
        if (icon != null)
        {
            Center(Img(h, new Color(0.7f, 0.8f, 1f, 0.3f), GeneratedSprites.RadialGlow).rectTransform, center, 250f);
            Image ic = Img(h, Color.white, icon);
            ic.name = "Art";
            ic.preserveAspect = true;
            Center(ic.rectTransform, center, 270f);
            // 縦に長い絵（弓・槍など）は少し傾けて、大きく見せる
            if (tiltTall && icon.rect.height > icon.rect.width * 1.6f) ic.rectTransform.localEulerAngles = new Vector3(0f, 0f, -28f);
            art = ic.rectTransform;
        }

        // 左上：Lv の点・「Lv 2 / 5」・レア度（最大なら MAX）
        RectTransform pips = DetailKit.Pips(h, lv, maxLv, 26f);
        TL(pips, 18f, 14f, pips.sizeDelta.x, 26f);
        TextMeshProUGUI lvText = DetailKit.Text(h,
            $"<size=50%><color=#9AA6C8>Lv </color></size>{lv}<size=50%><color=#9AA6C8> / {maxLv}</color></size>",
            56f, Cream, TextAlignmentOptions.BottomLeft, true, "Lv");
        TL(lvText.rectTransform, 18f, 42f, 300f, 70f);
        TextOutline.Set(lvText, 0.2f, Shadow);
        RectTransform pill = DetailKit.Pill(h, rarityLabel, rarityColor, Color.white, 40f, 24f);
        float pw = Mathf.Max(pill.sizeDelta.x, 76f);
        TL(pill, 18f, 120f, pw, 40f);
        if (lv >= maxLv)
        {
            RectTransform max = DetailKit.Pill(h, "MAX", UITheme.Gold, UITheme.DarkText, 40f, 24f);
            TL(max, 28f + pw, 120f, max.sizeDelta.x, 40f);
        }

        // 左下：装備中かどうか
        if (equipped)
        {
            RectTransform eq = DetailKit.Pill(h, "装備中", new Color(0.26f, 0.52f, 0.30f), Color.white, 40f, 22f);
            eq.anchorMin = eq.anchorMax = new Vector2(0f, 0f);
            eq.pivot = new Vector2(0f, 0f);
            eq.anchoredPosition = new Vector2(18f, 16f);
        }

        // 右：種類の印を縦に（絵が無い印は、色の板に短い字）
        if (marks != null)
            for (int i = 0; i < marks.Count && i < 3; i++)
            {
                float top = 12f + i * 106f;
                Image m = string.IsNullOrEmpty(marks[i].icon) ? null : DetailKit.Icon(h, marks[i].icon);
                if (m == null)
                {
                    m = UITheme.NewPanel(h, Color.white, "Mark");
                    Pix.Apply(m, Pix.Shape.Solid, marks[i].color, true);
                    m.raycastTarget = false;
                    if (!string.IsNullOrEmpty(marks[i].glyph))
                    {
                        TextMeshProUGUI g = DetailKit.Text(m.rectTransform, marks[i].glyph, 34f, Color.white, TextAlignmentOptions.Center, true, "Glyph");
                        g.enableAutoSizing = true; g.fontSizeMin = 18f; g.fontSizeMax = 34f;
                        UITheme.Stretch(g.rectTransform, 4f, 0f, 4f, 0f);
                        TextOutline.Set(g, 0.2f, Shadow);
                    }
                }
                TR(m.rectTransform, 24f, top, 66f, 66f);
                TextMeshProUGUI l = DetailKit.Text(h, marks[i].label, 22f, Cream, TextAlignmentOptions.Center, true);
                l.enableAutoSizing = true; l.fontSizeMin = 15f; l.fontSizeMax = UITheme.Readable(22f);
                TR(l.rectTransform, 2f, top + 66f, 110f, 30f);
                TextOutline.Set(l, 0.25f, Shadow);
            }

        // 説明（全文を折り返す）
        if (!string.IsNullOrEmpty(description))
        {
            TextMeshProUGUI d = DetailKit.Text(content, description, 24f, DetailKit.Sub, TextAlignmentOptions.TopLeft, false, "Desc");
            d.textWrappingMode = TextWrappingModes.Normal;
            d.overflowMode = TextOverflowModes.Overflow;
            d.margin = new Vector4(10f, 2f, 10f, 4f);
        }
        return art;
    }

    // 武器の印：遠近・属性・攻防
    public static List<Mark> WeaponMarks(WeaponData data)
    {
        List<Mark> list = new List<Mark>();
        if (data == null) return list;
        bool melee = data.moveType == WeaponMoveType.Melee;
        list.Add(new Mark
        {
            icon = melee ? "Types/type_melee" : "Types/type_ranged",
            label = melee ? "近接" : data.moveType == WeaponMoveType.InstantLaser ? "光線" : "遠距離",
            color = melee ? HomeKit.Near : HomeKit.Far,
        });
        list.Add(new Mark
        {
            icon = data.element == WeaponElement.Magic ? "Types/type_magic" : data.element == WeaponElement.Blood ? "Types/type_blood" : "Types/type_physical",
            label = data.element == WeaponElement.Magic ? "魔法" : data.element == WeaponElement.Blood ? "血" : "物理",
            color = data.element == WeaponElement.Magic ? HomeKit.Mag : data.element == WeaponElement.Blood ? HomeKit.Blood : HomeKit.Phy,
        });
        bool atk = data.weaponType == WeaponType.Attack;
        list.Add(new Mark { icon = atk ? "Types/type_attack" : "Types/type_defense", label = atk ? "攻撃" : "防御", color = atk ? HomeKit.Atk : HomeKit.Def });
        return list;
    }

    // スキルの印：自動・選択・常時、消費（MP・HP）、コスト
    public static List<Mark> SkillMarks(SkillData data, SkillInventoryItem item = null)
    {
        List<Mark> list = new List<Mark>();
        foreach (ItemCardView.Badge b in ItemCardView.SkillBadges(data))
            list.Add(new Mark { icon = b.icon, label = string.IsNullOrEmpty(b.count) ? b.label : $"{b.label} {b.count}", color = b.color,
                glyph = string.IsNullOrEmpty(b.count) ? null : b.count });
        // ★ 2026-11-14 持ち物なら、突破・紋で下がった後のコスト
        if (data != null) list.Add(new Mark { icon = null, label = "コスト", color = new Color(0.45f, 0.3f, 0.6f),
            glyph = (item != null ? SkillEngravings.CostOf(item) : data.skillCost).ToString() });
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
}
