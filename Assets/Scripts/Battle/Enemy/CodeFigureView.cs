using System.Collections.Generic;
using UnityEngine;

// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
// ★ 2026-12-24 コードで描く敵（浅瀬の弓長・エルフの弓兵・斥候・槍衛士・見習い術士・蛙・島の名もなき民と見回り兵。docs/WORLD_DECISIONS.md「Unity での試し」）
//
// ・今の部品の絵・目・手に持った弓を隠し（消さない）、CodeFigure が描いた絵を同じ場所に出す
// ・動き・攻撃・当たり判定・スキルは今のまま。今の状態（歩き・弓の引き・跳ぶ・片膝・矢雨・倒れる）を CodeFigure.Input にして渡す
// ・★ 2026-12-25 実機の感想で直した所：
//     大きさは 1 ユニット 48 ドット（中）。色は元の色のまま（魔物化しない。スキルの構え・強化の縁の光だけは出す）
//     動きは決めの形の間を滑らかにつなぐ（CodeFigure.Mover）。描くのは 1 秒 30 枚まで、出す位置は毎コマ
//     弓・杖を撃つ動きの間は歩かない（MayShoot・EnemyVisualController.HeldRangedMotion）。弾は描いた矢・杖の先から出す（Muzzle）
// ・外套や蓑を外した姿は出さない（倒れる時も）
// ・デバッグの画面「コードの敵の大きさ」で切り替える（次の戦闘から）：0＝前の絵　1＝小（60 ドット）　2＝中（48）　3＝大（32）
// ・倒れた後も芝居を続けるので、敵の子ではなく別の物として付いて行く
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
[DefaultExecutionOrder(200)]   // EnemyPartsVisual（100）の後
public class CodeFigureView : MonoBehaviour
{
    const string PreviewKey = "CodeFigureSize";
    static int preview = -1;
    public static int Preview
    {
        get { if (preview < 0) preview = DebugPanel.Enabled ? PlayerPrefs.GetInt(PreviewKey, 2) : 0; return preview; }
        set { preview = value; PlayerPrefs.SetInt(PreviewKey, value); PlayerPrefs.Save(); }
    }

    static readonly Dictionary<EnemyController, CodeFigureView> views = new Dictionary<EnemyController, CodeFigureView>();
    public static CodeFigureView For(EnemyController e) => e != null && views.TryGetValue(e, out CodeFigureView v) ? v : null;

    static readonly int OutlineOnId = Shader.PropertyToID("_OutlineOn");
    static readonly int SilhouetteId = Shader.PropertyToID("_Silhouette");
    static readonly int OutlineGlowId = Shader.PropertyToID("_OutlineGlow");
    static readonly int OutlineColorId = Shader.PropertyToID("_OutlineColor");
    static readonly int FlashId = Shader.PropertyToID("_Flash");
    static readonly int GlitchId = Shader.PropertyToID("_Glitch");

    static readonly int DissolveId = Shader.PropertyToID("_Dissolve");

    const float DrawEvery = 1f / 31f;                                      // 描き直す間隔（1 秒 30 枚まで）
    const int LightPerFrame = 4;                                           // 部下を 1 コマに描く数。残りは次のコマへ（ボスは待たせない）
    const float FadeSeconds = 0.6f;                                        // 倒れる芝居の後、消えるまで（始まりは CodeFigure の DropAt・FadeFrom）
    const float ArrowAt = 1.44f, ClothAt = 2.0f;   // HeronFigure の DeathTimes・布の消える時と合わせる
    const float SmallFadeAt = 0.25f, SmallFadeSeconds = 0.45f;             // 部下：伏せて、崩れて消える
    public const float HoldAfterShot = 0.55f;                              // 放った後に弓を構えたままでいる秒（この間も歩かない）

    // コードで描く敵として出るか（まだ TryAttach していない時にも分かる）
    public static bool WillDraw(EnemyController e) => Preview != 0 && e != null && FigureFor(e.gameObject.name.Replace("(Clone)", "").Trim()) != null;
    // ★ 2026-12-26 登場の芝居（BossEntranceAct が毎コマ入れる）：始まってからの秒（していない間は負）・霧に沈む暗さ（0〜1）
    [System.NonSerialized] public float grip = -1f; [System.NonSerialized] public bool awake; [System.NonSerialized] public float wear; [System.NonSerialized] public int tolls;   // 門番：鐘の傷み（0〜2）・傷みの芝居で打つ数
      // ボスの構え直し（BossMovement.Regrip）
    // 倒れる芝居（EnemyDeathEffect）が、描いた体に合わせて剣・灯りを置くため
    public static bool Draws(string name) => Preview != 0 && FigureFor(name) != null;
    float headTop;   // 描いた頭の上の高さ（足元から。ユニット）
    public static float HeadOf(EnemyController e) { CodeFigureView v = e != null ? For(e) : null; return v != null && v.drawn && v.headTop > 0f ? v.shown.y + v.headTop * v.grow - e.transform.position.y : 0f; }
    public static float ThrownSizeOf(EnemyController e) { CodeFigureView v = For(e); return v != null ? v.figure.ThrownSize : 1f; }
    public static bool DrawsFolk(EnemyController e) { CodeFigureView v = For(e); return v != null && v.figure is LanternFigure; }   // 島の村人（コードで描く弾を使う）
    public static bool ShowCost;   // 描くのにかかった時間を戦闘に出す（デバッグの画面で切り替える）
    public Vector3 Feet => shown;
    public bool IsFox => figure is FoxFigure;
    public float FacingX => -side;   // 向いている方（右が正）
    public Vector3 PictureCenter => transform.position + new Vector3(0f, 26f / ppu, 0f) * grow;
    float packGoal, packUntil;
    public void Bristle(float k, float seconds) { packGoal = k; packUntil = Time.time + seconds; }   // 群猟：毛を逆立てる
    // ★ 2026-12-26 熊の怒り・猪の突進（スキルから知らせる）
    float rageUntil = -10f, backUntil = -10f, skidUntil = -10f, dazeUntil = -10f, steamIn;
    public bool IsBear => figure is BearFigure;
    public bool IsBoar => figure is BoarFigure;
    public void Rage(float seconds) => rageUntil = Time.time + seconds;
    public void Back(float seconds) => backUntil = Time.time + seconds;
    public void Skid(float seconds) => skidUntil = Time.time + seconds;
    public void Daze(float seconds) => dazeUntil = Time.time + seconds;
    void Beasts(float dt)
    {
        bool rage = Time.time < rageUntil; input.rage = Mathf.MoveTowards((float)input.rage, rage ? 1f : 0f, dt / 0.3f); input.sinceRage = Time.time - rageUntil;
        input.back = Time.time < backUntil; input.skid = Mathf.Max(0f, skidUntil - Time.time); input.daze = Mathf.Max(0f, dazeUntil - Time.time);
        if (!rage || (steamIn -= dt) > 0f) return;
        steamIn = 0.1f; for (int n = 0; n < 2; n++) WildDots.Steam(shown + new Vector3(Random.Range(-0.3f, 0.3f), Mathf.Max(0.6f, headTop * Random.Range(0.85f, 1f)), 0f) * grow);
    }
    public float StepPhase => (float)(input.distance / figure.StepLength % 1);   // 足の運び（0〜1。0＝着いた所）
    [System.NonSerialized] public float enterAt = -1f, hide, enterAlpha = 1f;   // enterAlpha：影が霧の中に浮かんでくる時の透け具合

