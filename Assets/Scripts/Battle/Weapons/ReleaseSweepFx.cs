using UnityEngine;

// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
// ★ 近接の薙ぎ払い（長押しを離した時の一撃）の見た目（2026-11-18）
//
//   以前は、当たった敵の所に斬撃が出るだけで、「今、薙ぎ払っている」ことが分かりにくかった。
//   薙ぎ払いの間（WeaponBase.ReleasePower > 0）、武器が通った所に次の物を出す：
//     ・太い帯：当たる幅（SweepHitRadius×2）と同じ太さ。属性の色。通った所＝当たる所が、そのまま見える
//     ・細い刃の線：帯の真ん中の白い線（満タンは金色）
//     ・武器の残像と、風の筋
//     ・武器の先の光（薙ぎ払いの間だけ）
//     ・始まりの輪（満タンは、結晶から広がる金の輪も）と、敵に当たるたびの白い輪
//   強さ（溜めた量）で、帯の濃さ・長さ・輪の大きさが変わる。当たり・ダメージは何も変えない（見た目だけ）。
//   WeaponBase がプレイヤーの戦闘の武器に付ける（WeaponChargeFx と同じ所）。
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
public class ReleaseSweepFx : MonoBehaviour
{
    public WeaponBase weapon;

    const float GhostGap = 0.035f;     // 残像の間隔（秒）
    const float StreakGap = 0.03f;     // 風の筋の間隔（秒）
    static readonly Color FullTint = new Color(1f, 0.9f, 0.45f, 1f);   // 満タンの金色（WeaponChargeFx と同じ）

    SpriteRenderer weaponSr, head;
    Transform holder;                  // 帯の入れ物（武器の子にしない：武器の回転・大きさに引っ張られないように）
    TrailRenderer band, edge;
    Material bandMat, edgeMat;
    bool sweeping;
    float power, radius;
    float ghostTimer, streakTimer;
    Vector3 lastPos;
    int lastHits;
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

        float dt = Time.deltaTime;
        float pulse = 0.5f + 0.5f * Mathf.Sin(Time.time * 40f);

        // 武器の先の光
        SkillFx.SetDiameter(head, radius * 2f * (1.15f + 0.2f * pulse));
        head.color = SkillFx.A(edgeColor, Mathf.Lerp(0.35f, 0.6f, power));

        // 残像
        ghostTimer -= dt;
        if (ghostTimer <= 0f && weaponSr != null)
        {
            ghostTimer = GhostGap;
            SkillFx.Afterimage(weaponSr, Mathf.Lerp(0.35f, 0.6f, power), 0.2f, Color.Lerp(tint, Color.white, 0.5f));
        }

        // 風の筋：進む向きに沿って、帯の幅の中に散らす
        streakTimer -= dt;
        Vector3 move = pos - lastPos;
        if (streakTimer <= 0f && move.sqrMagnitude > 0.0004f)
        {
            streakTimer = StreakGap;
            Vector3 dir = move.normalized;
            Vector3 side = new Vector3(-dir.y, dir.x, 0f) * Random.Range(-radius, radius);
            float len = Mathf.Lerp(0.5f, 1.1f, power);
            SkillFx.Beam(pos + side - dir * len, pos + side, SkillFx.A(Color.white, Mathf.Lerp(0.35f, 0.6f, power)), 0.14f, 0.05f);
        }
        lastPos = pos;

        // 敵に当たるたびの白い輪
        int hits = weapon.ReleaseHitCount;
        if (hits > lastHits)
            SkillFx.Burst(pos, radius * 0.6f, radius * 2.6f, SkillFx.A(Color.white, 0.85f), 0.16f);
        lastHits = hits;
    }

    void Begin(float p)
    {
        Build();
        sweeping = true;
        power = Mathf.Clamp01(p);
        radius = Mathf.Max(0.2f, weapon.SweepHitRadius);
        bool full = power >= 1f;
        tint = weapon.ElementBaseColor;
        edgeColor = full ? FullTint : Color.white;

        Vector3 pos = transform.position;
        holder.position = pos;
        lastPos = pos;
        lastHits = weapon.ReleaseHitCount;
        ghostTimer = streakTimer = 0f;

        // 太い帯：当たる幅と同じ太さ。後ろへ行くほど細く・薄く
        float w = radius * 2f;
        band.time = Mathf.Lerp(0.24f, 0.36f, power);
        band.widthCurve = new AnimationCurve(new Keyframe(0f, w), new Keyframe(0.6f, w * 0.8f), new Keyframe(1f, w * 0.2f));
        band.colorGradient = Grad(Color.Lerp(tint, Color.white, 0.4f), tint, Mathf.Lerp(0.3f, 0.55f, power));
        // 細い刃の線
        float ew = Mathf.Lerp(0.12f, 0.2f, power);
        edge.time = Mathf.Lerp(0.16f, 0.24f, power);
        edge.widthCurve = new AnimationCurve(new Keyframe(0f, ew), new Keyframe(1f, 0f));
        edge.colorGradient = Grad(Color.white, edgeColor, 0.95f);

        band.Clear(); edge.Clear();
        band.emitting = edge.emitting = true;
        head.gameObject.SetActive(true);

        // 始まりの輪。満タンは、結晶から届く所まで広がる金の輪も
        SkillFx.Burst(pos, radius * 0.5f, radius * 2f * Mathf.Lerp(1.4f, 2.2f, power), SkillFx.A(edgeColor, 0.85f), 0.22f);
        if (full && weapon.OrbitCenter != null)
            SkillFx.Burst(weapon.OrbitCenter.position, weapon.ReleaseReach * 0.8f, weapon.ReleaseReach * 2.3f, SkillFx.A(FullTint, 0.7f), 0.3f);
    }

    void End()
    {
        sweeping = false;
        if (band != null) band.emitting = false;   // 出ている帯は、そのまま薄くなって消える
        if (edge != null) edge.emitting = false;
        if (head != null) head.gameObject.SetActive(false);
    }

    void Build()
    {
        if (holder != null) return;
        holder = new GameObject("ReleaseSweepFx").transform;
        band = NewTrail("Band", 3, out bandMat);
        edge = NewTrail("Edge", 7, out edgeMat);
        head = SkillFx.Make("Head", SkillFx.Glow, transform.position, 0.5f, new Color(1f, 1f, 1f, 0f), "Effect", 6, holder);
        head.transform.localPosition = Vector3.zero;
        head.gameObject.SetActive(false);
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
