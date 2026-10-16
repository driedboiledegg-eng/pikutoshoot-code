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
    static readonly HashSet<object> holders = new HashSet<object>();

    public static bool Active
    {
        get
        {
            holders.RemoveWhere(h => h == null || (h is Object o && o == null));
            return holders.Count > 0;
        }
    }

    public static void Hold(object owner)
    {
        if (owner != null) holders.Add(owner);
    }

    public static void Release(object owner)
    {
        if (owner != null) holders.Remove(owner);
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetOnPlay()
    {
        holders.Clear();
        UnityEngine.SceneManagement.SceneManager.sceneLoaded += (s, m) => holders.Clear();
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

    public static void RaiseEnemyAppeared(EnemyController enemy) => EnemyAppeared?.Invoke(enemy);
    public static void RaiseEnemyBlocked(Vector3 position) => EnemyBlocked?.Invoke(position);
    public static void RaisePlayerBlocked(Vector3 position) => PlayerBlocked?.Invoke(position);
}
