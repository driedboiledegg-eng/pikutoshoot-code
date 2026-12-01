using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
// ★ 実績の「受け取る」の札（2026-11-30。docs/ACHIEVEMENT_PLAN.md §1-2）
//   ボスを倒した結果の画面の上に出す（取り忘れはホームに戻った時にも出す。FeatureGuide）。
//   札：「実績」→ 名前 → ごほうびの行 →「受け取る」。押すとごほうびが入り、次の札へ。
//   踏破を受け取った時は、章クリアの強化が 1 つずつ足される演出（ChapterBonusReveal）を出す。
//   後ろは暗くして押せないようにする（受け取るまで先へ進めない）。
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
public class AchievementClaimCard : MonoBehaviour
{
    const float CardW = 820f;
    const float RowH = 66f;

    public static bool IsOpen => current != null;
    static AchievementClaimCard current;

    readonly Queue<Achievements.Def> queue = new Queue<Achievements.Def>();
    System.Action onDone;
    RectTransform root;
    RectTransform card;

    // list の札を順に出す。全部受け取ったら onDone
    public static void Show(List<Achievements.Def> list, System.Action onDone, float delay = 0f)
    {
        if (list == null || list.Count == 0) { onDone?.Invoke(); return; }
        if (current != null) Destroy(current.gameObject);
        GameObject obj = new GameObject("AchievementClaimCard");
        Canvas canvas = obj.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 498;   // 章クリアの強化の演出（497）より手前
        CanvasScaler scaler = obj.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1080f, 1920f);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
        obj.AddComponent<GraphicRaycaster>();
        current = obj.AddComponent<AchievementClaimCard>();
        current.onDone = onDone;
        foreach (Achievements.Def d in list) current.queue.Enqueue(d);
        current.root = (RectTransform)obj.transform;

