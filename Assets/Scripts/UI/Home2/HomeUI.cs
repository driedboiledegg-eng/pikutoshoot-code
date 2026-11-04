using UnityEngine;
using UnityEngine.UI;

// ★ 物語の案内（チュートリアル）が、新しいホームUIの部品を指すための窓口（2026-11-04）
//   画面の作りが変わっても、案内はここだけを見ればよい
public static class HomeUI
{
    static HomeShell Shell => HomeShell.Instance;

    // 討伐タブ
    public static Button DepartButton => Shell != null && Shell.Hunt != null ? Shell.Hunt.DepartButton : null;
    public static Button ChangeEquipButton => Shell != null && Shell.Hunt != null ? Shell.Hunt.ChangeEquipButton : null;
    public static Button StageButton => Shell != null && Shell.Hunt != null ? Shell.Hunt.StageButton : null;
    public static RectTransform EquippedArea => Shell != null && Shell.Hunt != null ? Shell.Hunt.EquippedArea : null;

    // 討伐依頼（ステージ選択）
    public static bool StagesOpen => Shell != null && Shell.Stages != null && Shell.IsPushed(Shell.Stages);
    public static RectTransform FirstStageRow => Shell != null && Shell.Stages != null ? Shell.Stages.FirstRow : null;
    public static bool StageSheetOpen => StageSheet.Current != null;
    public static RectTransform ChallengeButton => StageSheet.Current != null && StageSheet.Current.ChallengeButton != null ? (RectTransform)StageSheet.Current.ChallengeButton.transform : null;

    // 装備の変更
    public static bool EquipOpen => Shell != null && Shell.Equip != null && Shell.IsPushed(Shell.Equip);
    public static Button SkillTabButton => Shell != null && Shell.Equip != null ? Shell.Equip.SkillTabButton : null;
    public static Button EquipCloseButton => Shell != null && Shell.Equip != null ? Shell.Equip.CloseButton : null;
    public static RectTransform FindEquipRow(System.Func<object, bool> match) => EquipOpen ? Shell.Equip.FindRow(match) : null;

    // 強化
    public static ForgeView Forge => Shell != null ? Shell.Forge : null;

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
    public static bool ReaperOpen => ReaperSheet.Current != null;
    public static RectTransform ReaperBuyTarget(DeathShopItemData item)
    {
        if (HomeKit.OpenConfirmYes != null) return (RectTransform)HomeKit.OpenConfirmYes.transform;
        return ReaperSheet.Current != null ? ReaperSheet.Current.FindRow(item) : null;
    }
    public static RectTransform ReaperCloseButton => ReaperSheet.Current != null && ReaperSheet.Current.CloseButton != null ? (RectTransform)ReaperSheet.Current.CloseButton.transform : null;
}
