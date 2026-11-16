using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// ★ 3章：王の玉座（ドワーフの王。旧名：山の守り。2026-11-16 作り直し：docs/CHAPTER3_SKILL_REDESIGN.md §10）手動・型C「座って耐え、立ち上がって押し返す」
//   押すと結晶の後ろに石の玉座がせり上がり、結晶が座る。座っている間は受けるダメージが大きく減り（スキルも）、状態を受けない。
//   武器は全部、玉座の前に降りてひざまずいて止まる（攻撃しない）。時間が来るか、もう一度押すと立ち上がる（王の威光）：
//   半径 2.0 の敵にダメージ、武器の輪の外（2.6）へ押し出す。CT は立ち上がってから数える。返すダメージは無い。
//   Lv：座る 3/3/3.5/3.5/4 秒、受けるダメージ ×0.3/0.3/0.25/0.25/0.2、威光 8/10/10/13/13 割（メニューの baseDamage・attackRef）
//       Lv3 ひれ伏す：押し出された敵が 0.8 秒すくむ。Lv5 王の怒り：座っている間に受けた攻撃 1 回ごとに威光 +1 割（+10 割まで）
//   演出：金の六角の魔法陣・結晶の回転が止まる → 石の玉座が後ろからせり上がり、結晶が沈んで座る・金の光の冠 → 武器が 1 本ずつ前に降りて刃を下に
//         → 受けるたびに金の六角の光と「ゴン」。玉座の文字が下から消える（残り時間）→ 立つ：冠がひらめき、金の衝撃の輪、玉座が砂に崩れる
//   敵（ドワーフの王）：予告で後ろへ跳び、玉座がせり上がって座る（座る前にすくむと取りやめ）→ 5 秒：受けるダメージ ×0.3・ひるまない・すくまない・攻撃しない。
//         座っている間に近衛を 1 体呼ぶ（王の呼び声）→ 立ち上がる咆哮で、プレイヤーの武器がひざまずいて 0.8 秒止まる
public class KingThroneSkill : SkillBase
{
    public override SkillChannel Channels => SkillChannel.Buff | SkillChannel.Status | SkillChannel.Damage;
    protected override MagicCircleTextures.Style? CastCircle => MagicCircleTextures.Style.Hex;
    protected override Color SkillColor => color;
    protected override float PlayerChargeTime => 0.3f;
    protected override float DefaultEnemyWindup => 1.0f;
    protected override bool StunCancelsWindup => true;
    protected override EnemyPartsVisual.SkillPose EnemyPose => EnemyPartsVisual.SkillPose.Raise;
    public override float PreviewRadius => IsEnemyCast ? 0f : radius;

    [Header("=== 王の玉座 ===")]
    [Tooltip("王の威光：この半径の敵に当たり、pushTo（武器の輪の外）まで押し出す")]
    public float radius = 2.0f;
    public float pushTo = 2.6f;
    [Tooltip("Lv3 ひれ伏す：押し出された敵がすくむ秒数")]
    public float bowStun = 0.8f;
    [Tooltip("Lv5 王の怒り：受けた攻撃を数える上限（1 回ごとに威光 +1 割）")]
    public int wrathMax = 10;
    [Tooltip("敵（ドワーフの王）：座る秒数・受けるダメージ・後ろへ跳ぶ距離・咆哮で武器が止まる秒数")]
    public float enemySit = 5f;
    public float enemyTaken = 0.3f;
    public float enemyJump = 1.6f;
    public float enemyRoarFreeze = 0.8f;
    [Tooltip("敵（ドワーフの王）：座っている間に呼ぶ近衛（王の呼び声）と、座ってから呼ぶまでの秒数")]
    public GameObject guardPrefab;
    public float guardDelay = 1.0f;
    public Color color = new Color(1f, 0.82f, 0.35f, 0.9f);

    static readonly float[] Sit = { 3f, 3f, 3.5f, 3.5f, 4f };
    static readonly float[] Taken = { 0.3f, 0.3f, 0.25f, 0.25f, 0.2f };
    static readonly int[] Wari = { 8, 10, 10, 13, 13 };   // 威光（狼の HP 比の「割」。Lv5 の +1 割の元）
    static int I(int level) => Mathf.Clamp(level, 1, 5) - 1;

    const float RiseTime = 0.4f;            // 玉座がせり上がって結晶が座るまで
    static readonly Color Stone = new Color(0.84f, 0.82f, 0.76f, 1f);
    static readonly Color StoneDark = new Color(0.62f, 0.6f, 0.56f, 1f);
    static readonly Color Wrath = new Color(1f, 0.45f, 0.2f, 1f);

