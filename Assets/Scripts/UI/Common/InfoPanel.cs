using UnityEngine;
using UnityEngine.UI;
using TMPro;

// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
// ★ 読み物の紙（2026-11-03）：題名＋長い本文（指で送れる）＋閉じる。コードで組み立て
//   クレジット・利用規約・プライバシーポリシー・遊び方・章の終わり・エンディングで使う。
//   InfoPanel.Open(題名, 本文)。開いている間は IsOpen が true（案内が閉じるのを待てるように）
//   設定画面（300）より手前の 320。案内（StoryUI：400）より奥
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
public class InfoPanel : MonoBehaviour
{
    const int SortingOrder = 320;
    const float PanelWidth = 900f, PanelHeight = 1600f;

    static InfoPanel instance;
    public static bool IsOpen => instance != null;

    System.Action onClosed;

    public static InfoPanel Open(string title, string body, System.Action onClosed = null)
    {
        if (instance != null) instance.Close();
        GameObject obj = new GameObject("InfoPanel");
        instance = obj.AddComponent<InfoPanel>();
        instance.onClosed = onClosed;
        instance.Build(title, body);
        Sound.Play(Sound.UiTab, 0.8f);
        return instance;
    }

    void OnDestroy()
    {
        if (instance == this) instance = null;
        onClosed?.Invoke();
        onClosed = null;
    }

    void Build(string title, string body)
    {
        Canvas canvas = gameObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = SortingOrder + SettingsPanel.OrderBoost;   // ★ 2026-11-18 0章の案内の間は設定と一緒に上げる
        CanvasScaler scaler = gameObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1000f, 1920f);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
        gameObject.AddComponent<GraphicRaycaster>();

        // 後ろを暗くする。紙の外を押しても閉じる
        Image dim = UITheme.NewPanel(transform, new Color(0f, 0f, 0f, 0.6f), "Dim", true);
        dim.sprite = null;
        UITheme.Stretch(dim.rectTransform);
        dim.gameObject.AddComponent<Button>().onClick.AddListener(Close);

        Image panel = UITheme.NewPanel(transform, UITheme.Panel, "Panel", true);
        RectTransform pr = panel.rectTransform;
        pr.anchorMin = pr.anchorMax = new Vector2(0.5f, 0.5f);
        pr.pivot = new Vector2(0.5f, 0.5f);
        pr.sizeDelta = new Vector2(PanelWidth, PanelHeight);

        // 見出しの帯（設定画面と同じ）
        Sprite ribbon = UIArt.Get("Kit/ribbon_heading");
        if (ribbon != null)
        {
            Image band = UITheme.NewPanel(pr, Color.white, "TitleRibbon");
            band.sprite = ribbon;
            band.type = Image.Type.Sliced;
            band.pixelsPerUnitMultiplier = ribbon.rect.height / 110f;
            RectTransform rr = band.rectTransform;
            rr.anchorMin = rr.anchorMax = new Vector2(0.5f, 1f);
            rr.pivot = new Vector2(0.5f, 0.5f);
            rr.anchoredPosition = new Vector2(0f, -70f);
            rr.sizeDelta = new Vector2(560f, 110f);
            TextMeshProUGUI t = UITheme.NewText(rr, title, 40f, UITheme.LightText, TextAlignmentOptions.Center, "Title");
            UITheme.Stretch(t.rectTransform, 70f, 14f, 70f, 26f);
        }
        else
        {
            TextMeshProUGUI t = UITheme.NewText(pr, title, 46f, UITheme.Text, TextAlignmentOptions.Left, "Title");
            UITheme.PlaceTopLeft(t.rectTransform, 48f, 40f, 600f, 70f);
        }

        Sprite x = UIArt.Get("Kit/close");
        if (x != null)
        {
            Image xi = UITheme.NewPanel(pr, Color.white, "CloseButton", true);
            xi.sprite = x;
            xi.type = Image.Type.Simple;
            xi.preserveAspect = true;
            xi.gameObject.AddComponent<Button>().onClick.AddListener(Close);
            UITheme.PlaceTopRight(xi.rectTransform, 28f, 28f, 96f, 96f);
        }

        // 本文：指で送れる
        RectTransform view = UITheme.NewRect("View", pr);
        view.anchorMin = new Vector2(0f, 0f); view.anchorMax = new Vector2(1f, 1f);
        view.offsetMin = new Vector2(48f, 150f); view.offsetMax = new Vector2(-48f, -150f);
        Image hit = view.gameObject.AddComponent<Image>();
        hit.color = new Color(1f, 1f, 1f, 0f);
        view.gameObject.AddComponent<RectMask2D>();

        TextMeshProUGUI text = UITheme.NewText(view, body, 30f, UITheme.Text, TextAlignmentOptions.TopLeft, "Body");
        text.textWrappingMode = TextWrappingModes.Normal;
        text.lineSpacing = 12f;
        RectTransform tr = text.rectTransform;
        tr.anchorMin = new Vector2(0f, 1f); tr.anchorMax = new Vector2(1f, 1f); tr.pivot = new Vector2(0.5f, 1f);
        tr.anchoredPosition = Vector2.zero; tr.sizeDelta = Vector2.zero;
        ContentSizeFitter fit = text.gameObject.AddComponent<ContentSizeFitter>();
        fit.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        ScrollRect sr = view.gameObject.AddComponent<ScrollRect>();
        sr.viewport = view; sr.content = tr;
        sr.horizontal = false; sr.vertical = true;
        sr.movementType = ScrollRect.MovementType.Clamped;
        sr.scrollSensitivity = 30f;

        // 閉じる（紙の下）
        Image bg = UITheme.NewPanel(pr, UITheme.PanelRaised, "CloseBottom", true);
        Button b = bg.gameObject.AddComponent<Button>();
        UITheme.NewText(bg.rectTransform, "閉じる", 32f, UITheme.Text, TextAlignmentOptions.Center, "Label");
        UITheme.StyleButton(b, UITheme.PanelRaised, UITheme.Text, 32f);
        b.onClick.AddListener(Close);
        RectTransform br = bg.rectTransform;
        br.anchorMin = br.anchorMax = new Vector2(0.5f, 0f);
        br.pivot = new Vector2(0.5f, 0f);
        br.anchoredPosition = new Vector2(0f, 40f);
        br.sizeDelta = new Vector2(320f, 90f);
    }

    public void Close()
    {
        Destroy(gameObject);
    }
}
