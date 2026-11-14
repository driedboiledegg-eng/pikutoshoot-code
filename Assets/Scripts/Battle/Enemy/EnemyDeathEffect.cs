using UnityEngine;
using System.Collections.Generic;

// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
// ★ 倒された敵の「亡骸」の演出（依頼書 3-1・3-2）
//
// 敵本体はすぐ破棄されるので、体の絵・目・持っていた武器をこのオブジェクトへ移し、
// 演出が終わったら自分ごと消える。EnemyVisualController.PlayDeathEffect から作られる。
//
// ・Mist（雑魚向け）：体が下からドット単位で崩れ、黒い霧が立ちのぼって散る。
//                    小さな破片がいくつか飛び、赤い目は最後に一瞬残ってから消える
// ・Shatter：体全体が塊に割れて外へ飛び散り、地面で跳ねてから崩れて消える
// ・Collapse（重要な敵向け）：大きな塊に割れ、一瞬震えてから、下の段から順に
//                            真下へなだれ落ちて積み重なり、崩れて消える
// どれも、持っていた武器はまず地面に落ちる。そのあと
//   奪えた武器：浮かび上がって光り、プレイヤーへ吸い寄せられる（StolenLoot）
//   奪えなかった武器：少し震えてから、敵と同じようにばらばらに割れて消える（使えないと分かるように）
//
// 破片は、絵を横×縦のマス目で切り分けて作るので、どんな見た目・大きさの敵・武器にも使える。
// 敵の破片は体と同じ見た目（魔物化・輪郭）のまま飛ぶ。
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
public class EnemyDeathEffect : MonoBehaviour
{
    static readonly int DissolveId = Shader.PropertyToID("_Dissolve");
    static readonly int DissolveEdgeId = Shader.PropertyToID("_DissolveEdgeColor");

    // 落ちて跳ねる物（武器・破片）
    class Falling
    {
        public SpriteRenderer renderer;
        public Vector3 velocity;
        public float groundY;
        public float spin;
        public int bounces;
        public bool landed;
        public float landedTime;
        public float targetAngle;   // 武器：着地後に横たわる向き（破片は使わない）
        public bool isWeapon;
        public float delay;         // Collapse：この時間まではその場で震えて待つ
        public Vector3 restPosition;
        public float gravity = 7f;
        public StealResult steal;   // 武器：奪取の抽選結果（null＝奪えない武器）
        public bool resolved;       // 武器：着地後の「奪う／割れる」を済ませたか
        public bool fadeByAlpha;    // 破片：崩れて消える処理が使えない素材なので、透明にして消す
        // ★ 2026-10-25：会心で白く光った・凍って青くなった…など、色が変わったまま倒れた時、散りながら元の色に戻す
        public bool restoreColor;
        public Color startColor, endColor;
        public float startFlash, colorTime;
        // ★ 2026-11-13 ボスの部品：着地したら転がって（滑りながら回って）ゆっくり止まる。thud は着地で画面を揺らす（胴）
        public bool roll;
        public bool rolling;
        public bool thud;
    }

    static readonly int FlashPropId = Shader.PropertyToID("_Flash");
    const float ColorRestoreTime = 0.45f;

    // 破片の色を、元の色（白＝絵のまま）へ戻し始める
    static void BeginRestore(Falling f, Color end)
    {
        if (f.renderer == null) return;
        f.restoreColor = true;
        f.startColor = f.renderer.color;
        f.endColor = new Color(end.r, end.g, end.b, f.startColor.a);
        MaterialPropertyBlock b = new MaterialPropertyBlock();
        f.renderer.GetPropertyBlock(b);
        f.startFlash = b.GetFloat(FlashPropId);
    }

    static void UpdateRestore(Falling f, float dt)
    {
        if (!f.restoreColor || f.renderer == null) return;
        f.colorTime += dt;
        float k = Mathf.Clamp01(f.colorTime / ColorRestoreTime);
        Color c = Color.Lerp(f.startColor, f.endColor, k);
        c.a = f.renderer.color.a;   // 透け具合は消える処理が受け持つ
        f.renderer.color = c;
        if (f.startFlash > 0f)
        {
            MaterialPropertyBlock b = new MaterialPropertyBlock();
            f.renderer.GetPropertyBlock(b);
            b.SetFloat(FlashPropId, Mathf.Lerp(f.startFlash, 0f, k));
            f.renderer.SetPropertyBlock(b);
        }
        if (k >= 1f) f.restoreColor = false;
    }

