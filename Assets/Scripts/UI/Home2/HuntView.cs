using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
// ★ 討伐タブ（2026-11-04。ホームの主役＝手配書）
//
//   紙は読むだけ。押すのは下の一段（ステージ／装備／出発）だけ
//   ① 行き先：次に挑むステージ（絵・章・名前・討伐済／挑戦中・挑戦と討伐の回数・報酬）
//   ② 人相書き：魔王の能力（体力・魔力・攻撃力・防御・会心・スキルコスト）と、左に武器が回る窓
//   ③ 装備中：武器・スキル・アクセサリの小さな札（付け外しは「装備」へ）
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
public class HuntView : HomeScreen
{
    HomeKit.Frame frame;
    Image stagePic;
    TextMeshProUGUI stageChapter, stageName, stageStatus, stageCount, stageReward;
    TextMeshProUGUI hpText, mpText, atkText, defText, critText, costText, bonusText;
    Image hpFill, mpFill, costFill;
    RectTransform weaponStrip, skillStrip, accStrip;
    TextMeshProUGUI weaponLabel, skillLabel, accLabel;
    Button stageButton, equipButton, departButton;
    StageData shownStage;
    float timer;

    public Button DepartButton => departButton;
    public Button ChangeEquipButton => equipButton;
    public Button StageButton => stageButton;
    public StageData ShownStage => shownStage;
    public RectTransform EquippedArea { get; private set; }

