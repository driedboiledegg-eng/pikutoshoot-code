using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
// ★ 敵の記録（図鑑の詳細。2026-11-04。物語の仕様は docs/STORY_IMPL.md §3 のまま）
//   上：絵・名前・脅威の段階・倒した数・記録Lv（●●○○）
//   Lv2：ステータス　Lv1：技・落とす物　システムメモ（章で開く。隠し字）　崩壊後：記録の断片（Lv3）・個体情報（Lv4）
//   出るステージ：押すと討伐依頼へ
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
public class EnemySheet : MonoBehaviour
{
    HomeKit.Frame frame;
    RectTransform content;
    EncyclopediaDatabase.EnemyEntry e;

    public static void Open(EncyclopediaDatabase.EnemyEntry e)
    {
        if (e == null || HomeShell.Instance == null) return;
        bool broken = StoryProgress.IsBroken;
        HomeKit.Frame f = HomeKit.Sheet(HomeShell.Instance.ModalLayer, broken ? "記録" : "脅威記録", 0.94f, null, false, "EnemySheet");
        EnemySheet s = f.root.gameObject.AddComponent<EnemySheet>();
        s.frame = f; s.e = e;
        ScrollRect scroll = HomeKit.Scroll(f.body, out s.content, 6f, 4);
        HomeKit.Fill((RectTransform)scroll.transform);
        s.Build();
        // 読んだ印
        EncyclopediaProgress.MarkStoriesRead(e.id, EncyclopediaDatabase.GetUnlockedStoryCount(e));
    }

