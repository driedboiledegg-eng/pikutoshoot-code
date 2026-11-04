using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
// ★ 図鑑タブ（2026-11-04）
//   見出し：発見 n/total。切り替え：敵／武器／スキル。絞り込みの札（発見済・ボス・新着／所持）
//   行＝No.・絵・名前（未発見は ？？？）・印（敵＝脅威の段階、物＝3つの印）・撃破数／所持
//   押す → 敵の記録（EnemySheet）／物の詳細（ItemSheet。見るだけ）
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
public class CodexView : HomeScreen
{
    HomeKit.Frame frame;
    RectTransform segRow, chipRow, listContent;
    int tab;
    string filter = "全部";
    string search = "";
    static readonly string[] TabNames = { "敵", "武器", "スキル" };
    static readonly string[][] Filters =
    {
        new[] { "全部", "発見済", "ボス", "新着" },
        new[] { "全部", "発見済", "所持", "物理", "魔法", "血" },
        new[] { "全部", "発見済", "所持", "攻撃", "回復", "補助" },
    };

    protected override void Build()
    {
        frame = HomeKit.MakeFrame(Root, "図鑑", null, false, "Codex");
        segRow = HomeKit.Rect(frame.body, "SegRow");
        HomeKit.Top(segRow, 0f, 64f);
        chipRow = HomeKit.Rect(frame.body, "Chips");
        HomeKit.Top(chipRow, 74f, HomeKit.ChipH + 6f);
        RectTransform listArea = HomeKit.Rect(frame.body, "ListArea");
        HomeKit.Fill(listArea, 0f, 74f + HomeKit.ChipH + 14f, 0f, 0f);
        Image back = HomeKit.Box(listArea, HomeKit.Paper2, "Back");
        HomeKit.Fill(back.rectTransform);
        ScrollRect scroll = HomeKit.Scroll(listArea, out listContent, 6f, 8);
        HomeKit.Fill((RectTransform)scroll.transform);
    }

    protected override void OnShow() { EncyclopediaDatabase.Build(); Refresh(); }

    void SetTab(int t) { tab = t; filter = "全部"; Refresh(); }

    public void Refresh()
    {
        if (frame == null) return;
        HomeKit.Clear(segRow);
        Button[] segs = HomeKit.Segments(segRow, TabNames, tab, SetTab);
        HomeKit.Fill((RectTransform)segs[0].transform.parent);
        HomeKit.Clear(chipRow);
        RectTransform row = HomeKit.HRow(chipRow, HomeKit.ChipH, 6f, TextAnchor.MiddleLeft, 0, 0, "Row");
        HomeKit.Fill(row);
        foreach (string f in Filters[tab]) { string n = f; HomeKit.Chip(row, f, filter == f, () => { filter = n; Refresh(); }, null, 20f); }
        HomeKit.Clear(listContent);
        if (tab == 0) Enemies(); else if (tab == 1) Weapons(); else Skills();
    }

    void Enemies()
    {
        int known = 0, total = 0;
        List<EncyclopediaDatabase.EnemyEntry> list = new List<EncyclopediaDatabase.EnemyEntry>(EncyclopediaDatabase.Enemies);
        list.Sort((a, b) => a.order.CompareTo(b.order));
        foreach (EncyclopediaDatabase.EnemyEntry e in list) { total++; if (EncyclopediaDatabase.IsKnown(e)) known++; }
        frame.sub.text = $"発見 {known}/{total}";
        int shown = 0;
        foreach (EncyclopediaDatabase.EnemyEntry e in list)
        {
            bool isKnown = EncyclopediaDatabase.IsKnown(e);
            bool unread = EncyclopediaDatabase.HasUnreadStory(e);
            if (filter == "発見済" && !isKnown) continue;
            if (filter == "ボス" && !e.isBoss) continue;
            if (filter == "新着" && !unread) continue;
            EncyclopediaDatabase.EnemyEntry en = e;
            int kills = EncyclopediaDatabase.GetKills(e);
            HomeRow.Make(listContent, new HomeRow.Info
            {
                item = e, icon = isKnown ? e.icon : null, rarity = 0, unknown = !isKnown,
                name = isKnown ? e.displayName : "？？？", note = $"No.{e.order}" + (e.isBoss ? "　ボス" : ""),
                badges = isKnown ? new[] { new HomeKinds.Badge(StageInfo.ThreatLabel(e), StageInfo.ThreatColor(e), "脅威の段階") } : null,
                value = isKnown ? $"{kills}" : "", valueLabel = isKnown ? "撃破" : "",
                mark = unread ? "新" : "", dim = !isKnown,
                onTap = isKnown ? () => EnemySheet.Open(en) : (System.Action)null,
            });
            shown++;
        }
        if (shown == 0) HomeKit.Paragraph(listContent, "この条件の敵はいない", 24f, HomeKit.Sub);
    }