    // 座っている敵の王（総掛かりの号令は、座っている間は使わない）
    static readonly HashSet<EnemyController> seatedKings = new HashSet<EnemyController>();
    public static bool IsSeated(EnemyController e) => e != null && seatedKings.Contains(e);

    Component Self => caster is EnemySkillCaster ec ? (Component)ec.Enemy : caster is PlayerSkillCaster pc ? pc.Player : null;
    SkillStatus st;
    SkillStatus.IncomingFilter filter;
    bool seated;                 // 座っている（受けるダメージが減る・もう一度押すと立つ）
    bool standAsked;
    int hits;
    Coroutine routine;
    readonly object moodKey = new object();

    // ─── 玉座（コードで組む：背もたれ・座面・ひじ掛け・台座・金の文字 6 つ）───
    Transform throne;
    readonly List<SpriteRenderer> stones = new List<SpriteRenderer>();
    readonly List<SpriteRenderer> glyphs = new List<SpriteRenderer>();
    readonly List<SpriteRenderer> crown = new List<SpriteRenderer>();
    readonly List<WeaponBase> kneelers = new List<WeaponBase>();
    readonly List<SpriteRenderer> shades = new List<SpriteRenderer>();

    protected override bool CanPressAgain => seated && !standAsked;
    protected override void OnPressedAgain() { standAsked = true; }
    protected override bool AIWantsToCast() => !(Self is EnemyController e && IsSeated(e)) && routine == null;

    void BuildThrone(Vector3 basePos, float scale)
    {
        ClearThrone();
        GameObject root = new GameObject("KingThrone");
        throne = root.transform;
        throne.position = new Vector3(basePos.x, basePos.y, 0f);
        throne.localScale = new Vector3(scale, 0.01f, 1f);
        Block(new Vector2(0f, 0.72f), 0.74f, 1.2f, Stone, 5);            // 背もたれ
        Block(new Vector2(-0.28f, 1.38f), 0.16f, 0.14f, Stone, 5);       // 背もたれの上の飾り
        Block(new Vector2(0f, 1.42f), 0.2f, 0.22f, Stone, 5);
        Block(new Vector2(0.28f, 1.38f), 0.16f, 0.14f, Stone, 5);
        Block(new Vector2(0f, 0.7f), 0.58f, 1.0f, StoneDark, 6);         // 背もたれのくぼみ
        Block(new Vector2(-0.46f, 0.36f), 0.16f, 0.5f, Stone, 7);        // ひじ掛け
        Block(new Vector2(0.46f, 0.36f), 0.16f, 0.5f, Stone, 7);
        Block(new Vector2(0f, 0.2f), 0.9f, 0.2f, Stone, 6);              // 座面
        Block(new Vector2(0f, 0.06f), 1.1f, 0.12f, StoneDark, 6);        // 台座
        for (int i = 0; i < 6; i++)                                      // 金の文字（下から 3 段 × 2 列）
        {
            int row = i / 2;
            Vector2 p = new Vector2(i % 2 == 0 ? -0.13f : 0.13f, 0.42f + row * 0.3f);
            SpriteRenderer g = SkillFx.Make("ThroneGlyph", MagicCircleTextures.Get(MagicCircleTextures.Style.Rune, MagicCircleTextures.Layer.Core), Vector3.zero, 0.2f, SkillFx.A(color, 0.95f), "Shadow", 8, throne);
            g.transform.localPosition = p;
            glyphs.Add(g);
        }
    }

    void Block(Vector2 local, float w, float h, Color c, int order)
    {
        SpriteRenderer sr = SkillFx.Make("ThroneStone", SkillFx.Square, Vector3.zero, 1f, c, "Shadow", order, throne);
        float native = sr.sprite.bounds.size.x;
        sr.transform.localPosition = local;
        sr.transform.localScale = new Vector3(w / native, h / native, 1f);
        stones.Add(sr);
    }

    void ClearThrone()
    {
        if (throne != null) Destroy(throne.gameObject);
        throne = null; stones.Clear(); glyphs.Clear();
    }

