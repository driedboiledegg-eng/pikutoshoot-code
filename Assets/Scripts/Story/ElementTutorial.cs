using System.Collections;
using UnityEngine;

// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
// ★ 2章：属性のチュートリアル（戦闘中。2026-10-28、2026-10-29 作り直し）
//   1ステージ：見習い術士・障壁番を初めて倒すと、宿木の杖（魔法の遠距離）・葉守りの短剣（魔法の守り）を
//              1本ずつ必ず奪える（EnemyController.guaranteedFirstWeapon。ここでは何もしない）
//   2ステージ：魔法の弾が、エルフの盾持ちの粗末な盾（物理）をすり抜けた時に説明。
//              敵（見習い術士）の魔法の弾が初めて近づいた時に説明。装備した葉守りの短剣が防いだら一言
//   ステージの前の装備の案内は Chapter2HomeTutorial。どれも一度だけ（TutorialProgress）
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
public class ElementTutorial : MonoBehaviour
{
    public const string IdGuardFail = "ch2_magic_through_shield";
    public const string IdMagicBullet = "ch2_magic_bullet_ward";   // 2026-10-29 作り直したので名前を変えた

    const string GuardFailTitle = "物理の盾は、魔法を防げない";
    const string GuardFailBody = "粗末な木の盾のような物理の盾は、魔法の弾を止められない。\n魔法の弾は、魔法の守り（葉守りの短剣など）でしか打ち消せない。";
    const string MagicTitle = "魔法の弾";
    const string MagicBody = "見習い術士は、魔法の弾を撃ってくる。物理の盾では防げない。\n装備した葉守りの短剣（魔法の守り）が、近づく魔法の弾を斬って打ち消す。";
    const string BlockedWhisper = "葉守りの短剣が、魔法の弾を打ち消した";

    bool guardFailShown, magicShown, blockWhispered, cardOpen;

    // 戦闘の始めに呼ぶ（StageScrollManager.Start）
    public static void StartIfNeeded()
    {
        if (StoryProgress.CurrentStageChapter != 2 || GameManager.Instance == null) return;
        StageData stage = GameManager.Instance.currentStageData;
        int index = Chapter2HomeTutorial.StageIndex(stage);
        if (index != 1) return;   // 2ステージだけ
        if (TutorialProgress.IsCompleted(IdGuardFail) && TutorialProgress.IsCompleted(IdMagicBullet)) return;
        ElementTutorial t = new GameObject("ElementTutorial").AddComponent<ElementTutorial>();
        t.guardFailShown = TutorialProgress.IsCompleted(IdGuardFail);
        t.magicShown = TutorialProgress.IsCompleted(IdMagicBullet);
        t.blockWhispered = t.magicShown;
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
        if (guardFailShown || cardOpen) return;
        guardFailShown = true;
        TutorialProgress.MarkCompleted(IdGuardFail);
        StartCoroutine(Card(GuardFailTitle, GuardFailBody, Icon("P2_MistletoeStaff")));
    }

    // 2ステージ：敵の魔法の弾が、プレイヤーの近くに来た
    void Update()
    {
        if (magicShown || cardOpen) return;
        PlayerController p = PlayerController.Current;
        if (p == null) return;
        foreach (WeaponProjectile proj in WeaponProjectile.Active)
        {
            if (proj == null || !proj.isEnemyProjectile || proj.element != WeaponElement.Magic) continue;
            if (Vector2.Distance(proj.transform.position, p.transform.position) > 4.5f) continue;
            magicShown = true;
            TutorialProgress.MarkCompleted(IdMagicBullet);
            StartCoroutine(Card(MagicTitle, MagicBody, Icon("P2_LeafWardDagger")));
            break;
        }
    }

    // 2ステージ：説明の後、初めて防いだ時に一言
    void OnPlayerBlocked(Vector3 pos)
    {
        if (!magicShown || blockWhispered || cardOpen) return;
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