    // 破片の飛ばし方
    enum DebrisMode
    {
        Burst,    // 体の中心から外へ飛び散る（Mist・Shatter）
        Avalanche // その場から下の段の順に、真下へなだれ落ちる（Collapse）
    }

    EnemyVisualSettings settings;
    EnemyDeathStyle style;
    SpriteRenderer body;
    readonly List<SpriteRenderer> eyes = new List<SpriteRenderer>();
    readonly List<Falling> falling = new List<Falling>();
    readonly List<Sprite> createdSprites = new List<Sprite>();
    MaterialPropertyBlock block;

    Color[] eyeBaseColors;
    float groundY;
    float time;
    float endTime;
    [System.NonSerialized] public bool holdEyes;   // ★ 2026-11-13 ボスの倒れ方が目を自分で消す間、自動では消さない
    public void ExtendEnd(float seconds) { endTime = Mathf.Max(endTime, seconds); }
    float eyesOutAt = -1f;   // ★ ボス：この時間までに目の光を消し、その後は目そのものを消す（二度と光らない）

    //   partsReplaceBody：部品に分けた敵。体の絵（組み上げた姿）は見せず、AddParts で渡す部品が破片として飛び散る
    public void Init(EnemyVisualSettings s, EnemyDeathStyle deathStyle, SpriteRenderer bodyRenderer,
                     List<SpriteRenderer> eyeRenderers, List<SpriteRenderer> weaponRenderers,
                     List<StealResult> weaponSteals = null, bool partsReplaceBody = false)
    {
        settings = s;
        style = deathStyle;
        body = bodyRenderer;
        block = new MaterialPropertyBlock();

        foreach (SpriteRenderer eye in eyeRenderers)
            if (eye != null) eyes.Add(eye);
        eyeBaseColors = new Color[eyes.Count];
        for (int i = 0; i < eyes.Count; i++) eyeBaseColors[i] = eyes[i].color;

        // 足元（体のピボット）を地面とみなす
        groundY = body != null ? body.transform.position.y : transform.position.y;

        // ★ 持っていた武器は、奪えたかどうかに関係なく、まず地面に落とす。
        //   着地したあとに「吸い寄せられる／割れる」を分ける（UpdateLandedWeapon）
        for (int i = 0; i < weaponRenderers.Count; i++)
        {
            SpriteRenderer w = weaponRenderers[i];
            if (w == null) continue;
            AddWeapon(w, weaponSteals != null && i < weaponSteals.Count ? weaponSteals[i] : null);
        }

        float debrisEnd = settings.debrisLinger + 1.2f;
        if (partsReplaceBody)
        {
            // 体の絵は見せない（部品が飛び散る）。霧は体の範囲から
            if (body != null) body.enabled = false;
            PlayMistBurst(style == EnemyDeathStyle.Mist ? 0.7f : 0.35f);
            endTime = Mathf.Max(debrisEnd, settings.dissolveDuration + settings.eyeLinger + 0.2f);
            endTime = Mathf.Max(endTime, 1f + settings.stealFailBreakTime + settings.debrisLinger + 1.2f);
            return;
        }
        switch (style)
        {
            case EnemyDeathStyle.Mist:
                PlayMistBurst(1f);
                if (settings.mistDebrisCount > 0)
                    CreateDebris(body, settings.mistDebrisGrid, settings.mistDebrisCount, DebrisMode.Burst, groundY, 1f);
                endTime = Mathf.Max(settings.dissolveDuration + settings.eyeLinger + 0.2f,
                                    settings.mistDebrisCount > 0 ? debrisEnd : 0f);
                break;

            case EnemyDeathStyle.Shatter:
                // 体は消して、全体を塊に割る。霧は控えめに
                PlayMistBurst(0.4f);
                CreateDebris(body, settings.shatterGrid, int.MaxValue, DebrisMode.Burst, groundY, 1f);
                if (body != null) body.enabled = false;
                endTime = debrisEnd;
                break;

            default: // Collapse：大きな塊に割って、下の段から順に崩れ落ちる。霧は足元に少しだけ
                PlayMistBurst(0.3f);
                CreateDebris(body, settings.collapseGrid, int.MaxValue, DebrisMode.Avalanche, groundY, 1f);
                if (body != null) body.enabled = false;
                endTime = Mathf.Max(1, settings.collapseGrid.y) * settings.collapseStagger + 0.25f + debrisEnd;
                break;
        }
        // 武器が落ちて（最大1秒ほど）、奪えなかった物が割れて、破片が消え終わるまで待つ
        endTime = Mathf.Max(endTime, 1f + settings.stealFailBreakTime + settings.debrisLinger + 1.2f);
    }