    // 玉座が砂に崩れる
    void CrumbleThrone()
    {
        if (throne == null) return;
        Vector3 p = throne.position + Vector3.up * 0.6f * throne.localScale.x;
        SkillBreakFx.Shatter(p, Stone, 1.6f * throne.localScale.x);
        SkillParticles.Burst(p, new Color(0.86f, 0.8f, 0.66f, 0.9f), 26, 1.6f, 0.9f, 0.1f, 2.4f);
        SkillParticles.Burst(p + Vector3.down * 0.4f, new Color(0.8f, 0.76f, 0.66f, 0.6f), 12, 1.1f, 0.7f, 0.16f, 0.4f);
        Sound.PlayFirst("king_throne_crumble", Sound.BulletFall, 0.7f);
        ClearThrone();
    }

    // 文字が下から消える（left：残り 0〜1）
    void ShowGlyphs(float left, float flash = 0f)
    {
        for (int i = 0; i < glyphs.Count; i++)
        {
            SpriteRenderer g = glyphs[i];
            if (g == null) continue;
            float mine = 1f - (i / 2 + 1) / 3f;                // この段が消える境目（下の段ほど早い）
            float a = Mathf.Clamp01((left - mine) * 3f / 0.25f);
            g.color = SkillFx.A(Color.Lerp(color, Color.white, flash), a * (0.8f + 0.2f * Mathf.Sin(Time.time * 5f + i)));
            g.transform.localRotation = Quaternion.Euler(0f, 0f, i * 60f);
        }
    }

    // ─── 予告 ───
    protected override SkillCastFx.Charge BeginChargeFx(float duration)
    {
        if (IsEnemyCast)
        {
            if (routine != null) StopCoroutine(routine);
            routine = StartCoroutine(EnemyWindupRoutine(duration));
        }
        else
        {
            // 0〜0.3 秒：結晶の回転が止まり、足元に金の六角の魔法陣。低い地鳴り
            PlayerSlimeVisual crystal = PlayerSlimeVisual.Current;
            if (crystal != null) crystal.SetMood(moodKey, new PlayerSlimeVisual.Mood { spinMul = 0f, flame = color });
            CameraShake.Shake(0.03f, duration + RiseTime);
            Sound.PlayFirst("king_throne_rumble", Sound.EnemyWindup, 0.6f);
        }
        return base.BeginChargeFx(duration);
    }

    protected override void OnChargeCancelled()
    {
        if (routine != null) { StopCoroutine(routine); routine = null; }
        CrumbleThrone();
        if (!IsEnemyCast) ClearPlayerLook();
    }

    protected override void OnActivate()
    {
        if (routine != null) StopCoroutine(routine);
        if (IsEnemyCast) routine = StartCoroutine(EnemySeated());
        else
        {
            HoldCooldown(RiseTime + Sit[I(currentLevel)] + 1.5f);   // 立ち上がった時に EndEffectNow で切り上げる（ここから CT）
            routine = StartCoroutine(PlayerSeated());
        }
    }

    // ─── 受けるダメージの関所（座っている間）───
    float Guard(float damage, bool pierce)
    {
        if (pierce || damage <= 0f || !seated) return damage;
        Vector3 pos = CasterPosition;
        Component from = HitContext.weapon != null ? (Component)HitContext.weapon : HitContext.attacker;   // 敵の王はプレイヤーの武器の側、プレイヤーは殴った敵の側に光を出す
        Vector3 dir = from != null ? from.transform.position - pos : Vector3.down;
        dir.z = 0f; dir = dir.sqrMagnitude > 0.0001f ? dir.normalized : Vector3.down;
        Vector3 at = pos + dir * 0.55f + Vector3.up * 0.2f;
        // 金の六角の光が前に出て「ゴン」と受け止める
        SkillFx.Burst(at, 0.5f, 0.85f, SkillFx.A(color, 0.9f), 0.22f, MagicCircleTextures.Get(MagicCircleTextures.Style.Hex, MagicCircleTextures.Layer.Middle), "Effect", 12);
        SkillFx.Burst(at, 0.2f, 0.6f, SkillFx.A(Color.white, 0.7f), 0.12f, SkillFx.Glow, "Effect", 13);
        SkillParticles.Burst(at, color, 5, 2.2f, 0.25f, 0.07f, 0f);
        Sound.PlayFirst("king_throne_hit", Sound.Block, 0.7f, null, 0.08f);
        if (IsEnemyCast) return damage * enemyTaken;
        if (currentLevel >= 5 && hits < wrathMax)
        {
            hits++;   // 王の怒り：受けた回数だけ数える（ダメージは返さない）
            SkillParticles.Burst(pos + Vector3.up * 0.75f, Wrath, 4, 1.4f, 0.35f, 0.08f, -0.5f);
        }
        return damage * Taken[I(currentLevel)];
    }

