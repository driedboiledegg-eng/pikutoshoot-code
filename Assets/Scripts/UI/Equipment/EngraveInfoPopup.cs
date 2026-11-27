using UnityEngine;
using UnityEngine.UI;
using TMPro;

// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
// ★ 刻印の枠をワンタップで開く説明の札（2026-11-12。以前は長押しの吹き出し＋タップで付け替えだった）
//   名前・数値・どうなるか・枠の状態・共鳴の候補を出し、付け替えられる枠なら「付け替える」ボタンも出す
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
public static class EngraveInfoPopup
{
    static GameObject current;

    public static void Open(Transform from, string title, string body, bool canSwap, System.Action onSwap)
    {
        Close();
        Canvas c = from != null ? from.GetComponentInParent<Canvas>() : null;
        if (c == null) return;
        RectTransform root = (RectTransform)c.rootCanvas.transform;

        Image dim = UITheme.NewPanel(root, new Color(0.02f, 0.03f, 0.07f, 0.7f), "EngraveInfoPopup", true);
        dim.sprite = null; dim.type = Image.Type.Simple;
        UITheme.Stretch(dim.rectTransform);
        current = dim.gameObject;
        Button dimBtn = dim.gameObject.AddComponent<Button>();
        dimBtn.transition = Selectable.Transition.None;
        dimBtn.onClick.AddListener(Close);

        Image card = DetailKit.Tile(dim.rectTransform, DetailKit.TileStyle.Cream, "Card");
        card.raycastTarget = true;
        RectTransform cr = card.rectTransform;
        cr.anchorMin = cr.anchorMax = new Vector2(0.5f, 0.5f);
        cr.sizeDelta = new Vector2(820f, 100f);
        Button eat = card.gameObject.AddComponent<Button>();
        eat.transition = Selectable.Transition.None;

        TextMeshProUGUI t = DetailKit.Text(cr, body, 26f, DetailKit.Ink, TextAlignmentOptions.TopLeft, false, "Body");
        t.richText = true;
        t.textWrappingMode = TextWrappingModes.Normal;
        float textH = t.GetPreferredValues(body, 820f - 60f, 0f).y;
        UITheme.PlaceTopLeft(t.rectTransform, 30f, 26f, 820f - 60f, textH + 10f);

        float buttonsH = 96f;
        cr.sizeDelta = new Vector2(820f, 26f + textH + 20f + buttonsH + 16f);

        Button close = UpgradeWorkbench.DialogButton(cr, "閉じる", UITheme.PanelRaised, canSwap ? 0.06f : 0.3f);
        close.onClick.AddListener(Close);
        if (canSwap)
        {
            Button swap = UpgradeWorkbench.DialogButton(cr, "付け替える", UITheme.Accent, 0.54f);
            swap.onClick.AddListener(() => { Close(); onSwap?.Invoke(); });
        }
        dim.transform.SetAsLastSibling();
    }

    public static void Close()
    {
        if (current != null) Object.Destroy(current);
        current = null;
    }
}
