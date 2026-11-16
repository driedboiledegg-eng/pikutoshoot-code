using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// ★ 3章：鍛え直し（炉の番人。2026-11-16 作り直し：docs/CHAPTER3_SKILL_REDESIGN.md §1）手動・型C「熱した武器で、溜めずに解放」
//   武器に「熱」を何回分か入れる。熱があるうちは、長押しすればすぐ満タン・解放の後の近接の待ちと遠距離のオーバーヒートが無い。
//   熱い解放は威力がさらに上がる。解放 1 回で熱を 1 つ使う（熱い解放と次の解放の間は 0.4 秒あける）。
//   熱を使い切るか制限時間が来ると、4 秒間、武器を溜められない（冷える。ふつうの攻撃は続く。全 Lv 同じ）。
//   制限時間は最後の槌を打ち終えてから、CT は冷え終わってから数える。
//   Lv：熱 3/3/4/4/5 回、熱い解放 ×1.2/1.25/1.25/1.3/1.3、制限時間 8/8/8/9/9 秒。Lv3 飛び火（当たった所の周り 0.8 に半分のダメージ）、Lv5 仕上げの一打（最後の熱はさらに ×2・半径 1.2 の火の爆ぜ）
//   仕組みは ForgeHeat（置き場）と WeaponBase.UpdateCharge（溜めと解放）・WeaponChargeFx（武器の焼け具合）
//   演出：① 炉の紋の魔法陣が縮んで収まる・魂の火が橙へ ② 炎の柱・火の粉・武器が赤く焼ける ③ 光の槌が結晶を熱の数だけ打つ（火花・揺れ・熱の火の玉）
//         ④ 槌がほどけ、柱が沈む ⑤ 熱い間：火の玉が結晶の周りを回る。解放のたびに 1 つ武器へ吸い込まれる ⑥ 冷える 4 秒：白い湯気、魂の火が水色へ
//   敵（炉の番人・魔法陣あり）：赤い炉の魔法陣と届く範囲の円（半径 3）。槌で地面を 2 回打つ → 範囲の仲間の武器へ炎の筋。焼けた武器は次の 1 回の攻撃が ×1.8（8 秒で冷める）
public class ReforgeSkill : SkillBase
{
    public override SkillChannel Channels => SkillChannel.Cast | SkillChannel.Buff | (currentLevel >= 3 ? SkillChannel.Damage : SkillChannel.None);
    protected override bool StunCancelsWindup => true;
    protected override float PlayerChargeTime => 0.5f;
    protected override float DefaultEnemyWindup => 1.2f;
    protected override EnemyPartsVisual.SkillPose EnemyPose => EnemyPartsVisual.SkillPose.Raise;
    protected override MagicCircleTextures.Style? CastCircle => MagicCircleTextures.Style.Star;
    protected override Color SkillColor => color;
    public override float PreviewRadius => IsEnemyCast ? enemyRadius : 0f;
    public override void CollectHighlights(List<Component> into) { AddPlayerWeapons(into); }

    [Header("=== 鍛え直し ===")]
    [Tooltip("Lv3：飛び火の半径")]
    public float splashRadius = 0.8f;
    [Tooltip("Lv5：仕上げの一打の火の爆ぜの半径")]
    public float finishRadius = 1.2f;
    [Tooltip("敵（炉の番人）：届く半径・次の 1 回の攻撃の倍率・冷めるまでの秒数")]
    public float enemyRadius = 3f;
    public float enemyPower = 1.8f;
    public float enemySeconds = 8f;
    public Color color = new Color(1f, 0.42f, 0.14f, 0.95f);

    static readonly int[] Heat = { 3, 3, 4, 4, 5 };
    static readonly float[] HotMul = { 1.2f, 1.25f, 1.25f, 1.3f, 1.3f };
    static readonly float[] Limit = { 8f, 8f, 8f, 9f, 9f };
    static int I(int level) => Mathf.Clamp(level, 1, 5) - 1;

    static readonly Color Molten = new Color(1f, 0.62f, 0.18f, 1f);
    static readonly Color HotWhite = new Color(1f, 0.95f, 0.7f, 1f);
    static readonly Color FlameOrange = new Color(1f, 0.55f, 0.15f, 1f);
    const float CrystalMid = 0.5f, CrystalTop = 0.95f;

    // 槌を打つのにかかる時間（振りかぶり 0.25 秒＋0.3 秒おき。4 打目からは 0.15 秒おき）
    static float StrikeGap(int k) => k == 0 ? 0f : k >= 3 ? 0.15f : 0.3f;
    static float ForgeSeconds(int n) { float t = 0.5f + 0.25f + 0.25f; for (int k = 0; k < n; k++) t += StrikeGap(k); return t; }

