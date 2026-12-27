using System.Collections.Generic;
using UnityEngine;

// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
// ★ チュートリアルで「地面の流れ」と「敵の出現」を止める
//
// StageScrollManager（地面の流れ）と EnemySpawner（敵の出現）が見る。
// 誰が止めているかを数え、全員が解除したら再開する（SlowMotion と同じ考え方）。
// シーンが変わったら自動で解除する。
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
public static class TutorialHold
{
    static readonly HashSet<object> scrollHolders = new HashSet<object>();
    static readonly HashSet<object> spawnHolders = new HashSet<object>();

    // 地面の流れを止めているか
    public static bool ScrollStopped => Alive(scrollHolders);
    // 敵の出現を止めているか
    public static bool SpawnStopped => Alive(spawnHolders) || GateLesson.HoldsGuards;   // ★ 2026-12-27 1 章 4 面：お供は、門番の大技を止めた後に出す
    public static bool Active => ScrollStopped || SpawnStopped;

    static bool Alive(HashSet<object> set)
    {
        set.RemoveWhere(h => h == null || (h is Object o && o == null));
        return set.Count > 0;
    }

    // 地面と敵の出現の両方を止める
    public static void Hold(object owner)
    {
        if (owner == null) return;
        scrollHolders.Add(owner);
        spawnHolders.Add(owner);
    }

    // 地面だけ止める（敵は出てくる。0章①の最初の撃退）
    public static void HoldScroll(object owner)
    {
        if (owner != null) scrollHolders.Add(owner);
    }

    public static void Release(object owner)
    {
        if (owner == null) return;
        scrollHolders.Remove(owner);
        spawnHolders.Remove(owner);
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetOnPlay()
    {
        scrollHolders.Clear();
        spawnHolders.Clear();
        UnityEngine.SceneManagement.SceneManager.sceneLoaded += (s, m) =>
        {
            scrollHolders.Clear();
            spawnHolders.Clear();
        };
    }
}

// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
// ★ 戦闘中の出来事の知らせ（チュートリアルの進行役などが聞く）
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
public static class BattleEvents
{
    // 敵が初めて画面に入った
    public static event System.Action<EnemyController> EnemyAppeared;
    // 敵が、防御の武器でプレイヤーの攻撃を防いだ（位置）
    public static event System.Action<Vector3> EnemyBlocked;
    // プレイヤーが、防御の武器で敵の攻撃を防いだ（位置）
    public static event System.Action<Vector3> PlayerBlocked;
    // 敵が、遠距離の武器でプレイヤーへ撃った
    public static event System.Action<EnemyController> EnemyFired;
    // ★ 2026-11-08 プレイヤーの武器が敵に当たった（どの武器のデータか）。結晶の杖が他の武器の命中を数える
    public static event System.Action<WeaponData, EnemyController> EnemyHitByPlayer;
    public static void RaiseEnemyHitByPlayer(WeaponData source, EnemyController enemy) => EnemyHitByPlayer?.Invoke(source, enemy);

    public static void RaiseEnemyAppeared(EnemyController enemy) => EnemyAppeared?.Invoke(enemy);
    public static void RaiseEnemyBlocked(Vector3 position) { Sound.Play(Sound.Block, 0.8f, null, 0.08f); EnemyBlocked?.Invoke(position); }
    public static void RaisePlayerBlocked(Vector3 position) { Sound.Play(Sound.Block, 0.9f, null, 0.08f); PlayerBlocked?.Invoke(position); }
    public static void RaiseEnemyFired(EnemyController enemy) => EnemyFired?.Invoke(enemy);
    // ★ 2026-10-28：敵の盾が、属性のちがう弾（物理の盾に魔法の弾など）を防げなかった
    public static event System.Action<Vector3> EnemyGuardFailed;
    public static void RaiseEnemyGuardFailed(Vector3 position) => EnemyGuardFailed?.Invoke(position);
    // ★ 2026-10-23：敵がスキルで攻撃をかわした／敵から奪った（0章の説明に使う）
    public static event System.Action<EnemyController> EnemyDodged;
    public static event System.Action<StealResult> Stolen;
    public static void RaiseEnemyDodged(EnemyController enemy) => EnemyDodged?.Invoke(enemy);
    public static void RaiseStolen(StealResult steal) => Stolen?.Invoke(steal);
    // ★ 2026-11-15：プレイヤーの自動スキルが発動した／敵の弾がプレイヤーに当たった（属性・位置）。初めての時の知らせに使う（BattleNotices）
    public static event System.Action<SkillBase> PlayerAutoSkillFired;
    public static event System.Action<WeaponElement, Vector3> EnemyShotHitPlayer;
    public static void RaisePlayerAutoSkillFired(SkillBase skill) => PlayerAutoSkillFired?.Invoke(skill);
    public static void RaiseEnemyShotHitPlayer(WeaponElement element, Vector3 position) => EnemyShotHitPlayer?.Invoke(element, position);
}
