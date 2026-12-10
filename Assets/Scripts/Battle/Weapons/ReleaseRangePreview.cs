using UnityEngine;
using System.Collections.Generic;

// ★ 長押しを「今離したら」どこに当たるかを、武器ごとに見せる（2026-10-23）
//   ・近接武器：離すと、武器はばねのように元の軌道へ戻りながら回り、その通り道の近くの敵を薙ぎ払う。
//     武器から伸びる台形（武器の所は細く、戻り着く所ほど広い）で、その通り道を描く（通り道に沿って少し曲がる）。
//     溜まる前は淡く、薙ぎ払える溜めになると明るくなり、範囲の中の敵の足元に印
//   ・遠距離武器：満タン（光った）になった武器ごとに、武器から撃つ相手へ光の筋（武器の所は太く）を伸ばし、
//     武器を輪で囲み、相手の照準の上にその武器の絵を出す（敵の方だけ見ていても、どの武器が撃つか分かる）
public class ReleaseRangePreview : MonoBehaviour
{
    static readonly Color MeleeColor = new Color(1f, 0.85f, 0.4f, 1f);
    static readonly Color MeleeReadyColor = new Color(1f, 0.28f, 0.2f, 1f);   // ★ 2026-11-05 溜まった（離せば薙ぎ払える）：赤
    static readonly Color RangedColor = new Color(1f, 0.55f, 0.3f, 1f);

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
    readonly HashSet<EnemyController> marked = new HashSet<EnemyController>();
    float time;
    static Material material;

    void OnDestroy()
    {
        foreach (Strip s in strips) if (s.obj != null) Destroy(s.obj);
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

        bool show = GameSettings.ReleaseGuide;   // ★ 設定でオフにできる
        weaponBuffer.Clear();
        if (show) GetComponentsInChildren(weaponBuffer);   // ★ 2026-10-26 毎フレーム配列を作らない
        foreach (WeaponBase w in weaponBuffer)
        {
            if (!show) break;
            if (w == null || !w.HasPlayerHold || !w.IsHoldInput) continue;
            if (w.IsMeleeOrbit) { if (!w.IsMeleeRecovering) DrawSweep(w, pulse); }   // 薙ぎ払いの後の待ちの間は、離しても何も起きないので出さない
            else if (w.IsReleaseShotReady) DrawShot(w, pulse);
        }

        foreach (EnemyController e in marked)
        {
            SpriteRenderer m = Take(SkillFx.TargetRing, 5);   // ★ 2026-12-09 狙っている相手は回る刻みの輪
            m.transform.position = e.transform.position;
            SkillFx.SetDiameter(m, 0.75f + 0.12f * pulse);
            m.color = SkillFx.A(MeleeReadyColor, 0.85f);   // 印が付くのは溜まった時だけなので赤
        }

        foreach (Strip s in strips) if (s.obj != null && s.obj.activeSelf != s.used) s.obj.SetActive(s.used);
        for (int i = usedSprites; i < pool.Count; i++)
            if (pool[i] != null && pool[i].gameObject.activeSelf) pool[i].gameObject.SetActive(false);
    }

    // ━━━ 近接：武器から伸びる台形 ━━━
    void DrawSweep(WeaponBase w, float pulse)
    {
        w.PredictReleaseSweep(path);
        if (path.Count < 2) return;
        bool charged = w.ReleaseCharged;
        float r = w.SweepHitRadius;
        // 武器の所は細く（当たりの半径の0.75倍）、戻り着く所は広く（1.25倍）。平均すると実際の当たりの幅になる
        float edgeA = charged ? 0.7f + 0.25f * pulse : 0.25f;
        float fillA = charged ? 0.24f + 0.08f * pulse : 0.07f;
        BuildStrip(path, i => Mathf.Lerp(r * 0.75f, r * 1.25f, (float)i / (path.Count - 1)), charged ? MeleeReadyColor : MeleeColor, edgeA, fillA, 1);

        if (!charged) return;
        // ★ 2026-10-26：敵の名簿から（以前は毎フレーム、道の点ごとに OverlapCircleAll で配列を作っていた）。体の大きさの分 0.3 足す
        foreach (EnemyController e in EnemyController.Active)
        {
            if (e == null || e.GetCurrentHP() <= 0f) continue;
            Vector3 ep = e.transform.position;
            for (int i = 0; i < path.Count; i += 2)
                if (Vector2.Distance(path[i], ep) <= r + 0.3f) { marked.Add(e); break; }
        }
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
