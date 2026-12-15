using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// ★ 朝露の祈り（樹の巫女）
//   ★ 2026-12-15 作り直し「清めの雫」（開発者 案 a・MP 少なめ）：押すと頭の上に朝露が一粒できて結晶に落ち、
//     自分にかかっている悪い効果（遅さ・すくみ・縛り・攻撃ダウン・防御ダウン・武器の遅れ）を全部消す。
//     そのあと少しの間、悪い効果を受けず、少し回復する。消した効果の印が泡になって昇り、はじけて消える
//   Lv：かからない 3/3/4/4/5 秒、回復 最大HPの 5/6/6/8/8%、MP 18/16/16/14/14、CT 20/20/18/18/16
//   敵（樹の巫女）：ひざをついて祈る間に、巫女の頭の上で朝露がふくらむ → 足元に落ちて波紋が広がり、
//     周り（半径 3）の仲間の悪い効果（群猟の印・遅さ・すくみ・縛り・防御ダウン）を消して、少しの間かからなくする
//   （前の「内と外を分ける結界」は 2026-12-15 にやめた。docs/SKILL_FX_PLAN.md）
public class DewSanctuarySkill : SkillBase
{
    public override SkillChannel Channels => SkillChannel.Cast | SkillChannel.Heal | SkillChannel.Buff | SkillChannel.Duration;
    protected override bool StunCancelsWindup => true;

    protected override SkillCastFx.Motif CastMotif => SkillCastFx.Motif.Quiet;
    protected override float PlayerChargeTime => 0.5f;   // 短いため（魔法陣だけ）。しずくは押した後にできる
    protected override EnemyPartsVisual.SkillPose EnemyPose => EnemyPartsVisual.SkillPose.Kneel;
    protected override float DefaultEnemyWindup => 1.2f;
    protected override MagicCircleTextures.Style? CastCircle => null;   // 自前の守りの魔法陣（GuardCircleFx・祈りの模様）
    protected override Color SkillColor => color;
    public override bool PlayerUsesRange => false;
    public override bool PlayerUsesDuration => false;

    [Header("=== 朝露の祈り ===")]
    [Tooltip("敵（巫女）：仲間を清める半径と、かからない秒")]
    public float enemyRadius = 3f;
    public float enemyImmune = 2.5f;
    public Color color = new Color(0.55f, 0.9f, 1f, 0.85f);
    // 以前の値（Prefab に残っていても使わない）
    [HideInInspector] public float minRadius = 1.0f, maxRadius = 2.3f, gatherTo = 1.3f, innerLimit = 0.95f, pushOut = 1.5f, enemyWeaponStop = 1.0f;
    [HideInInspector] public float radius = 3.2f, duration = 5f, damageTaken = 0.7f, shieldRatio = 0.5f, enemyCastMargin = 1.5f;

    static readonly float[] Immune = { 3f, 3f, 4f, 4f, 5f };
    static int I(int level) => Mathf.Clamp(level, 1, 5) - 1;

    public override void CollectHighlights(List<Component> into) { }

    // ━━━ 悪い効果を調べる ━━━
    static readonly List<StatusKind> tmp = new List<StatusKind>();
    static List<StatusKind> BadKinds(GameObject g)
    {
        List<StatusKind> r = new List<StatusKind>();
        StatusIcons.Collect(g, tmp);
        foreach (StatusKind k in tmp) if (StatusIcons.IsBad(k)) r.Add(k);
        return r;
    }
    static bool WeaponsHindered()
    {
        if (WeaponSlotManager.Instance == null) return false;
        foreach (WeaponBase w in WeaponSlotManager.Instance.ActiveWeapons) if (w != null && w.Hindered) return true;
        return false;
    }
    PlayerController Player => caster is PlayerSkillCaster pc ? pc.Player : null;

