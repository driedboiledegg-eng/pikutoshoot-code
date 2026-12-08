using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections.Generic;

// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
// ★ まとめて強化の画面（2026-10-29。強化タブの「まとめて強化」から開く）
//   かけらを使わずに上げられる物と、使う材料・ゴールドを一覧で見せる（BulkUpgrade）。
//   2026-10-29：全部をまとめて上げるのをやめ、一覧から押して選んだ物だけ上げる（はじめは何も選んでいない。「全部選ぶ」もある）
//   選んだ物のゴールドの合計が、持っているゴールドを超えたら「強化する」は押せない
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
public static class BulkUpgradeDialog
{
    const float RowHeight = 120f;
    static readonly Color Picked = new Color(0.82f, 0.93f, 0.74f);

    class Row
    {
        public BulkUpgrade.Step step;
        public bool on;
        public Image back;
        public TextMeshProUGUI check;
    }

    // ★ 2026-11-01 kind：今開いている強化のタブの物だけ（0＝武器、1＝スキル、2＝アクセサリ。-1 なら全部）
    static readonly string[] KindNames = { "武器", "スキル", "アクセサリ" };
    public static void Open(Transform root, int kind, System.Action onDone)
    {
        List<BulkUpgrade.Step> steps = BulkUpgrade.Plan(limitByGold: false, kind: kind);
        List<Row> rows = new List<Row>();

        Image dim = UITheme.NewPanel(root, new Color(0.08f, 0.05f, 0.03f, 0.6f), "BulkUpgradeDialog", true);
        dim.sprite = null; dim.type = Image.Type.Simple;
        UITheme.Stretch(dim.rectTransform);
        GameObject dialog = dim.gameObject;

        Image box = UITheme.NewPanel(dim.rectTransform, UITheme.Panel, "Box", true);
        RectTransform br = box.rectTransform;
        br.anchorMin = br.anchorMax = new Vector2(0.5f, 0.5f);
        br.sizeDelta = new Vector2(900f, 1400f);

        TextMeshProUGUI title = UITheme.NewText(br, kind >= 0 && kind < KindNames.Length ? $"まとめて強化（{KindNames[kind]}）" : "まとめて強化", 44f, UITheme.Text, TextAlignmentOptions.Center, "Title");
        title.fontStyle = FontStyles.Bold;
        UITheme.PlaceTopStretch(title.rectTransform, 30f, 36f, 60f);
        TextMeshProUGUI how = UITheme.NewText(br, "かけらを使わず、同じ物の重複とゴールドだけで上げられる物です。押して選んでください\n装備中・お気に入り・ロックの物は材料にしません", 24f,
            UITheme.SubText, TextAlignmentOptions.Center, "How");
        how.textWrappingMode = TextWrappingModes.Normal;
        UITheme.PlaceTopStretch(how.rectTransform, 30f, 104f, 70f);

        int gold = GameManager.Instance != null ? GameManager.Instance.gold : 0;
        TextMeshProUGUI sum = UITheme.NewText(br, "", 30f, UITheme.Text, TextAlignmentOptions.Center, "Sum");
        sum.fontStyle = FontStyles.Bold;
        UITheme.PlaceBottomStretch(sum.rectTransform, 30f, 200f, 50f);

        Button no = UpgradeWorkbench.DialogButton(br, steps.Count == 0 ? "閉じる" : "やめる", UITheme.PanelRaised, 0.06f);
        no.onClick.AddListener(() => Object.Destroy(dialog));
        Button yes = UpgradeWorkbench.DialogButton(br, "強化する", UITheme.Accent, 0.54f);
        Button all = null;

        void Refresh()
        {
            int n = 0, total = 0;
            foreach (Row r in rows)
            {
                if (r.on) { n++; total += r.step.gold; }
                r.back.color = r.on ? Picked : UITheme.PanelRaised;
                r.check.text = r.on ? "<color=#2E7D32>●</color>" : "<color=#9A8C7A>○</color>";   // フォントにある記号だけ使う
            }
            bool enough = total <= gold;
            sum.text = steps.Count == 0 ? ""
                : n == 0 ? "上げる物を選んでください"
                : $"{n}個を強化　ゴールド <color={(enough ? "#3A2A1A" : "#C0392B")}>{total:N0}</color>（所持 {gold:N0}）";
            yes.interactable = n > 0 && enough;
            if (all != null)
            {
                TextMeshProUGUI l = all.GetComponentInChildren<TextMeshProUGUI>();
                if (l != null) l.text = n == rows.Count ? "全部外す" : "全部選ぶ";
            }
        }

        if (steps.Count == 0)
        {
            TextMeshProUGUI none = UITheme.NewText(br, "かけらを使わずに強化できる物はありません", 30f, UITheme.Text, TextAlignmentOptions.Center, "None");
            UITheme.Stretch(none.rectTransform, 40f, 200f, 40f, 200f);
        }
        else
        {
            // 全部選ぶ／全部外す（一覧の右上）
            RectTransform allRt = UITheme.NewRect("AllButton", br);
            allRt.gameObject.AddComponent<Image>();
            all = allRt.gameObject.AddComponent<Button>();
            TextMeshProUGUI allLabel = UITheme.NewText(allRt, "全部選ぶ", 26f, UITheme.Text, TextAlignmentOptions.Center, "Label");
            UITheme.Stretch(allLabel.rectTransform);
            UITheme.StyleButton(all, UITheme.PanelRaised, UITheme.Text, 26f, "全部選ぶ");
            UITheme.PlaceTopRight(allRt, 34f, 184f, 200f, 64f);
            all.onClick.AddListener(() =>
            {
                bool every = rows.TrueForAll(r => r.on);
                foreach (Row r in rows) r.on = !every;
                Refresh();
            });

            ScrollRect scroll = CreateScroll(br, out RectTransform content);
            UITheme.Stretch((RectTransform)scroll.transform, 30f, 260f, 30f, 260f);
            foreach (BulkUpgrade.Step s in steps)
            {
                Row r = AddRow(content, s);
                rows.Add(r);
                Button rb = r.back.gameObject.AddComponent<Button>();
                rb.transition = Selectable.Transition.None;
                rb.onClick.AddListener(() => { r.on = !r.on; Refresh(); });
            }
        }

        yes.onClick.AddListener(() =>
        {
            List<BulkUpgrade.Step> chosen = new List<BulkUpgrade.Step>();
            foreach (Row r in rows) if (r.on) chosen.Add(r.step);
            if (chosen.Count == 0) return;
            BulkUpgrade.Execute(chosen);
            Object.Destroy(dialog);
            onDone?.Invoke();
            OpenResult(root, chosen);   // ★ 2026-11-19 上がった物を 1 行ずつ（いちばん大きな変化だけ）
        });
        Refresh();
    }

