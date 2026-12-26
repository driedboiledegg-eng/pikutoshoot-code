using UnityEngine;
using System.Collections.Generic;

// ★ 長押しを「今離したら」どこに当たるかを見せる（2026-10-23。近接は 2026-12-26 に作り直し）
//   ・近接武器：届く距離に「目盛りの輪」。武器の所から、溜まった分だけ目盛りが白く点き、満タンでつながって金になる。
//       輪は最大 2 つ（近い・遠い）。届く距離が近い武器（差 0.35 未満）は 1 つの輪にまとめる。
//       同じ輪で溜め時間が大きく違う武器（差 0.6 秒以上）は、内側にもう 1 段。溜まるほど輪が太くなる（色は増やさない）。
//       離したら当たる敵の足元に印（白＝当たる、金＝満タンの一撃）。早く離すと、欠けた輪が少し残って消える
//   ・遠距離武器：満タン（光った）になった武器ごとに、武器から撃つ相手へ光の筋（武器の所は太く）を伸ばし、
//     武器を輪で囲み、相手の照準の上にその武器の絵を出す（敵の方だけ見ていても、どの武器が撃つか分かる）
//   色：白＝溜めている、金＝離せる。赤は敵の攻撃だけに使う
public class ReleaseRangePreview : MonoBehaviour
{
    static readonly Color White = new Color(0.89f, 0.93f, 0.94f, 1f);
    static readonly Color Gold = new Color(1f, 0.81f, 0.33f, 1f);
    static readonly Color RangedColor = Gold;

    const float GroupGap = 0.35f;    // 届く距離がこれだけ違えば、別の輪
    const float LayerGap = 0.6f;     // 溜め時間がこれだけ（秒）違えば、別の段
    const float LayerInset = 0.15f;  // 段の間隔

    // 輪の 1 段。溜めが終わった後も、少し残して消す
    class Ring
    {
        public GameObject obj; public MeshRenderer renderer; public MaterialPropertyBlock block;
        public bool used, full; public float reach, from, length, dir, width, alpha, gone, popAt = -1f;
    }
    readonly Ring[] rings = new Ring[4];   // 近い輪の外・内、遠い輪の外・内
    readonly List<WeaponBase> melee = new List<WeaponBase>();
    readonly List<WeaponBase> layer = new List<WeaponBase>();
    readonly List<EnemyController> found = new List<EnemyController>();
    static Material ringMaterial; static Mesh quad;

    class Strip
    {
        public GameObject obj;
        public Mesh mesh;
        public bool used;
    }
    readonly List<Strip> strips = new List<Strip>();
    readonly List<SpriteRenderer> pool = new List<SpriteRenderer>();
    int usedSprites;
    readonly List<Vector3> path = new List<Vector3>();
    readonly Dictionary<EnemyController, bool> marked = new Dictionary<EnemyController, bool>();   // 敵 → 満タンの一撃が当たるか
    float time;
    static Material material;

    void OnDestroy()
    {
        foreach (Strip s in strips) if (s.obj != null) Destroy(s.obj);
        foreach (Ring g in rings) if (g != null && g.obj != null) Destroy(g.obj);
        foreach (SpriteRenderer r in pool) if (r != null) Destroy(r.gameObject);
    }

    static readonly System.Collections.Generic.List<WeaponBase> weaponBuffer = new System.Collections.Generic.List<WeaponBase>();

    void LateUpdate()
    {
        time += Time.unscaledDeltaTime;
        float pulse = 0.5f + 0.5f * Mathf.Sin(time * 8f);
        foreach (Strip s in strips) s.used = false;
        usedSprites = 0;
        marked.Clear();
        melee.Clear();

        bool show = GameSettings.ReleaseGuide;   // ★ 設定でオフにできる
        weaponBuffer.Clear();
        if (show) GetComponentsInChildren(weaponBuffer);   // ★ 2026-10-26 毎フレーム配列を作らない
        foreach (WeaponBase w in weaponBuffer)
        {
            if (!show) break;
            if (w == null || !w.HasPlayerHold || !w.IsHoldInput) continue;
            if (w.IsMeleeOrbit) { if (w.SweepsAround && !w.IsMeleeRecovering && w.Charge01 > 0f) melee.Add(w); }   // 薙ぎ払いの後の待ちの間は、離しても何も起きないので出さない
            else if (w.IsReleaseShotReady) DrawShot(w, pulse);
        }

        DrawSweeps();
        foreach (KeyValuePair<EnemyController, bool> k in marked)
        {
            SpriteRenderer m = Take(SkillFx.TargetRing, 5);   // ★ 2026-12-09 狙っている相手は回る刻みの輪
            m.transform.position = k.Key.transform.position;
            SkillFx.SetDiameter(m, 0.75f + (k.Value ? 0.12f * pulse : 0f));
            m.color = SkillFx.A(k.Value ? Gold : White, k.Value ? 0.95f : 0.75f);
        }

        foreach (Strip s in strips) if (s.obj != null && s.obj.activeSelf != s.used) s.obj.SetActive(s.used);
        for (int i = usedSprites; i < pool.Count; i++)
            if (pool[i] != null && pool[i].gameObject.activeSelf) pool[i].gameObject.SetActive(false);
    }