        Image dim = HomeKit.Flat(current.root, new Color(0f, 0f, 0f, 0.62f), "Dim", true);
        HomeKit.Fill(dim.rectTransform);
        UiFx.FadeIn(dim.gameObject, 0.2f, delay);
        UiFx.After(delay, () => { if (current != null) current.Next(); }, current);
    }

    void OnDestroy() { if (current == this) current = null; }

    void Next()
    {
        if (card != null) Destroy(card.gameObject);
        card = null;
        if (queue.Count == 0)
        {
            System.Action done = onDone;
            Destroy(gameObject);
            done?.Invoke();
            return;
        }
        Build(queue.Dequeue());
    }

    void Build(Achievements.Def d)
    {
        var rows = new List<(string icon, string name, string plus, Color col)>();
        if (d.kind == Achievements.Kind.Chapter)
        {
            rows.Add(("heart", "体力", "+" + ChapterClearBonus.HpPerChapter, HomeKit.HpCol));
            rows.Add(("mana", "魔力", "+" + ChapterClearBonus.MpPerChapter, HomeKit.MpCol));
            rows.Add(("magic", "スキルコスト", "+" + ChapterClearBonus.SkillCostPerChapter, UITheme.Shard));
            rows.Add(("power", "攻撃力", "+" + Mathf.RoundToInt(ChapterClearBonus.AttackRatePerChapter * 100f) + "%", HomeKit.Atk));
        }
        if (d.kind == Achievements.Kind.Unique) rows.Add(("book", "物語", "+1", UITheme.Gold));   // ★ 2026-12-01 サブストーリー 1 話
        if (d.weaponSlots > 0) rows.Add(("sword", "武器の枠", "+" + d.weaponSlots, UITheme.Gold));
        if (d.medals > 0) rows.Add(("medal", "メダル", "+" + d.medals, UITheme.DeathCoin));

        float h = 40f + 44f + 84f + 24f + rows.Count * RowH + 24f + 112f + 36f;
        Image plate = HomeKit.Plate(root, Pix.Shape.Frame, UITheme.Panel, "Card", true);
        card = plate.rectTransform;
        HomeKit.Center(card, CardW, h);

        float y = 40f;
        TextMeshProUGUI head = HomeKit.Text(card, "実績", 32f, UITheme.Gold, TextAlignmentOptions.Center, "Head", true);
        HomeKit.Top(head.rectTransform, y, 44f, 40f, 40f);
        y += 44f;

        RectTransform titleRow = HomeKit.Rect(card, "TitleRow");
        HomeKit.Top(titleRow, y, 84f, 40f, 40f);
        Image trophy = HomeKit.Picture(titleRow, PixIcons.Get(Achievements.Icon(d)), "Icon");
        RectTransform tr = trophy.rectTransform;
        tr.anchorMin = tr.anchorMax = new Vector2(0f, 0.5f); tr.pivot = new Vector2(0f, 0.5f);
        tr.anchoredPosition = new Vector2(0f, 0f); tr.sizeDelta = new Vector2(72f, 72f);
        TextMeshProUGUI title = HomeKit.Text(titleRow, Achievements.Title(d), 50f, UITheme.Text, TextAlignmentOptions.Left, "Title", true);
        HomeKit.Fill(title.rectTransform, 92f, 0f, 0f, 0f);
        title.enableAutoSizing = true; title.fontSizeMin = 30f; title.fontSizeMax = 50f;
        y += 84f;

        Image line = HomeKit.Box(card, UITheme.Line, "Line");
        HomeKit.Top(line.rectTransform, y + 10f, 3f, 40f, 40f);
        y += 24f;

        for (int i = 0; i < rows.Count; i++)
        {
            RectTransform r = HomeKit.Rect(card, "Row" + i);
            HomeKit.Top(r, y + i * RowH, RowH, 60f, 60f);
            Image ic = HomeKit.Picture(r, PixIcons.Get(rows[i].icon), "Icon");
            RectTransform ir = ic.rectTransform;
            ir.anchorMin = ir.anchorMax = new Vector2(0f, 0.5f); ir.pivot = new Vector2(0f, 0.5f);
            ir.anchoredPosition = Vector2.zero; ir.sizeDelta = new Vector2(48f, 48f);
            TextMeshProUGUI n = HomeKit.Text(r, rows[i].name, 36f, UITheme.Text, TextAlignmentOptions.Left, "Name");
            HomeKit.Fill(n.rectTransform, 68f, 0f, 160f, 0f);
            TextMeshProUGUI p = HomeKit.Text(r, rows[i].plus, 40f, rows[i].col, TextAlignmentOptions.Right, "Plus", true);
            HomeKit.Fill(p.rectTransform, 0f, 0f, 0f, 0f);
            UiFx.Pop(r, 0.6f, 0.2f, 0.12f + i * 0.05f);
        }
        y += rows.Count * RowH + 24f;

        Button take = HomeKit.Button(card, "受け取る", HomeKit.Btn.Primary, () => Take(d), 52f, "TakeButton");
        HomeKit.Top((RectTransform)take.transform, y, 112f, 60f, 60f);

        UiFx.Pop(card, 0.7f, 0.22f);
        Sound.Play(Sound.UiUnlock, 0.8f);
    }

    void Take(Achievements.Def d)
    {
        Achievements.Claim(d);
        Sound.Play(Sound.UiUpgrade, 0.9f);
        if (d.kind == Achievements.Kind.Chapter && Achievements.IsClaimed(d))
            ChapterBonusReveal.Show(ChapterClearBonus.Chapters, 1, 0.15f);
        // ★ 2026-12-01 ユニーク：開いたサブストーリーの話をその場で読む（読む紙は札より奥に出るので、札を隠して待つ）
        if (d.kind == Achievements.Kind.Unique && Achievements.IsClaimed(d))
        {
            SubStories.Part p = SubStories.Get(d.chapter, SubStories.Opened(d.chapter) - 1);
            if (p != null)
            {
                if (card != null) Destroy(card.gameObject);
                card = null;
                Canvas cv = GetComponent<Canvas>();
                cv.enabled = false;
                SubStories.Open(p, () => { if (this != null) { cv.enabled = true; Next(); } });
                return;
            }
        }
        Next();
    }
}
