using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// ★ 朝露の祈り（樹の巫女。2026-10-29 作り替え。2026-11-14 作り直し：docs/CHAPTER2_SKILL_REDESIGN.md §6）ドラッグ・型A「内と外を分ける結界」
//   役：場を分ける。ドラッグで半径を選ぶ（結晶から指まで。1.0〜2.3）。
//   内側の敵：縮む壁に押されて武器の輪（1.3）まで寄せられ、すくむ（0.95 より内には入れない）。外側の敵：広がる壁に押しのけられて半径＋1.5 まで遠ざかり（画面の端で止める）、遅くなる。
//   選んだ半径の所に壁がしばらく残り、内と外を行き来できない。ボス格はすくみ・遅さが半分。CT は壁が消えてから。シールド・軽減は外した
//   Lv：内側のすくみ 0.8/0.9/0.9/1.0/1.0、外側の遅さ 0.6 倍・3/3/4/4/4 秒、壁 3/3/4/4/5 秒、MP 40〜34、CT 24〜23。Lv5 動く壁に押された敵に小さなダメージ（狼の HP の 2 割）。コスト 14
//   演出：半径を選ぶ水色の円（内の敵は青く、外は白く光る）→ 頭上から朝露の光 → 選んだ円まで水色の祈りの魔法陣 → 露が立ちのぼって腰ほどの水の膜の壁 → 内へ 1 枚がはがれて縮み掃き寄せ、外へ 1 枚が広がって押しのける → 壁が残ってゆらぐ（触れると波紋）→ 霧になって晴れる
//   ★ 2026-12-11 演出を作り直し：足元に祈りの守りの魔法陣 → 頭の上に朝露がふくらむ → 落ちて波紋 → 縁が立って壁 → 寄せる波・返す波（はっきり）→ 朝日に光る水のカーテン → 霧と光の粒（docs/SKILL_FX_PLAN.md）
//   敵（樹の巫女・魔法陣あり）：両手を掲げて祈る（1.0 秒）。プレイヤーの周り（半径 1.8）の地面に水色の円 → 縮む壁が立ち、回っている武器が結晶のそばへ寄せられて 1.0 秒止まる（内側だけ）
public class DewSanctuarySkill : DragSkillBase
{
    public override SkillChannel Channels => SkillChannel.Cast | SkillChannel.Status | SkillChannel.Range | SkillChannel.Duration | (currentLevel >= 5 ? SkillChannel.Damage : SkillChannel.None);
    protected override bool StunCancelsWindup => true;

    protected override SkillCastFx.Motif CastMotif => SkillCastFx.Motif.Quiet;
    protected override float PlayerChargeTime => 1.0f;   // 2026-12-11 0.4 → 1.0（しずくがふくらむ間）
    protected override EnemyPartsVisual.SkillPose EnemyPose => EnemyPartsVisual.SkillPose.Kneel;
    protected override float DefaultEnemyWindup => 1.0f;
    protected override MagicCircleTextures.Style? CastCircle => null;   // 2026-12-11 自前の守りの魔法陣（GuardCircleFx・祈りの模様）
    protected override Color SkillColor => color;
    public override bool PlayerUsesRange => false;
    public override bool PlayerUsesDuration => false;

    [Header("=== 朝露の祈り ===")]
    [Tooltip("選べる半径の下限と上限")]
    public float minRadius = 1.0f;
    public float maxRadius = 2.3f;
    [Tooltip("内側の敵を寄せる先（武器の輪）と、それより内に入れない距離")]
    public float gatherTo = 1.3f;
    public float innerLimit = 0.95f;
    [Tooltip("外側の敵を遠ざける量（半径に足す）")]
    public float pushOut = 1.5f;
    [Tooltip("敵（巫女）：円の半径と武器が止まる秒")]
    public float enemyRadius = 1.8f;
    public float enemyWeaponStop = 1.0f;
    public Color color = new Color(0.55f, 0.9f, 1f, 0.85f);
    // 以前の値（Prefab に残っていても使わない）
    [HideInInspector] public float radius = 3.2f;
    [HideInInspector] public float duration = 5f;
    [HideInInspector] public float damageTaken = 0.7f;
    [HideInInspector] public float shieldRatio = 0.5f;
    [HideInInspector] public float enemyCastMargin = 1.5f;

