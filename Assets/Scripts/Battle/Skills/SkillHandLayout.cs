using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
// ★ ステージ中のスキルのボタンの並び（2026-12-26 作り直し。docs/UI_USABILITY_STUDY.md §7）
//   ・右下の角から、親指の届く弧に並べる。1 番目（装備した順）がいちばん手前。場所は使っても動かない（手が覚える）
//   ・5 個まで 2 段、6 個からは上に足す。設定「利き手：左」で左右を入れ替える
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
public class SkillHandLayout : MonoBehaviour
{
    public const float ButtonSize = 188f;
    // 画面の右下の角から、ボタンの真ん中まで（左へ・上へ）
    static readonly Vector2[] Slots =
    {
        new Vector2(112f, 144f), new Vector2(312f, 125f), new Vector2(512f, 115f), new Vector2(198f, 338f), new Vector2(400f, 305f),
        new Vector2(112f, 532f), new Vector2(312f, 505f), new Vector2(512f, 485f),
    };
    public static Vector2 Slot(int i) => i < Slots.Length ? Slots[i] : Slots[5 + (i - 5) % 3] + new Vector2(0f, 195f * ((i - 5) / 3));

    // やめる所（ボタンのいちばん上の段の、さらに上）
    public static Vector2 CancelSlot(int count)
    {
        float top = 0f;
        for (int i = 0; i < Mathf.Max(1, count); i++) top = Mathf.Max(top, Slot(i).y);
        return new Vector2(100f, Mathf.Max(525f, top + 187f));
    }

    // 角からの位置を、いまの利き手の側に置く
    public static void PlaceCorner(RectTransform r, Vector2 fromCorner)
    {
        bool left = GameSettings.LeftHand;
        r.anchorMin = r.anchorMax = new Vector2(left ? 0f : 1f, 0f);
        r.pivot = new Vector2(0.5f, 0.5f);
        r.anchoredPosition = new Vector2(left ? fromCorner.x : -fromCorner.x, fromCorner.y);
    }

    RectTransform bar;
    readonly List<SkillButtonUI> cards = new List<SkillButtonUI>();
    public int Count => cards.Count;
    public static SkillHandLayout Current { get; private set; }

    // 詳細の画面を、スキルのボタンのすぐ後ろに入れる（詳細を開いたまま、ボタンを押せる）
    public static void PutBehind(RectTransform r)
    {
        if (Current == null || r.parent != Current.bar.parent) { r.SetAsLastSibling(); return; }
        int at = Current.bar.GetSiblingIndex(), now = r.GetSiblingIndex();
        r.SetSiblingIndex(now < at ? at - 1 : at);
    }
    public static Transform Layer => Current != null ? Current.bar.parent : null;

    public static SkillHandLayout Attach(RectTransform bar)
    {
        if (bar == null) return null;
        SkillHandLayout h = bar.GetComponent<SkillHandLayout>();
        if (h != null) return h;
        h = bar.gameObject.AddComponent<SkillHandLayout>();
        h.bar = bar;
        Current = h;
        // ほかの UI を引っ込めている間も、ボタンは残す（BattleHudFade）
        CanvasGroup group = bar.GetComponent<CanvasGroup>();
        BattleHudFade.Keep(group != null ? group : bar.gameObject.AddComponent<CanvasGroup>());
        LayoutGroup grid = bar.GetComponent<LayoutGroup>();
        if (grid != null) grid.enabled = false;
        ContentSizeFitter fitter = bar.GetComponent<ContentSizeFitter>();
        if (fitter != null) fitter.enabled = false;
        // 入れ物は画面の下の辺いっぱい（高さなし）。ボタンのない所は、長押しを邪魔しない
        bar.anchorMin = Vector2.zero; bar.anchorMax = new Vector2(1f, 0f);
        bar.pivot = new Vector2(0.5f, 0f);
        bar.offsetMin = bar.offsetMax = Vector2.zero;
        Image back = bar.GetComponent<Image>();
        if (back != null) { back.enabled = false; back.raycastTarget = false; }
        return h;
    }

    void LateUpdate()
    {
        cards.Clear();
        foreach (Transform t in bar)
        {
            SkillButtonUI c = t.gameObject.activeSelf ? t.GetComponent<SkillButtonUI>() : null;
            if (c != null && c.skill != null) cards.Add(c);
        }
        cards.Sort((a, b) => a.order.CompareTo(b.order));
        for (int i = 0; i < cards.Count; i++)
        {
            RectTransform r = (RectTransform)cards[i].transform;
            PlaceCorner(r, Slot(i));
            r.sizeDelta = new Vector2(ButtonSize, ButtonSize);
        }
    }
}
