using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections;
using System.Collections.Generic;

// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
// ★ 強化した直後の札（2026-11-19。docs/ADVICE_SESSION_FEEDBACK.md §7 の B・C）
//   変わった所だけを行で出す（UpgradeDiff）。行は 1 つずつ出て、数字は前の値から数え上がり、差の札が弾む。
//   押すと演出を飛ばす。下は「詳細」（その物の詳細を開く）と「閉じる」。
//   前は強化のたびに詳細の画面が全部開いていた（どこが変わったかを探さないといけなかった）
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
public class UpgradeChangeCard : MonoBehaviour
{
    public static UpgradeChangeCard Current { get; private set; }
    public const string GoldHex = "#F2C14E";   // 暗い板の上の金（UITheme.Gold と同じ）
    const int MaxRows = 10;
    const float RowH = 84f, RowGap = 8f, HeadH = 190f, FootH = 150f;

    class RowView
    {
        public UpgradeDiff.Row row;
        public RectTransform rt;
        public Vector2 home;
        public CanvasGroup group;
        public TextMeshProUGUI after;
        public RectTransform chip;
    }

    readonly List<RowView> views = new List<RowView>();
    bool skip, done;

    //   ★ 2026-12-15 onEquip を渡すと「装備する」も出す（付けていない物を強化した時。開発者「詳細・閉じるの他に装備するボタンがあってもいい」）
    public static void Open(Transform root, object item, int fromLv, int toLv, System.Action onDetail, System.Action onEquip = null)
    {
        Close();
        if (root == null || item == null) return;
        Image dim = UITheme.NewPanel(root, HomeKit.Dim, "UpgradeChangeCard", true);
        dim.sprite = null; dim.type = Image.Type.Simple;
        UITheme.Stretch(dim.rectTransform);
        Current = dim.gameObject.AddComponent<UpgradeChangeCard>();
        Button dimBtn = dim.gameObject.AddComponent<Button>();
        dimBtn.transition = Selectable.Transition.None;
        dimBtn.onClick.AddListener(() => { if (Current != null) Current.Tap(true); });
        Current.Build(dim.rectTransform, item, fromLv, toLv, onDetail, onEquip);
    }

    public static void Close()
    {
        if (Current != null) Destroy(Current.gameObject);
        Current = null;
    }
    void OnDestroy() { if (Current == this) Current = null; }

    // 演出の途中は飛ばす。終わっていて、札の外を押したなら閉じる
    void Tap(bool outside)
    {
        if (!done) skip = true;
        else if (outside) Close();
    }

