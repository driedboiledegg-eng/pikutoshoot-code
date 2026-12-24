using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// ★ 3章：不屈の酒（酒樽運び。2026-11-16 作り直し：docs/CHAPTER3_SKILL_REDESIGN.md §5）自動・型C「酔って痛みを後回しにする」
//   発動：2 秒の間に最大 HP の 12% 以上を受けた時（酔っている間と払っている間は発動しない）。
//   酔っている間、受けたダメージを HP から減らさず「酔い」として溜める。酔っている間に敵を倒すと、溜めた分の一部が消える。
//   醒めると、溜めた分を 6 秒かけて HP から払う（払っている間に倒れることもある）。CT は払い終わってから数える。
//   Lv：酔う時間 5/5/5/5/6 秒、1 体倒すごとに消える 8/10/10/12/15%、Lv3 火酒の息（醒める瞬間、溜めた分の 3 割を半径 1.5 の敵へ）
//   演出：琥珀色の魔法陣と光の酒樽 → 樽が傾いて光の酒が結晶へ・魂の火が琥珀色・結晶が赤らむ → ふらつき・結晶の中の琥珀色の液面・倒すたびに泡
//         → 醒める：液面が下がりながら HP が減る（小さな赤い数字）。Lv3 は琥珀色の火の輪 → 払い終わると水色に戻る
//   敵（酒樽運び）：自動（一気に削られた時）。樽を持ち上げる構えと琥珀色の魔法陣 → 5 秒の間、受けたダメージを溜めて倒れない（頭の上に琥珀色の液面の印）→ 醒めると一気に受ける
public class StoutAleSkill : AutoSkillBase
{
    public override SkillChannel Channels => SkillChannel.Buff | SkillChannel.Auto | (currentLevel >= 3 ? SkillChannel.Damage : SkillChannel.None);
    protected override MagicCircleTextures.Style? CastCircle => MagicCircleTextures.Style.Beast;
    protected override Color SkillColor => color;
    protected override float PlayerChargeTime => 0.4f;
    protected override float DefaultEnemyWindup => 0.8f;
    protected override bool StunCancelsWindup => true;
    protected override EnemyPartsVisual.SkillPose EnemyPose => EnemyPartsVisual.SkillPose.Drink;   // ★ 2026-12-23 ぐびっと飲む

    [Header("=== 不屈の酒 ===")]
    [Tooltip("発動：この秒数の間に、最大 HP のこの割合以上を受けた時")]
    public float burstWindow = 2f;
    public float burstRatio = 0.12f;
    [Tooltip("醒めてから払い終わるまでの秒数")]
    public float paySeconds = 6f;
    [Tooltip("Lv3 火酒の息：溜めた分のこの割合を、この半径の敵へ")]
    public float breathRatio = 0.3f;
    public float breathRadius = 1.5f;
    [Tooltip("敵（酒樽運び）：酔う秒数")]
    public float enemyDrunk = 5f;
    public Color color = new Color(1f, 0.75f, 0.3f, 0.85f);

    static readonly float[] Drunk = { 5f, 5f, 5f, 5f, 6f };
    static readonly float[] Forgive = { 0.08f, 0.10f, 0.10f, 0.12f, 0.15f };
    static int I(int level) => Mathf.Clamp(level, 1, 5) - 1;

    Component Self => caster is EnemySkillCaster ec ? (Component)ec.Enemy : caster is PlayerSkillCaster pc ? pc.Player : null;
    bool busy;                      // 酔っている間と払っている間
    readonly object moodKey = new object();

    // ─── 一気に削られたか（HP の減りを見張る）───
    readonly List<(float time, float amount)> recent = new List<(float, float)>();
    float lastHP = -1f;
    float HPOf(Component c) => c is PlayerController p ? p.CurrentHP : c is EnemyController e ? e.HPRatio * e.maxHP : 0f;
    float MaxOf(Component c) => c is PlayerController p ? p.MaxHP : c is EnemyController e ? e.maxHP : 1f;

