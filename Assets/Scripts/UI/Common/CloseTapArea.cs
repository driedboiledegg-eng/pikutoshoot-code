using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
// ★ 閉じる（×）ボタンの押せる範囲を広げる（2026-10-28）
//   ×の絵が小さく、指で押せないことが多かった。ボタンの後ろに見えない板（TapArea）を置き、
//   ボタンの1.6倍（最低 150）の範囲を押せるようにする。押すと、ボタン本体を押したのと同じ。
//   名前に Close が入るボタン、または ×の絵（Kit/close）を使うボタンに、ゲームの間ずっと付けていく（後から作られる画面にも）
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
public class CloseTapArea : MonoBehaviour
{
    const float Scale = 1.6f, MinSize = 150f, ScanInterval = 0.4f;
    static CloseTapArea instance;
    float next;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot()
    {
        if (instance != null) return;
        GameObject go = new GameObject("CloseTapArea");
        DontDestroyOnLoad(go);
        instance = go.AddComponent<CloseTapArea>();
        SceneManager.sceneLoaded += (s, m) => { if (instance != null) instance.next = 0f; };
    }

    void Update()
    {
        if (Time.unscaledTime < next) return;
        next = Time.unscaledTime + ScanInterval;
        foreach (Button b in FindObjectsOfType<Button>())
            if (IsClose(b)) Enlarge(b);
    }

    static bool IsClose(Button b)
    {
        if (b.name.IndexOf("Close", System.StringComparison.OrdinalIgnoreCase) >= 0) return true;
        foreach (Image img in b.GetComponentsInChildren<Image>(true))
            if (img.sprite != null && img.sprite.name == "close") return true;
        return false;
    }

    public static void Enlarge(Button b)
    {
        RectTransform r = (RectTransform)b.transform;
        if (r.Find("TapArea") != null) return;
        float w = r.rect.width, h = r.rect.height;
        if (w <= 0f || h <= 0f) return;
        RectTransform area = new GameObject("TapArea", typeof(RectTransform)).GetComponent<RectTransform>();
        area.SetParent(r, false);
        area.SetAsFirstSibling();
        area.anchorMin = area.anchorMax = new Vector2(0.5f, 0.5f);
        area.pivot = new Vector2(0.5f, 0.5f);
        area.anchoredPosition = Vector2.zero;
        area.sizeDelta = new Vector2(Mathf.Max(MinSize, w * Scale), Mathf.Max(MinSize, h * Scale));
        Image img = area.gameObject.AddComponent<Image>();
        img.color = new Color(0f, 0f, 0f, 0f);   // 見えないが、押せる
        img.raycastTarget = true;
    }
}