    object moodKey;
    PlayerSlimeVisual.Mood mood;
    MagicCircleFx furnace;
    Coroutine igniteRoutine, forgeRoutine, enemyStrikeRoutine;
    SkillRangeMark enemyMark;
    readonly List<SpriteRenderer> orbs = new List<SpriteRenderer>();
    readonly List<GameObject> props = new List<GameObject>();   // 柱・槌など、途中でやめた時に消す物
    float orbAngle;
    bool subscribed;
    int burstSerial = -1;

    // ━━━ 予告（ため）━━━
    protected override SkillCastFx.Charge BeginChargeFx(float duration)
    {
        SkillCastFx.Charge c = base.BeginChargeFx(duration);
        if (IsEnemyCast)
        {
            enemyMark = SkillFx.GroundRing(CasterPosition, enemyRadius, SkillFx.A(color, 0.9f), duration + 0.4f, CasterTransform);
            enemyStrikeRoutine = StartCoroutine(EnemyGroundStrikes(duration));
            return c;
        }
        igniteRoutine = StartCoroutine(Ignite(duration));
        return c;
    }

    // ① 炉に火が入る：大きな赤橙の炉の紋が回りながら縮んで足元に収まる。魂の火は水色から橙へ、結晶の回転が速まる
    IEnumerator Ignite(float duration)
    {
        EnsureMood();
        furnace = MagicCircleFx.Spawn(CasterPosition, 3.0f, SkillFx.A(color, 0.9f), MagicCircleTextures.Style.Star,
            duration + 2.6f, CasterTransform, unfold: Mathf.Max(0.2f, duration), shrinkFrom: 2.0f);
        Sound.Play(Sound.EnemyWindup, 0.7f, null, 0.05f, 0f);
        SkillParticles.Gather(CasterPosition + Vector3.up * 0.3f, color, 2.2f, duration, CasterTransform);
        float t = 0f;
        while (t < duration)
        {
            t += Time.deltaTime;
            float k = Mathf.Clamp01(t / duration);
            mood.flameBlend = k;
            mood.spinMul = Mathf.Lerp(1f, 2.2f, k);
            yield return null;
        }
        igniteRoutine = null;
    }

    void EnsureMood()
    {
        if (moodKey != null) return;
        moodKey = new object();
        mood = new PlayerSlimeVisual.Mood { flame = FlameOrange, flameBlend = 0f, spinMul = 1f };
        if (PlayerSlimeVisual.Current != null) PlayerSlimeVisual.Current.SetMood(moodKey, mood);
    }
    void DropMood()
    {
        if (moodKey != null && PlayerSlimeVisual.Current != null) PlayerSlimeVisual.Current.ClearMood(moodKey);
        moodKey = null; mood = null;
    }

    protected override void OnChargeCancelled()
    {
        if (igniteRoutine != null) { StopCoroutine(igniteRoutine); igniteRoutine = null; }
        if (enemyStrikeRoutine != null) { StopCoroutine(enemyStrikeRoutine); enemyStrikeRoutine = null; }
        if (furnace != null) { furnace.Close(); furnace = null; }
        if (enemyMark != null) { enemyMark.Close(); enemyMark = null; }
        DropMood();
    }

    protected override void OnActivate()
    {
        if (IsEnemyCast) { EnemyForge(); return; }
        int i = I(currentLevel);
        float limit = Limit[i] * Engrave.DurationMul;
        // 効き目（槌 → 熱い間 → 冷える 4 秒）が終わってから CT を数える。熱を早く使い切った時は EndEffectNow で切り上げる
        HoldCooldown(ForgeSeconds(Heat[i]) + limit + ForgeHeat.CoolSeconds + 0.3f);
        if (forgeRoutine != null) StopCoroutine(forgeRoutine);
        forgeRoutine = StartCoroutine(PlayerForge(i, limit));
    }

    // ━━━ プレイヤー ━━━
    static void Stretch(SpriteRenderer sr, Vector3 pos, float w, float h)
    {
        if (sr == null) return;
        float nat = Mathf.Max(0.001f, sr.sprite.bounds.size.x);
        sr.transform.position = pos;
        sr.transform.localScale = new Vector3(w / nat, Mathf.Max(0.001f, h) / nat, 1f);
    }
    SpriteRenderer Prop(string name, Sprite sprite, float diameter, Color c, string layer, int order, Transform parent = null)
    {
        SpriteRenderer sr = SkillFx.Make(name, sprite, CasterPosition, diameter, c, layer, order, parent);
        if (parent == null) props.Add(sr.gameObject);
        return sr;
    }
    void ClearProps()
    {
        foreach (GameObject g in props) if (g != null) Destroy(g);
        props.Clear();
    }

