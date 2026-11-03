using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
// ★ 実績タブの中身（2026-11-03。シーンの AchievementPanel は空なので、開いた時にコードで組み立てる）
//   上：「実績」の一覧の枠（今は準備中の札だけ。実績の決まりは後で）
//   下：「統計」（撃破数・挑戦・クリア・負け・到達した章・クリアした章・出会った敵）。開くたびに数え直す
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
public class AchievementPanelUI : MonoBehaviour
{
    const float Margin = 40f;
    static readonly Vector2 PanelSize = new Vector2(920f, 1500f);

    bool built;
    readonly List<(TextMeshProUGUI value, System.Func<string> get)> stats = new List<(TextMeshProUGUI, System.Func<string>)>();

    public static void Attach(GameObject panel)
    {
        if (panel == null || panel.GetComponent<AchievementPanelUI>() != null) return;
        panel.AddComponent<AchievementPanelUI>();
    }

    void OnEnable()
    {
        if (!built) Build();
        Refresh();
    }

    void Build()
    {
        built = true;
        RectTransform root = (RectTransform)transform;

        Image paper = UITheme.NewPanel(root, UITheme.Panel, "Paper", true);
        RectTransform pr = paper.rectTransform;
        pr.anchorMin = pr.anchorMax = new Vector2(0.5f, 0.5f);
        pr.pivot = new Vector2(0.5f, 0.5f);
        pr.sizeDelta = PanelSize;
        pr.anchoredPosition = new Vector2(0f, 40f);

        // ─── 実績 ───
        Heading(pr, "実績", 30f);
        Image box = UITheme.NewPanel(pr, UITheme.PanelSunken, "AchievementList", true);
        RectTransform bx = box.rectTransform;
        bx.anchorMin = new Vector2(0f, 1f); bx.anchorMax = new Vector2(1f, 1f); bx.pivot = new Vector2(0.5f, 1f);
        bx.offsetMin = new Vector2(Margin, 0f); bx.offsetMax = new Vector2(-Margin, -110f);
        bx.sizeDelta = new Vector2(bx.sizeDelta.x, 620f);
        TextMeshProUGUI empty = UITheme.NewText(bx, InfoTexts.Placeholder + "\n実績はこれから決める", 28f, UITheme.SubText, TextAlignmentOptions.Center, "Empty");
        UITheme.Stretch(empty.rectTransform);

        // ─── 統計 ───
        Heading(pr, "統計", 770f);
        float y = 850f;
        AddStat(pr, ref y, "倒した敵", () => UITheme.FormatNumber(EncyclopediaProgress.TotalKills()));
        AddStat(pr, ref y, "出会った敵の種類", () => EncyclopediaProgress.GetEncounteredList().Count.ToString());
        AddStat(pr, ref y, "挑戦した回数", () => UITheme.FormatNumber(Sum(e => e.attempts)));
        AddStat(pr, ref y, "クリアした回数", () => UITheme.FormatNumber(Sum(e => e.clears)));
        AddStat(pr, ref y, "倒れた回数", () => UITheme.FormatNumber(Sum(e => e.defeats)));
        AddStat(pr, ref y, "到達した章", () => StoryProgress.ReachedChapter + "章");
        AddStat(pr, ref y, "クリアした章", () => StoryProgress.ClearedChapters + "章");
    }

    static int Sum(System.Func<StageStats.Entry, int> pick)
    {
        int n = 0;
        foreach (StageStats.Entry e in StageStats.All) if (e != null) n += pick(e);
        return n;
    }

    void Heading(RectTransform parent, string text, float y)
    {
        TextMeshProUGUI t = UITheme.NewText(parent, text, 40f, UITheme.Text, TextAlignmentOptions.Left, "Heading_" + text);
        UITheme.PlaceTopLeft(t.rectTransform, Margin, y, 400f, 60f);
        Image line = UITheme.NewPanel(parent, UITheme.Line, "Line_" + text);
        line.sprite = null;
        RectTransform lr = line.rectTransform;
        lr.anchorMin = new Vector2(0f, 1f); lr.anchorMax = new Vector2(1f, 1f); lr.pivot = new Vector2(0.5f, 1f);
        lr.offsetMin = new Vector2(Margin, 0f); lr.offsetMax = new Vector2(-Margin, -(y + 64f));
        lr.sizeDelta = new Vector2(lr.sizeDelta.x, 3f);
    }

    void AddStat(RectTransform parent, ref float y, string label, System.Func<string> get)
    {
        TextMeshProUGUI name = UITheme.NewText(parent, label, 30f, UITheme.Text, TextAlignmentOptions.Left, "Stat_" + label);
        UITheme.PlaceTopLeft(name.rectTransform, Margin + 8f, y, 500f, 60f);
        TextMeshProUGUI value = UITheme.NewText(parent, "", 30f, UITheme.Text, TextAlignmentOptions.Right, "Value_" + label);
        UITheme.PlaceTopRight(value.rectTransform, Margin + 8f, y, 300f, 60f);
        stats.Add((value, get));
        y += 72f;
    }

    void Refresh()
    {
        foreach (var s in stats)
        {
            try { s.value.text = s.get(); }
            catch (System.Exception) { s.value.text = "-"; }
        }
    }
}
