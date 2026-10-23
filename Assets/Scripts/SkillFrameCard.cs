using UnityEngine;
using UnityEngine.UI;
using TMPro;

// ★ 戦闘中のスキルカードと同じ見た目の札（2026-10-23）。レア度の枠（UI/SkillCard）の窓に絵、下の帯に名前
//   ステージ詳細の「手に入るもの」など、武器・スキルを小さく並べる所で使う。SSR・UR は枠の光も同じ
public static class SkillFrameCard
{
    public static GameObject Create(Transform parent, Sprite icon, string name, int rarity, bool known, string tag)
    {
        RectTransform root = UITheme.NewRect("FrameCard", parent);
        Image hit = root.gameObject.AddComponent<Image>();
        hit.color = new Color(1f, 1f, 1f, 0f);

        rarity = Mathf.Clamp(rarity, 0, 4);
        RarityFrames.Layout layout = RarityFrames.LayoutFor(rarity);
        Sprite fs = RarityFrames.Frame(known ? rarity : 0);
        Image frame = UIArt.Icon(root, fs, "Frame");
        frame.preserveAspect = false;
        frame.gameObject.AddComponent<RarityFrameFitter>().layout = layout;
        if (!known) frame.color = new Color(0.55f, 0.5f, 0.45f);
        RectTransform fr = frame.rectTransform;

        // 窓の後ろの暗い面（枠の窓は抜けているので）
        Image back = UITheme.NewPanel(fr, new Color(0.12f, 0.09f, 0.07f, 1f), "Window");
        back.sprite = null; back.type = Image.Type.Simple;
        RarityFrames.AnchorTo(back.rectTransform, layout.window, -2f);
        back.transform.SetAsFirstSibling();

        if (known && icon != null)
        {
            Color accent = ItemCardView.RarityColor(rarity);
            Image glow = UIArt.Icon(fr, GeneratedSprites.RadialGlow, "Glow");
            glow.color = new Color(accent.r, accent.g, accent.b, 0.3f);
            RarityFrames.AnchorTo(glow.rectTransform, layout.window);
            Image ic = UIArt.Icon(fr, icon, "Icon");
            RarityFrames.AnchorTo(ic.rectTransform, layout.window, 4f);
        }
        else
        {
            TextMeshProUGUI q = UITheme.NewText(fr, "？", 40f, new Color(0.8f, 0.75f, 0.65f), TextAlignmentOptions.Center, "Unknown");
            RarityFrames.AnchorTo(q.rectTransform, layout.window);
        }

        TextMeshProUGUI n = UITheme.NewText(fr, known ? name : "？？？", 22f, UITheme.Text, TextAlignmentOptions.Center, "Name");
        n.textWrappingMode = TextWrappingModes.NoWrap;
        n.enableAutoSizing = true; n.fontSizeMin = 11f; n.fontSizeMax = 22f;
        n.fontStyle = FontStyles.Bold;
        RarityFrames.AnchorTo(n.rectTransform, layout.name, 2f);

        // 右上に小さな札（武器・スキル）
        if (!string.IsNullOrEmpty(tag))
        {
            Image pill = UITheme.NewPill(root, tag, new Color(0.25f, 0.16f, 0.1f, 0.9f), UITheme.LightText, 16f);
            RectTransform pr = pill.rectTransform;
            pr.anchorMin = pr.anchorMax = new Vector2(1f, 1f);
            pr.pivot = new Vector2(1f, 1f);
            pr.anchoredPosition = new Vector2(2f, 4f);
            pr.sizeDelta = new Vector2(62f, 26f);
        }
        if (known) CardShine.Attach(fr, rarity);
        return root.gameObject;
    }
}
