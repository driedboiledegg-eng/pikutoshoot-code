using System.Collections;
using UnityEngine;

// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
// ★ 2章：魔法の守りの説明（ホーム。2026-10-29 作り直し）
//   2章1ステージの最初の Wave に出るエルフの障壁番を倒すと、若枝の杖（魔法の守り）が必ず手に入る（EnemyController.guaranteedFirstDrop。
//   まだ持っていなくて、この案内がまだの間だけ。2026-11-15 持っている武器とは別に落とすようにした）。
//   ホームに戻った時、持っていれば一度だけ説明のカードを出す。これだけ（装備の案内・戦闘中の説明は無くした）
//   前の作り（ステージの前に装備させる案内・戦闘中の「防げない」の説明）は、進めなくなることがあったのでやめた
//   ホームの最初（Chapter0.EnterIfNeeded）から呼ぶ。地図や解放の演出・最初の案内が終わるのを待ってから出す
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
public class Chapter2HomeTutorial : MonoBehaviour
{
    public const string Id = "ch2_magic_guard_notice";
    const string WeaponPath = "WeaponData/Chapter2/P2_SaplingStaff";   // ★ 2026-11-09 葉守りの短剣は6章の護符輪に改名したので、2章の魔法の守りは若枝の杖
    const string Title = "魔法の守り";
    const string Body = "魔法の守りの杖「若枝の杖」を手に入れた。\n" +
                        "この先の魔法の攻撃は、魔法の守りの武器でしか防げない。\n" +
                        "ただし、魔法の守りの武器は、物理の攻撃を防げない。";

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
        yield return HomeTutorial.Card(Title, Body, w != null ? (w.iconSprite != null ? w.iconSprite : w.weaponSprite) : null);
        Destroy(gameObject);
    }
}