    IEnumerator PlayerForge(int i, float limit)
    {
        int n = Heat[i];
        EnsureMood();
        mood.flameBlend = 1f; mood.spinMul = 2.2f;
        PlayerSlimeVisual crystal = PlayerSlimeVisual.Current;
        ForgeHeat.Begin(HotMul[i], currentLevel >= 5);
        Subscribe();
        burstSerial = -1;

        // ② 炉が開く（0.5 秒）：魔法陣の真ん中が溶けた鉄の色に光る。結晶を包む炎の柱、熱のゆらぎ、火の粉。武器は 1 本ずつ赤く焼け始める
        SpriteRenderer molten = Prop("ForgeMolten", SkillFx.Glow, 0.2f, SkillFx.A(Molten, 0f), "Shadow", 6);
        SpriteRenderer pillarBack = Prop("ForgePillarBack", SkillFx.Glow, 0.2f, SkillFx.A(color, 0f), "Player", -1);
        SpriteRenderer pillarFront = Prop("ForgePillarFront", SkillFx.Glow, 0.2f, SkillFx.A(HotWhite, 0f), "Effect", 6);
        SpriteRenderer[] haze = new SpriteRenderer[4];
        for (int h = 0; h < haze.Length; h++) haze[h] = Prop("ForgeHaze", SkillFx.Glow, 0.2f, new Color(1f, 1f, 1f, 0f), "Effect", 7);
        ParticleSystem embers = SkillParticles.Rising(CasterTransform, Molten, 0.45f, 26f, 1.6f, 0.07f);
        float pillar = 0f;      // 柱の高さ（0 → 1）
        float sparkTimer = 0f;
        System.Action frame = () =>
        {
            Vector3 p = CasterPosition;
            float fl = 0.85f + 0.15f * Mathf.Sin(Time.time * 23f);
            SkillFx.SetDiameter(molten, 1.5f * (0.9f + 0.1f * fl));
            molten.transform.position = p;
            molten.color = SkillFx.A(Molten, 0.75f * pillar * fl);
            float hgt = 2.3f * pillar;
            Stretch(pillarBack, p + Vector3.up * (hgt * 0.5f), 1.05f + 0.08f * Mathf.Sin(Time.time * 9f), hgt);
            pillarBack.color = SkillFx.A(color, 0.55f * pillar * fl);
            Stretch(pillarFront, p + Vector3.up * (hgt * 0.45f), 0.5f + 0.05f * Mathf.Sin(Time.time * 13f), hgt * 0.9f);
            pillarFront.color = SkillFx.A(HotWhite, 0.28f * pillar * fl);
            for (int h = 0; h < haze.Length; h++)
            {
                // 熱のゆらぎ：細い白い筋が左右に揺れながら昇る
                float ph = Mathf.Repeat(Time.time * 0.9f + h * 0.25f, 1f);
                float x = (h - 1.5f) * 0.42f + 0.08f * Mathf.Sin(Time.time * 6f + h * 2f);
                Stretch(haze[h], p + new Vector3(x, 0.3f + ph * 2.0f, 0f), 0.1f, 0.7f);
                haze[h].color = new Color(1f, 1f, 1f, 0.1f * pillar * Mathf.Sin(ph * Mathf.PI));
            }
            sparkTimer -= Time.deltaTime;
            if (pillar > 0.3f && sparkTimer <= 0f)
            {
                sparkTimer = 0.07f;
                SkillParticles.Burst(p + new Vector3(Random.Range(-0.35f, 0.35f), Random.Range(0.1f, 1.2f), 0f), HotWhite, 1, 1.6f, 0.5f, 0.06f, -1.2f);
            }
        };

        Sound.Play(Sound.SkillCast, 0.8f);
        if (furnace != null) furnace.Flash();
        IReadOnlyList<WeaponBase> weapons = WeaponSlotManager.Instance != null ? WeaponSlotManager.Instance.ActiveWeapons : null;
        int wCount = weapons != null ? weapons.Count : 0, wNext = 0;
        float t = 0f;
        while (t < 0.5f && CasterAlive)
        {
            t += Time.deltaTime;
            pillar = Mathf.Clamp01(t / 0.3f);
            ForgeHeat.Glow = Mathf.Lerp(0f, 0.25f, t / 0.5f);
            // 武器は 1 本ずつ炎をくぐる（順に火花が散って赤くなる）
            while (wNext < wCount && t >= 0.1f + 0.4f * wNext / Mathf.Max(1, wCount))
            {
                WeaponBase w = weapons[wNext++];
                if (w == null || !w.gameObject.activeInHierarchy) continue;
                SkillFx.Beam(CasterPosition + Vector3.up * CrystalMid, w.transform.position, SkillFx.A(color, 0.7f), 0.18f, 0.12f);
                SkillParticles.Burst(w.transform.position, color, 8, 2.2f, 0.35f, 0.08f);
            }
            frame();
            yield return null;
        }

        // ③ 槌を打つ：結晶の上に半透明の光の槌が現れて振りかぶる（0.25 秒）→ 熱の数だけ結晶を打つ
        Transform hammer = MakeHammer(out SpriteRenderer[] hammerParts);
        const float RaiseAngle = -35f, HitAngle = 90f;
        float angle = 0f;
        System.Action<float, float> pose = (a, alpha) =>
        {
            if (hammer == null) return;
            hammer.position = CasterPosition + new Vector3(0.78f, CrystalTop, 0f);
            hammer.rotation = Quaternion.Euler(0f, 0f, a);
            foreach (SpriteRenderer sr in hammerParts) if (sr != null) sr.color = SkillFx.A(sr.color, alpha * (sr.sprite == SkillFx.Glow ? 0.5f : 0.7f));
        };
        t = 0f;
        while (t < 0.18f && CasterAlive)   // 現れて振りかぶる
        {
            t += Time.deltaTime;
            angle = Mathf.Lerp(20f, RaiseAngle, t / 0.18f);
            pose(angle, Mathf.Clamp01(t / 0.12f));
            frame();
            yield return null;
        }
        for (int k = 0; k < n && CasterAlive; k++)
        {
            bool last = k == n - 1;
            float raise = last ? RaiseAngle - 25f : RaiseAngle;
            // 持ち上げる（最後の 1 打は大きく振りかぶる）
            float rise = Mathf.Max(0f, StrikeGap(k) - 0.07f);
            t = 0f;
            while (t < rise && CasterAlive)
            {
                t += Time.deltaTime;
                float kk = Mathf.Clamp01(t / rise);
                angle = Mathf.Lerp(HitAngle - 12f, raise, 1f - (1f - kk) * (1f - kk));
                pose(angle, 1f);
                frame();
                yield return null;
            }
            // 振り下ろす
            float from = k == 0 ? raise : angle;
            t = 0f;
            while (t < 0.07f && CasterAlive)
            {
                t += Time.deltaTime;
                float kk = Mathf.Clamp01(t / 0.07f);
                pose(Mathf.Lerp(from, HitAngle, kk * kk), 1f);
                frame();
                yield return null;
            }
            angle = HitAngle;
            // 打った：金床の音・結晶が白く光る・火花が四方へ・小さく揺れる・熱の火の玉が 1 つ生まれる・武器の焼け具合が一段上がる
            Vector3 top = CasterPosition + Vector3.up * CrystalTop;
            Sound.Play(Sound.Block, last ? 1f : 0.8f, null, 0.02f, 0.02f);
            Sound.Play(Sound.EnemyHitCrit, last ? 0.7f : 0.4f, null, 0.02f);
            if (crystal != null) { crystal.FlashCrystal(last ? 1f : 0.75f); crystal.Swell(last ? 0.7f : 0.35f); }
            SkillParticles.Burst(top, HotWhite, last ? 36 : 16, last ? 5.5f : 3.6f, last ? 0.55f : 0.4f, 0.09f, 2.5f);
            SkillParticles.Burst(top, color, last ? 18 : 8, last ? 3.5f : 2.4f, 0.45f, 0.12f);
            SkillFx.Burst(top, 0.3f, last ? 2.8f : 1.6f, SkillFx.A(HotWhite, 0.85f), last ? 0.32f : 0.22f, SkillFx.Ring, "Effect", 12);
            SkillFx.Burst(top, 0.3f, last ? 1.6f : 1.0f, SkillFx.A(Color.white, 0.8f), 0.14f, SkillFx.Glow, "Effect", 13);
            CameraShake.Shake(last ? 0.16f : 0.06f, last ? 0.28f : 0.1f);
            if (furnace != null) furnace.Flash();
            ForgeHeat.AddCharge();
            ForgeHeat.Glow = Mathf.Lerp(0.4f, 1f, n > 1 ? (float)k / (n - 1) : 1f);
            AddOrb(top);
            if (last)
            {
                // 最後の 1 打は、ほんの一瞬だけ時間が止まる
                object stop = new object();
                SlowMotion.Request(stop, 0.05f);
                yield return new WaitForSecondsRealtime(0.06f);
                SlowMotion.Release(stop);
            }
        }

        // ④ 仕上がり（0.25 秒）：槌は火の粉になってほどけ、炎の柱が沈み、魔法陣が閉じる。武器は黄白に輝いたまま、魂の火は橙のまま
        ForgeHeat.Glow = 1f;
        ForgeHeat.StartLimit(limit);   // 制限時間は、最後の槌を打ち終えてから
        if (hammer != null)
        {
            SkillParticles.Burst(hammer.position + hammer.up * 0.7f, HotWhite, 22, 2.4f, 0.6f, 0.08f, -0.8f);
            Destroy(hammer.gameObject);
        }
        Sound.Play(Sound.BulletFall, 0.6f, null, 0.05f, 0f);
        if (furnace != null) { furnace.Close(); furnace = null; }
        if (embers != null) { var em = embers.emission; em.enabled = false; Destroy(embers.gameObject, 2f); }
        t = 0f;
        while (t < 0.25f && CasterAlive)
        {
            t += Time.deltaTime;
            pillar = 1f - Mathf.Clamp01(t / 0.25f);
            frame();
            yield return null;
        }
        ClearProps();

        // ⑤ 熱い間：熱の火の玉が結晶の周りを回る（Update）。解放のたびに 1 つ武器へ吸い込まれる（OnReleased）
        while (ForgeHeat.Hot && CasterAlive)
        {
            ForgeHeat.Tick();
            yield return null;
        }
        ForgeHeat.Tick();   // 時間切れなら、ここで冷え始める

        // ⑥ 冷える 4 秒：武器は黄白 → 赤 → 暗い赤、白い湯気（WeaponChargeFx）。魂の火はゆっくり水色へ
        while (ForgeHeat.Cooling && CasterAlive)
        {
            float k = 1f - ForgeHeat.Cooling01;
            if (mood != null) { mood.flameBlend = 1f - k; mood.spinMul = Mathf.Lerp(2.2f, 1f, k); }
            yield return null;
        }
        Finish();
        EndEffectNow();   // ここから CT を数える
        forgeRoutine = null;
    }