    // 自動で使う時（BattleControls）：自分に悪い効果がかかっている
    public bool PlayerNeedsCleanse()
    {
        PlayerController p = Player;
        return p != null && (BadKinds(p.gameObject).Count > 0 || WeaponsHindered());
    }

    // 敵（巫女）：周りの仲間に悪い効果がかかっている時だけ使う
    protected override bool AIWantsToCast()
    {
        if (!CasterAlive) return false;
        foreach (Component c in SkillEffects.AlliesIn(caster, CasterPosition, enemyRadius))
            if (c is EnemyController e && !e.IsDeadNow && BadKinds(e.gameObject).Count > 0) return true;
        return false;
    }

    // ─── ため：足元に祈りの守りの魔法陣（はまって組み上がる）。敵（巫女）は頭の上で朝露がふくらむ ───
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
        castCircle = GuardCircleFx.Spawn(CasterPosition + Vector3.down * 0.05f, 1.7f, SkillFx.A(color, 0.85f), MagicCircleTextures.Style.Holy, duration * 0.8f);
        castCircle.Follow(CasterTransform, Vector3.down * 0.05f);
        dropOver = CasterTransform;
        if (IsEnemyCast)
        {
            rangeWarn = SkillFx.WarnRing(CasterPosition, enemyRadius, SkillFx.A(color, 0.6f), duration, CasterTransform);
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

    void Spray(Vector3 c, float r, int n, float up)
    {
        for (int i = 0; i < n; i++)
        {
            float a = Random.Range(0f, Mathf.PI * 2f);
            SkillParticles.Burst(c + new Vector3(Mathf.Cos(a) * r, Mathf.Sin(a) * r, 0f), Color.Lerp(color, Color.white, 0.6f), 1, 0.6f, 0.35f, 0.07f, up);
        }
    }


    protected override void OnActivate()
    {
        if (rangeWarn != null) { rangeWarn.Close(); rangeWarn = null; }
        if (IsEnemyCast) { StartCoroutine(EnemyCleanse()); return; }
        PlayerController p = Player;
        if (p == null) return;
        int i = I(currentLevel);
        float immune = Immune[i] * Engrave.DurationMul;
        SkillLevelData lv = LevelData;
        float heal = lv != null ? CalculateHeal(lv) : p.MaxHP * 0.05f;
        HoldCooldown(0.6f);
        StartCoroutine(PlayerCleanse(p, immune, heal));
    }

    // 頭の上に朝露がさっとできて（0.22 秒）結晶に落ちる → 波紋・悪い効果が泡になってはじける → 露のきらめきをまとう
    IEnumerator PlayerCleanse(PlayerController p, float immune, float heal)
    {
        GuardCircleFx circle = castCircle; castCircle = null;
        dropOver = CasterTransform;
        yield return GrowDrop(0.22f);
        Vector3 at = CasterPosition;
        yield return Fall(at);
        if (p == null) { if (circle != null) circle.Close(0.3f); yield break; }
        at = p.transform.position;

        List<StatusKind> bad = BadKinds(p.gameObject);
        if (WeaponsHindered() && !bad.Contains(StatusKind.Slow)) bad.Add(StatusKind.Slow);
        SkillStatus st = SkillStatus.Of(p);
        if (st != null) { st.Cleanse(); st.AddStatusImmune(immune); }
        if (WeaponSlotManager.Instance != null)
            foreach (WeaponBase w in WeaponSlotManager.Instance.ActiveWeapons) if (w != null) w.ClearHinder();
        SkillEffects.Heal(caster, p, heal);

        if (circle != null) circle.RaiseWall(0.45f);
        StartCoroutine(Ripple(at, 1.4f, 0.35f));
        StartCoroutine(Ripple(at, 0.9f, 0.3f));
        if (bad.Count > 0) { CameraShake.Shake(0.03f, 0.08f); if (PlayerSlimeVisual.Current != null) PlayerSlimeVisual.Current.FlashCrystal(0.6f); }
        for (int k = 0; k < bad.Count; k++)
        {
            float x = (k - (bad.Count - 1) * 0.5f) * 0.52f;
            StartCoroutine(Bubble(p.transform, new Vector3(x, 0.45f, 0f), bad[k], k * 0.08f));
        }
        StartCoroutine(DewVeil(p, immune, 1.05f));
    }

    // ─── 敵（樹の巫女）：巫女の足元にしずくが落ちる → 波紋が広がり、届いた仲間から清められる ───
    IEnumerator EnemyCleanse()
    {
        GuardCircleFx circle = castCircle; castCircle = null;
        Vector3 at = CasterPosition;
        yield return Fall(at);
        if (circle != null) circle.RaiseWall(0.45f);
        const float spread = 0.45f;
        StartCoroutine(Ripple(at, enemyRadius, spread));
        StartCoroutine(Ripple(at, enemyRadius * 0.6f, spread * 0.8f));
        foreach (Component c in SkillEffects.AlliesIn(caster, at, enemyRadius))
            if (c is EnemyController e && !e.IsDeadNow)
                StartCoroutine(EnemyWash(e, spread * Mathf.Clamp01(Vector2.Distance(at, e.transform.position) / enemyRadius)));
    }

    IEnumerator EnemyWash(EnemyController e, float delay)
    {
        for (float w = 0f; w < delay; w += Time.deltaTime) yield return null;
        if (e == null || e.IsDeadNow) yield break;
        List<StatusKind> bad = BadKinds(e.gameObject);
        SkillStatus st = SkillStatus.Of(e);
        if (st != null) { st.Cleanse(); st.AddStatusImmune(enemyImmune); }
        e.ClearDebuffs();
        PackHuntSkill.ClearMark(e);
        for (int k = 0; k < bad.Count; k++)
            StartCoroutine(Bubble(e.transform, new Vector3((k - (bad.Count - 1) * 0.5f) * 0.5f, 0.8f, 0f), bad[k], k * 0.08f));
        StartCoroutine(DewVeil(e, enemyImmune, 0.9f));
    }

    // 悪い効果の印が泡に包まれて昇り、ゆれて、はじける（水しぶき＋きらめき）
    const float BubbleSize = 0.5f, BubbleIcon = 0.36f;
    IEnumerator Bubble(Transform who, Vector3 off, StatusKind kind, float delay)
    {
        for (float w = 0f; w < delay; w += Time.deltaTime) yield return null;
        if (who == null) yield break;
        Vector3 basePos = who.position + off;
        Sprite iconSprite = StatusIcons.Icon(kind);
        SpriteRenderer icon = iconSprite != null ? SkillFx.Make("DewBubbleIcon", iconSprite, basePos, BubbleIcon, Color.white, "Effect", 22) : null;
        SpriteRenderer shell = SkillFx.Make("DewBubble", SkillFx.Ring, basePos, BubbleSize, SkillFx.A(Color.white, 0f), "Effect", 23);
        SpriteRenderer shine = SkillFx.Make("DewBubbleShine", SkillFx.Square, basePos, 2f / 32f, SkillFx.A(Color.white, 0f), "Effect", 24);
        const float rise = 0.55f;
        Vector3 pos = basePos;
        for (float k = 0f; k < 1f; k += Time.deltaTime / rise)
        {
            if (who != null) basePos = who.position + off;
            float e = UiFx.OutCubic(k);
            pos = basePos + new Vector3(0.05f * Mathf.Sin(k * 14f + off.x * 5f), 0.45f * e, 0f);
            float grow = Mathf.Min(1f, k * 5f);
            if (icon != null)
            {
                icon.transform.position = pos;
                SkillFx.SetLongestSide(icon, BubbleIcon * (0.6f + 0.4f * grow));
                icon.color = new Color(Mathf.Lerp(1f, 0.75f, k), Mathf.Lerp(1f, 0.95f, k), 1f, 1f - 0.35f * k);   // 水に洗われて色が抜ける
            }
            shell.transform.position = pos;
            SkillFx.SetDiameter(shell, BubbleSize * (0.5f + 0.5f * grow) * (1f + 0.06f * Mathf.Sin(k * 20f)));
            shell.color = SkillFx.A(Color.Lerp(Color.white, color, 0.35f), 0.9f * grow);
            shine.transform.position = pos + new Vector3(-0.12f, 0.12f, 0f);
            shine.color = SkillFx.A(Color.white, 0.9f * grow);
            yield return null;
        }
        // はじける
        if (icon != null) Destroy(icon.gameObject);
        Destroy(shine.gameObject);
        SkillParticles.Burst(pos, Color.Lerp(color, Color.white, 0.5f), 7, 1.6f, 0.35f, 0.07f, -0.6f);
        StartCoroutine(Glint(pos, 0.2f, "Effect", 24));
        for (float k = 0f; k < 1f && shell != null; k += Time.deltaTime / 0.14f)
        {
            SkillFx.SetDiameter(shell, Mathf.Lerp(BubbleSize, BubbleSize * 1.7f, k));
            shell.color = SkillFx.A(Color.white, 0.9f * (1f - k));
            yield return null;
        }
        if (shell != null) Destroy(shell.gameObject);
    }

    // 悪い効果を受けない間：体の周りに水の輪（後ろ）と、朝日のきらめき・昇る露。最後の 1 秒は点滅し、終わりに小さくはじける
    IEnumerator DewVeil(Component who, float d, float size)
    {
        SpriteRenderer ring = SkillFx.Make("DewVeil", SkillFx.Ring, SkillEffects.PosOf(who), size, SkillFx.A(color, 0f), "Shadow", 9);
        float glint = 0f;
        Vector3 pos = SkillEffects.PosOf(who);
        for (float t = 0f; t < d; t += Time.deltaTime)
        {
            if (who == null || (who is EnemyController e && e.IsDeadNow)) break;
            pos = SkillEffects.PosOf(who) + Vector3.up * 0.15f;
            float left = d - t;
            float blink = left < 1f ? (Mathf.Sin(t * 28f) > 0f ? 1f : 0.35f) : 1f;
            ring.transform.position = pos;
            SkillFx.SetDiameter(ring, size * (1f + 0.04f * Mathf.Sin(t * 3f)));
            ring.color = SkillFx.A(Color.Lerp(color, Color.white, 0.3f), (0.55f + 0.15f * Mathf.Sin(t * 4f)) * blink * Mathf.Min(1f, t * 6f));
            glint -= Time.deltaTime;
            if (glint <= 0f)
            {
                glint = 0.28f;
                Vector2 r = Random.insideUnitCircle * size * 0.45f;
                StartCoroutine(Glint(pos + new Vector3(r.x, r.y, 0f), 0.13f, "Effect", 21));
                if (Random.value < 0.6f) SkillParticles.Burst(pos + new Vector3(Random.Range(-0.4f, 0.4f), -0.1f, 0f), Color.Lerp(color, Color.white, 0.5f), 1, 0.2f, 0.6f, 0.06f, -0.7f);
            }
            yield return null;
        }
        SkillParticles.Burst(pos, Color.Lerp(color, Color.white, 0.5f), 8, 1.4f, 0.35f, 0.06f, 0.5f);
        for (float k = 0f; k < 1f && ring != null; k += Time.deltaTime / 0.2f)
        {
            SkillFx.SetDiameter(ring, size * (1f + 0.4f * k));
            ring.color = SkillFx.A(Color.white, 0.7f * (1f - k));
            yield return null;
        }
        if (ring != null) Destroy(ring.gameObject);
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
        o.Add(("消す", "悪い効果すべて"));
        o.Add(("かからない", Sec(Immune[I(level)])));
        o.Add(("回復", "最大HPの" + Pct(lv != null ? lv.hpReferenceRate : 0.05f)));
    }
}
