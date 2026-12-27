using UnityEngine;
using System.Collections.Generic;

// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
// ★ 敵の見た目を「魔物化フィルター」で制御する（依頼書 3-1）
//
// ・元のフルカラーのドット絵を、シェーダーで魔物化する（強さ0〜1）。
//   明暗を紫の濃淡に置き換え（単色化）、外側に赤紫の輪郭を付ける
// ・頭のあたりに赤く光る目を付ける。シルエットが薄れると目も消える
// ・SetSilhouette で、図鑑の解放などに合わせて色をじわっと戻せる
// ・★ 物語の状態に従う（docs/STORY_IMPL.md §4）：
//     正常・予兆の章は魔物化（予兆の章では、ときどき表示が乱れて正体の色が一瞬透ける）
//     崩壊後は図鑑Lvで色が戻る（StoryText.GetMonsterTone）。黒い霧は出さず崩れ落ちる
// ・装備している武器を、プレイヤーと同じ見た目で体の横に浮かべる（魔物化はしない）
// ・足元から黒い靄を立ちのぼらせる
// ・PlayDeathEffect で、撃破演出（霧散／倒れる）を亡骸に引き継ぐ
//
// EnemyController が自動で付けるので、Prefabに手で付ける必要はない。
// 目の位置が合わない敵だけ、Prefabに付けて overrideEyeAnchor で調整する。
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
[DisallowMultipleComponent]
public class EnemyVisualController : MonoBehaviour
{
    static readonly int SilhouetteId = Shader.PropertyToID("_Silhouette");
    static readonly int OutlineGlowId = Shader.PropertyToID("_OutlineGlow");
    static readonly int OutlineColorId = Shader.PropertyToID("_OutlineColor");
    static readonly int GlitchId = Shader.PropertyToID("_Glitch");
    static readonly int ShadowColorId = Shader.PropertyToID("_ShadowColor");
    static readonly int FlashId = Shader.PropertyToID("_Flash");
    static readonly int LightColorId = Shader.PropertyToID("_LightColor");

    [Header("=== シルエット ===")]
    [Tooltip("目標のシルエットの強さ（1=完全な影、0=元の色）。\n" +
             "下の「物語の状態に従う」をOFFにした時だけ使う。再生中に動かすと色が変わる")]
    [Range(0f, 1f)] public float silhouette = 1f;

    [Tooltip("ONなら、物語の状態（章・知覚の状態・図鑑Lv）で強さを決める\n" +
             "物語データ（EnemyProfile）が無い敵は、共通設定（EnemyVisualSettings）の値")]
    public bool useDefaultSilhouette = true;

    [Header("=== 目（この敵だけ調整したい時）===")]
    [Tooltip("ONにすると、下の値で目の位置を上書きする")]
    public bool overrideEyeAnchor = false;

    [Tooltip("目の位置。絵の範囲に対する割合（x：左0〜右1、y：下0〜上1）")]
    public Vector2 eyeAnchor = new Vector2(0.5f, 0.8f);

    [Tooltip("目を出さない（顔が見えない構図の敵など）")]
    public bool hideEyes = false;

    // 今の強さ（目標へ向かってなめらかに変わる）
    public float CurrentSilhouette => current;

    static Material sharedMaterial;
    static int materialVersion = -1;
    static Sprite eyeSprite;
    static Material eyeMaterial;

    EnemyVisualSettings settings;
    readonly List<SpriteRenderer> bodies = new List<SpriteRenderer>();
    SpriteRenderer mainBody;
    Sprite lastSprite;
    bool lastFlip;
    readonly List<SpriteRenderer> eyes = new List<SpriteRenderer>();
    MaterialPropertyBlock block;
    float current;
    float flickerSeed;

    // ★ 物語の状態
    EnemyProfile profile;
    string enemyId;
    float nextGlitchTime;
    float glitchEndTime;

    // ★ 装備している武器の属性（重複なし）。輪郭の色に使う
    readonly List<WeaponElement> weaponElements = new List<WeaponElement>();
    public IReadOnlyList<WeaponElement> WeaponElements => weaponElements;

    // ★ 体の横に浮かべている武器
    class HeldWeapon
    {
        public SpriteRenderer renderer;
        public WeaponData data;
        public Vector3 baseLocalPosition;
        public float phase;
        public bool busy;              // 攻撃の動きの最中（浮かぶ・向く処理を止める）
        public TrailRenderer trail;
        public float draw;             // 弓を引き絞っている量（0〜1。部品に分けた敵が弦を引く手に使う）
        public int shots;              // ★ 2026-12-08 撃った回数（手引書の左右交互）
        public float windup;           // ★ 2026-12-25 遠距離の構えの進み（0〜1。弓でなくても入る。コードで描く敵が読む）
        public bool swinging;          // ★ 2026-12-25 近接の動きの最中
        public float struckAt = -10f;  // ★ 2026-12-25 近接の一撃の瞬間（Time.time）
    }
    readonly List<HeldWeapon> heldWeapons = new List<HeldWeapon>();
    ParticleSystem footMist;
    static Transform playerTransform;

    void Start()
    {
        settings = EnemyVisualSettings.Instance;
        block = new MaterialPropertyBlock();
        flickerSeed = Random.value * 100f;

        EnemyController ec = GetComponent<EnemyController>();
        profile = ec != null ? ec.profile : null;
        enemyId = EncyclopediaDatabase.GetEnemyId(gameObject);
        nextGlitchTime = Time.time + Random.Range(1f, 4f);

        // 出現した時から、その時の見え方で出す（魔物化の状態からじわっと変わり始めない）
        current = TargetSilhouette();

        CollectBodies();
        AddPartBodies();
        if (BackgroundCalm.ActorShadows) ActorShadow.Attach(gameObject, bodies);   // ★ 2026-12-21 足元の影（試し撮り）
        CollectWeaponElements();
        Material material = GetSharedMaterial(settings);
        if (material != null)
            foreach (SpriteRenderer sr in bodies)
                sr.sharedMaterial = material;

        CreateEyes();
        CreateHeldWeapons();
        CreateFootMist();
        Apply();
    }

    // ─── 外から呼ぶ ───
    // ★ 近接攻撃を受けた瞬間に、一瞬だけ白く光る
    float flashTimer, flashDuration;
    // 白い点滅の強さ（1→0）。部品に分けた敵（EnemyPartsVisual）が、部品をばらけさせるのに使う
    public float FlashAmount => flashTimer > 0f ? flashTimer / flashDuration : 0f;
    // 赤い目（部品に分けた敵が、兜の揺れに合わせて動かす）
    public IReadOnlyList<SpriteRenderer> Eyes => eyes;
    public SpriteRenderer MainBody => mainBody;