    // 半透明の光の槌（柄の下の端が回る中心。柄は上へ伸び、先に頭）
    Transform MakeHammer(out SpriteRenderer[] parts)
    {
        GameObject root = new GameObject("ForgeHammer_Auto");
        root.transform.position = CasterPosition + new Vector3(0.78f, CrystalTop, 0f);
        props.Add(root);
        SpriteRenderer handle = SkillFx.Make("Handle", SkillFx.Square, root.transform.position, 0.1f, SkillFx.A(HotWhite, 0f), "Effect", 14, root.transform);
        SpriteRenderer head = SkillFx.Make("Head", SkillFx.Square, root.transform.position, 0.1f, SkillFx.A(Molten, 0f), "Effect", 15, root.transform);
        SpriteRenderer glow = SkillFx.Make("HeadGlow", SkillFx.Glow, root.transform.position, 1.1f, SkillFx.A(HotWhite, 0f), "Effect", 13, root.transform);
        float nat = Mathf.Max(0.001f, handle.sprite.bounds.size.x);
        handle.transform.localPosition = new Vector3(0f, 0.36f, 0f);
        handle.transform.localScale = new Vector3(0.08f / nat, 0.72f / nat, 1f);
        head.transform.localPosition = new Vector3(0f, 0.78f, 0f);
        head.transform.localScale = new Vector3(0.56f / nat, 0.3f / nat, 1f);
        glow.transform.localPosition = new Vector3(0f, 0.78f, 0f);
        parts = new[] { handle, head, glow };
        return root.transform;
    }