    static readonly float[] StunSec = { 0.8f, 0.9f, 0.9f, 1.0f, 1.0f };
    static readonly float[] SlowSec = { 3f, 3f, 4f, 4f, 4f };
    static readonly float[] Wall = { 3f, 3f, 4f, 4f, 5f };
    const float SlowMul = 0.6f;
    static int I(int level) => Mathf.Clamp(level, 1, 5) - 1;

    float chosen = 1.6f;
    bool dragging;
    readonly List<EnemyController> tinted = new List<EnemyController>();

    public override void CollectHighlights(List<Component> into) { }   // 内外の色分けで見せる

    protected override bool AIWantsToCast() => CasterAlive && NearestOpponent(enemyRadius + 2f) != null;

    // ━━━ ドラッグ：半径を選ぶ ━━━
    float RadiusFromScreen(Vector2 screenPos)
    {
        Camera cam = Camera.main;
        if (cam == null) return chosen;
        Vector3 w = cam.ScreenToWorldPoint(new Vector3(screenPos.x, screenPos.y, Mathf.Abs(cam.transform.position.z)));
        w.z = 0f;
        return Mathf.Clamp(Vector2.Distance(w, CasterPosition), minRadius, maxRadius);
    }
    protected override void OnDragStarted(Vector2 screenPos) { dragging = true; chosen = RadiusFromScreen(screenPos); ShowRing(); }
    protected override void OnDragging(Vector2 currentPos) { chosen = RadiusFromScreen(currentPos); ShowRing(); }
    protected override void OnDragEnded(Vector2 direction) { dragging = false; ClearTint(); AimPreview.Hide(); }
    protected override void OnDragCancelled() { dragging = false; ClearTint(); AimPreview.Hide(); }
    // ★ 2026-11-15 同じスキルを重ねて装備した時、待ち時間の間は重ねた方が動く。選んだ広さも写す（写さないと前の広さで出る）
    protected override void CopyAimFrom(SkillBase other)
    {
        base.CopyAimFrom(other);
        if (other is DewSanctuarySkill d) chosen = d.chosen;
    }
    public override void ShowAimPreview(bool on) { if (!on) { ClearTint(); base.ShowAimPreview(false); } }
    public override void UpdateAimPreview(Vector2 screenDirection) { }

    void ShowRing()
    {
        if (!CasterAlive) return;
        AimPreview.ShowCircle(CasterTransform, chosen);
        // 円の内側の敵はうっすら青く、外側はうっすら白く
        foreach (EnemyController e in tinted) if (e != null) { EnemyVisualController v = e.GetComponent<EnemyVisualController>(); if (v != null) v.SetSkillOutline(null); }
        tinted.Clear();
        foreach (EnemyController e in EnemyController.Active)
        {
            if (e == null || e.IsDeadNow || !SkillEffects.OnScreen(e.transform.position, 0.05f)) continue;
            EnemyVisualController v = e.GetComponent<EnemyVisualController>();
            if (v == null) continue;
            bool inside = Vector2.Distance(e.transform.position, CasterPosition) <= chosen;
            v.SetSkillOutline(inside ? new Color(0.45f, 0.7f, 1f, 1f) : new Color(1f, 1f, 1f, 0.9f), 0.25f);
            tinted.Add(e);
        }
    }
    void ClearTint()
    {
        foreach (EnemyController e in tinted) if (e != null) { EnemyVisualController v = e.GetComponent<EnemyVisualController>(); if (v != null) v.SetSkillOutline(null); }
        tinted.Clear();
    }

    // ─── ため：足元に祈りの守りの魔法陣（一瞬で出てカチッとはまる・回らない）。頭の上に朝露のしずくがふくらむ ───
    //   ★ 2026-12-11 作り直し（開発者 案「朝露のしずくが一粒落ちる」・波ははっきり見せる）。壁が立つ所に満ちる輪の予告。
    //   敵（巫女）：魔法陣は巫女の足元、しずくはプレイヤーの真上、予告はプレイヤーの周り
    SkillRangeMark rangeWarn;
    GuardCircleFx castCircle;
    SpriteRenderer drop, dropGlow;
    Coroutine dropFx;
    Transform dropOver;
    const float DropHeight = 1.7f;

