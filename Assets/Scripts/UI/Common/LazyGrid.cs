using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
// ★ 見えている分だけ札を作る一覧（2026-11-13）
//   GridLayoutGroup / VerticalLayoutGroup の中身（content）に付ける。
//   行ごとに軽い「升」（空の RectTransform）だけ並べ、升が画面（＋余白）に入った時にだけ本物の札を prefab から作る。
//   ★ 札は升の中ではなく、升と同じ場所（content の直の子）に差し込み、その間は升を隠す。升を挟むと札の中の AspectRatioFitter の計算がずれて枠が崩れた。
//   画面から遠く離れた升の札は、消さずに型ごとの貯めに戻して使い回す（Setup を呼び直すので、札の部品は使い回せる物に限る）。
//   武器が200本あっても、作る札は画面に見える十数枚だけ。レア度の光の演出（Update）も見えている札だけ動く。
//   使い方：
//     LazyGrid g = LazyGrid.On(content); g.Clear();
//     RectTransform slot = g.AddSlot(prefab, card => card.GetComponent<X>().Setup(...));   // 升を足す（札は後で作る）
//     g.AddRaw(rect);                                                                        // 見出しなど、いつも作る物
//     g.Apply(slot, card => ...);                                                             // 札が出来ていればすぐ、まだなら作った時に
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
public class LazyGrid : MonoBehaviour
{
    class Slot
    {
        public RectTransform rect;
        public GameObject prefab;
        public Func<RectTransform, GameObject> make;   // prefab の代わりに作る関数（使い回さず、外れたら消す）
        public Action<GameObject> setup;
        public GameObject card;
        public List<Action<GameObject>> pending;
    }

    public float margin = 500f;          // 画面の上下にこの分だけ余裕を持って作る
    public Action<GameObject> onRecycle; // 札を貯めに戻す前に呼ぶ（選択の印を外すなど）

    readonly List<Slot> slots = new List<Slot>();
    readonly List<GameObject> raws = new List<GameObject>();
    readonly Dictionary<GameObject, Stack<GameObject>> pool = new Dictionary<GameObject, Stack<GameObject>>();
    readonly Dictionary<GameObject, GameObject> prefabOf = new Dictionary<GameObject, GameObject>();
    RectTransform content, viewport;
    Transform poolRoot;
    bool dirty;
    Vector2 lastContentPos = new Vector2(float.NaN, float.NaN);

    public int SlotCount => slots.Count + raws.Count;

    public static LazyGrid On(Transform content)
    {
        if (content == null) return null;
        LazyGrid g = content.GetComponent<LazyGrid>();
        if (g == null) g = content.gameObject.AddComponent<LazyGrid>();
        g.content = (RectTransform)content;
        ScrollRect sr = content.GetComponentInParent<ScrollRect>(true);
        g.viewport = sr != null ? (sr.viewport != null ? sr.viewport : (RectTransform)sr.transform) : (RectTransform)content.parent;
        if (g.poolRoot == null)
        {
            GameObject pr = new GameObject("LazyGridPool", typeof(RectTransform));
            pr.transform.SetParent(sr != null ? sr.transform : content.parent, false);
            pr.SetActive(false);
            g.poolRoot = pr.transform;
        }
        return g;
    }

    // 升を全部消す（札は貯めに戻す）。いつも作る物（AddRaw）は消す。everything なら content の子を全部消す（見出しなども）
    public void Clear(bool everything = false)
    {
        foreach (Slot s in slots) { Recycle(s); if (s.rect != null) Destroy(s.rect.gameObject); }
        slots.Clear();
        foreach (GameObject r in raws) if (r != null) Destroy(r);
        raws.Clear();
        if (everything && content != null)
            for (int i = content.childCount - 1; i >= 0; i--) Destroy(content.GetChild(i).gameObject);
        dirty = true;
    }

    // 縦の一覧用：高さ height の升を足し、見えた時に make(升) で作る（使い回さず、外れたら消す）
    public RectTransform AddSlot(float height, Func<RectTransform, GameObject> make, string name = "Slot")
    {
        GameObject go = new GameObject(name, typeof(RectTransform));
        RectTransform rt = (RectTransform)go.transform;
        rt.SetParent(content, false);
        LayoutElement le = go.AddComponent<LayoutElement>();
        le.preferredHeight = height; le.minHeight = height; le.flexibleWidth = 1f;
        slots.Add(new Slot { rect = rt, make = make });
        dirty = true;
        return rt;
    }