    void AddOrb(Vector3 at)
    {
        SpriteRenderer orb = SkillFx.Make("HeatOrb_Auto", SkillFx.Glow, at, 0.34f, SkillFx.A(Molten, 0.95f), "Effect", 11);
        SkillFx.Make("Core", SkillFx.Glow, at, 0.5f, SkillFx.A(HotWhite, 0.9f), "Effect", 12, orb.transform);
        orbs.Add(orb);
    }

    protected override void Update()
    {
        base.Update();
        if (orbs.Count == 0) return;
        // 熱の火の玉：結晶の周りを回る（残りの数が見える）
        orbAngle += Time.deltaTime * 150f;
        Vector3 c = CasterPosition + Vector3.up * CrystalMid;
        for (int k = 0; k < orbs.Count; k++)
        {
            SpriteRenderer orb = orbs[k];
            if (orb == null) continue;
            float a = (orbAngle + 360f * k / orbs.Count) * Mathf.Deg2Rad;
            Vector3 target = c + new Vector3(Mathf.Cos(a) * 0.72f, Mathf.Sin(a) * 0.3f, 0f);
            orb.transform.position = Vector3.Lerp(orb.transform.position, target, 1f - Mathf.Exp(-12f * Time.deltaTime));
            orb.sortingOrder = Mathf.Sin(a) > 0f ? 3 : 11;   // 奥を回る時は結晶の後ろ
            orb.sortingLayerName = Mathf.Sin(a) > 0f ? "Player" : "Effect";
            if (Mathf.Sin(a) > 0f) orb.sortingOrder = -1;
            float pulse = 0.9f + 0.1f * Mathf.Sin(Time.time * 11f + k);
            SkillFx.SetDiameter(orb, 0.34f * pulse);
        }
    }

