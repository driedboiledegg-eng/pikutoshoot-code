using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
// ★ 依頼の中身（ステージの詳細。2026-11-04）
//   絵・章・名前・説明 → 報酬 → 出現する敵（脅威の高い順。会っていない敵は ？）→ 手に入る物（所持の印）
//   下の一段：「この依頼にする」（討伐タブの行き先にする）／「挑戦する」
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
public class StageSheet : MonoBehaviour
{
    public static StageSheet Current { get; private set; }
    public Button ChallengeButton { get; private set; }
    StageData stage;

    public static void Open(StageData stage)
    {
        if (stage == null || HomeShell.Instance == null) return;
        HomeKit.Frame f = HomeKit.Sheet(HomeShell.Instance.ModalLayer, stage.stageName, 0.92f, () => Current = null, true, "StageSheet");
        StageSheet s = f.root.gameObject.AddComponent<StageSheet>();
        Current = s;
        s.stage = stage;
        s.Build(f);
    }

    void OnDestroy() { if (Current == this) Current = null; }

    void Build(HomeKit.Frame f)
    {
        ContinentData c = StageInfo.ContinentOf(stage);
        int idx = StageInfo.IndexIn(c, stage);
        f.sub.text = c != null ? $"{c.continentNumber}章 其の{idx + 1}" : "";

        ScrollRect scroll = HomeKit.Scroll(f.body, out RectTransform content, 8f, 4);
        HomeKit.Fill((RectTransform)scroll.transform);

        // 絵と説明
        RectTransform top = HomeKit.Rect(content, "Top");
        HomeKit.Size(top, -1f, 230f);
        Image picFrame = HomeKit.Box(top, HomeKit.Window, "PicFrame");
        HomeKit.TL(picFrame.rectTransform, 0f, 0f, 230f, 230f);
        Image pic = HomeKit.Picture(picFrame.transform, stage.stageImage, "Pic");
        pic.preserveAspect = false;
        HomeKit.Fill(pic.rectTransform, 4f, 4f, 4f, 4f);
        RectTransform right = HomeKit.Rect(top, "Right");
        HomeKit.Fill(right, 246f, 0f, 0f, 0f);
        string status = StageInfo.Status(stage);
        Image sb = HomeKit.Box(right, status == "討伐済" ? HomeKit.Good : status == "挑戦中" ? HomeKit.Primary : HomeKit.Disabled, "Status");
        HomeKit.TL(sb.rectTransform, 0f, 0f, 130f, 40f);
        TextMeshProUGUI st = HomeKit.Text(sb.transform, status, 22f, HomeKit.Light, TextAlignmentOptions.Center, "T", true);
        HomeKit.Fill(st.rectTransform);
        StageStats.Entry stat = StageStats.Get(stage);
        TextMeshProUGUI count = HomeKit.Text(right, stat != null ? $"挑戦 {stat.attempts}回　討伐 {stat.clears}回　倒れた {stat.defeats}回" : "まだ挑んでいない", 22f, HomeKit.Sub, TextAlignmentOptions.MidlineLeft, "Count");
        HomeKit.TL(count.rectTransform, 140f, 0f, 560f, 40f);
        TextMeshProUGUI desc = HomeKit.Text(right, string.IsNullOrEmpty(stage.description) ? "このあたりの話は、まだ分かっていない。" : stage.description, 24f, HomeKit.Ink, TextAlignmentOptions.TopLeft, "Desc", false, true);
        HomeKit.Fill(desc.rectTransform, 0f, 50f, 0f, 0f);

        // 報酬
        HomeKit.Section(content, "懸賞金（クリアの報酬）");
        HomeKit.KV(content, "ゴールド", $"{stage.goldReward:N0} G", HomeKit.Ink);
        HomeKit.KV(content, "死神コイン", $"{stage.deathCoinReward}", HomeKit.Ink);

        // 出現する敵
        var enemies = StageInfo.Enemies(stage);
        HomeKit.Section(content, "出現する敵", $"{enemies.Count}種");
        if (enemies.Count == 0) HomeKit.Paragraph(content, "情報なし", 24f, HomeKit.Sub);
        foreach (var (e, n) in enemies)
        {
            bool known = EncyclopediaDatabase.IsKnown(e);
            EncyclopediaDatabase.EnemyEntry en = e;
            HomeRow.Make(content, new HomeRow.Info
            {
                item = e, icon = known ? e.icon : null, rarity = 0, unknown = !known,
                name = known ? e.displayName : "まだ出会っていない敵",
                badges = new[] { new HomeKinds.Badge(StageInfo.ThreatLabel(e), StageInfo.ThreatColor(e), "脅威の段階") },
                note = e.isBoss ? "ボス" : "",
                value = $"×{n}", valueLabel = "出る数",
                diff = known && e.controller != null ? $"<color=#{HomeKit.Hex(HomeKit.Sub)}>HP {e.controller.maxHP:0}</color>" : "",
                dim = !known,
                onTap = known ? () => EnemySheet.Open(en) : (System.Action)null,
            });
        }

        // 手に入る物
        StageInfo.Drops(stage, out List<WeaponData> weapons, out List<SkillData> skills, out List<AccessoryData> accessories);
        int dropCount = weapons.Count + skills.Count + accessories.Count;
        HomeKit.Section(content, "手に入る物", $"{dropCount}種");
        if (dropCount == 0) HomeKit.Paragraph(content, "手に入る物はない", 24f, HomeKit.Sub);
        foreach (WeaponData w in weapons)
        {
            bool known = EncyclopediaDatabase.IsKnown(EncyclopediaDatabase.GetWeapon(w));
            WeaponData d = w;
            HomeRow.Make(content, new HomeRow.Info
            {
                icon = known ? (w.iconSprite != null ? w.iconSprite : w.weaponSprite) : null, rarity = (int)w.rarity, unknown = !known,
                name = known ? w.weaponName : "？", note = "武器", badges = known ? HomeKinds.Weapon(w) : null,
                mark = ItemTips.IsOwned(w) ? "所持" : "", dim = !known,
                onTap = known ? () => ItemSheet.Open(new InventoryItem(d, 1), true) : (System.Action)null,
            });
        }
        foreach (SkillData s in skills)
        {
            bool known = EncyclopediaDatabase.IsKnown(EncyclopediaDatabase.GetSkill(s));
            SkillData d = s;
            HomeRow.Make(content, new HomeRow.Info
            {
                icon = known ? s.iconSprite : null, rarity = s.rarity, unknown = !known,
                name = known ? s.skillName : "？", note = "スキル", badges = known ? HomeKinds.Skill(s) : null,
                mark = ItemTips.IsOwned(s) ? "所持" : "", dim = !known,
                onTap = known ? () => ItemSheet.Open(new SkillInventoryItem(d), true) : (System.Action)null,
            });
        }
        foreach (AccessoryData a in accessories)
        {
            bool known = ItemTips.IsOwned(a);
            AccessoryData d = a;
            HomeRow.Make(content, new HomeRow.Info
            {
                icon = known ? a.iconSprite : null, rarity = a.rarity, unknown = !known,
                name = known ? a.accessoryName : "？", note = "アクセサリ", badges = known ? HomeKinds.Accessory(a, 1) : null,
                mark = known ? "所持" : "", dim = !known,
                onTap = known ? () => ItemSheet.Open(new AccessoryInventoryItem(d), true) : (System.Action)null,
            });
        }

        // 下の一段
        HomeKit.FooterButton(f.footer, "この依頼にする", false, () =>
        {
            if (GameManager.Instance != null) GameManager.Instance.currentStageData = stage;
            HomeKit.CloseSheet(f);
            HomeShell.Instance.Pop();
            HomeKit.Toast($"行き先を「{stage.stageName}」にした");
        });
        ChallengeButton = HomeKit.FooterButton(f.footer, "挑戦する", true, () => StageInfo.Launch(stage));
        ChallengeButton.name = "ChallengeButton";
        ChallengeButton.interactable = StageProgress.IsUnlocked(stage);
        if (!StageProgress.IsUnlocked(stage)) HomeKit.SetLabel(ChallengeButton, "まだ行けない");
    }
}
