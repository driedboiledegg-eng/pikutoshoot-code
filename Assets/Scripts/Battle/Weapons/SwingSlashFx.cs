using System.Collections.Generic;
using UnityEngine;

// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
// ★ 2026-12-27 近接武器の普段の振りに出す、斬撃の光（開発者「溜めた時の攻撃の弱めのバージョン」）
//   溜め攻撃（ReleaseSweepFx）と同じ、足し算の青白い光。一撃の間（MeleeWeapon.Striking）だけ、
//     ・刃の先が通った所の三日月（外側ほど明るく、古い所から細くなって消える）
//     ・まっすぐ突く・押す動きは、三日月の代わりに武器の形のうすい残像
//   ・★ 2026-12-27 敵まで飛んでいく間と戻る間は、通った所に尾（開発者「どこに行ったか見にくい」）。行きは太く明るく、帰りは細くうすい
//   金色は溜め攻撃だけ・赤は敵の攻撃だけに使う。当たりは変えない
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
[DefaultExecutionOrder(210)]
public class SwingSlashFx : MonoBehaviour
{
    public static readonly Color Light = new Color(0.78f, 0.88f, 0.98f, 1f);
    public static float Power = 1f;                    // 光の濃さ（見本で比べる用）
    const float Life = 0.17f, Step = 7f, GhostLife = 0.13f, StepLength = 0.12f, GhostLength = 0.2f, Full = 2.2f, GhostAlpha = 0.13f, Slow = 3.5f;
    const int Ghosts = 14;
    static readonly float[] Across = { 0f, 0.55f, 0.88f, 1f }, Glow = { 0f, 0.09f, 0.55f, 0.9f };   // 刃の根元 → 先

    struct Mark { public Vector3 root, tip; public float at, turned; public bool first; }
    readonly List<Mark> marks = new List<Mark>();
    readonly List<Vector3> verts = new List<Vector3>(); readonly List<Color> colors = new List<Color>(); readonly List<int> tris = new List<int>();
    readonly SpriteRenderer[] ghosts = new SpriteRenderer[Ghosts]; readonly float[] left = new float[Ghosts];
    static Material light;
    MeleeWeapon weapon; SpriteRenderer sr; Color tint; int order, next; float sinceGhost;
    Mesh mesh; MeshRenderer band; bool on; Vector3 lastPos; float lastAngle;

    public static bool Attach(MeleeWeapon w, Color tint, int order)
    {
        if (w == null || w.holdSource != null) return false;
        SpriteRenderer sr = w.GetComponent<SpriteRenderer>(); if (sr == null) return false;
        SwingSlashFx f = w.gameObject.AddComponent<SwingSlashFx>(); f.weapon = w; f.sr = sr; f.tint = tint; f.order = order; return true;
    }

    // ─── 敵まで飛ぶ・戻る間の尾（武器の子にしない：振り始めても、来た道が少し残る）───
    TrailRenderer go, back;
    TrailRenderer Tail(string n, float width, float alpha, float keep)
    {
        TrailRenderer r = new GameObject(n).AddComponent<TrailRenderer>(); r.emitting = false; r.time = keep; r.minVertexDistance = 0.05f; r.sharedMaterial = GrainMaterial;
        r.widthCurve = new AnimationCurve(new Keyframe(0f, width), new Keyframe(1f, width * 0.15f)); Gradient g = new Gradient();
        g.SetKeys(new[] { new GradientColorKey(tint, 0f), new GradientColorKey(tint, 1f) }, new[] { new GradientAlphaKey(alpha, 0f), new GradientAlphaKey(alpha * 0.6f, 0.5f), new GradientAlphaKey(0f, 1f) }); r.colorGradient = g;
        r.sortingLayerID = sr.sortingLayerID; r.sortingOrder = order; return r;
    }
    void Follow(ref TrailRenderer r, bool fly, string n, float width, float alpha, float keep)
    {
        if (r == null) { if (!fly) return; r = Tail(n, width, alpha, keep); r.transform.position = transform.position; r.Clear(); }
        if (fly && !r.emitting) { r.emitting = false; r.transform.position = transform.position; r.Clear(); }   // 前の道とつながらない
        r.transform.position = transform.position; r.emitting = fly;
    }