    void Subscribe()
    {
        if (subscribed) return;
        subscribed = true;
        ForgeHeat.Released += OnReleased;
        ForgeHeat.HitLanded += OnHotHit;
        ForgeHeat.CoolingBegan += OnCooling;
    }
    void Unsubscribe()
    {
        if (!subscribed) return;
        subscribed = false;
        ForgeHeat.Released -= OnReleased;
        ForgeHeat.HitLanded -= OnHotHit;
        ForgeHeat.CoolingBegan -= OnCooling;
    }

    // 熱い解放：火の玉が 1 つ武器へ吸い込まれる。Lv5 の最後の 1 回は、光の槌がもう一度現れて振り下ろされる
    void OnReleased(bool last)
    {
        Vector3 from = CasterPosition + Vector3.up * CrystalMid;
        if (orbs.Count > 0)
        {
            SpriteRenderer orb = orbs[orbs.Count - 1];
            orbs.RemoveAt(orbs.Count - 1);
            if (orb != null) { from = orb.transform.position; Destroy(orb.gameObject); }
        }
        if (WeaponSlotManager.Instance != null)
            foreach (WeaponBase w in WeaponSlotManager.Instance.ActiveWeapons)
            {
                if (w == null || !w.gameObject.activeInHierarchy) continue;
                SkillFx.Beam(from, w.transform.position, SkillFx.A(Molten, 0.9f), 0.14f, 0.1f);
                SkillParticles.Burst(w.transform.position, HotWhite, 6, 2.4f, 0.3f, 0.08f);
            }
        SkillFx.Burst(from, 0.2f, 0.9f, SkillFx.A(HotWhite, 0.8f), 0.16f, SkillFx.Glow, "Effect", 12);
        if (last && ForgeHeat.Finisher) StartCoroutine(FinisherStrike());
    }

    IEnumerator FinisherStrike()
    {
        Transform hammer = MakeHammer(out SpriteRenderer[] parts);
        float t = 0f;
        while (t < 0.16f && hammer != null)
        {
            t += Time.unscaledDeltaTime;
            float k = Mathf.Clamp01(t / 0.16f);
            hammer.position = CasterPosition + new Vector3(0.78f, CrystalTop, 0f);
            hammer.rotation = Quaternion.Euler(0f, 0f, Mathf.Lerp(-60f, 90f, k * k));
            foreach (SpriteRenderer sr in parts) if (sr != null) sr.color = SkillFx.A(sr.color, sr.sprite == SkillFx.Glow ? 0.55f : 0.8f);
            yield return null;
        }
        Vector3 top = CasterPosition + Vector3.up * CrystalTop;
        Sound.Play(Sound.Block, 1f, null, 0.02f, 0.02f);
        if (PlayerSlimeVisual.Current != null) { PlayerSlimeVisual.Current.FlashCrystal(1f); PlayerSlimeVisual.Current.Swell(0.8f); }
        SkillParticles.Burst(top, HotWhite, 40, 6f, 0.6f, 0.1f, 2.5f);
        SkillFx.Burst(top, 0.4f, 3.4f, SkillFx.A(Molten, 0.9f), 0.35f, SkillFx.Ring, "Effect", 12);
        CameraShake.Shake(0.18f, 0.3f);
        if (hammer != null)
        {
            SkillParticles.Burst(hammer.position + hammer.up * 0.7f, HotWhite, 18, 2.4f, 0.5f, 0.08f, -0.8f);
            props.Remove(hammer.gameObject);
            Destroy(hammer.gameObject);
        }
    }

