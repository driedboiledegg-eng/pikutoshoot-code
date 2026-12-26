using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
// ★ スキルの詳細（2026-12-25 枠なしへ作り直し。土台は BattleAside）
//   絵、その横に 名前 → レア度・Lv・MP・待ち時間 → 端から伸びる線（先に火力の数字）→ 効き目を「名前 … 値」で 1 行ずつ → 何が起きるか
//   画面の下、スキルのボタンの横の細い列に出る（ボタンのほかの UI は引っ込む。盤面・自機・ボタンは見えたまま）
//   使う側：SkillSelectionController（中身を渡す）
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
public class SkillDetailCard : MonoBehaviour
{
    const float D = BattleSkin.Dot, Left = 40f, LineEnd = 470f, TextEnd = 462f, ValueX = 156f, RowTop = 308f, RowStep = 36f;   // スキルのボタン（右から 606 まで）にかからない幅
    const int Rows = 5;

    public BattleAside Aside { get; private set; }
    public bool HasToggle;   // 線のすぐ下に「自動：入／切」が入る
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
        Aside.TextRight = TextEnd;
        Aside.Put(icon.rectTransform, 20f, 0f, 168f, 168f);

        title = Aside.Label(58f, 204f, 60f, 330f, 76f, true);
        rarity = Aside.Label(36f, Left, 176f, 64f, 40f, true);
        level = Aside.Label(31f, 112f, 176f, 70f, 40f);
        level.color = new Color32(224, 190, 116, 255);
        Aside.Put(Picture(BattleSkin.DropIcon), 200f, 178f, 7 * D, 9 * D);
        mp = Number(true, 236f, 176f, 80f, 40f);
        Aside.Put(Picture(BattleSkin.GlassIcon), 326f, 180f, 7 * D, 8 * D);
        cooldown = Number(true, 362f, 176f, 96f, 40f);

        line = BattleSkin.Picture(Aside.Info, BattleSkin.White, "Line");
        Aside.PutEdge(line.rectTransform, 0f, 222f, LineEnd, 2 * D);
        tab = BattleSkin.Picture(Aside.Info, BattleSkin.White, "Tab");
        Aside.PutEdge(tab.rectTransform, LineEnd - 236f, 230f, 236f, 60f);
        bigLabel = Aside.Label(26f, 0f, 0f, 110f, 60f);
        bigLabel.transform.SetParent(tab.transform, false);
        big = BattleNumber.Create(tab.rectTransform, false, 0.5f);
        Aside.Forget(bigLabel.rectTransform);
        BattleSkin.TopLeft(bigLabel.rectTransform, 12f, 0f, 110f, 60f);
        BattleSkin.TopLeft(big.Rect, 120f, 2f, 104f, 56f);

        for (int i = 0; i < Rows; i++)
        {
            labels[i] = Fixed(24f, 116f);
            labels[i].color = new Color32(172, 188, 180, 255);
            values[i] = Fixed(26f, TextEnd - ValueX);
        }
        desc = Fixed(26f, TextEnd - Left);
    }

    // 大きさは変えず、長ければ行を足す文字
    TextMeshProUGUI Fixed(float size, float w)
    {
        TextMeshProUGUI t = Aside.Label(size, Left, 0f, w, RowStep, false, true);
        t.enableAutoSizing = false; t.fontSize = size; t.lineSpacing = -10f;
        return t;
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

        float top = hasBig || HasToggle ? RowTop : RowTop - 56f, y = top;
        int n = Mathf.Min(Rows, rows.Count);
        for (int i = 0; i < Rows; i++)
        {
            bool on = i < n, plain = on && string.IsNullOrEmpty(rows[i].label);   // 名前の無い行（特別な効果）は、左の端から
            labels[i].text = on ? rows[i].label : "";
            values[i].text = on ? rows[i].value : "";
            if (!on) continue;
            float x = plain ? Left : ValueX, h = Mathf.Max(RowStep, Tall(values[i], TextEnd - x) + 6f);
            Aside.Put(labels[i].rectTransform, Left, y, 116f, h);
            Aside.Put(values[i].rectTransform, x, y, TextEnd - x, h);
            y += h;
        }
        desc.text = text;
        y += 10f;
        float d = Tall(desc, TextEnd - Left);
        Aside.Put(desc.rectTransform, Left, y, TextEnd - Left, d + 6f);

        Aside.Open(GameSettings.LeftHand, 28f, y + d + 24f, 190f, 0.52f);
    }

    static float Tall(TextMeshProUGUI t, float w) => t.GetPreferredValues(t.text, w, 9999f).y;
}