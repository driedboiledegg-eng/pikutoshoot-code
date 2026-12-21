using UnityEngine;
using System.Collections.Generic;

// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
// ★ 公転武器の軌道上に「魔法陣のリング」を描く
//
// ・WeaponBase.Start から自動で付く（enableOrbitRing）
// ・軌道の形（楕円・歳差）を武器から受け取って、そのままなぞる
// ・外側：ルーン文字の帯（RuneGlyphs.RingBand）がゆっくり流れる
//   内側：細い破線の輪が逆向きに流れる
// ・全体がゆっくり明滅し、リングからルーン文字がふわふわ浮かび上がって消える
// ・長押し中（軌道が広がっている間）は、明るく・速く・文字が多く湧く
// ・リングの外側を、ルーン文字の目印がゆっくり回り、1つずつまたたく（魔法陣が止まって見えないように）
// ・止まっている時も：帯の上を光の筋が2つ回る／帯が呼吸するように太さを変える／数秒ごとに波紋が外へ広がって消える
// ・長押しで軌道が変わる時：行き先に薄い輪が先に現れ、帯がそこへ向かって広がる（縮む）。
//   内側の輪は少し遅れて付いてくる。変わる速さに応じて、目印が速く回り、帯が光り、文字が湧く
// ・同じ軌道を回る武器が複数あっても、リングは1本だけ表示する（重なって濃くならないように）
//
// 実行中に Hierarchy のプレイヤー直下「OrbitRing_～」を選ぶと、見た目を調整できる。
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
public class OrbitRingRenderer : MonoBehaviour
{
    const int Segments = 72;

    [Header("=== 全体の色 ===")]
    [Tooltip("武器の属性の色を、どれだけ暗くするか（0で元の色、1で黒）")]
    [Range(0f, 1f)] public float darken = 0f;

    [Tooltip("武器の属性の色を、どれだけ明るくするか（0で元の色、1で白）。\n" +
             "濃い赤・青紫は茶色い地面に沈んで見にくかったので、白に寄せて明るくする")]
    [Range(0f, 1f)] public float lighten = 0.4f;

    [Tooltip("全体の濃さ（すべての部品の不透明さに掛ける）")]
    [Range(0f, 1f)] public float opacity = 0.85f;

    [Header("=== 外側：ルーン文字の帯 ===")]
    [Tooltip("帯の太さ（ユニット）")]
    public float bandWidth = 0.2f;

    [Tooltip("帯の濃さ")]
    [Range(0f, 1f)] public float bandAlpha = 0.8f;

    [Tooltip("文字の横の伸び（1で正方形のドット。大きいほど横長）")]
    public float glyphStretch = 1f;

    [Tooltip("文字が流れる速さ（マイナスで逆回り）")]
    public float bandScrollSpeed = 1.0f;

    [Header("=== 内側：細い輪 ===")]
    [Tooltip("軌道に対する内側の輪の大きさ（1で軌道と同じ）")]
    public float innerScale = 0.86f;

    public float innerWidth = 0.06f;

    [Tooltip("内側の細い点線の輪の濃さ。0で出さない。見にくいので、今は出さない")]
    [Range(0f, 1f)] public float innerAlpha = 0f;

    [Tooltip("内側の輪が流れる速さ（外側と逆向きにすると魔法陣らしい）")]
    public float innerScrollSpeed = -2.0f;

    [Tooltip("軌道が変わる時、内側の輪が遅れて付いてくる時間（秒）")]
    public float innerLagTime = 0.18f;

    [Header("=== 止まっている時の動き ===")]
    [Tooltip("帯の上を回る光の筋の速さ（周/秒。マイナスで逆回り）")]
    public float highlightSpeed = -0.12f;

    [Tooltip("光の筋の明るさ（帯の明るさに足す）")]
    [Range(0f, 1f)] public float highlightStrength = 0.6f;

    [Tooltip("光の筋の長さ（帯の1周に対する割合）")]
    [Range(0.01f, 0.25f)] public float highlightLength = 0.07f;

    [Tooltip("帯が呼吸するように太さを変える幅（0で変えない）")]
    [Range(0f, 0.5f)] public float breathAmount = 0.15f;

