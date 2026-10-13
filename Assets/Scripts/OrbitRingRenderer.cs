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
// ・同じ軌道を回る武器が複数あっても、リングは1本だけ表示する（重なって濃くならないように）
//
// 実行中に Hierarchy のプレイヤー直下「OrbitRing_～」を選ぶと、見た目を調整できる。
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
public class OrbitRingRenderer : MonoBehaviour
{
    const int Segments = 72;

    [Header("=== 外側：ルーン文字の帯 ===")]
    [Tooltip("帯の太さ（ユニット）")]
    public float bandWidth = 0.4f;

    [Tooltip("帯の濃さ")]
    [Range(0f, 1f)] public float bandAlpha = 0.55f;

    [Tooltip("文字の横の伸び（1で正方形のドット。大きいほど横長）")]
    public float glyphStretch = 1f;

    [Tooltip("文字が流れる速さ（マイナスで逆回り）")]
    public float bandScrollSpeed = 0.35f;

    [Header("=== 内側：細い輪 ===")]
    [Tooltip("軌道に対する内側の輪の大きさ（1で軌道と同じ）")]
    public float innerScale = 0.86f;

    public float innerWidth = 0.06f;

    [Range(0f, 1f)] public float innerAlpha = 0.35f;

    [Tooltip("内側の輪が流れる速さ（外側と逆向きにすると魔法陣らしい）")]
    public float innerScrollSpeed = -0.8f;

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
    public float glyphSize = 0.25f;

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
    ParticleSystem glyphParticles;

    readonly Vector3[] bandPoints = new Vector3[Segments];
    readonly Vector3[] innerPoints = new Vector3[Segments];

    float holdBlend;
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
        baseColor = color;

        band = CreateLine("RuneBand", RuneGlyphs.RingBand, sortingOrder);
        inner = CreateLine("InnerRing", GetDashTexture(), sortingOrder);
        glyphParticles = CreateGlyphParticles();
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
        line.material = new Material(Shader.Find("Sprites/Default")) { mainTexture = texture };
        line.sortingLayerName = sortingLayerName;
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
        renderer.sortingLayerName = sortingLayerName;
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
        if (glyphParticles != null)
            Destroy(glyphParticles.GetComponent<ParticleSystemRenderer>().material);
    }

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
        inner.enabled = visible;
        if (!visible) return;

        // ★ 長押し中は強調する（なめらかに切り替える）
        float holdTarget = HoldInputManager.Instance.IsHolding ? 1f : 0f;
        holdBlend = Mathf.MoveTowards(holdBlend, holdTarget, holdBlendSpeed * Time.deltaTime);
        float boost = Mathf.Lerp(1f, holdBoost, holdBlend);

        float pulse = 1f + Mathf.Sin(Time.time * pulseFrequency * Mathf.PI * 2f) * pulseAmount;
        float brightness = pulse * Mathf.Lerp(1f, 1.5f, holdBlend);

        UpdateShape();

        // 外側：ルーン文字の帯。文字の縦横比が崩れないよう、太さから繰り返し数を決める
        Texture2D bandTex = RuneGlyphs.RingBand;
        float tileLength = bandWidth * bandTex.width / bandTex.height * glyphStretch;
        bandOffset = Mathf.Repeat(bandOffset + bandScrollSpeed * boost * Time.deltaTime, 1f);
        ApplyLine(band, bandWidth, bandAlpha * brightness, 1f / Mathf.Max(tileLength, 0.01f), bandOffset);

        // 内側：細い破線（外側と逆向き）
        innerOffset = Mathf.Repeat(innerOffset + innerScrollSpeed * boost * Time.deltaTime, 1f);
        ApplyLine(inner, innerWidth, innerAlpha * brightness, 4f, innerOffset);

        EmitGlyphs(boost);
    }

    void UpdateShape()
    {
        Vector3 center = player.position;
        for (int i = 0; i < Segments; i++)
        {
            Vector2 offset = weapon.GetOrbitShapeOffset(360f * i / Segments);
            bandPoints[i] = new Vector3(center.x + offset.x, center.y + offset.y, center.z);
            innerPoints[i] = new Vector3(center.x + offset.x * innerScale, center.y + offset.y * innerScale, center.z);
        }
        band.SetPositions(bandPoints);
        inner.SetPositions(innerPoints);
    }

    void ApplyLine(LineRenderer line, float width, float alpha, float tilesPerUnit, float offset)
    {
        line.widthMultiplier = width;
        Color c = new Color(baseColor.r, baseColor.g, baseColor.b, Mathf.Clamp01(alpha));
        line.startColor = c;
        line.endColor = c;
        line.sortingLayerName = sortingLayerName;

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

        Color c = new Color(baseColor.r, baseColor.g, baseColor.b, 1f);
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
