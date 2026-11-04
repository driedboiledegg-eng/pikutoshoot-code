using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
// ★ 討伐依頼（ステージ選択。2026-11-04。討伐タブの「ステージ」で開く）
//   上：章の札（横に送る）。章ごとに「討伐 n/m」
//   一覧：その章のステージの行（絵・其の n・名前・挑戦と討伐の回数・報酬・討伐済／挑戦中／未踏）
//   行を押す → 依頼の中身（StageSheet）。そこで「挑戦する」
//   地図の絵は使わない（絵が決まったら、章の札の上に地図を置ける）
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
public class StagePicker : HomeScreen
{
    HomeKit.Frame frame;
    RectTransform chapterRow, listContent;
    TextMeshProUGUI chapterInfo;
    int chapterIndex = -1;
    StageData focus;
    readonly List<HomeRow> rows = new List<HomeRow>();

    public StageData FocusedStage => focus;
    public RectTransform FirstRow => rows.Count > 0 ? (RectTransform)rows[0].transform : null;

    protected override void Build()
    {
        frame = HomeKit.MakeFrame(Root, "討伐依頼", () => HomeShell.Instance.Pop(), false, "Stages");
        RectTransform body = frame.body;

        // 章の札（横に送る）
        RectTransform scrollRt = HomeKit.Rect(body, "ChapterScroll");
        HomeKit.Top(scrollRt, 0f, HomeKit.ChipH + 8f);
        ScrollRect sr = scrollRt.gameObject.AddComponent<ScrollRect>();
        RectTransform vp = HomeKit.Rect(scrollRt, "Viewport");
        HomeKit.Fill(vp);
        vp.gameObject.AddComponent<RectMask2D>();
        Image vi = vp.gameObject.AddComponent<Image>(); vi.color = new Color(0f, 0f, 0f, 0f);
        chapterRow = HomeKit.HRow(vp, HomeKit.ChipH, 8f, TextAnchor.MiddleLeft, 0, 0, "Chapters");
        chapterRow.anchorMin = new Vector2(0f, 0f); chapterRow.anchorMax = new Vector2(0f, 1f); chapterRow.pivot = new Vector2(0f, 0.5f);
        chapterRow.offsetMin = chapterRow.offsetMax = Vector2.zero;
        ContentSizeFitter f = chapterRow.gameObject.AddComponent<ContentSizeFitter>();
        f.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
        sr.viewport = vp; sr.content = chapterRow; sr.horizontal = true; sr.vertical = false;
        sr.movementType = ScrollRect.MovementType.Clamped;

        chapterInfo = HomeKit.Text(body, "", 24f, HomeKit.Sub, TextAlignmentOptions.MidlineLeft, "ChapterInfo");
        HomeKit.Top(chapterInfo.rectTransform, HomeKit.ChipH + 16f, 40f, 6f, 6f);

        RectTransform listRt = HomeKit.Rect(body, "ListArea");
        HomeKit.Fill(listRt, 0f, HomeKit.ChipH + 64f, 0f, 0f);
        Image back = HomeKit.Box(listRt, HomeKit.Paper2, "Back");
        HomeKit.Fill(back.rectTransform);
        ScrollRect list = HomeKit.Scroll(listRt, out listContent, 8f, 10);
        HomeKit.Fill((RectTransform)list.transform);
    }

    protected override void OnShow()
    {
        List<ContinentData> cs = StageInfo.Continents;
        if (chapterIndex < 0)
        {
            StageData s = StageInfo.Suggested();
            ContinentData c = StageInfo.ContinentOf(s);
            chapterIndex = Mathf.Max(0, cs.IndexOf(c));
        }
        RefreshChapters();
        RefreshList();
    }

    public void Focus(StageData stage)
    {
        if (stage == null) return;
        ContinentData c = StageInfo.ContinentOf(stage);
        int i = StageInfo.Continents.IndexOf(c);
        if (i >= 0) chapterIndex = i;
        focus = stage;
        if (built) { RefreshChapters(); RefreshList(); }
    }

    void RefreshChapters()
    {
        HomeKit.Clear(chapterRow);
        List<ContinentData> cs = StageInfo.Continents;
        for (int i = 0; i < cs.Count; i++)
        {
            ContinentData c = cs[i];
            if (c == null) continue;
            int idx = i;
            bool open = StageInfo.IsContinentUnlocked(c);
            var p = StageInfo.Progress(c);
            string label = open ? $"{c.continentNumber}章 {p.cleared}/{p.total}" : $"{c.continentNumber}章 ？";
            Button b = HomeKit.Chip(chapterRow, label, i == chapterIndex, () => { if (open) { chapterIndex = idx; focus = null; RefreshChapters(); RefreshList(); } else HomeKit.Toast("まだ行けない章"); },
                p.cleared >= p.total && p.total > 0 ? HomeKit.Good : HomeKit.Dark, 22f);
            if (!open) { CanvasGroup g = b.gameObject.AddComponent<CanvasGroup>(); g.alpha = 0.5f; }
        }
    }

    void RefreshList()
    {
        HomeKit.Clear(listContent);
        rows.Clear();
        List<ContinentData> cs = StageInfo.Continents;
        if (chapterIndex < 0 || chapterIndex >= cs.Count) return;
        ContinentData c = cs[chapterIndex];
        var p = StageInfo.Progress(c);
        chapterInfo.text = $"{c.continentNumber}章　{c.continentName}　　討伐 {p.cleared}/{p.total}";
        if (c.stages == null) return;
        for (int i = 0; i < c.stages.Count; i++)
        {
            StageData s = c.stages[i];
            if (s == null) continue;
            bool cleared = StageProgress.IsCleared(s), open = StageProgress.IsUnlocked(s);
            StageStats.Entry st = StageStats.Get(s);
            string status = StageInfo.Status(s);
            HomeRow.Info info = new HomeRow.Info
            {
                item = s,
                icon = open ? s.stageImage : null,
                rarity = cleared ? 4 : open ? 2 : 0,
                name = open ? s.stageName : "？？？",
                note = $"其の{i + 1}" + (st != null && open ? $"　挑戦 {st.attempts}・討伐 {st.clears}" : ""),
                value = open ? $"{s.goldReward:N0} G" : "",
                valueLabel = open ? $"死神コイン {s.deathCoinReward}" : "",
                mark = cleared ? "済" : "",
                dim = !open,
                unknown = !open,
                selected = s == focus || (focus == null && GameManager.Instance != null && GameManager.Instance.currentStageData == s),
                onTap = () => { focus = s; RefreshList(); StageSheet.Open(s); },
            };
            info.diff = $"<color=#{HomeKit.Hex(cleared ? HomeKit.Good : open ? HomeKit.Primary : HomeKit.Sub)}>{status}</color>";
            rows.Add(HomeRow.Make(listContent, info));
        }
    }
}