    // ★ 2026-11-19 まとめて強化の後：上がった物を 1 行ずつ。絵・名前・突破の段・いちばん大きな変化（UpgradeDiff.Biggest）
    static void OpenResult(Transform root, List<BulkUpgrade.Step> chosen)
    {
        List<BulkUpgrade.Step> done = new List<BulkUpgrade.Step>();
        foreach (BulkUpgrade.Step s in chosen)
            if (s.target != null && Synthesis.Describe(s.target).level >= s.toLevel) done.Add(s);   // ゴールド・材料が足りず上がらなかった物は出さない
        if (done.Count == 0) return;
        Sound.Play(Sound.UiUpgrade);

        Image dim = UITheme.NewPanel(root, new Color(0.08f, 0.05f, 0.03f, 0.6f), "BulkUpgradeResult", true);
        dim.sprite = null; dim.type = Image.Type.Simple;
        UITheme.Stretch(dim.rectTransform);
        GameObject dialog = dim.gameObject;
        Button dimBtn = dialog.AddComponent<Button>();
        dimBtn.transition = Selectable.Transition.None;
        dimBtn.onClick.AddListener(() => Object.Destroy(dialog));

        Image box = UITheme.NewPanel(dim.rectTransform, UITheme.Panel, "Box", true);
        RectTransform br = box.rectTransform;
        br.anchorMin = br.anchorMax = new Vector2(0.5f, 0.5f);
        br.sizeDelta = new Vector2(900f, Mathf.Min(1400f, 130f + done.Count * (RowHeight + 10f) + 170f));
        Button eat = box.gameObject.AddComponent<Button>();   // 札の中を押しても閉じない
        eat.transition = Selectable.Transition.None;

        TextMeshProUGUI title = UITheme.NewText(br, $"強化　{done.Count}", 44f, UITheme.Text, TextAlignmentOptions.Center, "Title");
        title.fontStyle = FontStyles.Bold;
        UITheme.PlaceTopStretch(title.rectTransform, 30f, 36f, 60f);

        ScrollRect scroll = CreateScroll(br, out RectTransform content);
        UITheme.Stretch((RectTransform)scroll.transform, 30f, 160f, 30f, 120f);
        string gold = UpgradeChangeCard.GoldHex;
        foreach (BulkUpgrade.Step s in done)
        {
            Image row = UITheme.NewPanel(content, UITheme.PanelRaised, "Row");
            LayoutElement le = row.gameObject.AddComponent<LayoutElement>();
            le.preferredHeight = RowHeight;
            RectTransform rr = row.rectTransform;
            Image icon = UITheme.NewPanel(rr, Color.white, "Icon");
            icon.sprite = s.icon; icon.type = Image.Type.Simple; icon.preserveAspect = true; icon.raycastTarget = false;
            if (s.icon == null) icon.color = new Color(1f, 1f, 1f, 0f);
            RectTransform ir = icon.rectTransform;
            ir.anchorMin = ir.anchorMax = new Vector2(0f, 0.5f);
            ir.pivot = new Vector2(0f, 0.5f);
            ir.anchoredPosition = new Vector2(16f, 0f);
            ir.sizeDelta = new Vector2(92f, 92f);
            TextMeshProUGUI name = UITheme.NewText(rr, $"{s.name}　<color={gold}>{LevelCaps.BreakLabel(s.toLevel)}</color>", 30f,
                UITheme.Text, TextAlignmentOptions.Left, "Name");
            name.fontStyle = FontStyles.Bold; name.richText = true;
            name.enableAutoSizing = true; name.fontSizeMin = 18f; name.fontSizeMax = UITheme.Readable(30f);
            UITheme.Stretch(name.rectTransform, 124f, 60f, 16f, 12f);
            TextMeshProUGUI change = UITheme.NewText(rr, UpgradeDiff.Biggest(s.target, s.fromLevel, s.toLevel), 26f,
                ColorUtility.TryParseHtmlString(gold, out Color gc) ? gc : UITheme.Gold, TextAlignmentOptions.Left, "Change");
            change.fontStyle = FontStyles.Bold;
            change.enableAutoSizing = true; change.fontSizeMin = 16f; change.fontSizeMax = UITheme.Readable(26f);
            UITheme.Stretch(change.rectTransform, 124f, 12f, 16f, 62f);
        }

        Button close = UpgradeWorkbench.DialogButton(br, "閉じる", UITheme.Accent, 0.3f);
        close.onClick.AddListener(() => Object.Destroy(dialog));
        RectTransform cr = (RectTransform)close.transform;
        cr.anchorMin = new Vector2(0.3f, 0f); cr.anchorMax = new Vector2(0.7f, 0f);
        cr.anchoredPosition = new Vector2(0f, 30f);
    }