    void Build(RectTransform root, object item, int fromLv, int toLv, System.Action onDetail, System.Action onEquip)
    {
        List<UpgradeDiff.Row> rows = UpgradeDiff.Rows(item, fromLv, toLv);
        int more = Mathf.Max(0, rows.Count - MaxRows);
        int n = Mathf.Min(rows.Count, MaxRows);
        var info = Synthesis.Describe(item);

        Image panel = UITheme.NewPanel(root, UITheme.Panel, "Box", true);
        RectTransform box = panel.rectTransform;
        box.anchorMin = box.anchorMax = new Vector2(0.5f, 0.5f);
        box.sizeDelta = new Vector2(860f, HeadH + n * (RowH + RowGap) + (more > 0 ? 44f : 0f) + 16f + FootH);
        Button eat = panel.gameObject.AddComponent<Button>();
        eat.transition = Selectable.Transition.None;
        eat.onClick.AddListener(() => Tap(false));

        // 頭：絵・名前・突破の段
        Image icon = UITheme.NewPanel(box, Color.white, "Icon");
        icon.sprite = info.icon; icon.type = Image.Type.Simple; icon.preserveAspect = true; icon.raycastTarget = false;
        if (info.icon == null) icon.color = new Color(1f, 1f, 1f, 0f);
        UITheme.PlaceTopLeft(icon.rectTransform, 44f, 36f, 116f, 116f);
        TextMeshProUGUI name = UITheme.NewText(box, info.name, 38f, UITheme.Text, TextAlignmentOptions.MidlineLeft, "Name");
        name.fontStyle = FontStyles.Bold;
        name.enableAutoSizing = true; name.fontSizeMin = 22f; name.fontSizeMax = 38f;
        Place(name.rectTransform, 184f, 36f, 40f, 58f);
        TextMeshProUGUI step = UITheme.NewText(box, $"{LevelCaps.BreakLabel(fromLv)} ＞ <color={GoldHex}>{LevelCaps.BreakLabel(toLv)}</color>", 34f,
            UITheme.SubText, TextAlignmentOptions.MidlineLeft, "Step");
        step.fontStyle = FontStyles.Bold; step.richText = true;
        Place(step.rectTransform, 184f, 96f, 40f, 54f);

        for (int i = 0; i < n; i++) views.Add(MakeRow(box, rows[i], HeadH + i * (RowH + RowGap)));
        if (more > 0)
        {
            TextMeshProUGUI m = UITheme.NewText(box, $"ほか {more}", 24f, UITheme.SubText, TextAlignmentOptions.Center, "More");
            Place(m.rectTransform, 40f, HeadH + n * (RowH + RowGap), 40f, 40f);
        }

        Button detail = UpgradeWorkbench.DialogButton(box, "詳細", UITheme.PanelRaised, 0.06f);
        detail.onClick.AddListener(() => { Close(); onDetail?.Invoke(); });
        Button close = UpgradeWorkbench.DialogButton(box, "閉じる", onEquip != null ? UITheme.PanelRaised : UITheme.Accent, 0.54f);
        close.onClick.AddListener(Close);
        Anchor(detail, FootH); Anchor(close, FootH);
        if (onEquip != null)   // 3 つ並べる：詳細・閉じる・装備する（装備するを目立たせる）
        {
            Button equip = UpgradeWorkbench.DialogButton(box, "装備する", UITheme.Accent, 0f);
            equip.onClick.AddListener(() => { Close(); onEquip(); });
            Anchor(equip, FootH);
            Third(detail, 0); Third(close, 1); Third(equip, 2);
        }

        StartCoroutine(Play());
    }

    // 3 つ並べる時の横の位置（幅の 3 等分。少し間をあける）
    static void Third(Button b, int i)
    {
        RectTransform rt = (RectTransform)b.transform;
        float x0 = 0.04f + i * 0.31f;
        rt.anchorMin = new Vector2(x0, 0f); rt.anchorMax = new Vector2(x0 + 0.29f, 0f);
        rt.offsetMin = new Vector2(0f, rt.offsetMin.y); rt.offsetMax = new Vector2(0f, rt.offsetMax.y);
    }

    // 下のボタンは札の高さが変わっても同じ所（下から 30）に置く
    static void Anchor(Button b, float foot)
    {
        RectTransform rt = (RectTransform)b.transform;
        rt.anchorMin = new Vector2(rt.anchorMin.x, 0f); rt.anchorMax = new Vector2(rt.anchorMax.x, 0f);
        rt.anchoredPosition = new Vector2(rt.anchoredPosition.x, 30f);
    }