    protected override void Update()
    {
        base.Update();
        Component self = Self;
        if (self == null) return;
        float hp = HPOf(self);
        if (lastHP >= 0f && hp < lastHP && !busy) recent.Add((Time.time, lastHP - hp));
        lastHP = hp;
        while (recent.Count > 0 && Time.time - recent[0].time > burstWindow) recent.RemoveAt(0);
    }

    bool Burst()
    {
        Component self = Self;
        if (self == null) return false;
        float sum = 0f;
        foreach ((float time, float amount) r in recent) sum += r.amount;
        return sum >= MaxOf(self) * burstRatio;
    }

    protected override bool CheckCondition() => !busy && Burst();
    protected override bool AIWantsToCast() => !busy;

    // ─── ため：魔法陣（共通）と、結晶の上の光の酒樽 ───
    Transform barrel;
    SpriteRenderer[] barrelParts;

    protected override SkillCastFx.Charge BeginChargeFx(float duration)
    {
        if (!IsEnemyCast) MakeBarrel(CasterPosition + new Vector3(0.1f, 1.25f, 0f), 0.55f);
        else SkillParticles.Burst(CasterPosition + Vector3.up * 0.9f, color, 8, 1.2f, 0.5f, 0.1f, -0.3f);
        return base.BeginChargeFx(duration);
    }

    // 光の酒樽（半透明。胴・たが 2 本・口の光）
    void MakeBarrel(Vector3 pos, float size)
    {
        ClearBarrel();
        barrel = new GameObject("AleBarrel").transform;
        barrel.position = pos;
        Color body = SkillFx.A(color, 0.5f), hoop = new Color(1f, 0.92f, 0.6f, 0.85f);
        barrelParts = new SpriteRenderer[5];
        barrelParts[0] = Part("Body", SkillFx.Glow, Vector3.zero, new Vector2(size * 1.25f, size * 1.5f), body, 13);
        barrelParts[1] = Part("Stave", SkillFx.Square, Vector3.zero, new Vector2(size * 0.78f, size), SkillFx.A(new Color(0.85f, 0.5f, 0.2f), 0.45f), 13);
        barrelParts[2] = Part("HoopA", SkillFx.Square, new Vector3(0f, size * 0.28f, 0f), new Vector2(size * 0.84f, size * 0.07f), hoop, 14);
        barrelParts[3] = Part("HoopB", SkillFx.Square, new Vector3(0f, -size * 0.28f, 0f), new Vector2(size * 0.84f, size * 0.07f), hoop, 14);
        barrelParts[4] = Part("Mouth", SkillFx.Glow, new Vector3(0f, size * 0.5f, 0f), new Vector2(size * 0.5f, size * 0.2f), SkillFx.A(Color.white, 0.7f), 14);
        SkillFx.Burst(pos, 0.2f, size * 2f, SkillFx.A(color, 0.7f), 0.3f, SkillFx.Glow, "Effect", 12);
    }

    SpriteRenderer Part(string name, Sprite sprite, Vector3 local, Vector2 size, Color c, int order)
    {
        SpriteRenderer sr = SkillFx.Make(name, sprite, barrel.position, 0.1f, c, "Effect", order);
        sr.transform.SetParent(barrel, false);
        sr.transform.localPosition = local;
        Vector2 native = sr.sprite.bounds.size;
        sr.transform.localScale = new Vector3(size.x / Mathf.Max(0.0001f, native.x), size.y / Mathf.Max(0.0001f, native.y), 1f);
        return sr;
    }

    void ClearBarrel()
    {
        if (barrel != null) Destroy(barrel.gameObject);
        barrel = null; barrelParts = null;
    }

    protected override void OnChargeCancelled() { ClearBarrel(); }

    protected override void OnActivate()
    {
        if (busy) return;
        recent.Clear();
        if (IsEnemyCast) { StartCoroutine(EnemyDrunk(Self as EnemyController)); return; }
        NotifyPlayerUse();
        float drunk = Drunk[I(currentLevel)];
        HoldCooldown(drunk + paySeconds + 1f);
        StartCoroutine(PlayerDrunk(Self as PlayerController, drunk));
    }

