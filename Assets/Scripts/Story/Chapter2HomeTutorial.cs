using System.Collections;
using UnityEngine;

// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
// ★ 2章：魔法の守りの説明（ホーム。2026-10-29 作り直し）
//   2章1ステージの最初の Wave に出るエルフの障壁番を倒すと、若枝の杖（魔法の守り）が必ず手に入る（EnemyController.guaranteedFirstDrop。
//   まだ持っていなくて、この案内がまだの間だけ。2026-11-15 持っている武器とは別に落とすようにした）。
//   ホームに戻った時、持っていれば一度だけ、知らせ「魔法の守り：魔法だけを打ち消す」を出し、所持品の若枝の杖に指（ヒント「タップ」）を出す。
//   付けなくても先へ進める：入力は止めず、付けるか・ほかの画面へ移るか・8秒たてば指は消える（2026-11-15 説明のカードはやめた）
//   前の作り（ステージの前に装備させる案内・戦闘中の「防げない」の説明）は、進めなくなることがあったのでやめた
//   ホームの最初（Chapter0.EnterIfNeeded）から呼ぶ。地図や解放の演出・最初の案内が終わるのを待ってから出す
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
public class Chapter2HomeTutorial : MonoBehaviour
{
    public const string Id = "ch2_magic_guard_notice";
    const string WeaponPath = "WeaponData/Chapter2/P2_SaplingStaff";   // ★ 2026-11-09 葉守りの短剣は6章の護符輪に改名したので、2章の魔法の守りは若枝の杖
    // 2章のステージの番号（0から）。2章でなければ -1
    public static int StageIndex(StageData stage)
    {
        if (stage == null) return -1;
        foreach (ContinentData c in Resources.LoadAll<ContinentData>("StageData"))
            if (c != null && c.continentNumber == 2 && c.stages != null) return c.stages.IndexOf(stage);
        return -1;
    }

    public static void StartIfNeeded()
    {
        if (TutorialProgress.IsCompleted(Id) || InventoryManager.Instance == null) return;
        WeaponData w = Resources.Load<WeaponData>(WeaponPath);
        if (w == null || !InventoryManager.Instance.WeaponInventory.Exists(i => i.weaponData == w)) return;
        if (FindObjectOfType<Chapter2HomeTutorial>() != null) return;
        new GameObject("Chapter2HomeTutorial").AddComponent<Chapter2HomeTutorial>();
    }

    IEnumerator Start()
    {
        // ほかの演出・案内が終わるのを待つ
        yield return new WaitForSecondsRealtime(0.5f);
        while (StageSelectManager.EffectsPlaying || FindObjectOfType<HomeIntro>() != null) yield return null;

        StoryUI.Ensure();
        WeaponData w = Resources.Load<WeaponData>(WeaponPath);
        TutorialProgress.MarkCompleted(Id);   // 先に印を付ける（途中で画面が変わっても、もう一度出て邪魔をしない）
        if (SaveManager.Instance != null) SaveManager.Instance.Save();
        StoryUI.Notice("魔法の守り：魔法だけを打ち消す");

        HomeSceneManager home = HomeSceneManager.Instance;
        InventoryManager inv = InventoryManager.Instance;
        if (home == null || inv == null || w == null || home.CurrentTab != HomeTab.Expedition) { Destroy(gameObject); yield break; }
        // ★ 2026-11-25 クイック装備を無くしたので、装備のボタン → 装備の画面の行を指す（押さなくてもよい）
        System.Func<bool> equipped = () => inv.WeaponInventory.Exists(i => i.weaponData == w && i.isEquipped);
        System.Func<bool> left = () => home == null || home.CurrentTab != HomeTab.Expedition || HomeUI.StagesOpen;
        yield return HomeTutorial.PointOn("タップ", () => HomeUI.ChangeEquipButton != null ? (RectTransform)HomeUI.ChangeEquipButton.transform : null,
            () => equipped() || left() || HomeUI.EquipOpen, 8f);
        if (HomeUI.EquipOpen && !equipped())
        {
            HomeUI.ShowEquipKind(0);   // ★ 2026-12-07 前にスキルの一覧を開いていても、武器の一覧にする
            yield return HomeTutorial.PointOn("タップ", () => HomeUI.FindEquipRow(o => o is InventoryItem i && i.weaponData == w && !i.isEquipped),
                () => equipped() || left() || !HomeUI.EquipOpen, 8f);
        }
        Destroy(gameObject);
    }
}
