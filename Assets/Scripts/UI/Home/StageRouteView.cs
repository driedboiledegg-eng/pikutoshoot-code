using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// ★ 2026-11-27 章の道（縦）。大陸の絵と、横に並ぶ依頼書の代わり。
//   上が 1 番、下がボス。左に道と丸い印（金＝倒した・琥珀＝今ここ・暗い＝まだ）、右にステージの札。
//   札を押すと詳細（StageSelectManager.OpenFromRoute）。絵は使わず、Pix・PixIcons だけで描く。
public class StageRouteView : MonoBehaviour
{
    const float RowH = 176f, RailW = 132f;

    class Row
    {
        public StageData stage;
        public RectTransform root, node, cardRect;
        public Image card, nodeImage;
    }

    static StageRouteView live;

    StageSelectManager manager;
    ScrollRect scroll;
    RectTransform content;
    readonly List<Row> rows = new List<Row>();
    RectTransform pulse;
    Image pulseImage;
    int centerOn = -1;

    // 案内が指す行（解放済みで、まだ倒していない最初の札）
    public static RectTransform CurrentRow
    {
        get
        {
            if (live == null || !live.gameObject.activeInHierarchy) return null;
            Row first = null;
            foreach (Row r in live.rows)
            {
                if (first == null) first = r;
                if (StageProgress.IsUnlocked(r.stage) && !StageProgress.IsCleared(r.stage)) return r.cardRect;
            }
            return first != null ? first.cardRect : null;
        }
    }

    public static StageRouteView Show(StageSelectManager manager, RectTransform panel, ContinentData continent, StageData focus, float top)
    {
        Transform old = panel.Find("Route");
        StageRouteView view = old != null ? old.GetComponent<StageRouteView>() : null;
        if (view == null)
        {
            RectTransform rt = HomeKit.Rect(panel, "Route");
            HomeKit.Fill(rt, 16f, top, 16f, 16f);
            view = rt.gameObject.AddComponent<StageRouteView>();
            view.manager = manager;
            Image well = HomeKit.Plate(rt, Pix.Shape.Well, UITheme.Window, "Well");
            HomeKit.Fill(well.rectTransform);
            view.scroll = HomeKit.Scroll(rt, out view.content, 0f, 14, "Scroll");
            HomeKit.Fill((RectTransform)view.scroll.transform, 6f, 6f, 6f, 6f);
        }
        live = view;
        view.Build(continent, focus);
        return view;
    }

    void OnDestroy() { if (live == this) live = null; }

    void Build(ContinentData continent, StageData focus)
    {
        HomeKit.Clear(content);
        rows.Clear();
        pulse = null; pulseImage = null;

        List<Transform> nodes = new List<Transform>();
        int n = continent.stages.Count;
        for (int i = 0; i < n; i++)
        {
            StageData stage = continent.stages[i];
            if (stage == null) continue;
            StageData next = null;
            for (int k = i + 1; k < n && next == null; k++) next = continent.stages[k];
            Row row = MakeRow(continent, stage, i + 1, rows.Count == 0, next);
            rows.Add(row);
            nodes.Add(row.node);
        }
        UiFx.Stagger(nodes, 0.03f, 0.05f);
        Focus(focus);
    }