    // 描く道具は種類ごとに 1 つを使い回す（描いた絵はすぐ体ごとの Texture へ写す）
    static readonly Dictionary<string, CodeFigure> figures = new Dictionary<string, CodeFigure>();
    // ★ 2026-12-26 名もなき民・見回り兵：島（0 章・1 章）だけ「蓑と灯り」の姿。ほかの章の名もなき民は、その章で決めるまで前の絵
    static CodeFigure Islander(string name, int kind)
    {
        if (name != "名もなき民" && name != "見回り兵_弓" && name != "見回り兵_槍" && name != "見回りの長" && name != "農民" && name != "木こり" && name != "盾兵" && name != "見張り番" && name != "草刈りの娘" && name != "羊飼い" && name != "聖職者" && name != "狩人" && name != "漁師") return null;
        int chapter = inBook ? 1 : StoryProgress.CurrentStageChapter;
        if (chapter != 0 && chapter != 1) return null;
        // 1 章の 1 日（docs/CHAPTER1_REWORK.md §2）：1〜8 面は明るいので灯りは消えている。9 面の日暮れからまた灯す
        int stage = inBook ? 2 : chapter == 1 ? StageNumber() : 0;
        bool shore = stage == 1, day = chapter == 1 && stage <= 8;
        string key = name + chapter + (shore ? "s" : day ? "d" : "n") + "_" + kind;
        if (figures.TryGetValue(key, out CodeFigure f)) return f;
        LanternFigure l = name == "名もなき民" ? new VillagerFigure { Fisher = shore } : name == "農民" ? new FarmerFigure { Hay = !shore } : name == "木こり" ? new WoodcutterFigure() : name == "盾兵" ? new ShieldFigure() : name == "見張り番" ? new SlingWatchFigure() : name == "草刈りの娘" ? new ReaperFigure() : name == "羊飼い" ? new ShepherdFigure() : name == "狩人" ? new HunterFigure() : name == "漁師" ? new FisherFigure() : name == "聖職者" ? new ClericFigure() : name == "見回りの長" ? new WatchChiefFigure() : name == "見回り兵_弓" ? new WatchmanFigure() : (LanternFigure)new WatchSpearFigure();
        l.Inland = chapter == 1; l.Dawn = day; l.Kind = kind;
        figures[key] = l;
        return l;
    }
    // ★ 2026-12-27 図鑑・面の情報：今いる面に関わらず、島の昼の姿で出す
    static bool inBook;
    static CodeFigure BookFigure(string name) { inBook = true; try { return FigureFor(name); } finally { inBook = false; } }
    public static bool InBook(string name) => Preview != 0 && !string.IsNullOrEmpty(name) && BookFigure(name) != null;
    public static CodeFigurePortrait BookPortrait(string name) => new CodeFigurePortrait(BookFigure(name), false);
    static int StageNumber()   // 「C1_Stage05_Data」の 5。分からない時は 1 章の昼の面として 2
    {
        StageData s = GameManager.Instance != null ? GameManager.Instance.currentStageData : null;
        int at = s != null ? s.name.IndexOf("Stage") : -1;
        return at >= 0 && s.name.Length >= at + 7 && int.TryParse(s.name.Substring(at + 5, 2), out int n) ? n : 2;
    }
    static int nextKind;   // 1 体ずつの小さな差（0〜3 を順に）

