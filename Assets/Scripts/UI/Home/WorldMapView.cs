using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
// ★ 世界（章を選ぶ画面）
//
// ★ 2026-11-27 作り直し：世界地図の絵・輪のカーソル・左右の矢印をやめ、章の一覧にした。
//   ・1 行＝1 章：番号の丸・名前・進み具合の棒（n/12）・制覇の王冠。まだ行けない章は「？？？」と錠
//   ・行を押すと選ぶ（金の縁）。選んだ行をもう一度押すか、下の「この章へ」で決める
//   ・決めると、その章のステージ選択（縦の道）へ切り替わる
// 絵は使わず、全部コードで描く（Pix・PixIcons・HomeKit）。
// 案内（FeatureGuide）が使う Selected・NextButton・DecideButton・HasNext は前と同じ意味で残してある。
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
public class WorldMapView : MonoBehaviour
{
    const float RowH = 156f;

    List<ContinentData> continents;
    System.Action<int> onDecide;
    int selected;
    int current;
    bool busy;

    Button decideButton;
    readonly List<RectTransform> rowRects = new List<RectTransform>();
    readonly List<Image> rowEdges = new List<Image>();

    // 案内が使う：今選んでいる章、次に行ける章の行、「この章へ」の場所、先に行ける章があるか
    public int Selected => selected;
    public RectTransform NextButton
    {
        get
        {
            for (int i = selected + 1; i < continents.Count && i < rowRects.Count; i++)
                if (ContinentData.IsUnlocked(continents, i)) return rowRects[i];
            return null;
        }
    }
    public RectTransform DecideButton => decideButton != null ? (RectTransform)decideButton.transform : null;
    public bool HasNext
    {
        get
        {
            for (int i = selected + 1; i < continents.Count; i++)
                if (ContinentData.IsUnlocked(continents, i)) return true;
            return false;
        }
    }

    // ━━━ 開く ━━━
    //   canvasRoot：画面全体を覆うために使うキャンバス
    //   onDecide：章を決めた時に、その章の番号（一覧の位置）を受け取る
    public static WorldMapView Open(Transform canvasRoot, List<ContinentData> continents,
                                    int currentIndex, System.Action<int> onDecide)
    {
        RectTransform rt = HomeKit.Rect(canvasRoot, "WorldMapView");
        HomeKit.Fill(rt);
        rt.SetAsLastSibling();

        WorldMapView view = rt.gameObject.AddComponent<WorldMapView>();
        view.continents = continents;
        view.onDecide = onDecide;
        view.selected = Mathf.Clamp(currentIndex, 0, Mathf.Max(0, continents.Count - 1));
        view.current = view.selected;
        view.Build();
        UiFx.FadeIn(rt.gameObject, 0.18f);
        return view;
    }

    static int Cleared(ContinentData c)
    {
        int n = 0;
        if (c != null && c.stages != null)
            foreach (StageData st in c.stages) if (st != null && StageProgress.IsCleared(st)) n++;
        return n;
    }

    bool CanSelect(int i) => i >= 0 && i < continents.Count && continents[i] != null && ContinentData.IsUnlocked(continents, i);
    bool CanDecide(int i) => CanSelect(i) && continents[i].stages != null && continents[i].stages.Count > 0;

    // ━━━ 組み立て ━━━
    void Build()
    {
        RectTransform root = (RectTransform)transform;

        // 奥：夜空（後ろの画面を押せないように指を受ける）
        Image back = HomeKit.Flat(root, UITheme.Background, "Back", true);
        HomeKit.Fill(back.rectTransform);
        Image sky = HomeKit.Picture(root, Pix.Backdrop(Pix.Sky.Home), "Sky");
        sky.preserveAspect = false;
        HomeKit.Fill(sky.rectTransform);

        // 切り欠きの分だけ下げる
        Canvas canvas = GetComponentInParent<Canvas>();
        float scale = canvas != null && canvas.rootCanvas.scaleFactor > 0f ? canvas.rootCanvas.scaleFactor : 1f;
        float safeTop = Mathf.Max(0f, (Screen.height - Screen.safeArea.yMax) / scale);
        float safeBottom = Mathf.Max(0f, Screen.safeArea.yMin / scale);
        RectTransform safe = HomeKit.Rect(root, "Safe");
        HomeKit.Fill(safe, 0f, safeTop, 0f, safeBottom);

        HomeKit.Frame frame = HomeKit.MakeFrame(safe, "世界", () => Close(), true, "Frame");

        int done = 0;
        foreach (ContinentData c in continents) if (c != null && c.IsCleared) done++;
        frame.sub.text = done + "/" + continents.Count;
        frame.sub.fontSize = 30f;
        frame.sub.color = UITheme.Gold;

        ScrollRect scroll = HomeKit.Scroll(frame.body, out RectTransform content, 10f, 4, "Chapters");
        HomeKit.Fill((RectTransform)scroll.transform);

        List<Transform> pops = new List<Transform>();
        for (int i = 0; i < continents.Count; i++)
        {
            RectTransform node = MakeRow(content, i);
            if (node != null) pops.Add(node);
        }
        UiFx.Stagger(pops, 0.03f, 0.08f);

        decideButton = HomeKit.FooterButton(frame.footer, "この章へ", true, Decide);
        decideButton.gameObject.name = "DecideButton";

        Refresh();
        if (selected < rowRects.Count) HomeKit.ScrollTo(rowRects[selected]);
    }