    protected override SkillCastFx.Charge BeginChargeFx(float duration)
    {
        SkillCastFx.Charge c = IsEnemyCast ? base.BeginChargeFx(duration) : null;
        ClearCharge(false);
        castCircle = GuardCircleFx.Spawn(CasterPosition + Vector3.down * 0.05f, 1.7f, SkillFx.A(IsEnemyCast ? SkillFx.WarnColor(color) : color, 0.85f), MagicCircleTextures.Style.Holy, duration * 0.55f);
        castCircle.Follow(CasterTransform, Vector3.down * 0.05f);
        dropOver = IsEnemyCast ? NearestOpponent() : CasterTransform;
        if (dropOver != null)
        {
            Color wc = IsEnemyCast ? SkillFx.WarnColor(color) : color;
            rangeWarn = SkillFx.WarnRing(dropOver.position, IsEnemyCast ? enemyRadius : chosen, SkillFx.A(wc, 0.85f), duration, dropOver);
            dropFx = StartCoroutine(GrowDrop(duration));
        }
        return c;
    }
    protected override void OnChargeCancelled() => ClearCharge(true);

    void ClearCharge(bool broken)
    {
        if (dropFx != null) { StopCoroutine(dropFx); dropFx = null; }
        if (drop != null)
        {
            if (broken) SkillParticles.Burst(drop.transform.position, color, 8, 1.2f, 0.4f, 0.08f, 1f);   // しずくが崩れてこぼれる
            KillDrop();
        }
        if (castCircle != null) { if (broken) SkillBreakFx.Shatter(castCircle.transform.position, color); castCircle.Close(broken ? 0.15f : 0.3f); castCircle = null; }
        if (rangeWarn != null) { rangeWarn.Close(); rangeWarn = null; }
    }

    void KillDrop()
    {
        if (drop != null) Destroy(drop.gameObject);
        if (dropGlow != null) Destroy(dropGlow.gameObject);
        drop = null; dropGlow = null;
    }

    Vector3 DropRest => (dropOver != null ? dropOver.position : CasterPosition) + Vector3.up * DropHeight;

    // 朝露がふくらむ：周りの空気から細かな露が集まり、ふるえながら大きくなる。朝日を受けてきらめく
    IEnumerator GrowDrop(float d)
    {
        drop = SkillFx.Make("Dew", BloomCircleFx.Teardrop, DropRest, 0.05f, SkillFx.A(Color.Lerp(color, Color.white, 0.3f), 0f), "Effect", 20);
        dropGlow = SkillFx.Make("DewGlow", SkillFx.Glow, DropRest, 0.1f, SkillFx.A(color, 0f), "Effect", 19);
        float glint = 0f;
        for (float t = 0f; t < d && drop != null; t += Time.deltaTime)
        {
            float k = t / d;
            float wob = Mathf.Sin(t * 18f) * 0.06f * (1f - k);
            drop.transform.position = DropRest + Vector3.up * 0.04f * Mathf.Sin(t * 3f);
            float size = Mathf.Lerp(0.1f, 0.55f, UiFx.OutCubic(k));
            SkillFx.SetLongestSide(drop, size);
            if (dropGlow != null) { dropGlow.transform.position = drop.transform.position + Vector3.down * size * 0.15f; SkillFx.SetDiameter(dropGlow, size * 2.6f); dropGlow.color = SkillFx.A(color, 0.55f * Mathf.Min(1f, k * 3f)); }
            drop.transform.localScale = new Vector3(drop.transform.localScale.x * (1f + wob), drop.transform.localScale.y * (1f - wob), 1f);
            drop.color = SkillFx.A(Color.Lerp(Color.white, color, 0.55f + 0.2f * Mathf.Sin(t * 5f)), Mathf.Min(1f, k * 4f));
            if (Random.value < 0.35f) StartCoroutine(Mist(DropRest, 0.9f));
            glint -= Time.deltaTime;
            if (glint <= 0f) { glint = Mathf.Lerp(0.35f, 0.12f, k); StartCoroutine(Glint(drop.transform.position + new Vector3(-0.06f, 0.08f, 0f) * (0.4f + k), 0.12f + 0.1f * k, "Effect", 21)); }
            yield return null;
        }
        dropFx = null;
    }

