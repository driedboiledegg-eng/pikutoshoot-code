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
// どれも、持っていた武器はその場に落ち、少しして消える。
//
// 破片は、敵の絵を横×縦のマス目で切り分けて作るので、どんな見た目・大きさの敵にも使える。
// 破片も体と同じ見た目（魔物化・輪郭）のまま飛ぶ。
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

    public void Init(EnemyVisualSettings s, EnemyDeathStyle deathStyle, SpriteRenderer bodyRenderer,
                     List<SpriteRenderer> eyeRenderers, List<SpriteRenderer> weaponRenderers,
                     List<StealResult> weaponSteals = null)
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

        for (int i = 0; i < weaponRenderers.Count; i++)
        {
            SpriteRenderer w = weaponRenderers[i];
            if (w == null) continue;
            StealResult steal = weaponSteals != null && i < weaponSteals.Count ? weaponSteals[i] : null;

            // ★ 奪えた武器：その場で光って浮かび、プレイヤーへ飛ぶ（StolenLoot に引き渡す）
            if (steal != null && steal.success)
                StolenLoot.FromRenderer(w, steal.Rarity, steal.ShowCollected);
            else
                AddWeapon(w);   // 奪えなかった武器：落ちて、ひびが入って崩れる
        }

        float debrisEnd = settings.debrisLinger + 1.2f;
        switch (style)
        {
            case EnemyDeathStyle.Mist:
                PlayMistBurst(1f);
                if (settings.mistDebrisCount > 0)
                    CreateDebris(settings.mistDebrisGrid, settings.mistDebrisCount, DebrisMode.Burst);
                endTime = Mathf.Max(settings.dissolveDuration + settings.eyeLinger + 0.2f,
                                    settings.mistDebrisCount > 0 ? debrisEnd : 0f);
                break;

            case EnemyDeathStyle.Shatter:
                // 体は消して、全体を塊に割る。霧は控えめに
                PlayMistBurst(0.4f);
                CreateDebris(settings.shatterGrid, int.MaxValue, DebrisMode.Burst);
                if (body != null) body.enabled = false;
                endTime = debrisEnd;
                break;

            default: // Collapse：大きな塊に割って、下の段から順に崩れ落ちる。霧は足元に少しだけ
                PlayMistBurst(0.3f);
                CreateDebris(settings.collapseGrid, int.MaxValue, DebrisMode.Avalanche);
                if (body != null) body.enabled = false;
                endTime = Mathf.Max(1, settings.collapseGrid.y) * settings.collapseStagger + 0.25f + debrisEnd;
                break;
        }
        // 奪えなかった武器が落ちて（最大1秒ほど）崩れ終わるまで待つ
        endTime = Mathf.Max(endTime, 1f + settings.stealFailBreakTime + BreakDuration + 0.1f);
    }

    void OnDestroy()
    {
        foreach (Sprite sprite in createdSprites)
            if (sprite != null) Destroy(sprite);
    }

    void Update()
    {
        time += Time.deltaTime;

        switch (style)
        {
            case EnemyDeathStyle.Mist: UpdateMist(); break;
            default: SetEyeAlpha(0f); break;   // 体ごと割れるので、自動の目はすぐ消す
        }

        UpdateFalling();

        if (time >= endTime) Destroy(gameObject);
    }

    void PlayMistBurst(float amount)
    {
        if (body == null) return;
        Bounds b = body.bounds;
        int count = Mathf.RoundToInt(settings.mistParticlesPerUnit * amount * Mathf.Max(b.size.x * b.size.y, 0.3f));
        if (count > 0) MistParticles.PlayBurst(b.center, b.size, settings.mistColor, count);
    }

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

    void SetEyeAlpha(float alpha)
    {
        for (int i = 0; i < eyes.Count; i++)
        {
            if (eyes[i] == null) continue;
            Color c = eyeBaseColors[i];
            c.a *= alpha;
            eyes[i].color = c;
        }
    }

    // ─── 破片：体の絵を横×縦のマス目で切り分け、maxCount 個まで飛ばす ───
    //   （透明なマスも数に入るので、Mistでは多めに切って何個かを選ぶ）
    //   Burst：体の中心から外へ飛び散る／Avalanche：下の段から順に、真下へなだれ落ちる
    void CreateDebris(Vector2Int grid, int maxCount, DebrisMode mode)
    {
        if (body == null || body.sprite == null) return;

        Sprite source = body.sprite;
        Rect rect = source.rect;
        int cols = Mathf.Max(1, grid.x), rows = Mathf.Max(1, grid.y);
        float cellW = rect.width / cols, cellH = rect.height / rows;

        // 体と同じ見た目（魔物化の強さ・輪郭の色）を破片に引き継ぐ
        MaterialPropertyBlock bodyBlock = new MaterialPropertyBlock();
        body.GetPropertyBlock(bodyBlock);

        Vector3 bodyCenter = body.bounds.center;
        Vector3 scale = body.transform.lossyScale;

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
            if (body.flipX) local.x = -local.x;
            Vector3 world = body.transform.TransformPoint(local);

            GameObject obj = new GameObject("Debris");
            obj.transform.SetParent(transform, false);
            obj.transform.position = world;
            obj.transform.rotation = body.transform.rotation;
            obj.transform.localScale = new Vector3(Mathf.Abs(scale.x), Mathf.Abs(scale.y), 1f);

            SpriteRenderer sr = obj.AddComponent<SpriteRenderer>();
            sr.sprite = piece;
            sr.flipX = body.flipX;
            sr.sharedMaterial = body.sharedMaterial;
            sr.sortingLayerID = body.sortingLayerID;
            sr.sortingOrder = body.sortingOrder + 1;
            sr.SetPropertyBlock(bodyBlock);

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
                    groundY = groundY + rowHeight * (0.4f + 0.35f * cell.y) + Random.Range(-0.04f, 0.04f),
                    spin = Random.Range(-70f, 70f),
                });
                continue;
            }

            // 体の中心から外へ、少し上向きに飛ばす
            Vector2 dir = (Vector2)(world - bodyCenter);
            dir = dir.sqrMagnitude > 0.0001f ? dir.normalized : Random.insideUnitCircle.normalized;
            float force = settings.debrisForce * Random.Range(0.6f, 1.2f);

            falling.Add(new Falling
            {
                renderer = sr,
                restPosition = world,
                velocity = new Vector3(dir.x * force, Mathf.Abs(dir.y) * force * 0.5f + Random.Range(0.6f, 1.3f), 0f),
                groundY = groundY + Random.Range(-0.2f, 0.08f),
                spin = Random.Range(-420f, 420f),
            });
        }
    }

    void AddWeapon(SpriteRenderer w)
    {
        float side = w.transform.position.x >= transform.position.x ? 1f : -1f;
        falling.Add(new Falling
        {
            renderer = w,
            isWeapon = true,
            velocity = new Vector3(side * Random.Range(0.3f, 0.7f), Random.Range(0.8f, 1.3f), 0f),
            groundY = groundY + Random.Range(-0.05f, 0.05f),
            spin = side * Random.Range(-360f, -180f),
            // 地面に横たわる向き
            targetAngle = Random.Range(80f, 100f) * (Random.value < 0.5f ? 1f : -1f)
        });
    }

    // ─── 奪えなかった武器：着地して stealFailBreakTime 経ったら、ひびが入って崩れる ───
    //   小刻みに震えてから、黒い霧の粒を少し散らしながら縮んで消える
    const float BreakDuration = 0.3f;

    void UpdateBrokenWeapon(Falling f)
    {
        float since = time - f.landedTime - settings.stealFailBreakTime;
        Transform t = f.renderer.transform;

        if (since < 0f)
        {
            // 崩れる直前の0.2秒だけ震える（ひびが入る感じ）
            if (since > -0.2f)
                t.position += (Vector3)(Random.insideUnitCircle * 0.015f);
            return;
        }

        if (f.bounces == 0)
        {
            f.bounces = 1;   // 崩れ始めの印として使う
            Bounds b = f.renderer.bounds;
            MistParticles.PlayBurst(b.center, b.size, settings.mistColor, 8);
        }

        float k = Mathf.Clamp01(since / BreakDuration);
        t.localScale = Vector3.Scale(t.localScale, new Vector3(1f, 1f - 0.08f * k, 1f));
        Color c = f.renderer.color;
        c.a = 1f - k;
        f.renderer.color = c;
    }

    // ─── 落ちる物：はね上がって落ち、地面で1回跳ねて止まる ───
    //   武器（奪えなかった物）：横たわって、少しして崩れる
    //   破片：debrisLinger 待ってから、崩れて消える
    void UpdateFalling()
    {
        float dt = Time.deltaTime;

        foreach (Falling f in falling)
        {
            if (f.renderer == null) continue;
            Transform t = f.renderer.transform;

            // ★ Collapse：落ちる順番が来るまで、その場で小刻みに震えて待つ
            if (time < f.delay)
            {
                t.position = f.restPosition + (Vector3)(Random.insideUnitCircle * settings.collapseShake);
                continue;
            }

            if (!f.landed)
            {
                f.velocity.y -= f.gravity * dt;
                t.position += f.velocity * dt;
                t.Rotate(0f, 0f, f.spin * dt);

                if (t.position.y <= f.groundY && f.velocity.y < 0f)
                {
                    t.position = new Vector3(t.position.x, f.groundY, t.position.z);
                    if (f.bounces == 0 && !f.isWeapon)
                    {
                        // 破片は1回だけ小さく跳ねる
                        f.velocity = new Vector3(f.velocity.x * 0.4f, -f.velocity.y * 0.3f, 0f);
                        f.spin *= 0.4f;
                        f.bounces++;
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
                if (f.landed) UpdateBrokenWeapon(f);
            }
            else if (f.landed)
            {
                SetDissolve(f.renderer, Mathf.Clamp01((time - f.landedTime - settings.debrisLinger) / 0.45f));
            }
        }
    }
}