    void LateUpdate()
    {
        Fade();
        bool free = weapon != null && sr != null && sr.enabled && !(weapon.ReleasePower > 0f) && !weapon.IsReleaseSwinging;
        Follow(ref go, free && weapon.CurrentState == WeaponState.Preparing, "FlyTail", 0.3f, 0.7f, 0.42f);
        Follow(ref back, free && weapon.CurrentState == WeaponState.PostFire, "BackTail", 0.14f, 0.3f, 0.2f);
        bool now = weapon != null && weapon.Striking && sr != null && sr.enabled && !(weapon.ReleasePower > 0f) && !weapon.IsReleaseSwinging;
        Vector3 pos = transform.position; float angle = transform.eulerAngles.z;
        if (now && !on) { lastPos = pos; lastAngle = angle; sinceGhost = 99f; Add(pos, angle, true); }
        else if ((now || on) && Speed(pos, angle) > Slow) Fill(pos, angle);   // 終わったコマも、最後の動きまで埋める
        on = now; lastPos = pos; lastAngle = angle;
        Build();
    }

    // 刃の先の速さ：振り終わりのゆっくりした戻りには光を出さない
    float Speed(Vector3 pos, float angle) => (Vector2.Distance(pos, lastPos) + Mathf.Abs(Mathf.DeltaAngle(lastAngle, angle)) * Mathf.Deg2Rad * 0.8f) / Mathf.Max(0.001f, Time.deltaTime);

    // 前のコマとの間を、回転の中心を求めて弧でつなぐ（速い振りでも角ばらない）
    void Fill(Vector3 pos, float angle)
    {
        float turn = Mathf.DeltaAngle(lastAngle, angle); Vector3 d = pos - lastPos; d.z = 0f;
        int n = Mathf.Clamp(Mathf.CeilToInt(Mathf.Max(Mathf.Abs(turn) / Step, d.magnitude / StepLength)), 0, 24);
        bool arc = Mathf.Abs(turn) > 4f; Vector3 center = Vector3.zero;
        if (arc) center = (lastPos + pos) * 0.5f + new Vector3(-d.y, d.x, 0f) * (0.5f / Mathf.Tan(turn * 0.5f * Mathf.Deg2Rad));
        for (int i = 1; i <= n; i++)
        {
            float k = i / (float)n; Vector3 at = arc ? center + Quaternion.Euler(0f, 0f, turn * k) * (lastPos - center) : Vector3.Lerp(lastPos, pos, k);
            Add(at, lastAngle + turn * k, false, Time.time - Time.deltaTime * (1f - k));
            sinceGhost += d.magnitude / GhostLength / n;
            if (!arc && sinceGhost >= 1f) { sinceGhost = 0f; Ghost(at, lastAngle + turn * k); }
        }
    }

    Sprite Shape(out Vector3 scale)
    {
        Sprite drawn = sr.forceRenderingOff ? WeaponLook.Picture(weapon.weaponData) : null; scale = drawn != null ? Vector3.one : transform.lossyScale; return drawn != null ? drawn : sr.sprite;
    }
    float stroke;   // この一振りで、刃の先が進んだ長さ
    void Add(Vector3 at, float angle, bool first, float when = -1f)
    {
        Sprite s = Shape(out Vector3 scale); if (s == null) return; Bounds b = s.bounds; Quaternion q = Quaternion.Euler(0f, 0f, angle);
        bool wide = b.size.x > b.size.y * 1.3f; Vector3 along = wide ? Vector3.right : Vector3.up; float low = wide ? b.min.x : b.min.y, high = wide ? b.max.x : b.max.y, m = Mathf.Abs(wide ? scale.x : scale.y);
        Vector3 tip = at + q * along * (high * m); stroke = first || marks.Count == 0 ? 0f : stroke + Vector2.Distance(marks[marks.Count - 1].tip, tip);
        marks.Add(new Mark { root = at + q * along * (Mathf.Lerp(low, high, 0.6f) * m), tip = tip, at = when < 0f ? Time.time : when, turned = stroke, first = first });
    }