    void OnDestroy()
    {
        foreach (Sprite sprite in createdSprites)
            if (sprite != null) Destroy(sprite);
    }

    void Update()
    {
        time += Time.deltaTime;

        if (eyesOutAt > 0f)
        {
            // ★ ボス：目の光がすっと消え、消えたら目のオブジェクトごと無くす（倒れた後に赤が戻らないように）
            SetEyeAlpha(1f - Mathf.Clamp01(time / eyesOutAt));
            if (time >= eyesOutAt) DestroyEyes();
        }
        else switch (style)
        {
            case EnemyDeathStyle.Mist: UpdateMist(); break;
            default: if (!holdEyes) SetEyeAlpha(0f); break;   // 体ごと割れるので、自動の目はすぐ消す
        }

        UpdateFalling();

        if (time >= endTime) Destroy(gameObject);
    }

    void PlayMistBurst(float amount)
    {
        if (body == null) return;
        Bounds b = body.bounds;
        int count = Mathf.RoundToInt(settings.mistParticlesPerUnit * amount * Mathf.Max(b.size.x * b.size.y, 0.3f));
        if (count > 0) MistParticles.PlayBurst(b.center, b.size, MistColor(), count);
    }

    // ★ 知覚が崩壊した後は、黒い霧ではなく淡い土ぼこりにする（黒い霧は9章で壊れる演出の1つ）
    static readonly Color DustColor = new Color(0.45f, 0.4f, 0.34f, 0.45f);

    Color MistColor()
        => StoryProgress.CurrentStagePerception == PerceptionState.Broken ? DustColor : settings.mistColor;

    // ─── 霧散：下からドット単位で崩れる。目は最後に一瞬残る ───
    void UpdateMist()
    {
        float progress = Mathf.Clamp01(time / settings.dissolveDuration);
        SetDissolve(body, progress);

        float eyeFadeStart = settings.dissolveDuration * 0.7f + settings.eyeLinger;
        SetEyeAlpha(1f - Mathf.Clamp01((time - eyeFadeStart) / 0.15f));
    }

    void SetDissolve(SpriteRenderer sr, float value)
    {
        if (sr == null) return;
        sr.GetPropertyBlock(block);
        block.SetFloat(DissolveId, value);
        block.SetColor(DissolveEdgeId, settings.dissolveEdgeColor);
        sr.SetPropertyBlock(block);
    }

    public void SetEyeAlpha(float alpha)
    {
        for (int i = 0; i < eyes.Count; i++)
        {
            if (eyes[i] == null) continue;
            Color c = eyeBaseColors[i];
            c.a *= alpha;
            eyes[i].color = c;
        }
    }

    // 目を完全に無くす（色を戻す処理などで二度と光らない）
    public void DestroyEyes()
    {
        foreach (SpriteRenderer eye in eyes)
            if (eye != null) Destroy(eye.gameObject);
        eyes.Clear();
        eyeBaseColors = new Color[0];
    }