    // 周りから集まる細かな露
    IEnumerator Mist(Vector3 to, float r)
    {
        float a = Random.value * Mathf.PI * 2f;
        Vector3 from = to + new Vector3(Mathf.Cos(a), Mathf.Sin(a) * 0.7f, 0f) * r;
        SpriteRenderer m = SkillFx.Make("DewMist", SkillFx.Square, from, 2f / 32f, SkillFx.A(Color.white, 0f), "Effect", 19);
        for (float k = 0f; k < 1f && m != null; k += Time.deltaTime / 0.45f)
        {
            Vector3 p = Vector3.Lerp(from, to, k * k);
            m.transform.position = new Vector3(Mathf.Round(p.x * 32f) / 32f, Mathf.Round(p.y * 32f) / 32f, 0f);
            m.color = SkillFx.A(Color.Lerp(Color.white, color, 0.4f), 0.85f * Mathf.Sin(k * Mathf.PI));
            yield return null;
        }
        if (m != null) Destroy(m.gameObject);
    }

    // きらめき（朝日）：十字の星がぱっと出て消える
    IEnumerator Glint(Vector3 at, float size, string layer, int order)
    {
        SpriteRenderer s = SkillFx.Make("DewGlint", PixelSpark.Star(3), at, size, SkillFx.A(new Color(1f, 0.97f, 0.8f, 1f), 0f), layer, order);
        for (float k = 0f; k < 1f && s != null; k += Time.deltaTime / 0.35f)
        {
            SkillFx.SetLongestSide(s, size * Mathf.Sin(k * Mathf.PI));
            s.color = SkillFx.A(s.color, Mathf.Sin(k * Mathf.PI));
            yield return null;
        }
        if (s != null) Destroy(s.gameObject);
    }

    // しずくが落ちる：細長く伸びて真下へ（0.18 秒）。当たると水しぶき
    IEnumerator Fall(Vector3 ground)
    {
        if (drop == null) drop = SkillFx.Make("Dew", BloomCircleFx.Teardrop, ground + Vector3.up * DropHeight, 0.55f, SkillFx.A(color, 0.95f), "Effect", 20);
        Vector3 from = drop.transform.position;
        for (float k = 0f; k < 1f && drop != null; k += Time.deltaTime / 0.18f)
        {
            float e = k * k;
            drop.transform.position = Vector3.Lerp(from, ground + Vector3.up * 0.1f, e);
            SkillFx.SetLongestSide(drop, 0.55f);
            if (dropGlow != null) { dropGlow.transform.position = drop.transform.position; dropGlow.color = SkillFx.A(color, 0.55f * (1f - e)); }
            drop.transform.localScale = new Vector3(drop.transform.localScale.x * (1f - 0.35f * e), drop.transform.localScale.y * (1f + 0.6f * e), 1f);
            drop.color = SkillFx.A(Color.Lerp(color, Color.white, 0.2f), 1f);
            yield return null;
        }
        KillDrop();
        // 水しぶき：白い冠と、上へ跳ねる粒
        SkillFx.Burst(ground, 0.2f, 0.9f, SkillFx.A(Color.white, 0.95f), 0.2f, null, "Shadow", 9);
        SkillParticles.Burst(ground + Vector3.up * 0.1f, Color.Lerp(color, Color.white, 0.5f), 14, 2.4f, 0.45f, 0.08f, 1.6f);
    }

    // 水面の波紋：真ん中から選んだ半径まで（白い波頭＋水色の輪、2 重）
    IEnumerator Ripple(Vector3 c, float r, float time)
    {
        SpriteRenderer a = SkillFx.Make("DewRipple", SkillFx.Ring, c, 0.2f, SkillFx.A(Color.white, 0f), "Shadow", 8);
        SpriteRenderer b = SkillFx.Make("DewRipple2", SkillFx.Ring, c, 0.2f, SkillFx.A(color, 0f), "Shadow", 7);
        for (float k = 0f; k < 1f; k += Time.deltaTime / time)
        {
            float e = UiFx.OutCubic(k);
            SkillFx.SetDiameter(a, Mathf.Lerp(0.2f, r * 2f, e));
            SkillFx.SetDiameter(b, Mathf.Lerp(0.1f, r * 2f * 0.82f, e));
            a.color = SkillFx.A(Color.white, 0.95f);
            b.color = SkillFx.A(color, 0.8f * (1f - k * 0.5f));
            yield return null;
        }
        Destroy(a.gameObject); Destroy(b.gameObject);
    }