    protected override void Build()
    {
        frame = HomeKit.MakeFrame(Root, "手配書", null, true, "Hunt");
        frame.sub.text = "生死を問わず";
        RectTransform body = frame.body;

        // ① 行き先
        Image card = HomeKit.Box(body, HomeKit.Paper2, "StageCard", true);
        HomeKit.Top(card.rectTransform, 0f, 290f);
        Button cardBtn = card.gameObject.AddComponent<Button>();
        cardBtn.targetGraphic = card; cardBtn.transition = Selectable.Transition.None;
        cardBtn.onClick.AddListener(OpenStageSheet);
        Image picFrame = HomeKit.Box(card.transform, HomeKit.Window, "PicFrame");
        HomeKit.TL(picFrame.rectTransform, 16f, 16f, 258f, 258f);
        stagePic = HomeKit.Picture(picFrame.transform, null, "Pic");
        stagePic.preserveAspect = false;
        HomeKit.Fill(stagePic.rectTransform, 4f, 4f, 4f, 4f);
        TextMeshProUGUI head = HomeKit.Text(card.transform, "出没地帯", 20f, HomeKit.Sub, TextAlignmentOptions.MidlineLeft, "Head");
        HomeKit.TL(head.rectTransform, 294f, 14f, 400f, 30f);
        stageStatus = HomeKit.Text(card.transform, "", 22f, HomeKit.Light, TextAlignmentOptions.Center, "Status", true);
        stageChapter = HomeKit.Text(card.transform, "", 22f, HomeKit.Sub, TextAlignmentOptions.MidlineLeft, "Chapter");
        HomeKit.TL(stageChapter.rectTransform, 294f, 48f, 480f, 32f);
        stageName = HomeKit.Text(card.transform, "", 40f, HomeKit.Ink, TextAlignmentOptions.MidlineLeft, "Name", true);
        HomeKit.TL(stageName.rectTransform, 294f, 82f, 640f, 56f);
        stageCount = HomeKit.Text(card.transform, "", 22f, HomeKit.Sub, TextAlignmentOptions.MidlineLeft, "Count");
        HomeKit.TL(stageCount.rectTransform, 294f, 146f, 640f, 32f);
        TextMeshProUGUI rewardHead = HomeKit.Text(card.transform, "懸賞金（クリアの報酬）", 20f, HomeKit.Sub, TextAlignmentOptions.MidlineLeft, "RewardHead");
        HomeKit.TL(rewardHead.rectTransform, 294f, 196f, 400f, 30f);
        stageReward = HomeKit.Text(card.transform, "", 30f, HomeKit.Ink, TextAlignmentOptions.MidlineLeft, "Reward", true);
        HomeKit.TL(stageReward.rectTransform, 294f, 228f, 640f, 44f);
        Image statusBox = HomeKit.Box(card.transform, HomeKit.Primary, "StatusBox");
        HomeKit.TR(statusBox.rectTransform, 16f, 14f, 130f, 40f);
        stageStatus.transform.SetParent(statusBox.transform, false);
        HomeKit.Fill(stageStatus.rectTransform);
        TextMeshProUGUI tapHint = HomeKit.Text(card.transform, "押すと依頼の中身", 18f, HomeKit.Sub, TextAlignmentOptions.MidlineRight, "Hint");
        HomeKit.TR(tapHint.rectTransform, 16f, 252f, 300f, 28f);

        // ② 人相書き
        Image sheet = HomeKit.Box(body, HomeKit.Paper2, "Profile");
        HomeKit.Top(sheet.rectTransform, 304f, 380f);
        TextMeshProUGUI ph = HomeKit.Text(sheet.transform, "人相書き", 24f, HomeKit.Ink, TextAlignmentOptions.MidlineLeft, "Head", true);
        HomeKit.TL(ph.rectTransform, 16f, 10f, 300f, 34f);
        bonusText = HomeKit.Text(sheet.transform, "", 18f, HomeKit.Good, TextAlignmentOptions.MidlineRight, "Bonus");
        HomeKit.TR(bonusText.rectTransform, 16f, 12f, 500f, 30f);
        Image win = HomeKit.Box(sheet.transform, HomeKit.Window, "Window", true);
        HomeKit.TL(win.rectTransform, 16f, 50f, 310f, 310f);
        WeaponPreview.Attach(win.rectTransform, 4f);
        RectTransform stats = HomeKit.VList(sheet.transform, 6f, 0, "Stats");
        stats.anchorMin = new Vector2(0f, 1f); stats.anchorMax = new Vector2(1f, 1f); stats.pivot = new Vector2(0.5f, 1f);
        stats.offsetMin = new Vector2(342f, 0f); stats.offsetMax = new Vector2(-16f, -50f);
        hpText = StatLine(stats, "体力", HomeKit.HpCol, out hpFill);
        mpText = StatLine(stats, "魔力", HomeKit.MpCol, out mpFill);
        atkText = StatLine(stats, "攻撃力", Color.clear, out _);
        defText = StatLine(stats, "防御", Color.clear, out _);
        critText = StatLine(stats, "会心", Color.clear, out _);
        costText = StatLine(stats, "スキルコスト", HomeKit.Sup, out costFill);

        // ③ 装備中
        Image eq = HomeKit.Box(body, HomeKit.Paper2, "Equipped");
        HomeKit.Fill(eq.rectTransform, 0f, 698f, 0f, 0f);
        EquippedArea = eq.rectTransform;
        TextMeshProUGUI eh = HomeKit.Text(eq.transform, "所持品（装備中）", 24f, HomeKit.Ink, TextAlignmentOptions.MidlineLeft, "Head", true);
        HomeKit.TL(eh.rectTransform, 16f, 10f, 400f, 34f);
        TextMeshProUGUI ehint = HomeKit.Text(eq.transform, "付け外しは下の「装備」", 18f, HomeKit.Sub, TextAlignmentOptions.MidlineRight, "Hint");
        HomeKit.TR(ehint.rectTransform, 16f, 12f, 400f, 30f);
        RectTransform rows = HomeKit.VList(eq.transform, 8f, 0, "Rows");
        rows.anchorMin = new Vector2(0f, 1f); rows.anchorMax = new Vector2(1f, 1f); rows.pivot = new Vector2(0.5f, 1f);
        rows.offsetMin = new Vector2(16f, 0f); rows.offsetMax = new Vector2(-16f, -50f);
        weaponStrip = Strip(rows, "武器", out weaponLabel);
        skillStrip = Strip(rows, "スキル", out skillLabel);
        accStrip = Strip(rows, "アクセ", out accLabel);

        // 下の一段
        stageButton = HomeKit.FooterButton(frame.footer, "ステージ", false, () => HomeShell.Instance.OpenStages());
        equipButton = HomeKit.FooterButton(frame.footer, "装備", false, () => HomeShell.Instance.OpenEquip(0));
        departButton = HomeKit.FooterButton(frame.footer, "出　発", true, Depart);
    }


