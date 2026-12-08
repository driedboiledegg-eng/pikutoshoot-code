using UnityEngine;
using UnityEngine.UI;

// ★ 2026-12-07 押せる所を、見た目より広げる（見えない板をボタンの子に置く。押すとボタンが押される）。
//   指は絵より太いので、小さなボタン（戦闘の一時停止・速さ・自動）は外側を広く受ける。
//   目安は 1 辺 120 以上（1080 幅の画面で、指の幅の約 44pt）
public static class HitPad
{
    public static RectTransform Add(RectTransform button, float left, float bottom, float right, float top)
    {
        if (button == null) return null;
        Transform old = button.Find("HitPad");
        if (old != null) Object.Destroy(old.gameObject);
        GameObject go = new GameObject("HitPad", typeof(RectTransform), typeof(Image));
        RectTransform r = (RectTransform)go.transform;
        r.SetParent(button, false);
        r.SetAsFirstSibling();
        r.anchorMin = Vector2.zero;
        r.anchorMax = Vector2.one;
        r.offsetMin = new Vector2(-left, -bottom);
        r.offsetMax = new Vector2(right, top);
        Image img = go.GetComponent<Image>();
        img.color = new Color(0f, 0f, 0f, 0f);
        img.raycastTarget = true;
        return r;
    }

    public static RectTransform Add(RectTransform button, float all) => Add(button, all, all, all, all);
}