    Row MakeRow(ContinentData continent, StageData stage, int number, bool first, StageData next)
    {
        bool unlocked = StageProgress.IsUnlocked(stage);
        bool cleared = StageProgress.IsCleared(stage);
        bool now = unlocked && !cleared;
        bool boss = StageSelectManager.IsBossStage(stage);

        Row row = new Row { stage = stage };
        row.root = HomeKit.Rect(content, "Stage_" + stage.stageName);
        HomeKit.Size(row.root, -1f, RowH);

        // 道（上半分＝ここまで来たか、下半分＝次へ行けるか）
        if (!first) Rail(row.root, true, unlocked ? UITheme.Gold : UITheme.Line);
        if (next != null) Rail(row.root, false, StageProgress.IsUnlocked(next) ? UITheme.Gold : UITheme.Line);

        // 丸い印
        float size = boss ? 104f : 80f;
        if (now)
        {
            pulseImage = HomeKit.Dot(row.root, UITheme.Accent, size, "Pulse");
            pulse = pulseImage.rectTransform;
            PlaceNode(pulse, size);
        }
        Image rim = HomeKit.Dot(row.root, UITheme.Background, size + 14f, "NodeRim");
        PlaceNode(rim.rectTransform, size + 14f);
        Color nodeColor = cleared ? UITheme.Gold : now ? UITheme.Accent : UITheme.PanelSunken;
        row.nodeImage = HomeKit.Dot(row.root, nodeColor, size, "Node");
        row.node = row.nodeImage.rectTransform;
        PlaceNode(row.node, size);
        Color onNode = unlocked ? UITheme.DarkText : UITheme.Dim;
        if (boss)
        {
            Image skull = HomeKit.Picture(row.node, PixIcons.Get("skull"), "Boss");
            skull.color = onNode;
            HomeKit.Center(skull.rectTransform, 60f, 60f);
        }
        else
        {
            TextMeshProUGUI num = HomeKit.Text(row.node, number.ToString(), 40f, onNode, TextAlignmentOptions.Center, "Number", true);
            HomeKit.Fill(num.rectTransform);
        }

        // 札
        Pix.Shape shape = !unlocked ? Pix.Shape.Well : now ? Pix.Shape.Raised : Pix.Shape.Frame;
        Color tint = !unlocked ? UITheme.PanelSunken : now ? UITheme.PanelRaised : UITheme.Panel;
        row.card = HomeKit.Plate(row.root, shape, tint, "Card_" + stage.stageName, true);
        row.cardRect = row.card.rectTransform;
        HomeKit.Fill(row.cardRect, RailW, 8f, 10f, 8f);
        if (now) HomeKit.Outline(row.card.transform, UITheme.Gold, "Now", true);

        Button button = row.card.gameObject.AddComponent<Button>();
        button.targetGraphic = row.card;
        button.transition = Selectable.Transition.None;
        ButtonPress.Add(row.card.gameObject);
        RectTransform cardRect = row.cardRect;
        button.onClick.AddListener(() =>
        {
            if (!StageProgress.IsUnlocked(stage)) { UiFx.Shake(cardRect, 8f, 0.2f); return; }
            Sound.Play(Sound.UiTap, 0.6f);
            if (manager != null) manager.OpenFromRoute(stage);
        });

        // 絵（景色）
        Image well = HomeKit.Plate(row.card.transform, Pix.Shape.Well, UITheme.FillSunken, "Thumb");
        HomeKit.TL(well.rectTransform, 16f, 16f, 164f, 128f);
        Image picture = HomeKit.Picture(well.transform, stage.stageImage, "Picture");
        HomeKit.Fill(picture.rectTransform, 6f, 6f, 6f, 6f);
        picture.preserveAspect = false;
        if (!unlocked) picture.color = new Color(0.30f, 0.33f, 0.45f, 1f);

        // 番号と名前
        string tag = continent.continentNumber + "-" + number + (boss ? "　BOSS" : "");
        TextMeshProUGUI small = HomeKit.Text(row.card.transform, tag, 26f,
            boss && unlocked ? UITheme.Danger : unlocked ? UITheme.SubText : UITheme.Dim, TextAlignmentOptions.Left, "Tag", boss);
        HomeKit.Top(small.rectTransform, 26f, 32f, 198f, 96f);
        TextMeshProUGUI name = HomeKit.Text(row.card.transform, stage.stageName, 40f,
            unlocked ? UITheme.Text : UITheme.Dim, TextAlignmentOptions.Left, "Name", true);
        HomeKit.Top(name.rectTransform, 64f, 60f, 198f, 96f);
        name.enableAutoSizing = true; name.fontSizeMax = 40f; name.fontSizeMin = 24f;

        // 右の印（進める／済み／まだ）
        string iconName = !unlocked ? "lock" : cleared ? "check" : "right";
        Image icon = HomeKit.Picture(row.card.transform, PixIcons.Get(iconName), "State");
        icon.color = !unlocked ? UITheme.Dim : cleared ? UITheme.Good : UITheme.Accent;
        RectTransform irt = icon.rectTransform;
        irt.anchorMin = irt.anchorMax = new Vector2(1f, 0.5f);
        irt.pivot = new Vector2(1f, 0.5f);
        irt.sizeDelta = new Vector2(56f, 56f);
        irt.anchoredPosition = new Vector2(-24f, 0f);
        return row;
    }

    static void Rail(RectTransform row, bool upper, Color color)
    {
        Image img = HomeKit.Flat(row, color, upper ? "RailUp" : "RailDown");
        RectTransform rt = img.rectTransform;
        rt.anchorMin = new Vector2(0f, upper ? 0.5f : 0f);
        rt.anchorMax = new Vector2(0f, upper ? 1f : 0.5f);
        rt.offsetMin = new Vector2(RailW * 0.5f - 5f, 0f);
        rt.offsetMax = new Vector2(RailW * 0.5f + 5f, 0f);
    }

    static void PlaceNode(RectTransform rt, float size)
    {
        rt.anchorMin = rt.anchorMax = new Vector2(0f, 0.5f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = new Vector2(size, size);
        rt.anchoredPosition = new Vector2(RailW * 0.5f, 0f);
    }

    Row Find(StageData stage)
    {
        foreach (Row r in rows) if (r.stage == stage) return r;
        return null;
    }

    // その行を真ん中へ（画面が開いて大きさが決まってから送る）
    public void Focus(StageData stage)
    {
        for (int i = 0; i < rows.Count; i++)
            if (rows[i].stage == stage) { centerOn = i; return; }
    }

    void LateUpdate()
    {
        if (centerOn < 0 || scroll == null || scroll.viewport == null) return;
        float view = scroll.viewport.rect.height;
        if (view <= 1f) return;
        float total = 28f + rows.Count * RowH;
        float y = 14f + centerOn * RowH + RowH * 0.5f - view * 0.5f;
        scroll.StopMovement();
        content.anchoredPosition = new Vector2(content.anchoredPosition.x, Mathf.Clamp(y, 0f, Mathf.Max(0f, total - view)));
        centerOn = -1;
    }

    void Update()
    {
        if (pulse == null) return;
        float t = Mathf.Repeat(Time.unscaledTime, 1.5f) / 1.5f;
        float s = 1f + 0.5f * t;
        pulse.localScale = new Vector3(s, s, 1f);
        Color c = UITheme.Accent; c.a = 0.65f * (1f - t);
        pulseImage.color = c;
    }

    // 倒した時：印が弾んで、札が光る
    public void PlayClear(StageData stage)
    {
        Row r = Find(stage);
        if (r == null) return;
        Focus(stage);
        UiFx.Punch(r.node, 0.35f, 0.3f);
        UiFx.Flash(r.nodeImage, Color.white, 0.4f);
        UiFx.Flash(r.card, UITheme.Gold, 0.4f);
    }

    // 行けるようになった時：印が現れて、札が光る
    public void PlayUnlock(StageData stage)
    {
        Row r = Find(stage);
        if (r == null) return;
        Focus(stage);
        UiFx.Pop(r.node, 0.2f, 0.35f);
        UiFx.Flash(r.nodeImage, Color.white, 0.5f);
        UiFx.Flash(r.card, Color.white, 0.5f);
    }
}