    TextMeshProUGUI StatLine(Transform parent, string label, Color bar, out Image fill)
    {
        RectTransform rt = HomeKit.Rect(parent, "Stat_" + label);
        bool hasBar = bar.a > 0f;
        HomeKit.Size(rt, -1f, hasBar ? 50f : 40f);
        TextMeshProUGUI k = HomeKit.Text(rt, label, 22f, HomeKit.Sub, TextAlignmentOptions.TopLeft, "Key");
        HomeKit.TL(k.rectTransform, 0f, 0f, 240f, 32f);
        TextMeshProUGUI v = HomeKit.Text(rt, "", 28f, HomeKit.Ink, TextAlignmentOptions.TopRight, "Value", true);
        HomeKit.TR(v.rectTransform, 0f, -2f, 380f, 36f);
        fill = null;
        if (hasBar)
        {
            Image back = HomeKit.Box(rt, new Color(0f, 0f, 0f, 0.15f), "Bar");
            HomeKit.Bottom(back.rectTransform, 2f, 10f);
            fill = HomeKit.Box(back.transform, bar, "Fill");
            HomeKit.Fill(fill.rectTransform);
        }
        return v;
    }

    RectTransform Strip(Transform parent, string label, out TextMeshProUGUI head)
    {
        RectTransform rt = HomeKit.Rect(parent, "Strip_" + label);
        HomeKit.Size(rt, -1f, 68f);
        head = HomeKit.Text(rt, label, 22f, HomeKit.Sub, TextAlignmentOptions.MidlineLeft, "Head");
        HomeKit.TL(head.rectTransform, 0f, 0f, 130f, 68f);
        RectTransform row = HomeKit.HRow(rt, 64f, 6f, TextAnchor.MiddleLeft, 0, 0, "Icons");
        HomeKit.Fill(row, 130f, 2f, 0f, 2f);
        return row;
    }

    protected override void OnShow() { Refresh(); timer = 0.4f; }

    void Update()
    {
        timer -= Time.unscaledDeltaTime;
        if (timer > 0f) return;
        timer = 0.5f;
        Refresh();
    }

    void Refresh()
    {
        if (frame == null) return;
        RefreshStage();
        RefreshProfile();
        RefreshEquipped();
    }

    void RefreshStage()
    {
        shownStage = StoryProgress.TutorialDone ? StageInfo.Suggested() : null;
        if (shownStage == null)
        {
            stagePic.enabled = false;
            stageChapter.text = ""; stageName.text = "依頼はまだ無い"; stageCount.text = ""; stageReward.text = "—";
            stageStatus.transform.parent.gameObject.SetActive(false);
            return;
        }
        ContinentData c = StageInfo.ContinentOf(shownStage);
        int idx = StageInfo.IndexIn(c, shownStage);
        stagePic.sprite = shownStage.stageImage; stagePic.enabled = shownStage.stageImage != null;
        stageChapter.text = c != null ? $"{c.continentNumber}章 {c.continentName}　討伐依頼 其の{idx + 1}" : "";
        stageName.text = shownStage.stageName;
        StageStats.Entry st = StageStats.Get(shownStage);
        stageCount.text = st != null ? $"挑戦 {st.attempts}回　討伐 {st.clears}回" : "まだ挑んでいない";
        stageReward.text = $"{shownStage.goldReward:N0} G　＋ 死神コイン {shownStage.deathCoinReward}";
        string status = StageInfo.Status(shownStage);
        stageStatus.text = status;
        Image sb = stageStatus.transform.parent.GetComponent<Image>();
        sb.gameObject.SetActive(true);
        sb.color = status == "討伐済" ? HomeKit.Good : status == "挑戦中" ? HomeKit.Primary : HomeKit.Disabled;
    }