    void Build()
    {
        int kills = EncyclopediaDatabase.GetKills(e);
        EnemyProfile p = e.profile;
        frame.sub.text = $"No.{e.order}";

        RectTransform head = HomeKit.Rect(content, "Head");
        HomeKit.Size(head, -1f, 130f);
        RectTransform icon = HomeKit.IconFrame(head, e.icon, 0, 120f);
        HomeKit.TL(icon, 0f, 0f, 120f, 120f);
        TextMeshProUGUI name = HomeKit.Text(head, e.displayName, 32f, HomeKit.Ink, TextAlignmentOptions.MidlineLeft, "Name", true);
        HomeKit.TL(name.rectTransform, 134f, 0f, 760f, 44f);
        RectTransform tags = HomeKit.HRow(head, 30f, 8f, TextAnchor.MiddleLeft, 0, 0, "Tags");
        HomeKit.TL(tags, 134f, 50f, 760f, 30f);
        Image tp = HomeKit.Box(tags, StageInfo.ThreatColor(e), "Threat"); HomeKit.Size(tp, 100f, 30f);
        TextMeshProUGUI tt = HomeKit.Text(tp.transform, "脅威 " + StageInfo.ThreatLabel(e), 20f, HomeKit.Light, TextAlignmentOptions.Center, "T", true); HomeKit.Fill(tt.rectTransform);
        if (e.isBoss) { Image bp = HomeKit.Box(tags, HomeKit.Primary, "Boss"); HomeKit.Size(bp, 70f, 30f); TextMeshProUGUI bt = HomeKit.Text(bp.transform, "ボス", 20f, HomeKit.Light, TextAlignmentOptions.Center, "T", true); HomeKit.Fill(bt.rectTransform); }
        TextMeshProUGUI kt = HomeKit.Text(tags, p != null ? StoryText.GetKillsLabel(p, kills) : $"撃破 {kills}", 22f, HomeKit.Sub, TextAlignmentOptions.MidlineLeft, "Kills"); HomeKit.Size(kt, 300f, 30f);

        int level = p != null ? StoryText.GetLevel(p, kills) : Mathf.Min(2, 1 + kills / 10);
        bool broken = StoryProgress.IsBroken;
        int cap = p != null ? (broken ? StoryText.MaxLevel : StorySettings.Instance.levelCapBeforeBroken) : 2;
        RectTransform lvRow = HomeKit.HRow(head, 28f, 10f, TextAnchor.MiddleLeft, 0, 0, "LvRow");
        HomeKit.TL(lvRow, 134f, 90f, 760f, 28f);
        TextMeshProUGUI lt = HomeKit.Text(lvRow, "記録Lv", 20f, HomeKit.Sub, TextAlignmentOptions.MidlineLeft, "L"); HomeKit.Size(lt, 80f, 28f);
        HomeKit.Pips(lvRow, level, cap, 18f);
        if (p != null && level < cap)
        {
            int need = StoryText.GetKillsForLevel(p, level + 1) - kills;
            TextMeshProUGUI nx = HomeKit.Text(lvRow, $"次のLvまで あと{Mathf.Max(need, 1)}", 18f, HomeKit.Sub, TextAlignmentOptions.MidlineLeft, "Next"); HomeKit.Size(nx, 300f, 28f);
        }

        // ステータス（Lv2）
        HomeKit.Section(content, "ステータス");
        if (level >= 2 && e.controller != null)
        {
            HomeKit.KV(content, "HP", $"{e.controller.maxHP:0}");
            HomeKit.KV(content, "攻撃", $"{e.controller.basePower:0}");
        }
        else HomeKit.Paragraph(content, "未解析（記録Lv2で開く）", 22f, HomeKit.Sub);

        // 技・落とす
        HomeKit.Section(content, "技（使う物）");
        int n = 0;
        foreach (WeaponData w in e.useWeapons) { if (w == null) continue; n++; ItemRow(w.stealResult != null ? w.stealResult : w, "武器"); }
        foreach (SkillData s in e.useSkills) { if (s == null) continue; n++; ItemRow(s, "スキル"); }
        if (n == 0) HomeKit.Paragraph(content, "―", 22f, HomeKit.Sub);
        HomeKit.Section(content, "落とす物");
        n = 0;
        foreach (WeaponData w in e.dropWeapons) { if (w == null) continue; n++; ItemRow(w, "武器"); }
        foreach (SkillData s in e.dropSkills) { if (s == null) continue; n++; ItemRow(s, "スキル"); }
        if (n == 0) HomeKit.Paragraph(content, "―", 22f, HomeKit.Sub);

        // 出るステージ
        HomeKit.Section(content, "出没地帯");
        if (e.stages.Count == 0) HomeKit.Paragraph(content, "―", 22f, HomeKit.Sub);
        foreach (StageData st in e.stages)
        {
            if (st == null) continue;
            StageData sd = st;
            ContinentData c = StageInfo.ContinentOf(st);
            bool open = StageProgress.IsUnlocked(st);
            HomeRow.Make(content, new HomeRow.Info
            {
                icon = open ? st.stageImage : null, rarity = StageProgress.IsCleared(st) ? 4 : open ? 2 : 0, unknown = !open,
                name = open ? st.stageName : "？？？", note = c != null ? $"{c.continentNumber}章" : "",
                diff = $"<color=#{HomeKit.Hex(HomeKit.Sub)}>{StageInfo.Status(st)}</color>",
                dim = !open,
                onTap = open ? () => { HomeKit.CloseSheet(frame); HomeShell.Instance.OpenStageSelectAt(sd); } : (System.Action)null,
            });
        }

        // 説明（物語データが無い敵）
        if (p == null)
        {
            if (e.info != null && !string.IsNullOrEmpty(e.info.description)) { HomeKit.Section(content, "記録"); HomeKit.Paragraph(content, e.info.description, 22f, HomeKit.Ink); }
            if (e.info != null && e.info.stories != null)
            {
                HomeKit.Section(content, "話");
                int shown = 0;
                foreach (EnemyStoryEntry story in e.info.stories)
                {
                    if (story == null) continue;
                    if (kills >= story.requiredKills) { HomeKit.Paragraph(content, story.title, 24f, HomeKit.Ink, true); HomeKit.Paragraph(content, story.text, 22f, HomeKit.Ink); shown++; }
                    else HomeKit.Paragraph(content, $"あと {story.requiredKills - kills} 体倒すと読める", 20f, HomeKit.Sub);
                }
                if (shown == 0 && e.info.stories.Count == 0) HomeKit.Paragraph(content, "記録なし", 22f, HomeKit.Sub);
            }
            return;
        }

        // システムメモ（章で開く）
        int chapter = StoryProgress.ReachedChapter;
        float reveal = StoryText.GetRevealRatio(p, kills);
        HomeKit.Section(content, "システムメモ");
        List<EnemyMemo> memos = p.GetAllMemos();
        int memoShown = 0;
        for (int i = 0; i < memos.Count; i++)
        {
            EnemyMemo memo = memos[i];
            if (memo == null || string.IsNullOrEmpty(memo.text) || memo.fromChapter > chapter) continue;
            HomeKit.Paragraph(content, StoryText.Redact(memo.text, reveal, StoryText.SeedFor(e.id, "memo" + i)), 22f, HomeKit.Ink);
            memoShown++;
        }
        if (memoShown == 0) HomeKit.Paragraph(content, "記録なし", 22f, HomeKit.Sub);

        if (!broken) return;
        HomeKit.Section(content, "記録の断片");
        if (level >= 3 && p.fragments.Count > 0)
            for (int i = 0; i < p.fragments.Count; i++)
                HomeKit.Paragraph(content, $"{i + 1}. " + StoryText.Redact(p.fragments[i], reveal, StoryText.SeedFor(e.id, "fragment" + i)), 22f, HomeKit.Ink);
        else HomeKit.Paragraph(content, level >= 3 ? "記録なし" : "記録Lv3で開く", 22f, HomeKit.Sub);
        HomeKit.Section(content, "個体情報");
        if (level >= 4)
        {
            HomeKit.KV(content, "名前", Or(p.trueName));
            HomeKit.KV(content, "所属", Or(p.affiliation));
            HomeKit.KV(content, "故郷", Or(p.hometown));
        }
        else HomeKit.Paragraph(content, "記録Lv4で開く", 22f, HomeKit.Sub);
    }

    static string Or(string s) => string.IsNullOrEmpty(s) ? "不明" : s;

    void ItemRow(Object data, string kind)
    {
        if (data is WeaponData w)
        {
            bool known = EncyclopediaDatabase.IsKnown(EncyclopediaDatabase.GetWeapon(w));
            HomeRow.Make(content, new HomeRow.Info
            {
                icon = known ? (w.iconSprite != null ? w.iconSprite : w.weaponSprite) : null, rarity = (int)w.rarity, unknown = !known,
                name = known ? w.weaponName : "？", note = kind, badges = known ? HomeKinds.Weapon(w) : null,
                mark = ItemTips.IsOwned(w) ? "所持" : "", dim = !known,
                onTap = known ? () => ItemSheet.Open(new InventoryItem(w, 1), true) : (System.Action)null,
            });
        }
        else if (data is SkillData s)
        {
            bool known = EncyclopediaDatabase.IsKnown(EncyclopediaDatabase.GetSkill(s));
            HomeRow.Make(content, new HomeRow.Info
            {
                icon = known ? s.iconSprite : null, rarity = s.rarity, unknown = !known,
                name = known ? s.skillName : "？", note = kind, badges = known ? HomeKinds.Skill(s) : null,
                mark = ItemTips.IsOwned(s) ? "所持" : "", dim = !known,
                onTap = known ? () => ItemSheet.Open(new SkillInventoryItem(s), true) : (System.Action)null,
            });
        }
    }
}