    [Tooltip("呼吸の速さ（回/秒）")]
    public float breathFrequency = 0.35f;

    [Tooltip("波紋が出る間隔（秒。0で出さない）。魔法陣の周りの点線が見にくいので、今は出さない")]
    public float rippleInterval = 0f;

    [Tooltip("波紋が広がって消えるまでの時間（秒）")]
    public float rippleDuration = 1.2f;

    [Tooltip("波紋がどこまで広がるか（軌道に対する大きさ）")]
    public float rippleScale = 1.3f;

    [Range(0f, 1f)] public float rippleAlpha = 0.4f;

    [Header("=== 回る目印 ===")]
    [Tooltip("帯の内側を回るルーン文字の数（0で出さない）")]
    public int markerCount = 6;

    [Tooltip("帯の内側の縁から、目印の中心までのすき間（ユニット）。魔法陣からはみ出さないように内側に置く")]
    public float markerInset = 0.04f;

    [Tooltip("軌道が変わる速さ1ユニット/秒あたり、目印が回る速さを何倍にするか（高速回転）")]
    public float markerChangeBoost = 10f;

    [Tooltip("軌道が変わる速さ1ユニット/秒あたり、目印がその場で回る速さ（度/秒）")]
    public float markerSelfSpin = 720f;

    [Tooltip("目印が回る速さ（度/秒。マイナスで逆回り）")]
    public float markerSpeed = 24f;

    [Tooltip("目印の大きさ（ユニット）")]
    public float markerSize = 0.22f;

    [Range(0f, 1f)] public float markerAlpha = 0.75f;

    [Header("=== 軌道が変わる時（長押しの始め・終わり）===")]
    [Tooltip("行き先に先に出る薄い輪（点線）の濃さ。0で出さない。魔法陣の周りの点線が見にくいので、今は出さない")]
    [Range(0f, 1f)] public float guideAlpha = 0f;

    [Tooltip("軌道が変わる速さ1ユニット/秒あたり、目印・帯の流れを何倍速くするか")]
    public float changeSpinBoost = 2.5f;

    [Tooltip("軌道が変わる速さ1ユニット/秒あたり、明るさをどれだけ足すか")]
    public float changeFlash = 0.35f;

    [Tooltip("溜まるほど明るくする強さ（満タンで 1＋この値 倍）")]
    public float chargeGlow = 0.6f;

    [Tooltip("溜めが満タンになった瞬間に湧く文字の数")]
    public float chargeFullGlyphs = 8f;

    [Tooltip("軌道が変わる時に湧く文字の多さ（0で増やさない）。\n" +
             "広がり切る・縮み切るまでに、ふだんより およそ（この値 × 3）個 多く湧く")]
    public float changeGlyphBurst = 6f;   // 2026-10-19：18 では多すぎた（1回に約56個 → 約19個）

    [Header("=== 明滅 ===")]
    [Tooltip("明るさが揺れる幅（0で明滅しない）")]
    [Range(0f, 1f)] public float pulseAmount = 0.25f;

    [Tooltip("明滅の速さ（回/秒）")]
    public float pulseFrequency = 0.6f;

    [Header("=== 浮かび上がる文字 ===")]
    [Tooltip("軌道1ユニットあたり、1秒に湧く文字の数")]
    public float glyphsPerUnitPerSecond = 0.35f;

    [Tooltip("文字が消えるまでの時間（秒）")]
    public Vector2 glyphLifetime = new Vector2(1.2f, 2.0f);

    [Tooltip("文字が上へ昇る速さ（ユニット/秒）")]
    public float glyphRiseSpeed = 0.45f;

    [Tooltip("文字の大きさ（ユニット）。0.25で1ドット＝素材と同じ大きさ")]
    public float glyphSize = 0.2f;

    [Tooltip("ふわふわ揺れる強さ")]
    public float glyphSway = 0.25f;

    [Header("=== 長押し中の強調 ===")]
    [Tooltip("長押し中、明るさ・流れる速さ・湧く文字の数を何倍にするか")]
    public float holdBoost = 2.5f;