    // 熱い解放が当たった：火花が爆ぜる。Lv3 飛び火（周りの敵に半分のダメージ）、Lv5 の最後の熱は半径 1.2 の火の爆ぜ
    void OnHotHit(WeaponBase weapon, EnemyController enemy, float damage, Vector3 pos, bool last)
    {
        bool finish = last && currentLevel >= 5;
        SkillParticles.Burst(pos, HotWhite, finish ? 16 : 8, finish ? 4.5f : 3f, 0.3f, 0.08f, 2f);
        Sound.Play(Sound.BulletFall, 0.45f, null, 0.08f);
        if (currentLevel >= 3)
        {
            float r = finish ? finishRadius : splashRadius;
            SkillFx.Burst(pos, 0.3f, r * 2f, SkillFx.A(finish ? Molten : color, 0.8f), finish ? 0.35f : 0.22f, SkillFx.Ring, "Effect", 8);
            SkillFx.Burst(pos, 0.2f, r * 1.4f, SkillFx.A(HotWhite, 0.55f), 0.18f, SkillFx.Glow, "Effect", 9);
            foreach (Component c in SkillEffects.OpponentsIn(caster, pos, r))
            {
                if (c == null || c == enemy) continue;
                SkillEffects.Damage(caster, c, damage * 0.5f);
                SkillParticles.Burst(SkillEffects.PosOf(c) + Vector3.up * 0.2f, color, 5, 2f, 0.3f, 0.09f);
            }
        }
        if (finish && burstSerial != ForgeHeat.ReleaseSerial)
        {
            // 仕上げの一打：1 回の解放で 1 度だけ、大きく揺れて一瞬止まる
            burstSerial = ForgeHeat.ReleaseSerial;
            SkillParticles.Burst(pos, Molten, 30, 5f, 0.6f, 0.14f);
            SkillFx.Burst(pos, 0.5f, finishRadius * 2.6f, SkillFx.A(HotWhite, 0.7f), 0.4f, SkillFx.Glow, "Effect", 10);
            CameraShake.Shake(0.2f, 0.3f);
            StartCoroutine(HitStop(0.07f));
        }
    }
    IEnumerator HitStop(float seconds)
    {
        object stop = new object();
        SlowMotion.Request(stop, 0.05f);
        yield return new WaitForSecondsRealtime(seconds);
        SlowMotion.Release(stop);
    }

    // 冷え始めた：残っていた火の玉は湯気になって消える
    void OnCooling()
    {
        ForgeHeat.Glow = 0f;
        foreach (SpriteRenderer orb in orbs)
            if (orb != null)
            {
                SkillParticles.Burst(orb.transform.position, new Color(0.95f, 0.95f, 0.95f, 0.6f), 6, 1f, 0.6f, 0.12f, -0.6f);
                Destroy(orb.gameObject);
            }
        orbs.Clear();
        Sound.Play(Sound.BulletFall, 0.7f, null, 0.05f, 0f);
        if (WeaponSlotManager.Instance != null)
            foreach (WeaponBase w in WeaponSlotManager.Instance.ActiveWeapons)
                if (w != null && w.gameObject.activeInHierarchy)
                    SkillParticles.Burst(w.transform.position, new Color(0.95f, 0.95f, 0.95f, 0.55f), 8, 1.2f, 0.7f, 0.14f, -0.6f);
    }

    void Finish()
    {
        Unsubscribe();
        ForgeHeat.Glow = 0f;
        foreach (SpriteRenderer orb in orbs) if (orb != null) Destroy(orb.gameObject);
        orbs.Clear();
        ClearProps();
        if (furnace != null) { furnace.Close(); furnace = null; }
        DropMood();
    }

    protected override void OnDestroy()
    {
        base.OnDestroy();
        bool mine = subscribed;
        Finish();
        if (mine) ForgeHeat.Clear();
    }

    // ━━━ 敵（炉の番人）━━━
    // 予告：槌を振り上げ、地面を 2 回打つ（打つたびに火花）
    IEnumerator EnemyGroundStrikes(float duration)
    {
        float[] at = { duration * 0.45f, duration * 0.85f };
        float t = 0f; int k = 0;
        while (k < at.Length && IsWindingUp && CasterAlive)
        {
            t += Time.deltaTime;
            if (t >= at[k])
            {
                k++;
                Vector3 p = CasterPosition + Vector3.down * 0.1f;
                SkillParticles.Burst(p, HotWhite, 14, 3.6f, 0.4f, 0.08f, 2.5f);
                SkillParticles.Burst(p, color, 8, 2.2f, 0.4f, 0.12f);
                SkillFx.Burst(p, 0.3f, 1.4f + 0.5f * k, SkillFx.A(color, 0.8f), 0.25f, SkillFx.Ring, "Effect", 6);
                Sound.Play(Sound.Block, 0.6f, null, 0.05f);
                CameraShake.Shake(0.04f, 0.1f);
            }
            yield return null;
        }
        enemyStrikeRoutine = null;
    }

