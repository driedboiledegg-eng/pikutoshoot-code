using UnityEngine;

// ★ iPhone のカメラの切り欠き（Dynamic Island・ノッチ）と、下のホームバーを避ける（2026-10-23）
//   以前は画面を作った時に1回だけ計算していたので、その時点で画面の大きさ・倍率が決まっていないと
//   ずれたままになり、上の帯が切り欠きに隠れていた。毎フレーム見て、変わった時だけ置き直す。
//   上の帯（TopBar）と中身（MainContent）を下げ、下のメニュー（BottomNav）と中身の下を上げる
public class SafeAreaFitter : MonoBehaviour
{
    RectTransform topBar, main, bottomNav;
    Vector2 topBarPos, bottomNavPos, mainMin, mainMax;
    Rect lastSafe;
    Vector2 lastScreen;
    float lastScale;
    Canvas canvas;

    public static void Attach(Canvas canvas)
    {
        if (canvas == null || canvas.GetComponent<SafeAreaFitter>() != null) return;
        SafeAreaFitter f = canvas.gameObject.AddComponent<SafeAreaFitter>();
        f.canvas = canvas;
        f.topBar = canvas.transform.Find("TopBar") as RectTransform;
        f.main = canvas.transform.Find("MainContent") as RectTransform;
        f.bottomNav = canvas.transform.Find("BottomNav") as RectTransform;
        if (f.topBar != null) f.topBarPos = f.topBar.anchoredPosition;
        if (f.bottomNav != null) f.bottomNavPos = f.bottomNav.anchoredPosition;
        if (f.main != null) { f.mainMin = f.main.offsetMin; f.mainMax = f.main.offsetMax; }
        f.Apply();
    }

    // ★ 2026-11-25 下の帯を出さない画面（ホーム）：帯を消して、中身を下まで広げる
    bool navHidden;
    public static void SetNavHidden(Canvas canvas, bool hidden)
    {
        SafeAreaFitter f = canvas != null ? canvas.GetComponent<SafeAreaFitter>() : null;
        if (f == null) return;
        f.navHidden = hidden;
        if (f.bottomNav != null) f.bottomNav.gameObject.SetActive(!hidden);
        f.Apply();
    }

    void LateUpdate()
    {
        float scale = canvas != null ? canvas.rootCanvas.scaleFactor : 1f;
        if (Screen.safeArea != lastSafe || lastScreen.x != Screen.width || lastScreen.y != Screen.height || !Mathf.Approximately(scale, lastScale))
            Apply();
    }

    void Apply()
    {
        lastSafe = Screen.safeArea;
        lastScreen = new Vector2(Screen.width, Screen.height);
        lastScale = canvas != null ? canvas.rootCanvas.scaleFactor : 1f;
        if (lastScale <= 0f) return;

        float top = Mathf.Max(0f, Screen.height - Screen.safeArea.yMax) / lastScale;
        float bottom = Mathf.Max(0f, Screen.safeArea.yMin) / lastScale;
        // ホームバーは細いので、半分だけ上げる（下のメニューが上がりすぎないように）
        bottom *= 0.5f;

        if (topBar != null) topBar.anchoredPosition = topBarPos - new Vector2(0f, top);
        if (bottomNav != null) bottomNav.anchoredPosition = bottomNavPos + new Vector2(0f, bottom);
        if (main != null)
        {
            main.offsetMax = mainMax - new Vector2(0f, top);
            main.offsetMin = (navHidden ? new Vector2(mainMin.x, 0f) : mainMin) + new Vector2(0f, bottom);
        }
    }
}
