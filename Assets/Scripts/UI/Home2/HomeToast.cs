using UnityEngine;
using UnityEngine.UI;
using TMPro;

// ★ 短い知らせ（2026-11-04）。画面の下の方に1.6秒出て消える。「コストが足りない」「装備した」など
public class HomeToast : MonoBehaviour
{
    static HomeToast instance;
    TextMeshProUGUI text;
    CanvasGroup group;
    float life;

    public static void Show(string message)
    {
        if (string.IsNullOrEmpty(message)) return;
        if (instance == null)
        {
            GameObject g = new GameObject("HomeToast");
            Canvas c = g.AddComponent<Canvas>();
            c.renderMode = RenderMode.ScreenSpaceOverlay;
            c.sortingOrder = 460;
            CanvasScaler s = g.AddComponent<CanvasScaler>();
            s.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            s.referenceResolution = new Vector2(1000f, 1920f);
            s.matchWidthOrHeight = 0.5f;
            instance = g.AddComponent<HomeToast>();
            Image box = HomeKit.Box(g.transform, new Color(0.18f, 0.12f, 0.08f, 0.94f), "Box");
            RectTransform br = box.rectTransform;
            br.anchorMin = new Vector2(0.5f, 0f); br.anchorMax = new Vector2(0.5f, 0f); br.pivot = new Vector2(0.5f, 0f);
            br.anchoredPosition = new Vector2(0f, 330f); br.sizeDelta = new Vector2(820f, 84f);
            instance.group = box.gameObject.AddComponent<CanvasGroup>();
            instance.group.blocksRaycasts = false; instance.group.interactable = false;
            instance.text = HomeKit.Text(br, "", 26f, HomeKit.Light, TextAlignmentOptions.Center, "Text", true);
            HomeKit.Fill(instance.text.rectTransform, 16f, 0f, 16f, 0f);
            DontDestroyOnLoad(g);
        }
        instance.text.text = message;
        instance.life = 1.6f;
        instance.group.alpha = 1f;
    }

    void Update()
    {
        if (life <= 0f) return;
        life -= Time.unscaledDeltaTime;
        if (life < 0.3f) group.alpha = Mathf.Clamp01(life / 0.3f);
        if (life <= 0f) group.alpha = 0f;
    }
}
