using UnityEngine;
using System.Collections.Generic;

// ★ 長押しを「今離したら」どこに当たるかを見せる（2026-10-23。近接は 2026-12-26 に作り直し）
//   ・近接武器：届く距離に「目盛りの輪」。武器の所から、溜まった分だけ目盛りが白く点き、満タンでつながって金になる。
//       輪は最大 2 つ（近い・遠い）。届く距離が近い武器（差 0.35 未満）は 1 つの輪にまとめる。
//       同じ輪で溜め時間が大きく違う武器（差 0.6 秒以上）は、内側にもう 1 段。溜まるほど輪が太くなる（色は増やさない）。
//       離したら当たる敵の足元に印（白＝当たる、金＝満タンの一撃）。早く離すと、欠けた輪が少し残って消える
//   ・遠距離武器：武器から相手へ「目盛りの線」。溜まった分だけ白く点き、敵までつながって撃てるようになると金
//   見え方：どれも地面に刻んだ溝に光が灯る描き方（ReleaseRing.shader）。立っている置き物・敵・武器の下に敷き、地面の模様を透かす
//   色：白＝溜めている、金＝離せる。赤は敵の攻撃だけに使う
public class ReleaseRangePreview : MonoBehaviour
{
    static readonly Color White = new Color(0.8f, 0.9f, 0.93f, 1f);
    static readonly Color Gold = new Color(1f, 0.75f, 0.27f, 1f);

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

    readonly Dictionary<EnemyController, bool> marked = new Dictionary<EnemyController, bool>();   // 敵 → 満タンの一撃が当たるか
    float time;

    void OnDestroy()
    {
        foreach (Ring g in rings) if (g != null && g.obj != null) Destroy(g.obj);
        foreach (Decal d in decals) if (d.obj != null) Destroy(d.obj);
        foreach (Decal[] m in footMarks.Values) foreach (Decal d in m) if (d.obj != null) Destroy(d.obj);
    }

    static readonly System.Collections.Generic.List<WeaponBase> weaponBuffer = new System.Collections.Generic.List<WeaponBase>();

    void LateUpdate()
    {
        time += Time.unscaledDeltaTime;
        float pulse = 0.5f + 0.5f * Mathf.Sin(time * 8f);
        usedDecals = 0;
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
            else if (w.IsChargeAiming) DrawShot(w);
            else if (w.IsReleaseShotReady) DrawShot(w);
        }

