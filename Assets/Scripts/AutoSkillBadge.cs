using UnityEngine;
using UnityEngine.UI;
using TMPro;

// ★ 自動で発動するスキル（黒羽の群れ・脱兎など）の小さな印（2026-10-22）
//   カードの列には入れず、列の左上に小さく並べる。「動いている」ことと、クールタイムだけ見せる
public class AutoSkillBadge : MonoBehaviour
{
    SkillBase skill;
    Image icon, shade;
    float lastRatio, pulse;

    const float Size = 104f;   // 2026-10-22 実機で小さかったので大きく

    public static void Add(RectTransform bar, SkillBase skill)
    {
        if (bar == null || skill == null || bar.parent == null) return;
        Transform row = bar.parent.Find("AutoSkillRow");
        if (row == null)
        {
            RectTransform r = UITheme.NewRect("AutoSkillRow", bar.parent);
            r.anchorMin = r.anchorMax = bar.anchorMin;
            r.pivot = new Vector2(0f, 0f);
            r.anchoredPosition = bar.anchoredPosition + new Vector2(-bar.sizeDelta.x / 2f + 14f, bar.sizeDelta.y + 4f);
            r.sizeDelta = new Vector2(bar.sizeDelta.x, Size);
            HorizontalLayoutGroup h = r.gameObject.AddComponent<HorizontalLayoutGroup>();
            h.spacing = 10f; h.childAlignment = TextAnchor.LowerLeft;
            h.childControlWidth = h.childControlHeight = false;
            h.childForceExpandWidth = h.childForceExpandHeight = false;
            row = r;
        }

        RectTransform root = UITheme.NewRect("AutoSkill_" + skill.skillName, row);
        root.sizeDelta = new Vector2(Size, Size);
        AutoSkillBadge b = root.gameObject.AddComponent<AutoSkillBadge>();
        b.skill = skill;

        Image back = UITheme.NewPanel(root, UITheme.Window, "Back");
        back.sprite = GeneratedSprites.Circle; back.type = Image.Type.Simple;
        UITheme.Stretch(back.rectTransform);
        Color rc = ItemCardView.RarityColor(skill.skillData != null ? skill.skillData.rarity : 0);
        Image ring = UITheme.NewPanel(root, rc, "Ring");
        ring.sprite = GeneratedSprites.RoundedRectThickOutline; ring.type = Image.Type.Sliced;
        UITheme.Stretch(ring.rectTransform);

        b.icon = UITheme.NewPanel(root, Color.white, "Icon");
        b.icon.sprite = skill.skillData != null ? skill.skillData.iconSprite : null;
        b.icon.type = Image.Type.Simple;
        b.icon.preserveAspect = true;
        b.icon.enabled = b.icon.sprite != null;
        UITheme.Stretch(b.icon.rectTransform, 10f, 10f, 10f, 10f);
        if (b.icon.sprite == null)
        {
            TextMeshProUGUI t = UITheme.NewText(root, skill.skillName.Length > 2 ? skill.skillName.Substring(0, 2) : skill.skillName,
                22f, UITheme.LightText, TextAlignmentOptions.Center, "Short");
            UITheme.Stretch(t.rectTransform);
        }

        // クールタイムの暗幕（時計回りに減る）
        b.shade = UITheme.NewPanel(root, new Color(0f, 0f, 0f, 0.6f), "Shade");
        b.shade.sprite = GeneratedSprites.Circle;
        b.shade.type = Image.Type.Filled;
        b.shade.fillMethod = Image.FillMethod.Radial360;
        b.shade.fillOrigin = (int)Image.Origin360.Top;
        UITheme.Stretch(b.shade.rectTransform);

        // 「自動」の印（歯車）
        Image gear = UITheme.NewPanel(root, Color.white, "Auto");
        gear.sprite = RarityFrames.AutoMark; gear.type = Image.Type.Simple;
        gear.enabled = gear.sprite != null;
        RectTransform gr = gear.rectTransform;
        gr.anchorMin = gr.anchorMax = new Vector2(1f, 0f);
        gr.pivot = new Vector2(0.7f, 0.3f);
        gr.sizeDelta = new Vector2(40f, 40f);
    }

    void Update()
    {
        if (skill == null) { Destroy(gameObject); return; }
        float ratio = skill.CooldownRatio;
        if (shade != null) shade.fillAmount = ratio;
        // 発動した瞬間（クールタイムが始まった）にぽんと大きくなる
        if (ratio > 0f && lastRatio <= 0f) pulse = 1f;
        lastRatio = ratio;
        pulse = Mathf.Max(0f, pulse - Time.deltaTime * 3f);
        transform.localScale = Vector3.one * (1f + 0.25f * pulse);
    }
}