    void AddGuard()
    {
        Component self = Self;
        if (self == null) return;
        st = SkillStatus.Of(self);
        if (filter == null) filter = Guard;
        st.RemoveFilter(filter);
        st.AddFilter(filter);
    }

    void RemoveGuard()
    {
        if (st != null && filter != null) st.RemoveFilter(filter);
    }

    // ━━━ プレイヤー ━━━
    IEnumerator PlayerSeated()
    {
        int lv = currentLevel;
        float sit = Sit[I(lv)];
        hits = 0; standAsked = false;
        PlayerSlimeVisual crystal = PlayerSlimeVisual.Current;
        Vector3 pos = CasterPosition;

        // 0.3〜0.7 秒：明るい石の玉座が後ろからせり上がり、結晶が沈んで座る。金の光の冠
        BuildThrone(pos + Vector3.down * 0.35f, 1f);
        Sound.PlayFirst("king_throne_rise", Sound.BulletFall, 0.8f);
        SkillParticles.Burst(pos + Vector3.down * 0.3f, new Color(0.82f, 0.78f, 0.68f, 0.7f), 14, 1.6f, 0.5f, 0.14f, 0.3f);
        float t = 0f;
        while (t < RiseTime)
        {
            if (!CasterAlive) { Abort(); yield break; }
            t += Time.deltaTime;
            float k = Mathf.Clamp01(t / RiseTime);
            float e = 1f - (1f - k) * (1f - k);
            pos = CasterPosition;
            if (throne != null)
            {
                throne.position = pos + Vector3.down * 0.35f;
                throne.localScale = new Vector3(1f, Mathf.Max(0.01f, e), 1f);
            }
            ShowGlyphs(1f, 1f - k);
            if (crystal != null) crystal.Lift = -0.12f * Mathf.Clamp01((k - 0.5f) * 2f);
            yield return null;
        }
        if (throne != null) throne.localScale = Vector3.one;

        // 座った：ここから受けるダメージが減り、状態を受けない。武器は止まって、1 本ずつ前に降りる
        seated = true;
        AddGuard();
        st.AddStatusImmune(sit + 0.2f);
        WeaponBase.FreezePlayerWeapons(sit + 0.5f);
        MakeCrown(pos);
        SkillFx.Burst(pos + Vector3.up * 0.2f, 0.4f, 1.8f, SkillFx.A(color, 0.7f), 0.3f, null, "Effect", 9);
        Sound.PlayFirst("king_throne_sit", Sound.Block, 0.8f);
        CameraShake.Shake(0.06f, 0.12f);
        if (crystal != null) crystal.FlashCrystal(0.5f);
        StartCoroutine(KneelWeapons());

        t = 0f;
        while (t < sit && !standAsked)
        {
            if (!CasterAlive) { Abort(); yield break; }
            t += Time.deltaTime;
            pos = CasterPosition;
            if (throne != null) throne.position = pos + Vector3.down * 0.35f;
            ShowGlyphs(1f - t / sit);
            if (crystal != null) crystal.Lift = -0.12f;
            DrawCrown(pos, 0f);
            DrawShades();
            yield return null;
        }

        // ─── 王の威光：立ち上がる ───
        seated = false;
        RemoveGuard();
        if (st != null) st.EndStatusImmune();
        pos = CasterPosition;
        Sound.PlayFirst("king_throne_stand", Sound.SkillCast, 0.9f);
        t = 0f;
        while (t < 0.12f)   // 結晶がすっと立ち、冠がひらめく
        {
            t += Time.deltaTime;
            float k = Mathf.Clamp01(t / 0.12f);
            if (crystal != null) crystal.Lift = Mathf.Lerp(-0.12f, 0.1f, k);
            DrawCrown(CasterPosition, k);
            yield return null;
        }
        pos = CasterPosition;
        Majesty(pos, lv);
        yield return HitStop(0.08f);
        ReleaseWeapons();
        CrumbleThrone();
        ClearCrown();
        t = 0f;
        while (t < 0.2f)
        {
            t += Time.deltaTime;
            if (crystal != null) crystal.Lift = Mathf.Lerp(0.1f, 0f, Mathf.Clamp01(t / 0.2f));
            yield return null;
        }
        ClearPlayerLook();
        EndEffectNow();   // ここから CT を数える
        routine = null;
    }