    // 寄せる波・返す波：水色の太い輪＋白い波頭（進む向きの前）＋しぶき
    class Wave
    {
        public SpriteRenderer body, crest;
        public void Set(Vector3 c, float r, float alpha, Color color, bool inward)
        {
            if (body == null) return;
            SkillFx.SetDiameter(body, r * 2f);
            SkillFx.SetDiameter(crest, Mathf.Max(0.1f, (r + (inward ? -0.07f : 0.07f)) * 2f));
            body.color = SkillFx.A(Color.Lerp(color, new Color(0.3f, 0.6f, 1f, 1f), 0.4f), 0.9f * alpha);
            crest.color = SkillFx.A(Color.white, alpha);
        }
        public void Destroy() { if (body != null) Object.Destroy(body.gameObject); if (crest != null) Object.Destroy(crest.gameObject); }
    }
    Wave MakeWave(Vector3 c, float r) => new Wave
    {
        body = SkillFx.Make("DewWave", SkillFx.Ring, c, r * 2f, SkillFx.A(color, 0f), "Shadow", 10),
        crest = SkillFx.Make("DewWaveCrest", SkillFx.Ring, c, r * 2f, SkillFx.A(Color.white, 0f), "Shadow", 11),
    };
    void Spray(Vector3 c, float r, int n, float up)
    {
        for (int i = 0; i < n; i++)
        {
            float a = Random.Range(0f, Mathf.PI * 2f);
            SkillParticles.Burst(c + new Vector3(Mathf.Cos(a) * r, Mathf.Sin(a) * r, 0f), Color.Lerp(color, Color.white, 0.6f), 1, 0.6f, 0.35f, 0.07f, up);
        }
    }

    // 縁が立ち上がる：寝た輪が選んだ半径の所から上へ昇って薄れる（＝壁が立つ）
    IEnumerator RisingRing(Vector3 c, float r, float delay, float life)
    {
        for (float w = 0f; w < delay; w += Time.deltaTime) yield return null;
        SpriteRenderer s = SkillFx.Make("DewRise", SkillFx.Ring, c, r * 2f, SkillFx.A(Color.white, 0.9f), "Effect", 6);
        for (float k = 0f; k < 1f && s != null; k += Time.deltaTime / life)
        {
            s.transform.position = c + Vector3.up * 0.55f * UiFx.OutCubic(k);
            SkillFx.SetDiameter(s, r * 2f);
            s.color = SkillFx.A(Color.Lerp(Color.white, color, k), 0.8f * (1f - k));
            yield return null;
        }
        if (s != null) Destroy(s.gameObject);
    }

    protected override void OnActivate()
    {
        if (IsEnemyCast) { StartCoroutine(EnemyWall()); return; }
        int i = I(currentLevel);
        float wall = Wall[i] * Engrave.DurationMul;
        SkillLevelData lv = LevelData;
        float dmg = currentLevel >= 5 && lv != null ? CalculateDamage(lv) : 0f;
        HoldCooldown(1.5f + wall);
        StartCoroutine(Sanctuary(CasterPosition, chosen, StunSec[i], SlowSec[i], wall, dmg));
    }

