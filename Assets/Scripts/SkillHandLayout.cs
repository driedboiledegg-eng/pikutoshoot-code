using UnityEngine;
using UnityEngine.UI;
using System.Collections.Generic;

// ★ ステージ中のスキルカードを1列に並べる（2026-10-22）
//   ・使えるカード（MP不足も含む）は左から大きく並ぶ。並びは装備した順で固定（手が覚える）
//   ・多い時は小さくせず、見ていない側（はみ出した側）を端にぎゅっと重ねる。カードの上で横に滑らせると列を送れる
//   ・使ったカード（クールタイム中）は小さくなって右端の山に重なり、窓の中に残り秒数を出す
//   ・使えるようになると山から元の位置へ戻る（SkillButtonUI が枠をぱっと光らせる）
//   ・指が画面に触れている間は、使える／使ったの入れ替えをしない（押す瞬間にカードがずれないように）
public class SkillHandLayout : MonoBehaviour
{
    [Tooltip("カードの大きさ（2026-10-22 実機で小さかったので 240→330）")]
    public float cardSize = 330f;
    [Tooltip("使えるカードどうしの間")]
    public float gap = 12f;
    [Tooltip("端に重ねたカードの間隔（カードの幅に対する倍率）")]
    public float stackStep = 0.1f;
    [Tooltip("山に重ねたカードの大きさ（使えるカードに対する倍率）")]
    public float pileScale = 0.45f;
    [Tooltip("山の中で次のカードがずれる量（小さいカードの幅に対する倍率）")]
    public float pileStep = 0.32f;

    RectTransform bar;
    float scroll, velocity;
    bool dragging;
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
        bar.sizeDelta = new Vector2(bar.sizeDelta.x, h.cardSize * 1.15f + 30f);
        bar.anchoredPosition = new Vector2(bar.anchoredPosition.x, Mathf.Min(bar.anchoredPosition.y, 30f));
        Image back = bar.GetComponent<Image>();
        if (back != null) back.color = new Color(0f, 0f, 0f, 0f);   // 後ろの黒い帯は出さない
        return h;
    }

    // カードの上で横に滑らせた分だけ送る（右へ滑らせる＝左の重なりを広げる）
    public void ScrollBy(float dx)
    {
        scroll -= dx;
        velocity = -dx / Mathf.Max(0.001f, Time.unscaledDeltaTime);
        dragging = true;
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

        // ★ 2026-10-25：設定（GameSettings）で並べ方を変えられる
        int placement = GameSettings.CooldownPlacement;   // 0＝右に重ねる／1＝その場に残す／2＝上の左に重ねる
        bool freeScroll = GameSettings.HandFreeScroll;    // 端に重ねずに、画面の外まで送る

        bool touching = Touching;
        if (placement == 1) cooling.Clear();
        if (!touching)
        {
            // 使える／使ったの入れ替えは、指を離している時だけ
            foreach (SkillButtonUI c in cards)
            {
                bool cd = placement != 1 && c.skill.CooldownRatio > 0f && !SkillSelectionController.IsSelected(c);
                if (cd) cooling.Add(c); else cooling.Remove(c);
            }
            // 指を離したら、少し惰性で滑ってから止まる
            if (dragging) dragging = false;
            scroll += velocity * Time.unscaledDeltaTime;
            velocity = Mathf.Lerp(velocity, 0f, 1f - Mathf.Exp(-6f * Time.unscaledDeltaTime));
        }

        List<SkillButtonUI> ready = cards.FindAll(c => !cooling.Contains(c));
        List<SkillButtonUI> pile = cards.FindAll(c => cooling.Contains(c));

        float width = bar.rect.width;
        float big = cardSize;
        float small = big * pileScale;
        float pileWidth = pile.Count > 0 ? small + (pile.Count - 1) * small * pileStep + gap : 0f;
        if (placement == 2) pileWidth = 0f;   // 山は一覧の上に出すので、横の幅は取らない
        float view = Mathf.Max(big, width - pileWidth - gap);          // 使えるカードを見せる幅
        float content = ready.Count * big + (ready.Count - 1) * gap;
        float maxScroll = Mathf.Max(0f, content - view);
        scroll = Mathf.Clamp(scroll, 0f, maxScroll);
        if (scroll <= 0f || scroll >= maxScroll) velocity = 0f;

        float k = 1f - Mathf.Exp(-14f * Time.unscaledDeltaTime);
        float y = big / 2f + 14f;
        float step = big * stackStep;
        float center = view / 2f;
        List<(SkillButtonUI c, float depth)> order = new List<(SkillButtonUI, float)>();
        for (int i = 0; i < ready.Count; i++)
        {
            // 列の上での位置（左端）。見える範囲から出た分は、端にぎゅっと重ねる
            float s = gap + i * (big + gap) - scroll;
            float left = s;
            float maxLeft = view - big;
            // はみ出したカード1枚ごとに step だけずらして重ねる（設定で「画面の外まで送る」なら重ねずにそのまま）
            if (!freeScroll)
            {
                if (s > maxLeft) left = maxLeft + (s - maxLeft) / (big + gap) * step;
                if (s < gap) left = gap + (s - gap) / (big + gap) * step;
                left = Mathf.Clamp(left, gap - step * 3f, maxLeft + step * 3f);
            }
            Place(ready[i], new Vector2(left + big / 2f, y), big, k);
            order.Add((ready[i], -Mathf.Abs(left + big / 2f - center)));
        }

        float px = width - pileWidth + small / 2f;
        float py = small / 2f + 14f;
        if (placement == 2)
        {
            // 一覧のすぐ上の左（自動スキルの印と同じ高さ）。自動スキルの印があれば、その右隣から並べる
            Transform autoRow = bar.parent != null ? bar.parent.Find("AutoSkillRow") : null;
            int autoCount = 0;
            if (autoRow != null) foreach (Transform t in autoRow) if (t.gameObject.activeSelf) autoCount++;
            px = 14f + autoCount * 180f + small / 2f;
            py = bar.rect.height + 4f + small / 2f;
        }
        foreach (SkillButtonUI c in pile)
        {
            Place(c, new Vector2(px, py), small, k);
            px += placement == 2 ? small + 8f : small * pileStep;   // 上の左に出す時は、重ねずに並べる
        }

        // 重なり：見ている真ん中に近いカードほど上。山は使えるカードより上で、右ほど上
        order.Sort((a, b) => a.depth.CompareTo(b.depth));
        int idx = 0;
        foreach (var o in order) o.c.transform.SetSiblingIndex(idx++);
        foreach (SkillButtonUI c in pile) c.transform.SetSiblingIndex(idx++);
    }

    void Place(SkillButtonUI c, Vector2 target, float size, float k)
    {
        RectTransform rt = (RectTransform)c.transform;
        rt.anchorMin = rt.anchorMax = Vector2.zero;
        rt.pivot = new Vector2(0.5f, 0.5f);
        if (!current.TryGetValue(c, out var cur)) cur = (target, size);
        cur.pos = Vector2.Lerp(cur.pos, target, dragging ? 1f : k);   // 指で送っている間は、指にぴったり付いてくる
        cur.size = Mathf.Lerp(cur.size, size, k);
        current[c] = cur;
        rt.anchoredPosition = cur.pos;
        rt.sizeDelta = new Vector2(cur.size, cur.size);
    }
}
