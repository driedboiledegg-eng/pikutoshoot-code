using UnityEngine;
using System.Collections;
using System.Collections.Generic;

[System.Serializable]
public class BossPhase
{
    [Tooltip("このフェーズに切り替わるHP割合（0〜1）\n" +
             "例：0.7 = HPが70%以下になったら移行")]
    public float phaseThreshold = 1f;

    [Tooltip("このフェーズで有効化する武器・攻撃オブジェクト\n" +
             "（GameObjectをドラッグ、複数可）")]
    public List<GameObject> enabledObjects =
        new List<GameObject>();

    [Tooltip("このフェーズの移動パターン")]
    public EnemyMovementType movementType =
        EnemyMovementType.Straight;

    [Tooltip("フェーズ移行時に表示する演出テキスト")]
    public string phaseChangeText = "フェーズ移行！";

    [Tooltip("演出テキストの色")]
    public Color phaseChangeColor = Color.red;
}

// ボス専用のフェーズ管理スクリプト
// EnemyControllerと併用してアタッチする
public class BossController : MonoBehaviour
{
    [Header("=== フェーズ設定 ===")]
    [Tooltip("フェーズリスト（HPが高い順に並べる）\n" +
             "Element0が最初のフェーズ（通常HP100%スタート）")]
    public List<BossPhase> phases = new List<BossPhase>();

    [Header("=== 全武器・攻撃オブジェクト ===")]
    [Tooltip("このボスが持つ全ての武器・攻撃オブジェクト\n" +
             "フェーズ切替時にここに無いものは自動でOFFにならないので注意")]
    public List<GameObject> allWeaponObjects =
        new List<GameObject>();

    private EnemyController enemyController;
    private int currentPhaseIndex = -1;

    void Start()
    {
        enemyController = GetComponent<EnemyController>();

        // 最初は全武器を一旦OFFにする
        foreach (GameObject obj in allWeaponObjects)
        {
            if (obj != null) obj.SetActive(false);
        }

        // フェーズ0（最初のフェーズ）を適用
        if (phases.Count > 0)
            ApplyPhase(0, playEffect: false);
    }

    void Update()
    {
        if (enemyController == null) return;
        if (phases.Count == 0) return;

        float hpRatio = enemyController.HPRatio;

        // 現在のフェーズより下のしきい値に達していないかチェック
        for (int i = currentPhaseIndex + 1; i < phases.Count; i++)
        {
            if (hpRatio <= phases[i].phaseThreshold)
            {
                ApplyPhase(i, playEffect: true);
            }
        }
    }

    // 指定インデックスのフェーズを適用する
    void ApplyPhase(int index, bool playEffect)
    {
        if (index < 0 || index >= phases.Count) return;
        if (index == currentPhaseIndex) return;

        currentPhaseIndex = index;
        BossPhase phase = phases[index];

        // 全武器を一旦OFF
        foreach (GameObject obj in allWeaponObjects)
        {
            if (obj != null) obj.SetActive(false);
        }

        // このフェーズの武器だけON
        foreach (GameObject obj in phase.enabledObjects)
        {
            if (obj != null) obj.SetActive(true);
        }

        // 移動パターンを変更
        if (enemyController != null)
            enemyController.movementType = phase.movementType;

        Debug.Log($"👑 ボスフェーズ移行：{phase.phaseChangeText}");

        // 演出を再生
        if (playEffect)
            StartCoroutine(PlayPhaseChangeEffect(phase));
    }

    // フェーズ移行演出
    IEnumerator PlayPhaseChangeEffect(BossPhase phase)
    {
        BossPhaseTextUI textUI =
            FindObjectOfType<BossPhaseTextUI>();

        if (textUI != null)
        {
            textUI.ShowPhaseText(
                phase.phaseChangeText,
                phase.phaseChangeColor);
        }

        yield return null;
    }
}