    [Tooltip("長押しの強調に切り替わる速さ")]
    public float holdBlendSpeed = 4f;

    [Header("=== 描画順 ===")]
    public string sortingLayerName = "Shadow";
    public int sortingOrder = 10;

    static readonly List<OrbitRingRenderer> all = new List<OrbitRingRenderer>();
    static Texture2D dashTexture;

    WeaponBase weapon;
    Transform player;
    Color baseColor;

    LineRenderer band;
    LineRenderer inner;
    LineRenderer guide;
    LineRenderer ripple;
    ParticleSystem glyphParticles;
    SpriteRenderer[] markers;
    static Sprite[] glyphSprites;

    readonly Vector3[] bandPoints = new Vector3[Segments];
    readonly Vector3[] innerPoints = new Vector3[Segments];
    readonly Vector3[] guidePoints = new Vector3[Segments];
    readonly Vector3[] ripplePoints = new Vector3[Segments];
    readonly Vector2[] bandOffsets = new Vector2[Segments];
    readonly GradientColorKey[] highlightColors = new GradientColorKey[8];
    readonly GradientAlphaKey[] highlightAlphas = new GradientAlphaKey[8];
    Gradient bandGradient;
    float highlightPhase;
    float rippleTimer;

    float innerRadius = -1f;     // 内側の輪の、遅れて付いてくる半径
    float innerRadiusVelocity;
    float markerAngle;
    float markerSelfAngle;
    float guideBlend;

    float holdBlend;
    // 溜めの見せ方：溜まるほど明るく、満タン・解放の瞬間はぱっと光る
    float chargeFlash;          // 1→0
    bool wasChargeFull;
    float lastReleasePower;
    float bandOffset;
    float innerOffset;
    float emitCarry;

    public static OrbitRingRenderer Attach(WeaponBase weapon, Transform player, Color color)
    {
        GameObject obj = new GameObject("OrbitRing_" + weapon.name);
        obj.transform.SetParent(player, false);

        OrbitRingRenderer ring = obj.AddComponent<OrbitRingRenderer>();
        ring.Init(weapon, player, color);
        return ring;
    }

    void Init(WeaponBase w, Transform p, Color color)
    {
        weapon = w;
        player = p;
        baseColor = Color.Lerp(Color.Lerp(color, Color.white, lighten), Color.black, darken);
        // ★ 2026-12-20 色は武器の色ではなく白っぽい色にそろえる（開発者「2 章は背景と攻撃、武器が同化」。緑の武器が森・エルフの緑に沈んだ）。
        //   武器の色は少しだけ残す（docs/BOSS_READABILITY_PLAN.md 案 B）
        baseColor = Color.Lerp(baseColor, NeutralColor, NeutralMix); baseColor.a = 1f;

        band = CreateLine("RuneBand", RuneGlyphs.RingBand, sortingOrder);
        inner = CreateLine("InnerRing", GetDashTexture(), sortingOrder);
        guide = CreateLine("GuideRing", GetDashTexture(), sortingOrder - 1);
        ripple = CreateLine("Ripple", GetDashTexture(), sortingOrder - 1);
        rippleTimer = Random.Range(0f, rippleInterval);   // 武器ごとに波紋の間をずらす
        glyphParticles = CreateGlyphParticles();
        markers = CreateMarkers();
    }

    // ─── リングの外側を回るルーン文字の目印 ───
    SpriteRenderer[] CreateMarkers()
    {
        SpriteRenderer[] list = new SpriteRenderer[Mathf.Max(0, markerCount)];
        Sprite[] sprites = GlyphSprites();
        for (int i = 0; i < list.Length; i++)
        {
            GameObject obj = new GameObject("RuneMarker");
            obj.transform.SetParent(transform, false);
            SpriteRenderer sr = obj.AddComponent<SpriteRenderer>();
            sr.sprite = sprites[i % sprites.Length];
            RenderLayers.Set(sr, sortingLayerName);
            sr.sortingOrder = sortingOrder + 1;
            list[i] = sr;
        }
        return list;
    }