    RectTransform MakeRow(RectTransform content, int index)
    {
        ContinentData c = continents[index];
        bool open = CanSelect(index);
        bool cleared = open && c.IsCleared;
        int total = c != null && c.stages != null ? c.stages.Count : 0;
        int beaten = Cleared(c);

        Image card = HomeKit.Plate(content, open ? Pix.Shape.Frame : Pix.Shape.Well,
            open ? UITheme.Panel : UITheme.PanelSunken, "Chapter_" + (index + 1), true);
        HomeKit.Size(card, -1f, RowH);
        rowRects.Add(card.rectTransform);

        Image edge = HomeKit.Outline(card.transform, UITheme.Gold, "Selected", true);
        edge.enabled = false;
        rowEdges.Add(edge);

        Button button = card.gameObject.AddComponent<Button>();
        button.targetGraphic = card;
        button.transition = Selectable.Transition.None;
        ButtonPress.Add(card.gameObject);
        RectTransform cardRect = card.rectTransform;
        button.onClick.AddListener(() => OnRow(index, cardRect));

        // 番号の丸（制覇＝金・今いる章＝琥珀・行ける＝明るい板・まだ＝暗い）
        Color discColor = !open ? UITheme.FillSunken : cleared ? UITheme.Gold : index == current ? UITheme.Accent : UITheme.PanelRaised;
        Image disc = HomeKit.Dot(card.transform, discColor, 92f, "Number");
        RectTransform drt = disc.rectTransform;
        drt.anchorMin = drt.anchorMax = new Vector2(0f, 0.5f);
        drt.pivot = new Vector2(0.5f, 0.5f);
        drt.sizeDelta = new Vector2(92f, 92f);
        drt.anchoredPosition = new Vector2(76f, 0f);
        if (open)
        {
            int number = c.continentNumber > 0 ? c.continentNumber : index + 1;
            Color ink = cleared || index == current ? UITheme.DarkText : UITheme.Text;
            TextMeshProUGUI num = HomeKit.Text(disc.transform, number.ToString(), 44f, ink, TextAlignmentOptions.Center, "Text", true);
            HomeKit.Fill(num.rectTransform);
        }
        else
        {
            Image lockIcon = HomeKit.Picture(disc.transform, PixIcons.Get("lock"), "Lock");
            lockIcon.color = UITheme.Dim;
            HomeKit.Center(lockIcon.rectTransform, 48f, 48f);
        }

        // 名前
        TextMeshProUGUI name = HomeKit.Text(card.transform, open ? c.continentName : "？？？", 40f,
            open ? UITheme.Text : UITheme.Dim, TextAlignmentOptions.Left, "Name", true);
        HomeKit.Top(name.rectTransform, 26f, 56f, 148f, 100f);
        name.enableAutoSizing = true; name.fontSizeMax = 40f; name.fontSizeMin = 24f;

        if (open)
        {
            // 進み具合（棒と n/12）
            Image wellBar = HomeKit.Plate(card.transform, Pix.Shape.Flat, UITheme.FillSunken, "Meter");
            HomeKit.Bottom(wellBar.rectTransform, 34f, 18f, 148f, 210f);
            Image fill = HomeKit.Flat(wellBar.transform, cleared ? UITheme.Gold : UITheme.Accent, "Fill");
            RectTransform frt = fill.rectTransform;
            frt.anchorMin = Vector2.zero;
            frt.anchorMax = new Vector2(total > 0 ? Mathf.Clamp01((float)beaten / total) : 0f, 1f);
            frt.offsetMin = frt.offsetMax = Vector2.zero;
            fill.enabled = beaten > 0;

            TextMeshProUGUI count = HomeKit.Text(card.transform, beaten + "/" + total, 30f,
                cleared ? UITheme.Gold : UITheme.SubText, TextAlignmentOptions.Right, "Count", true);
            RectTransform crt = count.rectTransform;
            crt.anchorMin = crt.anchorMax = new Vector2(1f, 0f);
            crt.pivot = new Vector2(1f, 0f);
            crt.sizeDelta = new Vector2(100f, 40f);
            crt.anchoredPosition = new Vector2(-100f, 22f);

            // 右の印（制覇＝王冠・途中＝進む）
            Image state = HomeKit.Picture(card.transform, PixIcons.Get(cleared ? "crown" : "right"), "State");
            state.color = cleared ? UITheme.Gold : UITheme.SubText;
            RectTransform srt = state.rectTransform;
            srt.anchorMin = srt.anchorMax = new Vector2(1f, 0.5f);
            srt.pivot = new Vector2(1f, 0.5f);
            srt.sizeDelta = new Vector2(56f, 56f);
            srt.anchoredPosition = new Vector2(-26f, 0f);
        }
        return drt;
    }

    void OnRow(int index, RectTransform row)
    {
        if (busy) return;
        if (!CanSelect(index)) { UiFx.Shake(row, 8f, 0.2f); return; }
        Sound.Play(Sound.UiTap, 0.6f);
        if (index == selected) { Decide(); return; }
        selected = index;
        Refresh();
    }

    void Refresh()
    {
        for (int i = 0; i < rowEdges.Count; i++) rowEdges[i].enabled = i == selected;
        if (decideButton != null) decideButton.interactable = CanDecide(selected);
    }

    // ━━━ 決める・閉じる ━━━
    void Decide()
    {
        if (busy || !CanDecide(selected)) return;
        Close(selected);
    }

    void Close(int? decided = null)
    {
        if (busy) return;
        busy = true;
        if (decided.HasValue) onDecide?.Invoke(decided.Value);
        UiFx.FadeOut(gameObject, 0.18f);
    }
}
