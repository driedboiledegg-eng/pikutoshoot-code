using System.Collections.Generic;
using System.Diagnostics;
using UnityEngine;

// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
// ★ 2026-12-24 コードで描く人型の敵（浅瀬の弓長・エルフの弓兵。docs/WORLD_DECISIONS.md「Unity での試し」）
//
// ・今の部品の絵・目・手に持った弓を隠し（消さない）、CodeFigure が描いた絵を同じ場所に出す
// ・動き・攻撃・当たり判定・スキルは今のまま。今の状態（歩き・弓の引き・跳ぶ・片膝・矢雨・倒れる）を CodeFigure.Input にして渡す
// ・体は決めの形だけ（間を埋めない）。形が変わった時だけ描き直すので軽い。跳ぶ動き・弾・影はなめらかなまま
// ・歩く時は、出す位置も体のコマに合わせて進める（足がすべって見えない）
// ・外套や蓑を外した姿は出さない（倒れる時も）
// ・デバッグの画面「弓長・弓兵の見た目」で切り替える（次の戦闘から）：0＝今　1＝小　2＝大　3＝大・元の色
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

    static readonly int KeepMaskId = Shader.PropertyToID("_KeepMask");
    static readonly int DissolveId = Shader.PropertyToID("_Dissolve");

    const float WalkFrame = 0.1f;                                          // 歩く時に体を進める間隔（1 秒に 10 コマ）
    const float WeaponDropAt = 1.6f, FadeAt = 2.5f, FadeSeconds = 0.6f;    // 弓長の倒れる芝居（EnemyDeathEffect の LastArrow）に合わせる
    const float SmallFadeAt = 0.25f, SmallFadeSeconds = 0.45f;             // 部下：伏せて、崩れて消える
    const float HoldAfterShot = 0.55f;                                     // 放った後に弓を構えたままでいる秒

    // 描く道具は種類ごとに 1 つを使い回す（絵はすぐ Texture へ写すので、体ごとに持たなくてよい）
    static readonly Dictionary<string, CodeFigure> figures = new Dictionary<string, CodeFigure>();
    static CodeFigure FigureFor(string name)
    {
        if (figures.TryGetValue(name, out CodeFigure f)) return f;
        switch (name)
        {
            case "浅瀬の弓長": f = new HeronFigure(); break;
            case "エルフの弓兵": f = new ArcherFigure(); break;
            default: return null;
        }
        figures[name] = f;
        return f;
    }

    EnemyController enemy;
    EnemyVisualController visual;
    EnemyPartsVisual parts;
    SpriteRenderer source;      // 色の付け方・見え方を写す元（今の胴の部品）
    SpriteRenderer body, shadow;
    readonly SpriteRenderer[] eyes = new SpriteRenderer[2];
    readonly Vector3[] eyeAt = new Vector3[2];
    Texture2D texture, keepTexture;
    Sprite sprite;
    CodeFigure figure;
    readonly List<Renderer> hidden = new List<Renderer>();
    readonly List<Renderer> weapons = new List<Renderer>();
    readonly List<Renderer> found = new List<Renderer>();
    MaterialPropertyBlock block;
    bool colored;
    float ppu;

    CodeFigure.Input input;
    double drawnKey = double.NaN;
    float side = 1f;            // +1：絵のまま（左向き）、-1：右向き
    float clock, lastDraw, holdUntil = -10f, aimAt = -10f, releasedAt = -10f, loweredAt = -10f, volleyAt = -10f, idleAt, walkTimer, want, jump;
    bool aiming;
    Vector3 lastPosition, shown;   // shown：絵を出している足元
    bool placed;
    float speed;
    float deadAt = -1f;
    bool dead, weaponShown;

    // 重さの表示（全部の体の合計。1 体が代表で出す）
    static CodeFigureView reporter;
    static double spent; static int draws, frames;
    static string report = "";
    static readonly Stopwatch watch = new Stopwatch();
    GUIStyle label;

    public static void TryAttach(EnemyController e)
    {
        if (Preview == 0 || e == null || For(e) != null) return;
        CodeFigure f = FigureFor(e.gameObject.name.Replace("(Clone)", "").Trim());
        if (f == null) return;
        EnemyPartsVisual p = e.GetComponent<EnemyPartsVisual>();
        EnemyVisualController v = e.GetComponent<EnemyVisualController>();
        if (p == null || v == null || p.body == null) return;
        CodeFigureView view = new GameObject("CodeFigure_" + e.gameObject.name).AddComponent<CodeFigureView>();
        view.Setup(e, v, p, f);
        views[e] = view;
    }

    void Setup(EnemyController e, EnemyVisualController v, EnemyPartsVisual p, CodeFigure f)
    {
        enemy = e; visual = v; parts = p; figure = f;
        colored = Preview == 3;
        ppu = Preview == 1 ? 64f : 32f;
        block = new MaterialPropertyBlock();
        texture = new Texture2D(CodeFigure.W, CodeFigure.H, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
        keepTexture = new Texture2D(CodeFigure.W, CodeFigure.H, TextureFormat.R8, false, true) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
        Vector2 feet = new Vector2(CodeFigure.CenterX / (float)CodeFigure.W, (CodeFigure.H - CodeFigure.GroundY) / (float)CodeFigure.H);
        sprite = Sprite.Create(texture, new Rect(0, 0, CodeFigure.W, CodeFigure.H), feet, ppu, 0, SpriteMeshType.FullRect);
        body = gameObject.AddComponent<SpriteRenderer>();
        body.sprite = sprite;
        body.enabled = false;
        RenderLayers.Set(body, RenderLayers.Get(p.body));
        body.sortingOrder = p.body.sortingOrder;
        lastPosition = e.transform.position;

        // 足元の影（跳んでも地面に残る）
        shadow = new GameObject("FootShadow").AddComponent<SpriteRenderer>();
        shadow.transform.SetParent(transform, false);
        shadow.sprite = StolenLoot.GlowSprite();
        shadow.enabled = false;
        RenderLayers.Set(shadow, "Shadow");
        float w = f.ShadowWidth / ppu / Mathf.Max(0.01f, shadow.sprite.bounds.size.x);
        shadow.transform.localScale = new Vector3(w * 1.25f, w * 0.45f, 1f);
        input.dead = -1;
    }

    void LateUpdate()
    {
        if (dead) { DeadTick(); return; }
        if (enemy == null) { Destroy(gameObject); return; }
        HideOld();
        float dt = parts.actActive && !parts.actScaled ? Time.unscaledDeltaTime : Time.deltaTime;   // 登場の芝居は止めた時間の中でも動く
        clock += dt;
        ReadState(dt);
        Place(dt);
        MirrorLook();
        Redraw();
        Report();
    }

    // ─── 今の絵を隠す（forceRenderingOff なので、ほかのコードが enabled や色を変えても困らない）───
    void HideOld()
    {
        if (source == null) foreach (SpriteRenderer sr in parts.PartsOf(EnemyPartsVisual.Role.Body)) { source = sr; break; }
        foreach (SpriteRenderer sr in parts.Renderers) Hide(sr);
        foreach (SpriteRenderer e in visual.Eyes) Hide(e);
        Hide(visual.MainBody);
        Transform old = enemy.transform.Find("FootShadow");   // 今の体の影（ActorShadow）があれば隠す
        if (old != null) Hide(old.GetComponent<SpriteRenderer>());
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

    // ─── 今の状態を読む（どの形にするかは CodeFigure.Motion が決める）───
    void ReadState(float dt)
    {
        if (dt <= 0f) return;
        Vector3 at = enemy.transform.position;
        speed = Mathf.Lerp(speed, (at - lastPosition).magnitude / dt, 1f - Mathf.Exp(-12f * dt));
        lastPosition = at;

        PlayerController player = PlayerController.Current;
        Vector3 to = player != null ? player.transform.position - at : Vector3.down;
        jump = parts.moveActive ? Mathf.Max(0f, parts.moveOffset.y) : 0f;
        input.leap = jump > 0.02f;
        input.kneel = parts.moveActive && !input.leap && parts.moveScale.y < 0.97f;

        // 弓の引き：登場の芝居 ＞ 矢雨の構え ＞ ふだんの攻撃
        input.volley = parts.PoseNow == EnemyPartsVisual.SkillPose.Volley;
        if (input.volley && parts.PoseReleased && !input.volleyFired) volleyAt = clock;
        input.volleyFired = input.volley && parts.PoseReleased;
        input.volleyWind = parts.PoseWind;
        float pull = input.volley ? 0f : parts.actActive && parts.actBowPull >= 0f ? parts.actBowPull : visual.GetHeldWeaponDraw(0);
        if (lastDraw > 0.35f && pull <= 0.01f && !input.volley) { releasedAt = clock; holdUntil = clock + HoldAfterShot; }
        if (pull > 0.01f) holdUntil = Mathf.Max(holdUntil, clock + 0.12f);
        lastDraw = pull;
        bool now = clock < holdUntil && !input.volley;
        if (now && !aiming) aimAt = clock;
        if (!now && aiming) loweredAt = clock;
        aiming = now;

        // 向き：構えている間は、自機が大きく反対へ回った時だけ変える
        if (!input.leap && Mathf.Abs(to.x) > (aiming || input.volley ? 0.8f : 0.25f)) side = to.x < 0f ? 1f : -1f;
        float goal = Mathf.Clamp(Mathf.Atan2(-to.y, Mathf.Max(0.1f, Mathf.Abs(to.x))), -1.1f, 1.15f);
        if ((!aiming || pull > 0.01f) && Mathf.Abs(goal - want) > 0.1f) want = goal;   // 少しのずれでは弓を動かさない

        input.walking = speed > 0.15f && !input.leap && !input.kneel;
        if (input.walking || aiming || input.volley || input.leap || input.kneel) idleAt = clock;
        input.time = clock; input.idle = clock - idleAt;
        input.aiming = aiming; input.pull = pull; input.want = want;
        input.sinceAim = clock - aimAt; input.sinceRelease = clock - releasedAt; input.sinceLower = clock - loweredAt; input.sinceVolley = clock - volleyAt;
    }

    void Place(float dt)
    {
        // 足元：部品の絵の下のはし。浮く・沈むは登場の芝居の分だけ写す
        Bounds b = parts.BodyBounds;
        Vector3 off = parts.actActive ? parts.actRootOffset : Vector3.zero;
        Vector3 at = new Vector3(enemy.transform.position.x + off.x, b.min.y + off.y, enemy.transform.position.z);
        walkTimer -= dt;
        // 歩く時だけ、体のコマに合わせて進める。速い動き・跳ぶ・芝居はなめらかなまま
        bool stepped = placed && input.walking && speed < 2.5f && !parts.actActive;
        if (!stepped || walkTimer <= 0f)
        {
            if (placed && input.walking)
            {
                Vector3 d = at - shown;
                float back = d.x * side > Mathf.Abs(d.y) ? -1f : 1f;   // side が +1 の時は左が前。後ろへ下がる時は逆に歩く
                input.distance += back * d.magnitude * ppu;
            }
            shown = at; placed = true; walkTimer = WalkFrame;
        }
        transform.position = shown + Vector3.up * jump;
        transform.localScale = new Vector3(side, 1f, 1f);
        shadow.transform.position = shown;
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
        Color outline = block.GetColor(OutlineColorId), dark = block.GetColor(ShadowColorId), light = block.GetColor(LightColorId);
        if (colored) { silhouette = 0f; outline.a = 0f; }
        body.GetPropertyBlock(block);
        block.SetFloat(SilhouetteId, silhouette); block.SetFloat(FlashId, flash); block.SetFloat(OutlineGlowId, glow); block.SetFloat(GlitchId, glitch);
        block.SetColor(OutlineColorId, outline); block.SetColor(ShadowColorId, dark); block.SetColor(LightColorId, light);
        block.SetTexture(KeepMaskId, keepTexture);   // 弓・留め具・結び布は、魔物化しても元の色
        body.SetPropertyBlock(block);

        Color sc = ActorShadow.ShadowColor; sc.a *= c.a * Mathf.Clamp01(1f - jump * 0.3f);
        shadow.color = sc; shadow.enabled = body.enabled;

        // 赤い目（斜め前なので 2 つ）
        for (int i = 0; i < 2; i++)
        {
            SpriteRenderer from = visual.Eyes.Count > 0 ? visual.Eyes[Mathf.Min(i, visual.Eyes.Count - 1)] : null;
            if (from == null) { if (eyes[i] != null) eyes[i].enabled = false; continue; }
            if (eyes[i] == null)
            {
                SpriteRenderer eye = new GameObject("Eye").AddComponent<SpriteRenderer>();
                eye.transform.SetParent(transform, false);
                eye.sprite = from.sprite; eye.sharedMaterial = from.sharedMaterial;
                RenderLayers.Set(eye, RenderLayers.Get(body));
                eye.sortingOrder = body.sortingOrder + 1;
                eye.transform.localPosition = eyeAt[i];
                eye.transform.localScale = Vector3.one * (EyeDots / ppu / Mathf.Max(0.01f, from.sprite != null ? from.sprite.bounds.size.x : 1f));
                eyes[i] = eye;
            }
            eyes[i].enabled = !colored && body.enabled && from.enabled;
            eyes[i].color = from.color;
        }
    }
    const float EyeDots = 5f;   // 目の光の大きさ（ドット。まわりのにじみも入れて）

    // 形が変わった時だけ描き直す
    void Redraw()
    {
        CodeFigure.Shot shot = figure.Motion(input);
        double key = shot.Key();
        if (key == drawnKey) return;
        drawnKey = key;
        watch.Restart();
        figure.Draw(shot);
        texture.LoadRawTextureData(figure.Pixels); texture.Apply(false);
        keepTexture.LoadRawTextureData(figure.Keep); keepTexture.Apply(false);
        watch.Stop();
        spent += watch.Elapsed.TotalMilliseconds; draws++;
        eyeAt[0] = EyePoint(figure.Eye); eyeAt[1] = EyePoint(figure.Eye2);
        for (int i = 0; i < 2; i++) if (eyes[i] != null) eyes[i].transform.localPosition = eyeAt[i];
    }
    Vector3 EyePoint(CodeFigure.P p) => new Vector3((float)(p.x - CodeFigure.CenterX) / ppu, (float)(CodeFigure.GroundY - p.y) / ppu, 0f);

    void Report()
    {
        if (reporter == null) { reporter = this; spent = 0; draws = frames = 0; }
        if (reporter != this || ++frames < 60) return;
        report = $"コードの敵 {views.Count}体 {spent / frames:0.00}ms/コマ（1枚 {(draws > 0 ? spent / draws : 0):0.00}ms・{draws}枚/{frames}コマ）";
        spent = 0; draws = frames = 0;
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
        transform.position = shown; jump = 0f;
        if (reporter == this) reporter = null;
        block.Clear();
        body.GetPropertyBlock(block);
        block.SetFloat(FlashId, 0f);
        body.SetPropertyBlock(block);
    }

    void DeadTick()
    {
        float t = Time.time - deadAt;
        bool act = figure.HasDeathAct;
        input.dead = t;
        if (!weaponShown && t >= (act ? WeaponDropAt : 0f))
        {
            // ここからは、落ちて奪われる本物の弓を見せる
            weaponShown = true;
            foreach (Renderer r in weapons) if (r != null) r.forceRenderingOff = false;
        }
        Redraw();
        float a = 1f - Mathf.Clamp01((t - (act ? FadeAt : SmallFadeAt)) / (act ? FadeSeconds : SmallFadeSeconds));
        if (!act && a < 1f)
        {
            body.GetPropertyBlock(block);
            block.SetFloat(DissolveId, 1f - a);
            body.SetPropertyBlock(block);
        }
        else { Color c = body.color; c.a = a; body.color = c; }
        Color sc = shadow.color; sc.a = Mathf.Min(sc.a, ActorShadow.ShadowColor.a * a); shadow.color = sc;
        float eyeLeft = act ? 1f - Mathf.Clamp01((t - 2.1f) / 0.3f) : a;
        foreach (SpriteRenderer eye in eyes)
            if (eye != null) { Color ec = eye.color; ec.a = Mathf.Min(ec.a, eyeLeft); eye.color = ec; }
        if (a <= 0f) Destroy(gameObject);
    }

    void OnGUI()
    {
        if (reporter != this) return;
        if (label == null) label = new GUIStyle(GUI.skin.label) { fontSize = Mathf.RoundToInt(Screen.height * 0.014f) };
        GUI.Label(new Rect(Screen.width * 0.03f, Screen.height * 0.2f, Screen.width, Screen.height * 0.04f), report, label);
    }

    void OnDestroy()
    {
        if (!ReferenceEquals(enemy, null) && views.TryGetValue(enemy, out CodeFigureView v) && ReferenceEquals(v, this)) views.Remove(enemy);
        foreach (Renderer r in hidden) if (r != null && !dead) r.forceRenderingOff = false;
        if (reporter == this) reporter = null;
        if (sprite != null) Destroy(sprite);
        if (keepTexture != null) Destroy(keepTexture);
        if (texture != null) Destroy(texture);
    }
}