    void Build()
    {
        while (marks.Count > 0 && Time.time - marks[0].at >= Life) marks.RemoveAt(0);
        if (marks.Count < 2) { if (band != null) band.enabled = false; return; }
        if (band == null)
        {
            GameObject o = new GameObject("SwingSlash"); mesh = new Mesh { hideFlags = HideFlags.HideAndDontSave }; mesh.MarkDynamic(); o.AddComponent<MeshFilter>().sharedMesh = mesh; band = o.AddComponent<MeshRenderer>(); band.sharedMaterial = GrainMaterial;
        }
        band.sortingLayerID = sr.sortingLayerID; band.sortingOrder = order; band.enabled = true;
        verts.Clear(); colors.Clear(); tris.Clear(); int w = Across.Length;
        for (int i = 0; i < marks.Count; i++)
        {
            Mark m = marks[i]; float fresh = 1f - (Time.time - m.at) / Life; float thick = Mathf.Clamp01(m.turned / Full); thick *= thick; Vector3 root = Vector3.Lerp(m.tip, m.root, fresh * (0.06f + 0.94f * thick));   // 三日月：振り始めは細く、振り終わりへ太い。古い所から細くなって消える
            for (int j = 0; j < w; j++) { verts.Add(Vector3.Lerp(root, m.tip, Across[j])); Color c = tint; c.a = Glow[j] * fresh * (0.25f + 0.75f * thick) * Power; colors.Add(c); }
            if (i == 0 || m.first) continue;
            int b = i * w; for (int j = 0; j < w - 1; j++) { tris.Add(b + j - w); tris.Add(b + j); tris.Add(b + j + 1); tris.Add(b + j - w); tris.Add(b + j + 1); tris.Add(b + j + 1 - w); }
        }
        mesh.Clear(); mesh.SetVertices(verts); mesh.SetColors(colors); mesh.SetTriangles(tris, 0); mesh.RecalculateBounds();
    }
    static Material grain;
    public static Material GrainMaterial { get { if (grain == null) grain = new Material(Resources.Load<Shader>("Scenery/PixelGlow")); return grain; } }   // 三日月・弾の尾（ドットの粒の光）
    static Material Glowing() { if (light == null) light = new Material(Resources.Load<Shader>("Scenery/LampLight")); return light; }
    public static Material LightMaterial => Glowing();

    void Ghost(Vector3 at, float angle)
    {
        SpriteRenderer g = ghosts[next]; if (g == null) { g = ghosts[next] = new GameObject("SwingGhost").AddComponent<SpriteRenderer>(); g.sharedMaterial = Glowing(); }
        g.sprite = Shape(out Vector3 scale); g.flipX = sr.flipX; g.flipY = sr.flipY; g.sortingLayerID = sr.sortingLayerID; g.sortingOrder = order;
        g.transform.SetPositionAndRotation(at, Quaternion.Euler(0f, 0f, angle)); g.transform.localScale = scale; left[next] = 1f; g.color = SkillFx.A(tint, GhostAlpha * Power); g.gameObject.SetActive(true); next = (next + 1) % Ghosts;
    }
    void Fade()
    {
        for (int i = 0; i < Ghosts; i++)
        {
            if (left[i] <= 0f) continue; left[i] -= Time.deltaTime / GhostLife; if (ghosts[i] == null) continue;
            if (left[i] <= 0f) ghosts[i].gameObject.SetActive(false); else ghosts[i].color = SkillFx.A(tint, GhostAlpha * Power * left[i]);
        }
    }
    void OnDisable() { on = false; marks.Clear(); if (band != null) band.enabled = false; if (go != null) { go.emitting = false; go.Clear(); } if (back != null) { back.emitting = false; back.Clear(); } for (int i = 0; i < Ghosts; i++) { left[i] = 0f; if (ghosts[i] != null) ghosts[i].gameObject.SetActive(false); } }
    void OnDestroy() { if (go != null) Destroy(go.gameObject); if (back != null) Destroy(back.gameObject); if (band != null) Destroy(band.gameObject); if (mesh != null) Destroy(mesh); foreach (SpriteRenderer g in ghosts) if (g != null) Destroy(g.gameObject); }
}
