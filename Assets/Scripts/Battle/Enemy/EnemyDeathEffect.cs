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
        // ★ 2026-11-18 ボスごとの倒れる芝居（deathAct）：芝居の間は UpdateAct が位置と向きを決める
        public bool acted;
        public bool held;           // 武器：手に持っていた物（追加のドロップではない）
        public EnemyPartsVisual.Role role;
        public Vector3 actBase;
        public float actBaseAngle;
        public float side;          // 体の真ん中から見て右なら +1、左なら -1
        public Falling pair;        // 腕・肩：同じ側の手（手の動きに少しついていく）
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
    [System.NonSerialized] public int HeldCount;   // ★ 2026-11-18 Init に渡す武器のうち、先頭の何本が手に持っていた物か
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
            AddWeapon(w, weaponSteals != null && i < weaponSteals.Count ? weaponSteals[i] : null, i < HeldCount);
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

    // ★ 2026-12-19 クリアの演出が、奪った物（まだ亡骸の中で落ちる・倒れる芝居の手元で待つ物）を待てるように
    static readonly List<EnemyDeathEffect> live = new List<EnemyDeathEffect>();
    void OnEnable() { live.Add(this); }
    void OnDisable() { live.Remove(this); }
    bool HasPendingLoot()
    {
        foreach (Falling f in falling)
            if (f.isWeapon && f.renderer != null && !f.resolved && f.steal != null && f.steal.success) return true;
        return false;
    }
    public static bool AnyPendingLoot()
    {
        foreach (EnemyDeathEffect e in live) if (e != null && e.HasPendingLoot()) return true;
        return false;
    }

    // ★ 2026-12-25 ボスの倒れる芝居の最中か（終わって、崩れて消えるまでの 0.6 秒も。浅瀬の弓長は、布が流れるのを見せるので 1.6 秒）
    public static bool AnyActPlaying()
    {
        foreach (EnemyDeathEffect e in live) if (e != null && e.act != BossDeathAct.None && e.time < e.actLen + (e.drawnByCode ? 1.6f : 0.6f)) return true;
        return false;
    }

    // ★ 2026-12-25 コードで描く敵：最後の矢は CodeFigureView が描くので、こちらの光は出さない
    [System.NonSerialized] public bool drawnByCode;

    // ★ 2026-12-26 コードで描く門番：槍にすがってから手を離すので、落ち始めを遅らせ、横へ倒す（場所は CodeFigureView.GateFall が合わせる）
    public void DropLater(float seconds)
    {
        if (act != BossDeathAct.SpearDrop || actWeapon == null) return;
        actWeapon.delay = seconds; actWeapon.velocity = new Vector3(actDir * 0.35f, 0f, 0f); actWeapon.spin = -actDir * 120f;
        Sprite s = actWeapon.renderer != null ? actWeapon.renderer.sprite : null;
        if (s != null) actWeapon.targetAngle = s.bounds.size.y >= s.bounds.size.x ? -actDir * 90f : actDir > 0f ? 0f : 180f;   // 倒れた側へ、穂先を向けたまま横たわる
    }

    // ★ 2026-12-27 コードで描く獣使い：笛が落ちる時に、腰の本も落ちる（場所は CodeFigureView.TamerFall が合わせる）。芝居も長い
    public void LayBook(float seconds, float length)
    {
        if (act != BossDeathAct.LastCast) return; actLen = length;
        if (actWeapon != null) { actWeapon.delay = seconds; actWeapon.velocity = new Vector3(-actDir * 0.25f, 0f, 0f); actWeapon.spin = actDir * 60f; }
    }

    // ★ 2026-12-27 コードで描く村長：剣は、体が崩れた後もしばらく立って残る
    public void StandSword(Vector3 at, float seconds)
    {
        if (act != BossDeathAct.SwordPlant || actWeapon == null) return;
        plantCenter = at; actWeapon.delay = actLen = seconds;
    }

    void OnDestroy()
    {
        foreach (Sprite sprite in createdSprites)
            if (sprite != null) Destroy(sprite);
    }

    void Update()
    {
        time += Time.deltaTime;

        if (act != BossDeathAct.None) UpdateAct();   // ★ 2026-11-18 芝居の間は、目も芝居が決める
        else if (eyesOutAt > 0f)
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
            case EnemyPartsVisual.Role.WingTip:
            case EnemyPartsVisual.Role.Ear:
            case EnemyPartsVisual.Role.Tail: return 0;
            case EnemyPartsVisual.Role.Arm:
            case EnemyPartsVisual.Role.Shoulder: return 1;
            case EnemyPartsVisual.Role.Head: return 2;
            case EnemyPartsVisual.Role.Skirt: return 3;
            default: return 4;   // Body・LegFront・LegHind：最後にまとめて崩れる
        }
    }

    public void AddPartsFallingApart(List<SpriteRenderer> parts, Dictionary<SpriteRenderer, EnemyPartsVisual.Role> roles,
                                     BossDeathAct deathAct = BossDeathAct.None)
    {
        if (parts.Count == 0) return;
        holdEyes = true;
        eyesOutAt = FallApartEyesOut;
        act = deathAct;
        actLen = ActLength(act);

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

        // 芝居がある時は、芝居が終わって一拍おいてから崩れ始める
        float t = act != BossDeathAct.None ? actLen + 0.15f : FallApartFirst;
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
            EnemyPartsVisual.Role partRole = EnemyPartsVisual.Role.Body;
            if (roles != null) roles.TryGetValue(sr, out partRole);
            float partSide = sr.bounds.center.x >= centerX ? 1f : -1f;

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
                    role = partRole, side = partSide, actBase = tr.position, actBaseAngle = tr.eulerAngles.z, acted = act != BossDeathAct.None,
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
                role = partRole, side = partSide, actBase = tr.position, actBaseAngle = tr.eulerAngles.z, acted = act != BossDeathAct.None,
            });
            if (e.order >= 1 && weaponAt < 0f) weaponAt = t;   // 武器は腕が外れる時に一緒に落ちる
            t += FallApartStep + Random.Range(0f, 0.08f);
        }
        if (bodyAt < 0f) bodyAt = t;
        if (weaponAt < 0f) weaponAt = Mathf.Min(bodyAt, (act != BossDeathAct.None ? actLen + 0.15f : FallApartFirst) + FallApartStep);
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
        if (act != BossDeathAct.None) SetupAct(firstNew, centerX);
    }

    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    // ★ 2026-11-18 ボスごとの倒れる芝居（EnemyProfile.deathAct）
    //   崩れ落ちる前に、部品（手・腕・頭・胴）と武器を動かして短い芝居をする。芝居が終わると、いつもの順（手 → 腕 → 頭 → 胴）で崩れる。
    //   SpearDrop （門番）  ：槍を投げようと振りかぶる → 手から槍が落ちる → 手ががくんと垂れる → 頭がうなだれる
    //   Prayer    （聖職者）：両手を合わせる（手の間の灯りが消える）→ 手が力なく下りる → 頭が落ちる
    //   SwordPlant（村長）  ：両手で剣を地面に突き立てる → 体がぷるぷる震える → 両手から崩れる
    //   LastCast  （獣使い）：脱力する → もう一度スキルを使おうと両手を挙げる（魔法陣が出かかって砕ける）→ 力尽きる
    //   ★ 2026-12-19 2 章（登場の芝居を逆にたどり、葉と光が散って終わる）
    //   LastArrow （浅瀬の弓長）：片膝をつく → 空へ向けて最後の矢を引く（星がちらつく）→ か細い光が昇って消える → 弓が落ち、頭が垂れる
    //   PetalFall （樹の巫女）  ：本を胸に抱く → 花びらと葉が散り、足元に葉の魔法陣が薄く出て消える → 本が落ち、頭が垂れる
    //   VowKneel  （守り人）    ：大剣を突き立てて片膝 → 剣から光が葉になって散る（巫女が先に倒れていれば赤）→ 頭が垂れ、手が離れる
    //   Unravel   （王子の分身）：弓を下ろしてうつむく → 足元から金の光の粒にほどけて昇る → 弓だけ落ちる（体は残らない）
    //   ★ 2026-12-23 3 章
    //   Shoulder  （鉱山の親方）：破城棍を担ごうとして持ち上がらず、ずしんと落とす（赤熱が冷めて湯気）→ どかっと座り込む → 天井を仰いで後ろへ倒れる（小石がぱらぱら）
    //   LastCall  （ドワーフの王）：斧を突き立てて片膝 → 最後に角笛を口へ → か細い音（仲間の所に金の光が一瞬ともって消える）→ 角笛が落ちて転がる
    //                → 両手で斧にすがって立とうとする → 斧が倒れる → 両膝をついたまま頭を垂れる
    //   WindDown  （からくりの番兵）：ゼンマイがゆるんで、動きがぎくしゃく遅くなる → 胸の炉の火が消える（黒い煙）→ 腕が垂れて前へ傾く → 蒸気がぷしゅうと抜ける
    //   Cool      （鍛冶の名工）：鉄輪刃を杖のように床に立てて片膝 → 赤熱が抜けて黒く冷める（細い湯気）→ 手が離れ、輪刃が転がって倒れる → 前のめりに倒れる
    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    public static float ActLength(BossDeathAct a)
    {
        switch (a)
        {
            case BossDeathAct.SpearDrop: return 1.9f;
            case BossDeathAct.Prayer: return 2.1f;
            case BossDeathAct.SwordPlant: return 2.3f;
            case BossDeathAct.LastCast: return 2.9f;
            case BossDeathAct.LastArrow: return 2.4f;
            case BossDeathAct.PetalFall: return 2.3f;
            case BossDeathAct.VowKneel: return 2.5f;
            case BossDeathAct.Unravel: return 2.2f;
            case BossDeathAct.Shoulder: return 2.4f;
            case BossDeathAct.Cool: return 2.4f;
            case BossDeathAct.WindDown: return 2.4f;
            case BossDeathAct.LastCall: return 2.9f;
            default: return 0f;
        }
    }

    BossDeathAct act;
    float actLen;
    float actDir = 1f;          // プレイヤーのいる側（+1＝右）
    bool actEnded, actHit;
    readonly List<Falling> actParts = new List<Falling>();
    readonly List<Falling> actHands = new List<Falling>();
    Falling actHead, actMainHand, actWeapon;
    Vector3[] eyeBasePos;
    Vector3 weaponBasePos, plantCenter, prayPoint;
    Quaternion weaponBaseRot, weaponAimRot;
    float weaponLength;
    readonly List<SpriteRenderer> actCircle = new List<SpriteRenderer>();
    SpriteRenderer actGlow;
    static readonly Color LastCastColor = new Color(0.72f, 0.42f, 1f, 1f);
    static readonly Color PrayerColor = new Color(1f, 0.9f, 0.6f, 1f);
    // ★ 2026-12-19 2 章
    static readonly Color StarColor = new Color(0.85f, 0.95f, 1f, 1f);
    static readonly Color LeafLightColor = new Color(0.68f, 1f, 0.55f, 1f);
    static readonly Color RageColor = new Color(1f, 0.42f, 0.3f, 1f);
    static readonly Color UnravelColor = new Color(1f, 0.86f, 0.42f, 1f);
    Color vowColor = LeafLightColor;
    Vector3 bookRest;           // 巫女：本を抱く胸の位置
    Vector3 furnaceAt;          // ★ 2026-12-23 番兵：胸の炉の位置
    SpriteRenderer hornBody, hornBell;   // ★ 2026-12-23 王：最後の角笛
    Vector3 hornAt, hornVel; float hornSpin; bool hornDropped;
    static readonly Color HornGold = new Color(0.95f, 0.78f, 0.35f, 1f);
    float fxTimer;              // 葉・光の粒を出す間隔
    float unravelBottom, unravelTop;
    bool PlantsSword => act == BossDeathAct.SwordPlant || act == BossDeathAct.VowKneel || act == BossDeathAct.Cool || act == BossDeathAct.LastCall;
    bool HidesBody => act == BossDeathAct.Unravel;

    static float K(float t, float a, float b) => Mathf.Clamp01((t - a) / (b - a));
    static float Smooth(float k) => k * k * (3f - 2f * k);
    // 力が抜けて垂れた後の、小さな揺れ戻し
    static float Sway(float since) => since <= 0f ? 0f : Mathf.Sin(since * 16f) * Mathf.Exp(-since * 6f);

    void SetupAct(int firstNew, float centerX)
    {
        PlayerController player = PlayerController.Current;
        if (player != null) actDir = player.transform.position.x >= centerX ? 1f : -1f;

        for (int i = firstNew; i < falling.Count; i++)
        {
            Falling f = falling[i];
            if (!f.acted) continue;
            actParts.Add(f);
            if (f.role == EnemyPartsVisual.Role.Head && actHead == null) actHead = f;
            if (f.role == EnemyPartsVisual.Role.Hand) actHands.Add(f);
        }
        foreach (Falling f in actParts)
        {
            if (f.role != EnemyPartsVisual.Role.Arm && f.role != EnemyPartsVisual.Role.Shoulder) continue;
            foreach (Falling h in actHands) if (h.side == f.side) { f.pair = h; break; }
        }
        foreach (Falling f in falling)
            if (f.isWeapon && f.held && f.renderer != null) { actWeapon = f; break; }

        eyeBasePos = new Vector3[eyes.Count];
        for (int i = 0; i < eyes.Count; i++) if (eyes[i] != null) eyeBasePos[i] = eyes[i].transform.position;

        // 武器を持っている手（武器にいちばん近い手）。武器が無ければ、プレイヤーと反対側の手
        float best = float.MaxValue;
        foreach (Falling h in actHands)
        {
            float d = actWeapon != null ? (h.actBase - actWeapon.renderer.transform.position).sqrMagnitude : (h.side == -actDir ? 0f : 1f);
            if (d < best) { best = d; actMainHand = h; }
        }

        Vector3 handsMid = new Vector3(centerX, groundY + 0.5f, 0f);
        if (actHands.Count > 0)
        {
            float y = 0f;
            foreach (Falling h in actHands) y += h.actBase.y;
            handsMid.y = y / actHands.Count;
        }

        if (actWeapon != null)
        {
            Transform wt = actWeapon.renderer.transform;
            Sprite ws = actWeapon.renderer.sprite;
            weaponBasePos = wt.position;
            weaponBaseRot = wt.rotation;
            Vector3 ls = wt.lossyScale;
            float w = ws != null ? ws.bounds.size.x * Mathf.Abs(ls.x) : 0.5f;
            float h = ws != null ? ws.bounds.size.y * Mathf.Abs(ls.y) : 0.5f;
            weaponLength = Mathf.Max(w, h);
            // 絵の先の向き（縦長なら上、横長なら右）を、今の向きから目当ての向きへ回す
            Vector3 tip = wt.TransformDirection(h >= w ? Vector3.up : Vector3.right);
            tip.z = 0f;
            Vector3 aim = PlantsSword ? Vector3.down : act == BossDeathAct.Shoulder ? new Vector3(-actDir * 0.6f, 1f, 0f).normalized : new Vector3(actDir, 0.12f, 0f).normalized;   // 親方：肩の後ろへ担ぐ向き
            weaponAimRot = Quaternion.Euler(0f, 0f, Vector2.SignedAngle(tip, aim)) * weaponBaseRot;
            if (act == BossDeathAct.LastArrow || act == BossDeathAct.Unravel)
            {
                // 弓：今の向き（プレイヤーの方）から、空へ（弓長）・足元へ（分身）向け直す
                Vector3 face = player != null ? (player.transform.position - weaponBasePos) : new Vector3(actDir, 0f, 0f);
                face.z = 0f;
                if (face.sqrMagnitude < 0.0001f) face = new Vector3(actDir, 0f, 0f);
                Vector3 to = act == BossDeathAct.LastArrow ? new Vector3(actDir * 0.35f, 1f, 0f) : new Vector3(actDir * 0.7f, -0.7f, 0f);
                weaponAimRot = Quaternion.Euler(0f, 0f, Vector2.SignedAngle(face, to)) * weaponBaseRot;
            }
            actWeapon.acted = true;
            actWeapon.restPosition = weaponBasePos;

            if (act == BossDeathAct.SpearDrop)
            {
                // 手から滑り落ちる：はね上がらず、ほぼ真下へ
                actWeapon.delay = 0.8f;
                actWeapon.velocity = new Vector3(actDir * 0.15f, -0.1f, 0f);
                actWeapon.spin = -actDir * 50f;
            }
            else if (act == BossDeathAct.LastArrow)
            {
                // 最後の矢を放った後、手から滑り落ちる
                actWeapon.delay = 1.6f;
                actWeapon.velocity = new Vector3(actDir * 0.2f, 0.1f, 0f);
                actWeapon.spin = actDir * 120f;
            }
            else if (act == BossDeathAct.PetalFall)
            {
                // 抱いていた本が、手が下りる時に落ちる
                actWeapon.delay = 1.45f;
                actWeapon.velocity = new Vector3(actDir * 0.1f, -0.05f, 0f);
                actWeapon.spin = -actDir * 60f;
            }
            else if (act == BossDeathAct.Unravel)
            {
                // 体がほどけ始めると、弓だけが落ちる
                actWeapon.delay = 0.95f;
                actWeapon.velocity = new Vector3(actDir * 0.1f, 0f, 0f);
                actWeapon.spin = -actDir * 80f;
            }
            else if (act == BossDeathAct.Shoulder)
            {
                // 担ぎきれず、手から落ちて、ずしんと地面へ
                actWeapon.delay = 0.78f;
                actWeapon.velocity = new Vector3(actDir * 0.25f, -0.4f, 0f);
                actWeapon.spin = actDir * 90f;
            }
            else if (PlantsSword)
            {
                // 手が離れた後、突き立った剣がゆっくり倒れる
                actWeapon.velocity = new Vector3(actDir * 0.45f, 0.2f, 0f);
                actWeapon.spin = -actDir * 200f;
                plantCenter = new Vector3(centerX + actDir * (act == BossDeathAct.SwordPlant && CodeFigureView.Draws("村長") ? 0.97f : 0.3f), groundY + weaponLength * 0.42f, 0f);   // コードで描く村長は、剣を体の前に突き立てる
                if (act == BossDeathAct.Cool)
                {
                    plantCenter.x = centerX + actDir * 0.55f;   // 輪は幅があるので、体を隠さないよう横へ
                    // 名工：手が離れると、輪刃がからからと転がって倒れる
                    actWeapon.delay = 1.7f;
                    actWeapon.velocity = new Vector3(actDir * 0.8f, 0.15f, 0f);
                    actWeapon.spin = -actDir * 360f;
                }
                if (act == BossDeathAct.LastCall)
                {
                    plantCenter.x = centerX + actDir * 0.42f;
                    // 王：すがった斧が、外側へゆっくり倒れる
                    actWeapon.delay = 1.95f;
                    actWeapon.velocity = new Vector3(actDir * 0.35f, 0.1f, 0f);
                    actWeapon.spin = -actDir * 160f;
                }
            }
        }
        if (act == BossDeathAct.Cool) actGlow = MakeActFx("CoolHeat", SkillFx.Glow, plantCenter, 0.6f, 3);
        if (act == BossDeathAct.LastCall)
        {
            hornAt = new Vector3(centerX - actDir * 0.15f, handsMid.y - 0.05f, 0f);
            hornBody = MakeActFx("KingHorn", SkillFx.Square, hornAt, 0.1f, 4);
            hornBell = MakeActFx("KingHornBell", SkillFx.Glow, hornAt, 0.13f, 5);
        }
        if (act == BossDeathAct.WindDown) { furnaceAt = new Vector3(centerX, handsMid.y + 0.04f, 0f); actGlow = MakeActFx("WindDownFurnace", SkillFx.Glow, furnaceAt, 0.45f, 3); }

        bookRest = new Vector3(centerX + actDir * 0.03f, handsMid.y + 0.06f, 0f);
        if (act == BossDeathAct.LastArrow)
        {
            actGlow = MakeActFx("LastStar", SkillFx.Glow, weaponBasePos, 0.3f, 3);
        }
        else if (act == BossDeathAct.PetalFall)
        {
            actGlow = MakeActFx("BookLight", SkillFx.Glow, bookRest, 0.5f, 3);
            Vector3 c = new Vector3(centerX, groundY + 0.02f, 0f);
            actCircle.Add(MakeActFx("PetalCircle0", MagicCircleTextures.Get(MagicCircleTextures.Style.Leaf, MagicCircleTextures.Layer.Outer), c, 1.5f, -3));
            actCircle.Add(MakeActFx("PetalCircle1", MagicCircleTextures.Get(MagicCircleTextures.Style.Leaf, MagicCircleTextures.Layer.Middle), c, 1.5f, -2));
            foreach (SpriteRenderer cr in actCircle) if (cr != null) cr.transform.localScale = new Vector3(cr.transform.localScale.x, cr.transform.localScale.y * 0.4f, 1f);
        }
        else if (act == BossDeathAct.VowKneel)
        {
            // 巫女が先に倒れていれば（怒っていれば）赤い光
            bool maidenAlive = false;
            foreach (EnemyController e in FindObjectsByType<EnemyController>(FindObjectsSortMode.None))
                if (e != null && e.gameObject.name.Contains("巫女")) { maidenAlive = true; break; }
            vowColor = maidenAlive ? LeafLightColor : RageColor;
            actGlow = MakeActFx("VowLight", SkillFx.Glow, plantCenter, 0.6f, 3);
        }
        else if (act == BossDeathAct.Unravel)
        {
            unravelBottom = float.MaxValue; unravelTop = float.MinValue;
            foreach (Falling f in actParts)
            {
                if (f.renderer == null) continue;
                unravelBottom = Mathf.Min(unravelBottom, f.renderer.bounds.min.y);
                unravelTop = Mathf.Max(unravelTop, f.renderer.bounds.max.y);
            }
            if (unravelTop <= unravelBottom) { unravelBottom = groundY; unravelTop = groundY + 1f; }
        }

        if (act == BossDeathAct.Prayer)
        {
            prayPoint = CodeFigureView.Draws("聖職者_礼拝堂") ? new Vector3(centerX + actDir * 0.3f, groundY + 1.36f, 0f) : handsMid + new Vector3(actDir * 0.04f, 0.12f, 0f);   // コードで描くルチアは、胸の火
            actGlow = MakeActFx("PrayerLight", SkillFx.Glow, prayPoint, 0.55f, 3);
        }
        else if (act == BossDeathAct.LastCast && !CodeFigureView.Draws("魔族の動物使い"))
        {
            Vector3 c = new Vector3(centerX, handsMid.y, 0f);
            actCircle.Add(MakeActFx("LastCastCircle0", MagicCircleTextures.Get(MagicCircleTextures.Style.Beast, MagicCircleTextures.Layer.Outer), c, 1.7f, -3));
            actCircle.Add(MakeActFx("LastCastCircle1", MagicCircleTextures.Get(MagicCircleTextures.Style.Beast, MagicCircleTextures.Layer.Middle), c, 1.7f, -2));
            actCircle.Add(MakeActFx("LastCastCircle2", MagicCircleTextures.Get(MagicCircleTextures.Style.Beast, MagicCircleTextures.Layer.Core), c, 1.7f, -1));
        }
    }

    // 芝居の光・魔法陣：体と同じ層に置く（orderOffset が負なら体の後ろ、正なら前）
    SpriteRenderer MakeActFx(string name, Sprite sprite, Vector3 pos, float diameter, int orderOffset)
    {
        if (sprite == null) return null;
        SpriteRenderer sr = SkillFx.Make(name, sprite, pos, diameter, new Color(1f, 1f, 1f, 0f), "Effect", 5, transform);
        if (body != null)
        {
            RenderLayers.Set(sr, RenderLayers.Get(body));
            sr.sortingOrder = body.sortingOrder + 1 + orderOffset;
        }
        return sr;
    }

    void UpdateAct()
    {
        if (actEnded) return;
        if (time >= actLen)
        {
            actEnded = true;
            DestroyEyes();
            if (HidesBody)
            {
                // 分身：体はほどけて消えた。崩れ落ちる部品は残さない（武器だけ落ちる）
                foreach (Falling f in actParts)
                {
                    if (f.renderer == null) continue;
                    f.renderer.enabled = false;
                    f.renderer = null;
                }
            }
            if (actGlow != null) Destroy(actGlow.gameObject);
            if (hornBody != null) Destroy(hornBody.gameObject);
            if (hornBell != null) Destroy(hornBell.gameObject);
            foreach (SpriteRenderer c in actCircle) if (c != null) Destroy(c.gameObject);
            actCircle.Clear();
            return;
        }

        // ─── 芝居ごとに、胴・頭の動きと全体の震え・目の光を決める（手は HandOffset）───
        Vector3 bodyOff = Vector3.zero, headOff = Vector3.zero;
        float bodyRot = 0f, headRot = 0f, shake = 0f, eye = 1f;
        float nod = -actDir;   // 頭が前（プレイヤーの側）へ垂れる時の回る向き
        switch (act)
        {
            case BossDeathAct.SpearDrop:
            {
                float raise = Smooth(K(time, 0f, 0.4f)), drop = K(time, 0.8f, 1.05f);
                float lean = raise * (1f - drop);
                float slump = Smooth(K(time, 0.8f, 1.15f));
                float head = K(time, 1.15f, 1.45f); head *= head;
                bodyOff = new Vector3(-actDir * 0.035f * lean, 0.012f * lean - 0.03f * slump, 0f);
                bodyRot = actDir * 5f * lean + nod * 3f * slump;
                headOff = new Vector3(actDir * 0.03f * head, -0.085f * head + 0.012f * Sway(time - 1.45f), 0f);
                headRot = nod * (24f * head + 4f * Sway(time - 1.45f));
                shake = time < 0.8f ? 0.012f * K(time, 0.35f, 0.8f) : 0f;   // 振りかぶったまま、腕が震える
                eye = (time < 0.8f ? 0.75f + 0.25f * Mathf.Sin(time * 38f) : 0.6f) * (1f - K(time, 1.15f, 1.55f));
                break;
            }
            case BossDeathAct.Prayer:
            {
                float join = Smooth(K(time, 0f, 0.45f));
                float slump = Smooth(K(time, 1f, 1.4f));
                float head = K(time, 1.45f, 1.75f); head *= head;
                bodyOff = new Vector3(0f, -0.03f * slump, 0f);
                headOff = new Vector3(actDir * (0.008f * join + 0.03f * head), -0.02f * join - 0.075f * head + 0.012f * Sway(time - 1.75f), 0f);
                headRot = nod * (6f * join + 22f * head + 4f * Sway(time - 1.75f));
                shake = time < 1f ? 0.007f * K(time, 0.45f, 1f) : 0f;
                eye = (1f - 0.4f * K(time, 0.45f, 1f)) * (1f - K(time, 1.45f, 1.85f));
                if (actGlow != null)
                {
                    // 合わせた手の間の灯り：ともって、ゆらいで、消える
                    float a = join * (1f - K(time, 0.6f, 1.05f)) * (0.55f + 0.2f * Mathf.Sin(time * 30f));
                    actGlow.color = SkillFx.A(PrayerColor, Mathf.Clamp01(a));
                    SkillFx.SetDiameter(actGlow, 0.3f + 0.3f * join);
                }
                break;
            }
            case BossDeathAct.SwordPlant:
            {
                float lean = Smooth(K(time, 0f, 0.5f));
                float sink = K(time, 0.6f, 1.9f);
                float head = Smooth(K(time, 0.9f, 1.9f));
                bodyOff = new Vector3(actDir * 0.03f * lean, -0.045f * sink, 0f);
                bodyRot = nod * 4f * lean;
                headOff = new Vector3(actDir * 0.025f * head, -0.065f * head, 0f);
                headRot = nod * 18f * head;
                // 剣にすがって、だんだん大きく震える。崩れる直前にぴたりと止まる
                shake = time > 0.5f && time < 2.1f ? Mathf.Lerp(0.004f, 0.03f, K(time, 0.6f, 1.9f)) : 0f;
                eye = (time > 0.5f ? 0.7f + 0.3f * Mathf.Sin(time * 33f) : 1f) * (1f - K(time, 1.4f, 2.05f));
                if (time >= 0.5f && !actHit)
                {
                    actHit = true;   // 突き立った瞬間
                    CameraShake.Shake(0.1f, 0.15f);
                    MistParticles.PlayBurst(new Vector3(plantCenter.x, groundY, 0f), new Vector2(0.5f, 0.15f), DustColor, 8);
                }
                break;
            }
            case BossDeathAct.LastCast:
            {
                float slump = K(time, 0f, 0.35f); slump *= slump;
                float raise = Smooth(K(time, 0.8f, 1.6f));
                float fall = K(time, 2f, 2.3f); fall *= fall;
                float up = raise * (1f - fall);
                float droop = Mathf.Lerp(slump * (1f - 0.7f * up), 1.25f, fall);   // 0＝まっすぐ、1＝脱力、1.25＝力尽きた
                bodyOff = new Vector3(0f, -0.03f * droop + 0.01f * up, 0f);
                headOff = new Vector3(actDir * 0.03f * droop, -0.07f * droop + 0.012f * Sway(time - 2.3f), 0f);
                headRot = nod * (20f * droop + 4f * Sway(time - 2.3f));
                shake = 0.006f * up + (time > 1.5f && time < 2f ? 0.008f : 0f);
                eye = Mathf.Lerp(Mathf.Lerp(1f, 0.25f, slump), 1f, raise) * (1f - K(time, 2f, 2.4f));
                // 魔法陣：出かかって、ちらついて、砕ける
                float flicker = time < 1.4f ? 1f : (Mathf.PerlinNoise(time * 22f, 0.3f) > 0.35f + 0.4f * K(time, 1.4f, 2f) ? 1f : 0.15f);
                float ca = time < 2f ? raise * 0.6f * flicker : 0f;
                for (int i = 0; i < actCircle.Count; i++)
                {
                    SpriteRenderer c = actCircle[i];
                    if (c == null) continue;
                    c.color = SkillFx.A(LastCastColor, ca);
                    SkillFx.SetDiameter(c, 1.7f * (0.55f + 0.45f * raise));
                    c.transform.rotation = Quaternion.Euler(0f, 0f, (i % 2 == 0 ? 1f : -1f) * time * (30f + i * 25f));
                }
                if (time >= 2f && !actHit && !drawnByCode)
                {
                    actHit = true;   // 魔法陣が砕ける
                    Vector3 cc = actCircle.Count > 0 && actCircle[0] != null ? actCircle[0].transform.position : transform.position;
                    MistParticles.PlayBurst(cc, new Vector2(1.5f, 1.5f), SkillFx.A(LastCastColor, 0.7f), 18);
                    SkillFx.Burst(cc, 1.2f, 2.2f, SkillFx.A(LastCastColor, 0.5f), 0.25f);
                    CameraShake.Shake(0.06f, 0.12f);
                }
                break;
            }
            case BossDeathAct.LastArrow:
            {
                float kneel = Smooth(K(time, 0f, 0.3f));
                float draw = Smooth(K(time, 0.35f, 0.9f));
                float slump = Smooth(K(time, 1.55f, 1.85f));
                float head = K(time, 1.75f, 2.05f); head *= head;
                bodyOff = new Vector3(-actDir * 0.015f * draw, -0.07f * kneel - 0.02f * slump, 0f);
                bodyRot = -actDir * 6f * draw * (1f - slump) + nod * 4f * slump;
                headOff = new Vector3(-actDir * 0.01f * draw * (1f - head) + actDir * 0.03f * head, 0.01f * draw * (1f - slump) - 0.08f * head + 0.012f * Sway(time - 2.05f), 0f);
                headRot = -nod * 10f * draw * (1f - slump) + nod * (24f * head + 4f * Sway(time - 2.05f));
                // 引き絞ったまま、腕がだんだん震える
                shake = time > 0.7f && time < 1.3f ? Mathf.Lerp(0.004f, 0.016f, K(time, 0.7f, 1.3f)) : 0f;
                eye = (time < 1.3f ? 0.8f + 0.2f * Mathf.Sin(time * 36f) : 0.6f) * (1f - K(time, 1.7f, 2.1f));
                if (drawnByCode) { if (actGlow != null) actGlow.enabled = false; }
                else if (actGlow != null)
                {
                    // 矢じりの星：引くとちらつきながら灯り、放つとか細く昇って、弾けずに消える
                    Vector3 hand = actMainHand != null ? actMainHand.restPosition : weaponBasePos;
                    Vector3 up = new Vector3(actDir * 0.35f, 1f, 0f).normalized;
                    Vector3 tipPos = hand + up * 0.12f;
                    float rise = K(time, 1.3f, 1.95f);
                    actGlow.transform.position = tipPos + up * (1.4f * Smooth(rise));
                    float flick = Mathf.PerlinNoise(time * 20f, 0.7f) > 0.3f ? 1f : 0.35f;
                    float a = time < 1.3f ? draw * K(time, 0.5f, 0.9f) * flick : 0.9f * (1f - rise) * (0.6f + 0.4f * Mathf.Sin(time * 40f));
                    actGlow.color = SkillFx.A(StarColor, Mathf.Clamp01(a));
                    SkillFx.SetDiameter(actGlow, time < 1.3f ? 0.3f + 0.12f * draw : 0.3f * (1f - 0.6f * rise));
                    if (time >= 1.3f && !actHit)
                    {
                        actHit = true;   // 放つ：小さな光の粒だけ（弾けない）
                        for (int m = 0; m < 4; m++) Mote(tipPos + (Vector3)(Random.insideUnitCircle * 0.05f), StarColor, m == 0);
                    }
                    fxTimer -= Time.deltaTime;
                    if (time > 1.3f && rise < 1f && fxTimer <= 0f)
                    {
                        fxTimer = 0.07f;   // 光の尾：ぽつぽつと残る星屑
                        Mote(actGlow.transform.position, SkillFx.A(StarColor, 0.8f * (1f - rise)), false);
                    }
                }
                break;
            }
            case BossDeathAct.PetalFall:
            {
                float hug = Smooth(K(time, 0f, 0.45f));
                float slump = Smooth(K(time, 1.4f, 1.75f));
                float head = K(time, 1.75f, 2.05f); head *= head;
                bodyOff = new Vector3(0f, -0.015f * hug - 0.03f * slump, 0f);
                bodyRot = nod * 3f * hug;
                headOff = new Vector3(actDir * (0.01f * hug + 0.025f * head), -0.025f * hug - 0.07f * head + 0.012f * Sway(time - 2.05f), 0f);
                headRot = nod * (10f * hug + 18f * head + 4f * Sway(time - 2.05f));
                shake = time > 0.5f && time < 1.4f ? 0.005f : 0f;
                eye = (1f - 0.35f * K(time, 0.45f, 1.3f)) * (1f - K(time, 1.7f, 2.1f));
                // 本から花びらと葉が散る（だんだん少なく）
                float scatter = K(time, 0.4f, 0.55f) * (1f - K(time, 1.1f, 1.5f));
                fxTimer -= Time.deltaTime;
                if (scatter > 0.05f && fxTimer <= 0f)
                {
                    fxTimer = Mathf.Lerp(0.16f, 0.05f, scatter);
                    Vector3 at = bookRest + new Vector3(Random.Range(-0.08f, 0.08f), Random.Range(0f, 0.08f), 0f);
                    bool petal = Random.value < 0.6f;
                    LeafDrift.Spawn(at, new Vector2(Random.Range(-1f, 1f), Random.Range(0.5f, 1.2f)), 1.1f, 1, null, 1.1f, petal ? LeafDrift.Petal : null);
                    if (Random.value < 0.4f) Mote(at, LeafLightColor, false);
                }
                if (actGlow != null)
                {
                    float a = hug * (1f - K(time, 0.7f, 1.45f)) * (0.5f + 0.15f * Mathf.Sin(time * 26f));
                    actGlow.color = SkillFx.A(LeafLightColor, Mathf.Clamp01(a));
                    actGlow.transform.position = bookRest + Vector3.up * 0.02f;
                }
                // 足元の葉の魔法陣：薄く出て、消える
                float ca = 0.4f * Smooth(K(time, 0.45f, 0.8f)) * (1f - Smooth(K(time, 1.1f, 1.6f)));
                for (int i = 0; i < actCircle.Count; i++)
                {
                    SpriteRenderer c = actCircle[i];
                    if (c == null) continue;
                    c.color = SkillFx.A(LeafLightColor, ca);
                    c.transform.rotation = Quaternion.Euler(0f, 0f, (i % 2 == 0 ? 1f : -1f) * time * (20f + i * 15f));
                }
                break;
            }
            case BossDeathAct.VowKneel:
            {
                float lean = Smooth(K(time, 0f, 0.5f));
                float kneel = Smooth(K(time, 0.42f, 0.62f));
                float head = Smooth(K(time, 1.4f, 1.95f));
                bodyOff = new Vector3(actDir * 0.03f * lean, -0.08f * kneel - 0.015f * head, 0f);
                bodyRot = nod * (5f * lean + 3f * head);
                headOff = new Vector3(actDir * 0.025f * head, -0.07f * head + 0.012f * Sway(time - 1.95f), 0f);
                headRot = nod * (20f * head + 4f * Sway(time - 1.95f));
                shake = time > 0.6f && time < 1.4f ? 0.004f : 0f;
                eye = (time > 0.5f ? 0.75f + 0.25f * Mathf.Sin(time * 30f) : 1f) * (1f - K(time, 1.4f, 2f));
                if (time >= 0.5f && !actHit)
                {
                    actHit = true;   // 突き立った瞬間
                    CameraShake.Shake(0.1f, 0.15f);
                    MistParticles.PlayBurst(new Vector3(plantCenter.x, groundY, 0f), new Vector2(0.6f, 0.15f), DustColor, 10);
                }
                // 剣から光が抜けて、葉になって散る
                Vector3 sc = SwordCenter();
                float drain = K(time, 0.6f, 0.75f) * (1f - K(time, 1.5f, 1.9f));
                if (actGlow != null)
                {
                    actGlow.transform.position = sc;
                    actGlow.color = SkillFx.A(vowColor, Mathf.Clamp01(0.55f * drain * (0.7f + 0.3f * Mathf.Sin(time * 22f))));
                    SkillFx.SetDiameter(actGlow, Mathf.Max(0.2f, weaponLength * 0.9f) * (1f - 0.4f * K(time, 0.75f, 1.9f)));
                }
                fxTimer -= Time.deltaTime;
                if (drain > 0.05f && fxTimer <= 0f)
                {
                    fxTimer = 0.07f;
                    Vector3 at = sc + new Vector3(Random.Range(-0.05f, 0.05f), Random.Range(-weaponLength * 0.35f, weaponLength * 0.35f), 0f);
                    LeafDrift.Spawn(at, new Vector2(Random.Range(-0.6f, 0.6f), 1f), 1.2f, 1, vowColor, 1.1f, LeafDrift.PaleLeaf);
                    if (Random.value < 0.5f) Mote(at, vowColor, Random.value < 0.3f);
                }
                break;
            }
            case BossDeathAct.LastCall:
            {
                // 斧を突き立てて片膝（0.35〜0.55）→ 角笛を口へ（0.55〜0.8）→ か細い音（0.85）→ 角笛が落ちる（1.4）
                //   → 斧にすがって立とうとする（1.5〜1.85）→ 斧が倒れる（1.95）→ 両膝・頭を垂れる（2.0〜2.6）
                float kneel = Smooth(K(time, 0.35f, 0.55f));
                float lift = Smooth(K(time, 0.55f, 0.8f)) * (1f - Smooth(K(time, 1.35f, 1.5f)));
                float strive = Smooth(K(time, 1.5f, 1.85f)) * (1f - Smooth(K(time, 1.95f, 2.1f)));
                float down = Smooth(K(time, 2.0f, 2.3f));
                float bow = Smooth(K(time, 2.2f, 2.6f));
                bodyOff = new Vector3(actDir * (0.02f * kneel + 0.03f * down), -0.08f * kneel + 0.04f * strive - 0.06f * down, 0f);
                bodyRot = nod * (4f * kneel - 3f * lift + 6f * strive + 10f * down + 4f * bow);
                headOff = new Vector3(actDir * 0.03f * bow, -0.05f * bow + 0.01f * Sway(time - 2.6f), 0f);
                headRot = -nod * 14f * lift + nod * (22f * bow + 3f * Sway(time - 2.6f));
                shake = (time > 1.5f && time < 1.95f) ? 0.006f : 0f;   // 斧にすがって震える
                eye = 1f - K(time, 2.2f, 2.6f);
                if (time >= 0.5f && !actHit)
                {
                    actHit = true;   // 斧を突き立てた（重い音・土ぼこり）
                    CameraShake.Shake(0.1f, 0.15f);
                    Sound.Play(Sound.MeleeSwing, 0.5f, null, 0.05f);
                    MistParticles.PlayBurst(new Vector3(plantCenter.x, groundY, 0f), new Vector2(0.6f, 0.15f), DustColor, 10);
                }
                if (time >= 0.85f && time - Time.deltaTime < 0.85f)
                {
                    // か細い角笛：仲間の所に金の光が一瞬ともって消える
                    Sound.PlayFirst("allout_horn_short", Sound.Release, 0.22f);
                    foreach (EnemyController e in FindObjectsByType<EnemyController>(FindObjectsSortMode.None))
                    {
                        if (e == null || e.IsDeadNow || e.isObjective || e.gameObject == gameObject) continue;
                        if (Vector2.Distance(e.transform.position, transform.position) > 7f) continue;
                        SkillFx.Burst(e.transform.position + Vector3.up * 0.3f, 0.15f, 0.5f, SkillFx.A(HornGold, 0.7f), 0.6f, SkillFx.Glow);
                    }
                    if (hornBell != null) SkillFx.Burst(hornBell.transform.position, 0.1f, 0.6f, SkillFx.A(HornGold, 0.5f), 0.5f, SkillFx.Ring);
                }
                // 角笛：手に付いていく → 落ちて転がる → 消える
                if (hornBody != null && hornBell != null)
                {
                    Falling off = null;
                    foreach (Falling hh in actHands) if (hh != actMainHand && hh.renderer != null) { off = hh; break; }
                    if (time < 1.4f)
                    {
                        if (off != null) hornAt = off.renderer.bounds.center + new Vector3(actDir * 0.05f, 0.02f, 0f);
                    }
                    else
                    {
                        if (!hornDropped) { hornDropped = true; hornVel = new Vector3(-actDir * 0.4f, 0.5f, 0f); hornSpin = -actDir * 400f; }
                        hornVel.y -= 4f * Time.deltaTime;
                        hornAt += hornVel * Time.deltaTime;
                        if (hornAt.y < groundY + 0.03f)
                        {
                            if (hornVel.y < -0.3f) Sound.Play(Sound.BulletFall, 0.4f, null, 0.05f);
                            hornAt.y = groundY + 0.03f; hornVel.y = Mathf.Abs(hornVel.y) * 0.25f; hornVel.x *= 0.85f; hornSpin *= 0.6f;
                        }
                    }
                    float ha = Smooth(K(time, 0.4f, 0.55f)) * (1f - K(time, 2.5f, 2.85f));
                    float ang = time < 1.4f ? actDir * (30f + 50f * lift) : hornBody.transform.eulerAngles.z + hornSpin * Time.deltaTime;
                    hornBody.transform.position = hornAt;
                    hornBody.transform.rotation = Quaternion.Euler(0f, 0f, ang);
                    Vector2 n = hornBody.sprite != null ? (Vector2)hornBody.sprite.bounds.size : Vector2.one;
                    hornBody.transform.localScale = new Vector3(0.2f / n.x, 0.06f / n.y, 1f);
                    hornBody.color = SkillFx.A(HornGold, ha);
                    Vector3 bell = hornAt + hornBody.transform.right * 0.1f;
                    hornBell.transform.position = bell;
                    hornBell.color = SkillFx.A(Color.Lerp(HornGold, Color.white, 0.3f), ha * 0.9f);
                }
                break;
            }
            case BossDeathAct.WindDown:
            {
                // ぎくしゃく遅くなる（0〜0.9）→ 炉の火が消える（0.9〜1.05）→ 腕が垂れて前へ傾く（1.05〜1.7）→ 蒸気が抜ける（1.7〜2.3）
                float slow = 1f - K(time, 0f, 0.9f);
                float step = Mathf.Floor(time * Mathf.Lerp(3f, 12f, slow));   // 動きがかくかく止まる
                float jerk = time < 0.9f ? Mathf.Sin(step * 2.3f) * slow : 0f;
                float lean = Smooth(K(time, 1.05f, 1.7f));
                float sag = Smooth(K(time, 1.7f, 2.2f));
                bodyOff = new Vector3(actDir * (0.04f * lean + 0.02f * sag), -0.02f * lean - 0.04f * sag, 0f);
                bodyRot = nod * (3f * jerk + 12f * lean + 4f * sag);
                headOff = new Vector3(actDir * 0.02f * lean, -0.04f * lean - 0.02f * sag, 0f);
                headRot = nod * (6f * jerk + 16f * lean) + 3f * jerk;
                shake = time < 0.9f ? 0.006f * slow : 0f;
                eye = 1f - K(time, 0.85f, 1.05f);
                float fire = time < 0.9f ? 0.65f * (0.6f + 0.4f * Mathf.Abs(Mathf.Sin(time * 18f * slow + 1f))) : 0.65f * (1f - K(time, 0.9f, 1.05f));
                if (actGlow != null)
                {
                    actGlow.transform.position = furnaceAt + bodyOff;
                    actGlow.color = SkillFx.A(new Color(1f, 0.5f, 0.18f, 1f), Mathf.Clamp01(fire));
                }
                if (time >= 0.97f && !actHit)
                {
                    actHit = true;   // 炉の火が消える：黒い煙がぽっ
                    Sound.Play(Sound.BulletFall, 0.5f, null, 0.05f);
                    for (int i = 0; i < 6; i++) Mote(furnaceAt + new Vector3(Random.Range(-0.1f, 0.1f), Random.Range(0f, 0.1f), 0f), new Color(0.18f, 0.16f, 0.15f, 0.8f), false);
                }
                fxTimer -= Time.deltaTime;
                if (fxTimer <= 0f)
                {
                    fxTimer = 0.05f;
                    if (time < 0.9f && Random.value < 0.4f * slow)   // ゆるむゼンマイのきしみ：小さな火花
                        SkillParticles.Burst(furnaceAt + new Vector3(Random.Range(-0.25f, 0.25f), 0.2f, 0f), new Color(1f, 0.78f, 0.35f, 0.95f), 1, 1f, 0.2f, 0.04f, 3f);
                    if (time > 1.7f && time < 2.35f)   // 蒸気がぷしゅうと抜ける
                        Mote(furnaceAt + bodyOff + new Vector3(Random.Range(-0.3f, 0.3f), Random.Range(0.1f, 0.35f), 0f), new Color(0.92f, 0.94f, 0.97f, 0.6f), Random.value < 0.5f);
                }
                if (time >= 1.7f && time - Time.deltaTime < 1.7f) Sound.PlayFirst("quench_hiss", Sound.EnemySkill, 0.6f, null, 0.05f);
                break;
            }
            case BossDeathAct.Cool:
            {
                // 輪刃を床に立てて片膝（0.42〜0.62）→ 赤熱が抜けて冷める（0.6〜1.5）→ 頭が垂れる（1.2〜1.6）→ 手が離れる（1.65）→ 前のめりに倒れる（1.85〜2.3）
                float lean = Smooth(K(time, 0f, 0.5f));
                float kneel = Smooth(K(time, 0.42f, 0.62f));
                float head = Smooth(K(time, 1.2f, 1.6f));
                float fall = K(time, 1.85f, 2.3f); fall *= fall;
                bodyOff = new Vector3(actDir * (0.03f * lean + 0.08f * fall), -0.08f * kneel - 0.015f * head - 0.06f * fall, 0f);
                bodyRot = nod * (5f * lean + 3f * head + 22f * fall);
                headOff = new Vector3(actDir * (0.025f * head + 0.05f * fall), -0.07f * head - 0.03f * fall + 0.012f * Sway(time - 2.3f), 0f);
                headRot = nod * (20f * head + 10f * fall + 4f * Sway(time - 2.3f));
                shake = time > 0.6f && time < 1.2f ? 0.004f : 0f;
                eye = (time > 0.5f ? 0.75f + 0.25f * Mathf.Sin(time * 30f) : 1f) * (1f - K(time, 1.3f, 1.9f));
                if (time >= 0.5f && !actHit)
                {
                    actHit = true;   // 床に立てた瞬間（金物の音・土ぼこり）
                    CameraShake.Shake(0.1f, 0.15f);
                    Sound.Play(Sound.MeleeSwing, 0.5f, null, 0.05f);
                    MistParticles.PlayBurst(new Vector3(plantCenter.x, groundY, 0f), new Vector2(0.6f, 0.15f), DustColor, 10);
                    SkillParticles.Burst(new Vector3(plantCenter.x, groundY, 0f), new Color(1f, 0.78f, 0.35f, 0.95f), 8, 2.2f, 0.3f, 0.05f, 4f);
                }
                // 赤熱 → 黒く冷める（輪刃の色と、まわりの光）
                Vector3 sc = SwordCenter();
                float heat = Smooth(K(time, 0.2f, 0.55f)) * (1f - Smooth(K(time, 0.65f, 1.5f)));
                if (actGlow != null)
                {
                    actGlow.transform.position = sc;
                    actGlow.color = SkillFx.A(new Color(1f, 0.45f, 0.2f, 1f), Mathf.Clamp01(0.6f * heat * (0.8f + 0.2f * Mathf.Sin(time * 26f))));
                    SkillFx.SetDiameter(actGlow, Mathf.Max(0.3f, weaponLength * 1.1f));
                }
                if (actWeapon != null && actWeapon.renderer != null && time < actWeapon.delay)
                {
                    float cold = Smooth(K(time, 0.65f, 1.5f)) * (1f - K(time, 1.55f, 1.7f));
                    Color hot = new Color(1f, 0.62f, 0.45f, 1f), black = new Color(0.42f, 0.42f, 0.46f, 1f);
                    Color wc = Color.Lerp(Color.Lerp(Color.white, hot, heat), black, cold);
                    wc.a = actWeapon.renderer.color.a;
                    actWeapon.renderer.color = wc;
                }
                fxTimer -= Time.deltaTime;
                if (time > 0.7f && time < 1.9f && fxTimer <= 0f)
                {
                    fxTimer = 0.08f;   // 細い湯気が昇る
                    Mote(sc + new Vector3(Random.Range(-0.08f, 0.08f), Random.Range(-weaponLength * 0.2f, weaponLength * 0.35f), 0f), new Color(0.9f, 0.92f, 0.95f, 0.55f), Random.value < 0.35f);
                }
                if (time >= 1.7f && time - Time.deltaTime < 1.7f) Sound.Play(Sound.BulletFall, 0.7f, null, 0.05f);   // からから
                break;
            }
            case BossDeathAct.Shoulder:
            {
                // 担ごうと力む（0〜0.45）→ 持ち上がらず震える（〜0.78）→ 落とす → 座り込む（1.0〜1.3）→ 天井を仰ぐ（1.35〜1.6）→ 後ろへ倒れる（1.65〜2.15）
                float lift = Smooth(K(time, 0f, 0.45f)) * (1f - Smooth(K(time, 0.78f, 0.95f)));
                float sit = Smooth(K(time, 1.0f, 1.3f));
                float look = Smooth(K(time, 1.35f, 1.6f));
                float back = K(time, 1.65f, 2.15f); back *= back;
                bodyOff = new Vector3(-actDir * (0.02f * lift + 0.05f * back), 0.01f * lift - 0.12f * sit - 0.05f * back, 0f);
                bodyRot = -nod * (4f * lift + 14f * back) + nod * 5f * sit * (1f - look);
                headOff = new Vector3(-actDir * 0.03f * back, -0.02f * sit * (1f - look) + 0.012f * Sway(time - 2.15f), 0f);
                headRot = nod * 12f * sit * (1f - look) - nod * (22f * look + 10f * back);
                shake = time > 0.4f && time < 0.8f ? Mathf.Lerp(0.008f, 0.028f, K(time, 0.4f, 0.78f)) : 0f;   // 力んで震える
                eye = (time < 0.8f ? 1f : 0.75f) * (1f - K(time, 1.8f, 2.3f));
                if (time >= 0.95f && !actHit)
                {
                    actHit = true;   // 棍が地面に落ちた
                    CameraShake.Shake(0.12f, 0.18f);
                    Sound.PlayFirst("rockfall", Sound.EnemyHit, 0.6f, null, 0.05f);
                    Vector3 w = actWeapon != null && actWeapon.renderer != null ? actWeapon.renderer.bounds.center : new Vector3(transform.position.x + actDir * 0.3f, groundY, 0f);
                    MistParticles.PlayBurst(new Vector3(w.x, groundY, 0f), new Vector2(0.7f, 0.15f), DustColor, 10);
                }
                if (time >= 1.28f && actGlow == null)
                {
                    actGlow = MakeActFx("SitDust", SkillFx.Glow, new Vector3(transform.position.x, groundY, 0f), 0.1f, -1);   // 座り込んだ合図（1 回だけ）
                    MistParticles.PlayBurst(new Vector3(transform.position.x, groundY, 0f), new Vector2(0.5f, 0.12f), DustColor, 8);
                }
                fxTimer -= Time.deltaTime;
                if (fxTimer <= 0f)
                {
                    fxTimer = 0.06f;
                    // 赤熱が冷めて湯気が昇る（落とした後）
                    if (time > 0.95f && time < 1.8f && actWeapon != null && actWeapon.renderer != null)
                    {
                        Bounds wb = actWeapon.renderer.bounds;
                        Mote(new Vector3(Random.Range(wb.min.x, wb.max.x), wb.center.y, 0f), new Color(0.85f, 0.85f, 0.85f, 0.55f), Random.value < 0.4f);
                    }
                    // 天井を仰ぐと、小石がぱらぱら
                    if (time > 1.4f && time < 2.3f)
                        SkillParticles.Burst(new Vector3(transform.position.x + Random.Range(-0.8f, 0.8f), groundY + 1.8f, 0f), new Color(0.45f, 0.36f, 0.28f, 0.95f), 1, 0.2f, 0.55f, Random.Range(0.04f, 0.07f), 8f);
                }
                break;
            }
            case BossDeathAct.Unravel:
            {
                float lower = Smooth(K(time, 0f, 0.45f));
                float head = Smooth(K(time, 0.1f, 0.6f));
                bodyOff = new Vector3(0f, -0.015f * lower, 0f);
                headOff = new Vector3(actDir * 0.015f * head, -0.04f * head, 0f);
                headRot = nod * 16f * head;
                eye = (1f - 0.4f * head) * (1f - K(time, 1.2f, 1.7f));
                // 足元から上へ、部品ごとにほどけていく。ほどける所から金の粒が昇る
                fxTimer -= Time.deltaTime;
                bool emit = fxTimer <= 0f;
                if (emit) fxTimer = 0.05f;
                foreach (Falling f in actParts)
                {
                    if (f.renderer == null) continue;
                    float h = Mathf.Clamp01((f.renderer.bounds.center.y - unravelBottom) / (unravelTop - unravelBottom));
                    float a0 = 0.45f + h * 0.95f;
                    float pr = K(time, a0, a0 + 0.5f);
                    if (f.renderer.sharedMaterial != null && f.renderer.sharedMaterial.HasProperty(DissolveId)) SetDissolve(f.renderer, pr);
                    else { Color c = f.renderer.color; c.a = 1f - pr; f.renderer.color = c; }
                    if (emit && pr > 0f && pr < 1f && Random.value < 0.5f)
                    {
                        Bounds b = f.renderer.bounds;
                        float y = Mathf.Lerp(b.min.y, b.max.y, pr);
                        for (int m = 0; m < 2; m++)
                            Mote(new Vector3(Random.Range(b.min.x, b.max.x), y, 0f), UnravelColor, Random.value < 0.3f);
                    }
                }
                break;
            }
        }

        // ─── 部品に当てはめる ───
        foreach (Falling f in actParts)
        {
            if (f.renderer == null) continue;
            Vector3 off = Vector3.zero;
            float rot = 0f;
            bool shakes = true;
            switch (f.role)
            {
                case EnemyPartsVisual.Role.Hand: off = HandOffset(f); break;
                case EnemyPartsVisual.Role.Arm: off = bodyOff + (f.pair != null ? HandOffset(f.pair) * 0.45f : Vector3.zero); break;
                case EnemyPartsVisual.Role.Shoulder: off = bodyOff + (f.pair != null ? HandOffset(f.pair) * 0.12f : Vector3.zero); break;
                case EnemyPartsVisual.Role.Head: off = bodyOff + headOff; rot = headRot; break;
                case EnemyPartsVisual.Role.LegFront:
                case EnemyPartsVisual.Role.LegHind: shakes = false; break;
                case EnemyPartsVisual.Role.Body: off = bodyOff; rot = bodyRot; break;
                default: off = bodyOff; break;
            }
            if (shakes && shake > 0f) off += (Vector3)(Random.insideUnitCircle * shake);
            f.restPosition = f.actBase + off;
            Transform tr = f.renderer.transform;
            tr.position = f.restPosition;
            tr.rotation = Quaternion.Euler(0f, 0f, f.actBaseAngle + rot);
        }

        // 目は頭についていく
        if (actHead != null && actHead.renderer != null)
        {
            Vector3 d = actHead.renderer.transform.position - actHead.actBase;
            for (int i = 0; i < eyes.Count; i++)
                if (eyes[i] != null) eyes[i].transform.position = eyeBasePos[i] + d;
        }
        SetEyeAlpha(Mathf.Clamp01(eye));

        UpdateActWeapon();
    }

    // ★ 2026-12-19 立ち上って消える小さな光の粒（ドット 1 つ分。glow＝少し大きくぼんやり光る）
    void Mote(Vector3 at, Color color, bool glow)
    {
        SpriteRenderer s = glow
            ? SkillFx.Make("Mote", SkillFx.Glow, at, Random.Range(0.08f, 0.12f), SkillFx.A(color, color.a * 0.7f), "Effect", 6)
            : SkillFx.Make("Mote", SkillFx.Square, at, Random.Range(0.03f, 0.05f), color, "Effect", 7);
        if (s != null) s.gameObject.AddComponent<RisingSpark>();
    }

    // 手の動き（元の位置からのずれ）
    Vector3 HandOffset(Falling h)
    {
        bool main = h == actMainHand;
        switch (act)
        {
            case BossDeathAct.SpearDrop:
            {
                // 持ち手：頭の後ろへ振りかぶる → 力が抜けて、がくんと垂れる。反対の手：前へ出してつり合いを取る → 少し遅れて垂れる
                float raise = Smooth(K(time, 0f, 0.4f));
                float t0 = main ? 0.8f : 0.9f;
                float drop = K(time, t0, t0 + 0.25f); drop *= drop;
                Vector3 up = main ? new Vector3(-actDir * 0.1f, 0.42f, 0f) : new Vector3(actDir * 0.08f, 0.06f, 0f);
                float s = Sway(time - t0 - 0.25f);
                Vector3 limp = new Vector3(0.035f * s, -0.1f + 0.03f * Mathf.Abs(s), 0f);
                return Vector3.Lerp(up * raise, limp, drop);
            }
            case BossDeathAct.Prayer:
            {
                float join = Smooth(K(time, 0f, 0.45f));
                float drop = K(time, 1f, 1.35f); drop *= drop;
                Vector3 together = prayPoint + new Vector3(h.side * 0.03f, 0f, 0f) - h.actBase;
                float s = Sway(time - 1.35f);
                Vector3 limp = new Vector3(h.side * 0.02f + 0.03f * s, -0.1f + 0.025f * Mathf.Abs(s), 0f);
                return Vector3.Lerp(together * join, limp, drop);
            }
            case BossDeathAct.SwordPlant:
            {
                if (actWeapon == null || actWeapon.renderer == null)
                    return new Vector3(-h.side * 0.05f, -0.04f, 0f) * Smooth(K(time, 0f, 0.5f));
                // 柄（剣の上の端）を両手で握る
                Vector3 hilt = SwordCenter() + Vector3.up * weaponLength * 0.4f + new Vector3(h.side * 0.035f, 0f, 0f);
                return (hilt - h.actBase) * Smooth(K(time, 0f, 0.3f));
            }
            case BossDeathAct.LastCast:
            {
                float slump = K(time, 0f, 0.35f); slump *= slump;
                float fall = K(time, 2f, 2.3f); fall *= fall;
                Vector3 limp = new Vector3(h.side * 0.01f, -0.1f, 0f);
                // 重い腕を、やっと挙げる（左右で少しずれる）
                float r = Smooth(K(time, 0.8f + (h.side > 0f ? 0f : 0.12f), 1.6f));
                Vector3 up = new Vector3(h.side * 0.1f, 0.5f, 0f);
                float s = Sway(time - 2.3f);
                Vector3 dead = new Vector3(h.side * 0.02f + 0.04f * s, -0.13f + 0.03f * Mathf.Abs(s), 0f);
                return Vector3.Lerp(Vector3.Lerp(limp * slump, up, r), dead, fall);
            }
            case BossDeathAct.LastArrow:
            {
                // 持ち手：弓を空へ差し上げる。反対の手：弦を引く（持ち手の下で、震えながら）→ 放つと両手ががくんと垂れる
                float kneel = Smooth(K(time, 0f, 0.3f));
                float draw = Smooth(K(time, 0.35f, 0.9f));
                float t0 = main ? 1.55f : 1.35f;
                float drop = K(time, t0, t0 + 0.25f); drop *= drop;
                Vector3 sink = new Vector3(0f, -0.07f * kneel, 0f);
                Vector3 up = main ? new Vector3(actDir * 0.08f, 0.45f, 0f) : new Vector3(0f, 0.25f, 0f);
                if (!main && actMainHand != null)
                    up = (actMainHand.actBase + new Vector3(actDir * 0.08f, 0.45f, 0f)) - h.actBase + new Vector3(-actDir * 0.06f, -0.14f, 0f);
                float s = Sway(time - t0 - 0.25f);
                Vector3 limp = new Vector3(0.03f * s, -0.12f + 0.03f * Mathf.Abs(s), 0f);
                return Vector3.Lerp(sink + up * draw, limp, drop);
            }
            case BossDeathAct.PetalFall:
            {
                // 両手で本を胸に抱く → 力なく下りる
                float hug = Smooth(K(time, 0f, 0.45f));
                float drop = K(time, main ? 1.4f : 1.5f, main ? 1.7f : 1.8f); drop *= drop;
                Vector3 together = bookRest + new Vector3(h.side * 0.05f, -0.02f, 0f) - h.actBase;
                float s = Sway(time - 1.75f);
                Vector3 limp = new Vector3(h.side * 0.02f + 0.03f * s, -0.11f + 0.025f * Mathf.Abs(s), 0f);
                return Vector3.Lerp(together * hug, limp, drop);
            }
            case BossDeathAct.VowKneel:
            {
                if (actWeapon == null || actWeapon.renderer == null)
                    return new Vector3(-h.side * 0.05f, -0.08f, 0f) * Smooth(K(time, 0f, 0.5f));
                // 柄を両手で握って片膝 → 頭が垂れた後、手が離れて垂れる
                Vector3 hilt = SwordCenter() + Vector3.up * weaponLength * 0.4f + new Vector3(h.side * 0.035f, 0f, 0f);
                Vector3 grip = (hilt - h.actBase) * Smooth(K(time, 0f, 0.3f));
                float t0 = main ? 2.0f : 1.9f;
                float drop = K(time, t0, t0 + 0.25f); drop *= drop;
                float s = Sway(time - t0 - 0.25f);
                Vector3 limp = new Vector3(h.side * 0.02f + 0.03f * s, -0.16f + 0.03f * Mathf.Abs(s), 0f);
                return Vector3.Lerp(grip, limp, drop);
            }
            case BossDeathAct.LastCall:
            {
                if (actWeapon == null || actWeapon.renderer == null)
                    return new Vector3(-h.side * 0.05f, -0.08f, 0f) * Smooth(K(time, 0f, 0.5f));
                Vector3 top = SwordCenter() + Vector3.up * weaponLength * 0.38f + new Vector3(-actDir * 0.04f + h.side * 0.03f, 0f, 0f);
                Vector3 grip = (top - h.actBase) * Smooth(K(time, 0f, 0.3f));
                float fall = Smooth(K(time, 2.0f, 2.3f));
                float drop;
                if (main)
                {
                    // 利き手：斧を握ったまま → 斧が倒れると、だらりと膝へ
                    drop = K(time, 1.92f, 2.1f); drop *= drop;
                }
                else
                {
                    // 反対の手：角笛を口へ → 落とす → 斧へ（すがる）→ 離れる
                    Vector3 mouth = actHead != null && actHead.renderer != null
                        ? actHead.renderer.bounds.center + new Vector3(actDir * 0.08f, -0.05f, 0f) - h.actBase : new Vector3(0f, 0.25f, 0f);
                    Vector3 hip = new Vector3(-actDir * 0.08f, -0.06f, 0f);
                    float toMouth = Smooth(K(time, 0.55f, 0.8f)) * (1f - Smooth(K(time, 1.35f, 1.5f)));
                    float toAxe = Smooth(K(time, 1.5f, 1.7f));
                    Vector3 held = Vector3.Lerp(Vector3.Lerp(hip * Smooth(K(time, 0f, 0.4f)), mouth, toMouth), grip, toAxe);
                    drop = K(time, 1.92f, 2.1f); drop *= drop;
                    grip = held;
                }
                float s = Sway(time - 2.1f);
                Vector3 limp = new Vector3(h.side * 0.02f + 0.03f * s + actDir * 0.06f * fall, -0.15f + 0.03f * Mathf.Abs(s) - 0.04f * fall, 0f);
                return Vector3.Lerp(grip, limp, drop);
            }
            case BossDeathAct.WindDown:
            {
                // ぎくしゃく震えて → 炉が消えると、腕がだらりと垂れる
                float slow = 1f - K(time, 0f, 0.9f);
                float jerk = time < 0.9f ? Mathf.Sin(Mathf.Floor(time * Mathf.Lerp(3f, 12f, slow)) * 2.3f + h.side) * slow : 0f;
                float drop = K(time, main ? 1.0f : 1.08f, main ? 1.3f : 1.38f); drop *= drop;
                float s = Sway(time - 1.35f);
                Vector3 jit = new Vector3(0.01f * jerk, 0.015f * jerk, 0f);
                Vector3 limp = new Vector3(h.side * 0.01f + 0.03f * s + actDir * 0.03f, -0.13f + 0.03f * Mathf.Abs(s), 0f);
                return Vector3.Lerp(jit, limp, drop);
            }
            case BossDeathAct.Cool:
            {
                if (actWeapon == null || actWeapon.renderer == null)
                    return new Vector3(-h.side * 0.05f, -0.08f, 0f) * Smooth(K(time, 0f, 0.5f));
                // 輪刃の上を両手で押さえて片膝 → 手が離れて垂れる → 前のめりに倒れると手も前へ
                Vector3 top = SwordCenter() + Vector3.up * weaponLength * 0.42f + new Vector3(-actDir * 0.06f + h.side * 0.04f, 0f, 0f);
                Vector3 grip = (top - h.actBase) * Smooth(K(time, 0f, 0.3f));
                float t0 = main ? 1.65f : 1.6f;
                float drop = K(time, t0, t0 + 0.2f); drop *= drop;
                float fall = K(time, 1.85f, 2.3f); fall *= fall;
                float s = Sway(time - t0 - 0.2f);
                Vector3 limp = new Vector3(h.side * 0.02f + 0.03f * s + actDir * 0.1f * fall, -0.16f + 0.03f * Mathf.Abs(s) - 0.04f * fall, 0f);
                return Vector3.Lerp(grip, limp, drop);
            }
            case BossDeathAct.Shoulder:
            {
                // 両手で棍を肩へ担ごうとする → 落とすと手がだらりと膝の上へ（座り込むと一緒に下がる）
                float lift = Smooth(K(time, 0f, 0.45f));
                float drop = K(time, main ? 0.78f : 0.82f, 1.0f); drop *= drop;
                float sit = Smooth(K(time, 1.0f, 1.3f));
                float back = K(time, 1.65f, 2.15f); back *= back;
                Vector3 up = main ? new Vector3(-actDir * 0.06f, 0.24f, 0f) : new Vector3(-actDir * 0.02f, 0.2f, 0f);
                float s = Sway(time - 1.0f);
                Vector3 knee = new Vector3(actDir * 0.05f + 0.02f * s, -0.08f - 0.12f * sit - 0.04f * back, 0f);
                return Vector3.Lerp(up * lift, knee, drop);
            }
            case BossDeathAct.Unravel:
            {
                // 弓を下ろして、腕が少し垂れる
                float lower = Smooth(K(time, 0f, 0.45f));
                return new Vector3(h.side * 0.01f, -0.06f, 0f) * lower;
            }
        }
        return Vector3.zero;
    }

    // 村長の剣：持ち上げて（0〜0.35 秒）、一気に突き立てる（〜0.5 秒）
    Vector3 SwordCenter()
    {
        float lift = Smooth(K(time, 0f, 0.35f));
        float stab = K(time, 0.35f, 0.5f); stab *= stab;
        Vector3 raised = plantCenter + Vector3.up * 0.3f;
        return Vector3.Lerp(Vector3.Lerp(weaponBasePos, raised, lift), plantCenter, stab);
    }

    void UpdateActWeapon()
    {
        if (actWeapon == null || actWeapon.renderer == null || time >= actWeapon.delay) return;
        Transform wt = actWeapon.renderer.transform;
        if (act == BossDeathAct.SpearDrop)
        {
            // 槍は持ち手についていき、投げる向き（プレイヤーの方）へ構える
            float raise = Smooth(K(time, 0f, 0.4f));
            Vector3 hand = actMainHand != null ? actMainHand.restPosition - actMainHand.actBase : Vector3.zero;
            wt.rotation = Quaternion.Slerp(weaponBaseRot, weaponAimRot, raise);
            wt.position = weaponBasePos + hand;
        }
        else if (act == BossDeathAct.LastArrow || act == BossDeathAct.Unravel)
        {
            // 弓は持ち手についていき、空へ（弓長）・足元へ（分身）向く
            float k = act == BossDeathAct.LastArrow ? Smooth(K(time, 0.35f, 0.9f)) : Smooth(K(time, 0f, 0.45f));
            Vector3 hand = actMainHand != null ? actMainHand.restPosition - actMainHand.actBase : Vector3.zero;
            wt.rotation = Quaternion.Slerp(weaponBaseRot, weaponAimRot, k);
            wt.position = weaponBasePos + hand;
        }
        else if (act == BossDeathAct.PetalFall)
        {
            // 本は両手の間へ（胸に抱く）
            float hug = Smooth(K(time, 0f, 0.45f));
            wt.position = Vector3.Lerp(weaponBasePos, bookRest, hug);
        }
        else if (act == BossDeathAct.Shoulder)
        {
            // 持ち手についていき、肩の後ろへ向けて半分だけ持ち上がる（担ぎきれない）
            float k = Smooth(K(time, 0f, 0.45f)) * 0.55f + Mathf.Sin(time * 40f) * 0.03f * K(time, 0.4f, 0.75f);
            Vector3 hand = actMainHand != null ? actMainHand.restPosition - actMainHand.actBase : Vector3.zero;
            wt.rotation = Quaternion.Slerp(weaponBaseRot, weaponAimRot, k);
            wt.position = weaponBasePos + hand;
        }
        else if (PlantsSword)
        {
            wt.rotation = Quaternion.Slerp(weaponBaseRot, weaponAimRot, Smooth(K(time, 0f, 0.3f)));
            // 絵の真ん中が目当ての位置に来るように置く（持ち手の位置が絵の端でも合う）
            wt.position += SwordCenter() - actWeapon.renderer.bounds.center;
        }
        else
        {
            wt.position = weaponBasePos;
        }
        actWeapon.restPosition = wt.position;
    }

    void AddWeapon(SpriteRenderer w, StealResult steal, bool held = false)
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
            held = held,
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
            StolenLoot loot = StolenLoot.FromRenderer(renderer, steal.Rarity, steal.ShowCollected);
            if (steal.weapon != null && Chapter0.IsPlaying) loot.LandOnOrbit(steal.weapon, HomeTutorial.OffFor(steal.weapon));   // ★ 2026-12-26 0 章：その場で輪に加わる
            if (steal.skill != null) Chapter0Tutorial.CatchSkill(steal.skill, loot);   // 0 章②：ボタンの場所へ飛ぶ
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
            bool stowed = f.isWeapon && !f.held && act != BossDeathAct.None;   // ★ 2026-12-25 手に持っていない物（奪った技など）は、落ちる時まで見せない（芝居の間、体に絵が浮いていた）
            if (stowed) f.renderer.forceRenderingOff = time < f.delay;
            if (time < f.delay)
            {
                // ★ 2026-11-18 芝居の間は UpdateAct が置く（ここでは震わせない）
                if (!(f.acted && time < actLen))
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