    // ─── 破片：絵（敵の体・武器）を横×縦のマス目で切り分け、maxCount 個まで飛ばす ───
    //   （透明なマスも数に入るので、Mistでは多めに切って何個かを選ぶ）
    //   Burst：中心から外へ飛び散る／Avalanche：下の段から順に、真下へなだれ落ちる
    //   ground：破片が落ちる地面の高さ　force：飛び散る勢いの倍率
    //   tint：破片の色（武器は少しくすませて「壊れた」感じにする）
    void CreateDebris(SpriteRenderer from, Vector2Int grid, int maxCount, DebrisMode mode,
                      float ground, float force, Color? tint = null)
    {
        if (from == null || from.sprite == null) return;
        int firstNew = falling.Count;
        try { CreateDebrisInner(from, grid, maxCount, mode, ground, force, tint); }
        finally
        {
            for (int i = firstNew; i < falling.Count; i++) BeginRestore(falling[i], tint ?? Color.white);
        }
    }

    void CreateDebrisInner(SpriteRenderer from, Vector2Int grid, int maxCount, DebrisMode mode,
                      float ground, float force, Color? tint)
    {

        Sprite source = from.sprite;
        Rect rect = source.rect;
        int cols = Mathf.Max(1, grid.x), rows = Mathf.Max(1, grid.y);
        float cellW = rect.width / cols, cellH = rect.height / rows;

        // 元と同じ見た目（魔物化の強さ・輪郭の色）を破片に引き継ぐ
        MaterialPropertyBlock fromBlock = new MaterialPropertyBlock();
        from.GetPropertyBlock(fromBlock);
        bool canDissolve = from.sharedMaterial != null && from.sharedMaterial.HasProperty(DissolveId);

        Vector3 center = from.bounds.center;
        Vector3 scale = from.transform.lossyScale;

        List<Vector2Int> cells = new List<Vector2Int>();
        for (int y = 0; y < rows; y++)
            for (int x = 0; x < cols; x++)
                cells.Add(new Vector2Int(x, y));

        // Mistのように数を絞る時は、ランダムに選ぶ（外側寄りの方が絵が欠けにくいので中心は避けない）
        for (int i = cells.Count - 1; i > 0; i--)
        {
            int j = Random.Range(0, i + 1);
            (cells[i], cells[j]) = (cells[j], cells[i]);
        }
        int count = Mathf.Min(maxCount, cells.Count);

        for (int n = 0; n < count; n++)
        {
            Vector2Int cell = cells[n];
            // ドット単位で切る（端数は最後のマスに含める）
            float x0 = Mathf.Round(rect.x + cell.x * cellW), x1 = Mathf.Round(rect.x + (cell.x + 1) * cellW);
            float y0 = Mathf.Round(rect.y + cell.y * cellH), y1 = Mathf.Round(rect.y + (cell.y + 1) * cellH);
            if (x1 - x0 < 1f || y1 - y0 < 1f) continue;

            Sprite piece = Sprite.Create(source.texture, new Rect(x0, y0, x1 - x0, y1 - y0),
                                         new Vector2(0.5f, 0.5f), source.pixelsPerUnit, 0, SpriteMeshType.FullRect);
            piece.name = source.name + "_piece";
            createdSprites.Add(piece);

            // 元の絵の中での位置（ピボットからの距離）→ ワールド座標
            Vector2 localPx = new Vector2((x0 + x1) * 0.5f - rect.x, (y0 + y1) * 0.5f - rect.y) - source.pivot;
            Vector3 local = localPx / source.pixelsPerUnit;
            if (from.flipX) local.x = -local.x;
            Vector3 world = from.transform.TransformPoint(local);

            GameObject obj = new GameObject("Debris");
            obj.transform.SetParent(transform, false);
            obj.transform.position = world;
            obj.transform.rotation = from.transform.rotation;
            obj.transform.localScale = new Vector3(Mathf.Abs(scale.x), Mathf.Abs(scale.y), 1f);

            SpriteRenderer sr = obj.AddComponent<SpriteRenderer>();
            sr.sprite = piece;
            sr.flipX = from.flipX;
            sr.sharedMaterial = from.sharedMaterial;
            RenderLayers.Set(sr, RenderLayers.Get(from));
            sr.sortingOrder = from.sortingOrder + 1;
            sr.color = tint ?? from.color;
            sr.SetPropertyBlock(fromBlock);

            if (mode == DebrisMode.Avalanche)
            {
                // ★ 下の段から順に、ほぼ真下へ重く落ちる。上の段は下の塊の上に積み重なるよう、
                //   着地する高さを段ごとに少しずつ上げる
                float rowHeight = (y1 - y0) / source.pixelsPerUnit * Mathf.Abs(scale.y);
                falling.Add(new Falling
                {
                    renderer = sr,
                    delay = cell.y * settings.collapseStagger + Random.Range(0f, settings.collapseStagger * 0.5f),
                    restPosition = world,
                    velocity = new Vector3(Random.Range(-0.15f, 0.15f), Random.Range(-0.2f, 0f), 0f),
                    gravity = 5f,
                    // 一番下の段はわずかに沈むだけ、上の段ほど高い位置に積み重なる
                    groundY = ground + rowHeight * (0.4f + 0.35f * cell.y) + Random.Range(-0.04f, 0.04f),
                    spin = Random.Range(-70f, 70f),
                    fadeByAlpha = !canDissolve,
                });
                continue;
            }

            // 体の中心から外へ、少し上向きに飛ばす
            Vector2 dir = (Vector2)(world - center);
            dir = dir.sqrMagnitude > 0.0001f ? dir.normalized : Random.insideUnitCircle.normalized;
            float power = settings.debrisForce * force * Random.Range(0.6f, 1.2f);

            falling.Add(new Falling
            {
                renderer = sr,
                restPosition = world,
                velocity = new Vector3(dir.x * power, Mathf.Abs(dir.y) * power * 0.5f + Random.Range(0.6f, 1.3f) * force, 0f),
                groundY = ground + Random.Range(-0.2f, 0.08f),
                spin = Random.Range(-420f, 420f),
                fadeByAlpha = !canDissolve,
            });
        }
    }

