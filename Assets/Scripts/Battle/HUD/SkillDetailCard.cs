using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
// ★ スキルの詳細（2026-12-25 枠なしへ作り直し。土台は BattleAside）
//   大きな絵 → 名前 → レア度・Lv・MP・待ち時間 → 端から伸びる線（先に火力の数字）→ 効き目を「名前 … 値」で 1 行ずつ → 何が起きるか
//   自機の上、スキルのボタンと反対の側に出る
//   使う側：SkillSelectionController（中身を渡す）
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
public class SkillDetailCard : MonoBehaviour
{
    const float D = BattleSkin.Dot, Left = 40f, LineEnd = 528f, RowTop = 474f, RowStep = 36f;
    const int Rows = 5;

    public BattleAside Aside { get; private set; }
    Image icon, line, tab;
    TextMeshProUGUI rarity, title, level, bigLabel, desc;
    BattleNumber big, mp, cooldown;
    readonly TextMeshProUGUI[] labels = new TextMeshProUGUI[Rows], values = new TextMeshProUGUI[Rows];

    public static SkillDetailCard Create(Transform parent)
    {
        BattleAside a = BattleAside.Create(parent, "SkillDetail");
        SkillDetailCard c = a.gameObject.AddComponent<SkillDetailCard>();
        c.Aside = a;
        c.Build();
        return c;
    }

    void Build()
    {
        icon = BattleSkin.Picture(Aside.Figure, null, "Icon");
        icon.preserveAspect = true;
        Aside.PutEdge(icon.rectTransform, 36f, 0f, 256f, 256f);

        title = Aside.Label(58f, Left, 262f, 560f, 70f, true);
        rarity = Aside.Label(36f, Left, 332f, 64f, 40f, true);
        level = Aside.Label(32f, 112f, 332f, 80f, 40f);
        level.color = new Color32(224, 190, 116, 255);
        Aside.Put(Picture(BattleSkin.DropIcon), 204f, 334f, 7 * D, 9 * D);
        mp = Number(true, 240f, 332f, 80f, 40f);
        Aside.Put(Picture(BattleSkin.GlassIcon), 332f, 336f, 7 * D, 8 * D);
        cooldown = Number(true, 368f, 332f, 96f, 40f);

        line = BattleSkin.Picture(Aside.Info, BattleSkin.White, "Line");
        Aside.PutEdge(line.rectTransform, 0f, 386f, LineEnd, 2 * D);
        tab = BattleSkin.Picture(Aside.Info, BattleSkin.White, "Tab");
        Aside.PutEdge(tab.rectTransform, LineEnd - 236f, 394f, 236f, 60f);
        bigLabel = Aside.Label(24f, 0f, 0f, 110f, 60f);
        bigLabel.transform.SetParent(tab.transform, false);
        big = BattleNumber.Create(tab.rectTransform, false, 0.5f);
        Aside.Forget(bigLabel.rectTransform);
        BattleSkin.TopLeft(bigLabel.rectTransform, 12f, 0f, 110f, 60f);
        BattleSkin.TopLeft(big.Rect, 120f, 2f, 104f, 56f);

        for (int i = 0; i < Rows; i++)
        {
            labels[i] = Aside.Label(24f, Left, RowTop + i * RowStep, 132f, RowStep);
            labels[i].color = new Color32(172, 188, 180, 255);
            values[i] = Aside.Label(27f, 180f, RowTop + i * RowStep, 460f, RowStep);
        }
        desc = Aside.Label(27f, Left, 0f, 600f, 120f, false, true);
    }

    RectTransform Picture(Sprite s) => BattleSkin.Picture(Aside.Info, s, "Mark").rectTransform;
    BattleNumber Number(bool small, float x, float y, float w, float h)
    {
        BattleNumber n = BattleNumber.Create(Aside.Info, small, small ? 0f : 0.5f);
        Aside.Put(n.Rect, x, y, w, h);
        return n;
    }

    public void Show(SkillBase skill, SkillData data, Color accent, string rarityName, string text,
        string bigName, string bigValue, Color bigColor, List<(string label, string value)> rows)
    {
        icon.sprite = data != null ? data.iconSprite : null;
        icon.enabled = icon.sprite != null;
        title.text = skill.skillName;
        rarity.text = rarityName; rarity.color = Color.Lerp(accent, Color.white, 0.25f);
        level.text = $"Lv{skill.currentLevel}";
        mp.Set(skill.hpCostRatio > 0f ? Mathf.RoundToInt(skill.hpCostRatio * 100f) + "%" : PlayerSkillCaster.CostNow(skill.mpCost).ToString());
        cooldown.Set(skill.cooldown.ToString("0.#"));

        // 端から伸びる線はレア度の色。火力・回復のあるスキルだけ、線の先に数字が下がる
        bool hasBig = !string.IsNullOrEmpty(bigValue);
        line.color = accent;
        tab.gameObject.SetActive(hasBig);
        tab.color = new Color(bigColor.r * 0.5f, bigColor.g * 0.34f, bigColor.b * 0.34f, 0.95f);
        bigLabel.text = hasBig ? bigName : "";
        big.Set(hasBig ? bigValue : "");

        float top = hasBig ? RowTop : RowTop - 60f, y = top;
        int n = Mathf.Min(Rows, rows.Count);
        for (int i = 0; i < Rows; i++)
        {
            bool on = i < n, plain = on && string.IsNullOrEmpty(rows[i].label);   // 名前の無い行（特別な効果）は、左の端から
            labels[i].text = on ? rows[i].label : "";
            values[i].text = on ? rows[i].value : "";
            // 長い値は小さくせず、2 行にする
            float wide = plain ? 560f : 420f;
            bool two = on && values[i].GetPreferredValues(values[i].text, 9999f, 9999f).x * 27f / Mathf.Max(1f, values[i].fontSize) > wide * 1.15f;
            values[i].textWrappingMode = two ? TextWrappingModes.Normal : TextWrappingModes.NoWrap;
            values[i].lineSpacing = two ? -12f : 0f;
            Aside.Put(labels[i].rectTransform, Left, y, 132f, RowStep);
            Aside.Put(values[i].rectTransform, plain ? Left : 180f, y, wide, two ? RowStep * 1.8f : RowStep);
            if (on) y += two ? RowStep * 1.8f : RowStep;
        }
        desc.text = text;
        y += 12f;
        Aside.Put(desc.rectTransform, Left, y, 560f, 116f);

        RectTransform parent = Aside.Root.parent as RectTransform;
        float tall = y + 130f, bottom = 700f;
        Camera cam = Camera.main;
        if (cam != null && PlayerController.Current != null)   // 自機のすぐ上
            bottom = BattleAside.HeightOf(parent, cam.WorldToScreenPoint(PlayerController.Current.transform.position + Vector3.up * 0.9f).y);
        bottom = Mathf.Min(bottom, parent.rect.height - tall - 200f);
        Aside.Open(GameSettings.LeftHand, bottom, tall, 190f, 0.72f);
    }
}
