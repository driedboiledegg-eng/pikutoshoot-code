using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// ★ 2026-12-07 結果の画面：手に入れた物の札を押すと、下に「装備 ＞」の帯（docs/UI_USABILITY_STUDY.md）
//   押さなくてもよい（5 秒で消える。後ろは押せる）。押すとホームの装備の画面が、その物を選んだ状態で開く
//   （下に「次へ ＞」か「もう一度」）。長押し（中身の吹き出し）の後は出さない。
//   前は ホーム → 装備 → 種類 → 一覧で探す → 押す → 装備する だった
public static class ResultEquipChip
{
    static GameObject current;

    public static void AttachTap(GameObject card, Sprite icon, string name, object data, Action<object> go)
    {
        if (card == null || data == null || go == null) return;
        Graphic g = card.GetComponent<Graphic>();
        if (g == null) g = card.GetComponentInChildren<Graphic>();
        if (g == null) return;
        g.raycastTarget = true;
        Button b = g.GetComponent<Button>();
        if (b == null) b = g.gameObject.AddComponent<Button>();
        b.transition = Selectable.Transition.None;
        LongPressTip tip = g.GetComponent<LongPressTip>();
        b.onClick.AddListener(() =>
        {
            if (tip != null && tip.LastWasLong) return;
            Canvas c = g.canvas;
            if (c == null) return;
            Show(c.rootCanvas.transform, icon, name, () => go(data));
            UiFx.Punch(card.transform, 0.06f);
        });
    }

    public static void Show(Transform root, Sprite icon, string name, Action go)
    {
        if (current != null) UnityEngine.Object.Destroy(current);
        Image chip = HomeKit.Box(root, HomeKit.Paper, "ResultEquipChip", true);
        current = chip.gameObject;
        chip.transform.SetAsLastSibling();
        HomeKit.Bottom(chip.rectTransform, 260f, 128f, 40f, 40f);
        if (icon != null)
        {
            Image pic = HomeKit.Picture(chip.transform, icon, "Icon");
            HomeKit.TL(pic.rectTransform, 18f, 14f, 100f, 100f);
        }
        TextMeshProUGUI t = HomeKit.Text(chip.transform, name ?? "", 32f, HomeKit.Ink, TextAlignmentOptions.MidlineLeft, "Name");
        HomeKit.Fill(t.rectTransform, 134f, 0f, 262f, 0f);
        t.enableAutoSizing = true; t.fontSizeMin = 22f; t.fontSizeMax = 32f;
        Button b = HomeKit.Button(chip.transform, "装備 ＞", HomeKit.Btn.Primary, () => go?.Invoke(), 34f, "ResultEquipButton");
        HomeKit.TR((RectTransform)b.transform, 14f, 14f, 230f, 100f);
        UiFx.SlideIn(chip.rectTransform, new Vector2(0f, -120f));
        GameObject me = current;
        UiFx.After(5f, () => { if (me != null) UiFx.FadeOut(me, 0.25f); }, me);
    }
}