    // ─── プレイヤー：あおる → 酔う → 醒めて払う ───
    SpriteRenderer level, surface;
    float shown;        // 見せている液面（0〜1）
    float debt;         // 醒めた後の、まだ払っていない分
    float fullAt;       // 液面がいっぱいに見える量

    IEnumerator PlayerDrunk(PlayerController p, float drunk)
    {
        if (p == null) { ClearBarrel(); yield break; }
        busy = true;
        SkillStatus st = SkillStatus.Of(p);
        st.BeginDefer();                          // あおり始めた時から溜める（一気に削られている最中なので、待たせない）
        fullAt = p.MaxHP * 0.5f;
        PlayerSlimeVisual crystal = PlayerSlimeVisual.Current;
        PlayerSlimeVisual.Mood mood = new PlayerSlimeVisual.Mood { flame = new Color(1f, 0.72f, 0.25f), flameBlend = 0f, facet = new Color(1f, 0.35f, 0.3f), facetBlend = 0f };
        if (crystal != null) crystal.SetMood(moodKey, mood);
        System.Action<float> onDeferred = amount =>
        {
            Vector3 c = CasterPosition + Vector3.up * 0.45f;
            SkillParticles.Burst(c, color, 6, 1.6f, 0.4f, 0.1f, 0.8f);
            if (crystal != null) crystal.Shake(0.04f, 0.15f);
            Sound.PlayFirst("ale_slosh", Sound.Block, 0.35f);
        };
        System.Action<EnemyController> onKill = e =>
        {
            if (!st.Deferring || st.Deferred <= 0f) return;
            st.ForgiveDeferred(st.Deferred * Forgive[I(currentLevel)]);
            Vector3 c = CasterPosition + Vector3.up * (0.25f + 0.5f * shown);
            SkillParticles.Burst(c, new Color(1f, 0.95f, 0.75f, 0.9f), 8, 1.4f, 0.5f, 0.09f, -0.6f);   // 泡がはじける
            SkillFx.Burst(c, 0.1f, 0.45f, SkillFx.A(Color.white, 0.7f), 0.2f, SkillFx.Ring, "Effect", 14);
            Sound.PlayFirst("ale_bubble", Sound.SkillAuto, 0.3f, null, 0.08f);
        };
        st.OnDeferred += onDeferred;
        EnemyController.AnyDied += onKill;

        // あおる（0.6 秒）：樽がゆっくり傾き、光の酒がとくとくと結晶へ。魂の火が琥珀色、結晶が赤らむ
        Sound.PlayFirst("ale_pour", Sound.SkillCast, 0.7f);
        float t = 0f;
        float nextDrop = 0f;
        while (t < 0.6f && CasterAlive)
        {
            t += Time.deltaTime;
            float k = Mathf.Clamp01(t / 0.6f);
            Vector3 top = CasterPosition + new Vector3(0.1f, 1.25f, 0f);
            if (barrel != null)
            {
                barrel.position = top;
                barrel.rotation = Quaternion.Euler(0f, 0f, Mathf.Lerp(0f, 115f, Mathf.SmoothStep(0f, 1f, k)));
            }
            if (t >= nextDrop && k > 0.2f)
            {
                nextDrop = t + 0.05f;
                Vector3 from = top + new Vector3(-0.3f, 0.05f, 0f);
                SkillFx.Beam(from, CasterPosition + new Vector3(-0.05f, 0.75f, 0f), SkillFx.A(color, 0.8f), 0.12f, 0.07f);
                SkillParticles.Burst(CasterPosition + Vector3.up * 0.75f, color, 2, 0.8f, 0.3f, 0.08f, 1.2f);
            }
            mood.flameBlend = k; mood.facetBlend = 0.22f * k;
            yield return null;
        }
        // 空の樽は泡になって消える
        if (barrel != null)
        {
            SkillParticles.Burst(barrel.position, new Color(1f, 0.95f, 0.75f, 0.9f), 14, 1.2f, 0.8f, 0.1f, -0.5f);
            ClearBarrel();
        }
        if (crystal != null) { crystal.Swell(0.7f); crystal.FlashCrystal(0.4f); }
        mood.flameBlend = 1f; mood.facetBlend = 0.22f;
        MakeLevel();

        // 酔っている間：ふらつく。溜めた分は結晶の中の液面
        float t0 = Time.time;
        while (Time.time - t0 < drunk - 0.6f && CasterAlive)
        {
            float tt = Time.time - t0;
            if (crystal != null) crystal.Sway = 0.07f * Mathf.Sin(tt * 2.6f) + 0.03f * Mathf.Sin(tt * 4.3f + 1f);
            DrawLevel(st.Deferred, 6f);
            if (Random.value < Time.deltaTime * 3f)
                SkillParticles.Burst(CasterPosition + new Vector3(Random.Range(-0.2f, 0.2f), 0.9f, 0f), new Color(1f, 0.9f, 0.6f, 0.7f), 1, 0.4f, 0.7f, 0.07f, -0.4f);
            yield return null;
        }
        st.OnDeferred -= onDeferred;
        EnemyController.AnyDied -= onKill;
        debt = st.EndDefer();
        if (!CasterAlive) { Cleanup(crystal); yield break; }

        // 醒める：Lv3 は火酒の息（溜めた分の 3 割を周りへ）
        if (currentLevel >= 3 && debt > 0f)
        {
            Vector3 c = CasterPosition;
            float r = breathRadius * Engrave.RangeMul;
            float dmg = debt * breathRatio;
            SkillFx.Burst(c + Vector3.up * 0.3f, 0.3f, r * 2f, new Color(1f, 0.6f, 0.15f, 0.9f), 0.35f, SkillFx.Ring, "Effect", 12);
            SkillFx.Burst(c + Vector3.up * 0.3f, 0.2f, r * 1.7f, new Color(1f, 0.85f, 0.4f, 0.55f), 0.3f, SkillFx.Glow, "Effect", 11);
            SkillParticles.Burst(c + Vector3.up * 0.3f, new Color(1f, 0.6f, 0.2f), 26, 5f, 0.45f, 0.13f, 0f);
            CameraShake.Shake(0.1f, 0.2f);
            Sound.PlayFirst("ale_breath", Sound.Release, 0.9f);
            foreach (Component o in SkillEffects.OpponentsIn(caster, c, r)) SkillEffects.Damage(caster, o, dmg);
        }
        Sound.PlayFirst("ale_sober", Sound.SkillAuto, 0.5f);

        // 払う：6 秒かけて、0.5 秒ごとに HP から引く（小さな赤い数字）。液面がゆっくり下がる
        int ticks = Mathf.Max(1, Mathf.RoundToInt(paySeconds / 0.5f));
        float per = debt / ticks;
        float swayFrom = crystal != null ? crystal.Sway : 0f;
        for (int n = 0; n < ticks && CasterAlive; n++)
        {
            float w = 0f;
            while (w < 0.5f && CasterAlive)
            {
                w += Time.deltaTime;
                float left = debt - per * (w / 0.5f);
                DrawLevel(Mathf.Max(0f, left), 10f);
                float fade = 1f - (n + w / 0.5f) / ticks;
                if (crystal != null) crystal.Sway = 0.05f * fade * Mathf.Sin(Time.time * 2.2f);
                mood.flameBlend = Mathf.Lerp(0.35f, 1f, fade); mood.facetBlend = 0.22f * fade;
                yield return null;
            }
            if (!CasterAlive) break;
            if (per > 0f)
            {
                p.PayDeferred(per);
                debt = Mathf.Max(0f, debt - per);
                RedNumber(CasterPosition + new Vector3(Random.Range(-0.25f, 0.25f), 0.8f, 0f), per);
            }
        }
        // 払い終わる：魂の火が水色に戻り、ふらつきが止まる
        Cleanup(crystal);
        if (CasterAlive && crystal != null) crystal.Swell(0.4f);
        EndEffectNow();
    }

