using System.Collections;
using UnityEngine;

// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
// ★ 2章：属性のチュートリアル（戦闘中。2026-10-28）
//   1ステージ：見習い術士を初めて倒すと、見習いの杖（魔法の遠距離）を必ず奪える（EnemyController.guaranteedFirstWeapon）
//   2ステージ：魔法の弾が、エルフの盾持ちの粗末な盾（物理）をすり抜けた時に説明。
//              エルフの障壁番を初めて倒すと、葉の障壁（魔法の盾）を必ず奪える
//   3ステージ：敵の魔法の弾が初めて近づいた時に説明。装備した葉の障壁が防いだら一言
//   ステージの前の装備の案内は Chapter2HomeTutorial。どれも一度だけ（TutorialProgress）
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
public class ElementTutorial : MonoBehaviour
{
    public const string IdGuardFail = "ch2_magic_through_shield";
    public const string IdMagicBullet = "ch2_magic_bullet";

    const string GuardFailTitle = "物理の盾は、魔法を防げない";
    const string GuardFailBody = "粗末な木の盾のような物理の盾は、魔法の弾を止められない。\n魔法の弾は、魔法の盾でしか打ち消せない。";
    const string MagicTitle = "魔法の弾";
    const string MagicBody = "見習い術士は、魔法の弾を撃ってくる。物理の盾では防げない。\n装備した葉の障壁（魔法の盾）が、近づく魔法の弾を打ち消す。";
    const string BlockedWhisper = "葉の障壁が、魔法の弾を打ち消した";

    int stageIndex;
    bool guardFailShown, magicShown, blockWhispered, cardOpen;

    // 戦闘の始めに呼ぶ（StageScrollManager.Start）
    public static void StartIfNeeded()
    {
        if (StoryProgress.CurrentStageChapter != 2 || GameManager.Instance == null) return;
        StageData stage = GameManager.Instance.currentStageData;
        int index = Chapter2HomeTutorial.StageIndex(stage);
        if (index != 1 && index != 2) return;
        if (index == 1 && TutorialProgress.IsCompleted(IdGuardFail)) return;
        if (index == 2 && TutorialProgress.IsCompleted(IdMagicBullet)) return;
        new GameObject("ElementTutorial").AddComponent<ElementTutorial>().stageIndex = index;
    }

    void OnEnable()
    {
        BattleEvents.EnemyGuardFailed += OnGuardFailed;
        BattleEvents.PlayerBlocked += OnPlayerBlocked;
    }

    void OnDisable()
    {
        BattleEvents.EnemyGuardFailed -= OnGuardFailed;
        BattleEvents.PlayerBlocked -= OnPlayerBlocked;
        TutorialHold.Release(this);
    }

    // 2ステージ：物理の盾を、魔法の弾がすり抜けた
    void OnGuardFailed(Vector3 pos)
    {
        if (stageIndex != 1 || guardFailShown || cardOpen) return;
        guardFailShown = true;
        TutorialProgress.MarkCompleted(IdGuardFail);
        StartCoroutine(Card(GuardFailTitle, GuardFailBody, Icon("P2_LeafBarrier")));
    }

    // 3ステージ：敵の魔法の弾が、プレイヤーの近くに来た
    void Update()
    {
        if (stageIndex != 2 || magicShown || cardOpen) return;
        PlayerController p = PlayerController.Current;
        if (p == null) return;
        foreach (WeaponProjectile proj in WeaponProjectile.Active)
        {
            if (proj == null || !proj.isEnemyProjectile || proj.element != WeaponElement.Magic) continue;
            if (Vector2.Distance(proj.transform.position, p.transform.position) > 4.5f) continue;
            magicShown = true;
            TutorialProgress.MarkCompleted(IdMagicBullet);
            StartCoroutine(Card(MagicTitle, MagicBody, Icon("P2_LeafBarrier")));
            break;
        }
    }

    // 3ステージ：説明の後、初めて防いだ時に一言
    void OnPlayerBlocked(Vector3 pos)
    {
        if (stageIndex != 2 || !magicShown || blockWhispered || cardOpen) return;
        blockWhispered = true;
        StoryUI.Whisper(BlockedWhisper);
    }

    // 説明のカード（閉じるまで地面と敵の出現を止め、時間をゆるめる。StoryUI が遅くする）
    IEnumerator Card(string title, string body, Sprite icon)
    {
        cardOpen = true;
        TutorialHold.Hold(this);
        bool closed = false;
        StoryUI.ShowCard(title, body, icon, () => closed = true);
        while (!closed) yield return null;
        TutorialHold.Release(this);
        cardOpen = false;
    }

    static Sprite Icon(string weaponFile)
    {
        WeaponData w = Resources.Load<WeaponData>("WeaponData/Chapter2/" + weaponFile);
        return w == null ? null : (w.iconSprite != null ? w.iconSprite : w.weaponSprite);
    }
}