    // 威光：金の衝撃の輪。半径の中の敵にダメージ、輪の外へ押し出す（Lv3 からすくみ）
    void Majesty(Vector3 pos, int lv)
    {
        float boost = (Wari[I(lv)] + (lv >= 5 ? Mathf.Min(hits, wrathMax) : 0)) / (float)Wari[I(lv)];
        float dmg = CalculateDamage(LevelData) * boost;
        Color ring = lv >= 5 && hits > 0 ? Color.Lerp(color, Wrath, Mathf.Clamp01(hits / (float)wrathMax)) : color;
        SkillFx.Burst(pos, 0.5f, pushTo * 2f, SkillFx.A(ring, 0.95f), 0.35f, null, "Effect", 12);
        SkillFx.Burst(pos, 0.3f, radius * 2f, SkillFx.A(Color.white, 0.8f), 0.22f, null, "Effect", 13);
        SkillFx.Burst(pos + Vector3.up * 0.3f, 0.6f, 2.6f, SkillFx.A(Color.white, 0.75f), 0.18f, SkillFx.Glow, "Effect", 14);
        MagicCircleFx.Spawn(pos, radius * 2f, SkillFx.A(ring, 0.8f), MagicCircleTextures.Style.Hex, 0.6f, null, unfold: 0.12f);
        SkillParticles.Burst(pos + Vector3.up * 0.3f, ring, 30, 5.5f, 0.45f, 0.12f, 0f);
        SkillParticles.Burst(pos + Vector3.up * 0.3f, Color.white, 12, 3.5f, 0.35f, 0.08f, 0f);
        Sound.PlayFirst("king_throne_majesty", Sound.Release, 1f);
        Sound.Play(Sound.EnemyHitCrit, 0.6f);
        CameraShake.Shake(0.16f + 0.01f * hits, 0.25f);
        PlayerSlimeVisual crystal = PlayerSlimeVisual.Current;
        if (crystal != null) { crystal.FlashCrystal(1f); crystal.Swell(0.6f); }

        foreach (Component c in SkillEffects.OpponentsIn(caster, pos, radius))
        {
            EnemyController e = c as EnemyController;
            if (e == null || e.IsDeadNow) continue;
            SkillEffects.Damage(caster, e, dmg);
            if (e == null || e.IsDeadNow || SkillEffects.IsBoss(e)) continue;   // ボスは押し出さない
            Vector3 dir = e.transform.position - pos; dir.z = 0f;
            dir = dir.sqrMagnitude > 0.0001f ? dir.normalized : Vector3.up;
            StartCoroutine(Slide(e, pos, dir));
            if (lv >= 3) SkillEffects.Stun(caster, e, bowStun);   // ひれ伏す
        }
    }

    IEnumerator Slide(EnemyController e, Vector3 center, Vector3 dir)
    {
        Vector3 start = e.transform.position;
        if (Vector2.Distance(center, start) >= pushTo) yield break;
        Vector3 goal = center + dir * pushTo; goal.z = start.z;
        const float time = 0.24f;
        float t = 0f, nextDust = 0f;
        while (t < time && e != null && !e.IsDeadNow)
        {
            t += Time.deltaTime;
            float k = Mathf.Clamp01(t / time);
            k = 1f - (1f - k) * (1f - k);
            e.transform.position = Vector3.Lerp(start, goal, k);
            if (t >= nextDust)
            {
                nextDust = t + 0.04f;
                SkillParticles.Burst(e.transform.position + Vector3.down * 0.15f, new Color(0.9f, 0.82f, 0.6f, 0.7f), 2, 0.8f, 0.35f, 0.1f, 0f);
            }
            yield return null;
        }
    }

