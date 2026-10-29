using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;

// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
// ★ 2章：ステージの前に、属性の武器を装備させる案内（ホーム。2026-10-28）
//   2ステージの前：1ステージで奪った見習いの杖（魔法の遠距離）を装備させる（物理の盾をすり抜けるところを見せるため）
//   3ステージの前：2ステージで奪った葉の障壁（魔法の盾）を装備させる（魔法の弾を防ぐため）
//   挑戦ボタン（StageSelectManager.OnChallengeButton）から呼ぶ。持っていない・装備済み・見終えた時は何もしない。
//   押す所は 0章の案内と同じ部品（指・光る角・操作ヒント。HomeTutorial）で示し、装備画面を閉じたらそのステージへ進む
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
public class Chapter2HomeTutorial : MonoBehaviour
{
    const string WeaponFolder = "WeaponData/Chapter2/";

    struct Step
    {
        public string id, file, title, body;
    }

    static Step? StepFor(int index)
    {
        if (index == 1) return new Step
        {
            id = "ch2_equip_magic_weapon", file = "P2_ApprenticeStaff", title = "魔法の武器",
            body = "見習いの杖は、魔法の弾を撃つ。\n魔法の弾は、物理の盾では防がれない。装備して、盾を持つエルフに撃ってみよう。",
        };
        if (index == 2) return new Step
        {
            id = "ch2_equip_magic_shield", file = "P2_LeafBarrier", title = "魔法の盾",
            body = "この先のエルフは、魔法の弾を撃ってくる。物理の盾では防げない。\n奪った葉の障壁（魔法の盾）を装備しよう。",
        };
        return null;
    }

    // 2章のステージの番号（0から）。2章でなければ -1
    public static int StageIndex(StageData stage)
    {
        if (stage == null) return -1;
        foreach (ContinentData c in Resources.LoadAll<ContinentData>("StageData"))
            if (c != null && c.continentNumber == 2 && c.stages != null) return c.stages.IndexOf(stage);
        return -1;
    }

    Step step;
    StageData stage;
    InventoryItem target;

    // 案内を始めたら true（呼び出し側は、すぐにステージへ進まない）
    public static bool StartIfNeeded(StageData stage)
    {
        if (InventoryManager.Instance == null) return false;
        Step? s = StepFor(StageIndex(stage));
        if (s == null || TutorialProgress.IsCompleted(s.Value.id)) return false;
        WeaponData weapon = Resources.Load<WeaponData>(WeaponFolder + s.Value.file);
        InventoryItem item = weapon == null ? null : InventoryManager.Instance.WeaponInventory.Find(i => i.weaponData == weapon);
        if (item == null) return false;                // まだ持っていない（奪えなかった）時は案内しない
        if (item.isEquipped) { TutorialProgress.MarkCompleted(s.Value.id); return false; }

        Chapter2HomeTutorial t = new GameObject("Chapter2HomeTutorial").AddComponent<Chapter2HomeTutorial>();
        t.step = s.Value; t.stage = stage; t.target = item;
        return true;
    }

    IEnumerator Start()
    {
        StoryUI.Ensure();
        TutorialInputBlock.Begin();

        StageSelectManager select = FindObjectOfType<StageSelectManager>();
        if (select != null) select.OnCloseDetailButton();
        yield return new WaitForSecondsRealtime(0.4f);

        WeaponData w = target.weaponData;
        yield return HomeTutorial.Card(step.title, step.body, w.iconSprite != null ? w.iconSprite : w.weaponSprite);

        EquipmentPanelUI panel = FindObjectOfType<EquipmentPanelUI>(true);
        if (panel != null && panel.equipmentPanel != null)
        {
            if (!panel.equipmentPanel.activeInHierarchy) panel.OpenPanel();
            yield return null;
            panel.SwitchTab(EquipmentTab.Weapon);
            yield return new WaitForSecondsRealtime(0.3f);

            // 枠がいっぱいなら、ほかの武器を1つ外す → 装備する
            if (!target.isEquipped && HomeTutorial.EquippedCount() >= GameManager.WeaponEquipSlots)
                yield return HomeTutorial.GuideOn("外す", () => HomeTutorial.FindEquipCard(i => i.isEquipped && i != target),
                    () => HomeTutorial.EquippedCount() < GameManager.WeaponEquipSlots);
            yield return HomeTutorial.GuideOn("装備", () => HomeTutorial.FindEquipCard(i => i == target), () => target.isEquipped);

            Button close = HomeTutorial.FindCloseButton(panel.equipmentPanel);
            if (close != null && panel.equipmentPanel.activeInHierarchy)
                yield return HomeTutorial.GuideOn("閉じる", () => (RectTransform)close.transform, () => !panel.equipmentPanel.activeInHierarchy);
        }

        TutorialProgress.MarkCompleted(step.id);
        TutorialInputBlock.End();
        if (SaveManager.Instance != null) SaveManager.Instance.Save();
        if (GameManager.Instance != null) GameManager.Instance.currentStageData = stage;
        SceneManager.LoadScene(stage.sceneName);
    }

    void OnDestroy() => TutorialInputBlock.End();
}
