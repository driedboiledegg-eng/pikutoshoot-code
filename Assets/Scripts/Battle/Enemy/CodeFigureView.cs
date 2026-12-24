using System.Collections.Generic;
using System.Diagnostics;
using UnityEngine;

// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
// ★ 2026-12-24 コードで描く敵の試し（浅瀬の弓長だけ。docs/WORLD_DECISIONS.md「Unity での試し」）
//
// ・今の部品の絵・目・手に持った弓を隠し（消さない）、HeronFigure が描いた絵を同じ場所に出す
// ・動き・攻撃・当たり判定・スキルは今のまま。今の状態（歩き・弓の引き・跳ぶ・片膝・矢雨・倒れる）を読んで姿勢を決める
// ・デバッグの画面「弓長の見た目」で切り替える（次の戦闘から）：0＝今　1＝小　2＝大　3＝大・元の色
// ・描くのにかかった時間を画面の左上に出す（実機で重さを見るため）
// ・倒れた後も芝居を続けるので、敵の子ではなく別の物として付いて行く
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
[DefaultExecutionOrder(200)]   // EnemyPartsVisual（100）の後
public class CodeFigureView : MonoBehaviour
{
    const string PreviewKey = "CodeFigurePreview";
    static int preview = -1;
    public static int Preview
    {
        get { if (preview < 0) preview = DebugPanel.Enabled ? PlayerPrefs.GetInt(PreviewKey, 0) : 0; return preview; }
        set { preview = value; PlayerPrefs.SetInt(PreviewKey, value); PlayerPrefs.Save(); }
    }

    static readonly Dictionary<EnemyController, CodeFigureView> views = new Dictionary<EnemyController, CodeFigureView>();
    public static CodeFigureView For(EnemyController e) => e != null && views.TryGetValue(e, out CodeFigureView v) ? v : null;

    static readonly int SilhouetteId = Shader.PropertyToID("_Silhouette");
    static readonly int OutlineGlowId = Shader.PropertyToID("_OutlineGlow");
    static readonly int OutlineColorId = Shader.PropertyToID("_OutlineColor");
    static readonly int ShadowColorId = Shader.PropertyToID("_ShadowColor");
    static readonly int LightColorId = Shader.PropertyToID("_LightColor");
    static readonly int FlashId = Shader.PropertyToID("_Flash");
    static readonly int GlitchId = Shader.PropertyToID("_Glitch");

    const float DrawInterval = 1f / 30f;
    const float WeaponDropAt = 1.6f, FadeAt = 2.5f, FadeSeconds = 0.6f;   // 倒れる芝居（EnemyDeathEffect の LastArrow）に合わせる

    EnemyController enemy;
    EnemyVisualController visual;
    EnemyPartsVisual parts;
    SpriteRenderer source;      // 色の付け方・見え方を写す元（今の胴の部品）
    SpriteRenderer body, eye;
    Texture2D texture;
    Sprite sprite;
    readonly HeronFigure figure = new HeronFigure();
    readonly List<Renderer> hidden = new List<Renderer>();
    readonly List<Renderer> weapons = new List<Renderer>();
    readonly List<Renderer> found = new List<Renderer>();
    MaterialPropertyBlock block;
    bool colored;
    float ppu;

    HeronFigure.Pose pose = HeronFigure.Stand;
    float side = 1f;            // +1：絵のまま（左向き）、-1：右向き
    float upper, drawNow, lastDraw, holdUntil, releasedAt = -10f, aim, walk, sway, clock, drawTimer;
    Vector3 lastPosition;
    float speed;
    float deadAt = -1f;
    bool dead, weaponShown;
    float costMs; int cost;
    readonly Stopwatch watch = new Stopwatch();
    GUIStyle label;

    public static void TryAttach(EnemyController e)
    {
        if (Preview == 0 || e == null || For(e) != null) return;
        if (e.gameObject.name.Replace("(Clone)", "").Trim() != "浅瀬の弓長") return;
        EnemyPartsVisual p = e.GetComponent<EnemyPartsVisual>();
        EnemyVisualController v = e.GetComponent<EnemyVisualController>();
        if (p == null || v == null || p.body == null) return;
        CodeFigureView view = new GameObject("CodeFigure_" + e.gameObject.name).AddComponent<CodeFigureView>();
        view.Setup(e, v, p);
        views[e] = view;
    }

