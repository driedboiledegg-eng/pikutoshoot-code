using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections.Generic;

// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
// ★ まとめて強化の確認の画面（2026-10-29。強化タブの「まとめて強化」から開く）
//   かけらを使わずに上げられる物と、使う材料・ゴールドを一覧で見せ、「強化する」で一斉に上げる（BulkUpgrade）
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
public static class BulkUpgradeDialog
{
    const float RowHeight = 120f;

    public static void Open(Transform root, System.Action onDone)
    {
        List<BulkUpgrade.Step> steps = BulkUpgrade.Plan();

        Image dim = UITheme.NewPanel(root, new Color(0.08f, 0.05f, 0.03f, 0.6f), "BulkUpgradeDialog", true);
        dim.sprite = null; dim.type = Image.Type.Simple;
        UITheme.Stretch(dim.rectTransform);
        GameObject dialog = dim.gameObject;

        Image box = UITheme.NewPanel(dim.rectTransform, UITheme.Panel, "Box", true);
        RectTransform br = box.rectTransform;
        br.anchorMin = br.anchorMax = new Vector2(0.5f, 0.5f);
        br.sizeDelta = new Vector2(900f, 1400f);

        TextMeshProUGUI title = UITheme.NewText(br, "まとめて強化", 44f, UITheme.Text, TextAlignmentOptions.Center, "Title");
        title.fontStyle = FontStyles.Bold;
        UITheme.PlaceTopStretch(title.rectTransform, 30f, 36f, 60f);
        TextMeshProUGUI how = UITheme.NewText(br, "かけらは使わず、同じ物の重複とゴールドだけで上げられる物です\n装備中・お気に入り・ロックの物は材料にしません", 24f,
            UITheme.SubText, TextAlignmentOptions.Center, "How");
        UITheme.PlaceTopStretch(how.rectTransform, 30f, 104f, 70f);

        int gold = GameManager.Instance != null ? GameManager.Instance.gold : 0;
        int total = BulkUpgrade.TotalGold(steps);

        if (steps.Count == 0)
        {
            TextMeshProUGUI none = UITheme.NewText(br, "かけらを使わずに強化できる物はありません", 30f, UITheme.Text, TextAlignmentOptions.Center, "None");
            UITheme.Stretch(none.rectTransform, 40f, 200f, 40f, 200f);
        }
        else
        {
            ScrollRect scroll = CreateScroll(br, out RectTransform content);
            UITheme.Stretch((RectTransform)scroll.transform, 30f, 260f, 30f, 190f);
            foreach (BulkUpgrade.Step s in steps) AddRow(content, s);
        }

        TextMeshProUGUI sum = UITheme.NewText(br,
            steps.Count == 0 ? "" : $"{steps.Count}個を強化　ゴールド {total:N0}（所持 {gold:N0}）",
            30f, UITheme.Text, TextAlignmentOptions.Center, "Sum");
        sum.fontStyle = FontStyles.Bold;
        UITheme.PlaceBottomStretch(sum.rectTransform, 30f, 200f, 50f);

        Button no = UpgradeWorkbench.DialogButton(br, steps.Count == 0 ? "閉じる" : "やめる", UITheme.PanelRaised, 0.06f);
        no.onClick.AddListener(() => Object.Destroy(dialog));
        Button yes = UpgradeWorkbench.DialogButton(br, "強化する", UITheme.Accent, 0.54f);
        yes.interactable = steps.Count > 0;
        yes.onClick.AddListener(() =>
        {
            BulkUpgrade.Execute(steps);
            Object.Destroy(dialog);
            onDone?.Invoke();
        });
    }

    static void AddRow(RectTransform content, BulkUpgrade.Step s)
    {
        Image row = UITheme.NewPanel(content, UITheme.PanelRaised, "Row");
        LayoutElement le = row.gameObject.AddComponent<LayoutElement>();
        le.preferredHeight = RowHeight;
        RectTransform rr = row.rectTransform;

        Image icon = UITheme.NewPanel(rr, Color.white, "Icon");
        icon.sprite = s.icon;
        icon.type = Image.Type.Simple;
        icon.preserveAspect = true;
        if (s.icon == null) icon.color = new Color(1f, 1f, 1f, 0f);
        RectTransform ir = icon.rectTransform;
        ir.anchorMin = ir.anchorMax = new Vector2(0f, 0.5f);
        ir.pivot = new Vector2(0f, 0.5f);
        ir.anchoredPosition = new Vector2(16f, 0f);
        ir.sizeDelta = new Vector2(92f, 92f);

        TextMeshProUGUI name = UITheme.NewText(rr, $"{s.name}　<color=#2E7D32>Lv{s.fromLevel} → Lv{s.toLevel}</color>", 30f,
            UITheme.Text, TextAlignmentOptions.Left, "Name");
        name.fontStyle = FontStyles.Bold;
        UITheme.Stretch(name.rectTransform, 124f, 60f, 16f, 12f);

        TextMeshProUGUI mats = UITheme.NewText(rr, $"{s.MaterialsLine}　ゴールド {s.gold:N0}", 24f,
            UITheme.SubText, TextAlignmentOptions.Left, "Materials");
        UITheme.Stretch(mats.rectTransform, 124f, 12f, 16f, 62f);
    }

    static ScrollRect CreateScroll(Transform parent, out RectTransform content)
    {
        RectTransform rt = UITheme.NewRect("ScrollView", parent);
        Image hit = rt.gameObject.AddComponent<Image>();
        hit.color = new Color(1f, 1f, 1f, 0f);
        rt.gameObject.AddComponent<RectMask2D>();

        content = UITheme.NewRect("Content", rt);
        content.anchorMin = new Vector2(0f, 1f);
        content.anchorMax = new Vector2(1f, 1f);
        content.pivot = new Vector2(0.5f, 1f);
        content.anchoredPosition = Vector2.zero;
        content.sizeDelta = Vector2.zero;
        VerticalLayoutGroup v = content.gameObject.AddComponent<VerticalLayoutGroup>();
        v.spacing = 10f;
        v.childControlWidth = true;
        v.childControlHeight = true;
        v.childForceExpandWidth = true;
        v.childForceExpandHeight = false;
        ContentSizeFitter fit = content.gameObject.AddComponent<ContentSizeFitter>();
        fit.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        ScrollRect sr = rt.gameObject.AddComponent<ScrollRect>();
        sr.viewport = rt;
        sr.content = content;
        sr.horizontal = false;
        sr.vertical = true;
        sr.scrollSensitivity = 30f;
        return sr;
    }
}