    void Weapons()
    {
        int known = 0, total = 0;
        List<EncyclopediaDatabase.WeaponEntry> list = new List<EncyclopediaDatabase.WeaponEntry>(EncyclopediaDatabase.Weapons);
        list.Sort((a, b) => a.order.CompareTo(b.order));
        foreach (var w in list) { total++; if (EncyclopediaDatabase.IsKnown(w)) known++; }
        frame.sub.text = $"発見 {known}/{total}";
        int shown = 0;
        foreach (EncyclopediaDatabase.WeaponEntry w in list)
        {
            WeaponData d = w.data;
            if (d == null) continue;
            bool isKnown = EncyclopediaDatabase.IsKnown(w), owned = EncyclopediaDatabase.IsOwned(d);
            if (filter == "発見済" && !isKnown) continue;
            if (filter == "所持" && !owned) continue;
            if (filter == "物理" && d.element != WeaponElement.Physical) continue;
            if (filter == "魔法" && d.element != WeaponElement.Magic) continue;
            if (filter == "血" && d.element != WeaponElement.Blood) continue;
            HomeRow.Make(listContent, new HomeRow.Info
            {
                item = w, icon = isKnown ? (d.iconSprite != null ? d.iconSprite : d.weaponSprite) : null, rarity = (int)d.rarity, unknown = !isKnown,
                name = isKnown ? d.weaponName : "？？？", note = $"No.{w.order}", badges = isKnown ? HomeKinds.Weapon(d) : null,
                value = isKnown ? HomeKit.RarityLabel((int)d.rarity) : "", valueLabel = isKnown ? (w.inShop ? "店に並ぶ" : "") : "",
                mark = owned ? "所持" : "", dim = !isKnown,
                onTap = isKnown ? () => ItemSheet.Open(new InventoryItem(d, 1), true) : (System.Action)null,
            });
            shown++;
        }
        if (shown == 0) HomeKit.Paragraph(listContent, "この条件の武器は無い", 24f, HomeKit.Sub);
    }

    void Skills()
    {
        int known = 0, total = 0;
        List<EncyclopediaDatabase.SkillEntry> list = new List<EncyclopediaDatabase.SkillEntry>(EncyclopediaDatabase.Skills);
        list.Sort((a, b) => a.order.CompareTo(b.order));
        foreach (var s in list) { total++; if (EncyclopediaDatabase.IsKnown(s)) known++; }
        frame.sub.text = $"発見 {known}/{total}";
        int shown = 0;
        foreach (EncyclopediaDatabase.SkillEntry s in list)
        {
            SkillData d = s.data;
            if (d == null) continue;
            bool isKnown = EncyclopediaDatabase.IsKnown(s), owned = EncyclopediaDatabase.IsOwned(d);
            if (filter == "発見済" && !isKnown) continue;
            if (filter == "所持" && !owned) continue;
            if ((filter == "攻撃" || filter == "回復" || filter == "補助") && HomeKinds.SkillRole(d) != filter) continue;
            HomeRow.Make(listContent, new HomeRow.Info
            {
                item = s, icon = isKnown ? d.iconSprite : null, rarity = d.rarity, unknown = !isKnown,
                name = isKnown ? d.skillName : "？？？", note = $"No.{s.order}", badges = isKnown ? HomeKinds.Skill(d) : null,
                value = isKnown ? $"{d.skillCost}" : "", valueLabel = isKnown ? "コスト" : "",
                mark = owned ? "所持" : "", dim = !isKnown,
                onTap = isKnown ? () => ItemSheet.Open(new SkillInventoryItem(d), true) : (System.Action)null,
            });
            shown++;
        }
        if (shown == 0) HomeKit.Paragraph(listContent, "この条件のスキルは無い", 24f, HomeKit.Sub);
    }
}
