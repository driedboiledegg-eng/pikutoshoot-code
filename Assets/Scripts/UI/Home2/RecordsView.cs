using UnityEngine;
using UnityEngine.UI;
using TMPro;

// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
// ★ 実績タブ（2026-11-04）
//   上：実績の枠（決まりはこれから。今は準備中の札）
//   下：統計（倒した敵・出会った種類・挑戦・討伐・倒れた回数・到達した章・討伐した章・持ち物の数）
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
public class RecordsView : HomeScreen
{
    HomeKit.Frame frame;
    RectTransform content;

    protected override void Build()
    {
        frame = HomeKit.MakeFrame(Root, "実績", null, false, "Records");
        ScrollRect scroll = HomeKit.Scroll(frame.body, out content, 6f, 4);
        HomeKit.Fill((RectTransform)scroll.transform);
    }

    protected override void OnShow() => Refresh();

    static int Sum(System.Func<StageStats.Entry, int> pick)
    {
        int n = 0;
        foreach (StageStats.Entry e in StageStats.All) if (e != null) n += pick(e);
        return n;
    }

    void Refresh()
    {
        HomeKit.Clear(content);
        frame.sub.text = $"討伐した章 {StoryProgress.ClearedChapters}";
        HomeKit.Section(content, "実績");
        Image box = HomeKit.Box(content, HomeKit.Paper2, "AchievementBox");
        HomeKit.Size(box, -1f, 220f);
        TextMeshProUGUI t = HomeKit.Text(box.transform, InfoTexts.Placeholder + "\n実績の決まり（条件・報酬）はこれから決める\n（報酬の候補：死神コイン・スキルコストの上限）", 24f, HomeKit.Sub, TextAlignmentOptions.Center, "T", false, true);
        HomeKit.Fill(t.rectTransform, 16f, 16f, 16f, 16f);

        HomeKit.Section(content, "統計");
        InventoryManager inv = InventoryManager.Instance;
        HomeKit.KV(content, "倒した敵", EncyclopediaProgress.TotalKills().ToString("N0"));
        HomeKit.KV(content, "出会った敵の種類", EncyclopediaProgress.GetEncounteredList().Count.ToString());
        HomeKit.KV(content, "挑戦した回数", Sum(e => e.attempts).ToString("N0"));
        HomeKit.KV(content, "討伐した回数", Sum(e => e.clears).ToString("N0"));
        HomeKit.KV(content, "倒れた回数", Sum(e => e.defeats).ToString("N0"));
        HomeKit.KV(content, "到達した章", StoryProgress.ReachedChapter + "章");
        HomeKit.KV(content, "討伐した章", StoryProgress.ClearedChapters + "章");
        if (inv != null)
        {
            HomeKit.KV(content, "武器", $"{inv.WeaponInventory.Count}");
            HomeKit.KV(content, "スキル", $"{inv.SkillInventory.Count}");
            HomeKit.KV(content, "アクセサリ", $"{inv.AccessoryInventory.Count}");
        }
        HomeKit.KV(content, "刻印のカケラ", $"{Engravings.TotalFragments}");
    }
}
