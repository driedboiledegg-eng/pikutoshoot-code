using UnityEngine;
using UnityEngine.UI;

// ★ 物語の案内（チュートリアル）が、ホームの部品を指すための窓口（2026-11-04）
//   新しいホームUI（HomeShell）が動いていればその部品、動いていなければ古いシーンの部品を返す。
//   案内はここだけを見ればよい
public static class HomeUI
{
    static HomeShell Shell => HomeShell.Instance;
    public static bool IsNew => Shell != null;

    static HomeExpeditionView OldView => Object.FindObjectOfType<HomeExpeditionView>();
    static EquipmentPanelUI OldEquip => Object.FindObjectOfType<EquipmentPanelUI>(true);
    static StageSelectManager OldSelect => Object.FindObjectOfType<StageSelectManager>();
    static DeathShopPanelUI OldReaper => Object.FindObjectOfType<DeathShopPanelUI>(true);

    // 討伐タブ
    public static Button DepartButton => IsNew ? (Shell.Hunt != null ? Shell.Hunt.DepartButton : null) : OldView?.DepartButton;
    public static Button ChangeEquipButton => IsNew ? (Shell.Hunt != null ? Shell.Hunt.ChangeEquipButton : null) : OldView?.ChangeEquipButton;
    // 古いホームでは「出発」がステージ選択を開く
    public static Button StageButton => IsNew ? (Shell.Hunt != null ? Shell.Hunt.StageButton : null) : OldView?.DepartButton;
    public static RectTransform EquippedArea => IsNew ? (Shell.Hunt != null ? Shell.Hunt.EquippedArea : null) : OldView?.transform.Find("QuickEquipArea") as RectTransform;

    // 討伐依頼（ステージ選択）
    public static bool StagesOpen
    {
        get
        {
            if (IsNew) return Shell.Stages != null && Shell.IsPushed(Shell.Stages);
            HomeSceneManager h = HomeSceneManager.Instance;
            return h != null && h.stageSelectPanel != null && h.stageSelectPanel.activeInHierarchy;
        }
    }

    public static RectTransform FirstStageRow
    {
        get
        {
            if (IsNew) return Shell.Stages != null ? Shell.Stages.FirstRow : null;
            // 古い一覧：名前や絵のあるカード（地図の上の点は除く）。解放済みで未クリアの最初
            StageCardUI fallback = null;
            foreach (StageCardUI c in Object.FindObjectsOfType<StageCardUI>())
            {
                if (c.Stage == null || !c.gameObject.activeInHierarchy) continue;
                if (c.stageNameText == null && c.stageImage == null) continue;
                if (fallback == null) fallback = c;
                if (StageProgress.IsUnlocked(c.Stage) && !StageProgress.IsCleared(c.Stage)) return (RectTransform)c.transform;
            }
            return fallback != null ? (RectTransform)fallback.transform : null;
        }
    }

    public static bool StageSheetOpen
    {
        get
        {
            if (IsNew) return StageSheet.Current != null;
            StageSelectManager s = OldSelect;
            return s != null && s.stageDetailPanel != null && s.stageDetailPanel.activeInHierarchy;
        }
    }

    public static RectTransform ChallengeButton
    {
        get
        {
            if (IsNew) return StageSheet.Current != null && StageSheet.Current.ChallengeButton != null ? (RectTransform)StageSheet.Current.ChallengeButton.transform : null;
            StageSelectManager s = OldSelect;
            Transform t = s != null && s.stageDetailPanel != null ? s.stageDetailPanel.transform.Find("ChallengeButton") : null;
            if (t == null && s != null && s.challengeButton != null) t = s.challengeButton.transform;
            return t as RectTransform;
        }
    }