    // 8文字の並んだテクスチャから、1文字ずつの絵を切り出す
    static Sprite[] GlyphSprites()
    {
        if (glyphSprites != null) return glyphSprites;
        Texture2D atlas = RuneGlyphs.GlyphAtlas;
        int cell = atlas.height;
        glyphSprites = new Sprite[RuneGlyphs.GlyphCount];
        for (int i = 0; i < glyphSprites.Length; i++)
            glyphSprites[i] = Sprite.Create(atlas, new Rect(i * cell, 0, cell, cell), new Vector2(0.5f, 0.5f), cell,
                                            0, SpriteMeshType.FullRect);
        return glyphSprites;
    }

    LineRenderer CreateLine(string name, Texture2D texture, int order)
    {
        GameObject obj = new GameObject(name);
        obj.transform.SetParent(transform, false);

        LineRenderer line = obj.AddComponent<LineRenderer>();
        line.useWorldSpace = true;
        line.loop = true;
        line.positionCount = Segments;
        line.textureMode = LineTextureMode.Tile;
        line.numCornerVertices = 0;
        // ★ 帯の文字を流すため、絵のずらし（mainTextureOffset）が効く描き方にする（Sprites/Default は無視する）
        Shader shader = Shader.Find("Custom/RuneLine");
        if (shader == null) shader = Shader.Find("Sprites/Default");
        line.material = new Material(shader) { mainTexture = texture };
        RenderLayers.Set(line, sortingLayerName);
        line.sortingOrder = order;
        return line;
    }

    // ─── 浮かび上がるルーン文字のパーティクル ───
    // 文字は1枚のテクスチャ（8文字横並び）から、粒ごとにランダムで1文字を選ぶ
    ParticleSystem CreateGlyphParticles()
    {
        GameObject obj = new GameObject("RuneParticles");
        obj.transform.SetParent(transform, false);

        ParticleSystem ps = obj.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

        var main = ps.main;
        main.loop = true;
        main.playOnAwake = false;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.startSpeed = 0f;
        main.maxParticles = 300;

        var emission = ps.emission;
        emission.enabled = false;   // 自分でEmitする（リング上の位置に出すため）

        var shape = ps.shape;
        shape.enabled = false;

        // 上へ昇る
        var velocity = ps.velocityOverLifetime;
        velocity.enabled = true;
        velocity.space = ParticleSystemSimulationSpace.World;
        velocity.x = 0f;
        velocity.y = glyphRiseSpeed;
        velocity.z = 0f;

        // ふわふわ揺れる
        var noise = ps.noise;
        noise.enabled = true;
        noise.strength = glyphSway;
        noise.frequency = 0.6f;
        noise.scrollSpeed = 0.3f;

        // ふわっと現れて、すうっと消える
        var color = ps.colorOverLifetime;
        color.enabled = true;
        Gradient gradient = new Gradient();
        gradient.SetKeys(
            new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
            new[]
            {
                new GradientAlphaKey(0f, 0f),
                new GradientAlphaKey(1f, 0.2f),
                new GradientAlphaKey(0.8f, 0.6f),
                new GradientAlphaKey(0f, 1f)
            });
        color.color = gradient;

        // 少し膨らんでから縮む
        var size = ps.sizeOverLifetime;
        size.enabled = true;
        size.size = new ParticleSystem.MinMaxCurve(1f,
            new AnimationCurve(new Keyframe(0f, 0.6f), new Keyframe(0.3f, 1f), new Keyframe(1f, 0.7f)));

        // ★ 8文字のうち1文字を粒ごとにランダムで選び、途中で文字は変えない
        var sheet = ps.textureSheetAnimation;
        sheet.enabled = true;
        sheet.numTilesX = RuneGlyphs.GlyphCount;
        sheet.numTilesY = 1;
        sheet.animation = ParticleSystemAnimationType.WholeSheet;
        sheet.frameOverTime = new ParticleSystem.MinMaxCurve(0f, 0.999f);
        sheet.cycleCount = 1;

        ParticleSystemRenderer renderer = obj.GetComponent<ParticleSystemRenderer>();
        renderer.material = new Material(Shader.Find("Sprites/Default")) { mainTexture = RuneGlyphs.GlyphAtlas };
        RenderLayers.Set(renderer, sortingLayerName);
        renderer.sortingOrder = sortingOrder + 2;

        ps.Play();
        return ps;
    }

