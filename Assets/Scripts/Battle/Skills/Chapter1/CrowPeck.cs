using UnityEngine;

// ★ 小さな鴉（2026-11-14 作り直し）
//   プレイヤーの鴉＝魔法で影から作った鴉：頭の上で粒が集まって形になる → 小さな輪を描く → 紫の尾を引いて弧を描き急降下 →
//     つつく（白く光る → 爪の跡 → 羽 → 遅さの印）→ 予告中の敵を延ばした 1 羽だけ、文字の輪を重ねて飛び回る → 紫の粒にほどける
//   敵の鴉＝本物の鴉（魔法なし）：画面の外から集まって頭の上を回る → 放たれて弧でプレイヤーへ（羽ばたきと影だけ）→
//     届くと、ため中なら ため +0.5 秒、でなければ武器の攻撃の速さ 0.8 倍・3 秒。鴉本体が倒れる・すくむと消える（武器では落とせない）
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
    GameObject prefab, body;   // ★ 2026-11-14 鴉の絵は敵の鴉の組み上げた姿（翼が羽ばたく）。無ければ 1 枚絵
    Vector3 bodyScale = Vector3.one;
    float size, damage, slow, slowTime, delayNormal, delayElite, hinderMul, hinderTime, chargeDelay;
    bool firstCrow;
    public Vector3? formFrom;   // ★ 2026-12-14 羽が飛び出す所（足元の影の溜まり）
    float formAt, launchAt, orbitRadius, orbitAngle, orbitSpeed, arriveIn;
    float t, phaseT, hoverTime, flySide;
    Vector3 flyStart, lastTargetPos, lastPos, gatherFrom;
    SpriteRenderer sr, shadow;
    bool released, gathered;

    const float FormTime = 0.28f, PlayerFlyTime = 0.6f, EnemyFlyTime = 0.9f, LeaveTime = 0.8f, DissolveTime = 0.4f;
    static readonly Color Shade = new Color(0.3f, 0.15f, 0.45f, 0.9f);
    static readonly Color Trail = new Color(0.7f, 0.45f, 1f, 0.7f);
    static readonly Color Feather = new Color(0.16f, 0.12f, 0.22f, 0.95f);
    static readonly Color Rune = new Color(0.65f, 0.4f, 1f, 0.85f);

    // ━━━ プレイヤーの鴉 ━━━
    //   formAt：形になり始める時刻（発動から）　launchAt：輪を離れて飛ぶ時刻　orbitRadius：頭の上の輪の半径
    public static CrowPeck Spawn(ISkillCaster owner, Transform anchor, Sprite sprite, float size,
                                 float formAt, float launchAt, float orbitRadius, float startAngle, GameObject prefab = null)
    {
        GameObject obj = new GameObject("Crow_Auto");
        obj.transform.position = HeadOf(anchor);
        CrowPeck c = obj.AddComponent<CrowPeck>();
        c.owner = owner; c.anchor = anchor; c.sprite = sprite; c.size = size; c.side = Side.Player; c.prefab = prefab;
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
    public static CrowPeck SpawnGather(ISkillCaster owner, Transform anchor, Sprite sprite, float size, float arriveIn, float startAngle, GameObject prefab = null)
    {
        GameObject obj = new GameObject("EnemyCrow_Auto");
        Vector3 head = HeadOf(anchor);
        float a = Random.Range(0f, Mathf.PI * 2f);
        obj.transform.position = head + new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f) * 7f;   // 画面の外
        CrowPeck c = obj.AddComponent<CrowPeck>();
        c.owner = owner; c.anchor = anchor; c.sprite = sprite; c.size = size; c.side = Side.Enemy; c.prefab = prefab;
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
        if (shadow != null) { Destroy(shadow.gameObject); shadow = null; }
        phase = Phase.Dissolve; phaseT = 0f;
        Vector3 p = Center;
        if (side == Side.Enemy) WildDots.Burst(WildDots.Kind.Feather, p, 4, 1.4f);
        else SkillParticles.Burst(p, side == Side.Player ? Shade : Feather, 10, 1.4f, 0.45f, 0.12f, side == Side.Player ? -0.3f : 0.4f);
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
        if (prefab != null)
        {
            // 敵の鴉の組み上げた姿（EnemyPartsVisual が羽ばたかせる）。大きさは size に合わせて縮める
            body = CodeFigureView.Preview != 0 ? SmallCrow.Create(transform) : EnemyVisualClone.Create(prefab, transform.position, transform);   // ★ 2026-12-26 コードで描く鴉と同じ姿
            bodyScale = Vector3.one * (size * 1.5f);
            body.transform.localScale = bodyScale;
            StartCoroutine(LayerBody());
            return;
        }
        sr = SkillFx.Make("Body", sprite != null ? sprite : SkillFx.Glow, transform.position, size,
            sprite != null ? Color.white : Feather, "Effect", 7, transform);
    }
    // 部品は 1 フレーム後に組み上がるので、描く層を手前（Effect）へ
    System.Collections.IEnumerator LayerBody()
    {
        yield return null; yield return null;
        if (body == null) yield break;
        foreach (SpriteRenderer r in body.GetComponentsInChildren<SpriteRenderer>()) { RenderLayers.Set(r, "Effect"); r.sortingOrder += 7; }
        SetAlpha(alphaNow);
    }
    float alphaNow = 1f;
    void SetAlpha(float a)
    {
        alphaNow = a;
        if (body != null) EnemyVisualClone.Tint(body, new Color(1f, 1f, 1f, a));
        else if (sr != null) { Color c = sr.color; c.a = a; sr.color = c; }
    }
    Vector3 Center => body != null ? transform.position + Vector3.up * 0.1f : sr != null ? sr.bounds.center : transform.position;
    float BodyWidth => body != null ? 0.5f * size : sr != null ? sr.bounds.size.x : size;

    void Update()
    {
        t += Time.deltaTime;
        phaseT += Time.deltaTime;
        if (anchor == null && (phase == Phase.Wait || phase == Phase.Form || phase == Phase.Gather || phase == Phase.Orbit)) { Dissolve(); }
        // 敵の鴉：鴉本体が倒れたら、集まっている物も飛んでいる物も消える
        if (side == Side.Enemy && owner != null && !owner.IsAlive && phase != Phase.Dissolve && phase != Phase.Leave) { Dissolve(); }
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
        if (sr != null && phase != Phase.Form) Flap();   // 1 枚絵の時だけ（組み上げた姿は自分で羽ばたく）
    }

    // ─── プレイヤー：粒が集まって鴉の形になる ───
    void BeginForm()
    {
        Vector3 p = OrbitPos();
        transform.position = p;
        // ★ 2026-12-14 足元の影の溜まりから黒い羽が 6 枚、渦を巻いて舞い上がり、ここに集まって鴉になる（前の小さな文字の輪はやめた）
        Vector3 src = formFrom ?? (p + Vector3.down * 1.2f);
        for (int i = 0; i < 6; i++) StartCoroutine(FeatherIn(src, i));
        SkillParticles.Gather(p, Shade, 0.4f, FormTime + 0.05f);
        MakeBody();
        SetAlpha(0f);
        if (body != null) body.transform.localScale = bodyScale * 0.05f;
    }
    System.Collections.IEnumerator FeatherIn(Vector3 src, int i)
    {
        float a0 = i * 60f + Random.Range(-10f, 10f);
        Vector3 from = src + new Vector3(Mathf.Cos(a0 * Mathf.Deg2Rad) * 0.5f, Mathf.Sin(a0 * Mathf.Deg2Rad) * 0.2f, 0f);
        SpriteRenderer f = SkillFx.Make("CrowFeather", SkillFx.Glow, from, 0.2f, Feather, "Effect", 8);
        float native = f.sprite.bounds.size.x;
        float T = FormTime * Random.Range(0.85f, 1f);
        for (float u = 0f; u < T && f != null; u += Time.deltaTime)
        {
            float k = u / T, e = k * k;
            Vector3 to = OrbitPos();
            Vector3 side = new Vector3(Mathf.Cos((a0 + k * 300f) * Mathf.Deg2Rad), 0f, 0f) * 0.35f * (1f - k);
            f.transform.position = Vector3.Lerp(from, to, e) + side + Vector3.up * Mathf.Sin(k * Mathf.PI) * 0.3f;
            f.transform.localRotation = Quaternion.Euler(0f, 0f, a0 + u * 900f);
            float w = Mathf.Lerp(0.26f, 0.12f, k);
            f.transform.localScale = new Vector3(w / native, w * 0.38f / native, 1f);
            f.color = Color.Lerp(Feather, new Color(0.6f, 0.35f, 0.9f, 1f), k);
            yield return null;
        }
        if (f != null) Destroy(f.gameObject);
    }

    void Form()
    {
        float k = Mathf.Clamp01(phaseT / FormTime);
        transform.position = OrbitPos();
        if (body != null) body.transform.localScale = bodyScale * Mathf.Max(0.05f, k);
        else if (sr != null) SkillFx.SetDiameter(sr, size * Mathf.Max(0.05f, k));
        // 出てくる時は紫の光から、だんだん元の色に
        if (body != null) EnemyVisualClone.Tint(body, new Color(Mathf.Lerp(0.8f, 1f, k), Mathf.Lerp(0.6f, 1f, k), 1f, k));
        else if (sr != null) { Color c = Color.Lerp(Color.white, sprite != null ? Color.white : Feather, k); c.a = k; sr.color = c; }
        alphaNow = k;
        if (k >= 1f)
        {
            // でき上がる瞬間に目が紫に光る
            Vector3 eye = Center + new Vector3(0f, BodyWidth * 0.15f, 0f);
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
        if (side == Side.Enemy)   // 地面の影
            shadow = SkillFx.Make("CrowShadow", SkillFx.Glow, transform.position + Vector3.down * 0.5f, 0.35f, new Color(0f, 0f, 0f, 0.3f), "Shadow", 4);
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

        // 予告中の敵をつついた 1 羽目だけ：予告を延ばし、頭の周りを飛び回る（★ 2026-11-14 頭上の文字の輪はやめた）
        if (firstCrow && SkillEffects.IsWindingUp(target))
        {
            float sec = SkillEffects.IsElite(target) ? delayElite : delayNormal;
            if (SkillEffects.DelayWindup(owner, target, delayNormal, delayElite))
            {
                hoverTime = sec;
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
        if (shadow != null) shadow.transform.position = p + Vector3.down * 0.5f;
        if (phaseT >= hoverTime) { if (side == Side.Player) Dissolve(); else BeginLeave(); }
    }

    // ─── 敵の鴉：飛び去る ───
    Vector3 away;
    void BeginLeave()
    {
        phase = Phase.Leave; phaseT = 0f;
        away = (Vector3)(Random.insideUnitCircle.normalized + Vector2.up);
    }
    void Leave()
    {
        float l = Mathf.Clamp01(phaseT / LeaveTime);
        transform.position += away * 3f * Time.deltaTime;
        SetAlpha(1f - l);
        if (shadow != null) { shadow.transform.position = transform.position + Vector3.down * 0.5f; shadow.color = new Color(0f, 0f, 0f, 0.3f * (1f - l)); }
        if (l >= 1f) Destroy(gameObject);
    }

    // ─── 紫の粒にほどけて散る ───
    void DissolveTick()
    {
        float k = Mathf.Clamp01(phaseT / DissolveTime);
        SetAlpha(1f - k);
        Transform b = body != null ? body.transform : sr != null ? sr.transform : null;
        if (b != null) b.localPosition = new Vector3(0f, k * 0.15f, 0f);
        if (side == Side.Player && Random.value < 0.5f)
            SkillParticles.Burst(Center + (Vector3)(Random.insideUnitCircle * 0.15f), Shade, 2, 0.8f, 0.35f, 0.1f, -0.4f);
        if (k >= 1f) Destroy(gameObject);
    }

    void Face(Vector3 move)
    {
        if (Mathf.Abs(move.x) <= 0.001f) return;
        if (body != null) EnemyVisualClone.Face(body, move.x);
        else if (sr != null) sr.flipX = move.x < 0f;
    }

    void Flap()
    {
        float f = 1f + 0.25f * Mathf.Sin(Time.time * 14f + orbitAngle * 0.01f);
        float sy = Mathf.Abs(sr.transform.localScale.y);
        sr.transform.localScale = new Vector3(sy * f, sr.transform.localScale.y, 1f);
    }

    void OnDestroy()
    {
        if (shadow != null) Destroy(shadow.gameObject);
    }
}