    // 膜の壁：地面の輪（縁）＋ 腰の高さの輪 ＋ 薄い中身。h＝立ち上がった高さ（0〜1）
    //   ★ 2026-12-11 地面の輪と中身は体の後ろ（Shadow）。上の輪だけ手前で、壁の高さを見せる
    class Membrane
    {
        public SpriteRenderer ring, top, fill;
        public void Set(Vector3 c, float r, float alpha, Color color, float h = 1f)
        {
            if (ring == null) return;
            ring.transform.position = c; top.transform.position = c + Vector3.up * 0.45f * h; fill.transform.position = c + Vector3.up * 0.2f * h;
            SkillFx.SetDiameter(ring, r * 2f); SkillFx.SetDiameter(top, r * 2f); SkillFx.SetDiameter(fill, r * 2f);
            ring.color = SkillFx.A(color, 0.85f * alpha); top.color = SkillFx.A(Color.Lerp(color, Color.white, 0.4f), 0.5f * alpha * h); fill.color = SkillFx.A(color, 0.12f * alpha);
        }
        public void Destroy() { if (ring != null) Object.Destroy(ring.gameObject); if (top != null) Object.Destroy(top.gameObject); if (fill != null) Object.Destroy(fill.gameObject); }
    }
    Membrane MakeMembrane(Vector3 c, float r, Color color)
    {
        Membrane m = new Membrane
        {
            ring = SkillFx.Make("DewWall", SkillFx.Ring, c, r * 2f, SkillFx.A(color, 0f), "Shadow", 6),
            top = SkillFx.Make("DewWallTop", SkillFx.Ring, c, r * 2f, SkillFx.A(color, 0f), "Effect", 7),
            fill = SkillFx.Make("DewWallFill", SkillFx.Glow, c, r * 2f, SkillFx.A(color, 0f), "Shadow", 5),
        };
        return m;
    }

    IEnumerator Sanctuary(Vector3 center, float r, float stun, float slowSec, float wall, float dmg)
    {
        if (rangeWarn != null) { rangeWarn.Close(); rangeWarn = null; }
        GuardCircleFx circle = castCircle; castCircle = null;
        if (circle != null) circle.Follow(null, Vector3.zero);
        dropFx = null;
        // しずくが落ちて魔法陣の真ん中に当たる → 波紋が選んだ半径まで広がる（0.18 ＋ 0.25 秒）
        yield return Fall(center);
        yield return Ripple(center, r, 0.25f);
        // 波紋が止まった所で縁が立ち上がって水の壁（0.25 秒）
        Membrane standing = MakeMembrane(center, r, color);
        for (int k = 0; k < 3; k++) StartCoroutine(RisingRing(center, r, k * 0.06f, 0.4f));
        for (float t = 0f; t < 0.25f; t += Time.deltaTime)
        {
            float k = t / 0.25f;
            standing.Set(center, r, k, color, UiFx.OutBack(k));
            Spray(center, r, 3, -1f);
            yield return null;
        }
        // 壁から波が 2 つに分かれる：内へ寄せる波・外へ返す波（0.5 秒）
        Wave inner = MakeWave(center, r), outer = MakeWave(center, r);
        HashSet<Component> pushed = new HashSet<Component>();
        float outerEnd = r + pushOut;
        for (float t = 0f; t < 0.5f; t += Time.deltaTime)
        {
            float k = t / 0.5f;
            float e = UiFx.InOut(k);
            float ri = Mathf.Lerp(r, gatherTo, e);
            float ro = Mathf.Lerp(r, outerEnd, e);
            inner.Set(center, ri, 1f - k * 0.3f, color, true);
            outer.Set(center, ro, 1f - k * 0.7f, color, false);
            standing.Set(center, r, 0.8f, color);
            Spray(center, ri, 2, 0.6f); Spray(center, ro, 2, 0.6f);
            foreach (Component c in SkillEffects.OpponentsIn(caster, center, outerEnd + 0.5f))
            {
                if (!(c is EnemyController en) || en.IsDeadNow) continue;
                Vector3 p = en.transform.position;
                float d = Vector2.Distance(center, p);
                Vector3 dir = d > 0.01f ? (p - center).normalized : Vector3.up;
                if (d <= r && !insideSet.Contains(c) && !outsideSet.Contains(c)) insideSet.Add(c);
                else if (d > r && !insideSet.Contains(c) && !outsideSet.Contains(c)) outsideSet.Add(c);
                if (insideSet.Contains(c) && d > ri) { en.transform.position = center + dir * Mathf.Max(ri, innerLimit); Touch(c, dmg, pushed); }
                else if (outsideSet.Contains(c) && d < ro)
                {
                    Vector3 np = center + dir * ro;
                    if (SkillEffects.OnScreen(np, -0.02f)) en.transform.position = np;
                    Touch(c, dmg, pushed);
                }
            }
            yield return null;
        }
        // 寄せる波は武器の輪で砕けて白いしぶき（寄せられた敵はすくむ）。返す波は薄れて消える
        inner.Destroy(); outer.Destroy();
        SkillFx.Burst(center, gatherTo * 2f, gatherTo * 2.5f, SkillFx.A(Color.white, 0.8f), 0.3f, null, "Shadow", 9);
        Spray(center, gatherTo, 16, -1.2f);
        for (int i = 0; i < 8; i++)
        {
            float a = i * 45f * Mathf.Deg2Rad;
            SkillFx.Burst(center + new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f) * outerEnd, 0.3f, 1.0f, SkillFx.A(Color.Lerp(color, Color.white, 0.6f), 0.35f), 0.5f, SkillFx.Glow, "Shadow", 5);
        }
        foreach (Component c in insideSet) if (c != null) { SkillEffects.Stun(caster, c, stun); }
        foreach (Component c in outsideSet) if (c != null) { SkillEffects.Slow(caster, c, SlowMul, slowSec); StartCoroutine(Drip(c, slowSec)); }
        insideSet.Clear(); outsideSet.Clear();