    void OnEnable() => all.Add(this);
    void OnDisable() => all.Remove(this);

    void OnDestroy()
    {
        if (band != null) Destroy(band.material);
        if (inner != null) Destroy(inner.material);
        if (guide != null) Destroy(guide.material);
        if (ripple != null) Destroy(ripple.material);
        if (glyphParticles != null)
            Destroy(glyphParticles.GetComponent<ParticleSystemRenderer>().material);
    }

    // ★ 2026-12-20 ふだんはおとなしく（細く薄い輪と目印だけ）、長押し・溜め・軌道が変わる間だけ今の派手さ（案 B）
    static readonly Color NeutralColor = new Color(0.9f, 0.94f, 1f, 1f);
    const float NeutralMix = 0.75f;
    const float CalmBandAlpha = 0.35f, CalmBandWidth = 0.6f, CalmMarkerAlpha = 0.5f;

    void LateUpdate()
    {
        // 武器が外された・破棄されたらリングも消す
        if (weapon == null || player == null)
        {
            Destroy(gameObject);
            return;
        }

        bool visible = weapon.gameObject.activeInHierarchy && !IsDuplicate();
        band.enabled = visible;
        inner.enabled = visible && innerAlpha > 0f;
        guide.enabled = visible && guideAlpha > 0f;
        ripple.enabled = visible;
        foreach (SpriteRenderer m in markers) m.enabled = visible;
        if (!visible) return;

        // ★ 長押し中は強調する（なめらかに切り替える）
        float holdTarget = weapon.IsHoldInput ? 1f : 0f;
        holdBlend = Mathf.MoveTowards(holdBlend, holdTarget, holdBlendSpeed * Time.deltaTime);
        float boost = Mathf.Lerp(1f, holdBoost, holdBlend);

        // ★ 軌道が変わっている間（長押しの始め・終わり）は、その速さに応じて回る・光る・文字が湧く
        float change = Mathf.Abs(weapon.RadiusChangeRate);
        float spin = boost * (1f + change * changeSpinBoost);

        // ★ 溜め（長押し）：溜まるほど明るく、満タンになると速くまたたく。満タン・解放の瞬間は、ぱっと光って文字が湧く
        float charge = weapon.Charge01;
        bool full = charge >= 1f;
        if (full && !wasChargeFull) { chargeFlash = 1f; emitCarry += chargeFullGlyphs; }
        wasChargeFull = full;
        if (weapon.ReleasePower > 0f && lastReleasePower <= 0f) { chargeFlash = Mathf.Max(chargeFlash, weapon.ReleasePower); }
        lastReleasePower = weapon.ReleasePower;
        chargeFlash = Mathf.MoveTowards(chargeFlash, 0f, Time.deltaTime * 3f);

        // おとなしさ（1＝ふだん）。長押し・溜め・軌道が変わる・光った瞬間は 0 へ
        float calm = Mathf.Clamp01(1f - Mathf.Max(holdBlend, charge, Mathf.Min(1f, change * 2f), chargeFlash));
        float pulseSpeed = pulseFrequency * (full ? 4f : 1f);
        float pulse = 1f + Mathf.Sin(Time.time * pulseSpeed * Mathf.PI * 2f) * pulseAmount * (1f - 0.8f * calm);
        float brightness = pulse * Mathf.Lerp(1f, 1.5f, holdBlend) * (1f + chargeGlow * charge)
                         + change * changeFlash + chargeFlash * 1.2f;

        UpdateShape();

        // 外側：ルーン文字の帯。文字の縦横比が崩れないよう、太さから繰り返し数を決める
        Texture2D bandTex = RuneGlyphs.RingBand;
        float tileLength = bandWidth * bandTex.width / bandTex.height * glyphStretch;
        // 1周にちょうど整数回の文字が並ぶようにする（輪の継ぎ目で文字が切れないように）
        float circumference = BandCircumference();
        float tilesAround = Mathf.Max(1f, Mathf.Round(circumference / Mathf.Max(tileLength, 0.01f)));
        bandOffset = Mathf.Repeat(bandOffset + bandScrollSpeed * spin * Time.deltaTime, 1f);
        float breath = 1f + Mathf.Sin(Time.time * breathFrequency * Mathf.PI * 2f) * breathAmount * (1f - calm);
        ApplyLine(band, bandWidth * breath * Mathf.Lerp(1f, CalmBandWidth, calm), bandAlpha * brightness * Mathf.Lerp(1f, CalmBandAlpha, calm), tilesAround / Mathf.Max(circumference, 0.01f), bandOffset);
        ApplyHighlight(bandAlpha * brightness * opacity * (1f - calm), spin);

        // 内側：細い破線（外側と逆向き）
        innerOffset = Mathf.Repeat(innerOffset + innerScrollSpeed * spin * Time.deltaTime, 1f);
        ApplyLine(inner, innerWidth, innerAlpha * brightness, 4f, innerOffset);

        // 行き先の薄い輪：軌道が行き先へ着くまで見せ、着いたら消える
        float remaining = Mathf.Abs(weapon.TargetRadius - weapon.CurrentRadius);
        guideBlend = Mathf.MoveTowards(guideBlend, remaining > 0.05f ? 1f : 0f, 6f * Time.deltaTime);
        ApplyLine(guide, innerWidth, guideAlpha * guideBlend * pulse, 3f, -innerOffset);

        ripple.enabled = calm < 0.99f;
        if (ripple.enabled) UpdateRipple();
        UpdateMarkers(spin, brightness * Mathf.Lerp(1f, CalmMarkerAlpha, calm), change);
        EmitGlyphs((boost + change * changeGlyphBurst / Mathf.Max(glyphsPerUnitPerSecond * 10f, 0.01f)) * (1f - calm));   // ふだんは文字が湧かない
    }