    // 0.7〜1.0 秒：武器が 1 本ずつ玉座の前に降りて、半円に並んで刃を下に向ける
    IEnumerator KneelWeapons()
    {
        kneelers.Clear();
        WeaponSlotManager m = WeaponSlotManager.Instance;
        if (m == null) yield break;
        foreach (WeaponBase w in m.ActiveWeapons) if (w != null && w.isActiveAndEnabled) kneelers.Add(w);
        int n = kneelers.Count;
        for (int i = 0; i < n; i++)
        {
            if (!seated) yield break;
            WeaponBase w = kneelers[i];
            if (w != null)
            {
                float a = n == 1 ? 270f : Mathf.Lerp(205f, 335f, i / (float)(n - 1));   // 玉座の前（下）の半円
                Vector3 spot = CasterPosition + new Vector3(Mathf.Cos(a * Mathf.Deg2Rad), Mathf.Sin(a * Mathf.Deg2Rad), 0f) * 0.95f;
                w.Kneel(spot);
                // 少し暗くなる（武器の絵には触らず、上に暗い影を重ねる）
                SpriteRenderer shade = SkillFx.Make("ThroneShade", SkillFx.Glow, w.transform.position, 0.6f, new Color(0f, 0f, 0f, 0f), "Effect", 4, w.transform);
                shades.Add(shade);
                SkillParticles.Burst(spot, color, 3, 1.2f, 0.3f, 0.07f, 0f);
                Sound.PlayFirst("king_throne_kneel", Sound.UiEquip, 0.35f, null, 0.02f);
            }
            yield return new WaitForSeconds(0.3f / Mathf.Max(1, n));
        }
    }

    void DrawShades()
    {
        foreach (SpriteRenderer s in shades)
            if (s != null) s.color = Color.Lerp(s.color, new Color(0f, 0f, 0f, 0.35f), 1f - Mathf.Exp(-8f * Time.deltaTime));
    }

    void ReleaseWeapons()
    {
        WeaponBase.UnfreezePlayerWeapons();
        foreach (WeaponBase w in kneelers)
        {
            if (w == null) continue;
            w.Rise();
            SkillParticles.Burst(w.transform.position, color, 3, 1.5f, 0.3f, 0.07f, 0f);
        }
        kneelers.Clear();
        foreach (SpriteRenderer s in shades) if (s != null) Destroy(s.gameObject);
        shades.Clear();
    }

    // 金の光の冠（5 つの山）。Lv5：受けるたびに赤金に強まる
    void MakeCrown(Vector3 pos)
    {
        ClearCrown();
        for (int i = 0; i < 5; i++) crown.Add(SkillFx.Make("ThroneCrown", SkillFx.Glow, pos, 0.1f, SkillFx.A(color, 0f), "Effect", 10));
    }

    void DrawCrown(Vector3 pos, float flash)
    {
        float wrath = currentLevel >= 5 ? Mathf.Clamp01(hits / (float)Mathf.Max(1, wrathMax)) : 0f;
        Color c = Color.Lerp(Color.Lerp(color, Wrath, wrath), Color.white, flash);
        for (int i = 0; i < crown.Count; i++)
        {
            SpriteRenderer s = crown[i];
            if (s == null) continue;
            float x = (i - 2) * 0.1f;
            float h = (i % 2 == 0 ? 0.26f : 0.17f) * (1f + 0.5f * wrath + 0.8f * flash);
            s.transform.position = pos + new Vector3(x, 0.62f + h * 0.5f + 0.015f * Mathf.Sin(Time.time * 4f + i), 0f);
            float native = s.sprite.bounds.size.x;
            s.transform.localScale = new Vector3((0.09f + 0.04f * wrath) / native, h / native, 1f);
            s.color = SkillFx.A(c, 0.85f + 0.15f * Mathf.Sin(Time.time * 6f + i * 1.7f));
        }
    }

    void ClearCrown()
    {
        foreach (SpriteRenderer s in crown) if (s != null) Destroy(s.gameObject);
        crown.Clear();
    }

    void ClearPlayerLook()
    {
        PlayerSlimeVisual crystal = PlayerSlimeVisual.Current;
        if (crystal != null) { crystal.ClearMood(moodKey); crystal.Lift = 0f; }
    }

    // 使い手が倒れた・本体が消える：効き目を全部片付ける（威光は出さない）
    void Abort()
    {
        bool wasEnemy = IsEnemyCast || Self is EnemyController;
        seated = false;
        RemoveGuard();
        if (st != null) { st.EndStatusImmune(); st.ReleaseAttacks(); }
        if (!wasEnemy) { ReleaseWeapons(); ClearPlayerLook(); EndEffectNow(); }
        if (Self is EnemyController e) seatedKings.Remove(e);
        seatedKings.RemoveWhere(k => k == null);
        if (throne != null) CrumbleThrone();
        ClearCrown();
        routine = null;
    }

    IEnumerator HitStop(float seconds)
    {
        object stop = new object();
        SlowMotion.Request(stop, 0.05f);
        yield return new WaitForSecondsRealtime(seconds);
        SlowMotion.Release(stop);
    }

