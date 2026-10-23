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

    // 判子の朱色（押した墨の色。少し透けて紙になじむ）
    public static readonly Color Ink = new Color(0.74f, 0.09f, 0.07f, 0.92f);

    public static void Apply(StageCardUI card, int index)
    {
        if (card == null) return;
        if (UIArt.Get("Docs/quest_front") == null) { ApplyProcedural(card, index); return; }
        RectTransform root = (RectTransform)card.transform;

        // ★ 2026-10-23：掲示板に鋲で留めた依頼書の絵（生成AI、UI/Docs）
        //   紙は子（Paper）に描く。本体は透明（押せる範囲だけ）にして、選んだ時の光をその後ろに敷けるように
        Image hit = card.GetComponent<Image>();
        if (hit == null) hit = card.gameObject.AddComponent<Image>();
        hit.sprite = null;
        hit.color = new Color(1f, 1f, 1f, 0f);
        hit.raycastTarget = true;
        Transform pt = root.Find("Paper");
        Image paper = pt != null ? pt.GetComponent<Image>() : UIArt.Icon(root, UIArt.Get("Docs/quest_front"), "Paper");
        paper.preserveAspect = false;
        paper.color = Color.white;
        UITheme.Stretch(paper.rectTransform);
        paper.transform.SetAsFirstSibling();
        if (card.cardButton != null) { card.cardButton.targetGraphic = paper; card.cardButton.transition = Selectable.Transition.ColorTint; }
        root.sizeDelta = new Vector2(300f, 400f);   // 絵の縦横（89x118）に近く
        LayoutElement le = card.GetComponent<LayoutElement>();
        if (le != null) { le.preferredWidth = 300f; le.preferredHeight = 400f; }

        // 選んだ時：紙の後ろから、ろうそくの灯りのような柔らかい光（黄色い板は出さない）
        card.selectionFrameSprite = CommonEffectSprites.Glow;
        card.selectionFramePadding = 70f;
        card.selectedFrameColor = new Color(1f, 0.82f, 0.45f, 0.85f);
        card.pulseSelection = true;

        Transform bg = root.Find("Background");
        if (bg != null) bg.gameObject.SetActive(false);

        // ステージの絵：紙に印刷された枠の内側
        if (card.stageImage != null)
        {
            Fit(card.stageImage.rectTransform, 0.17f, 0.41f, 0.81f, 0.82f);
            card.stageImage.preserveAspect = false;
            card.stageImage.type = Image.Type.Simple;
        }

        // ステージ名：下の帯
        if (card.stageNameText != null)
        {
            UITheme.StyleText(card.stageNameText, 30f, new Color(0.24f, 0.14f, 0.07f), TextAlignmentOptions.Center);
            card.stageNameText.enableAutoSizing = true;
            card.stageNameText.fontSizeMin = 18f; card.stageNameText.fontSizeMax = 30f;
            card.stageNameText.textWrappingMode = TextWrappingModes.NoWrap;
            Fit(card.stageNameText.rectTransform, 0.17f, 0.15f, 0.82f, 0.27f);
        }

        // クリア済み：絵の右下に朱の判子「討伐済」
        if (card.clearedMark != null)
        {
            RectTransform cr = (RectTransform)card.clearedMark.transform;
            cr.anchorMin = cr.anchorMax = new Vector2(0.72f, 0.46f);
            cr.pivot = new Vector2(0.5f, 0.5f);
            cr.anchoredPosition = Vector2.zero;
            cr.sizeDelta = new Vector2(170f, 72f);
            cr.localRotation = Quaternion.Euler(0f, 0f, 12f + (index % 3) * 3f);
            TextMeshProUGUI own = card.clearedMark.GetComponent<TextMeshProUGUI>();
            if (own != null) own.text = "";
            Transform old = cr.Find("Stamp");
            if (old != null && (old.GetComponent<Image>() == null || old.GetComponent<Image>().sprite != UIArt.Get("Stamps/stamp_rect")))
            {
                Object.Destroy(old.gameObject);
                Transform ol = cr.Find("StampLabel"); if (ol != null) Object.Destroy(ol.gameObject);
                old = null;
            }
            if (old == null) MakeStamp(cr, "討伐済", "Stamps/stamp_rect", 30f);
            card.clearedMark.transform.SetAsLastSibling();
        }

        // 未解放：麻ひもと封蝋で閉じた依頼書（絵ごと覆う）。帯に「未踏」
        if (card.lockOverlay != null)
        {
            Image lockImg = card.lockOverlay.GetComponent<Image>();
            if (lockImg == null) lockImg = card.lockOverlay.AddComponent<Image>();
            lockImg.sprite = UIArt.Get("Docs/quest_locked");
            lockImg.type = Image.Type.Simple;
            lockImg.preserveAspect = false;
            lockImg.color = Color.white;
            UITheme.Stretch((RectTransform)card.lockOverlay.transform);
            Transform l = card.lockOverlay.transform.Find("LockLabel");
            TextMeshProUGUI label = l != null ? l.GetComponent<TextMeshProUGUI>()
                : UITheme.NewText(card.lockOverlay.transform, "", 30f, Color.white, TextAlignmentOptions.Center, "LockLabel");
            label.text = "未　踏";
            label.color = new Color(0.3f, 0.17f, 0.08f);
            label.fontSize = 30f;
            Fit(label.rectTransform, 0.17f, 0.15f, 0.82f, 0.27f);
            card.lockOverlay.transform.SetAsLastSibling();
            card.RememberLockColor();   // 演出の後に戻す色を、この白に
        }

        card.restAngle = Tilt[index % Tilt.Length];
        root.localRotation = Quaternion.Euler(0f, 0f, card.restAngle);
    }

    // 判子：朱の枠の絵＋同じ色の文字（少しかすれた感じに、文字を少し透かす）
    public static RectTransform MakeStamp(RectTransform parent, string text, string sprite, float fontSize)
    {
        Image stamp = UIArt.Icon(parent, UIArt.Get(sprite), "Stamp");
        stamp.preserveAspect = false;
        stamp.color = Ink;
        stamp.raycastTarget = false;
        UITheme.Stretch(stamp.rectTransform);
        TextMeshProUGUI label = UITheme.NewText(parent, text, fontSize, Ink, TextAlignmentOptions.Center, "StampLabel");
        label.fontStyle = FontStyles.Bold;
        label.characterSpacing = 8f;
        label.raycastTarget = false;
        UITheme.Inset(label.rectTransform, 10f, 6f, 10f, 6f);
        label.enableAutoSizing = true; label.fontSizeMin = 14f; label.fontSizeMax = fontSize;
        return stamp.rectTransform;
    }

    static void Fit(RectTransform rt, float x0, float y0, float x1, float y1)
    {
        rt.anchorMin = new Vector2(x0, y0);
        rt.anchorMax = new Vector2(x1, y1);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.offsetMin = rt.offsetMax = Vector2.zero;
        rt.localRotation = Quaternion.identity;
    }

    // 絵が無い時のための、前の作り（コードで描いた紙）
    static void ApplyProcedural(StageCardUI card, int index)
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