    // ─── 部品に分けた敵の部品：そのまま破片として、体の中心から外へ飛び散らせる ───
    public void AddParts(List<SpriteRenderer> parts)
    {
        if (parts.Count == 0) return;
        int firstNew = falling.Count;
        AddPartsInner(parts);
        for (int i = firstNew; i < falling.Count; i++) BeginRestore(falling[i], Color.white);
    }

    void AddPartsInner(List<SpriteRenderer> parts)
    {
        Bounds all = parts[0].bounds;
        foreach (SpriteRenderer p in parts) if (p != null) all.Encapsulate(p.bounds);
        Vector3 center = all.center;
        float force = style == EnemyDeathStyle.Collapse ? 0.5f : 1f;   // 崩れ落ちる倒れ方は、あまり飛ばさない

        foreach (SpriteRenderer sr in parts)
        {
            if (sr == null) continue;
            Transform t = sr.transform;
            t.SetParent(transform, true);
            // 部品をまとめていた SortingGroup から外れるので、自分で層と順番を持つ
            RenderLayers.Set(sr, RenderLayers.Get(body != null ? body : sr));
            sr.sortingOrder = (body != null ? body.sortingOrder : 0) + 1;
            // 空になった部品のまとまり（Parts）は、ここでは消さない（亡骸と一緒に消える）。
            //   途中で消すと、その中にいたレンダラーの描く順番を変えた時にエラーになるため

            bool canDissolve = sr.sharedMaterial != null && sr.sharedMaterial.HasProperty(DissolveId);
            Vector2 dir = (Vector2)(sr.bounds.center - center);
            dir = dir.sqrMagnitude > 0.0001f ? dir.normalized : Random.insideUnitCircle.normalized;
            float power = settings.debrisForce * force * Random.Range(0.6f, 1.1f);
            falling.Add(new Falling
            {
                renderer = sr,
                restPosition = t.position,
                velocity = new Vector3(dir.x * power, Mathf.Abs(dir.y) * power * 0.5f + Random.Range(0.6f, 1.3f) * force, 0f),
                groundY = groundY + Random.Range(-0.2f, 0.08f),
                spin = Random.Range(-300f, 300f),
                fadeByAlpha = !canDissolve,
            });
        }
    }