    void Cleanup(PlayerSlimeVisual crystal)
    {
        busy = false; debt = 0f; shown = 0f;
        if (crystal != null) { crystal.ClearMood(moodKey); crystal.Sway = 0f; }
        if (level != null) Destroy(level.gameObject);
        if (surface != null) Destroy(surface.gameObject);
        level = null; surface = null;
        ClearBarrel();
        lastHP = -1f; recent.Clear();
    }

    // 結晶の中の琥珀色の液面（下から溜まる帯と、上の明るい線）
    void MakeLevel()
    {
        Vector3 c = CasterPosition;
        level = SkillFx.Make("AleLevel", SkillFx.Square, c, 0.1f, SkillFx.A(color, 0.55f), "Player", 3);
        surface = SkillFx.Make("AleSurface", SkillFx.Square, c, 0.1f, new Color(1f, 0.95f, 0.7f, 0.9f), "Player", 4);
        shown = 0f;
    }

    void DrawLevel(float amount, float follow)
    {
        if (level == null || surface == null) return;
        float target = Mathf.Clamp01(amount / Mathf.Max(1f, fullAt));
        shown = Mathf.Lerp(shown, target, 1f - Mathf.Exp(-follow * Time.deltaTime));
        PlayerSlimeVisual crystal = PlayerSlimeVisual.Current;
        float sway = crystal != null ? crystal.Sway : 0f;
        const float bottom = 0.12f, height = 0.62f, width = 0.3f;
        float h = Mathf.Max(0.001f, height * shown);
        Vector3 c = CasterPosition + new Vector3(sway, bottom, 0f);
        float tilt = -sway * 120f;                                  // ふらつくと液面が傾く
        float wNarrow = width * (0.55f + 0.45f * Mathf.Sin(Mathf.Clamp01(shown) * Mathf.PI));   // 八面体の形に合わせて、まん中が広い
        Vector2 native = level.sprite.bounds.size;
        level.enabled = surface.enabled = shown > 0.01f;
        level.transform.position = c + Vector3.up * h * 0.5f;
        level.transform.localScale = new Vector3(width * 0.8f / native.x, h / native.y, 1f);
        surface.transform.position = c + Vector3.up * h;
        surface.transform.rotation = Quaternion.Euler(0f, 0f, tilt);
        surface.transform.localScale = new Vector3(wNarrow / native.x, 0.035f / native.y, 1f);
    }