    void Setup(EnemyController e, EnemyVisualController v, EnemyPartsVisual p)
    {
        enemy = e; visual = v; parts = p;
        colored = Preview == 3;
        ppu = Preview == 1 ? 64f : 32f;
        block = new MaterialPropertyBlock();
        texture = new Texture2D(HeronFigure.W, HeronFigure.H, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
        Vector2 feet = new Vector2(HeronFigure.CenterX / (float)HeronFigure.W, (HeronFigure.H - HeronFigure.GroundY) / (float)HeronFigure.H);
        sprite = Sprite.Create(texture, new Rect(0, 0, HeronFigure.W, HeronFigure.H), feet, ppu, 0, SpriteMeshType.FullRect);
        body = gameObject.AddComponent<SpriteRenderer>();
        body.sprite = sprite;
        body.enabled = false;
        RenderLayers.Set(body, RenderLayers.Get(p.body));
        body.sortingOrder = p.body.sortingOrder;
        lastPosition = e.transform.position;
    }

    void LateUpdate()
    {
        if (dead) { DeadTick(); return; }
        if (enemy == null) { Destroy(gameObject); return; }
        HideOld();
        float dt = parts.actActive && !parts.actScaled ? Time.unscaledDeltaTime : Time.deltaTime;   // 登場の芝居は止めた時間の中でも動く
        clock += dt;
        UpdatePose(dt);
        Place();
        MirrorLook();
        Redraw(dt, false);
    }

    // ─── 今の絵を隠す（forceRenderingOff なので、ほかのコードが enabled や色を変えても困らない）───
    void HideOld()
    {
        if (source == null) foreach (SpriteRenderer sr in parts.PartsOf(EnemyPartsVisual.Role.Body)) { source = sr; break; }
        foreach (SpriteRenderer sr in parts.Renderers) Hide(sr);
        foreach (SpriteRenderer e in visual.Eyes) Hide(e);
        Hide(visual.MainBody);
        for (int i = 0; i < visual.HeldWeaponCount; i++)
        {
            SpriteRenderer w = visual.GetHeldWeaponRenderer(i);
            if (w == null) continue;
            w.GetComponentsInChildren(true, found);   // 弦（BowString）も
            foreach (Renderer r in found) { Hide(r); if (!weapons.Contains(r)) weapons.Add(r); }
        }
    }
    void Hide(Renderer r)
    {
        if (r == null || r.forceRenderingOff) return;
        r.forceRenderingOff = true;
        hidden.Add(r);
    }

    // ─── 今の状態から姿勢を決める ───
    void UpdatePose(float dt)
    {
        if (dt <= 0f) return;
        Vector3 at = enemy.transform.position;
        float v = (at - lastPosition).magnitude / dt;
        float vx = (at.x - lastPosition.x) / dt;
        lastPosition = at;
        speed = Mathf.Lerp(speed, v, 1f - Mathf.Exp(-8f * dt));

        PlayerController player = PlayerController.Current;
        Vector3 to = player != null ? player.transform.position - at : Vector3.down;
        bool leaping = parts.moveActive && parts.moveOffset.y > 0.02f;
        bool kneeling = parts.moveActive && !leaping && parts.moveScale.y < 0.97f;

        // 弓の引き：登場の芝居 ＞ 矢雨の構え ＞ ふだんの攻撃
        bool volley = parts.PoseNow == EnemyPartsVisual.SkillPose.Volley;
        float pull = parts.actActive && parts.actBowPull >= 0f ? parts.actBowPull
                   : volley ? (parts.PoseReleased ? 0f : Mathf.Clamp01(parts.PoseWind * 1.3f))
                   : visual.GetHeldWeaponDraw(0);
        if (lastDraw > 0.6f && pull <= 0.01f) releasedAt = clock;
        lastDraw = pull;
        if (pull > 0.01f || volley) holdUntil = clock + 0.55f;
        bool aiming = clock < holdUntil;

        if (!leaping && !aiming && Mathf.Abs(to.x) > 0.25f) side = to.x < 0f ? 1f : -1f;
        float want = volley ? -1.2f : Mathf.Clamp(Mathf.Atan2(-to.y, Mathf.Max(0.1f, Mathf.Abs(to.x))), -1.1f, 1.15f);
        if (!aiming || pull > 0.01f) aim = Mathf.Lerp(aim, want, 1f - Mathf.Exp(-10f * dt));
        upper = Mathf.MoveTowards(upper, aiming ? 1f : 0f, dt / 0.18f);
        drawNow = pull;

        HeronFigure.Pose goal;
        if (leaping) goal = HeronFigure.Air;
        else if (kneeling) goal = HeronFigure.Kneel;
        else if (speed > 0.15f) { walk += dt * Mathf.Clamp(speed * 0.55f, 0.3f, 1.1f); goal = HeronFigure.Walk(walk); }
        else goal = aiming ? HeronFigure.Plant : HeronFigure.Stand;
        goal.lean += kneeling ? Mathf.Sin(clock * 11f) * 0.05f : Mathf.Sin(clock * 2f) * 0.018f;   // 息
        pose = HeronFigure.Pose.Lerp(pose, goal, 1f - Mathf.Exp((leaping ? -26f : -14f) * dt));
        pose.jump = leaping ? parts.moveOffset.y * ppu : pose.jump * Mathf.Exp(-30f * dt);

        float swayGoal = Mathf.Clamp(vx * side * 1.2f, -5f, 5f) + (leaping ? 3f : 0f);
        sway = Mathf.Lerp(sway, swayGoal, 1f - Mathf.Exp(-7f * dt));
    }

    HeronFigure.Pose Shown()
    {
        if (upper <= 0f) return pose;
        HeronFigure.Pose bow = HeronFigure.Pose.Lerp(HeronFigure.Aim, HeronFigure.Full, drawNow);
        if (drawNow > 0.9f) bow.dx += Mathf.Sin(clock * 40f) * 0.25f;
        float u = upper * upper * (3f - 2f * upper);
        HeronFigure.Pose p = HeronFigure.Pose.LerpUpper(pose, HeronFigure.Turn(bow, aim), u);
        p.draw = bow.draw * u; p.light = bow.light * u;
        return p;
    }

    void Place()
    {
        // 足元：部品の絵の下のはし。浮く・沈むは登場の芝居の分だけ写す（跳ぶ高さは絵の中で動かす）
        Bounds b = parts.BodyBounds;
        Vector3 off = parts.actActive ? parts.actRootOffset : Vector3.zero;
        transform.position = new Vector3(enemy.transform.position.x + off.x, b.min.y + off.y, enemy.transform.position.z);
        transform.localScale = new Vector3(side, 1f, 1f);
    }

    // 魔物化の色・点滅・薄さを、今の部品から写す
    void MirrorLook()
    {
        if (source == null) { body.enabled = false; return; }
        body.enabled = source.enabled && source.gameObject.activeInHierarchy;
        body.sharedMaterial = source.sharedMaterial;
        Color c = Color.white; c.a = source.color.a;
        body.color = c;

        source.GetPropertyBlock(block);
        float silhouette = block.GetFloat(SilhouetteId), flash = block.GetFloat(FlashId), glow = block.GetFloat(OutlineGlowId), glitch = block.GetFloat(GlitchId);
        Color outline = block.GetColor(OutlineColorId), shadow = block.GetColor(ShadowColorId), light = block.GetColor(LightColorId);
        if (colored) { silhouette = 0f; outline.a = 0f; }
        body.GetPropertyBlock(block);
        block.SetFloat(SilhouetteId, silhouette); block.SetFloat(FlashId, flash); block.SetFloat(OutlineGlowId, glow); block.SetFloat(GlitchId, glitch);
        block.SetColor(OutlineColorId, outline); block.SetColor(ShadowColorId, shadow); block.SetColor(LightColorId, light);
        body.SetPropertyBlock(block);

        // 赤い目は 1 つ（横向きなので）
        SpriteRenderer from = visual.Eyes.Count > 0 ? visual.Eyes[0] : null;
        if (from == null) return;
        if (eye == null)
        {
            eye = new GameObject("Eye").AddComponent<SpriteRenderer>();
            eye.transform.SetParent(transform, false);
            eye.sprite = from.sprite; eye.sharedMaterial = from.sharedMaterial;
            RenderLayers.Set(eye, RenderLayers.Get(body));
            eye.sortingOrder = body.sortingOrder + 1;
            Vector3 s = from.transform.lossyScale;
            eye.transform.localScale = new Vector3(Mathf.Abs(s.x), Mathf.Abs(s.y), 1f);
        }
        eye.enabled = !colored && body.enabled && from.enabled;
        eye.color = from.color;
    }

    void Redraw(float dt, bool bare)
    {
        drawTimer -= dt;
        if (drawTimer > 0f) return;
        drawTimer = DrawInterval;
        watch.Restart();
        float r = clock - releasedAt;
        float peek = !bare && r >= 0f && r < 0.6f ? Mathf.Pow(Mathf.Sin(r / 0.6f * Mathf.PI), 0.6f) : 0f;   // 放った直後だけ手がのぞく
        figure.Draw(bare ? pose : Shown(), sway + Mathf.Sin(clock * 1.6f) * 0.8f, peek, bare);
        texture.LoadRawTextureData(figure.Pixels);
        texture.Apply(false);
        watch.Stop();
        costMs += ((float)watch.Elapsed.TotalMilliseconds - costMs) / Mathf.Min(++cost, 60);
        if (eye != null)
            eye.transform.localPosition = new Vector3((float)(figure.Eye.x - HeronFigure.CenterX) / ppu, (float)(HeronFigure.GroundY - figure.Eye.y) / ppu, 0f);
    }

    // ─── 倒れる（EnemyVisualController.PlayDeathEffect が呼ぶ）───
    public void OnBossDeath()
    {
        if (dead) return;
        dead = true;
        deadAt = Time.time;
        if (enemy != null) views.Remove(enemy);
        PlayerController player = PlayerController.Current;
        if (player != null) side = player.transform.position.x < transform.position.x ? 1f : -1f;
        transform.localScale = new Vector3(side, 1f, 1f);
        block.Clear();
        body.GetPropertyBlock(block);
        block.SetFloat(FlashId, 0f);
        body.SetPropertyBlock(block);
    }

    void DeadTick()
    {
        float t = Time.time - deadAt;
        clock += Time.deltaTime;
        pose = HeronFigure.Death(t);
        if (t > 0.9f && t < 1.45f) pose.dx += Mathf.Sin(clock * 40f) * 0.8f;   // 腕が震える
        if (!weaponShown && t >= WeaponDropAt)
        {
            // ここからは、落ちて奪われる本物の弓を見せる
            weaponShown = true;
            foreach (Renderer r in weapons) if (r != null) r.forceRenderingOff = false;
        }
        if (weaponShown) pose.drop = 1;
        sway = Mathf.Lerp(sway, 0f, 1f - Mathf.Exp(-5f * Time.deltaTime));
        Redraw(Time.deltaTime, true);
        float a = 1f - Mathf.Clamp01((t - FadeAt) / FadeSeconds);
        Color c = body.color; c.a = a; body.color = c;
        if (eye != null) { Color ec = eye.color; ec.a = Mathf.Min(ec.a, 1f - Mathf.Clamp01((t - 2.1f) / 0.3f)); eye.color = ec; }
        if (a <= 0f) Destroy(gameObject);
    }

    void OnGUI()
    {
        if (label == null) label = new GUIStyle(GUI.skin.label) { fontSize = Mathf.RoundToInt(Screen.height * 0.014f) };
        GUI.Label(new Rect(Screen.width * 0.03f, Screen.height * 0.2f, Screen.width, Screen.height * 0.04f), $"弓長の絵 {costMs:0.0}ms", label);
    }

    void OnDestroy()
    {
        if (!ReferenceEquals(enemy, null) && views.TryGetValue(enemy, out CodeFigureView v) && ReferenceEquals(v, this)) views.Remove(enemy);
        foreach (Renderer r in hidden) if (r != null && !dead) r.forceRenderingOff = false;
        if (sprite != null) Destroy(sprite);
        if (texture != null) Destroy(texture);
    }
}