    // 持っている武器（部品に分けた敵が、両手を武器の持ち手へ動かすのに使う）
    public int HeldWeaponCount => heldWeapons.Count;
    // ★ 2026-12-15 攻撃の動きの途中か（守り人の薙ぎ払いの後、食い込んだ剣を戦闘中の動きへ渡す）
    public bool HeldBusy { get { foreach (HeldWeapon w in heldWeapons) if (w.busy) return true; return false; } }
    // ★ 2026-12-15 次の一振りは、地面に食い込んだまま止める（引き抜きは BossMovement が見せる）
    [System.NonSerialized] public bool stayStuck;
    public SpriteRenderer GetHeldWeaponRenderer(int i) => i >= 0 && i < heldWeapons.Count ? heldWeapons[i].renderer : null;
    public WeaponData GetHeldWeaponData(int i) => i >= 0 && i < heldWeapons.Count ? heldWeapons[i].data : null;
    // ★ 2026-12-25 コードで描く敵（CodeFigureView）が体の形を選ぶのに読む
    // ★ 2026-12-26 投石紐の溜まり（0〜1。待つほど強い石になる。コードで描く羊飼いが、回す速さに使う）
    public float GetHeldCharge(int i)
    {
        SlingSpin s = i >= 0 && i < heldWeapons.Count && heldWeapons[i].renderer != null ? heldWeapons[i].renderer.GetComponent<SlingSpin>() : null;
        return s != null && s.charge01 != null ? Mathf.Clamp01(s.charge01()) : 0f;
    }
    public float GetHeldWindup(int i) => i >= 0 && i < heldWeapons.Count ? heldWeapons[i].windup : 0f;
    public bool GetHeldSwing(int i, out float struckAt)
    {
        bool any = i >= 0 && i < heldWeapons.Count;
        struckAt = any ? heldWeapons[i].struckAt : -10f;
        return any && heldWeapons[i].swinging;
    }
    public float GetHeldWeaponDraw(int i) => i >= 0 && i < heldWeapons.Count ? heldWeapons[i].draw : 0f;

    // ★ 2026-10-31 スキルを選んでいる間、効き目が届く敵を白く点滅させる（SkillTargetHighlight が毎フレーム呼ぶ。呼ばれなくなると消える）
    float highlight, highlightUntil;
    public void SetHighlight(float amount)
    {
        highlight = Mathf.Clamp01(amount);
        highlightUntil = Time.unscaledTime + 0.12f;
    }

    public void Flash(float duration)
    {
        flashDuration = Mathf.Max(0.01f, duration);
        flashTimer = flashDuration;
    }

    // ★ 2026-11-14 スキルの縁取り（§1-10：強化がかかった敵・味方になった獣など）。null で元に戻す。一瞬だけ（赤く）はセット＋秒数
    Color? skillOutline;
    float skillOutlineUntil = -1f;
    public void SetSkillOutline(Color? color, float seconds = -1f)
    {
        skillOutline = color;
        skillOutlineUntil = color.HasValue && seconds > 0f ? Time.time + seconds : -1f;
    }
    // ★ 2026-11-14 目の色を少しの間変える（遠吠えで速くなった敵は目が赤く光る）
    Color? skillEye;
    float skillEyeUntil;
    public void SetEyeColor(Color color, float seconds) { skillEye = color; skillEyeUntil = Time.time + seconds; }

    // ★ 2026-12-10 スキルの構えの間だけ、縁がスキルの色に脈打って光る（SkillAnnounce。状態の縁取りより前に出し、終われば元へ戻る）
    Color castOutline;
    float castOutlineUntil = -1f;
    public void SetCastOutline(Color color, float seconds) { castOutline = color; castOutlineUntil = Time.time + seconds; }
    public void ClearCastOutline() => castOutlineUntil = -1f;
    // ★ 2026-12-25 スキルの構え・強化の縁が出ているか（元の色で描く敵 CodeFigureView は、この時だけ縁を出す）
    public bool SkillOutlineOn => copyTone || Time.time < castOutlineUntil || (skillOutline.HasValue && (skillOutlineUntil < 0f || Time.time < skillOutlineUntil));

    Color OutlineColorNow()
    {
        if (Time.time < castOutlineUntil)
        {
            float k = 0.5f + 0.5f * Mathf.Sin(Time.time * 22f);
            Color c = Color.Lerp(castOutline, Color.white, 0.45f * k); c.a = 1f;
            return c;
        }
        if (skillOutline.HasValue && (skillOutlineUntil < 0f || Time.time < skillOutlineUntil)) return skillOutline.Value;
        return CurrentOutlineColor();
    }

    // シルエットの強さを変える（instant=false なら transitionSpeed でじわっと変わる）
    // ★ 2026-12-12 写しの色（分身：王子の写し）。魔物化を 1 にして、濃淡を写しの色に置き換える。white は白く光る量（はがれ出た瞬間）
    bool copyTone;
    Color copyShadow, copyLight, copyOutline;
    float copyWhite;
    public void SetCopyTone(Color shadow, Color light, Color outline, float white)
    {
        copyTone = true; copyShadow = shadow; copyLight = light; copyOutline = outline; copyWhite = Mathf.Clamp01(white);
    }

    public void SetSilhouette(float target, bool instant = false)
    {
        // 外から指定したら、物語の状態よりこの値を優先する
        useDefaultSilhouette = false;
        silhouette = Mathf.Clamp01(target);
        if (instant) current = silhouette;
    }

    void LateUpdate()
    {
        if (settings == null) return;

        // 共通設定を変えたら、全員で使っているマテリアルを作り直す
        GetSharedMaterial(settings);

        float target = TargetSilhouette();
        current = settings.transitionSpeed <= 0f
            ? target
            : Mathf.MoveTowards(current, target, settings.transitionSpeed * Time.deltaTime);

        if (mainBody != null && (mainBody.sprite != lastSprite || mainBody.flipX != lastFlip))
            PlaceEyes();

        UpdateHeldWeapons();
        UpdateFootMistAmount();
        Apply();
    }

    // ★ 足元の靄は魔物らしさの一部なので、魔物化が薄れるほど減らす（元の姿では出さない）
    void UpdateFootMistAmount()
    {
        if (footMist == null) return;
        var emission = footMist.emission;
        emission.rateOverTime = settings.footMistRate * current * current;
    }

    // 目標の強さ：確認用 ＞ 物語の状態 ＞ この敵の値
    float TargetSilhouette()
    {
        if (settings.debugOverride) return settings.debugSilhouette;
        if (!useDefaultSilhouette) return silhouette;
        if (profile == null) return settings.defaultSilhouette;

        int kills = EncyclopediaProgress.GetKills(enemyId);
        return StoryText.GetMonsterTone(profile, kills, StoryProgress.CurrentStagePerception);
    }

    // ★ 予兆（7〜8章）：数秒に一度、ほんの一瞬だけ表示が乱れる
    bool UpdateGlitch()
    {
        if (StoryProgress.CurrentStagePerception != PerceptionState.Unstable) return false;

        if (Time.time >= nextGlitchTime)
        {
            glitchEndTime = Time.time + Random.Range(0.07f, 0.16f);
            nextGlitchTime = glitchEndTime + Random.Range(2.5f, 7f);
        }
        return Time.time < glitchEndTime;
    }