    void RefreshProfile()
    {
        float hp = HomeKinds.PlayerMaxHp(), mp = HomeKinds.PlayerMaxMp();
        hpText.text = $"{hp:0}";
        mpText.text = $"{mp:0}";
        HomeKit.SetMeter(hpFill, 1f); HomeKit.SetMeter(mpFill, 1f);
        atkText.text = $"{HomeKinds.PlayerAttack():0}";
        defText.text = HomeKinds.DefenseText(HomeKinds.PlayerDefense());
        critText.text = $"{HomeKinds.PlayerCrit() * 100f:0}%";
        int used = HomeKinds.SkillCostUsed(), max = HomeKinds.SkillCostMax();
        costText.text = $"{used} / {max}";
        costText.color = used > max ? HomeKit.Bad : HomeKit.Ink;
        HomeKit.SetMeter(costFill, max > 0 ? (float)used / max : 0f);
        int ch = ChapterClearBonus.Chapters;
        bonusText.text = ch > 0 ? $"章の加護 ×{ch}：体力+{ChapterClearBonus.Hp} 魔力+{ChapterClearBonus.Mp} 攻撃+{Mathf.RoundToInt(ChapterClearBonus.AttackRatePerChapter * 100f * ch)}%" : "";
    }

    void RefreshEquipped()
    {
        InventoryManager inv = InventoryManager.Instance;
        HomeKit.Clear(weaponStrip); HomeKit.Clear(skillStrip); HomeKit.Clear(accStrip);
        int wMax = GameManager.WeaponEquipSlots, aMax = GameManager.Instance != null ? GameManager.Instance.maxAccessorySlots : 3;
        int w = 0, s = 0, a = 0;
        if (inv != null)
        {
            foreach (InventoryItem it in inv.GetEquippedWeapons())
            {
                if (it.weaponData == null) continue;
                w++;
                HomeKit.IconFrame(weaponStrip, it.weaponData.iconSprite != null ? it.weaponData.iconSprite : it.weaponData.weaponSprite, (int)it.weaponData.rarity, 64f, it.level);
            }
            List<SkillInventoryItem> skills = new List<SkillInventoryItem>();
            foreach (SkillInventoryItem it in inv.SkillInventory) if (it.isEquipped && it.skillData != null) skills.Add(it);
            skills.Sort((x, y) => x.equipOrder.CompareTo(y.equipOrder));
            foreach (SkillInventoryItem it in skills)
            {
                s++;
                bool auto = SkillSlotManager.IsAutoOrPassive(it.skillData);
                RectTransform f = HomeKit.IconFrame(skillStrip, it.skillData.iconSprite, it.skillData.rarity, auto ? 44f : 64f, auto ? 0 : it.level);
                if (auto) LongPressTip.Add(f.GetComponent<Image>(), () => it.skillData.skillName + "（自動・常時）");
            }
            foreach (AccessoryInventoryItem it in inv.AccessoryInventory)
            {
                if (!it.isEquipped || it.accessoryData == null) continue;
                a++;
                HomeKit.IconFrame(accStrip, it.accessoryData.iconSprite, it.accessoryData.rarity, 64f, it.level);
            }
        }
        for (int i = w; i < wMax; i++) EmptySlot(weaponStrip);
        for (int i = a; i < aMax; i++) EmptySlot(accStrip);
        weaponLabel.text = $"武器 {w}/{wMax}";
        skillLabel.text = $"スキル {s}";
        accLabel.text = $"アクセ {a}/{aMax}";
    }

    static void EmptySlot(Transform parent)
    {
        Image e = HomeKit.Box(parent, new Color(0f, 0f, 0f, 0.1f), "Empty");
        HomeKit.Size(e, 64f, 64f);
        HomeKit.Outline(e.transform, HomeKit.Line, "Edge");
    }

    void OpenStageSheet()
    {
        if (shownStage == null) { HomeShell.Instance.OpenStages(); return; }
        StageSheet.Open(shownStage);
    }

    void Depart()
    {
        if (shownStage == null) { HomeShell.Instance.OpenStages(); return; }
        StageInfo.Launch(shownStage);
    }
}