    // ─── ★ 2026-11-13 ボス・中ボス（登場の演出がある敵）の倒れ方：部品が体から外れて転がり落ちる ───
    //   0) 体が小刻みに震え、目の赤い光が消える（消えたら目そのものを無くす）
    //   1) 手に持った物・腕 → 武器 → 頭 → 裾 の順に、少しずつ間を空けて体から外れる。
    //      外れた部品は外側へぽろっと落ち、地面で1回はずんでから転がって止まる
    //   2) 最後に胴と足が真下へ崩れる（小さな揺れと土ぼこり）
    //   3) 止まった部品は、しばらく残ってから崩れて消える（雑魚の破片と同じ）
    const float FallApartEyesOut = 0.35f, FallApartFirst = 0.45f, FallApartStep = 0.2f;

    static int FallApartOrder(EnemyPartsVisual.Role role)
    {
        switch (role)
        {
            case EnemyPartsVisual.Role.Hand:
            case EnemyPartsVisual.Role.Hang:
            case EnemyPartsVisual.Role.Wing:
            case EnemyPartsVisual.Role.Ear:
            case EnemyPartsVisual.Role.Tail: return 0;
            case EnemyPartsVisual.Role.Arm:
            case EnemyPartsVisual.Role.Shoulder: return 1;
            case EnemyPartsVisual.Role.Head: return 2;
            case EnemyPartsVisual.Role.Skirt: return 3;
            default: return 4;   // Body・LegFront・LegHind：最後にまとめて崩れる
        }
    }

    public void AddPartsFallingApart(List<SpriteRenderer> parts, Dictionary<SpriteRenderer, EnemyPartsVisual.Role> roles)
    {
        if (parts.Count == 0) return;
        holdEyes = true;
        eyesOutAt = FallApartEyesOut;

        // 外れる順に並べる（同じ順位の中はランダム）
        List<(SpriteRenderer sr, int order, float tie)> sorted = new List<(SpriteRenderer, int, float)>();
        foreach (SpriteRenderer sr in parts)
        {
            if (sr == null) continue;
            EnemyPartsVisual.Role role = EnemyPartsVisual.Role.Body;
            if (roles != null) roles.TryGetValue(sr, out role);
            sorted.Add((sr, FallApartOrder(role), Random.value));
        }
        sorted.Sort((a, b) => a.order != b.order ? a.order.CompareTo(b.order) : a.tie.CompareTo(b.tie));

        Bounds all = sorted[0].sr.bounds;
        foreach (var e in sorted) all.Encapsulate(e.sr.bounds);
        float centerX = all.center.x;

        float t = FallApartFirst;
        float weaponAt = -1f, bodyAt = -1f;
        int firstNew = falling.Count;
        foreach (var e in sorted)
        {
            SpriteRenderer sr = e.sr;
            Transform tr = sr.transform;
            tr.SetParent(transform, true);
            RenderLayers.Set(sr, RenderLayers.Get(body != null ? body : sr));
            sr.sortingOrder = (body != null ? body.sortingOrder : 0) + 1;
            bool canDissolve = sr.sharedMaterial != null && sr.sharedMaterial.HasProperty(DissolveId);

            if (e.order >= 4)
            {
                // 胴・足：最後に、まとめて真下へ崩れる
                if (bodyAt < 0f) bodyAt = t + 0.1f;
                falling.Add(new Falling
                {
                    renderer = sr,
                    delay = bodyAt,
                    restPosition = tr.position,
                    velocity = new Vector3(Random.Range(-0.1f, 0.1f), -0.4f, 0f),
                    gravity = 9f,
                    groundY = groundY + Random.Range(0f, 0.1f),
                    spin = Random.Range(-40f, 40f),
                    thud = true,
                    fadeByAlpha = !canDissolve,
                });
                continue;
            }

            // 腕・頭など：体の外側へぽろっと落ちて、転がる
            float dirX = sr.bounds.center.x - centerX;
            dirX = Mathf.Abs(dirX) > 0.03f ? Mathf.Sign(dirX) : (Random.value < 0.5f ? -1f : 1f);
            float push = Random.Range(0.5f, 0.9f);
            falling.Add(new Falling
            {
                renderer = sr,
                delay = t,
                restPosition = tr.position,
                velocity = new Vector3(dirX * push, Random.Range(0.8f, 1.3f), 0f),
                gravity = 8f,
                groundY = groundY + Random.Range(-0.15f, 0.08f),
                spin = -dirX * Random.Range(220f, 400f),
                roll = true,
                fadeByAlpha = !canDissolve,
            });
            if (e.order >= 1 && weaponAt < 0f) weaponAt = t;   // 武器は腕が外れる時に一緒に落ちる
            t += FallApartStep + Random.Range(0f, 0.08f);
        }
        if (bodyAt < 0f) bodyAt = t;
        if (weaponAt < 0f) weaponAt = Mathf.Min(bodyAt, FallApartFirst + FallApartStep);
        for (int i = firstNew; i < falling.Count; i++) BeginRestore(falling[i], Color.white);

        // 持っていた武器（Init で落とし始めている）は、腕が外れる時まで手元で震えて待つ
        foreach (Falling f in falling)
        {
            if (!f.isWeapon || f.renderer == null) continue;
            f.delay = weaponAt;
            f.restPosition = f.renderer.transform.position;
        }
        ExtendEnd(bodyAt + 1.2f + settings.debrisLinger + 0.6f);
        ExtendEnd(weaponAt + 1f + settings.stealFailBreakTime + settings.debrisLinger + 1.2f);
    }

