using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Events;
using UnityEngine.SceneManagement;
using System.Collections;
using System.Collections.Generic;

// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
// ★ 0章のチュートリアル（ホームでの装備の案内）。docs/STORY_IMPL.md §7
//
// 次の0章のステージに StageData.homeEquipWeapon があり、まだ装備していなければ、ホーム画面で
// 「そうびを変える（装備画面を開く）→ 外す（装備枠が埋まっている時）→ 装備 → 閉じる → 出発」と案内する。
// 出発で、そのステージへ進む。下のクイック装備の欄は、お気に入りと装備中の物だけなので使わない。
//   ② の前：①で奪った槍
//   ③ の前：②で奪った盾
// StageData.grantSkill（②の回復スキル）は、ここで持たせて装備しておく。
// 0章の間は、武器の装備枠を3つにする（木の枝・石＋奪った武器）。
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
public class HomeTutorial : MonoBehaviour
{
    // 操作ヒント
    const string HintOpen = "開く";
    const string HintUnequip = "外す";
    const string HintEquip = "装備";
    const string HintClose = "閉じる";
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
        return item;
    }

    IEnumerator Start()
    {
        StoryUI.Ensure();

        HomeSceneManager home = FindObjectOfType<HomeSceneManager>();
        if (home != null) home.SwitchTab(HomeTab.Expedition);
        yield return null;

        InventoryItem target = FindOrAddWeapon(stage.homeEquipWeapon);
        HomeExpeditionView view = FindObjectOfType<HomeExpeditionView>();
        EquipmentPanelUI panel = FindObjectOfType<EquipmentPanelUI>(true);

        if (!target.isEquipped && panel != null && panel.equipmentPanel != null)
        {
            // そうびを変える：装備画面を開く
            Button change = view != null ? view.ChangeEquipButton : null;
            if (!panel.equipmentPanel.activeInHierarchy && change != null)
            {
                yield return GuideOn(HintOpen, () => (RectTransform)change.transform,
                    () => panel.equipmentPanel.activeInHierarchy);
            }

            // 装備枠が埋まっていたら、先に1つ外す
            if (EquippedCount() >= GameManager.WeaponEquipSlots)
            {
                yield return GuideOn(HintUnequip, () => FindEquipCard(i => i.isEquipped && i != target),
                    () => EquippedCount() < GameManager.WeaponEquipSlots);
            }

            // 奪った武器を装備する
            yield return GuideOn(HintEquip, () => FindEquipCard(i => i == target), () => target.isEquipped);

            // 閉じる
            Button close = FindCloseButton(panel.equipmentPanel);
            if (close != null && panel.equipmentPanel.activeInHierarchy)
            {
                yield return GuideOn(HintClose, () => (RectTransform)close.transform,
                    () => !panel.equipmentPanel.activeInHierarchy);
            }
        }

        // 出発：このボタンで、次の0章のステージへ進む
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
        yield return GuideOn(HintDepart, () => (RectTransform)depart.transform, () => departed);
    }

    // 部品の上にヒントと金色の枠を出し、done になるまで待つ。
    //   一覧は作り直されることがあるので、部品は探し直し続ける（変わったら出し直す）
    IEnumerator GuideOn(string text, System.Func<RectTransform> find, System.Func<bool> done)
    {
        RectTransform current = null;
        HintHandle hint = null;
        UIHighlight frame = null;
        while (!done())
        {
            RectTransform found = find();
            if (found != current)
            {
                if (hint != null) hint.Dismiss();
                if (frame != null) frame.Off();
                hint = null;
                frame = null;
                current = found;
                if (current != null)
                {
                    hint = StoryUI.ShowHintOnUI(text, current);
                    frame = UIHighlight.On(current);
                }
            }
            yield return null;
        }
        if (hint != null) hint.Dismiss();
        if (frame != null) frame.Off();
        yield return new WaitForSecondsRealtime(0.2f);
    }

    static RectTransform FindEquipCard(System.Func<InventoryItem, bool> match)
    {
        foreach (EquipItemUI card in FindObjectsOfType<EquipItemUI>())
            if (card.Item != null && card.gameObject.activeInHierarchy && match(card.Item))
                return (RectTransform)card.transform;
        return null;
    }

    // 装備画面の「閉じる」ボタン（名前に Close を含むボタン）
    static Button FindCloseButton(GameObject panel)
    {
        foreach (Button b in panel.GetComponentsInChildren<Button>(true))
            if (b.name.Contains("Close")) return b;
        return null;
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

}