    // 今作ってある札だけを回す（見た目の更新など）
    public void ForEachCard(Action<GameObject> act)
    {
        if (act == null) return;
        foreach (Slot s in slots) if (s.card != null) act(s.card);
    }

    public RectTransform AddSlot(GameObject prefab, Action<GameObject> setup, string name = "Slot")
    {
        GameObject go = new GameObject(name, typeof(RectTransform));
        RectTransform rt = (RectTransform)go.transform;
        rt.SetParent(content, false);
        slots.Add(new Slot { rect = rt, prefab = prefab, setup = setup });
        dirty = true;
        return rt;
    }

    public void AddRaw(GameObject go) { if (go != null) raws.Add(go); dirty = true; }

    // 升の場所（札が出来ていれば札、まだなら升。案内の矢印や飛ぶ演出はこれを使う）
    public RectTransform RectOf(RectTransform slot)
    {
        Slot s = slots.Find(x => x.rect == slot);
        return s != null && s.card != null ? (RectTransform)s.card.transform : slot;
    }

    // 升の札（まだ作っていなければ null）
    public GameObject CardOf(RectTransform slot)
    {
        Slot s = slots.Find(x => x.rect == slot);
        return s != null ? s.card : null;
    }

    // 札が出来ていればすぐ、まだなら作った時に
    public void Apply(RectTransform slot, Action<GameObject> act)
    {
        Slot s = slots.Find(x => x.rect == slot);
        if (s == null || act == null) return;
        if (s.card != null) { act(s.card); return; }
        (s.pending ??= new List<Action<GameObject>>()).Add(act);
    }

    void OnEnable() { dirty = true; }

    void LateUpdate()
    {
        if (content == null || viewport == null) return;
        if (!dirty && content.anchoredPosition == lastContentPos) return;
        if (dirty) LayoutRebuilder.ForceRebuildLayoutImmediate(content);   // 升の位置を決めてから見る（升は軽い）
        dirty = false;
        lastContentPos = content.anchoredPosition;
        Sweep();
    }

    void Sweep()
    {
        float vh = viewport.rect.height;
        float top = viewport.rect.yMax + margin, bottom = viewport.rect.yMin - margin;
        foreach (Slot s in slots)
        {
            if (s.rect == null) continue;
            RectTransform r = s.card != null ? (RectTransform)s.card.transform : s.rect;
            Vector3 p = viewport.InverseTransformPoint(r.position);
            float h = r.rect.height;
            bool visible = p.y - h <= top && p.y + h >= bottom;
            if (visible && s.card == null) Build(s);
            else if (!visible && s.card != null) Recycle(s);
        }
    }

    void Build(Slot s)
    {
        GameObject card = null;
        if (s.make != null) card = s.make(content);
        else
        {
            if (s.prefab == null) return;
            if (pool.TryGetValue(s.prefab, out Stack<GameObject> st)) while (st.Count > 0 && card == null) card = st.Pop();
            if (card == null) { card = Instantiate(s.prefab); prefabOf[card] = s.prefab; }
        }
        if (card == null) return;
        RectTransform rt = (RectTransform)card.transform;
        rt.SetParent(content, false);
        rt.SetSiblingIndex(s.rect.GetSiblingIndex());
        rt.localScale = Vector3.one;
        s.rect.gameObject.SetActive(false);   // 升は隠す（Layout は非表示の子を数えない）
        card.SetActive(true);
        s.card = card;
        dirty = true;   // 差し込んだ札の位置を決め直す
        s.setup?.Invoke(card);
        if (s.pending != null) { foreach (Action<GameObject> a in s.pending) a(card); s.pending = null; }
    }

    void Recycle(Slot s)
    {
        if (s.card == null) return;
        GameObject card = s.card; s.card = null;
        onRecycle?.Invoke(card);
        if (s.rect != null)
        {
            s.rect.SetSiblingIndex(card.transform.GetSiblingIndex());
            s.rect.gameObject.SetActive(true);
        }
        card.SetActive(false);
        card.transform.SetParent(poolRoot, false);
        dirty = true;
        if (prefabOf.TryGetValue(card, out GameObject prefab))
        {
            if (!pool.TryGetValue(prefab, out Stack<GameObject> st)) { st = new Stack<GameObject>(); pool[prefab] = st; }
            st.Push(card);
        }
        else Destroy(card);
    }
}
