using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections.Generic;

// ★ 合成の材料を自分で選ぶ画面（2026-10-22）
//   ・材料にできる同じ物（装備中・ロック・お気に入り以外）を並べ、押して選ぶ（必要な数まで）
//   ・足りない分はスキルのかけらで埋める（下に必要なかけらを出す）
//   ・レベル2以上の物を材料に選んでいる時は、合成する前に確認を出す
public class SynthesisPicker : MonoBehaviour
{
    Synthesis.Plan plan;
    System.Action onDone;
    TextMeshProUGUI status, goldLine;
    Button confirm;
    readonly Dictionary<object, Image> marks = new Dictionary<object, Image>();
    GameObject confirmDialog;

    // 開く。合成できたら onDone を呼ぶ（詳細の画面を描き直すため）
    public static void Open(Component from, Synthesis.Plan plan, System.Action onDone)
    {
        if (from == null || plan == null || plan.isMax) return;
        Canvas canvas = from.GetComponentInParent<Canvas>();
        if (canvas == null) return;
        plan.materials.Clear();
        plan.Recalc();

        RectTransform root = UITheme.NewRect("SynthesisPicker", canvas.rootCanvas.transform);
        UITheme.Stretch(root);
        SynthesisPicker p = root.gameObject.AddComponent<SynthesisPicker>();
        p.plan = plan;
        p.onDone = onDone;
        p.Build(root);
    }

    void Build(RectTransform root)
    {
        // 後ろを暗くして、押しても下の画面が反応しないように
        Image dim = UITheme.NewPanel(root, new Color(0.08f, 0.05f, 0.03f, 0.6f), "Dim", true);
        dim.sprite = null; dim.type = Image.Type.Simple;
        UITheme.Stretch(dim.rectTransform);

        Image sheet = UITheme.NewPanel(root, UITheme.Panel, "Sheet", true);
        RectTransform sr = sheet.rectTransform;
        sr.anchorMin = new Vector2(0.04f, 0.12f); sr.anchorMax = new Vector2(0.96f, 0.88f);
        sr.offsetMin = sr.offsetMax = Vector2.zero;

        var info = Synthesis.Describe(plan.target);
        TextMeshProUGUI title = UITheme.NewText(sr, "強化の材料を選ぶ", 44f, UITheme.Text, TextAlignmentOptions.Center, "Title");
        UITheme.PlaceTopStretch(title.rectTransform, 30f, 40f, 60f);
        TextMeshProUGUI sub = UITheme.NewText(sr, $"{info.name}　Lv{info.level} → Lv{info.level + 1}　（同じ物が{plan.need}個いる）",
            28f, UITheme.SubText, TextAlignmentOptions.Center, "Sub");
        UITheme.PlaceTopStretch(sub.rectTransform, 30f, 104f, 40f);

        // 候補の一覧
        RectTransform listArea = UITheme.NewRect("List", sr);
        listArea.anchorMin = new Vector2(0f, 0f); listArea.anchorMax = new Vector2(1f, 1f);
        listArea.offsetMin = new Vector2(40f, 300f); listArea.offsetMax = new Vector2(-40f, -160f);
        Image listBack = UITheme.NewPanel(listArea, UITheme.PanelSunken, "Back");
        UITheme.Stretch(listBack.rectTransform);

        ScrollRect scroll = listArea.gameObject.AddComponent<ScrollRect>();
        scroll.horizontal = false;
        RectTransform viewport = UITheme.NewRect("Viewport", listArea);
        UITheme.Stretch(viewport, 14f, 14f, 14f, 14f);
        viewport.gameObject.AddComponent<RectMask2D>();
        RectTransform content = UITheme.NewRect("Content", viewport);
        content.anchorMin = new Vector2(0f, 1f); content.anchorMax = new Vector2(1f, 1f);
        content.pivot = new Vector2(0.5f, 1f);
        GridLayoutGroup grid = content.gameObject.AddComponent<GridLayoutGroup>();
        grid.cellSize = new Vector2(190f, 297f);   // カードの枠の絵の縦横（2026-10-23）
        grid.spacing = new Vector2(14f, 14f);
        grid.padding = new RectOffset(8, 8, 8, 8);
        content.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
        scroll.viewport = viewport;
        scroll.content = content;

        if (plan.candidates.Count == 0)
        {
            TextMeshProUGUI none = UITheme.NewText(listArea, "材料にできる同じ物がありません\n（装備中・ロック・お気に入りの物は使えません）\n足りない分はスキルのかけらで強化できます",
                26f, UITheme.SubText, TextAlignmentOptions.Center, "None");
            UITheme.Stretch(none.rectTransform, 20f, 20f, 20f, 20f);
        }
        foreach (object c in plan.candidates) AddCard(content, c);

        // 下：選んだ数・かけら・ゴールド、ボタン
        status = UITheme.NewText(sr, "", 26f, UITheme.Text, TextAlignmentOptions.Center, "Status");
        status.enableAutoSizing = true; status.fontSizeMin = 16f; status.fontSizeMax = UITheme.Readable(26f);
        UITheme.PlaceBottomStretch(status.rectTransform, 30f, 226f, 50f);
        goldLine = UITheme.NewText(sr, "", 24f, UITheme.SubText, TextAlignmentOptions.Center, "Gold");
        UITheme.PlaceBottomStretch(goldLine.rectTransform, 30f, 186f, 40f);

        Button cancel = NewButton(sr, "やめる", UITheme.PanelRaised, new Vector2(0.06f, 0.03f), new Vector2(0.46f, 0.03f));
        cancel.onClick.AddListener(Close);
        confirm = NewButton(sr, "強化する", UITheme.Accent, new Vector2(0.54f, 0.03f), new Vector2(0.94f, 0.03f));
        confirm.onClick.AddListener(OnConfirm);

        Refresh();
    }

