using UnityEngine;
using UnityEngine.UI;

// ★ 物語の案内（チュートリアル）が、ホームの部品を指すための窓口（2026-11-04）
//   案内はここだけを見ればよい。2026-11-14 試作の新しいホーム（Home2）は消したので、古いシーンの部品だけ
public static class HomeUI
{
    static HomeExpeditionView OldView => Object.FindObjectOfType<HomeExpeditionView>();
    static EquipmentPanelUI OldEquip => Object.FindObjectOfType<EquipmentPanelUI>(true);
    static StageSelectManager OldSelect => Object.FindObjectOfType<StageSelectManager>();
    static DeathShopPanelUI OldReaper => Object.FindObjectOfType<DeathShopPanelUI>(true);

    // 討伐タブ
    public static Button DepartButton => OldView?.DepartButton;
    public static Button ChangeEquipButton => OldView?.ChangeEquipButton;
    // 「出発」がステージ選択を開く
    public static Button StageButton => OldView?.DepartButton;
    public static RectTransform EquippedArea => OldView?.transform.Find("QuickEquipArea") as RectTransform;

    // ★ 2026-11-15 討伐タブの所持品（クイック装備。札を 1 回押すと付け外し）。案内はここの札を指す
    static QuickEquipUI Quick => OldView != null ? OldView.GetComponentInChildren<QuickEquipUI>(true) : null;
    public static bool QuickOnSkillTab => Quick != null && Quick.CurrentTab == QuickEquipUI.QuickEquipTab.Skill;
    public static void QuickShowWeapons() { QuickEquipUI q = Quick; if (q != null) q.OnWeaponTabButton(); }
    public static RectTransform QuickSkillTabButton => EquippedArea != null ? EquippedArea.Find("SkillTabButton") as RectTransform : null;
    // その持ち物の札（見えている分だけ作られるので、無い時は null）
    public static RectTransform FindQuickCard(System.Func<object, bool> match)
    {
        QuickEquipUI q = Quick;
        if (q == null) return null;
        foreach (QuickEquipItemUI card in q.GetComponentsInChildren<QuickEquipItemUI>())
            if (card.Item != null && match(card.Item)) return (RectTransform)card.transform;
        foreach (SkillEquipItemUI card in q.GetComponentsInChildren<SkillEquipItemUI>())
            if (card.SkillItem != null && match(card.SkillItem)) return (RectTransform)card.transform;
        return null;
    }

    // 討伐依頼（ステージ選択）
    public static bool StagesOpen
    {
        get
        {
            HomeSceneManager h = HomeSceneManager.Instance;
            return h != null && h.stageSelectPanel != null && h.stageSelectPanel.activeInHierarchy;
        }
    }

    public static RectTransform FirstStageRow
    {
        get
        {
            // 名前や絵のあるカード（地図の上の点は除く）。解放済みで未クリアの最初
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
            StageSelectManager s = OldSelect;
            return s != null && s.stageDetailPanel != null && s.stageDetailPanel.activeInHierarchy;
        }
    }

    public static RectTransform ChallengeButton
    {
        get
        {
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
            EquipmentPanelUI p = OldEquip;
            return p != null && p.equipmentPanel != null && p.equipmentPanel.activeInHierarchy;
        }
    }
    public static Button SkillTabButton => BuildScreen.Current != null ? BuildScreen.Current.SkillTabButton : OldEquip?.skillTabButton;
    public static Button EquipCloseButton
    {
        get
        {
            if (BuildScreen.Current != null) return BuildScreen.Current.CloseButton;
            EquipmentPanelUI p = OldEquip;
            return p != null && p.equipmentPanel != null ? HomeTutorial.FindCloseButton(p.equipmentPanel) : null;
        }
    }

    // ★ 2026-11-05 ビルドの画面は「行を押して選ぶ → 下の赤いボタン」の2段。そのボタンと、選んであるか
    public static bool EquipRowPicked(object o) => BuildScreen.Current != null && BuildScreen.Current.IsPicked(o);

    public static RectTransform FindEquipRow(System.Func<object, bool> match)
    {
        if (BuildScreen.Current != null) return BuildScreen.Current.FindRow(match);
        foreach (EquipItemUI card in Object.FindObjectsOfType<EquipItemUI>())
            if (card.Item != null && card.gameObject.activeInHierarchy && match(card.Item)) return (RectTransform)card.transform;
        foreach (SkillEquipItemUI card in Object.FindObjectsOfType<SkillEquipItemUI>())
            if (card.SkillItem != null && card.gameObject.activeInHierarchy && card.GetComponentInParent<EquipmentPanelUI>() != null && match(card.SkillItem))
                return (RectTransform)card.transform;
        return null;
    }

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
            DeathShopPanelUI p = OldReaper;
            return p != null && p.deathShopPanel != null && p.deathShopPanel.activeInHierarchy;
        }
    }

    public static RectTransform ReaperBuyTarget(DeathShopItemData item)
    {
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
            DeathShopPanelUI p = OldReaper;
            Button c = p != null && p.deathShopPanel != null ? HomeTutorial.FindCloseButton(p.deathShopPanel) : null;
            return c != null ? (RectTransform)c.transform : null;
        }
    }
}