    // 小さな赤い数字（敵のダメージの数字を借りる）
    static void RedNumber(Vector3 pos, float amount)
    {
        GameObject prefab = null;
        foreach (EnemyController e in EnemyController.Active)
            if (e != null && e.damageTextPrefab != null) { prefab = e.damageTextPrefab; break; }
        if (prefab == null) return;
        GameObject obj = Instantiate(prefab, pos, Quaternion.identity);
        DamageText dt = obj.GetComponent<DamageText>();
        if (dt == null) return;
        dt.normalColor = new Color(1f, 0.3f, 0.25f);
        dt.Setup(amount, false);
        TMPro.TextMeshPro tmp = obj.GetComponent<TMPro.TextMeshPro>();
        if (tmp != null) tmp.fontSize = 2.6f;
    }

    // ─── 敵（酒樽運び）：5 秒の間、受けたダメージを溜めて倒れない → 醒めると一気に受ける ───
    IEnumerator EnemyDrunk(EnemyController e)
    {
        if (e == null) yield break;
        busy = true;
        SkillStatus st = SkillStatus.Of(e);
        st.BeginDefer();
        Vector3 p0 = e.transform.position;
        SkillFx.Burst(p0 + Vector3.up * 0.5f, 0.3f, 1.6f, SkillFx.A(color, 0.8f), 0.35f, SkillFx.Glow, "Effect", 9);
        SkillParticles.Burst(p0 + Vector3.up * 0.8f, color, 14, 2f, 0.6f, 0.11f, 0.8f);
        Sound.PlayFirst("ale_pour", Sound.EnemySkill, 0.6f);
        // 頭の上の印：枠（うすい琥珀色）と、溜まるほど上がる液面
        SpriteRenderer frame = SkillFx.Make("AleMarkFrame", SkillFx.Square, p0, 0.1f, SkillFx.A(color, 0.25f), "Effect", 9);
        SpriteRenderer fill = SkillFx.Make("AleMarkFill", SkillFx.Square, p0, 0.1f, SkillFx.A(color, 0.9f), "Effect", 10);
        SpriteRenderer top = SkillFx.Make("AleMarkTop", SkillFx.Square, p0, 0.1f, new Color(1f, 0.95f, 0.7f, 0.95f), "Effect", 11);
        const float w = 0.26f, h = 0.34f;
        Vector2 native = frame.sprite.bounds.size;
        float seen = 0f;
        float t0 = Time.time;
        while (Time.time - t0 < enemyDrunk && e != null && !e.IsDeadNow)
        {
            Vector3 c = e.transform.position + new Vector3(0f, 1.05f + 0.03f * Mathf.Sin(Time.time * 3f), 0f);
            float target = Mathf.Clamp01(st.Deferred / Mathf.Max(1f, e.maxHP * 0.6f));
            seen = Mathf.Lerp(seen, target, 1f - Mathf.Exp(-8f * Time.deltaTime));
            float fh = Mathf.Max(0.02f, h * seen);
            frame.transform.position = c + Vector3.up * h * 0.5f;
            frame.transform.localScale = new Vector3(w / native.x, h / native.y, 1f);
            fill.transform.position = c + Vector3.up * fh * 0.5f;
            fill.transform.localScale = new Vector3(w * 0.85f / native.x, fh / native.y, 1f);
            top.transform.position = c + Vector3.up * fh;
            top.transform.rotation = Quaternion.Euler(0f, 0f, 6f * Mathf.Sin(Time.time * 4f));
            top.transform.localScale = new Vector3(w * 0.9f / native.x, 0.03f / native.y, 1f);
            if (Random.value < Time.deltaTime * 4f)
                SkillParticles.Burst(c + Vector3.up * fh, new Color(1f, 0.95f, 0.75f, 0.8f), 1, 0.4f, 0.5f, 0.06f, -0.4f);
            yield return null;
        }
        if (frame != null) Destroy(frame.gameObject);
        if (fill != null) Destroy(fill.gameObject);
        if (top != null) Destroy(top.gameObject);
        float all = st != null ? st.EndDefer() : 0f;
        busy = false; lastHP = -1f; recent.Clear();
        if (e == null || e.IsDeadNow) yield break;
        // 醒める：溜めた分を一気に受ける
        Vector3 pe = e.transform.position;
        SkillFx.Burst(pe + Vector3.up * 0.5f, 0.3f, 1.4f, SkillFx.A(color, 0.9f), 0.25f, SkillFx.Ring, "Effect", 10);
        SkillParticles.Burst(pe + Vector3.up * 0.9f, color, 16, 3f, 0.5f, 0.11f, 1.5f);
        if (all > 0f) { Sound.Play(Sound.EnemyHitCrit, 0.7f); e.PayDeferred(all); }
    }