    void AddWeapon(SpriteRenderer w, StealResult steal)
    {
        // ★ 2026-11-13 投石紐の回転（SlingSpin）が付いたままだと、落ちている間も毎フレーム持ち手の位置を置き直して
        //   ずれが積み重なり、羊飼いの投石紐が倒れた時に飛んでいった。亡骸に渡す時に外す（軌跡も一緒に消える）
        SlingSpin spin = w.GetComponent<SlingSpin>();
        if (spin != null) Destroy(spin);
        float side = w.transform.position.x >= transform.position.x ? 1f : -1f;
        falling.Add(new Falling
        {
            renderer = w,
            isWeapon = true,
            steal = steal,
            velocity = new Vector3(side * Random.Range(0.3f, 0.7f), Random.Range(0.8f, 1.3f), 0f),
            groundY = groundY + Random.Range(-0.05f, 0.05f),
            spin = side * Random.Range(-360f, -180f),
            // 地面に横たわる向き
            targetAngle = Random.Range(80f, 100f) * (Random.value < 0.5f ? 1f : -1f)
        });
    }

    // ─── 着地した武器の行き先 ───
    //   奪えた：stealLandPause だけ地面に置いたあと、浮かび上がってプレイヤーへ吸い寄せられる
    //   奪えなかった：stealFailBreakTime のあと（直前に少し震えて）、ばらばらに割れて消える
    void UpdateLandedWeapon(Falling f)
    {
        if (f.resolved) return;
        float since = time - f.landedTime;
        Transform t = f.renderer.transform;

        if (f.steal != null && f.steal.success)
        {
            if (since < settings.stealLandPause) return;

            f.resolved = true;
            StealResult steal = f.steal;
            SpriteRenderer renderer = f.renderer;
            f.renderer = null;   // ここから先は StolenLoot が動かす
            StolenLoot.FromRenderer(renderer, steal.Rarity, steal.ShowCollected);
            return;
        }

        float breakAt = settings.stealFailBreakTime;
        if (since < breakAt)
        {
            // 割れる直前の0.25秒だけ震える（ひびが入る感じ）
            if (since > breakAt - 0.25f)
                t.position += (Vector3)(Random.insideUnitCircle * 0.012f);
            return;
        }

        // ★ 敵と同じように、絵を塊に割って飛び散らせる。少しくすませて「壊れた」感じにする
        f.resolved = true;
        Bounds b = f.renderer.bounds;
        MistParticles.PlayBurst(b.center, b.size, MistColor(), 10);
        CreateDebris(f.renderer, settings.weaponShatterGrid, int.MaxValue, DebrisMode.Burst,
                     f.groundY, 0.6f, new Color(0.62f, 0.6f, 0.66f, 1f));
        f.renderer.enabled = false;
    }

