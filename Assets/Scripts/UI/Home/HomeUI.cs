using UnityEngine;
using UnityEngine.UI;

// ★ 物語の案内（チュートリアル）が、ホームの部品を指すための窓口（2026-11-04）
//   案内はここだけを見ればよい。2026-11-14 試作の新しいホーム（Home2）は消したので、古いシーンの部品だけ
public static class HomeUI
{
    static HomeMenuView View => Object.FindObjectOfType<HomeMenuView>(true);
    static EquipmentPanelUI OldEquip => Object.FindObjectOfType<EquipmentPanelUI>(true);
    static StageSelectManager OldSelect => Object.FindObjectOfType<StageSelectManager>();
    static DeathShopPanelUI OldReaper => Object.FindObjectOfType<DeathShopPanelUI>(true);

    // ★ 2026-11-25 新しいホーム（HomeMenuView）：マップ・装備・店・図鑑のボタン
    //   0 章の案内は、マップのボタンを「出発」に使う（DepartButton）
    public static Button DepartButton => View?.MapButton;
    public static Button ChangeEquipButton => View?.EquipButton;
    public static Button StageButton => View?.MapButton;
    public static Button MapOpenButton => View?.OpenMapButton;   // 横の「マップ」（ステージ選択の縦の道を開く。世界の案内が使う）

    // 前の下の帯のタブの名前で、今の入口のボタンを返す（案内用）
    //   強化は装備の画面の中（「鍛える」）。装備の画面が開いていなければ、まず装備のボタン
    public static RectTransform NavButton(string name)
    {
        HomeMenuView v = View;
        if (v == null) return null;
        Button b = null;
        switch (name)
        {
            case "ShopButton": b = v.ShopButton; break;
            case "EncyclopediaButton": b = v.CodexButton; break;
            case "ExpeditionButton": b = v.MapButton; break;
            case "StrengthenButton":
                b = EquipOpen && BuildScreen.Current != null ? BuildScreen.Current.StrengthenButton : v.EquipButton;
                break;
        }
        return b != null && b.gameObject.activeInHierarchy ? (RectTransform)b.transform : null;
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
            // ★ 2026-11-27 縦の道があれば、その「今ここ」の札
            RectTransform routeRow = StageRouteView.CurrentRow;
            if (routeRow != null) return routeRow;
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
    // ★ 2026-12-07 装備の画面は前に開いていた種類（武器・スキル・アクセサリ）で開く。案内は種類を確かめてから行を探す
    public static Button WeaponTabButton => BuildScreen.Current != null ? BuildScreen.Current.WeaponTabButton : null;
    public static int EquipKind => BuildScreen.Current != null ? BuildScreen.Current.Tab : 0;   // 0 武器 1 スキル 2 アクセサリ
    public static void ShowEquipKind(int kind) { if (BuildScreen.Current != null) BuildScreen.Current.ShowKind(kind); }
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
    // ★ 2026-11-27 行を押すと見比べの板に出る「装備する／外す」（案内が指す）
    public static RectTransform EquipActionFor(object item) => BuildScreen.Current != null ? BuildScreen.Current.CompareActionFor(item) : null;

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