    void Apply()
    {
        // 予兆の乱れの間は、魔物化が薄れて正体の色が一瞬透ける
        bool glitching = UpdateGlitch();
        float shown = glitching ? Mathf.Min(current, 0.35f) : current;

        // ★ 外側の輪郭をゆっくり明滅させる（敵ごとにタイミングをずらす）
        float outlineGlow = 1f + settings.outlinePulse *
            Mathf.Sin((Time.time * settings.outlinePulseSpeed + flickerSeed) * Mathf.PI * 2f);
        Color outlineColor = OutlineColorNow();   // ★ 2026-11-14 スキルの縁取りがあればそれ

        // ★ クラスごとの色味（D は灰紫、C は紫、B は赤紫、ボスは深紅）
        settings.GetTone(profile, out Color shadowTone, out Color lightTone);

        float flash = flashTimer > 0f ? flashTimer / flashDuration : 0f;
        if (flashTimer > 0f) flashTimer -= Time.deltaTime;
        if (copyTone) { shadowTone = copyShadow; lightTone = copyLight; outlineColor = copyOutline; shown = 1f; flash = Mathf.Max(flash, copyWhite); }
        if (BackgroundCalm.EnemyLift)   // ★ 2026-12-21 試し撮り：背景より明るい体・強い縁（docs/BACKGROUND_READABILITY_PLAN.md 案 A の 3）
        {
            lightTone = new Color(Mathf.Min(1f, lightTone.r * 1.35f + 0.08f), Mathf.Min(1f, lightTone.g * 1.35f + 0.08f), Mathf.Min(1f, lightTone.b * 1.35f + 0.08f), lightTone.a);
            outlineColor.a = 1f; outlineGlow = Mathf.Max(outlineGlow, 1.3f);
        }

        EnemyPartsVisual partsVisual = GetComponent<EnemyPartsVisual>();
        foreach (SpriteRenderer sr in bodies)
        {
            if (sr == null) continue;
            sr.GetPropertyBlock(block);
            block.SetColor(ShadowColorId, shadowTone);
            block.SetFloat(FlashId, Mathf.Max(flash * 0.85f, Time.unscaledTime < highlightUntil ? highlight : 0f));
            block.SetColor(LightColorId, lightTone);
            block.SetFloat(SilhouetteId, shown);
            block.SetFloat(GlitchId, glitching ? 0.8f : 0f);
            block.SetFloat(OutlineGlowId, partsVisual != null && partsVisual.HidesOutline(sr) ? 0f : outlineGlow);
            block.SetColor(OutlineColorId, outlineColor);
            sr.SetPropertyBlock(block);
        }

        // 目：シルエットが濃いほど見える。少しゆらめかせる
        float flicker = 1f - settings.eyeFlicker * (0.5f + 0.5f * Mathf.Sin((Time.time + flickerSeed) * 7.3f))
                            * Mathf.PerlinNoise(Time.time * 2f, flickerSeed);
        Color c = skillEye.HasValue && Time.time < skillEyeUntil ? skillEye.Value : settings.eyeColor;   // ★ 2026-11-14 スキルで目の色が変わる（遠吠えのリスク：赤く光る）
        c.a *= Mathf.SmoothStep(0f, 1f, shown) * flicker;
        // ★ 絵に目が描かれている素材なら、自動の目は出さない（シェーダーで絵の目を光らせる）
        bool drawnEyes = mainBody != null && settings.spritesWithDrawnEyes.Contains(mainBody.sprite);
        foreach (SpriteRenderer eye in eyes)
        {
            if (eye == null) continue;
            eye.enabled = settings.showEyes && !hideEyes && !drawnEyes && c.a > 0.01f;
            eye.color = c;
        }
    }

    // ─── 装備している武器を体の横に浮かべる ───
    // 見た目は WeaponData.weaponSprite（プレイヤーが持つ時と同じ画像）。
    // 奪う対象がひと目でわかるよう、魔物化フィルターはかけない。
    // 1本目は右、2本目は左…と交互に、胴体に重ねて持たせる。
    void CreateHeldWeapons()
    {
        if (!settings.showHeldWeapons || mainBody == null) return;

        List<WeaponData> datas = new List<WeaponData>();
        foreach (EnemyWeapon w in GetComponentsInChildren<EnemyWeapon>(true))
            if (w.weaponData != null) datas.Add(w.weaponData);
        foreach (EnemyMeleeWeapon w in GetComponentsInChildren<EnemyMeleeWeapon>(true))
            if (w.weaponData != null) datas.Add(w.weaponData);

        Bounds body = mainBody.bounds;
        Vector3 rootScale = transform.lossyScale;
        float sx = Mathf.Max(Mathf.Abs(rootScale.x), 0.0001f);
        float sy = Mathf.Max(Mathf.Abs(rootScale.y), 0.0001f);

        for (int i = 0; i < datas.Count; i++)
        {
            WeaponData data = datas[i];
            Sprite sprite = data.weaponSprite != null ? data.weaponSprite : data.iconSprite;
            if (sprite == null)
            {
                Debug.LogWarning($"{gameObject.name}：武器「{data.weaponName}」に weaponSprite が無いため表示できません");
                continue;
            }

            GameObject obj = new GameObject("HeldWeapon_" + i);
            obj.transform.SetParent(transform, false);

            SpriteRenderer sr = obj.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            RenderLayers.Set(sr, RenderLayers.Get(mainBody));
            sr.sortingOrder = mainBody.sortingOrder + 2;

            // プレイヤーが持った時の大きさ（weaponScale）× 敵用の倍率。敵の拡大率は打ち消す
            Vector2 scale = data.weaponScale == Vector2.zero ? Vector2.one : data.weaponScale;
            float k = settings.heldWeaponScale * HeldExtra(data);
            obj.transform.localScale = new Vector3(scale.x * k / sx, scale.y * k / sy, 1f);

            // 胴体のあたり（右・左を交互に）。体の大きさに対する割合で決めるので、どの敵でも同じ持ち方になる
            float side = i % 2 == 0 ? 1f : -1f;
            Vector3 world = new Vector3(
                body.center.x + side * body.extents.x * settings.heldWeaponSide,
                body.center.y + body.extents.y * settings.heldWeaponHeight,
                transform.position.z);

            HeldWeapon hw = new HeldWeapon
            {
                renderer = sr,
                data = data,
                baseLocalPosition = transform.InverseTransformPoint(world),
                phase = Random.value * Mathf.PI * 2f
            };
            heldWeapons.Add(hw);
            if (data.bowString)   // ★ 2026-12-08 弦をコードで描く（2026-12-15 登場やスキルの芝居が引く時は、その引き）
            {
                EnemyPartsVisual pv = GetComponent<EnemyPartsVisual>();
                BowString.Attach(sr, () => pv != null && pv.actActive && pv.actBowPull >= 0f ? pv.actBowPull : hw.draw, BowString.ColorFor(data), BowString.EndsFor(data));
            }
        }
        UpdateHeldWeapons();

        // ★ 2026-11-11 投石紐（idleChargeMax）を持つ敵：持ち手を軸に、溜まるほど速く回す（プレイヤーと同じ見た目）
        foreach (EnemyWeapon w in GetComponentsInChildren<EnemyWeapon>(true))
        {
            if (w.weaponData == null || w.weaponData.idleChargeMax <= 1f) continue;
            HeldWeapon held = heldWeapons.Find(h => h.data == w.weaponData && h.renderer != null);
            if (held == null) continue;
            EnemyWeapon ew = w; HeldWeapon hw = held;
            SlingSpin.Attach(held.renderer, () => ew != null ? ew.IdleCharge01 : 0f, () => !hw.busy);
        }
    }