    RowView MakeRow(RectTransform box, UpgradeDiff.Row row, float top)
    {
        Image bg = UITheme.NewPanel(box, UITheme.PanelRaised, "Row");
        RectTransform rt = bg.rectTransform;
        Place(rt, 40f, top, 40f, RowH);
        var v = new RowView { row = row, rt = rt, home = rt.anchoredPosition };
        v.group = bg.gameObject.AddComponent<CanvasGroup>();
        v.group.alpha = 0f; v.group.blocksRaycasts = false;

        TextMeshProUGUI label = UITheme.NewText(rt, row.label, 26f, UITheme.SubText, TextAlignmentOptions.MidlineLeft, "Label");
        label.enableAutoSizing = true; label.fontSizeMin = 16f; label.fontSizeMax = UITheme.Readable(26f);
        Span(label.rectTransform, 0f, 0.30f, 22f, 4f);

        bool chip = row.isNew || !string.IsNullOrEmpty(row.delta);
        float right = chip ? 0.79f : 0.98f;
        if (row.isNew)
        {
            v.after = UITheme.NewText(rt, row.after, 32f, UITheme.Text, TextAlignmentOptions.MidlineLeft, "After");
            Span(v.after.rectTransform, 0.30f, right, 8f, 4f);
        }
        else
        {
            TextMeshProUGUI before = UITheme.NewText(rt, row.before, 26f, UITheme.SubText, TextAlignmentOptions.MidlineRight, "Before");
            before.enableAutoSizing = true; before.fontSizeMin = 14f; before.fontSizeMax = UITheme.Readable(26f);
            Span(before.rectTransform, 0.30f, 0.47f, 4f, 4f);
            TextMeshProUGUI arrow = UITheme.NewText(rt, "＞", 24f, UITheme.SubText, TextAlignmentOptions.Center, "Arrow");
            Span(arrow.rectTransform, 0.47f, 0.54f, 0f, 0f);
            v.after = UITheme.NewText(rt, row.At(0f), 40f, UITheme.Text, TextAlignmentOptions.MidlineLeft, "After");
            Span(v.after.rectTransform, 0.54f, right, 4f, 4f);
        }
        v.after.fontStyle = FontStyles.Bold;
        v.after.enableAutoSizing = true; v.after.fontSizeMin = 16f; v.after.fontSizeMax = row.isNew ? 32f : 40f;

        if (chip)
        {
            Image c = UITheme.NewPanel(rt, row.isNew ? UITheme.Accent : UITheme.Gold, "Chip");
            v.chip = c.rectTransform;
            v.chip.anchorMin = new Vector2(0.80f, 0.5f); v.chip.anchorMax = new Vector2(0.98f, 0.5f);
            v.chip.pivot = new Vector2(0.5f, 0.5f);
            v.chip.offsetMin = v.chip.offsetMax = Vector2.zero;
            v.chip.sizeDelta = new Vector2(0f, 52f);
            TextMeshProUGUI ct = UITheme.NewText(v.chip, row.isNew ? "NEW" : row.delta, 26f, UITheme.DarkText, TextAlignmentOptions.Center, "Delta");
            ct.fontStyle = FontStyles.Bold;
            ct.enableAutoSizing = true; ct.fontSizeMin = 14f; ct.fontSizeMax = UITheme.Readable(26f);
            UITheme.Stretch(ct.rectTransform, 6f, 0f, 6f, 0f);
            v.chip.localScale = Vector3.zero;
        }
        return v;
    }

    // 上から top の所に、左右の余白と高さで置く
    static void Place(RectTransform rt, float left, float top, float right, float height)
    {
        rt.anchorMin = new Vector2(0f, 1f); rt.anchorMax = new Vector2(1f, 1f);
        rt.pivot = new Vector2(0.5f, 1f);
        rt.offsetMin = new Vector2(left, -top - height);
        rt.offsetMax = new Vector2(-right, -top);
    }

    // 行の中で、横の割合 x0〜x1 に置く
    static void Span(RectTransform rt, float x0, float x1, float padL, float padR)
    {
        rt.anchorMin = new Vector2(x0, 0f); rt.anchorMax = new Vector2(x1, 1f);
        rt.offsetMin = new Vector2(padL, 0f); rt.offsetMax = new Vector2(-padR, 0f);
    }

    IEnumerator Play()
    {
        yield return null;
        foreach (RowView v in views)
        {
            if (!skip) Sound.Play(Sound.UiTap);
            // 行が右から入ってくる
            for (float t = 0f; t < 0.14f && !skip; t += Time.unscaledDeltaTime)
            {
                float k = t / 0.14f;
                v.group.alpha = k;
                v.rt.anchoredPosition = v.home + new Vector2((1f - k) * 36f, 0f);
                yield return null;
            }
            v.group.alpha = 1f;
            v.rt.anchoredPosition = v.home;
            // 数字が前の値から数え上がる
            if (v.row.count)
                for (float t = 0f; t < 0.35f && !skip; t += Time.unscaledDeltaTime)
                {
                    float k = t / 0.35f;
                    v.after.text = v.row.At(1f - (1f - k) * (1f - k));
                    yield return null;
                }
            v.after.text = v.row.after;
            // 差の札が弾んで出る
            if (v.chip != null)
            {
                for (float t = 0f; t < 0.2f && !skip; t += Time.unscaledDeltaTime)
                {
                    float k = t / 0.2f;
                    v.chip.localScale = Vector3.one * (k + 0.35f * Mathf.Sin(k * Mathf.PI));
                    yield return null;
                }
                v.chip.localScale = Vector3.one;
            }
            if (!skip) yield return new WaitForSecondsRealtime(0.05f);
        }
        done = true;
    }
}
