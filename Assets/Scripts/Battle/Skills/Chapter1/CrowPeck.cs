using UnityEngine;

// ★ 小さな鴉（2026-11-14 作り直し）
//   プレイヤーの鴉＝魔法で影から作った鴉：頭の上で粒が集まって形になる → 小さな輪を描く → 紫の尾を引いて弧を描き急降下 →
//     つつく（白く光る → 爪の跡 → 羽 → 遅さの印）→ 予告中の敵を延ばした 1 羽だけ、文字の輪を重ねて飛び回る → 紫の粒にほどける
//   敵の鴉＝本物の鴉（魔法なし）：画面の外から集まって頭の上を回る → 放たれて弧でプレイヤーへ（羽ばたきと影だけ）→
//     届くと、ため中なら ため +0.5 秒、でなければ武器の回る速さ 0.8 倍・3 秒。武器で 1 撃で落ちる（EnemyFlyer）
public class CrowPeck : MonoBehaviour
{
    enum Side { Player, Enemy }
    enum Phase { Wait, Form, Gather, Orbit, Fly, Hover, Leave, Dissolve }

    ISkillCaster owner;
    Transform anchor;          // 頭の上を回る相手（使い手）
    Component target;
    Side side;
    Phase phase = Phase.Wait;
    Sprite sprite;
    float size, damage, slow, slowTime, delayNormal, delayElite, hinderMul, hinderTime, chargeDelay;
    bool firstCrow;
    float formAt, launchAt, orbitRadius, orbitAngle, orbitSpeed, arriveIn;
    float t, phaseT, hoverTime, flySide;
    Vector3 flyStart, lastTargetPos, lastPos, gatherFrom;
    SpriteRenderer sr, shadow, rune;
    EnemyFlyer flyer;
    bool released, gathered;

    const float FormTime = 0.15f, PlayerFlyTime = 0.6f, EnemyFlyTime = 0.9f, LeaveTime = 0.8f, DissolveTime = 0.4f;
    static readonly Color Shade = new Color(0.3f, 0.15f, 0.45f, 0.9f);
    static readonly Color Trail = new Color(0.7f, 0.45f, 1f, 0.7f);
    static readonly Color Feather = new Color(0.16f, 0.12f, 0.22f, 0.95f);
    static readonly Color Rune = new Color(0.65f, 0.4f, 1f, 0.85f);

    // ━━━ プレイヤーの鴉 ━━━
    //   formAt：形になり始める時刻（発動から）　launchAt：輪を離れて飛ぶ時刻　orbitRadius：頭の上の輪の半径
    public static CrowPeck Spawn(ISkillCaster owner, Transform anchor, Sprite sprite, float size,
                                 float formAt, float launchAt, float orbitRadius, float startAngle)
    {
        GameObject obj = new GameObject("Crow_Auto");
        obj.transform.position = HeadOf(anchor);
        CrowPeck c = obj.AddComponent<CrowPeck>();
        c.owner = owner; c.anchor = anchor; c.sprite = sprite; c.size = size; c.side = Side.Player;
        c.formAt = formAt; c.launchAt = launchAt; c.orbitRadius = orbitRadius; c.orbitAngle = startAngle;
        c.orbitSpeed = 500f;
        return c;
    }

    public void Assign(Component target, float damage, float slow, float slowTime, float delayNormal, float delayElite, bool first)
    {
        this.target = target; this.damage = damage; this.slow = slow; this.slowTime = slowTime;
        this.delayNormal = delayNormal; this.delayElite = delayElite; firstCrow = first;
        lastTargetPos = SkillEffects.PosOf(target);
    }