    // ━━━ 近接：目盛りの輪 ━━━
    void DrawSweeps()
    {
        foreach (Ring g in rings) if (g != null) g.used = false;
        if (melee.Count > 0)
        {
            foreach (WeaponBase w in melee)
            {
                if (!w.ReleaseCharged) continue;
                w.CollectSweepNow(found);
                foreach (EnemyController e in found)
                {
                    if (e.GetCurrentHP() <= 0f) continue;
                    marked.TryGetValue(e, out bool full);
                    marked[e] = full || w.Charge01 >= 1f;
                }
            }
            melee.Sort((a, b) => a.ReleaseReach.CompareTo(b.ReleaseReach));
            int split = Split(melee, w => w.ReleaseReach, GroupGap);
            if (split > 0) DrawGroup(0, 0, split, false);
            DrawGroup(split > 0 ? 2 : 0, split, melee.Count, true);
        }
        for (int i = 0; i < rings.Length; i++) if (rings[i] != null) Show(rings[i]);
    }

    // 並べた武器の、いちばん離れた所で 2 つに分ける（離れていなければ 0）
    static int Split(List<WeaponBase> list, System.Func<WeaponBase, float> value, float gap)
    {
        int at = 0;
        for (int i = 1; i < list.Count; i++)
        {
            float d = value(list[i]) - value(list[i - 1]);
            if (d >= gap) { gap = d; at = i; }
        }
        return at;
    }

    // melee の from〜to を 1 つの輪に。outer：いちばん外の輪（先に溜まった内側の輪は、細く引っ込める）
    void DrawGroup(int slot, int from, int to, bool outer)
    {
        float reach = melee[to - 1].ReleaseReach;
        layer.Clear();
        for (int i = from; i < to; i++) layer.Add(melee[i]);
        layer.Sort((a, b) => a.ChargeSeconds.CompareTo(b.ChargeSeconds));
        int split = Split(layer, w => w.ChargeSeconds, LayerGap);
        if (split > 0)
        {
            bool first = Layer(slot, 0, split, reach, 0.065f, outer);
            Layer(slot + 1, split, layer.Count, reach - LayerInset, first ? 0.065f : 0.035f, outer);   // 速い方が済んだら、遅い方を太く
        }
        else Layer(slot, 0, layer.Count, reach, 0.065f, outer);
    }

    bool Layer(int slot, int from, int to, float reach, float width, bool outer)
    {
        WeaponBase lead = layer[from];
        float charge = 1f;
        for (int i = from; i < to; i++)
        {
            if (layer[i].ReleaseReach > lead.ReleaseReach) lead = layer[i];
            charge = Mathf.Min(charge, layer[i].Charge01);
        }
        Ring g = rings[slot];
        if (g == null) g = rings[slot] = NewRing();
        bool full = charge >= 1f;
        if (full && !(g.full && g.gone <= 0f)) g.popAt = time;
        g.used = true; g.gone = 0f; g.full = full;
        g.reach = reach; g.from = lead.SweepAngle; g.length = 360f * charge; g.dir = lead.OrbitDirection;
        g.width = full && !outer ? 0.035f : width;
        g.alpha = full && !outer ? 0.6f : 0.95f;
        return full;
    }

