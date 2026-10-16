using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Events;
using UnityEngine.SceneManagement;
using System.Collections;
using System.Collections.Generic;

// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
// ★ 0章のチュートリアル（ホームでの装備の案内）。docs/STORY_IMPL.md §7
//
// 次の0章のステージに StageData.homeEquipWeapon があり、まだ装備していなければ、
// ホーム画面で「外す（装備枠が埋まっている時）→ 装備 → 出発」と案内する。出発で、そのステージへ進む。
//   ② の前：①で奪った槍
//   ③ の前：②で奪った盾
// StageData.grantSkill（②の回復スキル）は、ここで持たせて装備しておく。
// 0章の間は、武器の装備枠を3つにする（木の枝・石＋奪った武器）。
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
public class HomeTutorial : MonoBehaviour
{
    // 操作ヒント
    const string HintUnequip = "外す";
    const string HintEquip = "装備";
    const string HintDepart = "出発";

    const int Chapter0WeaponSlots = 3;

    StageData stage;
    bool departed;

    // 案内が必要なら始めて true（呼び出し側は、すぐにステージへ進まない）
    public static bool StartIfNeeded(StageData stage)
    {
        if (stage == null || InventoryManager.Instance == null) return false;

        GrantSkill(stage.grantSkill);
        if (stage.homeEquipWeapon == null) return false;

        // 0章の間は武器の装備枠を3つに（木の枝・石＋奪った武器）
        if (GameManager.Instance != null && GameManager.Instance.maxWeaponEquipSlots < Chapter0WeaponSlots)
            GameManager.Instance.maxWeaponEquipSlots = Chapter0WeaponSlots;

        InventoryItem item = FindOrAddWeapon(stage.homeEquipWeapon);
        if (item == null || item.isEquipped) return false;

        HomeTutorial tutorial = new GameObject("HomeTutorial").AddComponent<HomeTutorial>();
        tutorial.stage = stage;
        return true;
    }

    // 回復スキルなど：持っていなければ持たせて、装備しておく
    static void GrantSkill(SkillData skill)
    {
        if (skill == null) return;
        InventoryManager inv = InventoryManager.Instance;
        SkillInventoryItem owned = inv.SkillInventory.Find(s => s.skillData == skill);
        if (owned == null) owned = inv.AddSkill(skill);
        if (!owned.isEquipped) inv.ToggleSkillEquip(owned.uniqueId);
    }

    static InventoryItem FindOrAddWeapon(WeaponData weapon)
    {
        InventoryManager inv = InventoryManager.Instance;
        InventoryItem item = inv.WeaponInventory.Find(i => i.weaponData == weapon);
        if (item == null) item = inv.AddWeapon(weapon, 1);
        item.isFavorite = true;   // クイック装備の一覧に出す
        return item;
    }

    IEnumerator Start()
    {
        StoryUI.Ensure();

        // 討伐タブの、武器のクイック装備を開く
        HomeSceneManager home = FindObjectOfType<HomeSceneManager>();
        if (home != null) home.SwitchTab(HomeTab.Expedition);
        yield return null;
        QuickEquipUI quick = FindObjectOfType<QuickEquipUI>();
        if (quick != null) quick.OnWeaponTabButton();
        yield return null;

        InventoryItem target = FindOrAddWeapon(stage.homeEquipWeapon);
        if (quick != null) quick.RefreshList();
        yield return null;

        // 装備枠が埋まっていたら、先に1つ外す
        if (!target.isEquipped && EquippedCount() >= GameManager.WeaponEquipSlots)
        {
            QuickEquipItemUI card = FindCard(i => i.isEquipped && i != target);
            HintHandle hint = card != null ? StoryUI.ShowHintOnUI(HintUnequip, (RectTransform)card.transform) : null;
            while (EquippedCount() >= GameManager.WeaponEquipSlots) yield return null;
            if (hint != null) hint.Dismiss();
        }

        // 奪った武器を装備する
        if (!target.isEquipped)
        {
            QuickEquipItemUI card = FindCard(i => i == target);
            HintHandle hint = card != null ? StoryUI.ShowHintOnUI(HintEquip, (RectTransform)card.transform) : null;
            while (!target.isEquipped) yield return null;
            if (hint != null) hint.Dismiss();
        }

        // 出発：このボタンで、次の0章のステージへ進む
        HomeExpeditionView view = FindObjectOfType<HomeExpeditionView>();
        Button depart = view != null ? view.DepartButton : null;
        if (depart == null)
        {
            Depart();
            yield break;
        }
        for (int i = 0; i < depart.onClick.GetPersistentEventCount(); i++)
            depart.onClick.SetPersistentListenerState(i, UnityEventCallState.Off);
        depart.onClick.RemoveAllListeners();
        depart.onClick.AddListener(Depart);
        HintHandle departHint = StoryUI.ShowHintOnUI(HintDepart, (RectTransform)depart.transform);
        while (!departed) yield return null;
        departHint.Dismiss();
    }

    void Depart()
    {
        if (departed) return;
        departed = true;
        if (SaveManager.Instance != null) SaveManager.Instance.Save();
        if (GameManager.Instance != null) GameManager.Instance.currentStageData = stage;
        SceneManager.LoadScene(stage.sceneName);
    }

    static int EquippedCount() =>
        InventoryManager.Instance != null ? InventoryManager.Instance.GetEquippedWeapons().Count : 0;

    static QuickEquipItemUI FindCard(System.Func<InventoryItem, bool> match)
    {
        foreach (QuickEquipItemUI card in FindObjectsOfType<QuickEquipItemUI>())
            if (card.Item != null && match(card.Item)) return card;
        return null;
    }
}