    static Row AddRow(RectTransform content, BulkUpgrade.Step s)
    {
        Image row = UITheme.NewPanel(content, UITheme.PanelRaised, "Row", true);
        LayoutElement le = row.gameObject.AddComponent<LayoutElement>();
        le.preferredHeight = RowHeight;
        RectTransform rr = row.rectTransform;

        // 選んだ印（左）
        TextMeshProUGUI check = UITheme.NewText(rr, "○", 44f, UITheme.Text, TextAlignmentOptions.Center, "Check");
        RectTransform cr = check.rectTransform;
        cr.anchorMin = cr.anchorMax = new Vector2(0f, 0.5f);
        cr.pivot = new Vector2(0f, 0.5f);
        cr.anchoredPosition = new Vector2(8f, 0f);
        cr.sizeDelta = new Vector2(60f, 80f);

        Image icon = UITheme.NewPanel(rr, Color.white, "Icon");
        icon.sprite = s.icon;
        icon.type = Image.Type.Simple;
        icon.preserveAspect = true;
        icon.raycastTarget = false;
        if (s.icon == null) icon.color = new Color(1f, 1f, 1f, 0f);
        RectTransform ir = icon.rectTransform;
        ir.anchorMin = ir.anchorMax = new Vector2(0f, 0.5f);
        ir.pivot = new Vector2(0f, 0.5f);
        ir.anchoredPosition = new Vector2(72f, 0f);
        ir.sizeDelta = new Vector2(92f, 92f);

        TextMeshProUGUI name = UITheme.NewText(rr, $"{s.name}　<color=#2E7D32>Lv{s.fromLevel} → Lv{s.toLevel}</color>", 30f,
            UITheme.Text, TextAlignmentOptions.Left, "Name");
        name.fontStyle = FontStyles.Bold;
        name.raycastTarget = false;
        UITheme.Stretch(name.rectTransform, 180f, 60f, 16f, 12f);

        TextMeshProUGUI mats = UITheme.NewText(rr, $"{s.MaterialsLine}　ゴールド {s.gold:N0}", 24f,
            UITheme.SubText, TextAlignmentOptions.Left, "Materials");
        mats.raycastTarget = false;
        UITheme.Stretch(mats.rectTransform, 180f, 12f, 16f, 62f);

        return new Row { step = s, back = row, check = check };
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