    static Transform WeaponOf(EnemyController e)
    {
        EnemyWeapon w = e.GetComponentInChildren<EnemyWeapon>();
        if (w != null) return w.transform;
        EnemyMeleeWeapon m = e.GetComponentInChildren<EnemyMeleeWeapon>();
        return m != null ? m.transform : null;
    }

    protected override bool AIWantsToCast()
    {
        foreach (Component c in SkillEffects.AlliesIn(caster, CasterPosition, enemyRadius))
            if (c is EnemyController e && !e.IsDeadNow && WeaponOf(e) != null) return true;
        return false;
    }

    // 効き目：範囲の仲間の武器へ炎の筋が届いて黄白に焼け、焼けた武器は次の 1 回の攻撃が強い（8 秒で冷める）
    void EnemyForge()
    {
        Vector3 pos = CasterPosition;
        if (enemyMark != null) { enemyMark.Close(); enemyMark = null; }
        SkillFx.Burst(pos, 0.5f, enemyRadius * 2f, SkillFx.A(color, 0.8f), 0.5f, SkillFx.Ring, "Effect", 6);
        SkillParticles.Burst(pos + Vector3.up * 0.3f, HotWhite, 20, 4f, 0.5f, 0.09f, 2f);
        foreach (Component c in SkillEffects.AlliesIn(caster, pos, enemyRadius))
        {
            EnemyController e = c as EnemyController;
            if (e == null || e.IsDeadNow) continue;
            Transform wt = WeaponOf(e);
            if (wt == null) continue;
            SkillFx.Beam(pos + Vector3.up * 0.4f, wt.position, SkillFx.A(Molten, 0.9f), 0.3f, 0.14f);
            SkillParticles.Burst(wt.position, HotWhite, 10, 2.5f, 0.4f, 0.08f);
            SkillStatus st = SkillStatus.Of(e);
            st.AddNextAttack(enemyPower, enemySeconds, HotWhite);
            StartCoroutine(EnemyHotWeapon(st, wt));
        }
    }

    // 焼けた武器：黄白の光と火の粉（攻撃するか、冷めるまで）
    IEnumerator EnemyHotWeapon(SkillStatus st, Transform weapon)
    {
        SpriteRenderer glow = SkillFx.Make("HotWeapon_Auto", SkillFx.Glow, weapon.position, 0.7f, SkillFx.A(HotWhite, 0.6f), "Effect", 4, weapon);
        float timer = 0f;
        while (st != null && weapon != null && st.HasNextAttack)
        {
            if (glow != null) glow.color = SkillFx.A(HotWhite, 0.45f + 0.2f * Mathf.Sin(Time.time * 14f));
            timer -= Time.deltaTime;
            if (timer <= 0f)
            {
                timer = 0.14f;
                SkillParticles.Burst(weapon.position + (Vector3)(Random.insideUnitCircle * 0.15f), HotWhite, 1, 1f, 0.35f, 0.06f, -0.8f);
            }
            yield return null;
        }
        if (weapon != null) SkillParticles.Burst(weapon.position, new Color(0.95f, 0.95f, 0.95f, 0.5f), 5, 1f, 0.5f, 0.12f, -0.6f);   // 冷めた（湯気）
        if (glow != null) Destroy(glow.gameObject);
    }

    // ━━━ 説明 ━━━
    public override void Describe(List<(string label, string value)> o, SkillLevelData lv, int level)
    {
        int i = I(level);
        o.Add(("熱", $"{Heat[i]}回"));
        o.Add(("熱い解放", Mul(HotMul[i])));
        o.Add(("制限時間", Sec(Limit[i])));
        o.Add(("冷える", $"{Sec(ForgeHeat.CoolSeconds)}（溜められない）"));
        if (level >= 3) o.Add(("飛び火", $"周り {splashRadius:0.#} に半分のダメージ"));
        if (level >= 5) o.Add(("仕上げの一打", $"最後の熱は さらに{Mul(2f)}・半径 {finishRadius:0.#} の火の爆ぜ"));
    }

    public override bool Preview(SkillLevelData lv, int level, float maxHP, out Outcome o)
    {
        o = Neutral;
        int i = I(level);
        o.power = HotMul[i];
        o.duration = Limit[i];
        return true;
    }
}
