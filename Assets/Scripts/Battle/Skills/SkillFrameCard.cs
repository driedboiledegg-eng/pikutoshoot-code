using UnityEngine;
using UnityEngine.UI;
using TMPro;

// ★ 戦闘中のスキルの札と同じ見た目の札（2026-11-26 コードで描く枠。docs/UI_REBUILD.md §2）
//   ふちの色＝レアリティ、窓に絵、下の帯に名前。まだ知らない物は灰色のふちに「？」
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
        Image frame = UITheme.NewPanel(root, Color.white, "Frame");
        UITheme.Stretch(frame.rectTransform);
        RarityFrames.Card(frame, rarity, known);
        RectTransform fr = frame.rectTransform;

        if (known && icon != null)
        {
            Color accent = RarityFrames.ColorOf(rarity);
            Image glow = UIArt.Icon(fr, GeneratedSprites.RadialGlow, "Glow");
            glow.color = new Color(accent.r, accent.g, accent.b, 0.3f);
            RarityFrames.AnchorTo(glow.rectTransform, layout.window);
            Image ic = UIArt.Icon(fr, icon, "Icon");
            RarityFrames.AnchorTo(ic.rectTransform, layout.window, 6f);
        }
        else
        {
            TextMeshProUGUI q = UITheme.NewText(fr, "？", 40f, UITheme.Dim, TextAlignmentOptions.Center, "Unknown");
            RarityFrames.AnchorTo(q.rectTransform, layout.window);
        }

        TextMeshProUGUI n = UITheme.NewText(fr, known ? name : "？？？", 22f, known ? UITheme.Text : UITheme.Dim, TextAlignmentOptions.Center, "Name");
        n.textWrappingMode = TextWrappingModes.NoWrap;
        n.enableAutoSizing = true; n.fontSizeMin = 11f; n.fontSizeMax = UITheme.Readable(22f);
        RarityFrames.AnchorTo(n.rectTransform, layout.name, 3f);

        // 右上に小さな札（武器・スキル）
        if (!string.IsNullOrEmpty(tag))
        {
            Image pill = UITheme.NewPill(root, tag, new Color(UITheme.FillSunken.r, UITheme.FillSunken.g, UITheme.FillSunken.b, 0.92f), UITheme.SubText, 16f);
            RectTransform pr = pill.rectTransform;
            pr.anchorMin = pr.anchorMax = new Vector2(1f, 1f);
            pr.pivot = new Vector2(1f, 1f);
            pr.anchoredPosition = new Vector2(-4f, -4f);
            pr.sizeDelta = new Vector2(62f, 26f);
        }
        if (known) CardShine.Attach(fr, rarity);
        return root.gameObject;
    }
}
