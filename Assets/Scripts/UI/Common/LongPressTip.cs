using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using TMPro;

// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
// ★ 長押しで吹き出しを出す（2026-10-27）
//   押したまま少し待つと、その部品の上に説明の吹き出しが出る。指を離すと消える。
//   押してすぐ指が動いた時（スクロールした時）は出さない。ドラッグは親の ScrollRect にそのまま届く。
//   使う側：武器の詳細の刻印（WeaponDetailPanelUI）
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
public class LongPressTip : MonoBehaviour, IPointerDownHandler, IPointerUpHandler
{
    public const float HoldTime = 0.35f;
    const float MoveLimit = 24f;   // これ以上動いたら長押しをやめる（画面の点）
    const float Width = 640f;

    public Func<string> text;

    PointerEventData pressing;
    Vector2 pressPos;
    float pressTime;
    RectTransform bubble;

    public static LongPressTip Add(Graphic target, Func<string> text)
    {
        target.raycastTarget = true;
        LongPressTip t = target.gameObject.AddComponent<LongPressTip>();
        t.text = text;
        return t;
    }

    // ★ 2026-12-07 今の押しが長押しだったか（吹き出しを出したか）。同じ物の「押す」を、長押しの後は起こさない
    public bool LastWasLong { get; private set; }

    public void OnPointerDown(PointerEventData e)
    {
        LastWasLong = false;
        pressing = e;
        pressPos = e.position;
        pressTime = Time.unscaledTime;
    }

    public void OnPointerUp(PointerEventData e)
    {
        pressing = null;
        Hide();
    }

    void Update()
    {
        if (pressing == null || bubble != null) return;
        if ((pressing.position - pressPos).magnitude > MoveLimit) { pressing = null; return; }
        if (Time.unscaledTime - pressTime >= HoldTime) Show();
    }

    void OnDisable()
    {
        pressing = null;
        Hide();
    }

    void Show()
    {
        LastWasLong = true;
        Canvas c = GetComponentInParent<Canvas>();
        if (c == null) return;
        RectTransform root = (RectTransform)c.rootCanvas.transform;
        RectTransform self = (RectTransform)transform;

        Image box = UITheme.NewPanel(root, new Color(0.16f, 0.1f, 0.06f, 0.95f), "LongPressTip");
        box.sprite = GeneratedSprites.RoundedRect;
        box.type = Image.Type.Sliced;
        box.raycastTarget = false;
        bubble = box.rectTransform;
        bubble.pivot = new Vector2(0.5f, 0f);

        TextMeshProUGUI t = UITheme.NewText(bubble, text != null ? text() : "", 28f,
            new Color(0.98f, 0.94f, 0.86f), TextAlignmentOptions.TopLeft, "Text");
        t.richText = true;
        t.textWrappingMode = TextWrappingModes.Normal;
        t.raycastTarget = false;
        UITheme.Stretch(t.rectTransform, 26f, 20f, 26f, 20f);
        float h = t.GetPreferredValues(t.text, Width - 52f, 0f).y + 44f;
        bubble.sizeDelta = new Vector2(Width, h);

        // 部品の上の辺の少し上に出す（画面の外にはみ出さない）
        Vector3[] corners = new Vector3[4];
        self.GetWorldCorners(corners);
        bubble.position = (corners[1] + corners[2]) * 0.5f;
        Vector2 p = bubble.anchoredPosition + new Vector2(0f, 12f);
        float halfW = root.rect.width * 0.5f, halfH = root.rect.height * 0.5f;
        p.x = Mathf.Clamp(p.x, -halfW + Width * 0.5f + 12f, halfW - Width * 0.5f - 12f);
        p.y = Mathf.Min(p.y, halfH - h - 12f);
        bubble.anchoredPosition = p;
        bubble.SetAsLastSibling();
    }

    // ★ 2026-11-01 吹き出しを閉じた時刻（長押しの指を離した時に、押した扱いにしないため）
    public float LastHiddenAt { get; private set; } = -10f;

    void Hide()
    {
        if (bubble != null) { Destroy(bubble.gameObject); LastHiddenAt = Time.unscaledTime; }
        bubble = null;
    }
}
