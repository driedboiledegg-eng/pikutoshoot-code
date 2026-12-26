using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
// ★ スキルの詳細の板（2026-12-26 作り直し）
//   左：ボタンと同じ木の輪に大きな絵、その下に火力の数字。右：名前・レア度・Lv・MP・待ち時間、効き目を「名前 … 値」で 1 行ずつ。
//   いちばん下：何が起きるか。敵の詳細（EnemyTapDetail）と同じ骨組み
//   使う側：SkillSelectionController（中身を渡す）
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
public class SkillDetailCard : MonoBehaviour
{
    const float D = BattleSkin.Dot;
    const int Rows = 5, RowTop = 40, RowStep = 9;
    static readonly Color32 LabelColor = new Color32(150, 160, 148, 255);

    Image icon, rarityTag;
    TextMeshProUGUI rarity, title, level, bigLabel, desc;
    BattleNumber big, mp, cooldown;
    readonly TextMeshProUGUI[] labels = new TextMeshProUGUI[Rows], values = new TextMeshProUGUI[Rows];
    RectTransform root;

    public static SkillDetailCard Create(FocusPanel panel)
    {
        SkillDetailCard c = panel.gameObject.AddComponent<SkillDetailCard>();
        c.root = panel.Rect;
        c.root.anchorMin = c.root.anchorMax = Vector2.zero;
        c.root.sizeDelta = new Vector2(BattleSkin.SkillW * D, BattleSkin.SkillH * D);
        SlantGraphic old = panel.GetComponent<SlantGraphic>();
        if (old != null) old.enabled = false;
        c.Build();
        return c;
    }

    void Build()
    {
        UITheme.Stretch(BattleSkin.Picture(root, BattleSkin.SkillPlate, "Board").rectTransform);

        RectTransform face = UITheme.NewRect("Face", root);
        BattleSkin.TopLeft(face, 13 * D, 11 * D, 47 * D, 47 * D);
        icon = SkillButtonUI.Face(face, null);
        bigLabel = Label(22f, TextAlignmentOptions.Center, 9, 59, 55, 8);
        big = BattleNumber.Create(root, false, 0.5f, "Big");
        BattleSkin.TopLeft(big.Rect, 9 * D, 68 * D, 55 * D, 14 * D);

        title = Label(52f, TextAlignmentOptions.Left, 68, 10, 178, 16);
        GameFonts.UseHeavy(title);
        rarityTag = BattleSkin.Picture(root, BattleSkin.Tag(18, 10), "Rarity");
        BattleSkin.TopLeft(rarityTag.rectTransform, 68 * D, 26 * D, 18 * D, 10 * D);
        rarity = Label(26f, TextAlignmentOptions.Center, 68, 26, 18, 10);
        GameFonts.UseHeavy(rarity);
        level = Label(30f, TextAlignmentOptions.Left, 90, 26, 24, 10);
        level.color = new Color32(224, 190, 116, 255);
        BattleSkin.TopLeft(BattleSkin.Picture(root, BattleSkin.DropIcon, "Drop").rectTransform, 116 * D, 26 * D, 7 * D, 9 * D);
        mp = Number(125, 18);
        BattleSkin.TopLeft(BattleSkin.Picture(root, BattleSkin.GlassIcon, "Glass").rectTransform, 144 * D, 27 * D, 7 * D, 8 * D);
        cooldown = Number(153, 24);

        for (int i = 0; i < Rows; i++)
        {
            labels[i] = Label(24f, TextAlignmentOptions.Left, 68, RowTop + i * RowStep, 40, RowStep);
            labels[i].color = LabelColor;
            values[i] = Label(26f, TextAlignmentOptions.Left, 108, RowTop + i * RowStep, 139, RowStep);
            labels[i].enableAutoSizing = values[i].enableAutoSizing = true;
            labels[i].fontSizeMin = values[i].fontSizeMin = 16f;
            labels[i].fontSizeMax = 24f; values[i].fontSizeMax = 26f;
        }
        desc = Label(26f, TextAlignmentOptions.Left, 14, 87, 232, 17);
        desc.textWrappingMode = TextWrappingModes.Normal;
        desc.enableAutoSizing = true; desc.fontSizeMin = 18f; desc.fontSizeMax = 26f;
        desc.lineSpacing = -8f;
        foreach (Graphic g in root.GetComponentsInChildren<Graphic>(true)) g.raycastTarget = false;
    }

    BattleNumber Number(int x, int w)
    {
        BattleNumber n = BattleNumber.Create(root, true, 0f);
        BattleSkin.TopLeft(n.Rect, x * D, 26 * D, w * D, 10 * D);
        return n;
    }

    TextMeshProUGUI Label(float size, TextAlignmentOptions align, int x, int y, int w, int h)
    {
        TextMeshProUGUI t = UITheme.NewTextExact(root, "", size, BattleSkin.Text, align, "Text");
        t.richText = true; t.textWrappingMode = TextWrappingModes.NoWrap;
        TextOutline.Set(t, 0.2f, BattleSkin.Ink);
        BattleSkin.TopLeft(t.rectTransform, x * D, y * D, w * D, h * D);
        return t;
    }

    public void Show(SkillBase skill, SkillData data, Color accent, string rarityName, Color rarityText, string text,
        string bigName, string bigValue, Color bigColor, List<(string label, string value)> rows)
    {
        icon.sprite = data != null ? data.iconSprite : null;
        icon.enabled = icon.sprite != null;
        title.text = skill.skillName;
        rarityTag.color = accent; rarity.text = rarityName; rarity.color = rarityText;
        level.text = $"Lv{skill.currentLevel}";
        mp.Set(skill.hpCostRatio > 0f ? Mathf.RoundToInt(skill.hpCostRatio * 100f) + "%" : PlayerSkillCaster.CostNow(skill.mpCost).ToString());
        cooldown.Set(skill.cooldown.ToString("0.#"));
        bigLabel.text = bigName ?? "";
        big.Tint = bigColor; big.Set(bigValue ?? "");
        for (int i = 0; i < Rows; i++)
        {
            bool on = i < rows.Count;
            labels[i].text = on ? rows[i].label : "";
            values[i].text = on ? rows[i].value : "";
            // 名前の無い行（特別な効果）は、左の端から
            BattleSkin.TopLeft(values[i].rectTransform, (on && string.IsNullOrEmpty(rows[i].label) ? 68 : 108) * D, (RowTop + i * RowStep) * D, (on && string.IsNullOrEmpty(rows[i].label) ? 179 : 139) * D, RowStep * D);
        }
        desc.text = text;
    }
}