    // ゆらゆら浮かびながら、プレイヤーの方を向く
    void UpdateHeldWeapons()
    {
        if (heldWeapons.Count == 0) return;

        if (playerTransform == null)
        {
            GameObject p = GameObject.FindGameObjectWithTag("Player");
            if (p != null) playerTransform = p.transform;
        }

        EnemyPartsVisual parts = GetComponent<EnemyPartsVisual>();
        for (int i = 0; i < heldWeapons.Count; i++)
        {
            HeldWeapon w = heldWeapons[i];
            if (w.renderer == null) continue;
            if (w.busy && !(parts != null && parts.actActive && parts.actWeapon)) continue;   // ★ 2026-12-15 芝居が武器を持つ間は、攻撃の動きより芝居を優先
            Transform t = w.renderer.transform;

            // ★ 部品に分けた敵は、武器の種類に合わせて体の前に構える（両手は EnemyPartsVisual が持ち手へ動かす）
            if (parts != null && parts.enabled && playerTransform != null
                && parts.TryGetWeaponPose(w.renderer, w.data, playerTransform.position, out Vector3 holdPos, out float holdAngle))
            {
                w.baseLocalPosition = transform.InverseTransformPoint(holdPos);
                t.position = holdPos;   // 部品のまとまりの中へ移しているので、ワールド座標で置く
                t.rotation = parts.actActive || parts.pinWeapon ? Quaternion.Euler(0f, 0f, holdAngle)   // ★ 2026-12-08 登場の芝居は向きをそのまま
                    : Quaternion.Euler(0f, 0f, Mathf.MoveTowardsAngle(t.eulerAngles.z, holdAngle, 360f * Time.deltaTime));
                continue;
            }
            float hover = Mathf.Sin(Time.time * 2.2f + w.phase) * settings.heldWeaponHover;
            t.localPosition = w.baseLocalPosition + transform.InverseTransformVector(new Vector3(0f, hover, 0f));

            if (playerTransform != null)
            {
                Vector2 dir = playerTransform.position - t.position;
                if (dir.sqrMagnitude > 0.0001f)
                {
                    float target = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg + settings.heldWeaponAngleOffset;
                    float angle = Mathf.MoveTowardsAngle(t.eulerAngles.z, target, 360f * Time.deltaTime);
                    t.rotation = Quaternion.Euler(0f, 0f, angle);
                }
            }
        }
    }

    // ━━━ 遠距離攻撃の動き（プレイヤーの遠距離武器と同じ型：引き絞る・投げる・念じる・反動）━━━
    //   構えてから放つ。放つ瞬間に release（弾を出す。引数は武器の位置）を呼ぶ。
    //   その武器を浮かべていない・動きの最中・動きの無い型（Legacy）なら false（呼び出し側がその場で撃つ）
    public bool PlayHeldRangedMotion(WeaponData data, System.Func<Vector3> target, System.Action<Vector3> release)
    {
        if (data == null || data.rangedMotion == RangedMotion.Legacy) return false;
        HeldWeapon held = heldWeapons.Find(w => w.data == data && w.renderer != null);
        if (held == null || held.busy) return false;
        StartCoroutine(HeldRangedMotion(held, target, release));
        return true;
    }

    // ★ 2026-11-08 作り直しの絵：攻撃の動きの間だけ WeaponData.attackSprite に差し替える（プレイヤー側の WeaponBase と同じ）
    static void SetHeldAttackLook(HeldWeapon held, bool attacking)
    {
        if (held == null || held.renderer == null || held.data == null || held.data.attackSprite == null) return;
        Sprite want = attacking ? held.data.attackSprite : (held.data.weaponSprite != null ? held.data.weaponSprite : held.data.iconSprite);
        // ★ 2026-12-08 手引書：開く・閉じる時に、ページが舞う絵を一瞬はさむ（WeaponData.pageFrames）
        Sprite[] pages = held.data.pageFrames;
        if (pages != null && pages.Length >= 1 && pages[0] != null && want != null && (PageFlip.Pending(held.renderer) ?? held.renderer.sprite) != want)
        {
            PageFlip.Show(held.renderer, pages[0], want, 0.07f);
            return;
        }
        if (want != null && held.renderer.sprite != want) held.renderer.sprite = want;
    }

    System.Collections.IEnumerator HeldRangedMotion(HeldWeapon held, System.Func<Vector3> target, System.Action<Vector3> release)
    {
        held.busy = true;
        SetHeldAttackLook(held, true);   // ★ 2026-11-08 攻撃中だけ attackSprite（開いた本・広がる血）
        Transform t = held.renderer.transform;
        Vector3 startPos = t.position;
        float startAngle = t.eulerAngles.z;
        Vector3 holdScale = t.localScale;
        // ★ 2026-12-08（2）構えを少し長く・武器ごとの予告（RangedPose。プレイヤーの武器と共通）
        float windup = Mathf.Clamp(held.data.firingDuration + RangedPose.ExtraWindup(held.data), 0.3f, 0.95f);
        // ★ 2026-12-25 コードで描く敵は、構えてから放ち終わるまで立ち止まる（開発者「歩きながら弾を放つのは違和感がある」）
        EnemyController walker = GetComponent<EnemyController>();
        CodeFigureView figureView = CodeFigureView.For(walker);
        bool stand = figureView != null;
        windup = CodeFigureView.ThrowSeconds(walker, windup);
        if (stand) figureView.ShotBegan();
        if (stand) walker.PauseMovement(windup + CodeFigureView.HoldAfterShot + CodeFigureView.GreatPause(walker) + Mathf.Max(0, held.data.burstCount - 1) * held.data.burstInterval);

        Vector2 Aim()
        {
            Vector2 a = target() - t.position;
            return a.sqrMagnitude > 0.0001f ? a.normalized : Vector2.down;
        }

        if (held.data.rangedMotion == RangedMotion.Sling)
        {
            // ★ 2026-11-12 投石紐：持ち手を軸に少なくとも一回転して、石が狙いの方を向いた所で放つ（回すのは SlingSpin）
            SlingSpin spin = held.renderer.GetComponent<SlingSpin>();
            float dur = 0.5f, t0 = Time.time;
            if (spin != null) { spin.aim = () => Aim(); spin.windup = () => Time.time - t0 < dur ? (Time.time - t0) / dur : -1f; }
            while (Time.time - t0 < dur) { if (t == null) yield break; held.windup = Mathf.Clamp01((Time.time - t0) / dur + 0.02f); yield return null; }   // ★ 2026-12-26 windup：コードで描く敵（羊飼い）が読む
            held.windup = 0f;
            if (t == null) yield break;
            Vector3 stone = spin != null ? spin.StonePos : t.position;
            release(stand ? CodeFigureView.MuzzleOf(walker, stone) : stone);
            if (spin != null) spin.windup = null;
        }
        else
        {
            // 敵が歩いても武器がついて来るよう、元の位置は毎フレーム体から求める
            Transform parent = t.parent;
            Vector3 local0 = t.localPosition;
            Vector3 Base() => parent != null ? parent.TransformPoint(local0) : startPos;
            WeaponData d = held.data;
            float alt = d.motionStyle == WeaponMotionStyle.PageCast ? ((held.shots % 2 == 0) ? 1f : -1f) : 1f;
            void Apply(RangedPoseValue pose, float along, float spin, Vector2 a)
            {
                t.position = Base() + (Vector3)pose.offset;
                float baseAngle = along > 0f ? Mathf.LerpAngle(startAngle, MeleeMotionRunner.AngleAlong(held.renderer, a, settings.heldWeaponAngleOffset), along) : startAngle;
                t.rotation = Quaternion.Euler(0f, 0f, baseAngle + pose.angle + spin);
                t.localScale = holdScale * (1f + pose.scale);
            }

            if (stand) t.position = CodeFigureView.MuzzleOf(walker, t.position);   // 光が集まる所も、描いた武器に合わせる
            MagicCircleFx circle = CodeFigureView.IsTamer(walker) ? null : RangedPose.BeginCue(d, t, windup, true);   // 手引書：魔法陣
            bool peak = false, star = false;
            float drawDepth = d.motionStyle == WeaponMotionStyle.NoviceBow ? 0.55f : 1f;
            for (float e = 0f; e < windup; e += Time.deltaTime)
            {
                if (t == null) { RangedPose.ReleaseCue(circle); yield break; }
                Vector2 a = Aim();
                RangedPoseValue pose = RangedPose.Windup(d, a, alt, e, windup, Time.time, out float along, out float spin, out float hold);
                if (!peak && hold >= 0.8f) { peak = true; RangedPose.PeakCue(d, CodeFigureView.MuzzleOf(walker, t.position)); }
                if (!star && hold >= RangedPose.StarCueHold) { star = true; RangedPose.StarCue(d, CodeFigureView.MuzzleOf(walker, t.position), a, true); }   // ★ 2026-12-15 星穿ちの長弓
                Apply(pose, along, spin, a);
                held.windup = Mathf.Clamp01(e / Mathf.Max(0.01f, windup - RangedPose.StrikeTime));
                if (d.rangedMotion == RangedMotion.Draw) held.draw = Mathf.Clamp01(e / Mathf.Max(0.01f, windup - RangedPose.StrikeTime)) * drawDepth;
                yield return null;
            }
            if (t == null) { RangedPose.ReleaseCue(circle); yield break; }
            held.draw = 0f;
            held.windup = 0f;
            release(CodeFigureView.MuzzleOf(walker, t.position));   // ★ 2026-12-25 コードで描く敵は、描いた矢・杖の先から
            RangedPose.FireCue(t);   // ★ 2026-12-15 咲き種の魔導書：つぼみが弾ける
            held.shots++;
            RangedPose.ReleaseCue(circle);
            Sprite[] pagesNow = d.pageFrames;
            if (pagesNow != null && pagesNow.Length >= 2 && pagesNow[1] != null && d.attackSprite != null)
                PageFlip.Show(held.renderer, pagesNow[1], d.attackSprite, 0.09f);   // 撃つたびに真ん中のページがめくれる

            if (d.rangedMotion == RangedMotion.Throw)
            {
                // 投げた武器は一度消え、手元に新しく出てくる（ふくらんで現れる）
                held.renderer.enabled = false;
                yield return new WaitForSeconds(0.35f);
                if (t == null) yield break;
                t.position = Base();
                t.rotation = Quaternion.Euler(0f, 0f, startAngle);
                held.renderer.enabled = true;
                for (float k = 0f; k < 1f; k += Time.deltaTime / 0.15f)
                {
                    if (t == null) yield break;
                    t.position = Base();
                    t.localScale = holdScale * (1f - (1f - k) * (1f - k));
                    yield return null;
                }
            }
            else
            {
                for (float e = 0f; e < RangedPose.RecoverTime; e += Time.deltaTime)
                {
                    if (t == null) yield break;
                    Vector2 a = Aim();
                    RangedPoseValue pose = RangedPose.Recover(d, a, alt, e, out float along);
                    Apply(pose, along, 0f, a);
                    yield return null;
                }
            }
            if (t != null)
            {
                t.position = Base();
                t.rotation = Quaternion.Euler(0f, 0f, startAngle);
                t.localScale = holdScale;
            }
        }

        held.draw = 0f;
        held.windup = 0f;
        held.busy = false;
        SetHeldAttackLook(held, false);
    }