    // 装備の変更
    public static bool EquipOpen
    {
        get
        {
            if (IsNew) return Shell.Equip != null && Shell.IsPushed(Shell.Equip);
            EquipmentPanelUI p = OldEquip;
            return p != null && p.equipmentPanel != null && p.equipmentPanel.activeInHierarchy;
        }
    }
    public static Button SkillTabButton => IsNew ? (Shell.Equip != null ? Shell.Equip.SkillTabButton : null) : BuildScreen.Current != null ? BuildScreen.Current.SkillTabButton : OldEquip?.skillTabButton;
    public static Button EquipCloseButton
    {
        get
        {
            if (IsNew) return Shell.Equip != null ? Shell.Equip.CloseButton : null;
            if (BuildScreen.Current != null) return BuildScreen.Current.CloseButton;
            EquipmentPanelUI p = OldEquip;
            return p != null && p.equipmentPanel != null ? HomeTutorial.FindCloseButton(p.equipmentPanel) : null;
        }
    }

    // ★ 2026-11-05 ビルドの画面は「行を押して選ぶ → 下の赤いボタン」の2段。そのボタンと、選んであるか
    public static Button EquipMainButton => !IsNew && BuildScreen.Current != null ? BuildScreen.Current.MainButton : null;
    public static bool EquipRowPicked(object o) => !IsNew && BuildScreen.Current != null && BuildScreen.Current.IsPicked(o);

    public static RectTransform FindEquipRow(System.Func<object, bool> match)
    {
        if (IsNew) return EquipOpen ? Shell.Equip.FindRow(match) : null;
        if (BuildScreen.Current != null) return BuildScreen.Current.FindRow(match);
        foreach (EquipItemUI card in Object.FindObjectsOfType<EquipItemUI>())
            if (card.Item != null && card.gameObject.activeInHierarchy && match(card.Item)) return (RectTransform)card.transform;
        foreach (SkillEquipItemUI card in Object.FindObjectsOfType<SkillEquipItemUI>())
            if (card.SkillItem != null && card.gameObject.activeInHierarchy && card.GetComponentInParent<EquipmentPanelUI>() != null && match(card.SkillItem))
                return (RectTransform)card.transform;
        return null;
    }

    // 強化（新しい画面の時だけ。古い画面は UpgradePanelUI を直接使う）
    public static ForgeView Forge => IsNew ? Shell.Forge : null;

    // 死神ショップ
    public static Button DeathShopButton
    {
        get
        {
            foreach (Button b in Resources.FindObjectsOfTypeAll<Button>())
                if (b != null && b.name == "DeathShopButton" && b.gameObject.scene.IsValid() && b.gameObject.activeInHierarchy) return b;
            return null;
        }
    }

    public static bool ReaperOpen
    {
        get
        {
            if (IsNew) return ReaperSheet.Current != null;
            DeathShopPanelUI p = OldReaper;
            return p != null && p.deathShopPanel != null && p.deathShopPanel.activeInHierarchy;
        }
    }

    public static RectTransform ReaperBuyTarget(DeathShopItemData item)
    {
        if (IsNew)
        {
            if (HomeKit.OpenConfirmYes != null) return (RectTransform)HomeKit.OpenConfirmYes.transform;
            return ReaperSheet.Current != null ? ReaperSheet.Current.FindRow(item) : null;
        }
        DeathShopPanelUI p = OldReaper;
        if (p == null || p.deathShopPanel == null || item == null) return null;
        foreach (TMPro.TextMeshProUGUI t in p.deathShopPanel.GetComponentsInChildren<TMPro.TextMeshProUGUI>())
        {
            if (t.text != item.itemName) continue;
            Transform card = t.transform.parent;
            if (card == null) continue;
            Button b = card.GetComponentInChildren<Button>();
            if (b != null) return (RectTransform)b.transform;
        }
        return null;
    }

    public static RectTransform ReaperCloseButton
    {
        get
        {
            if (IsNew) return ReaperSheet.Current != null && ReaperSheet.Current.CloseButton != null ? (RectTransform)ReaperSheet.Current.CloseButton.transform : null;
            DeathShopPanelUI p = OldReaper;
            Button c = p != null && p.deathShopPanel != null ? HomeTutorial.FindCloseButton(p.deathShopPanel) : null;
            return c != null ? (RectTransform)c.transform : null;
        }
    }
}