    // ━━━ 敵（ドワーフの王）━━━
    // 予告：後ろへ跳び（前半）、舞台の奥に玉座がせり上がって座る（後半）。座る前にすくむと取りやめ（OnChargeCancelled で玉座が崩れる）
    IEnumerator EnemyWindupRoutine(float duration)
    {
        EnemyController king = Self as EnemyController;
        if (king == null) yield break;
        Vector3 start = king.transform.position;
        PlayerController pc = PlayerController.Current;
        Vector3 away = pc != null ? start - pc.transform.position : Vector3.up;
        away.z = 0f; away = away.sqrMagnitude > 0.0001f ? away.normalized : Vector3.up;
        Vector3 goal = start;
        for (float d = enemyJump; d > 0.1f; d -= 0.4f)   // 画面の中に収まる所まで
        {
            Vector3 g = start + away * d;
            if (SkillEffects.OnScreen(g, 0.08f)) { goal = g; break; }
        }
        float jump = duration * 0.4f, rise = duration * 0.5f;
        float t = 0f;
        SkillParticles.Burst(start + Vector3.down * 0.2f, new Color(0.82f, 0.78f, 0.68f, 0.7f), 8, 1.6f, 0.4f, 0.12f, 0.3f);
        while (t < jump)
        {
            if (king == null || king.IsDeadNow) yield break;
            t += Time.deltaTime;
            float k = Mathf.Clamp01(t / jump);
            Vector3 p = Vector3.Lerp(start, goal, 1f - (1f - k) * (1f - k));
            p.y += 0.5f * Mathf.Sin(k * Mathf.PI);   // 跳ぶ
            king.transform.position = p;
            king.PauseMovement(0.2f);
            yield return null;
        }
        king.transform.position = goal;
        CameraShake.Shake(0.07f, 0.15f);
        SkillParticles.Burst(goal + Vector3.down * 0.2f, new Color(0.82f, 0.78f, 0.68f, 0.7f), 12, 1.8f, 0.45f, 0.14f, 0.3f);
        Sound.PlayFirst("king_throne_rise", Sound.BulletFall, 0.8f);
        BuildThrone(goal + Vector3.down * 0.45f, 1.3f);
        t = 0f;
        while (t < rise)
        {
            if (king == null || king.IsDeadNow) yield break;
            t += Time.deltaTime;
            float k = Mathf.Clamp01(t / rise);
            if (throne != null)
            {
                throne.position = king.transform.position + Vector3.down * 0.45f;
                throne.localScale = new Vector3(1.3f, Mathf.Max(0.01f, 1.3f * (1f - (1f - k) * (1f - k))), 1f);
            }
            ShowGlyphs(1f, 1f - k);
            king.PauseMovement(0.2f);
            yield return null;
        }
    }

    IEnumerator EnemySeated()
    {
        EnemyController king = Self as EnemyController;
        if (king == null) { routine = null; yield break; }
        Vector3 pos = king.transform.position;
        if (throne == null) BuildThrone(pos + Vector3.down * 0.45f, 1.3f);
        throne.localScale = new Vector3(1.3f, 1.3f, 1f);
        seated = true;
        seatedKings.Add(king);
        AddGuard();
        st.AddStatusImmune(enemySit);                       // すくまない
        st.Add(enemySit, knockbackImmune: true);            // ひるまない（はじかれない）
        st.HoldAttacks(enemySit);                           // 攻撃しない
        MagicCircleFx.Spawn(pos, 2.6f, SkillFx.A(color, 0.85f), MagicCircleTextures.Style.Hex, enemySit, king.transform, unfold: 0.3f);
        SkillFx.Burst(pos + Vector3.up * 0.3f, 0.5f, 2.4f, SkillFx.A(color, 0.7f), 0.3f, null, "Effect", 9);
        Sound.PlayFirst("king_throne_sit", Sound.Block, 0.8f);
        CameraShake.Shake(0.06f, 0.12f);

        bool called = false;
        float t = 0f;
        while (t < enemySit)
        {
            if (king == null || king.IsDeadNow || !CasterAlive) { Abort(); yield break; }
            t += Time.deltaTime;
            king.PauseMovement(0.2f);
            if (throne != null) throne.position = king.transform.position + Vector3.down * 0.45f;
            ShowGlyphs(1f - t / enemySit);
            if (!called && t >= guardDelay) { called = true; CallGuard(king); }
            yield return null;
        }

        // 立ち上がる：咆哮で、プレイヤーの武器がひざまずいて止まる
        seated = false;
        seatedKings.Remove(king);
        RemoveGuard();
        st.EndStatusImmune(); st.ReleaseAttacks();
        king.PauseMovement(0f);
        pos = king.transform.position;
        SkillFx.Burst(pos + Vector3.up * 0.3f, 0.6f, 9f, SkillFx.A(color, 0.8f), 0.45f, null, "Effect", 12);
        SkillFx.Burst(pos + Vector3.up * 0.3f, 0.4f, 5f, SkillFx.A(Color.white, 0.6f), 0.3f, null, "Effect", 13);
        SkillParticles.Burst(pos + Vector3.up * 0.3f, color, 24, 5f, 0.45f, 0.12f, 0f);
        Sound.PlayFirst("king_throne_roar", Sound.BossName, 0.9f);
        CameraShake.Shake(0.14f, 0.3f);
        CrumbleThrone();
        if (PlayerController.Current != null)
        {
            WeaponBase.FreezePlayerWeapons(enemyRoarFreeze);
            List<WeaponBase> bowed = new List<WeaponBase>();
            WeaponSlotManager m = WeaponSlotManager.Instance;
            if (m != null)
                foreach (WeaponBase w in m.ActiveWeapons)
                    if (w != null && w.isActiveAndEnabled) { w.Kneel(); bowed.Add(w); SkillParticles.Burst(w.transform.position, color, 2, 1.2f, 0.3f, 0.07f, 0f); }
            yield return new WaitForSeconds(enemyRoarFreeze);
            foreach (WeaponBase w in bowed) if (w != null) w.Rise();
        }
        routine = null;
    }