        // 壁が残る：朝日に光る水のカーテン。行き来できない。触れると波紋。最後の 1 秒は薄くゆらぐ
        float end = Time.time + wall, glint = 0f;
        while (Time.time < end)
        {
            float left = end - Time.time;
            float a = left < 1f ? Mathf.Lerp(0.3f, 0.8f, left) * (0.8f + 0.2f * Mathf.Sin(Time.time * 12f)) : 0.75f + 0.1f * Mathf.Sin(Time.time * 4f);
            standing.Set(center, r * (1f + 0.01f * Mathf.Sin(Time.time * 5f)), a, color);
            glint -= Time.deltaTime;
            if (glint <= 0f)
            {
                glint = 0.18f;
                float ga = Random.Range(0f, Mathf.PI * 2f);
                StartCoroutine(Glint(center + new Vector3(Mathf.Cos(ga) * r, Mathf.Sin(ga) * r + Random.Range(0.1f, 0.4f), 0f), 0.16f, "Effect", 8));
                Spray(center, r, 1, -0.8f);   // 露が立ちのぼる
            }
            foreach (Component c in SkillEffects.OpponentsIn(caster, center, r + 1.2f))
            {
                if (!(c is EnemyController en) || en.IsDeadNow) continue;
                Vector3 p = en.transform.position;
                float d = Vector2.Distance(center, p);
                Vector3 dir = d > 0.01f ? (p - center).normalized : Vector3.up;
                // 内側の敵が壁に触れる → 内に戻す／外側の敵が壁に触れる → 外に戻す
                if (d > r - 0.15f && d < r) { en.transform.position = center + dir * (r - 0.18f); TouchRipple(center + dir * r); }
                else if (d >= r && d < r + 0.15f) { en.transform.position = center + dir * (r + 0.18f); TouchRipple(center + dir * r); }
            }
            yield return null;
        }
        // 霧になって昇り、朝日の光の粒がきらめいて消える
        for (int i = 0; i < 12; i++)
        {
            float ang = i * 30f * Mathf.Deg2Rad;
            Vector3 p = center + new Vector3(Mathf.Cos(ang), Mathf.Sin(ang), 0f) * r;
            SkillFx.Burst(p + Vector3.up * 0.2f, 0.4f, 1.3f, SkillFx.A(Color.Lerp(color, Color.white, 0.6f), 0.3f), 0.7f, SkillFx.Glow, "Effect", 5);
            if (i % 2 == 0) StartCoroutine(Glint(p + Vector3.up * Random.Range(0.3f, 0.7f), 0.2f, "Effect", 8));
        }
        Spray(center, r, 18, -1.2f);
        standing.Destroy();
        if (circle != null) circle.Close(0.4f);
    }
    readonly HashSet<Component> insideSet = new HashSet<Component>(), outsideSet = new HashSet<Component>();
    float lastRipple;

    void Touch(Component c, float dmg, HashSet<Component> pushed)
    {
        if (!pushed.Add(c)) return;
        if (dmg > 0f) SkillEffects.Damage(caster, c, dmg);
        SkillParticles.Burst(SkillEffects.PosOf(c) + Vector3.up * 0.3f, color, 6, 1.5f, 0.4f, 0.08f, -0.3f);
    }
    void TouchRipple(Vector3 at)
    {
        if (Time.time - lastRipple < 0.08f) return;
        lastRipple = Time.time;
        SkillFx.Burst(at, 0.2f, 0.9f, SkillFx.A(Color.white, 0.6f), 0.3f, null, "Shadow", 9);
    }
    // 押された敵の体から青いしずくがしたたる（遅い間）
    IEnumerator Drip(Component c, float d)
    {
        for (float t = 0f; t < d && c != null; t += 0.25f)
        {
            SkillParticles.Burst(SkillEffects.PosOf(c) + new Vector3(Random.Range(-0.2f, 0.2f), 0.4f, 0f), color, 1, 0.2f, 0.5f, 0.07f, 0.8f);
            yield return new WaitForSeconds(0.25f);
        }
    }

    // ─── 敵（樹の巫女）：プレイヤーの真上からしずくが落ちる → 波紋 → 壁が立つ → 寄せる波が武器を結晶のそばへ寄せて止める ───
    IEnumerator EnemyWall()
    {
        if (rangeWarn != null) { rangeWarn.Close(); rangeWarn = null; }
        GuardCircleFx circle = castCircle; castCircle = null;
        Transform t = dropOver != null ? dropOver : NearestOpponent();
        if (t == null) { KillDrop(); if (circle != null) circle.Close(0.3f); yield break; }
        Vector3 center = t.position;
        Color wc = SkillFx.WarnColor(color);
        yield return Fall(center);
        yield return Ripple(center, enemyRadius, 0.22f);
        Membrane m = MakeMembrane(center, enemyRadius, wc);
        for (int k = 0; k < 3; k++) StartCoroutine(RisingRing(center, enemyRadius, k * 0.06f, 0.35f));
        for (float k = 0f; k < 1f; k += Time.deltaTime / 0.2f) { m.Set(center, enemyRadius, k, wc, UiFx.OutBack(k)); yield return null; }
        Wave w = MakeWave(center, enemyRadius);
        for (float k = 0f; k < 1f; k += Time.deltaTime / 0.45f)
        {
            float r = Mathf.Lerp(enemyRadius, 0.5f, UiFx.InOut(k));
            w.Set(center, r, 1f - k * 0.3f, wc, true);
            m.Set(center, enemyRadius, 1f - k, wc);
            Spray(center, r, 2, 0.6f);
            yield return null;
        }
        w.Destroy(); m.Destroy();
        SkillFx.Burst(center, 0.8f, 1.6f, SkillFx.A(Color.white, 0.8f), 0.3f, null, "Shadow", 9);
        Spray(center, 0.5f, 12, -1.2f);
        if (WeaponSlotManager.Instance != null)
            foreach (WeaponBase wpn in WeaponSlotManager.Instance.ActiveWeapons)
                if (wpn != null && wpn.gameObject.activeInHierarchy) { wpn.Hinder(0.05f, enemyWeaponStop); SkillFx.Beam(wpn.transform.position, center + Vector3.up * 0.2f, SkillFx.A(color, 0.6f), 0.3f, 0.12f); }
        yield return new WaitForSeconds(enemyWeaponStop);
        if (circle != null) circle.Close(0.4f);
    }

    protected override void OnDestroy()
    {
        base.OnDestroy();
        KillDrop();
        if (castCircle != null) castCircle.Close(0.1f);
        if (rangeWarn != null) rangeWarn.Close();
    }

    public override void Describe(List<(string label, string value)> o, SkillLevelData lv, int level)
    {
        int i = I(level);
        o.Add(("半径", $"ドラッグで選ぶ（{minRadius:0.#}〜{maxRadius:0.#}）"));
        o.Add(("内側の敵", $"武器の輪（{gatherTo:0.#}）まで寄せて{Sec(StunSec[i])}すくむ"));
        o.Add(("外側の敵", $"半径＋{pushOut:0.#}まで遠ざけて速さ{Mul(SlowMul)}・{Sec(SlowSec[i])}"));
        o.Add(("壁が残る", $"{Sec(Wall[i])}（行き来できない。ボス格はすくみ・遅さ半分）"));
        if (level >= 5) o.Add(("Lv5", "動く壁に押された敵に小さなダメージ"));
        o.Add(("CT", "壁が消えてから"));
    }
}
