using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;

// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
// ★ 2章：ステージの前に、属性の武器を装備させる案内（ホーム。2026-10-28、2026-10-29 作り直し）
//   2ステージの前：1ステージで奪った宿木の杖（魔法の遠距離）と葉守りの短剣（魔法の守り）を、続けて装備させる
//     （2ステージで、魔法の弾が物理の盾をすり抜けるところと、敵の魔法の弾を防ぐところを見せるため）
//   挑戦ボタン（StageSelectManager.OnChallengeButton）から呼ぶ。持っていない・装備済み・見終えた物は飛ばす。
//   押す所は 0章の案内と同じ部品（指・光る角・操作ヒント。HomeTutorial）で示し、装備画面を閉じたらそのステージへ進む
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
public class Chapter2HomeTutorial : MonoBehaviour
{
    const string WeaponFolder = "WeaponData/Chapter2/";

    struct Step
    {
        public string id, file, title, body;
    }

    static Step[] StepsFor(int index)
    {
        if (index == 1) return new[]
        {
            new Step
            {
                id = "ch2_equip_mistletoe_staff", file = "P2_MistletoeStaff", title = "魔法の武器",
                body = "宿木の杖は、魔法の弾を撃つ。\n魔法の弾は、物理の盾では防がれない。装備して、盾を持つエルフに撃ってみよう。",
            },
            new Step
            {
                id = "ch2_equip_leaf_ward_dagger", file = "P2_LeafWardDagger", title = "魔法の守り",
                body = "この先のエルフは、魔法の弾を撃ってくる。物理の盾では防げない。\n葉守りの短剣（魔法の守り）を装備しよう。近づく魔法の弾を斬って打ち消す。",
            },
        };
        return new Step[0];
    }

    // 2章のステージの番号（0から）。2章でなければ -1
    public static int StageIndex(StageData stage)
    {
        if (stage == null) return -1;
        foreach (ContinentData c in Resources.LoadAll<ContinentData>("StageData"))
            if (c != null && c.continentNumber == 2 && c.stages != null) return c.stages.IndexOf(stage);
        return -1;
    }

    readonly List<(Step step, InventoryItem item)> todo = new List<(Step, InventoryItem)>();
    StageData stage;

    // 案内を始めたら true（呼び出し側は、すぐにステージへ進まない）
    public static bool StartIfNeeded(StageData stage)
    {
        if (InventoryManager.Instance == null) return false;
        List<(Step, InventoryItem)> list = new List<(Step, InventoryItem)>();
        foreach (Step s in StepsFor(StageIndex(stage)))
        {
            if (TutorialProgress.IsCompleted(s.id)) continue;
            WeaponData weapon = Resources.Load<WeaponData>(WeaponFolder + s.file);
            InventoryItem item = weapon == null ? null : InventoryManager.Instance.WeaponInventory.Find(i => i.weaponData == weapon);
            if (item == null) continue;                // まだ持っていない（奪えなかった）時は案内しない
            if (item.isEquipped) { TutorialProgress.MarkCompleted(s.id); continue; }
            list.Add((s, item));
        }
        if (list.Count == 0) return false;

        Chapter2HomeTutorial t = new GameObject("Chapter2HomeTutorial").AddComponent<Chapter2HomeTutorial>();
        t.todo.AddRange(list); t.stage = stage;
        return true;
    }

    IEnumerator Start()
    {
        StoryUI.Ensure();
        TutorialInputBlock.Begin();

        StageSelectManager select = FindObjectOfType<StageSelectManager>();
        if (select != null) select.OnCloseDetailButton();
        yield return new WaitForSecondsRealtime(0.4f);

        EquipmentPanelUI panel = FindObjectOfType<EquipmentPanelUI>(true);
        foreach (var (step, target) in todo)
        {
            WeaponData w = target.weaponData;
            yield return HomeTutorial.Card(step.title, step.body, w.iconSprite != null ? w.iconSprite : w.weaponSprite);

            if (panel != null && panel.equipmentPanel != null)
            {
                if (!panel.equipmentPanel.activeInHierarchy) panel.OpenPanel();
                yield return null;
                panel.SwitchTab(EquipmentTab.Weapon);
                yield return new WaitForSecondsRealtime(0.3f);

                // 枠がいっぱいなら、ほかの武器を1つ外す（この案内で付けた物は外さない）→ 装備する
                if (!target.isEquipped && HomeTutorial.EquippedCount() >= GameManager.WeaponEquipSlots)
                    yield return HomeTutorial.GuideOn("外す", () => HomeTutorial.FindEquipCard(i => i.isEquipped && !IsTarget(i)),
                        () => HomeTutorial.EquippedCount() < GameManager.WeaponEquipSlots);
                yield return HomeTutorial.GuideOn("装備", () => HomeTutorial.FindEquipCard(i => i == target), () => target.isEquipped);
            }
            TutorialProgress.MarkCompleted(step.id);
        }

        if (panel != null && panel.equipmentPanel != null)
        {
            Button close = HomeTutorial.FindCloseButton(panel.equipmentPanel);
            if (close != null && panel.equipmentPanel.activeInHierarchy)
                yield return HomeTutorial.GuideOn("閉じる", () => (RectTransform)close.transform, () => !panel.equipmentPanel.activeInHierarchy);
        }

        TutorialInputBlock.End();
        if (SaveManager.Instance != null) SaveManager.Instance.Save();
        if (GameManager.Instance != null) GameManager.Instance.currentStageData = stage;
        SceneManager.LoadScene(stage.sceneName);
    }

    bool IsTarget(InventoryItem i)
    {
        foreach (var t in todo) if (t.item == i) return true;
        return false;
    }

    void OnDestroy() => TutorialInputBlock.End();
}
