using UnityEngine;
using UnityEngine.UI;
using TMPro;

// ★ ステージ選択のカードを「討伐の依頼書」にする（2026-10-22）
//   下に古い紙の依頼書が少しずつ傾いて重なって並び、その中から1枚を選ぶ。
//   選んだ依頼書はまっすぐになって少し大きくなる（StageCardUI.SetSelected）
//   ・上に「討伐依頼 其の○」、真ん中にステージの絵（額縁）、下にステージ名
//   ・クリア済みは赤い判子「討伐済」、未解放は焼けて暗い紙に「未踏」
public static class StageDocument
{
    static readonly float[] Tilt = { -3f, 2f, -1.5f, 3f, -2.5f, 1.5f, -2f, 2.5f };
    static readonly string[] Kanji = { "一", "二", "三", "四", "五", "六", "七", "八", "九", "十", "十一", "十二" };

    public static void Apply(StageCardUI card, int index)
    {
        if (card == null) return;
        RectTransform root = (RectTransform)card.transform;

        // 古い紙
        Image paper = card.GetComponent<Image>();
        if (paper == null) paper = card.gameObject.AddComponent<Image>();
        paper.sprite = PaperSprites.Parchment;
        paper.type = Image.Type.Sliced;
        paper.pixelsPerUnitMultiplier = 1.6f;
        paper.color = UITheme.Panel;
        paper.raycastTarget = true;
        if (card.cardButton != null && card.cardButton.targetGraphic == null) card.cardButton.targetGraphic = paper;

        Transform bg = root.Find("Background");
        if (bg != null) bg.gameObject.SetActive(false);

        // 見出し：討伐依頼 其の○
        if (root.Find("DocHeader") == null)
        {
            TextMeshProUGUI head = UITheme.NewText(root, $"討伐依頼　其の{(index < Kanji.Length ? Kanji[index] : (index + 1).ToString())}",
                22f, UITheme.SubText, TextAlignmentOptions.Center, "DocHeader");
            UITheme.PlaceTopStretch(head.rectTransform, 16f, 14f, 34f);
            Image rule = UITheme.NewPanel(root, UITheme.Line, "DocRule");
            rule.sprite = PaperSprites.Rule; rule.type = Image.Type.Sliced;
            UITheme.PlaceTopStretch(rule.rectTransform, 30f, 50f, 6f);
        }

        // ステージの絵：額縁に入れる
        if (card.stageImage != null)
        {
            RectTransform ir = card.stageImage.rectTransform;
            ir.anchorMin = new Vector2(0f, 1f); ir.anchorMax = new Vector2(1f, 1f);
            ir.pivot = new Vector2(0.5f, 1f);
            ir.offsetMin = new Vector2(30f, 0f); ir.offsetMax = new Vector2(-30f, 0f);
            ir.anchoredPosition = new Vector2(0f, -68f);
            ir.sizeDelta = new Vector2(-60f, 220f);
            if (card.stageImage.transform.parent.Find("ImageFrame") == null)
            {
                Image frame = UITheme.NewPanel(root, UITheme.Line, "ImageFrame");
                frame.sprite = PaperSprites.Tag; frame.type = Image.Type.Sliced;
                RectTransform fr = frame.rectTransform;
                fr.anchorMin = ir.anchorMin; fr.anchorMax = ir.anchorMax; fr.pivot = ir.pivot;
                fr.anchoredPosition = ir.anchoredPosition + new Vector2(0f, 6f);
                fr.sizeDelta = ir.sizeDelta + new Vector2(12f, 12f);
                frame.transform.SetSiblingIndex(card.stageImage.transform.GetSiblingIndex());
            }
        }

        // ステージ名
        if (card.stageNameText != null)
        {
            UITheme.StyleText(card.stageNameText, 34f, UITheme.Text, TextAlignmentOptions.Center);
            RectTransform nr = card.stageNameText.rectTransform;
            nr.anchorMin = new Vector2(0f, 0f); nr.anchorMax = new Vector2(1f, 0f);
            nr.pivot = new Vector2(0.5f, 0f);
            nr.offsetMin = new Vector2(16f, 0f); nr.offsetMax = new Vector2(-16f, 0f);
            nr.anchoredPosition = new Vector2(0f, 46f);
            nr.sizeDelta = new Vector2(-32f, 56f);
        }

        // クリア済み：赤い判子
        if (card.clearedMark != null)
        {
            RectTransform cr = (RectTransform)card.clearedMark.transform;
            cr.anchorMin = cr.anchorMax = new Vector2(1f, 0f);
            cr.pivot = new Vector2(1f, 0f);
            cr.anchoredPosition = new Vector2(-14f, 104f);
            cr.sizeDelta = new Vector2(132f, 52f);
            cr.localRotation = Quaternion.Euler(0f, 0f, 14f);
            // ClearedMark は文字（TextMeshPro）なので、自分の文字は消して、子に判子と文字を作る
            TextMeshProUGUI own = card.clearedMark.GetComponent<TextMeshProUGUI>();
            if (own != null) own.text = "";
            if (cr.Find("Stamp") == null)
            {
                Image stamp = UITheme.NewPanel(cr, UITheme.Accent, "Stamp");
                stamp.sprite = PaperSprites.Tag; stamp.type = Image.Type.Sliced;
                stamp.color = new Color(UITheme.Accent.r, UITheme.Accent.g, UITheme.Accent.b, 0.88f);
                UITheme.Stretch(stamp.rectTransform);
                TextMeshProUGUI label = UITheme.NewText(cr, "討伐済", 26f, UITheme.LightText, TextAlignmentOptions.Center, "StampLabel");
                UITheme.Stretch(label.rectTransform);
            }
            card.clearedMark.transform.SetAsLastSibling();
        }

        // 未解放：焼けて暗い紙に「未踏」
        if (card.lockOverlay != null)
        {
            Image lockImg = card.lockOverlay.GetComponent<Image>();
            if (lockImg != null)
            {
                lockImg.sprite = PaperSprites.Parchment; lockImg.type = Image.Type.Sliced;
                lockImg.pixelsPerUnitMultiplier = 1.6f;
                lockImg.color = new Color(0.38f, 0.26f, 0.15f, 0.88f);
            }
            if (card.lockOverlay.transform.Find("LockLabel") == null)
            {
                TextMeshProUGUI l = UITheme.NewText(card.lockOverlay.transform, "未踏", 40f, UITheme.LightText,
                    TextAlignmentOptions.Center, "LockLabel");
                UITheme.Stretch(l.rectTransform);
            }
            card.lockOverlay.transform.SetAsLastSibling();
        }

        // 少しずつ傾けて、机に置いた紙らしく
        card.restAngle = Tilt[index % Tilt.Length];
        root.localRotation = Quaternion.Euler(0f, 0f, card.restAngle);
    }
}
