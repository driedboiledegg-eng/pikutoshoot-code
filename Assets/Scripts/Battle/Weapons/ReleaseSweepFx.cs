using UnityEngine;

// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
// ★ 近接の薙ぎ払い（長押しを離した時の一撃）の見た目（2026-11-18）
//
//   以前は、当たった敵の所に斬撃が出るだけで、「今、薙ぎ払っている」ことが分かりにくかった。
//   薙ぎ払いの間（WeaponBase.ReleasePower > 0）、武器が通った所に次の物を出す：
//     ・半透明の帯：当たる幅（SweepHitRadius×2）と同じ太さ。通った所＝当たる所が、そのまま見える
//     ・細い刃の線：帯の真ん中の白い線（満タンは金色）
//     ・武器の残像（少しだけ）と、始まりの輪
//   ★ 2026-11-18（同じ日の直し）：うるさかったので控えめにした。帯は属性の色をやめて、青みのある白の半透明
//     （満タンは薄い金）。風の筋・武器の先の光・結晶からの金の輪はやめ、残像は間隔を空けて薄くした。
//     代わりに、敵に当たった所に演出を出す（Hit：白い閃き・広がる輪・外へ飛ぶ火花。WeaponBase.ReleaseSweep が呼ぶ）。
//   強さ（溜めた量）で、帯の濃さ・長さが変わる。当たり・ダメージは何も変えない（見た目だけ）。
//   WeaponBase がプレイヤーの戦闘の武器に付ける（WeaponChargeFx と同じ所）。
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
public class ReleaseSweepFx : MonoBehaviour
{
    public WeaponBase weapon;

    const float GhostGap = 0.07f;      // 残像の間隔（秒）
    static readonly Color BandTint = new Color(0.82f, 0.92f, 1f, 1f);   // 帯の色（青みのある白）
    static readonly Color FullBandTint = new Color(1f, 0.93f, 0.7f, 1f);   // 満タンの帯（薄い金）
    static readonly Color FullTint = new Color(1f, 0.9f, 0.45f, 1f);   // 満タンの金色（WeaponChargeFx と同じ）

    SpriteRenderer weaponSr;
    Transform holder;                  // 帯の入れ物（武器の子にしない：武器の回転・大きさに引っ張られないように）
    TrailRenderer band, edge;
    Material bandMat, edgeMat;
    bool sweeping;
    float power, radius;
    float ghostTimer;
    Color tint, edgeColor;

    void Start()
    {
        weaponSr = GetComponent<SpriteRenderer>();
    }

    void LateUpdate()
    {
        if (weapon == null) return;
        float p = weapon.ReleasePower;
        bool active = p > 0f && weapon.IsMeleeOrbit && weapon.HasPlayerHold && !weapon.IsBlockOnly;
        if (active && !sweeping) Begin(p);
        if (!sweeping) return;

        Vector3 pos = transform.position;
        holder.position = pos;
        if (!active) { End(); return; }

        // 残像（薄く・間隔を空けて）
        ghostTimer -= Time.deltaTime;
        if (ghostTimer <= 0f && weaponSr != null)
        {
            ghostTimer = GhostGap;
            SkillFx.Afterimage(weaponSr, Mathf.Lerp(0.15f, 0.28f, power), 0.16f, tint);
        }
    }

    void Begin(float p)
    {
        Build();
        sweeping = true;
        power = Mathf.Clamp01(p);
        radius = Mathf.Max(0.2f, weapon.SweepHitRadius);
        bool full = power >= 1f;
        tint = full ? FullBandTint : BandTint;
        edgeColor = full ? FullTint : Color.white;

        Vector3 pos = transform.position;
        holder.position = pos;
        ghostTimer = 0f;

        // 太い帯：当たる幅と同じ太さ。後ろへ行くほど細く・薄く
        float w = radius * 2f;
        band.time = Mathf.Lerp(0.24f, 0.36f, power);
        band.widthCurve = new AnimationCurve(new Keyframe(0f, w), new Keyframe(0.6f, w * 0.8f), new Keyframe(1f, w * 0.2f));
        band.colorGradient = Grad(tint, tint, Mathf.Lerp(0.14f, 0.26f, power));
        // 細い刃の線
        float ew = Mathf.Lerp(0.07f, 0.12f, power);
        edge.time = Mathf.Lerp(0.16f, 0.24f, power);
        edge.widthCurve = new AnimationCurve(new Keyframe(0f, ew), new Keyframe(1f, 0f));
        edge.colorGradient = Grad(Color.white, edgeColor, 0.6f);

        band.Clear(); edge.Clear();
        band.emitting = edge.emitting = true;

        // 始まりの輪（薄く）
        SkillFx.Burst(pos, radius * 0.5f, radius * 2f * Mathf.Lerp(1.2f, 1.7f, power), SkillFx.A(edgeColor, 0.4f), 0.2f);
    }