        DrawSweeps();
        FadeShots();
        foreach (KeyValuePair<EnemyController, bool> k in marked) FootMark(k.Key, k.Value, pulse);
        TidyFootMarks();
        for (int i = usedDecals; i < decals.Count; i++) if (decals[i].obj.activeSelf) decals[i].obj.SetActive(false);
    }

    // ━━━ 狙っている敵の足元の印：背景と同じ向きに寝かせた、回る刻み ━━━
    readonly Dictionary<EnemyController, SpriteRenderer> feet = new Dictionary<EnemyController, SpriteRenderer>();
    readonly Dictionary<EnemyController, List<SpriteRenderer>> bodies = new Dictionary<EnemyController, List<SpriteRenderer>>();
    readonly Dictionary<EnemyController, Decal[]> footMarks = new Dictionary<EnemyController, Decal[]>();
    readonly List<EnemyController> goneMarks = new List<EnemyController>();
    // 溜めていない間・倒れた敵の印をしまう
    void TidyFootMarks()
    {
        foreach (KeyValuePair<EnemyController, Decal[]> k in footMarks)
        {
            bool gone = k.Key == null;
            if (gone) goneMarks.Add(k.Key);
            foreach (Decal d in k.Value)
            {
                if (gone) Destroy(d.obj);
                else if (d.obj.activeSelf && !marked.ContainsKey(k.Key)) d.obj.SetActive(false);
            }
        }
        foreach (EnemyController e in goneMarks) { footMarks.Remove(e); feet.Remove(e); bodies.Remove(e); }
        goneMarks.Clear();
    }

    void FootMark(EnemyController e, bool full, float pulse)
    {
        if (!feet.TryGetValue(e, out SpriteRenderer foot))
        {
            foreach (SpriteRenderer sr in e.GetComponentsInChildren<SpriteRenderer>(true)) if (sr.name == "FootShadow" && (foot == null || sr.enabled)) foot = sr;
            feet[e] = foot;
            List<SpriteRenderer> body = new List<SpriteRenderer>();
            foreach (SpriteRenderer sr in e.GetComponentsInChildren<SpriteRenderer>(true)) if (sr != foot && RenderLayers.GetName(sr) == "Enemy") body.Add(sr);
            bodies[e] = body;
        }
        Vector3 at = foot != null && foot.enabled ? foot.bounds.center : e.transform.position + Vector3.down * 0.4f;
        float r = foot != null && foot.enabled ? Mathf.Clamp(foot.bounds.size.x * 0.46f, 0.5f, 1.6f) : 0.5f;
        r += full ? 0.05f * pulse : 0f;
        if (!footMarks.TryGetValue(e, out Decal[] halves))
            footMarks[e] = halves = new[] { FootHalf(0), FootHalf(3) };   // 奥の半分は敵の後ろ、手前の半分は足の前（置き物に隠れない）
        float size = r + 0.35f, top = e.transform.position.y;
        // 敵と置き物は上下の位置で前後が決まる（Y ソート）。奥の半分は、その敵の絵のすぐ後ろに並べる
        foreach (SpriteRenderer sr in bodies[e]) if (sr != null && sr.enabled) top = Mathf.Max(top, sr.bounds.center.y);
        halves[0].renderer.localBounds = new Bounds(new Vector3(0f, (top + 0.05f - at.y) / size, 0f), new Vector3(2f, 2f, 0.1f));
        for (int i = 0; i < 2; i++)
        {
            Decal d = halves[i];
            if (!d.obj.activeSelf) d.obj.SetActive(true);
            d.obj.transform.position = at;
            d.obj.transform.localScale = new Vector3(size, size, 1f);
            Paint(d.renderer, d.block, full ? Gold : White, new Vector4(r, 8f, 0.05f, 0.6f), new Vector4(i * 180f, 180f, 1f, -1f), new Vector4(1f, 0f, full ? 0.4f : 0.2f, -9f), new Vector4(at.x, at.y, 0f, 0f));
        }
    }

    static Decal FootHalf(int order)
    {
        Decal d = NewDecal("ReleaseFootMark");
        RenderLayers.Set(d.renderer, "Enemy");
        d.renderer.sortingOrder = order;
        return d;
    }

    static void Paint(MeshRenderer renderer, MaterialPropertyBlock b, Color c, Vector4 shape, Vector4 arc, Vector4 fade, Vector4 origin)
    {
        b.SetVector("_Shape", shape); b.SetVector("_Arc", arc); b.SetVector("_Fade", fade); b.SetVector("_Origin", origin); b.SetColor("_Color", c);
        renderer.SetPropertyBlock(b);
    }

    class Decal { public GameObject obj; public MeshRenderer renderer; public MaterialPropertyBlock block; }
    readonly List<Decal> decals = new List<Decal>();
    int usedDecals;
    Decal TakeDecal()
    {
        if (usedDecals == decals.Count) decals.Add(NewDecal("ReleaseMark"));
        Decal d = decals[usedDecals++];
        if (!d.obj.activeSelf) d.obj.SetActive(true);
        return d;
    }

    static Decal NewDecal(string name)
    {
        if (ringMaterial == null) ringMaterial = new Material(Resources.Load<Shader>("Shaders/ReleaseRing"));
        if (quad == null)
        {
            quad = new Mesh { vertices = new[] { new Vector3(-1, -1), new Vector3(1, -1), new Vector3(-1, 1), new Vector3(1, 1) }, triangles = new[] { 0, 2, 1, 1, 2, 3 } };
            quad.RecalculateBounds();
        }
        Decal d = new Decal { obj = new GameObject(name), block = new MaterialPropertyBlock() };
        d.obj.AddComponent<MeshFilter>().sharedMesh = quad;
        d.renderer = d.obj.AddComponent<MeshRenderer>();
        d.renderer.sharedMaterial = ringMaterial;
        RenderLayers.Set(d.renderer, "Shadow");   // 床の上・立っている置き物と敵の下
        d.renderer.sortingOrder = 40;
        return d;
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
        Decal d = NewDecal("ReleaseRing");
        return new Ring { obj = d.obj, renderer = d.renderer, block = d.block };
    }

    void Show(Ring g)
    {
        float alpha = g.alpha, reach = g.reach, track = 0.55f;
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
        if (g.full && g.used) c = Color.Lerp(c, new Color(1f, 0.93f, 0.7f), Mathf.Max(0f, 1f - pop) * 0.8f + 0.1f * Mathf.Sin(time * 16f) + 0.1f);
        Paint(g.renderer, g.block, c, new Vector4(reach, Mathf.Round(2f * Mathf.PI * reach / 0.42f), g.width, 1f), new Vector4(g.from, g.length, g.dir, pop < 1f ? pop * 0.3f : -1f),
            new Vector4(alpha, track, g.full ? 0.45f : 0.28f, -9f), new Vector4(transform.position.x, transform.position.y, 0f, 0f));
    }

    // ━━━ 遠距離：武器から相手へ、目盛りの線 ━━━
    //   溜まった分だけ、武器の方から目盛りが白く点く。敵までつながって撃てるようになると金。早く離すと、途切れた線が少し残って消える
    class Shot { public Vector3 from, to; public float charge, gone; public bool ready, used; }
    readonly Dictionary<WeaponBase, Shot> shots = new Dictionary<WeaponBase, Shot>();
    readonly List<WeaponBase> doneShots = new List<WeaponBase>();

    void DrawShot(WeaponBase w)
    {
        GameObject target = w.ChargeTarget != null ? w.ChargeTarget : w.ReleaseShotTarget();
        if (target == null) return;
        Vector3 from = w.transform.position, to = target.transform.position;
        if ((to - from).sqrMagnitude < 0.01f) return;
        if (!shots.TryGetValue(w, out Shot s)) shots[w] = s = new Shot();
        s.from = from; s.to = to; s.ready = w.IsReleaseShotReady; s.charge = s.ready ? 1f : Mathf.Min(w.Charge01, 0.97f); s.gone = 0f; s.used = true;
        Dashes(s, 1f, 0.55f);
        EnemyController e = target.GetComponentInParent<EnemyController>();
        if (e != null) { marked.TryGetValue(e, out bool full); marked[e] = full || s.ready; }
    }

    void FadeShots()
    {
        foreach (KeyValuePair<WeaponBase, Shot> k in shots)
        {
            Shot s = k.Value;
            if (s.used) { s.used = false; continue; }
            s.gone += Time.unscaledDeltaTime;
            float a = s.ready ? 1f - s.gone / 0.15f : 1f - Mathf.Clamp01((s.gone - 0.2f) / 0.2f);
            if (a <= 0f) { doneShots.Add(k.Key); continue; }
            Dashes(s, a, 0f);
        }
        foreach (WeaponBase w in doneShots) shots.Remove(w);
        doneShots.Clear();
    }

    void Dashes(Shot s, float alpha, float track)
    {
        const float Step = 0.42f, Start = 0.7f, End = 0.55f;
        Vector3 d = s.to - s.from; d.z = 0f;
        float length = d.magnitude - Start - End;
        if (length < Step) return;
        d.Normalize();
        int count = Mathf.Max(1, Mathf.RoundToInt(length / Step));
        Vector3 start = s.from + d * Start;
        Decal m = TakeDecal();
        m.obj.transform.SetPositionAndRotation(start + d * (length * 0.5f), Quaternion.Euler(0f, 0f, Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg));
        m.obj.transform.localScale = new Vector3(length * 0.5f + 0.3f, 0.4f, 1f);
        float wave = s.ready ? Mathf.Repeat(time * 16f, count + 5f) - 1f : -9f;   // 満タン：光が敵へ流れる
        Paint(m.renderer, m.block, s.ready ? Gold : White, new Vector4(length, count, 0.065f, 1f), new Vector4(0f, s.charge, 1f, -1f),
            new Vector4(0.95f * alpha, track, s.ready ? 0.45f : 0.28f, wave), new Vector4(start.x, start.y, d.x, d.y));
    }
}