    Button NewButton(RectTransform parent, string label, Color color, Vector2 min, Vector2 max)
    {
        Image bg = UITheme.NewPanel(parent, color, label, true);
        RectTransform r = bg.rectTransform;
        r.anchorMin = min; r.anchorMax = new Vector2(max.x, min.y);
        r.pivot = new Vector2(0.5f, 0f);
        r.offsetMin = new Vector2(0f, 0f); r.offsetMax = new Vector2(0f, 0f);
        r.sizeDelta = new Vector2(0f, 110f);
        UITheme.NewText(r, label, 34f, UITheme.Text, TextAlignmentOptions.Center, "Label");
        Button b = bg.gameObject.AddComponent<Button>();
        UITheme.StyleButton(b, color, UITheme.Text, 34f, label);
        return b;
    }

    void AddCard(RectTransform content, object item)
    {
        var info = Synthesis.Describe(item);
        Image card = UITheme.NewPanel(content, ItemCardView.RarityTint(info.rarity), "Card", true);
        card.sprite = PaperSprites.Tag; card.type = Image.Type.Sliced;

        Image icon = UITheme.NewPanel(card.rectTransform, Color.white, "Icon");
        icon.sprite = info.icon; icon.type = Image.Type.Simple; icon.preserveAspect = true;
        icon.enabled = info.icon != null;
        RectTransform ir = icon.rectTransform;
        ir.anchorMin = new Vector2(0.12f, 0.3f); ir.anchorMax = new Vector2(0.88f, 0.92f);
        ir.offsetMin = ir.offsetMax = Vector2.zero;

        // レベル（2以上は目立たせる：合成で消えるのがもったいない物）
        TextMeshProUGUI lv = UITheme.NewText(card.rectTransform, $"Lv{info.level}", 28f,
            info.level >= 2 ? UITheme.Danger : UITheme.Text, TextAlignmentOptions.Center, "Level");
        lv.rectTransform.anchorMin = new Vector2(0f, 0.04f); lv.rectTransform.anchorMax = new Vector2(1f, 0.26f);
        lv.rectTransform.offsetMin = lv.rectTransform.offsetMax = Vector2.zero;

        // 選んだ印（赤い判子「材料」）
        Image mark = UITheme.NewPanel(card.rectTransform, new Color(UITheme.Accent.r, UITheme.Accent.g, UITheme.Accent.b, 0.85f), "Mark");
        mark.sprite = PaperSprites.Tag; mark.type = Image.Type.Sliced;
        RectTransform mr = mark.rectTransform;
        mr.anchorMin = mr.anchorMax = new Vector2(0.5f, 0.6f);
        mr.sizeDelta = new Vector2(130f, 56f);
        mr.localRotation = Quaternion.Euler(0f, 0f, 12f);
        TextMeshProUGUI ml = UITheme.NewText(mr, "材料", 30f, UITheme.LightText, TextAlignmentOptions.Center, "Label");
        UITheme.Stretch(ml.rectTransform);
        mark.gameObject.SetActive(false);
        marks[item] = mark;

        Button b = card.gameObject.AddComponent<Button>();
        b.transition = Selectable.Transition.ColorTint;
        b.onClick.AddListener(() => Toggle(item));
    }