    void UpdateShape()
    {
        Vector3 center = player.position;
        float radius = Mathf.Max(weapon.CurrentRadius, 0.01f);

        // 内側の輪は、帯から少し遅れて付いてくる（広がる時・縮む時に、輪が重なって開いていくように見える）
        if (innerRadius < 0f) innerRadius = radius;
        if (Time.deltaTime > 0f)   // 時間が止まっている間は動かさない（SmoothDamp が NaN になる）
            innerRadius = Mathf.SmoothDamp(innerRadius, radius, ref innerRadiusVelocity, innerLagTime);
        float innerFactor = innerScale * innerRadius / radius;
        float guideFactor = Mathf.Max(weapon.TargetRadius, 0.01f) / radius;

        for (int i = 0; i < Segments; i++)
        {
            Vector2 offset = weapon.GetOrbitShapeOffset(360f * i / Segments);
            bandPoints[i] = new Vector3(center.x + offset.x, center.y + offset.y, center.z);
            innerPoints[i] = new Vector3(center.x + offset.x * innerFactor, center.y + offset.y * innerFactor, center.z);
            guidePoints[i] = new Vector3(center.x + offset.x * guideFactor, center.y + offset.y * guideFactor, center.z);
            bandOffsets[i] = offset;
        }
        band.SetPositions(bandPoints);
        inner.SetPositions(innerPoints);
        guide.SetPositions(guidePoints);
    }