    protected override void OnDestroy()
    {
        base.OnDestroy();
        Component self = Self;
        if (busy && self != null) { SkillStatus st = SkillStatus.Find(self); if (st != null && st.Deferring) st.EndDefer(); }
        PlayerSlimeVisual crystal = PlayerSlimeVisual.Current;
        if (!IsEnemyCast && crystal != null) { crystal.ClearMood(moodKey); crystal.Sway = 0f; }
        if (level != null) Destroy(level.gameObject);
        if (surface != null) Destroy(surface.gameObject);
        ClearBarrel();
    }

    public override void Describe(List<(string label, string value)> o, SkillLevelData lv, int level)
    {
        int i = I(level);
        o.Add(("発動", $"{Sec(burstWindow)}の間に 最大HPの{Pct(burstRatio)}以上を受けた時"));
        o.Add(("酔う時間", $"{Sec(Drunk[i])}（受けたダメージを HP から減らさず溜める）"));
        o.Add(("敵を倒すと", $"溜めた分の{Pct(Forgive[i])}が消える"));
        o.Add(("醒めると", $"溜めた分を{Sec(paySeconds)}かけて HP から払う"));
        if (level >= 3) o.Add(("火酒の息", $"醒める瞬間、溜めた分の{Pct(breathRatio)}を周り（半径{breathRadius:0.#}）の敵へ"));
    }
}