    // ★ 浮かべている武器で攻撃する（プレイヤーの近接武器と同じ型の動き。MeleeMotionRunner）
    //   一撃の瞬間に strike を呼ぶ。その武器を浮かべていない・動きの最中なら false（呼び出し側がその場で攻撃する）
    //   攻撃：体ごと踏み込み、武器は体から meleeMaxReach までしか伸ばさない。それでも遠ければ斬撃の波で届かせる
    //   防御（defend）：踏み込まず、武器は体の前（meleeDefendReach）で振るだけ
    public bool PlayHeldWeaponMotion(WeaponData data, System.Func<Vector3> target, System.Func<bool> strike,
                                     bool defend = false)
    {
        if (data == null || data.meleeMotion == MeleeMotion.Legacy) return false;
        HeldWeapon held = heldWeapons.Find(w => w.data == data && w.renderer != null);
        if (held == null || held.busy) return false;
        StartCoroutine(HeldWeaponMotion(held, target, strike, defend));
        return true;
    }

    System.Collections.IEnumerator HeldWeaponMotion(HeldWeapon held, System.Func<Vector3> target,
                                                    System.Func<bool> strike, bool defend)
    {
        held.busy = true;
        held.swinging = true;
        SetHeldAttackLook(held, true);   // ★ 2026-11-08 攻撃中だけ attackSprite（開いた本・広がる血）
        Transform t = held.renderer.transform;
        Vector3 holdScale = t.localScale;

        // 本当の目標（プレイヤー・弾）の位置
        Vector3 lastReal = target();
        Vector3 RealTarget()
        {
            Vector3 p = target();
            if (!float.IsNaN(p.x)) lastReal = p;
            return lastReal;
        }

        // 武器を振る目標：体から reach までに縮める（武器だけが遠くへ飛んでいかないように）
        float reach = defend ? settings.meleeDefendReach : settings.meleeMaxReach;
        Vector3 TargetPos()
        {
            Vector3 body = transform.position;
            Vector3 to = RealTarget() - body;
            to.z = 0f;
            float m = to.magnitude;
            return m <= reach || m < 0.0001f ? body + to : body + to / m * reach;
        }

        // ★ 2026-10-25：体ごと相手の目の前まで飛びかかり、振ってから元の位置へ戻る（攻撃も防御も）。
        //   以前は少しだけ踏み込み、届かない時は斬撃の波を飛ばしていた（射程から弾が出ているように見えた）
        EnemyController controller = GetComponent<EnemyController>();
        Vector3 lunge = Vector3.zero;
        {
            Vector3 to = RealTarget() - transform.position;
            to.z = 0f;
            float amount = defend
                ? Mathf.Clamp(to.magnitude - 0.4f, 0f, controller != null && controller.moveStyle == EnemyMoveStyle.Guard ? 0.25f : 1.2f)                          // 防御：弾の方へ少し飛び出す
                : Mathf.Clamp(to.magnitude - Mathf.Max(settings.meleeLungeMinGap, controller != null && controller.IsFolk ? controller.FolkLungeGap : 0.9f), 0f, 4f);   // 攻撃：相手の目の前まで（重ならない）
            if (amount > 0.01f) lunge = to.normalized * amount;
        }
        if (controller != null) controller.PauseMovement(2f);
        if (lunge != Vector3.zero)
        {
            // 飛びかかる：距離に合わせて時間を取り、着いてから振る
            float jump = Mathf.Clamp(lunge.magnitude * 0.07f, 0.08f, 0.22f);
            yield return MoveBody(lunge, jump);
        }

        // ★ 一撃：届く所にいれば当てる（飛びかかった後に相手が離れていたら空振り）
        System.Func<bool> strikeOrWave = () =>
        {
            held.struckAt = Time.time;
            if (!defend && Vector2.Distance(transform.position, RealTarget()) > reach + 0.6f) return false;
            return strike();
        };

        Vector2 dir = TargetPos() - t.position;
        if (dir.sqrMagnitude < 0.0001f) dir = Vector2.down;

        // 敵の武器は小さめに浮かべているので、動きもその大きさに合わせて小さくする
        float length = Mathf.Max(held.renderer.bounds.size.x, held.renderer.bounds.size.y);
        if (held.trail == null)
            held.trail = MeleeMotionRunner.CreateTrail(t, held.renderer, Color.white, 0.08f,
                RenderLayers.GetName(held.renderer), held.renderer.sortingOrder - 1);

        // ★ プレイヤーの同じ武器と同じ回数だけ振る（槍なら3回突く）。防御で振る時も同じ回数
        // ★ 2026-10-25：防御で振る時も、本来の回数だけ振る（村長の木剣なら3回）
        int slashes = MeleeWeapon.SlashCountFor(held.data, 1);
        if (held.data.twinStrike) slashes *= 2;   // ★ 2026-10-29 対の剣：相手は1人なので、2本とも同じ相手へ（2倍振る）
        int firstIndex = Random.Range(0, 2);
        EnemyPartsVisual partsV = GetComponent<EnemyPartsVisual>();
        bool master = (partsV != null && partsV.masterSword) || held.data.motionStyle == WeaponMotionStyle.MasterSword;
        // 剣を握る所（胸の前・相手の側）。持ち主の手元を中心に振る
        Vector3 Pivot()
        {
            Vector3 c = transform.position;
            if (partsV != null && partsV.enabled) { Bounds bb = partsV.BodyBounds; c = new Vector3(bb.center.x, bb.center.y + bb.extents.y * 0.05f, 0f); }
            Vector2 to = RealTarget() - c;
            return c + (Vector3)(to.sqrMagnitude > 0.0001f ? to.normalized * 0.12f : Vector2.zero);
        }
        for (int s = 0; s < slashes; s++)
        {
        if (t == null) yield break;
        // ★ 2026-12-08 剣（振り抜き）は、持ち主の手元を中心に「ねらって斬る」動き（EnemySwordMotion）。前は相手の手前の一点を中心に弧を描き、仰いでいるように見えた
        // ★ 2026-12-19 2 章の短剣・細剣（舞う連撃・払い落とし・鏡の払い）は、プレイヤーと同じ動き（MeleeMotionRunner）で振る（開発者「a」）
        WeaponMotionStyle ms = held.data.motionStyle;
        bool ownSwing = ms == WeaponMotionStyle.DaggerDance || ms == WeaponMotionStyle.LeafParry || ms == WeaponMotionStyle.MirrorParry
            || ms == WeaponMotionStyle.PickDig;   // ★ 2026-12-23 つるはしも同じ動き（肩の上から打ち下ろす）
        if (!defend && held.data.meleeMotion == MeleeMotion.Swing && !ownSwing)
        {
            EnemySwordMotion.Style style = held.data.motionStyle == WeaponMotionStyle.SickleReap ? EnemySwordMotion.Style.Reap
                : held.data.motionStyle == WeaponMotionStyle.ChildSwing ? EnemySwordMotion.Style.Child : EnemySwordMotion.Style.Kesa;
            float side = (firstIndex + s) % 2 == 0 ? 1f : -1f;
            if (master)
            {
                int k3 = s % 3;
                style = k3 == 0 ? EnemySwordMotion.Style.Kesa : k3 == 1 ? EnemySwordMotion.Style.Gyaku : EnemySwordMotion.Style.Tsuki;
                float faceX = RealTarget().x >= transform.position.x ? 1f : -1f;
                side = k3 == 1 ? -faceX : faceX;
                Vector3 step = RealTarget() - transform.position; step.z = 0f;
                if (step.magnitude > 0.75f) yield return MoveBody(step.normalized * 0.14f, 0.06f);   // 一太刀ごとに踏み込む
            }
            yield return EnemySwordMotion.Cut(t, held.renderer, Pivot, RealTarget, style, side, strikeOrWave, held.trail,
                master, settings.heldWeaponAngleOffset, held.data.bladeOnLeft);
            continue;
        }
        Vector2 dirNow = TargetPos() - t.position;
        if (dirNow.sqrMagnitude < 0.0001f) dirNow = dir;
        MeleeMotionContext c = new MeleeMotionContext
        {
            transform = t,
            motion = held.data.meleeMotion,
            targetPos = TargetPos,
            dir = dirNow.normalized,
            index = ms == WeaponMotionStyle.DaggerDance ? s : firstIndex + s,   // 振り抜きは左右交互（舞う連撃は 5 回目が大きな払いなので 0 から）
            angleOf = d => MeleeMotionRunner.AngleAlong(held.renderer, d, settings.heldWeaponAngleOffset),
            setRotation = a => t.rotation = Quaternion.Euler(0f, 0f, a),
            startAngle = t.eulerAngles.z,
            baseScale = holdScale,
            size = Mathf.Clamp(length / 1.1f, 0.5f, 1.1f) * (defend ? 0.6f : 1f),
            strike = strikeOrWave,
            trail = held.trail,
            shake = false,   // 敵の攻撃では画面を揺らさない
            origin = () => transform.position,
            renderer = held.renderer,
            bladeOnLeft = held.data.bladeOnLeft,
            style = held.data.motionStyle,   // ★ 2026-12-08 武器ごとの個性
            stayStuck = stayStuck,
        };
        yield return MeleeMotionRunner.Run(c);
        }
        bool stuckHere = stayStuck && (held.data.motionStyle == WeaponMotionStyle.TreeCleave || held.data.motionStyle == WeaponMotionStyle.GroundBreak);   // ★ 2026-12-23 親方の破城棍も
        stayStuck = false;

        // 持っていた位置へ戻る
        Vector3 from = t.position;
        for (float k = 0f; k < 1f && !stuckHere; k += Time.deltaTime / 0.15f)   // 食い込んだまま止める時は戻らない
        {
            if (t == null) yield break;
            t.position = Vector3.Lerp(from, transform.TransformPoint(held.baseLocalPosition), 1f - (1f - k) * (1f - k));
            yield return null;
        }
        if (t != null) t.localScale = holdScale;

        // 飛びかかった分だけ戻ってから、また自分で動き出す
        if (lunge != Vector3.zero) yield return MoveBody(-lunge, Mathf.Clamp(lunge.magnitude * 0.09f, 0.12f, 0.3f));
        if (controller != null) controller.PauseMovement(0f);
        held.busy = false;
        held.swinging = false;
        SetHeldAttackLook(held, false);
    }