    Ring NewRing()
    {
        if (ringMaterial == null) ringMaterial = new Material(Resources.Load<Shader>("Shaders/ReleaseRing"));
        if (quad == null)
        {
            quad = new Mesh { vertices = new[] { new Vector3(-1, -1), new Vector3(1, -1), new Vector3(-1, 1), new Vector3(1, 1) }, triangles = new[] { 0, 2, 1, 1, 2, 3 } };
            quad.RecalculateBounds();
        }
        Ring g = new Ring { obj = new GameObject("ReleaseRing"), block = new MaterialPropertyBlock() };
        g.obj.AddComponent<MeshFilter>().sharedMesh = quad;
        g.renderer = g.obj.AddComponent<MeshRenderer>();
        g.renderer.sharedMaterial = ringMaterial;
        RenderLayers.Set(g.renderer, "Shadow");   // 床の上・敵の下
        g.renderer.sortingOrder = 6;
        return g;
    }

    void Show(Ring g)
    {
        float alpha = g.alpha, reach = g.reach, track = 0.22f;
        if (!g.used)
        {
            g.gone += Time.unscaledDeltaTime;
            track = 0f;
            if (g.full) { alpha *= 1f - g.gone / 0.2f; reach += g.gone * 0.8f; }   // 満タン：広がって消える
            else alpha *= 1f - Mathf.Clamp01((g.gone - 0.2f) / 0.2f);              // 早く離した：欠けた輪が残って消える
            if (g.length < 1f) alpha = 0f;
        }
        bool on = alpha > 0f;
        if (g.obj.activeSelf != on) g.obj.SetActive(on);
        if (!on) { g.alpha = 0f; g.full = false; return; }   // 消えたら、次に溜めるまで出さない
        float pop = g.popAt >= 0f ? (time - g.popAt) / 0.22f : 1f;
        float half = reach + 0.4f;
        g.obj.transform.position = transform.position;
        g.obj.transform.localScale = new Vector3(half, half, 1f);
        Color c = g.full ? Gold : White;
        if (g.full && g.used) c = Color.Lerp(c, new Color(1f, 0.96f, 0.8f), Mathf.Max(0f, 1f - pop) * 0.8f + 0.12f * Mathf.Sin(time * 16f) + 0.12f);
        g.block.SetVector("_Shape", new Vector4(reach, Mathf.Round(2f * Mathf.PI * reach / 0.42f), g.width, half));
        g.block.SetVector("_Arc", new Vector4(g.from, g.length, g.dir, pop < 1f ? pop * 0.3f : -1f));
        g.block.SetVector("_Fade", new Vector4(alpha, track, g.full ? 0.4f : 0.22f, 0f));
        g.block.SetColor("_Color", c);
        g.renderer.SetPropertyBlock(g.block);
    }

    // ━━━ 遠距離：武器から相手へ光の筋、武器を囲む輪、相手の上に武器の絵 ━━━
    void DrawShot(WeaponBase w, float pulse)
    {
        GameObject target = w.ReleaseShotTarget();
        if (target == null) return;
        Vector3 from = w.transform.position, to = target.transform.position;
        if ((to - from).sqrMagnitude < 0.01f) return;

        // 光の筋：武器の所は太く、相手の所は細く。先へ流れる明るさの波
        path.Clear();
        const int N = 16;
        for (int i = 0; i <= N; i++) path.Add(Vector3.Lerp(from, to, (float)i / N));
        BuildStrip(path, i => Mathf.Lerp(0.16f, 0.05f, (float)i / N), RangedColor,
            0.75f + 0.2f * pulse, 0.45f, 6, flow: true);

        // 撃つ武器を囲む輪
        SpriteRenderer ring = Take(SkillFx.Ring, 7);
        ring.transform.position = from;
        SkillFx.SetDiameter(ring, 0.7f + 0.1f * pulse);
        ring.color = SkillFx.A(RangedColor, 0.9f);

        // 相手の照準と、その上にこの武器の絵
        SpriteRenderer ret = Take(SkillFx.TargetRing, 6);
        ret.transform.position = to;
        SkillFx.SetDiameter(ret, 0.9f + 0.15f * pulse);
        ret.color = SkillFx.A(RangedColor, 0.75f + 0.25f * pulse);
        Sprite icon = w.weaponData != null ? (w.weaponData.iconSprite != null ? w.weaponData.iconSprite : w.weaponData.weaponSprite) : null;
        if (icon != null)
        {
            SpriteRenderer back = Take(SkillFx.Glow, 7);
            back.transform.position = to + new Vector3(0f, 0.75f, 0f);
            SkillFx.SetDiameter(back, 0.75f);
            back.color = new Color(0.1f, 0.05f, 0.02f, 0.75f);
            SpriteRenderer ic = Take(icon, 8);
            ic.transform.position = to + new Vector3(0f, 0.75f + 0.04f * pulse, 0f);
            // ★ 2026-11-13 長い方の辺を 0.5 に合わせる（幅だけで合わせると、細長い槍の絵が画面の半分まで伸びていた）
            SkillFx.SetLongestSide(ic, 0.5f);
            ic.color = Color.white;
        }
    }