    // 目印：帯の内側を、等しい間隔で回る（魔法陣からはみ出さない）。軌道が変わる時は高速で回り、その場でも回る
    void UpdateMarkers(float spin, float brightness, float change)
    {
        if (markers.Length == 0) return;
        markerAngle = Mathf.Repeat(markerAngle + markerSpeed * spin * (1f + change * markerChangeBoost) * Time.deltaTime, 360f);
        markerSelfAngle = change > 0.05f
            ? Mathf.Repeat(markerSelfAngle + markerSelfSpin * change * Time.deltaTime, 360f)
            : Mathf.MoveTowardsAngle(markerSelfAngle, 0f, 360f * Time.deltaTime);   // 止まったら元の向きへ戻る
        Vector3 center = player.position;
        for (int i = 0; i < markers.Length; i++)
        {
            // 1つずつ、ずれた間でまたたく
            float twinkle = 0.55f + 0.45f * Mathf.Sin(Time.time * 2.3f + i * 1.7f);
            Color c = new Color(baseColor.r, baseColor.g, baseColor.b, Mathf.Clamp01(markerAlpha * brightness * twinkle * opacity));
            float size = markerSize * (0.9f + 0.2f * twinkle);
            float angle = markerAngle + 360f * i / markers.Length;
            Vector2 onOrbit = weapon.GetOrbitShapeOffset(angle);
            // 帯の内側の縁より、さらに内側（文字の半分＋すき間）に置く
            float distance = onOrbit.magnitude;
            float inward = bandWidth * 0.5f + size * 0.5f + markerInset;
            Vector2 offset = distance > 0.001f ? onOrbit * Mathf.Max(0f, distance - inward) / distance : Vector2.zero;
            Transform t = markers[i].transform;
            t.position = new Vector3(center.x + offset.x, center.y + offset.y, center.z);
            // 文字の下側を魔法陣の中心へ向ける（軌道が変わる時は、その場でも回る）
            t.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(onOrbit.y, onOrbit.x) * Mathf.Rad2Deg - 90f + markerSelfAngle);
            t.localScale = Vector3.one * (size / Mathf.Max(transform.lossyScale.x, 0.01f));   // 親の大きさを打ち消す
            markers[i].color = c;
        }
    }

    // 帯の1周の長さ（ユニット）
    float BandCircumference()
    {
        float length = 0f;
        for (int i = 0; i < Segments; i++)
            length += Vector3.Distance(bandPoints[i], bandPoints[(i + 1) % Segments]);
        return length;
    }

    // 帯の上を回る光の筋（2本、反対側に）。帯の色の濃淡で表す
    void ApplyHighlight(float alpha, float spin)
    {
        highlightPhase = Mathf.Repeat(highlightPhase + highlightSpeed * spin * Time.deltaTime, 1f);
        float baseA = Mathf.Clamp01(alpha);
        float[] peaks = { highlightPhase, Mathf.Repeat(highlightPhase + 0.5f, 1f) };

        // 0・1と、2本の筋の前後・中心の8か所で明るさを決める（グラデーションの点は8つまで）
        float[] times =
        {
            0f, 1f,
            Mathf.Clamp01(peaks[0] - highlightLength), peaks[0], Mathf.Clamp01(peaks[0] + highlightLength),
            Mathf.Clamp01(peaks[1] - highlightLength), peaks[1], Mathf.Clamp01(peaks[1] + highlightLength),
        };
        System.Array.Sort(times);
        for (int i = 0; i < times.Length; i++)
        {
            float glow = 0f;
            foreach (float p in peaks)
            {
                float d = Mathf.Abs(times[i] - p);
                d = Mathf.Min(d, 1f - d);   // 輪なので、端をまたいでも近さを測る
                glow = Mathf.Max(glow, 1f - d / highlightLength);
            }
            glow = Mathf.Clamp01(glow) * highlightStrength;
            highlightColors[i] = new GradientColorKey(Color.Lerp(baseColor, Color.white, glow * 0.3f), times[i]);
            highlightAlphas[i] = new GradientAlphaKey(Mathf.Clamp01(baseA + glow * opacity), times[i]);
        }
        if (bandGradient == null) bandGradient = new Gradient();
        bandGradient.SetKeys(highlightColors, highlightAlphas);
        band.colorGradient = bandGradient;
    }

    // 数秒ごとに、帯から外へ広がって消える波紋
    void UpdateRipple()
    {
        if (rippleInterval <= 0f)
        {
            ripple.enabled = false;
            return;
        }
        rippleTimer += Time.deltaTime;
        if (rippleTimer >= rippleInterval) rippleTimer -= rippleInterval;

        float k = Mathf.Clamp01(rippleTimer / Mathf.Max(rippleDuration, 0.01f));
        bool active = rippleTimer < rippleDuration;
        ripple.enabled = active;
        if (!active) return;

        float ease = 1f - (1f - k) * (1f - k);   // 最初に速く広がり、ゆっくり止まる
        float factor = Mathf.Lerp(1f, rippleScale, ease);
        Vector3 center = player.position;
        for (int i = 0; i < Segments; i++)
            ripplePoints[i] = new Vector3(center.x + bandOffsets[i].x * factor, center.y + bandOffsets[i].y * factor, center.z);
        ripple.SetPositions(ripplePoints);
        ApplyLine(ripple, innerWidth * Mathf.Lerp(1.5f, 0.5f, k), rippleAlpha * (1f - k), 3f, innerOffset);
    }

    void ApplyLine(LineRenderer line, float width, float alpha, float tilesPerUnit, float offset)
    {
        line.widthMultiplier = width;
        Color c = new Color(baseColor.r, baseColor.g, baseColor.b, Mathf.Clamp01(alpha * opacity));
        line.startColor = c;
        line.endColor = c;

        Material mat = line.material;
        mat.mainTextureScale = new Vector2(tilesPerUnit, 1f);
        mat.mainTextureOffset = new Vector2(offset, 0f);
    }

    // リング上のランダムな位置から文字を湧かせる。軌道が長いほど多く湧く
    void EmitGlyphs(float boost)
    {
        if (glyphParticles == null || glyphsPerUnitPerSecond <= 0f) return;

        float circumference = 0f;
        for (int i = 0; i < Segments; i++)
            circumference += Vector3.Distance(bandPoints[i], bandPoints[(i + 1) % Segments]);

        emitCarry += circumference * glyphsPerUnitPerSecond * boost * Time.deltaTime;
        int count = Mathf.FloorToInt(emitCarry);
        if (count <= 0) return;
        emitCarry -= count;

        // 値をInspectorで変えた時にも反映する
        var velocity = glyphParticles.velocityOverLifetime;
        velocity.y = glyphRiseSpeed;
        var noise = glyphParticles.noise;
        noise.strength = glyphSway;

        Color c = new Color(baseColor.r, baseColor.g, baseColor.b, opacity);
        for (int i = 0; i < count; i++)
        {
            Vector2 offset = weapon.GetOrbitShapeOffset(Random.value * 360f);
            ParticleSystem.EmitParams p = new ParticleSystem.EmitParams
            {
                position = new Vector3(player.position.x + offset.x, player.position.y + offset.y, player.position.z),
                startColor = c,
                startSize = glyphSize,
                startLifetime = Random.Range(glyphLifetime.x, glyphLifetime.y),
                applyShapeToPosition = false
            };
            glyphParticles.Emit(p, 1);
        }
    }

    // 自分より前に登録された、同じプレイヤー・ほぼ同じ軌道のリングがあれば重複とみなす
    bool IsDuplicate()
    {
        foreach (OrbitRingRenderer other in all)
        {
            if (other == this) return false;
            if (other.weapon == null || other.player != player) continue;
            if (!other.weapon.gameObject.activeInHierarchy) continue;

            if (SameShape(other.weapon)) return true;
        }
        return false;
    }

    bool SameShape(WeaponBase other)
    {
        // 3方向の位置を比べれば、半径・楕円・歳差の違いはほぼ見分けられる
        foreach (float angle in new[] { 0f, 60f, 120f })
        {
            if ((weapon.GetOrbitShapeOffset(angle) - other.GetOrbitShapeOffset(angle)).sqrMagnitude > 0.0025f)
                return false;
        }
        return true;
    }

    // 内側の輪用の破線（白）
    static Texture2D GetDashTexture()
    {
        if (dashTexture != null) return dashTexture;

        const int w = 8, h = 2;
        dashTexture = new Texture2D(w, h, TextureFormat.RGBA32, false)
        {
            filterMode = FilterMode.Point,
            wrapMode = TextureWrapMode.Repeat,
            name = "OrbitDashTexture"
        };
        Color[] pixels = new Color[w * h];
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
                pixels[y * w + x] = new Color(1f, 1f, 1f, x < 5 ? 1f : 0f);
        dashTexture.SetPixels(pixels);
        dashTexture.Apply();
        return dashTexture;
    }
}