    // 体を offset だけ、duration 秒かけて動かす（ほかの動きと重なっても崩れないよう、差分で足す）
    System.Collections.IEnumerator MoveBody(Vector3 offset, float duration)
    {
        Vector3 applied = Vector3.zero;
        for (float k = 0f; k < 1f; k += Time.deltaTime / duration)
        {
            Vector3 want = offset * (1f - (1f - k) * (1f - k));
            transform.position += want - applied;
            applied = want;
            yield return null;
        }
        transform.position += offset - applied;
    }

    // ─── 足元の黒い靄 ───
    void CreateFootMist()
    {
        if (!settings.showFootMist || mainBody == null) return;

        // 足元＝体のピボット（足元ピボットの素材）。そうでなければ見た目の下端
        Bounds b = mainBody.bounds;
        Vector3 feet = new Vector3(b.center.x, b.min.y + 0.05f, transform.position.z);
        footMist = MistParticles.CreateFootMist(transform, transform.InverseTransformPoint(feet),
                                                b.size.x * 0.7f, settings.footMistColor, settings.footMistRate);
    }

    // ─── 撃破演出 ───
    // 体の絵・目・武器を、敵から切り離した「亡骸」へ移して演出を再生する。
    // 敵本体は直後に破棄されてよい。演出できない場合は false を返す（呼び出し側で従来の演出に切り替える）
    // option：敵ごとの倒れ方（Default なら共通設定の deathStyle）
    // steals：奪取の抽選結果。持っていた武器ごとに「光って飛ぶ／落ちて崩れる」を決める
    public Transform LastRemains { get; private set; }   // ★ 2026-11-13 倒れた後の亡骸（倒れる瞬間の一言が追いかける）