    // 点の並びに沿った帯（幅は点ごと）。縁を明るく、中を淡く。flow：明るさの波が先へ流れる
    void BuildStrip(List<Vector3> pts, System.Func<int, float> halfWidth, Color color, float edgeAlpha, float fillAlpha, int order, bool flow = false)
    {
        Strip s = TakeStrip(order);
        int n = pts.Count;
        Vector3[] v = new Vector3[n * 3];
        Color[] c = new Color[n * 3];
        int[] tri = new int[(n - 1) * 12];
        for (int i = 0; i < n; i++)
        {
            Vector3 d = i < n - 1 ? pts[i + 1] - pts[i] : pts[i] - pts[i - 1];
            Vector3 normal = new Vector3(-d.y, d.x, 0f).normalized;
            float hw = halfWidth(i);
            v[i * 3] = pts[i] + normal * hw;
            v[i * 3 + 1] = pts[i];
            v[i * 3 + 2] = pts[i] - normal * hw;
            float wave = flow ? 0.6f + 0.4f * Mathf.Sin((float)i / n * 12f - time * 10f) : 1f;
            c[i * 3] = SkillFx.A(color, edgeAlpha * wave);
            c[i * 3 + 1] = SkillFx.A(color, fillAlpha * wave);
            c[i * 3 + 2] = SkillFx.A(color, edgeAlpha * wave);
        }
        for (int i = 0; i < n - 1; i++)
        {
            int a = i * 3, b = (i + 1) * 3, t = i * 12;
            tri[t] = a; tri[t + 1] = b; tri[t + 2] = a + 1;
            tri[t + 3] = a + 1; tri[t + 4] = b; tri[t + 5] = b + 1;
            tri[t + 6] = a + 1; tri[t + 7] = b + 1; tri[t + 8] = a + 2;
            tri[t + 9] = a + 2; tri[t + 10] = b + 1; tri[t + 11] = b + 2;
        }
        s.mesh.Clear();
        s.mesh.vertices = v;
        s.mesh.colors = c;
        s.mesh.triangles = tri;
        s.mesh.RecalculateBounds();
    }

    Strip TakeStrip(int order)
    {
        Strip s = strips.Find(x => !x.used);
        if (s == null)
        {
            s = new Strip { obj = new GameObject("ReleasePreviewStrip"), mesh = new Mesh() };
            s.mesh.MarkDynamic();
            s.obj.AddComponent<MeshFilter>().sharedMesh = s.mesh;
            MeshRenderer mr = s.obj.AddComponent<MeshRenderer>();
            if (material == null) material = new Material(Shader.Find("Sprites/Default"));
            mr.sharedMaterial = material;
            strips.Add(s);
        }
        s.used = true;
        MeshRenderer renderer = s.obj.GetComponent<MeshRenderer>();
        RenderLayers.Set(renderer, "Effect");
        renderer.sortingOrder = order;
        return s;
    }

    SpriteRenderer Take(Sprite sprite, int order)
    {
        SpriteRenderer s;
        if (usedSprites < pool.Count && pool[usedSprites] != null) s = pool[usedSprites];
        else
        {
            s = SkillFx.Make("ReleasePreview", sprite, Vector3.zero, 1f, Color.clear, "Effect", order, null);
            if (usedSprites < pool.Count) pool[usedSprites] = s; else pool.Add(s);
        }
        usedSprites++;
        if (s.sprite != sprite) s.sprite = sprite;
        s.sortingOrder = order;
        s.transform.rotation = Quaternion.identity;
        s.transform.localScale = Vector3.one;
        if (!s.gameObject.activeSelf) s.gameObject.SetActive(true);
        return s;
    }
}