    static CodeFigure FigureFor(string name, int kind = 0)
    {
        CodeFigure islander = Islander(name, kind);
        if (islander != null) return islander;
        if (figures.TryGetValue(name, out CodeFigure f)) return f;
        switch (name)
        {
            case "浅瀬の弓長": f = new HeronFigure(); break;
            case "エルフの弓兵": f = new ArcherFigure(); break;
            case "エルフの斥候": f = new ScoutFigure(); break;
            case "エルフの槍衛士": f = new ReedSpearFigure(); break;
            case "エルフの見習い術士": f = new MushroomMageFigure(); break;
            case "蛙": f = new FrogFigure(); break;
            case "狐": f = new FoxFigure(); break;
            case "野うさぎ": f = new HareFigure(); break;
            case "鴉": f = new CrowFigure(); break;
            case "猪": f = new BoarFigure(); break;
            case "狼": f = new WolfFigure(); break;
            case "熊": f = new BearFigure(); break;
            case "村の門番": f = new GatekeeperFigure(); break;
            case "村長": f = new ChiefFigure(); break;
            case "魔族の動物使い": f = new TamerFigure(); break;
            case "聖職者_礼拝堂": f = new MothFigure(); break;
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
    CodeFigure figure;
    readonly CodeFigure.Mover mover = new CodeFigure.Mover();
    Texture2D texture;             // この体の絵（描き直すたびに書き換える）
    long drawnKey; bool drawn; float drawTimer;
    Vector3 muzzle;                // 弾が出る所（足元から。ユニット。左向きの時）
    readonly List<Renderer> hidden = new List<Renderer>();
    readonly List<Renderer> weapons = new List<Renderer>();
    readonly List<Renderer> found = new List<Renderer>();
    MaterialPropertyBlock block;
    float ppu;

    CodeFigure.Input input;
    SwingGhost ghost;           // 近接の振りの残像
    float side = 1f;            // +1：絵のまま（左向き）、-1：右向き
    float clock, lastDraw, holdUntil = -10f, aimAt = -10f, releasedAt = -10f, loweredAt = -10f, volleyAt = -10f, idleAt, want, jump, volleyPull, meleeAt = -10f, ralliedAt = -10f, prayedAt = -10f, flutedAt = -10f, burstAt = -10f, lastStrike = -10f, puffedAt = -10f, rushAt = -10f, trickedAt = -10f, cawedAt = -10f, rearedAt = -10f, howledAt = -10f, hoppedAt = -10f;
    bool aiming, hopping, howling;
    Vector3 lastPosition, shown;   // shown：絵を出している足元
    bool placed; float restFoot;
    float speed; Vector2 drift;
    float deadAt = -1f;
    bool dead, weaponShown, arrowGone, clothGone;
    float aside = 1f;

    // 重さの表示（全部の体の合計。1 体が代表で出す）
    static CodeFigureView reporter;
    static int frames, made, frameNow = -1, madeNow;
    static double sumMs, peakMs, msNow;
    static readonly System.Diagnostics.Stopwatch watch = new System.Diagnostics.Stopwatch();
    static string report = "";
    GUIStyle label;

    // 今見えている体の絵（敵の詳細の窓に写す）と、その中で描かれている所の広さ（ワールド）
    public SpriteRenderer Picture => body;
    public Bounds PictureBounds
    {
        get
        {
            int l = CodeFigure.W, r = 0, b = CodeFigure.H, t = 0;
            for (int y = 0; y < CodeFigure.H; y++) for (int x = 0; x < CodeFigure.W; x++)
                if (figure.Pixels[(y * CodeFigure.W + x) * 4 + 3] != 0) { if (x < l) l = x; if (x > r) r = x; if (y < b) b = y; if (y > t) t = y; }
            if (r <= l) return body.bounds;
            Vector3 lo = transform.TransformPoint(new Vector3((l - CodeFigure.CenterX) / ppu, (b - (CodeFigure.H - CodeFigure.GroundY)) / ppu)), hi = transform.TransformPoint(new Vector3((r + 1 - CodeFigure.CenterX) / ppu, (t + 1 - (CodeFigure.H - CodeFigure.GroundY)) / ppu));
            Bounds o = new Bounds(lo, Vector3.zero); o.Encapsulate(hi); return o;
        }
    }

    // 敵の詳細に出す、立ち姿の 1 体
    public CodeFigurePortrait NewPortrait() => new CodeFigurePortrait(figure, awake);

    public static void TryAttach(EnemyController e)
    {
        if (Preview == 0 || e == null || For(e) != null) return;
        CodeFigure f = FigureFor(e.gameObject.name.Replace("(Clone)", "").Trim(), nextKind);
        if (f == null) return;
        if (f is LanternFigure) nextKind = (nextKind + 1) % 4;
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
        ppu = Preview == 1 ? 60f : Preview == 3 ? 32f : 48f;
        texture = new Texture2D(CodeFigure.W, CodeFigure.H, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
        block = new MaterialPropertyBlock();
        body = gameObject.AddComponent<SpriteRenderer>();
        body.enabled = false;
        body.sprite = Sprite.Create(texture, new Rect(0, 0, CodeFigure.W, CodeFigure.H), new Vector2(CodeFigure.CenterX / (float)CodeFigure.W, (CodeFigure.H - CodeFigure.GroundY) / (float)CodeFigure.H), ppu, 0, SpriteMeshType.FullRect);
        RenderLayers.Set(body, RenderLayers.Get(p.body));
        body.sortingOrder = p.body.sortingOrder;
        lastPosition = e.transform.position;
        drawTimer = -Random.value * DrawEvery;   // 仲間と描くコマをずらす

        // 足元の影（跳んでも地面に残る）
        shadow = new GameObject("FootShadow").AddComponent<SpriteRenderer>();
        shadow.transform.SetParent(transform, false);
        shadow.sprite = StolenLoot.GlowSprite();
        shadow.enabled = false;
        RenderLayers.Set(shadow, "Shadow");
        float w = f.ShadowWidth / ppu / Mathf.Max(0.01f, shadow.sprite.bounds.size.x);
        shadow.transform.localScale = new Vector3(w * 1.25f, w * 0.45f, 1f);
        input.dead = -1; input.bite = -1; input.grip = -1; input.stuck = -1; input.reload = -1; input.reeled = -1; input.grief = -1; input.guardWind = -1; input.sinceGuard = 10; input.sincePuff = input.sinceRush = input.sinceTrick = input.sinceHop = 10;
        lantern = f as LanternFigure;
        if (lantern != null) { floorLight = NewLight("LampFloor", "Shadow", 5); halo = NewLight("LampHalo", null, body.sortingOrder + 1); }
    }

    // ─── 灯り（名もなき民・見回り兵）：床を照らす輪と、灯りのまわりの光 ───
    LanternFigure lantern;
    SpriteRenderer floorLight, halo;
    Vector2 lamp; float lampLight;
    float grow = 1f;             // 体の大きさ（0 章 3 面のように、大きくしてボスにした時）
    static Sprite lightSprite; static Material lightMaterial;
    SpriteRenderer NewLight(string name, string layer, int order)
    {
        if (lightSprite == null)
        {
            const int N = 48; Texture2D t = new Texture2D(N, N, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            Color32[] px = new Color32[N * N];
            for (int y = 0; y < N; y++) for (int x = 0; x < N; x++)   // 6 段の輪（背景のドットに合わせて、ぼかさない）
            {
                float d = 1f - new Vector2(x - (N - 1) * 0.5f, y - (N - 1) * 0.5f).magnitude / (N * 0.5f);
                px[y * N + x] = new Color32(255, 255, 255, (byte)(d <= 0f ? 0 : Mathf.Ceil(Mathf.Pow(d, 1.5f) * 6f) / 6f * 255f));
            }
            t.SetPixels32(px); t.Apply(false, true);
            lightSprite = Sprite.Create(t, new Rect(0, 0, N, N), new Vector2(0.5f, 0.5f), N, 0, SpriteMeshType.FullRect);   // 1 ユニットの輪
        }
        if (lightMaterial == null) lightMaterial = new Material(Resources.Load<Shader>("Scenery/LampLight"));
        SpriteRenderer sr = new GameObject(name).AddComponent<SpriteRenderer>();
        sr.transform.SetParent(transform, false);
        sr.sprite = lightSprite; sr.sharedMaterial = lightMaterial; sr.sortingOrder = order; sr.enabled = false;
        if (layer != null) RenderLayers.Set(sr, layer); else RenderLayers.Set(sr, RenderLayers.Get(body));
        return sr;
    }
    void PlaceLights(float alpha)
    {
        if (lantern == null) return;
        float flicker = 0.93f + 0.07f * Mathf.Sin(clock * 9f + ppu + drawnKey % 7), a = alpha * lampLight * flicker * (lantern.Inland ? 0.45f : 1f);   // 陸（1 章）は昼なので弱く
        floorLight.enabled = halo.enabled = a > 0.01f && body.enabled;
        halo.transform.localPosition = new Vector3(lamp.x, lamp.y, 0f); halo.transform.localScale = Vector3.one * 1.3f;
        floorLight.transform.localPosition = new Vector3(lamp.x, -0.05f, 0f); floorLight.transform.localScale = new Vector3(2.6f, 1.5f, 1f);
        floorLight.color = new Color(1f, 0.76f, 0.46f, 0.24f * a); halo.color = new Color(1f, 0.76f, 0.44f, 0.26f * a);
    }

    void LateUpdate()
    {
        if (dead) { if (ghost != null) { Destroy(ghost.gameObject); ghost = null; } DeadTick(); OverRoof(); return; }
        if (enemy == null) { Destroy(gameObject); return; }
        HideOld();
        float dt = (parts.actActive && !parts.actScaled) || hail || figure is TamerFigure && input.entering ? Time.unscaledDeltaTime : Time.deltaTime;   // 登場の芝居は止めた時間の中でも動く
        clock += dt;
        if (!enemy.MovementPaused) walked += dt;
        ReadState(dt);
        Place(dt);
        Redraw(dt);
        MirrorLook();
        if (ghost != null) ghost.Show(body);
        OverRoof();
        CarryWeapon();
        Report();
    }

    // ─── 今の絵を隠す（forceRenderingOff なので、ほかのコードが enabled や色を変えても困らない）───
    void HideOld()
    {
        if (source == null) foreach (SpriteRenderer sr in parts.PartsOf(EnemyPartsVisual.Role.Body)) { source = sr; break; }
        foreach (SpriteRenderer sr in parts.Renderers) Hide(sr);
        foreach (SpriteRenderer g in parts.Glows) Hide(g);   // 腰の灯りの光
        foreach (SpriteRenderer e in visual.Eyes) Hide(e);
        Hide(visual.MainBody);
        for (int i = 0; i < enemy.transform.childCount; i++)   // 武器が体に付ける属性の粒（魔物の頃の物）
        {
            Transform c = enemy.transform.GetChild(i);
            if (c.name == "EnemyElementParticle") Hide(c.GetComponent<Renderer>());
        }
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
        drift = Vector2.Lerp(drift, (at - lastPosition) / dt, 1f - Mathf.Exp(-9f * dt));
        lastPosition = at;

        PlayerController player = PlayerController.Current;
        Vector3 to = player != null ? player.transform.position - at : Vector3.down;
        jump = parts.moveActive ? Mathf.Max(0f, parts.moveOffset.y) : 0f;
        input.leap = jump > 0.02f;
        input.kneel = parts.moveActive && !input.leap && parts.moveScale.y < 0.97f;

        // 弓の引き：登場の芝居 ＞ 矢雨の構え ＞ ふだんの攻撃
        input.volley = parts.PoseNow == EnemyPartsVisual.SkillPose.Volley;
        // 矢雨の芝居（BossEntranceAct.StarShot）が弦を放した所か、スキルが発動した所で放つ
        if (!input.volley) volleyPull = 0f; else if (parts.actActive) volleyPull = Mathf.Max(volleyPull, parts.actBowPull);
        bool fired = input.volley && (parts.PoseReleased || (volleyPull > 0.9f && parts.actBowPull <= 0.01f));
        if (fired && !input.volleyFired) volleyAt = clock;
        input.volleyFired = fired;
        input.volleyWind = parts.PoseWind;
        float pull = input.volley ? 0f : parts.actActive && parts.actBowPull >= 0f ? parts.actBowPull : parts.moveBowPull >= 0f ? parts.moveBowPull : Mathf.Max(visual.GetHeldWeaponDraw(0), visual.GetHeldWindup(0));   // 杖は引かないので、構えの進みを読む
        if (lastDraw > 0.35f && pull <= 0.01f && !input.volley) { releasedAt = clock; holdUntil = clock + HoldAfterShot; }
        if (pull > 0.01f) holdUntil = Mathf.Max(holdUntil, clock + 0.12f);
        lastDraw = pull;
        bool now = clock < holdUntil && !input.volley;
        if (now && !aiming) aimAt = clock;
        if (!now && aiming) loweredAt = clock;
        aiming = now;
        bool melee = visual.GetHeldSwing(0, out float struck);   // 近接：構え → 一撃の瞬間に突き切る
        if (melee && !input.melee) { meleeAt = clock; input.strikes = 0; lastStrike = struck; }
        if (melee && struck > lastStrike) { lastStrike = struck; input.strikes++; }   // 三連の何太刀目か
        if (!melee && input.melee) loweredAt = clock;
        input.melee = melee; input.sinceStrike = Time.time - struck;

        if (figure is ShepherdFigure) { input.whirl = visual.GetHeldCharge(0); input.spin += Time.deltaTime * (pull > 0.01f ? 15f : Mathf.Lerp(5f, 12f, (float)input.whirl)); }   // ★ 投石紐：待つほど速く回る

        // 向き：構えている間は、自機が大きく反対へ回った時だけ変える
        input.pace = speed; input.away = enemy.Withdrawing; input.climb = drift.y / Mathf.Max(0.3f, drift.magnitude);
        bool runs = figure.FacesTravel && speed > 1.3f && !input.away && parts.AttackProgress < 0f && parts.PoseNow == EnemyPartsVisual.SkillPose.None;   // ★ 2026-12-26 走っている狐・狼は、進む方を向く
        if (runs) { if (Mathf.Abs(drift.x) > 0.6f) Face(drift.x < 0f ? 1f : -1f); }
        else if (input.grief < 0 && !input.leap && Mathf.Abs(to.x) > (aiming || input.volley ? 0.8f : 0.25f)) Face(to.x < 0f ? 1f : -1f);
        float goal = Mathf.Clamp(Mathf.Atan2(-to.y, Mathf.Max(0.1f, Mathf.Abs(to.x))), -1.1f, 1.15f);
        if ((!aiming || pull > 0.01f) && Mathf.Abs(goal - want) > 0.1f) want = goal;   // 少しのずれでは弓を動かさない

        // 武器を持たない動物：ひっかく・かみつく、突進、ほおをふくらませる
        input.bite = parts.AttackProgress;
        input.low = enemy.FolkLow; input.stuck = enemy.FolkStuck; input.reload = enemy.FolkReload; input.fumble = enemy.FolkFumble; input.shiver = enemy.FolkShiver; input.flinch = enemy.FolkFlinch; input.stagger = enemy.FolkStagger; input.open = enemy.FolkOpen;
        // 幻猪の突進はスキルが体を動かすので、速さで見分ける（当たって跳ね返る時は駆けない）
        bool rush = enemy.ChargingNow || (figure is BoarFigure && speed > (input.rush ? 4f : 5f));
        if (rush != input.rush) { input.rush = rush; rushAt = clock; }
        input.charge = parts.PoseNow == EnemyPartsVisual.SkillPose.Charge && !rush ? Mathf.Max(0.01f, parts.PoseWind) : enemy.BraceK;
        bool caw = parts.PoseNow == EnemyPartsVisual.SkillPose.Caw, cawed = caw && parts.PoseReleased;   // 鴉：黒羽の群れ
        if (cawed && input.caw > 0) cawedAt = clock;
        input.caw = caw && !cawed ? Mathf.Max(0.01f, parts.PoseWind) : 0f;
        input.sinceCaw = clock - cawedAt;
        input.sinceRush = clock - rushAt;
        bool puff = parts.PoseNow == EnemyPartsVisual.SkillPose.Bubble, spat = puff && parts.PoseReleased;
        if (spat && input.puff > 0) puffedAt = clock;
        input.puff = puff && !spat ? Mathf.Max(0.01f, parts.PoseWind) : 0f;
        input.sincePuff = clock - puffedAt;
        bool trick = parts.PoseNow == EnemyPartsVisual.SkillPose.Trick, tricked = trick && parts.PoseReleased;   // 狐：化かし
        if (tricked && input.trick > 0) trickedAt = clock;
        input.trick = trick && !tricked ? Mathf.Max(0.01f, parts.PoseWind) : 0f;
        input.sinceTrick = clock - trickedAt;
        bool rear = parts.PoseNow == EnemyPartsVisual.SkillPose.RearUp, slammed = rear && parts.PoseReleased;   // 熊：荒熊の怒り
        if (slammed && input.rear > 0) rearedAt = clock;
        input.rear = rear && !slammed && clock - rearedAt > 1.5f ? Mathf.Max(0.01f, parts.PoseWind) : 0f;
        input.sinceRear = clock - rearedAt;
        bool howl = parts.PoseNow == EnemyPartsVisual.SkillPose.Howl;   // 狼：群猟の連携がたまった時
        if (howl && !howling) howledAt = clock;
        howling = howl; input.sinceHowl = clock - howledAt; input.pack = Mathf.MoveTowards((float)input.pack, Time.time < packUntil ? packGoal : 0f, dt / 0.35f);
        bool reel = (figure is ChiefFigure || figure is MothFigure || figure is TamerFigure) && !input.entering && (enemy.breaker != null && enemy.breaker.Broken || enemy.Status != null && enemy.Status.Stunned);
        if (reel && reeledAt < 0f) reeledAt = clock; else if (!reel) reeledAt = -1f;
        input.reeled = reel ? clock - reeledAt : -1;
        bool rally = parts.PoseNow == EnemyPartsVisual.SkillPose.Rally, rallied = rally && parts.PoseReleased;   // 村長：号令
        castCut = (rally || parts.PoseNow == EnemyPartsVisual.SkillPose.Pray || parts.PoseNow == EnemyPartsVisual.SkillPose.Whistle || parts.PoseNow == EnemyPartsVisual.SkillPose.Awaken && !input.demon) && (castCut || reel);   // 崩された技の形へは戻らない
        if (rallied && input.rally > 0 && !castCut) ralliedAt = clock;
        input.rally = rally && !rallied && !castCut ? Mathf.Max(0.01f, parts.PoseWind) : 0f; input.sinceRally = clock - ralliedAt;
        bool pray = parts.PoseNow == EnemyPartsVisual.SkillPose.Pray, prayed = pray && parts.PoseReleased;       // 聖職者：祈りの灯
        if (prayed && input.pray > 0 && !castCut) prayedAt = clock;
        input.pray = pray && !prayed && !castCut ? Mathf.Max(0.01f, parts.PoseWind) : 0f; input.sincePray = clock - prayedAt;
        bool flute = parts.PoseNow == EnemyPartsVisual.SkillPose.Whistle, blown = flute && parts.PoseReleased;   // 獣使い：獣使いの笛
        if (blown && input.flute > 0 && !castCut) flutedAt = clock;
        input.flute = flute && !blown && !castCut ? Mathf.Max(0.01f, parts.PoseWind) : 0f; input.sinceFlute = clock - flutedAt;
        bool waken = parts.PoseNow == EnemyPartsVisual.SkillPose.Awaken, woke = waken && parts.PoseReleased;       // 獣使い：半魔の目覚め（目覚めた後は、倒れるまで続く）
        if (woke && input.burst > 0) Waken();
        input.burst = waken && !woke && !castCut && !input.demon ? Mathf.Max(0.01f, parts.PoseWind) : 0f; input.sinceBurst = clock - burstAt;
        if (figure is TamerFigure && input.demon && drawn && clock > hazeAt) { hazeAt = clock + 1.2f; TamerFx.Haze(this, 2); }   // 目覚めた後：肩で息をするたびに、割れ目から紫の息
        if (figure is ChiefFigure) { if (hail && !StageCinematics.BossOnStage) hail = false; input.hail = hail; input.iai = enemy.bossMove != null && enemy.bossMove.Iai; input.sinceLamp = lampAt < 0f ? -1 : Time.unscaledTime - lampAt; Kin(dt); }
        if (figure is ChiefFigure || figure is MothFigure) Mourn();
        if (IsBear || IsBoar) Beasts(dt);
        bool hop = parts.PoseNow == EnemyPartsVisual.SkillPose.Hop;   // 野うさぎ：脱兎でよけて跳ぶ
        if (hop && !hopping) hoppedAt = clock;
        hopping = hop; input.sinceHop = clock - hoppedAt; input.ear = parts.earPerk;

        BossMovement lunger = enemy.bossMove;   // 門番：踏み込んで突く
        input.lunge = lunger != null ? lunger.LungeK : 0; input.sinceThrust = lunger != null ? Time.time - lunger.ThrustAt : 10; input.thrust = input.sinceThrust < (figure is GatekeeperFigure ? 0.6 : 0.4);
        input.sinceKnock = Time.time - enemy.chargeKnockAt; input.knockHeavy = enemy.chargeKnockHeavy;   // チャージで押された
        input.sinceStop = lunger != null ? Time.time - lunger.StoppedAt : 10; input.stopped = input.sinceStop < 0.6 || (input.stopped && enemy.Status != null && enemy.Status.Stunned); input.broken = enemy.breaker != null && enemy.breaker.Broken;

        if (enterAt >= 0f && !input.entering) mover.Reset();
        if (enterAt >= 0f) entered = true;
        bool before = !entered && enemy.hasEntrance && (StageCinematics.BossOnStage || figure is TamerFigure && StageCinematics.BossBusy) && (figure is ChiefFigure || figure is MothFigure || figure is TamerFigure);   // 村長・ルチア：芝居の前から、始まりの形（丸くなった布の山・翅を閉じた姿）でいる
        if (before && !input.entering) mover.Reset();
        input.entering = enterAt >= 0f || before; input.enter = before ? 0 : enterAt;
        input.grip = grip; input.awake = awake; input.wear = wear;
        if (lunger != null) { input.windT = lunger.WindT; input.windLen = lunger.WindLen; input.tolls = grip >= 0f ? tolls : lunger.Tolls; }

        input.walking = speed > 0.15f && !input.rush && input.bite < 0 && !input.leap && !input.kneel && !melee && !aiming && !input.volley;
        if (input.walking || melee || aiming || input.volley || input.leap || input.kneel) idleAt = clock;
        input.time = clock; input.idle = clock - idleAt;
        input.aiming = aiming; input.pull = pull; input.want = want;
        input.sinceAim = clock - (melee ? meleeAt : aimAt); input.sinceRelease = enemy.IsLookout ? Mathf.Min(clock - releasedAt, Time.time - enemy.FolkThrewAt) : clock - releasedAt; input.sinceLower = clock - loweredAt; input.sinceVolley = clock - volleyAt;
        GreatFx();
    }

    // 村長：妻（聖職者ルチア）が祈ると、板の溝がともる。先に倒れると、二度とともらない
    float lampAt = -1f;
    public bool hail { get; private set; }   // 登場：剣を掲げたまま、妻の灯を待っている
    public void Hail(bool on) { hail = on; if (on) lampAt = -1f; }
    public void LampLands() { lampAt = Time.unscaledTime; }
    public Vector3 SwordTip => transform.position + new Vector3((muzzle.x - 0.18f) * side, muzzle.y + 0.33f, 0f) * grow;   // 掲げた剣の先
    public Vector3 Hand => transform.position + new Vector3((muzzle.x + 0.4f) * side, muzzle.y - 0.73f, 0f) * grow;
    // ★ 2026-12-27 矢を弾く（守りの近接武器を、体の動きで振る敵。EnemyMeleeWeapon が呼ぶ）
    float reeledAt = -1f; bool entered, castCut; float guardFrom = -1f, guardedAt = -10f;
    public bool GuardsByBody => figure is ChiefFigure;
    public bool MayGuard => (!input.melee || input.strikes >= 3 && input.sinceStrike > 0.5) && input.rally <= 0 && input.sinceRally > 0.8 && input.lunge <= 0 && grip < 0f && reeledAt < 0f && !input.entering && !hail && clock - guardedAt > 0.5f;
    public void GuardWind(Vector3 from) { guardFrom = clock; Vector3 d = from - enemy.transform.position; if (Mathf.Abs(d.x) > 0.25f) Face(d.x < 0f ? 1f : -1f); input.guardAim = Mathf.Clamp(Mathf.Atan2(-d.y, Mathf.Max(0.1f, Mathf.Abs(d.x))), -1.1f, 1.3f); }
    public void Guarded(Vector3 from) { if (guardFrom < 0f) GuardWind(from); guardFrom = -1f; guardedAt = clock; input.guards++; }
    public void GuardDrop() { guardFrom = -1f; }
    // ★ 2026-12-27 相手が先に倒れた時（docs/CHAPTER1_REWORK.md §36-3）：今の動きが終わってから、手を止めて悲しむ。攻撃も技も出さない
    //   技・崩れている間は必ず待つ。斬る・弾く途中も待つが、斬り続けている時は 1.2 秒まで
    float swingWait = -1f;
    public bool Engaged
    {
        get
        {
            if (input.rally > 0 || input.sinceRally < 0.6 || input.pray > 0 || input.lunge > 0 || reeledAt >= 0f || input.entering || hail) return true;
            if (!input.melee && input.guardWind < 0 && !(input.guards > 0 && input.sinceGuard < 0.4)) { swingWait = -1f; return false; }
            if (swingWait < 0f || clock - swingWait > 3f) swingWait = clock; return clock - swingWait < 1.2f;
        }
    }
    float griefAt = -1f; bool grieved, mateSeen; Vector3 mateAt; int baseOrder; int shed;
    public static bool Grieving(EnemyController e) { CodeFigureView v = For(e); return v != null && (v.input.grief >= 0 || v.input.widowed && !v.grieved); }   // 今の動きが終わるのを待っている間も、新しい技・踏み込みは始めない
    public static bool Hurting(EnemyController e) { CodeFigureView v = For(e); return v != null && (v.figure is ChiefFigure && (v.input.grief >= 0 || v.grip >= 0f) || v.figure is TamerFigure && v.grip >= 0f); }
    void Mourn()
    {
        CodeFigureView mate = null; foreach (CodeFigureView v in views.Values) if (v != null && v != this && (figure is ChiefFigure ? v.figure is MothFigure : v.figure is ChiefFigure)) { mate = v; break; }
        if (mate != null) { mateSeen = true; mateAt = mate.shown; }
        input.widowed = mateSeen && mate == null; double length = figure is ChiefFigure ? ChiefFigure.GriefEnd : MothFigure.GriefEnd;
        if (input.widowed && !grieved) SkillStatus.Of(enemy).HoldAttacks(0.3f);
        if (input.widowed && !grieved && !Engaged && grip < 0f && (enemy.bossMove == null || !enemy.bossMove.Acting))
        {
            grieved = true; griefAt = clock; baseOrder = body.sortingOrder; SkillStatus.Of(enemy).HoldAttacks((float)length); if (figure is MothFigure) body.sortingOrder += 3;
        }
        if (griefAt >= 0f && clock - griefAt >= length) { griefAt = -1f; body.sortingOrder = baseOrder; }
        input.grief = griefAt < 0f ? -1 : clock - griefAt;
        if (griefAt >= 0f) { float x = mateAt.x - enemy.transform.position.x; if (figure is ChiefFigure && Mathf.Abs(x) > 0.2f) Face(x < 0f ? 1f : -1f); }
    }
    // 悲しんでいる間は、自分では動かない。ルチアだけ、夫の上着の所まで静かにすべって行く
    public static bool Grieve(EnemyController e)
    {
        if (!Grieving(e)) return false; CodeFigureView v = For(e); double t = v.input.grief; if (e.bossMove != null && e.bossMove.Acting) return false;
        if (v.figure is MothFigure && t > 0.6 && t < MothFigure.Cover)
        {
            Vector3 to = v.mateAt - v.shown; to.z = 0f; float d = to.magnitude, left = (float)(MothFigure.Cover - t);
            if (d > 0.03f) e.transform.position += to / d * Mathf.Min(d, Mathf.Min(2.4f, 1.6f * d / Mathf.Max(0.15f, left)) * Mathf.Clamp01((float)(t - 0.6) / 0.4f) * Time.deltaTime);
        }
        return true;
    }
    // 上着が 1 枚はがれた時：体から落ちて、その場に残る
    void Sheds()
    {
        if (!(figure is ChiefFigure c)) return;
        while (shed < c.Shed)
        {
            int kind = shed++; if (kind > 1) { FallenCoat.Drop(shown, shown + new Vector3(0.2f * side, 0f, 0f), 2, side, "Shadow", 1, ppu, 1.25f, true); continue; }
            Vector3 from = shown + new Vector3((kind == 0 ? 0.45f : -0.35f) * side, 0.3f, 0f), to = shown + new Vector3((kind == 0 ? 1.15f : -0.95f) * side, kind == 0 ? 0.1f : 0.24f, 0f);
            FallenCoat.Drop(from, to, kind, kind == 0 ? side : -side, "Shadow", 2 + kind, ppu, 1.25f, false); ChiefFx.Slip(this);
        }
    }
    void Kin(float dt)
    {
        input.guardWind = guardFrom < 0f ? -1 : clock - guardFrom; input.sinceGuard = clock - guardedAt;
        CodeFigureView wife = null; foreach (CodeFigureView v in views.Values) if (v != null && v.figure is MothFigure) { wife = v; break; }
        float lit = wife == null ? 0f : wife.input.pray > 0 ? (float)wife.input.pray : wife.input.sincePray < 2.5 ? 1f : 0f;
        input.kin = Mathf.MoveTowards((float)input.kin, lit, dt / 0.5f);
    }

    // 獣使い：半魔の目覚め（HalfDemonSkill が発動した瞬間に呼ぶ。すぐ次の構えが重なっても、必ず角が伸びる）
    public void Waken() { if (input.demon) return; burstAt = clock; input.demon = true; }

    float turnTo; bool turning;   // SoftTurn：向きたい方・正面へ回っている途中
    void Face(float to)
    {
        if (figure.SoftTurn && placed && !input.entering) { turnTo = to; return; }
        turnTo = to; if (to == side) return;
        side = to;
        if (figure.Symmetric) mover.Mirror(); else mover.Turned(figure.TurnYaw);   // 正面を通って振り向く
    }

    // ★ 2026-12-26 四本足の動物の足の運び。熊は、前足が着くたびに土が舞う
    void Step(float dots)
    {
        double before = input.phase; input.phase += (input.back ? -dots : dots) / figure.Cycle(speed) / grow;
        if (figure is BearFigure && System.Math.Floor(before * 2) != System.Math.Floor(input.phase * 2))
            SkillParticles.Burst(shown + new Vector3(-side * 0.3f, 0.02f, 0f), new Color(0.6f, 0.52f, 0.4f, 0.55f), 3, 0.7f, 0.35f, 0.09f, -0.1f);
    }
    void Place(float dt)
    {
        // 足元：部品の絵の下のはし。浮く・沈むは登場の芝居の分だけ写す
        Bounds b = parts.BodyBounds;
        Vector3 off = parts.actActive ? parts.actRootOffset : Vector3.zero;
        // 化かし・脱兎の跳びは描く側で跳ぶので、前の絵の上下は写さない（影まで浮いてしまう）
        float foot = b.min.y;
        if (figure.Flies) { float y = foot - enemy.transform.position.y; restFoot = placed ? Mathf.Lerp(restFoot, y, Time.deltaTime) : y; foot = enemy.transform.position.y + restFoot; }
        else if (input.trick > 0 || input.sinceTrick < 0.6 || hopping) foot = enemy.transform.position.y + restFoot; else restFoot = foot - enemy.transform.position.y;
        Vector3 at = new Vector3(enemy.transform.position.x + off.x, foot + off.y, enemy.transform.position.z);
        // 進んだ長さの分だけ足を動かす（足がすべらない）
        if (placed && (input.walking || input.rush)) { Vector3 d = at - shown; input.distance += (d.x * side > Mathf.Abs(d.y) ? -1 : 1) * d.magnitude * ppu; Step(((d.x * side > Mathf.Abs(d.y) && !figure.FacesTravel) || input.away ? -1f : 1f) * d.magnitude * ppu); }   // side が +1 の時は左が前。後ろへ下がる時は逆に歩く
        shown = at; placed = true;
        transform.position = shown + Vector3.up * jump;
        grow = lantern != null && !figure.OwnSize ? Mathf.Abs(enemy.transform.lossyScale.y) : 1f;
        transform.localScale = new Vector3(side * grow, grow, 1f);
        shadow.transform.position = shown;
    }

    // ★ 2026-12-26 門（StageScenery.Gate）を通り抜けて手前に立っているボス：軒より上の所だけ、屋根より手前にもう 1 枚重ねる。
    //   くぐっている間は屋根の下のまま。体ごと手前に出すと、当たった武器まで隠れるので、重なる所だけにする
    SpriteRenderer roofTop; int roofRow = -1; float roofIn;
    void OverRoof()
    {
        bool past = figure.Heavy && body.enabled && StageScenery.Gate(shown.y, out float foot, out float eaves) && shown.y < foot + (roofIn > 0f ? 0.8f : 0f);   // 一度抜けたら、のけぞって少し戻っても手前のまま
        roofIn = past ? Mathf.MoveTowards(roofIn, 1f, Time.deltaTime / 0.25f) : 0f;
        int row = 0;
        if (past) { StageScenery.Gate(shown.y, out _, out eaves); row = Mathf.Clamp(Mathf.FloorToInt((eaves - transform.position.y) / grow * ppu) + CodeFigure.H - CodeFigure.GroundY, 0, CodeFigure.H); }
        if (!past || row >= CodeFigure.H) { if (roofTop != null) roofTop.enabled = false; return; }
        if (roofTop == null) { roofTop = new GameObject("OverRoof").AddComponent<SpriteRenderer>(); roofTop.transform.SetParent(transform, false); RenderLayers.Set(roofTop, StageScenery.OverLayer); roofTop.sortingOrder = StageScenery.OverOrder + 1; }
        if (row != roofRow)
        {
            roofRow = row; int h = CodeFigure.H - row; if (roofTop.sprite != null) Destroy(roofTop.sprite);
            roofTop.sprite = Sprite.Create(texture, new Rect(0, row, CodeFigure.W, h), new Vector2(CodeFigure.CenterX / (float)CodeFigure.W, (CodeFigure.H - CodeFigure.GroundY - row) / (float)h), ppu, 0, SpriteMeshType.FullRect);
        }
        roofTop.enabled = true; roofTop.sharedMaterial = body.sharedMaterial; Color c = body.color; c.a *= roofIn; roofTop.color = c;
        body.GetPropertyBlock(block); roofTop.SetPropertyBlock(block);
    }

    // 点滅・薄さ・縁の光を、今の部品から写す。体は元の色のまま（魔物化しない）
    void MirrorLook()
    {
        if (source == null) { body.enabled = false; return; }
        body.enabled = drawn && source.enabled && source.gameObject.activeInHierarchy;
        body.sharedMaterial = source.sharedMaterial;
        Color c = Color.Lerp(Color.white, new Color(0.36f, 0.45f, 0.49f), hide); c.a = source.color.a * Mathf.Lerp(1f, 0.6f, hide) * enterAlpha;
        // ★ 2026-12-25 ボスの登場の間は、ほかの敵を消しておく（寄ったカメラに写り込んでいた）
        bool uncalled = !called && enemy.bossMove == null && parts.IsBeast && Awaited(); if (uncalled) aside = 0f;   // ★ 2026-12-27 獣使いの獣：笛で呼ばれるまで姿を出さない
        aside = Mathf.MoveTowards(aside, (StageCinematics.BossOnStage || uncalled) && enemy.bossMove == null && !enemy.hasEntrance && !called ? 0f : 1f, Time.unscaledDeltaTime / 0.3f);
        c.a *= aside;
        body.color = c;

        source.GetPropertyBlock(block);
        float flash = block.GetFloat(FlashId), glow = block.GetFloat(OutlineGlowId), glitch = block.GetFloat(GlitchId);
        Color outline = block.GetColor(OutlineColorId);
        body.GetPropertyBlock(block);
        block.SetFloat(SilhouetteId, 0f); block.SetFloat(FlashId, flash); block.SetFloat(OutlineGlowId, glow); block.SetFloat(GlitchId, glitch);
        block.SetColor(OutlineColorId, outline);
        block.SetFloat(OutlineOnId, visual.SkillOutlineOn ? 1f : 0f);   // 魔物の赤い縁は出さず、スキルの構え・強化の縁だけ
        body.SetPropertyBlock(block);

        Color sc = ActorShadow.ShadowColor; sc.a *= c.a * Mathf.Clamp01(1f - jump * 0.3f);
        sc.a *= 1f - hide;
        shadow.color = sc; shadow.enabled = body.enabled;
        PlaceLights(c.a * (1f - hide));
    }

    // 決めの形へ向かって体を進め、形が変わっていたら描き直す
    void Redraw(float dt)
    {
        CodeFigure.Shot goal = figure.Motion(input);
        if (figure.SoftTurn && !dead)   // ★ 2026-12-27 正面へ回ってから裏返す（本・手が反対側へ飛ばない）。笛・本の途中では向きを変えない
        {
            if (turnTo == 0f || turnTo == side) turning = false; else if (!TamerStill && !input.entering) turning = true;
            if (turning) goal.yaw = 1.75;
        }
        CodeFigure.Shot shot = mover.Step(goal, dt);
        if (turning && shot.yaw > 1.5) { side = turnTo; turning = false; mover.Turned(1.5); shot.yaw = 1.5; }
        drawTimer += Time.unscaledDeltaTime;
        if (frameNow != Time.frameCount) { frameNow = Time.frameCount; madeNow = 0; msNow = 0; }
        if (drawn && (drawTimer < DrawEvery || (!figure.Heavy && !dead && madeNow >= LightPerFrame))) return;
        long key = shot.Key();
        if (drawn && key == drawnKey) return;
        drawnKey = key; drawTimer = 0f; drawn = true;
        watch.Restart();
        figure.Draw(shot); Sheds();
        texture.LoadRawTextureData(figure.Pixels);
        texture.Apply(false, false);
        if (ghost == null && figure.Weapon.paint != null) ghost = SwingGhost.Attach(transform, ppu);
        if (ghost != null) ghost.Feed(figure.Weapon, input.melee && input.sinceStrike > -0.06 && input.sinceStrike < 0.3 || input.guards > 0 && input.sinceGuard < 0.2);
        CodeFigure.P m = figure.Muzzle;
        headTop = (float)(CodeFigure.GroundY - figure.Eye.y + (figure.Heavy ? 34 : 12)) / ppu;
        muzzle = new Vector3((float)(m.x - CodeFigure.CenterX) / ppu, (float)(CodeFigure.GroundY - m.y) / ppu, 0f);
        if (lantern != null) { lamp = new Vector2((float)(lantern.Lamp.x - CodeFigure.CenterX) / ppu, (float)(CodeFigure.GroundY - lantern.Lamp.y) / ppu); lampLight = (float)lantern.LampLight; }
        watch.Stop();
        double ms = watch.Elapsed.TotalMilliseconds;
        if (!figure.Heavy) madeNow++;
        made++; msNow += ms; sumMs += ms; if (msNow > peakMs) peakMs = msNow;
    }

    Vector3 At(CodeFigure.P p) => transform.position + new Vector3((float)(p.x - CodeFigure.CenterX) / ppu * side, (float)(CodeFigure.GroundY - p.y) / ppu, 0f) * grow;
    // ─── 弾が出る所・撃ってよい時 ───
    public Vector3 Muzzle => transform.position + new Vector3(muzzle.x * side, muzzle.y, 0f) * grow;
    // ★ 2026-12-27 獣使い：笛の先・本で撃つ・登場で呼ばれた獣
    public Vector3 CrackAt => At(figure.Eye2); public Vector3 HornAt => figure is TamerFigure t ? At(t.HornTip) : Muzzle; public Vector3 SeamAt(int k) => figure is TamerFigure t ? At(t.SeamAt(k)) : PictureCenter;
    public bool IsTamerFigure => figure is TamerFigure;
    public void Howl() => howledAt = clock;   // 狼：頭を空へ上げて吠える（群猟を使っていない時も）
    float hazeAt;
    public Vector3 FluteTip => figure is TamerFigure t ? At(t.Tip) : Muzzle;
    public static bool IsTamer(EnemyController e) => For(e) is CodeFigureView v && v.figure is TamerFigure;
    // 獣使いが、これから登場の芝居で獣を呼ぶ所か（1 コマに 1 回だけ調べる）
    static int awaitedFrame = -1; static bool awaited;
    static bool Awaited()
    {
        if (awaitedFrame == Time.frameCount) return awaited; awaitedFrame = Time.frameCount; awaited = false;
        if (StageCinematics.BossBusy) foreach (EnemyController e in EnemyController.Active) if (e != null && For(e) is CodeFigureView v && v.figure is TamerFigure && e.hasEntrance && !v.entered) awaited = true;
        return awaited;
    }
    public bool Blowing => input.sinceFlute < 1.2;   // 長い一音を吹いている
    public bool TamerStill => figure is TamerFigure && (parts.PoseNow != EnemyPartsVisual.SkillPose.None || input.flute > 0 || input.sinceFlute < 1.75 || input.sinceBurst < 1.4 || input.aiming && (input.pull >= 0.02 || input.sinceRelease < 0.5));
    [System.NonSerialized] public bool called;   // 登場の芝居の中で、闇から出て来る（ほかの敵は消したまま）
    public bool IsGateFigure => figure is GatekeeperFigure;
    public static bool IsGate(EnemyController e) { CodeFigureView v = For(e); return v != null && v.figure is GatekeeperFigure; }
    public static float ThrowSeconds(EnemyController e, float usual) => IsGate(e) ? (float)(For(e).input.great ? GatekeeperFigure.GreatTime : GatekeeperFigure.ThrowTime) : For(e) is CodeFigureView h && h.figure is HunterFigure ? (float)HunterFigure.Cycle1 : usual;   // 門番：持ち替えて振りかぶる分、構えが長い（攻撃の間隔は変えない）
    // 次に投げるのは 3 本目の大槍か（EnemyWeapon が投げ始める前に呼ぶ）
    int greatStep;
    public static bool ReadyGreat(EnemyController e, bool great) { if (!IsGate(e)) return false; CodeFigureView v = For(e); v.input.great = great; v.greatStep = 0; return great; }
    public static float GreatPause(EnemyController e) => IsGate(e) && For(e).input.great ? 0.35f : 0f;   // 大槍を投げた後は、起き上がるまで動かない
    void GreatFx()
    {
        if (!input.great) return; bool wind = input.aiming && input.pull > 0.01;
        if (greatStep == 0 && wind && input.sinceAim >= GatekeeperFigure.Tug1) { greatStep = 1; BellToll.Tug(this, false); }
        else if (greatStep == 1 && wind && input.sinceAim >= GatekeeperFigure.Tug2) { greatStep = 2; BellToll.Tug(this, true); }
        else if (greatStep == 2 && !wind && input.sinceRelease < 0.2) { greatStep = 3; BellToll.Heave(this); }
    }
    public Vector3 Butt => figure is GatekeeperFigure g ? At(g.Butt) : Feet;   // 門番：槍の石突き
    public static Vector3 MuzzleOf(EnemyController e, Vector3 fallback)
    {
        CodeFigureView v = For(e);
        return v != null && v.drawn ? v.Muzzle : fallback;
    }
    // 撃ち始めてよいか。跳んでいる・片膝・スキルの構え・突きの間は撃たない
    //   撃つ間は立ち止まるので、続けて撃つ敵が遠くに居続けないように、合間に必ず歩く番を入れる：
    //   間合いより遠いうちは 1 発ごとに 1.2 秒、間合いに入ってからは 0.6 秒（連射の速い弓は 3 発ごと）。ボスは自分の間隔のまま
    const float WalkFar = 1.2f, WalkNear = 0.6f;
    int shots; float walked;
    public void ShotBegan() { shots++; walked = 0f; }
    public static bool MayShoot(EnemyController e, float cooldown)
    {
        CodeFigureView v = For(e);
        if (v == null) return true;
        if (v.parts.moveActive || v.parts.actActive || v.input.melee || v.parts.PoseNow != EnemyPartsVisual.SkillPose.None) return false;
        if (v.figure is GatekeeperFigure && ((e.bossMove != null && e.bossMove.Acting) || v.input.lunge > 0 || v.input.thrust || v.input.stopped || v.input.broken || v.grip >= 0f)) return false;   // ★ 2026-12-26 門番：大技・よろけ・崩れの間は槍を投げない
        if (v.figure is GatekeeperFigure && StageScenery.Gate(v.Feet.y, out float roof, out _) && v.Feet.y >= roof) return false;   // 門の屋根の下では振りかぶりが隠れるので、くぐり抜けてから投げる
        if (e.bossMove != null || v.shots == 0) return true;
        PlayerController p = PlayerController.Current;
        bool far = p != null && Vector2.Distance(p.transform.position, e.transform.position) > e.keepDistanceRange + 0.5f;
        if (!far && v.shots < (cooldown < 1f ? 3 : 1)) return true;
        if (v.walked < (far ? WalkFar : WalkNear)) return false;
        v.shots = 0;
        return true;
    }
    // 見えない本物の武器を、撃つ動きの間だけ描いた矢・杖の先へ重ねる（魔法陣・光・弾が、そこから出る）
    void CarryWeapon()
    {
        if (!drawn || !aiming || input.melee || parts.actActive || !visual.HeldBusy) return;
        SpriteRenderer w = visual.GetHeldWeaponRenderer(0);
        if (w != null) w.transform.position = Muzzle;
    }

    void Report()
    {
        if (reporter == null) { reporter = this; frames = 0; }
        if (reporter != this || ++frames < 60) return;
        report = $"コードの敵 {views.Count}体　平均 {sumMs / frames:0.00}ms・最大 {peakMs:0.0}ms　描いた {made}枚／{frames}コマ";
        frames = made = 0; sumMs = peakMs = 0;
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
        transform.localScale = new Vector3(side * grow, grow, 1f);
        transform.position = shown; jump = 0f;
        if (reporter == this) reporter = null;
        block.Clear();
        body.GetPropertyBlock(block);
        block.SetFloat(FlashId, 0f); block.SetFloat(OutlineOnId, 0f);
        body.SetPropertyBlock(block);
    }

    void DeadTick()
    {
        float t = Time.time - deadAt;
        bool act = figure.HasDeathAct;
        input.dead = t;
        if (figure is GatekeeperFigure gate) GateFall(gate, t);
        if (figure is ChiefFigure) ChiefFall(t); else if (figure is MothFigure && fallStep == 0 && t >= MothFigure.DeadOut) { fallStep = 1; ChiefFx.GoOut(this); }
        if (figure is TamerFigure) TamerFall(t);
        if (!weaponShown && t >= (act ? figure.DropAt : 0f))
        {
            // ここからは、落ちて奪われる本物の弓を見せる
            weaponShown = true;
            foreach (Renderer r in weapons) if (r != null && r.name != "BowString") r.forceRenderingOff = false;   // 弦（まっすぐな線）は、落ちる弓には付けない
        }
        // 最後の矢が昇る → 弓を落とした後、金茶の布がほどけて水に落ちる
        bool water = figure is HeronFigure;
        if (water && !arrowGone && t >= ArrowAt) { arrowGone = true; WaterFx.Spawn(WaterFx.Kind.Arrow, Muzzle, -side); }
        if (water && !clothGone && t >= ClothAt) { clothGone = true; Vector3 k = At(figure.Loose); WaterFx.Spawn(WaterFx.Kind.Cloth, new Vector3(k.x, shown.y, 0f), -side, k.y - shown.y); }
        Redraw(Time.deltaTime);
        float a = 1f - Mathf.Clamp01((t - (act ? figure.FadeFrom : SmallFadeAt)) / (act ? FadeSeconds : SmallFadeSeconds));
        if (!act && a < 1f)
        {
            body.GetPropertyBlock(block);
            block.SetFloat(DissolveId, 1f - a);
            body.SetPropertyBlock(block);
        }
        else { Color c = body.color; c.a = a; body.color = c; }
        Color sc = shadow.color; sc.a = Mathf.Min(sc.a, ActorShadow.ShadowColor.a * a); shadow.color = sc;
        PlaceLights(a);
        if (a <= 0f) Destroy(gameObject);
    }

    // ★ 2026-12-26 門番の倒れる所：鳴る・ほどける・鐘が着く。落ちる本物の槍は、手が離れる瞬間まで描いた槍に重ねておく
    int fallStep; bool spearSwapped;
    void GateFall(GatekeeperFigure g, float t)
    {
        if (!weaponShown && weapons.Count > 0 && weapons[0] is SpriteRenderer w && w.sprite != null)
        {
            Transform wt = w.transform; bool tall = w.sprite.bounds.size.y >= w.sprite.bounds.size.x; Vector3 tip = wt.TransformDirection(tall ? Vector3.up : Vector3.right); tip.z = 0f;
            if (!spearSwapped)   // 落ちる槍も、手に持っていた槍と同じ絵・同じ大きさにする（奪って飛んで来る時も）
            {
                spearSwapped = true; w.enabled = true; w.sprite = CodeShot.HeldSpear(tall);   // enabled：投げた直後に倒れると、手の槍が消えたままだった
                Vector3 now = wt.lossyScale, own = wt.localScale; wt.localScale = new Vector3(own.x * grow / Mathf.Max(0.001f, Mathf.Abs(now.x)), own.y * grow / Mathf.Max(0.001f, Mathf.Abs(now.y)), own.z);
            }
            wt.rotation = Quaternion.Euler(0f, 0f, Vector2.SignedAngle(tip, new Vector3(-side * 0.05f, 1f, 0f))) * wt.rotation;
            Vector3 at = At(g.SpearMiddle); wt.position = new Vector3(at.x, at.y, wt.position.z);
        }
        if (fallStep == 0 && t >= GatekeeperFigure.LastToll) { fallStep = 1; BellToll.Last(this); }
        if (fallStep == 1 && t >= GatekeeperFigure.Sink + 0.3f) { fallStep = 2; BellToll.Unravel(this); }
        if (fallStep == 2 && t >= GatekeeperFigure.Settle) { fallStep = 3; BellToll.Land(this); }
    }

    // ★ 2026-12-27 獣使いの倒れる所：腰の本は、落ちる瞬間まで描いた本に重ねておく。座りこむと、残っている獣が動きを止めて一度だけ吠える
    Vector3 bookSize; bool bookGrown;
    void TamerFall(float t)
    {
        if (!weaponShown && weapons.Count > 0 && weapons[0] != null) { Vector3 at = At(((TamerFigure)figure).BookAt); weapons[0].transform.position = new Vector3(at.x, at.y, weapons[0].transform.position.z); bookSize = weapons[0].transform.localScale; }
        else if (weapons.Count > 0 && weapons[0] != null && bookSize != Vector3.zero) { float k = Mathf.Clamp01((t - (float)TamerFigure.DeadDrop) / 0.35f); if (k < 1f || !bookGrown) weapons[0].transform.localScale = bookSize * Mathf.Lerp(0.5f, 1f, k); bookGrown = k >= 1f; }   // 腰の本と同じ大きさから、落ちながら奪える本の大きさへ
        if (fallStep == 0 && t >= TamerFigure.DeadBreath) { fallStep = 1; TamerFx.Silent(this); }
        if (fallStep == 1 && t >= TamerFigure.DeadSit + 0.15f) { fallStep = 2; TamerFx.Sit(this); }
        if (fallStep == 2 && t >= TamerFigure.DeadHowl)
        {
            fallStep = 3; bool any = false;
            foreach (EnemyController e in global::Beasts.EnemyBeastsIn(Feet, 20f))
            {
                if (e == null || e.IsDeadNow) continue; e.PauseMovement(1.5f); SkillStatus.Of(e).HoldAttacks(1.5f); any = true;
                if (For(e) is CodeFigureView v) { v.Howl(); WildDots.Breath(v.PictureCenter + Vector3.up * 0.35f, new Vector2(0.2f * v.FacingX, 0.9f), 4); }
            }
            if (any) Sound.PlayFirst(Sound.EnemySkill, Sound.SkillCast, 0.35f, null, 0.05f);
        }
    }

    // ★ 2026-12-27 村長の倒れる所：剣を突き立てる・崩れ落ちる。立って残る剣は、描いた剣から、奪って飛んで来る本物の剣へ入れ替わる
    public Vector3 PlantedSword => shown + new Vector3(-52f / ppu * side, 32f / ppu, 0f);
    void ChiefFall(float t)
    {
        if (fallStep == 0 && t >= ChiefFigure.Plant) { fallStep = 1; ChiefFx.Plant(this); }
        if (fallStep == 1 && t >= ChiefFigure.Slump + 0.18f) { fallStep = 2; ChiefFx.Slump(this); }
    }

    void OnGUI()
    {
        if (!ShowCost || reporter != this) return;
        if (label == null) label = new GUIStyle(GUI.skin.label) { fontSize = Mathf.RoundToInt(Screen.height * 0.014f) };
        GUI.Label(new Rect(Screen.width * 0.03f, Screen.height * 0.2f, Screen.width, Screen.height * 0.04f), report, label);
    }

    void OnDestroy()
    {
        if (!ReferenceEquals(enemy, null) && views.TryGetValue(enemy, out CodeFigureView v) && ReferenceEquals(v, this)) views.Remove(enemy);
        foreach (Renderer r in hidden) if (r != null && !dead) r.forceRenderingOff = false;
        if (reporter == this) reporter = null;
        if (body != null && body.sprite != null) Destroy(body.sprite);
        if (roofTop != null && roofTop.sprite != null) Destroy(roofTop.sprite);
        if (texture != null) Destroy(texture);
    }
}