    // ━━━ 薙ぎ払いが敵に当たった所の演出（WeaponBase.ReleaseSweep が、当たった敵ごとに呼ぶ）━━━
    //   白い閃き → 広がる輪 → 押し出す向きへ飛ぶ火花。満タン・会心は大きく、金色
    public static void Hit(Vector3 enemyPos, Vector2 away, float power, bool critical, Color element)
    {
        power = Mathf.Clamp01(power);
        bool strong = critical || power >= 1f;
        Color main = strong ? FullTint : Color.white;
        Vector3 pos = enemyPos + new Vector3(0f, 0.15f, 0f);
        float size = Mathf.Lerp(0.9f, 1.4f, power) * (strong ? 1.25f : 1f);

        SkillFx.Burst(pos, size * 0.9f, size * 0.25f, SkillFx.A(Color.white, 0.9f), 0.09f, SkillFx.Glow);          // 閃き（縮んで消える）
        SkillFx.Burst(pos, size * 0.4f, size * 1.9f, SkillFx.A(main, 0.8f), 0.2f);                                // 広がる輪
        SkillFx.Burst(pos, size * 0.3f, size * 1.3f, SkillFx.A(Color.Lerp(element, Color.white, 0.4f), 0.5f), 0.26f);   // 属性の色の輪（少し遅れて消える）

        // 火花：押し出す向きを中心に扇の形で飛ぶ
        Vector2 dir = away.sqrMagnitude > 0.0001f ? away.normalized : Vector2.up;
        float baseAngle = Mathf.Atan2(dir.y, dir.x);
        int n = strong ? 7 : 5;
        for (int i = 0; i < n; i++)
        {
            float a = baseAngle + Mathf.Deg2Rad * Mathf.Lerp(-55f, 55f, n == 1 ? 0.5f : i / (n - 1f)) + Random.Range(-0.12f, 0.12f);
            Vector3 d = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f);
            float near = size * 0.25f, far = size * Random.Range(0.8f, 1.3f);
            SkillFx.Beam(pos + d * near, pos + d * far, SkillFx.A(i % 2 == 0 ? main : Color.white, 0.85f), Random.Range(0.12f, 0.2f), strong ? 0.07f : 0.05f);
        }
    }

    void End()
    {
        sweeping = false;
        if (band != null) band.emitting = false;   // 出ている帯は、そのまま薄くなって消える
        if (edge != null) edge.emitting = false;
    }

    void Build()
    {
        if (holder != null) return;
        holder = new GameObject("ReleaseSweepFx").transform;
        band = NewTrail("Band", 3, out bandMat);
        edge = NewTrail("Edge", 7, out edgeMat);
    }

    TrailRenderer NewTrail(string name, int order, out Material mat)
    {
        GameObject obj = new GameObject(name);
        obj.transform.SetParent(holder, false);
        TrailRenderer t = obj.AddComponent<TrailRenderer>();
        t.minVertexDistance = 0.04f;
        t.numCapVertices = 6;
        t.numCornerVertices = 2;
        t.alignment = LineAlignment.TransformZ;
        t.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        t.receiveShadows = false;
        Shader shader = Shader.Find("Sprites/Default");
        mat = shader != null ? new Material(shader) : null;
        if (mat != null) t.material = mat;
        RenderLayers.Set(t, "Effect");
        t.sortingOrder = order;
        t.emitting = false;
        return t;
    }

    static Gradient Grad(Color head, Color tail, float alpha)
    {
        Gradient g = new Gradient();
        g.SetKeys(
            new[] { new GradientColorKey(head, 0f), new GradientColorKey(tail, 1f) },
            new[] { new GradientAlphaKey(alpha, 0f), new GradientAlphaKey(alpha * 0.6f, 0.5f), new GradientAlphaKey(0f, 1f) });
        return g;
    }

    void OnDisable()
    {
        if (sweeping) End();
    }

    void OnDestroy()
    {
        if (holder != null) Destroy(holder.gameObject);
        if (bandMat != null) Destroy(bandMat);
        if (edgeMat != null) Destroy(edgeMat);
    }
}