    // ─── 落ちる物：はね上がって落ち、地面で1回跳ねて止まる ───
    //   武器：横たわって、奪えたら吸い寄せられ、奪えなかったら割れる（UpdateLandedWeapon）
    //   破片：debrisLinger 待ってから、崩れて消える（崩れる処理が使えない素材は透明にして消す）
    void UpdateFalling()
    {
        float dt = Time.deltaTime;

        // ★ 武器が割れると、この途中で破片が一覧に追加される。
        //   foreach だと一覧の変更でエラーになるので、番号で回す（追加分は次のフレームから動かす）
        int count = falling.Count;
        for (int i = 0; i < count; i++)
        {
            Falling f = falling[i];
            UpdateRestore(f, dt);
            if (f.renderer == null) continue;
            Transform t = f.renderer.transform;

            // ★ Collapse：落ちる順番が来るまで、その場で小刻みに震えて待つ
            if (time < f.delay)
            {
                t.position = f.restPosition + (Vector3)(Random.insideUnitCircle * settings.collapseShake);
                continue;
            }

            if (f.rolling)
            {
                // ★ ボスの部品：地面を転がりながら減速して止まる
                t.position += new Vector3(f.velocity.x * dt, 0f, 0f);
                t.Rotate(0f, 0f, -f.velocity.x * 320f * dt);
                f.velocity.x = Mathf.MoveTowards(f.velocity.x, 0f, 1.6f * dt);
                if (Mathf.Abs(f.velocity.x) < 0.02f)
                {
                    f.rolling = false;
                    f.landed = true;
                    f.landedTime = time;
                }
            }
            else if (!f.landed)
            {
                f.velocity.y -= f.gravity * dt;
                t.position += f.velocity * dt;
                t.Rotate(0f, 0f, f.spin * dt);

                if (t.position.y <= f.groundY && f.velocity.y < 0f)
                {
                    t.position = new Vector3(t.position.x, f.groundY, t.position.z);
                    if (f.thud)
                    {
                        // ★ ボスの胴：どすんと落ちて止まる（揺れと土ぼこり）
                        f.thud = false;
                        CameraShake.Shake(0.12f, 0.2f);
                        MistParticles.PlayBurst(t.position, new Vector2(1.2f, 0.3f), DustColor, 14);
                        f.landed = true;
                        f.landedTime = time;
                    }
                    else if (f.bounces == 0 && !f.isWeapon)
                    {
                        // 破片は1回だけ小さく跳ねる
                        f.velocity = new Vector3(f.velocity.x * 0.4f, -f.velocity.y * 0.3f, 0f);
                        f.spin *= 0.4f;
                        f.bounces++;
                        if (f.roll) MistParticles.PlayBurst(t.position, new Vector2(0.4f, 0.15f), DustColor, 5);
                    }
                    else if (f.roll)
                    {
                        // ★ ボスの部品：2回目の着地から転がる
                        f.rolling = true;
                        f.velocity = new Vector3(f.velocity.x * 0.8f, 0f, 0f);
                    }
                    else
                    {
                        f.landed = true;
                        f.landedTime = time;
                    }
                }
            }
            else if (f.isWeapon)
            {
                float angle = Mathf.MoveTowardsAngle(t.eulerAngles.z, f.targetAngle, 540f * dt);
                t.rotation = Quaternion.Euler(0f, 0f, angle);
            }

            if (f.isWeapon)
            {
                if (f.landed) UpdateLandedWeapon(f);
            }
            else if (f.landed)
            {
                float fade = Mathf.Clamp01((time - f.landedTime - settings.debrisLinger) / 0.45f);
                if (f.fadeByAlpha)
                {
                    Color c = f.renderer.color;
                    c.a = 1f - fade;
                    f.renderer.color = c;
                }
                else
                {
                    SetDissolve(f.renderer, fade);
                }
            }
        }
    }
}