    void Toggle(object item)
    {
        if (plan.materials.Contains(item)) plan.materials.Remove(item);
        else if (plan.materials.Count < plan.need) plan.materials.Add(item);
        Refresh();
    }

    void Refresh()
    {
        plan.Recalc();
        foreach (var kv in marks) kv.Value.gameObject.SetActive(plan.materials.Contains(kv.Key));
        status.text = plan.ChosenLine;
        status.color = plan.enoughShards && plan.hasRequiredCopy ? UITheme.Text : UITheme.Danger;
        int gold = GameManager.Instance != null ? GameManager.Instance.gold : 0;
        goldLine.text = $"ゴールド　{plan.gold:N0}（所持 {gold:N0}）" + (plan.enoughGold ? "" : "　足りません");
        goldLine.color = plan.enoughGold ? UITheme.SubText : UITheme.Danger;
        confirm.interactable = plan.CanUpgrade;
    }

    void OnConfirm()
    {
        if (!plan.CanUpgrade) return;
        // ★ レベル2以上の物を材料にする時は、本当によいか確かめる
        List<string> leveled = new List<string>();
        foreach (object m in plan.materials)
        {
            var info = Synthesis.Describe(m);
            if (info.level >= 2) leveled.Add($"Lv{info.level} {info.name}");
        }
        if (leveled.Count > 0) { ShowConfirm(leveled); return; }
        DoSynthesis();
    }

    void ShowConfirm(List<string> leveled)
    {
        if (confirmDialog != null) Destroy(confirmDialog);
        RectTransform root = (RectTransform)transform;
        Image dim = UITheme.NewPanel(root, new Color(0.08f, 0.05f, 0.03f, 0.55f), "ConfirmDim", true);
        dim.sprite = null; dim.type = Image.Type.Simple;
        UITheme.Stretch(dim.rectTransform);
        confirmDialog = dim.gameObject;

        Image box = UITheme.NewPanel(dim.rectTransform, UITheme.Panel, "Box", true);
        RectTransform br = box.rectTransform;
        br.anchorMin = br.anchorMax = new Vector2(0.5f, 0.5f);
        br.sizeDelta = new Vector2(820f, 560f);
        TextMeshProUGUI t = UITheme.NewText(br, "レベルを上げた物が材料に入っています", 34f, UITheme.Danger, TextAlignmentOptions.Center, "Title");
        UITheme.PlaceTopStretch(t.rectTransform, 30f, 40f, 50f);
        TextMeshProUGUI body = UITheme.NewText(br, string.Join("\n", leveled) + "\n\n強化すると消えてしまいます。よろしいですか？",
            28f, UITheme.Text, TextAlignmentOptions.Center, "Body");
        body.enableAutoSizing = true; body.fontSizeMin = 16f; body.fontSizeMax = UITheme.Readable(28f);
        UITheme.Stretch(body.rectTransform, 40f, 160f, 40f, 110f);

        Button no = NewButton(br, "やめる", UITheme.PanelRaised, new Vector2(0.06f, 0.06f), new Vector2(0.46f, 0.06f));
        no.onClick.AddListener(() => { Destroy(confirmDialog); confirmDialog = null; });
        Button yes = NewButton(br, "材料にする", UITheme.Accent, new Vector2(0.54f, 0.06f), new Vector2(0.94f, 0.06f));
        yes.onClick.AddListener(() => { Destroy(confirmDialog); confirmDialog = null; DoSynthesis(); });
    }

    void DoSynthesis()
    {
        if (Synthesis.Execute(plan))
        {
            if (SaveManager.Instance != null) SaveManager.Instance.Save();
            onDone?.Invoke();
            Close();
        }
        else Refresh();
    }

    void Close() => Destroy(gameObject);
}
