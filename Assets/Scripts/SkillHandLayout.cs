using UnityEngine;
using UnityEngine.UI;
using System.Collections.Generic;

// ★ ステージ中のスキルカードを1列に並べる（2026-10-22）
//   ・使えるカード（MP不足も含む）は左から大きく並ぶ。並びは装備した順で固定（手が覚える）
//   ・使ったカード（クールタイム中）は小さくなって右端の山に重なり、窓の中に残り秒数を出す
//   ・使えるようになると山から元の位置へ戻る（SkillButtonUI が枠をぱっと光らせる）
//   ・指が画面に触れている間は並びを変えない（押す瞬間にカードがずれないように。離した後でまとめて動かす）
public class SkillHandLayout : MonoBehaviour
{
    [Tooltip("カードのいちばん大きい幅（4枚までならこの大きさ）")]
    public float maxCardSize = 240f;
    [Tooltip("使えるカードどうしの間")]
    public float gap = 14f;
    [Tooltip("山に重ねたカードの大きさ（使えるカードに対する倍率）")]
    public float pileScale = 0.5f;
    [Tooltip("山の中で次のカードがずれる量（小さいカードの幅に対する倍率）")]
    public float pileStep = 0.38f;

    RectTransform bar;
    readonly HashSet<SkillButtonUI> cooling = new HashSet<SkillButtonUI>();
    readonly Dictionary<SkillButtonUI, (Vector2 pos, float size)> current = new Dictionary<SkillButtonUI, (Vector2, float)>();

    public static SkillHandLayout Attach(RectTransform bar)
    {
        if (bar == null) return null;
        SkillHandLayout h = bar.GetComponent<SkillHandLayout>();
        if (h != null) return h;
        h = bar.gameObject.AddComponent<SkillHandLayout>();
        h.bar = bar;

        // 4列×2段のマス目の並べ方をやめ、1段の帯にする
        LayoutGroup grid = bar.GetComponent<LayoutGroup>();
        if (grid != null) grid.enabled = false;
        ContentSizeFitter fitter = bar.GetComponent<ContentSizeFitter>();
        if (fitter != null) fitter.enabled = false;
        bar.sizeDelta = new Vector2(bar.sizeDelta.x, h.maxCardSize + 50f);
        Image back = bar.GetComponent<Image>();
        if (back != null) back.color = new Color(0f, 0f, 0f, 0f);   // 後ろの黒い帯は出さない
        return h;
    }

    static bool Touching => Input.touchCount > 0 || Input.GetMouseButton(0);

    void LateUpdate()
    {
        if (bar == null) bar = (RectTransform)transform;
        List<SkillButtonUI> cards = new List<SkillButtonUI>();
        foreach (Transform t in bar)
        {
            if (!t.gameObject.activeSelf) continue;
            SkillButtonUI c = t.GetComponent<SkillButtonUI>();
            if (c != null && c.skill != null) cards.Add(c);
        }
        if (cards.Count == 0) return;
        cards = System.Linq.Enumerable.ToList(System.Linq.Enumerable.OrderBy(cards, c => c.order));

        // 使える／使ったの入れ替えは、指を離している時だけ
        if (!Touching)
            foreach (SkillButtonUI c in cards)
            {
                bool cd = c.skill.CooldownRatio > 0f && !SkillSelectionController.IsSelected(c);
                if (cd) cooling.Add(c); else cooling.Remove(c);
            }

        List<SkillButtonUI> ready = cards.FindAll(c => !cooling.Contains(c));
        List<SkillButtonUI> pile = cards.FindAll(c => cooling.Contains(c));

        float width = bar.rect.width;
        float big = maxCardSize;
        float small = big * pileScale;
        float pileWidth = pile.Count > 0 ? small + (pile.Count - 1) * small * pileStep + gap : 0f;
        if (ready.Count > 0)
            big = Mathf.Min(maxCardSize, (width - pileWidth - gap * (ready.Count + 1)) / ready.Count);
        small = Mathf.Min(small, big);

        float k = 1f - Mathf.Exp(-14f * Time.unscaledDeltaTime);
        float x = gap;
        foreach (SkillButtonUI c in ready)
        {
            Place(c, new Vector2(x + big / 2f, big / 2f + 16f), big, k);
            x += big + gap;
        }
        float px = width - pileWidth + small / 2f;
        foreach (SkillButtonUI c in pile)
        {
            Place(c, new Vector2(px, small / 2f + 16f), small, k);
            px += small * pileStep;
        }

        // 重なり：使えるカードが下、山は右ほど上に
        int i = 0;
        foreach (SkillButtonUI c in ready) c.transform.SetSiblingIndex(i++);
        foreach (SkillButtonUI c in pile) c.transform.SetSiblingIndex(i++);
    }

    void Place(SkillButtonUI c, Vector2 target, float size, float k)
    {
        RectTransform rt = (RectTransform)c.transform;
        rt.anchorMin = rt.anchorMax = Vector2.zero;
        rt.pivot = new Vector2(0.5f, 0.5f);
        if (!current.TryGetValue(c, out var cur)) cur = (target, size);
        cur.pos = Vector2.Lerp(cur.pos, target, k);
        cur.size = Mathf.Lerp(cur.size, size, k);
        current[c] = cur;
        rt.anchoredPosition = cur.pos;
        rt.sizeDelta = new Vector2(cur.size, cur.size);
    }
}