    // 王の呼び声：近衛を 1 体呼ぶ（金の魔法陣と光の柱 → 現れる）
    void CallGuard(EnemyController king)
    {
        if (guardPrefab == null || king == null) return;
        Vector3 pos = king.transform.position;
        PlayerController pc = PlayerController.Current;
        Vector3 toward = pc != null ? pc.transform.position - pos : Vector3.down;
        toward.z = 0f; toward = toward.sqrMagnitude > 0.0001f ? toward.normalized : Vector3.down;
        Vector3 p = pos + toward * 1.1f;
        if (!SkillEffects.OnScreen(p, 0.05f)) p = pos + new Vector3(-toward.y, toward.x, 0f) * 1.1f;
        MagicCircleFx.Spawn(p, 1.5f, SkillFx.A(color, 0.9f), MagicCircleTextures.Style.Hex, 0.9f, null, unfold: 0.3f);
        SkillFx.Beam(p, p + Vector3.up * 3f, SkillFx.A(Color.Lerp(color, Color.white, 0.5f), 0.8f), 0.45f, 0.5f);
        SkillFx.Beam(pos + Vector3.up * 0.4f, p, SkillFx.A(color, 0.5f), 0.35f, 0.08f);
        Sound.PlayFirst("king_call", Sound.EnemySkill, 0.7f);
        GameObject obj = Instantiate(guardPrefab, p, Quaternion.identity);
        EnemyController g = obj.GetComponent<EnemyController>();
        if (g != null) { g.isSummoned = true; g.goldDrop = 0; }
        SummonTether.Bind(obj, king);
    }

    protected override void Update()
    {
        base.Update();
        if (routine != null && !IsEnemyCast && seated && !CasterAlive) { StopCoroutine(routine); Abort(); }
    }

    protected override void OnDestroy()
    {
        base.OnDestroy();
        if (seated || throne != null || kneelers.Count > 0 || crown.Count > 0) Abort();
    }

    public override void Describe(List<(string label, string value)> o, SkillLevelData lv, int level)
    {
        int i = I(level);
        o.Add(("座る", $"{Sec(Sit[i])}（もう一度使うと、すぐ立ち上がる）"));
        o.Add(("座っている間", $"受けるダメージ {Mul(Taken[i])}（スキルも）・状態を受けない・武器は止まる"));
        o.Add(("王の威光", $"立ち上がる時、半径 {radius:0.#} の敵にダメージ。武器の輪の外へ押し出す"));
        if (level >= 3) o.Add(("ひれ伏す", $"押し出された敵が {Sec(bowStun)} すくむ"));
        if (level >= 5) o.Add(("王の怒り", $"座っている間に受けた攻撃 1 回ごとに、威光が 1 割ぶん強くなる（{wrathMax} 回まで）"));
    }

    public override bool Preview(SkillLevelData lv, int level, float maxHP, out Outcome o)
    {
        o = Neutral; o.taken = Taken[I(level)]; return true;
    }
}