    public bool PlayDeathEffect(EnemyDeathStyleOption option = EnemyDeathStyleOption.Default,
                                List<StealResult> steals = null, bool fallApart = false)
    {
        if (settings == null || mainBody == null) return false;

        EnemyDeathStyle style;
        switch (option)
        {
            case EnemyDeathStyleOption.Mist: style = EnemyDeathStyle.Mist; break;
            case EnemyDeathStyleOption.Collapse: style = EnemyDeathStyle.Collapse; break;
            case EnemyDeathStyleOption.Shatter: style = EnemyDeathStyle.Shatter; break;
            default: style = settings.deathStyle; break;
        }

        // ★ 知覚が崩壊した後は、黒い霧は出さない（黒い霧は9章で壊れる演出の1つ）。崩れ落ちる倒れ方にする
        if (style == EnemyDeathStyle.Mist && StoryProgress.CurrentStagePerception == PerceptionState.Broken)
            style = EnemyDeathStyle.Collapse;

        // ★ 部品に分けた敵：部品そのものを飛び散らせる（組み上げた姿は隠したまま、霧・目の位置に使う）
        EnemyPartsVisual parts = GetComponent<EnemyPartsVisual>();
        List<SpriteRenderer> partRenderers = parts != null ? parts.DetachForDeath() : null;
        if (partRenderers != null) foreach (SpriteRenderer sr in partRenderers) bodies.Remove(sr);

        GameObject remains = new GameObject("EnemyRemains_" + gameObject.name);
        remains.transform.position = transform.position;
        LastRemains = remains.transform;

        // 体（目は体の子なので一緒に移る）
        mainBody.transform.SetParent(remains.transform, true);

        // 持っていた武器と、その武器の抽選結果を組にする（同じ武器を2本持っていても1本ずつ対応させる）
        List<SpriteRenderer> weaponRenderers = new List<SpriteRenderer>();
        List<StealResult> weaponSteals = new List<StealResult>();
        foreach (HeldWeapon w in heldWeapons)
        {
            if (w.renderer == null) continue;
            w.renderer.transform.SetParent(remains.transform, true);
            weaponRenderers.Add(w.renderer);

            StealResult match = null;
            if (steals != null)
                match = steals.Find(s => !s.handled && s.enemyWeapon == w.data);
            if (match != null) match.handled = true;
            weaponSteals.Add(match);
        }
        heldWeapons.Clear();
        int heldCount = weaponRenderers.Count;   // ★ 2026-11-18 ここまでが手に持っていた武器（倒れる芝居で使う）

        // ★ 持っていなかった物（追加のドロップ・見た目の無い武器・能力）も、
        //   敵の体の位置から出して、同じように地面に落とす
        if (steals != null)
        {
            Bounds b = mainBody.bounds;
            foreach (StealResult s in steals)
            {
                if (!s.success || s.handled) continue;
                SpriteRenderer dropped = CreateDroppedItem(s, b.center + new Vector3(Random.Range(-0.15f, 0.15f), 0f, 0f));
                if (dropped == null) continue;
                dropped.transform.SetParent(remains.transform, true);
                weaponRenderers.Add(dropped);
                weaponSteals.Add(s);
                s.handled = true;
            }
        }

        // 足元の靄は湧くのを止め、今ある粒が消えるのを待ってから片付ける
        if (footMist != null)
        {
            footMist.transform.SetParent(null, true);
            footMist.Stop(true, ParticleSystemStopBehavior.StopEmitting);
            Destroy(footMist.gameObject, 1.6f);
            footMist = null;
        }

        EnemyDeathEffect effect = remains.AddComponent<EnemyDeathEffect>();
        effect.HeldCount = heldCount;
        effect.Init(settings, style, mainBody, eyes, weaponRenderers, weaponSteals, partRenderers != null);
        // ★ 2026-11-13 ボス・中ボス（登場の演出がある敵）：一度に飛び散らせず、目の光が消えてから
        //   腕・頭・武器が順に体から外れて転がり落ち、最後に胴が崩れる。部品が無い敵は今まで通り
        if (fallApart && partRenderers != null && partRenderers.Count > 0)
            effect.AddPartsFallingApart(partRenderers, parts != null ? parts.DetachedRoles : null,
                profile != null ? profile.deathAct : BossDeathAct.None);   // ★ 2026-11-18 ボスごとの倒れる芝居
        else if (partRenderers != null) effect.AddParts(partRenderers);

        CodeFigureView figure = CodeFigureView.For(GetComponent<EnemyController>());   // ★ 2026-12-24 コードで描く敵の試し
        if (figure != null) { figure.OnBossDeath(); effect.drawnByCode = true; if (figure.IsGateFigure) effect.DropLater(1.46f); else if (figure.IsTamerFigure) effect.LayBook((float)TamerFigure.DeadDrop, 4.3f); else effect.StandSword(figure.PlantedSword, (float)ChiefFigure.LetSword); }

        bodies.Remove(mainBody);
        mainBody = null;
        enabled = false;
        return true;
    }

    // 持っていなかった物の見た目を作る。武器は持った時と同じ大きさ、能力はアイコン
    SpriteRenderer CreateDroppedItem(StealResult s, Vector3 position)
    {
        if (s.weapon != null && s.weapon.weaponSprite != null)
        {
            GameObject obj = new GameObject("DroppedWeapon");
            obj.transform.position = position;
            SpriteRenderer sr = obj.AddComponent<SpriteRenderer>();
            sr.sprite = s.weapon.weaponSprite;
            Vector2 scale = s.weapon.weaponScale == Vector2.zero ? Vector2.one : s.weapon.weaponScale;
            float k = settings.heldWeaponScale * HeldExtra(s.weapon);
            obj.transform.localScale = new Vector3(scale.x * k, scale.y * k, 1f);
            Sprite drawnLook = WeaponLook.Picture(s.weapon); if (drawnLook != null) { sr.sprite = drawnLook; obj.transform.localScale = Vector3.one * (k / WeaponBase.SizeMultiplier); }   // ★ 2026-12-27 コードで描く武器
            RenderLayers.Set(sr, RenderLayers.Get(mainBody));
            sr.sortingOrder = mainBody.sortingOrder + 2;
            return sr;
        }

        if (s.Icon == null) return null;
        SpriteRenderer icon = StolenLoot.CreateIconRenderer(s.Icon, position, 0.5f);
        RenderLayers.Set(icon, RenderLayers.Get(mainBody));
        icon.sortingOrder = mainBody.sortingOrder + 2;
        return icon;
    }

    // ─── 輪郭の色：装備している武器の属性 ───
    // 武器なし → 共通の輪郭色 / 1属性 → その色 / 2属性以上 → 交互に光る（なめらかに移り変わる）
    Color CurrentOutlineColor()
    {
        int count = weaponElements.Count;
        if (count == 0) return settings.outlineColor;
        if (count == 1) return settings.GetOutlineColor(weaponElements[0]);

        // 敵ごとにタイミングをずらす
        float cycle = (Time.time + flickerSeed) / settings.elementCycleSeconds;
        int index = Mathf.FloorToInt(cycle) % count;
        float phase = cycle - Mathf.Floor(cycle);

        Color now = settings.GetOutlineColor(weaponElements[index]);
        Color next = settings.GetOutlineColor(weaponElements[(index + 1) % count]);

        // 1色を光らせる時間の終わりの方で、次の色へ移り変わる
        float fade = settings.elementCrossfade;
        float t = fade <= 0f ? (phase >= 1f ? 1f : 0f) : Mathf.SmoothStep(0f, 1f, (phase - (1f - fade)) / fade);
        return Color.Lerp(now, next, t);
    }

    // 遠距離（EnemyWeapon）・近接（EnemyMeleeWeapon）の武器から属性を集める。
    // 武器データが未設定の場合は、各武器スクリプトと同じく物理として扱う
    void CollectWeaponElements()
    {
        weaponElements.Clear();

        foreach (EnemyWeapon weapon in GetComponentsInChildren<EnemyWeapon>(true))
            AddElement(weapon.weaponData != null ? weapon.weaponData.element : WeaponElement.Physical);

        foreach (EnemyMeleeWeapon weapon in GetComponentsInChildren<EnemyMeleeWeapon>(true))
            AddElement(weapon.weaponData != null ? weapon.weaponData.element : WeaponElement.Physical);

        // 物理 → 魔法 → 血 の順に光らせる
        weaponElements.Sort();
    }