    // ━━━ 敵の鴉 ━━━
    //   画面の外から arriveIn 秒で使い手の頭の上へ集まり、Release まで回る
    public static CrowPeck SpawnGather(ISkillCaster owner, Transform anchor, Sprite sprite, float size, float arriveIn, float startAngle)
    {
        GameObject obj = new GameObject("EnemyCrow_Auto");
        Vector3 head = HeadOf(anchor);
        float a = Random.Range(0f, Mathf.PI * 2f);
        obj.transform.position = head + new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f) * 7f;   // 画面の外
        CrowPeck c = obj.AddComponent<CrowPeck>();
        c.owner = owner; c.anchor = anchor; c.sprite = sprite; c.size = size; c.side = Side.Enemy;
        c.arriveIn = Mathf.Max(0.1f, arriveIn); c.orbitRadius = 0.5f; c.orbitAngle = startAngle; c.orbitSpeed = 300f;
        c.gatherFrom = obj.transform.position;
        c.MakeBody();
        c.phase = Phase.Gather;
        return c;
    }

    // 放つ：弧を描いてプレイヤーへ。届いたら ため +chargeDelay（ため中）か、武器の速さ hinderMul・hinderTime
    public void Release(Component target, float damage, float hinderMul, float hinderTime, float chargeDelay)
    {
        this.target = target; this.damage = damage; this.hinderMul = hinderMul; this.hinderTime = hinderTime; this.chargeDelay = chargeDelay;
        lastTargetPos = SkillEffects.PosOf(target);
        released = true;
        if (phase == Phase.Orbit) StartFly();
    }

    // ほどけて消える（使い手が倒れた時など）
    public void Dissolve()
    {
        if (phase == Phase.Dissolve) return;
        if (rune != null) { Destroy(rune.gameObject); rune = null; }
        if (shadow != null) { Destroy(shadow.gameObject); shadow = null; }
        if (flyer != null) { Destroy(flyer); flyer = null; }
        phase = Phase.Dissolve; phaseT = 0f;
        Vector3 p = sr != null ? sr.bounds.center : transform.position;
        SkillParticles.Burst(p, side == Side.Player ? Shade : Feather, 10, 1.4f, 0.45f, 0.12f, side == Side.Player ? -0.3f : 0.4f);
    }

    static Vector3 HeadOf(Transform a)
    {
        if (a == null) return Vector3.zero;
        Collider2D col = a.GetComponent<Collider2D>();
        float h = col != null ? col.bounds.max.y - a.position.y + 0.35f : 1f;
        return a.position + Vector3.up * h;
    }

    void MakeBody()
    {
        sr = SkillFx.Make("Body", sprite != null ? sprite : SkillFx.Glow, transform.position, size,
            sprite != null ? Color.white : Feather, "Effect", 7, transform);
    }

    void Update()
    {
        t += Time.deltaTime;
        phaseT += Time.deltaTime;
        if (anchor == null && (phase == Phase.Wait || phase == Phase.Form || phase == Phase.Gather || phase == Phase.Orbit)) { Dissolve(); }
        switch (phase)
        {
            case Phase.Wait:
                if (t >= formAt) { phase = Phase.Form; phaseT = 0f; BeginForm(); }
                break;
            case Phase.Form: Form(); break;
            case Phase.Gather: Gather(); break;
            case Phase.Orbit: Orbit(); break;
            case Phase.Fly: Fly(); break;
            case Phase.Hover: Hover(); break;
            case Phase.Leave: Leave(); break;
            case Phase.Dissolve: DissolveTick(); break;
        }
        if (sr != null && phase != Phase.Form) Flap();
    }

    // ─── プレイヤー：粒が集まって鴉の形になる ───
    void BeginForm()
    {
        Vector3 p = OrbitPos();
        transform.position = p;
        SkillParticles.Gather(p, Shade, 0.5f, FormTime + 0.05f);
        MakeBody();
        sr.color = SkillFx.A(Color.white, 0f);
    }
    void Form()
    {
        float k = Mathf.Clamp01(phaseT / FormTime);
        transform.position = OrbitPos();
        SkillFx.SetDiameter(sr, size * Mathf.Max(0.05f, k));
        Color c = Color.Lerp(Color.white, sprite != null ? Color.white : Feather, k);
        c.a = k;
        sr.color = c;
        if (k >= 1f)
        {
            // でき上がる瞬間に目が紫に光る
            Vector3 eye = sr.bounds.center + new Vector3((sr.flipX ? -1f : 1f) * sr.bounds.size.x * 0.3f, sr.bounds.size.y * 0.1f, 0f);
            SkillFx.Burst(eye, 0.04f, 0.26f, new Color(0.8f, 0.5f, 1f, 0.95f), 0.14f, SkillFx.Glow, "Effect", 13);
            phase = Phase.Orbit; phaseT = 0f;
        }
    }

    // ─── 敵：画面の外から集まる ───
    void Gather()
    {
        float k = Mathf.Clamp01(phaseT / arriveIn);
        k = k * k * (3f - 2f * k);
        Vector3 to = OrbitPos();
        Vector3 mid = (gatherFrom + to) * 0.5f + Vector3.up * 0.8f;
        Vector3 p = Vector3.Lerp(Vector3.Lerp(gatherFrom, mid, k), Vector3.Lerp(mid, to, k), k);
        Face(p - transform.position);
        transform.position = p;
        if (k >= 1f) { gathered = true; phase = Phase.Orbit; phaseT = 0f; if (released) StartFly(); }
    }

    // ─── 頭の上の小さな輪 ───
    Vector3 OrbitPos()
    {
        float a = orbitAngle * Mathf.Deg2Rad;
        return HeadOf(anchor) + new Vector3(Mathf.Cos(a) * orbitRadius, Mathf.Sin(a) * orbitRadius * 0.45f + 0.1f, 0f);
    }
    void Orbit()
    {
        // プレイヤーの鴉：はじめの半周は速く、その後はゆっくり回りながら飛ぶ番を待つ
        float sp = side == Side.Player ? (phaseT < 0.35f ? orbitSpeed : orbitSpeed * 0.45f) : orbitSpeed;
        orbitAngle += sp * Time.deltaTime;
        Vector3 p = OrbitPos();
        Face(p - transform.position);
        transform.position = p;
        if (side == Side.Player && t >= launchAt) StartFly();
    }

    void StartFly()
    {
        phase = Phase.Fly; phaseT = 0f;
        flyStart = transform.position; lastPos = flyStart;
        flySide = Random.value < 0.5f ? -1f : 1f;
        if (side == Side.Enemy)
        {
            // 地面の影。武器で落とせる
            shadow = SkillFx.Make("CrowShadow", SkillFx.Glow, transform.position + Vector3.down * 0.5f, 0.35f, new Color(0f, 0f, 0f, 0.3f), "Shadow", 4);
            flyer = EnemyFlyer.Attach(gameObject, size * 0.5f, ShotDown);
        }
    }

    // ─── 弧を描いて飛び、最後に急降下 ───
    void Fly()
    {
        if (target != null) lastTargetPos = SkillEffects.PosOf(target);
        float dur = side == Side.Player ? PlayerFlyTime : EnemyFlyTime;
        float k = Mathf.Clamp01(phaseT / dur);
        float e = k < 0.75f ? (k / 0.75f) * 0.7f : 0.7f + 0.3f * ((k - 0.75f) / 0.25f) * ((k - 0.75f) / 0.25f);   // 最後の 1/4 で一気に落ちる
        Vector3 to = lastTargetPos + Vector3.up * 0.25f;
        Vector3 dir = (to - flyStart).normalized;
        Vector3 mid = (flyStart + to) * 0.5f + Vector3.Cross(dir, Vector3.forward) * flySide * 1.0f + Vector3.up * 0.7f;
        Vector3 p = Vector3.Lerp(Vector3.Lerp(flyStart, mid, e), Vector3.Lerp(mid, to, e), e);
        Face(p - transform.position);
        transform.position = p;
        if (side == Side.Player && (p - lastPos).sqrMagnitude > 0.0004f)
            SkillFx.Beam(lastPos, p, Trail, 0.2f, 0.06f);   // 紫の細い光の尾
        if (shadow != null) { shadow.transform.position = p + Vector3.down * 0.5f; shadow.color = new Color(0f, 0f, 0f, 0.3f * (1f - 0.5f * Mathf.Sin(e * Mathf.PI))); }
        lastPos = p;
        if (k >= 1f) Arrive();
    }

    void Arrive()
    {
        if (target == null) { Dissolve(); return; }
        if (side == Side.Player) Peck(); else Reach();
    }

    // ─── プレイヤーの鴉：つつく ───
    void Peck()
    {
        SkillEffects.Damage(owner, target, damage);
        SkillEffects.Slow(owner, target, slow, slowTime);
        Vector3 p = SkillEffects.PosOf(target) + Vector3.up * 0.2f;
        // 白く光る → 黒い爪の跡（短い 3 本の線）→ 羽が散る（遅さの印は SkillStatusVisual）
        EnemyVisualController v = target.GetComponent<EnemyVisualController>();
        if (v != null) v.Flash(0.12f);
        float baseA = Random.Range(40f, 70f) * Mathf.Deg2Rad;
        for (int i = 0; i < 3; i++)
        {
            Vector3 d = new Vector3(Mathf.Cos(baseA), Mathf.Sin(baseA), 0f) * 0.22f;
            Vector3 o = p + Vector3.Cross(d.normalized, Vector3.forward) * (i - 1) * 0.09f;
            SkillFx.Beam(o - d, o + d, new Color(0.1f, 0.05f, 0.15f, 0.9f), 0.3f, 0.05f);
        }
        SkillParticles.Burst(p, Feather, 8, 2.2f, 0.6f, 0.13f, 0.35f);
        Sound.Play(Sound.EnemySkill, 0.25f);

        // 予告中の敵をつついた 1 羽目だけ：予告を延ばし、文字の輪を重ねて飛び回る
        if (firstCrow && SkillEffects.IsWindingUp(target))
        {
            float sec = SkillEffects.IsElite(target) ? delayElite : delayNormal;
            if (SkillEffects.DelayWindup(owner, target, delayNormal, delayElite))
            {
                hoverTime = sec;
                rune = SkillFx.Make("CrowRune", MagicCircleTextures.Get(MagicCircleTextures.Style.Rune, MagicCircleTextures.Layer.Outer),
                    HeadOf(target.transform), 0.7f, Rune, "Effect", 11);
                phase = Phase.Hover; phaseT = 0f;
                return;
            }
        }
        Dissolve();
    }

    // ─── 敵の鴉：プレイヤーに届いた ───
    void Reach()
    {
        SkillEffects.Damage(owner, target, damage);
        if (SkillEffects.IsWindingUp(target))
        {
            // ため中：ためを延ばし、頭の周りを飛び回る
            SkillEffects.DelayWindup(owner, target, chargeDelay, chargeDelay);
            hoverTime = 0.5f;
            phase = Phase.Hover; phaseT = 0f;
        }
        else
        {
            // 武器の回る速さを鈍らせる（黒い羽の印は SkillStatusVisual）
            SkillEffects.Hinder(owner, target, hinderMul, hinderTime);
            SkillParticles.Burst(SkillEffects.PosOf(target) + Vector3.up * 0.4f, Feather, 6, 1.8f, 0.6f, 0.13f, 0.35f);
            BeginLeave();
        }
    }

    // ─── 相手の頭の周りを飛び回る ───
    void Hover()
    {
        if (target == null) { Dissolve(); return; }
        orbitAngle += 420f * Time.deltaTime;
        float a = orbitAngle * Mathf.Deg2Rad;
        Vector3 head = HeadOf(target.transform);
        Vector3 p = head + new Vector3(Mathf.Cos(a) * 0.5f, Mathf.Sin(a) * 0.22f + 0.1f, 0f);
        Face(p - transform.position);
        transform.position = p;
        if (rune != null)
        {
            rune.transform.position = head + Vector3.up * 0.1f;
            rune.transform.localRotation = Quaternion.Euler(0f, 0f, Time.time * 120f);
            rune.color = SkillFx.A(Rune, 0.6f + 0.3f * Mathf.Sin(Time.time * 8f));
        }
        if (shadow != null) shadow.transform.position = p + Vector3.down * 0.5f;
        if (phaseT >= hoverTime) { if (side == Side.Player) Dissolve(); else BeginLeave(); }
    }

    // ─── 敵の鴉：飛び去る ───
    Vector3 away;
    void BeginLeave()
    {
        phase = Phase.Leave; phaseT = 0f;
        away = (Vector3)(Random.insideUnitCircle.normalized + Vector2.up);
        if (flyer != null) { Destroy(flyer); flyer = null; }
    }
    void Leave()
    {
        float l = Mathf.Clamp01(phaseT / LeaveTime);
        transform.position += away * 3f * Time.deltaTime;
        if (sr != null) { Color c = sr.color; c.a = 1f - l; sr.color = c; }
        if (shadow != null) { shadow.transform.position = transform.position + Vector3.down * 0.5f; shadow.color = new Color(0f, 0f, 0f, 0.3f * (1f - l)); }
        if (l >= 1f) Destroy(gameObject);
    }

    // ─── 紫の粒にほどけて散る ───
    void DissolveTick()
    {
        float k = Mathf.Clamp01(phaseT / DissolveTime);
        if (sr != null)
        {
            Color c = sr.color; c.a = 1f - k; sr.color = c;
            sr.transform.localPosition = new Vector3(0f, k * 0.15f, 0f);
            if (side == Side.Player && Random.value < 0.5f)
                SkillParticles.Burst(sr.bounds.center + (Vector3)(Random.insideUnitCircle * 0.15f), Shade, 2, 0.8f, 0.35f, 0.1f, -0.4f);
        }
        if (k >= 1f) Destroy(gameObject);
    }

    // ─── 武器で落とされた：羽が散って消える ───
    void ShotDown(Vector3 from)
    {
        Vector3 p = sr != null ? sr.bounds.center : transform.position;
        SkillParticles.Burst(p, Feather, 14, 2.6f, 0.7f, 0.14f, 0.5f);
        SkillFx.Burst(p, 0.2f, 0.7f, new Color(1f, 1f, 1f, 0.6f), 0.15f, SkillFx.Glow);
        if (shadow != null) Destroy(shadow.gameObject);
        if (rune != null) Destroy(rune.gameObject);
        Destroy(gameObject);
    }

    void Face(Vector3 move) { if (sr != null && Mathf.Abs(move.x) > 0.001f) sr.flipX = move.x < 0f; }

    void Flap()
    {
        float f = 1f + 0.25f * Mathf.Sin(Time.time * 14f + orbitAngle * 0.01f);
        float sy = Mathf.Abs(sr.transform.localScale.y);
        sr.transform.localScale = new Vector3(sy * f, sr.transform.localScale.y, 1f);
    }

    void OnDestroy()
    {
        if (shadow != null) Destroy(shadow.gameObject);
        if (rune != null) Destroy(rune.gameObject);
    }
}
