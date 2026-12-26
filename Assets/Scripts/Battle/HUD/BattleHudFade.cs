using System.Collections.Generic;
using UnityEngine;

// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
// ★ 詳細を見ている間、戦闘のほかの UI を引っ込める（2026-12-25。開発者「詳細を見たい時は、ほかの UI は見えなくてよい」「スキルのボタンは出しておく」）
//   戦闘のキャンバスごと薄くする。詳細そのものは Keep を付けて残す。止めた時・詳細が消えた時は、必ず元に戻る
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
public class BattleHudFade : MonoBehaviour
{
    static BattleHudFade instance;
    static readonly HashSet<Component> owners = new HashSet<Component>();
    CanvasGroup group;
    public static bool Hiding => owners.Count > 0;

    public static void Set(Component owner, bool hide)
    {
        if (!hide) { owners.Remove(owner); return; }
        owners.Add(owner);
        if (instance != null) return;
        Canvas canvas = HPBarUI.Instance != null ? HPBarUI.Instance.GetComponentInParent<Canvas>() : null;
        if (canvas == null) return;
        GameObject root = canvas.rootCanvas.gameObject;
        instance = root.AddComponent<BattleHudFade>();
        instance.group = root.GetComponent<CanvasGroup>();
        if (instance.group == null) instance.group = root.AddComponent<CanvasGroup>();
    }

    // 薄くならない物に付ける
    public static void Keep(CanvasGroup g) => g.ignoreParentGroups = true;

    void Update()
    {
        owners.RemoveWhere(o => o == null || !o.gameObject.activeInHierarchy);
        // 0 にすると、キャンバスごと描かれなくなって Keep した物も消える
        bool hide = owners.Count > 0 && !(PauseManager.Instance != null && PauseManager.Instance.IsPaused);
        group.alpha = Mathf.MoveTowards(group.alpha, hide ? 0.002f : 1f, Time.unscaledDeltaTime / 0.14f);
    }

    void OnDestroy() { if (instance == this) { instance = null; owners.Clear(); } }
}