    void AddElement(WeaponElement element)
    {
        if (!weaponElements.Contains(element))
            weaponElements.Add(element);
    }

    // 敵本体のスプライト（Enemyレイヤー）を集める。影・HPバー・自分で作った目は除く
    void CollectBodies()
    {
        bodies.Clear();
        float largest = 0f;
        foreach (SpriteRenderer sr in GetComponentsInChildren<SpriteRenderer>(true))
        {
            if (sr.sortingLayerID != UnityEngine.SortingLayer.NameToID("Enemy")) continue;
            if (sr.gameObject.name.StartsWith("EnemyEye")) continue;
            if (sr.gameObject.name.StartsWith("HeldWeapon")) continue;
            if (sr.gameObject.name.StartsWith("HangGlow")) continue;   // 部品に分けた敵の灯り（魔物化しない）
            bodies.Add(sr);

            if (sr.sprite == null || sr.GetComponentInParent<EnemyPartsVisual>() != null && sr.transform.parent != null
                && sr.transform.parent.name == "Parts") continue;   // 部品は体（いちばん大きい絵）の候補にしない
            Vector3 size = sr.bounds.size;
            if (size.x * size.y > largest)
            {
                largest = size.x * size.y;
                mainBody = sr;
            }
        }
    }

    // ★ 部品に分けた敵：部品も体として扱う（実機では部品の層が Enemy にならないことがあるので、名前で選ばずに足す）
    void AddPartBodies()
    {
        EnemyPartsVisual parts = GetComponent<EnemyPartsVisual>();
        if (parts == null) return;
        foreach (SpriteRenderer sr in parts.Renderers)
            if (!bodies.Contains(sr)) bodies.Add(sr);
    }

    // ─── 赤く光る目 ───
    void CreateEyes()
    {
        if (mainBody == null) return;

        for (int i = 0; i < 2; i++)
        {
            GameObject obj = new GameObject("EnemyEye_" + i);
            obj.transform.SetParent(mainBody.transform, false);

            SpriteRenderer sr = obj.AddComponent<SpriteRenderer>();
            sr.sprite = GetEyeSprite();
            sr.sharedMaterial = GetEyeMaterial();
            RenderLayers.Set(sr, RenderLayers.Get(mainBody));
            // ★ 本体より1つ前。Yソートより順番が優先されるので、必ず体の上に描かれる
            sr.sortingOrder = mainBody.sortingOrder + 1;
            eyes.Add(sr);
        }
        PlaceEyes();
    }

    // 絵の不透明な範囲（Tightメッシュの頂点）から、頭の位置を推定して目を置く
    void PlaceEyes()
    {
        lastSprite = mainBody.sprite;
        lastFlip = mainBody.flipX;
        if (lastSprite == null || eyes.Count < 2) return;

        Vector2 min = new Vector2(float.MaxValue, float.MaxValue);
        Vector2 max = new Vector2(float.MinValue, float.MinValue);
        foreach (Vector2 v in lastSprite.vertices)
        {
            min = Vector2.Min(min, v);
            max = Vector2.Max(max, v);
        }

        Vector2 anchor = overrideEyeAnchor ? eyeAnchor : settings.eyeAnchor;
        float x = Mathf.Lerp(min.x, max.x, anchor.x);
        float y = Mathf.Lerp(min.y, max.y, anchor.y);
        if (lastFlip) x = -x;

        // 体の拡大率を打ち消して、目の大きさ・間隔はワールド単位で揃える
        Vector3 s = mainBody.transform.lossyScale;
        float sx = Mathf.Max(Mathf.Abs(s.x), 0.0001f);
        float sy = Mathf.Max(Mathf.Abs(s.y), 0.0001f);
        float halfGap = settings.eyeSpacing * 0.5f / sx;
        float scale = settings.eyeSize / GetEyeSprite().bounds.size.x;

        for (int i = 0; i < 2; i++)
        {
            Transform t = eyes[i].transform;
            t.localPosition = new Vector3(x + (i == 0 ? -halfGap : halfGap), y, 0f);
            t.localScale = new Vector3(scale / sx, scale / sy, 1f);
        }
    }

    // ─── 共有リソース（全部の敵で1つ）───
    static Material GetSharedMaterial(EnemyVisualSettings settings)
    {
        if (settings.shader == null) return null;

        if (sharedMaterial == null)
        {
            sharedMaterial = new Material(settings.shader) { name = "EnemySilhouette (shared)" };
            materialVersion = -1;
        }

        if (materialVersion != settings.EditVersion)
        {
            sharedMaterial.SetColor("_ShadowColor", settings.shadowColor);
            sharedMaterial.SetColor("_LightColor", settings.lightColor);
            sharedMaterial.SetFloat("_ToneGain", settings.toneGain);
            sharedMaterial.SetColor("_OutlineColor", settings.outlineColor);
            sharedMaterial.SetFloat("_OutlineWidth", settings.outlineWidth);
            sharedMaterial.SetFloat("_GlowKeep", settings.glowKeep);
            sharedMaterial.SetFloat("_KeepStrength", settings.keepStrength);
            sharedMaterial.SetFloat("_KeepBoost", settings.keepBoost);
            sharedMaterial.SetColor("_KeepGlowColor", settings.keepGlowColor);
            sharedMaterial.SetFloat("_KeepGlow", settings.keepGlow);
            materialVersion = settings.EditVersion;
        }
        return sharedMaterial;
    }

    // 目のドット絵：中心が白っぽく明るく、外へ向かって赤く淡くなる（7×7）
    static Sprite GetEyeSprite()
    {
        if (eyeSprite != null) return eyeSprite;

        const int size = 7;
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
        {
            filterMode = FilterMode.Point,
            wrapMode = TextureWrapMode.Clamp,
            name = "EnemyEyeTexture"
        };

        Color[] pixels = new Color[size * size];
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float d = Mathf.Max(Mathf.Abs(x - 3), Mathf.Abs(y - 3));
                Color c;
                if (d < 0.5f) c = new Color(1f, 0.95f, 0.85f, 1f);       // 芯
                else if (d < 1.5f) c = new Color(1f, 0.55f, 0.45f, 1f);  // 明るい赤
                else if (d < 2.5f) c = new Color(1f, 0.3f, 0.25f, 0.35f); // 光のにじみ
                else c = new Color(1f, 0.2f, 0.2f, 0f);
                pixels[y * size + x] = c;
            }
        }
        tex.SetPixels(pixels);
        tex.Apply();

        eyeSprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 32f);
        eyeSprite.name = "EnemyEye";
        return eyeSprite;
    }

    static Material GetEyeMaterial()
    {
        if (eyeMaterial == null)
            eyeMaterial = new Material(Shader.Find("Sprites/Default")) { name = "EnemyEye (shared)" };
        return eyeMaterial;
    }
    // ★ 2026-12-15 敵が持つ時だけ大きくする武器（背丈ほどの長弓。開発者「弓長と王子の弓をもっと大きい長弓に。今の弓しょぼく見えてしまう」）
    public static float HeldExtra(WeaponData d)
    {
        if (d == null) return 1f;
        return d.motionStyle == WeaponMotionStyle.StarBow || d.motionStyle == WeaponMotionStyle.DawnBow ? 1.4f : 1f;
    }
}
