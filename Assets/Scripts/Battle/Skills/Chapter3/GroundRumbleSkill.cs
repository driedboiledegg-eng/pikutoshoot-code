using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// ★ 3章：地鳴り（鉱山の呪い師。2026-11-16 作り直し：docs/CHAPTER3_SKILL_REDESIGN.md §2）手動・型B「重い鎧ほど揺れに弱い」
//   足元から地面を伝う揺れの波が外へ何度か走る（広がり切るまで 0.6 秒、波と波の間 0.4 秒）。通った敵に 1 回ずつ当たる。
//   揺れのダメージは防御を無視し、防御 1 につき +8%（SkillEffects.DamageByDefense）。
//   転倒：防御 5 以上の敵は膝をついて 0.6 秒すくむ（中ボス・ボスは 0.3 秒）。軽い敵はよろめくだけ（見た目だけ）
//   Lv：波 2/2/3/3/3、半径 2.6/2.6/2.6/3.0/3.0。Lv3 から 3 つ目は大きな波（転倒 1.0 秒）。1 波のダメージ・MP・CT はデータ（Chapter3SkillsMenu）
//   前の「防御を半分に」「Lv3 範囲 +25%・Lv5 ×1.5」はやめた。CT は最後の波が広がり切ってから数える
//   演出：① ため 0.7 秒（土色と紫の魔法陣が縮む・結晶が沈む・小石が浮く）② 打ち下ろし 0.3 秒（結晶が持ち上がって落ちる・ひび）
//         ③ 波（割れ目と土の輪が外へ。波のたびに結晶がまた打つ）④ 当たり（土が跳ねる・重い敵に光るひび）⑤ 終わり（小石が落ちる）
//   敵（鉱山の呪い師・魔法陣あり）：杖で地面を 2 回突く・届く範囲の円 → 波がプレイヤーを通るたびに小さなダメージと、武器の溜めが消える。前の「受けるダメージ ×1.25」はやめた
public class GroundRumbleSkill : SkillBase
{
    public override SkillChannel Channels => SkillChannel.Cast | SkillChannel.Damage | SkillChannel.Status;
    protected override bool StunCancelsWindup => true;
    protected override float PlayerChargeTime => 0.7f;
    protected override float DefaultEnemyWindup => 1.0f;
    protected override EnemyPartsVisual.SkillPose EnemyPose => EnemyPartsVisual.SkillPose.Slam;   // ★ 2026-12-23 両手で地面を叩く
    protected override MagicCircleTextures.Style? CastCircle => MagicCircleTextures.Style.Rune;
    protected override Color SkillColor => color;
    public override float PreviewRadius => Radius(currentLevel);
    public override void CollectHighlights(List<Component> into)
    {
        into.AddRange(SkillEffects.OpponentsIn(caster, CasterPosition, Radius(currentLevel)));
    }
    protected override bool AIWantsToCast() => NearestOpponent(Radius(currentLevel) * 1.1f) != null;

    [Header("=== 地鳴り ===")]
    [Tooltip("波が広がり切るまでの秒数・波と波の間の秒数")]
    public float spreadSeconds = 0.6f;
    public float waveGap = 0.4f;
    [Tooltip("転倒する防御の下限・転倒の秒数（中ボス・ボスは eliteKnockdown）・Lv3 からの大きな波の転倒")]
    public float heavyDefense = 5f;
    public float knockdown = 0.6f;
    public float eliteKnockdown = 0.3f;
    public float bigKnockdown = 1.0f;
    [Tooltip("防御 1 につき増えるダメージ")]
    public float perDefense = 0.08f;
    public Color color = new Color(0.65f, 0.45f, 0.85f, 0.9f);

    static readonly int[] Waves = { 2, 2, 3, 3, 3 };
    static readonly float[] RadiusByLv = { 2.6f, 2.6f, 2.6f, 3.0f, 3.0f };
    static int I(int level) => Mathf.Clamp(level, 1, 5) - 1;
    float Radius(int level) => RadiusByLv[I(level)] * Engrave.RangeMul;

    static readonly Color Earth = new Color(0.62f, 0.47f, 0.32f, 1f);
    static readonly Color Dust = new Color(0.6f, 0.5f, 0.42f, 0.8f);
    static readonly Color CrackLight = new Color(0.95f, 0.8f, 1f, 1f);

    object moodKey;
    PlayerSlimeVisual.Mood mood;
    MagicCircleFx circle;
    SkillRangeMark enemyMark;
    Coroutine chargeRoutine, waveRoutine;
    readonly List<SpriteRenderer> pebbles = new List<SpriteRenderer>();
    readonly List<Vector3> pebbleHome = new List<Vector3>();
    float pebbleLift;   // 0（地面）→ 1（浮いている）

    // ━━━ ため ━━━
    protected override SkillCastFx.Charge BeginChargeFx(float duration)
    {
        SkillCastFx.Charge c = base.BeginChargeFx(duration);
        if (IsEnemyCast)
        {
            enemyMark = SkillFx.WarnRing(CasterPosition, Radius(currentLevel), SkillFx.A(color, 0.9f), duration, CasterTransform);
            chargeRoutine = StartCoroutine(EnemyStaffTaps(duration));
        }
        else chargeRoutine = StartCoroutine(PlayerGather(duration));
        return c;
    }

    // ① ため：土色と紫の魔法陣が外から縮んで足元へ。結晶の回転が遅くなり、少し沈む。小石が震えて浮く
    IEnumerator PlayerGather(float duration)
    {
        moodKey = new object();
        mood = new PlayerSlimeVisual.Mood { flame = Earth, flameBlend = 0f, spinMul = 1f };
        PlayerSlimeVisual crystal = PlayerSlimeVisual.Current;
        if (crystal != null) crystal.SetMood(moodKey, mood);
        circle = MagicCircleFx.Spawn(CasterPosition, 3.0f, SkillFx.A(Color.Lerp(Earth, color, 0.5f), 0.9f), MagicCircleTextures.Style.Rune,
            duration + 0.6f, CasterTransform, unfold: duration, shrinkFrom: 2.2f);
        MakePebbles(10);
        Sound.Play(Sound.EnemyWindup, 0.7f, null, 0.05f, 0f);
        float t = 0f, rumble = 0f;
        while (t < duration)
        {
            t += Time.deltaTime;
            float k = Mathf.Clamp01(t / duration);
            mood.spinMul = Mathf.Lerp(1f, 0.25f, k);
            mood.flameBlend = k * 0.5f;
            if (crystal != null) { crystal.Lift = -0.08f * k; crystal.Shake(0.6f * k, 0.1f); }
            pebbleLift = k;
            rumble -= Time.deltaTime;
            if (rumble <= 0f)
            {
                // 「ゴゴゴ」がだんだん大きく・細かく
                rumble = Mathf.Lerp(0.22f, 0.09f, k);
                CameraShake.Shake(0.015f + 0.035f * k, 0.1f);
                SkillParticles.Burst(CasterPosition + (Vector3)(Random.insideUnitCircle * 1.2f), Dust, 2, 0.8f, 0.4f, 0.08f, 2f);
            }
            yield return null;
        }
        chargeRoutine = null;
    }

    // 小石（結晶の周りに散らばって、震えながら浮く）
    void MakePebbles(int n)
    {
        ClearPebbles();
        for (int k = 0; k < n; k++)
        {
            float a = (360f * k / n + Random.Range(-14f, 14f)) * Mathf.Deg2Rad;
            float r = Random.Range(0.6f, 1.5f);
            Vector3 home = new Vector3(Mathf.Cos(a) * r, Mathf.Sin(a) * r * 0.55f - 0.1f, 0f);
            SpriteRenderer sr = SkillFx.Make("RumblePebble_Auto", SkillFx.Square, CasterPosition + home, Random.Range(0.07f, 0.13f),
                Color.Lerp(Earth, new Color(0.35f, 0.3f, 0.3f, 1f), Random.value), "Effect", 3);
            sr.transform.rotation = Quaternion.Euler(0f, 0f, Random.Range(0f, 90f));
            pebbles.Add(sr); pebbleHome.Add(home);
        }
    }
    void ClearPebbles()
    {
        foreach (SpriteRenderer sr in pebbles) if (sr != null) Destroy(sr.gameObject);
        pebbles.Clear(); pebbleHome.Clear(); pebbleLift = 0f;
    }
    protected override void Update()
    {
        base.Update();
        for (int k = 0; k < pebbles.Count; k++)
        {
            if (pebbles[k] == null) continue;
            float bob = 0.04f * Mathf.Sin(Time.time * 7f + k * 1.7f);
            float jitter = 0.015f * Mathf.Sin(Time.time * 43f + k * 3.1f);
            pebbles[k].transform.position = CasterPosition + pebbleHome[k]
                + new Vector3(jitter, pebbleLift * (0.22f + 0.1f * (k % 3)) + bob * pebbleLift, 0f);
        }
    }

    void Cleanup()
    {
        if (circle != null) { circle.Close(); circle = null; }
        if (enemyMark != null) { enemyMark.Close(); enemyMark = null; }
        ClearPebbles();
        PlayerSlimeVisual crystal = PlayerSlimeVisual.Current;
        if (moodKey != null && crystal != null) { crystal.ClearMood(moodKey); crystal.Lift = 0f; }
        moodKey = null; mood = null;
    }

    protected override void OnChargeCancelled()
    {
        if (chargeRoutine != null) { StopCoroutine(chargeRoutine); chargeRoutine = null; }
        Cleanup();
    }
    protected override void OnDestroy()
    {
        base.OnDestroy();
        Cleanup();
    }

    protected override void OnActivate()
    {
        if (chargeRoutine != null) { StopCoroutine(chargeRoutine); chargeRoutine = null; }
        SkillLevelData lv = LevelData;
        float damage = lv != null ? CalculateDamage(lv) : 5f;
        int n = Waves[I(currentLevel)];
        float r = Radius(currentLevel);
        if (waveRoutine != null) StopCoroutine(waveRoutine);
        if (IsEnemyCast) { waveRoutine = StartCoroutine(EnemyWaves(n, r, damage)); return; }
        // CT は最後の波が広がり切ってから数える
        HoldCooldown(0.3f + n * spreadSeconds + (n - 1) * waveGap + 0.1f);
        waveRoutine = StartCoroutine(PlayerWaves(n, r, damage));
    }

    // ━━━ プレイヤー ━━━
    IEnumerator PlayerWaves(int n, float r, float damage)
    {
        PlayerSlimeVisual crystal = PlayerSlimeVisual.Current;
        for (int w = 0; w < n && CasterAlive; w++)
        {
            bool big = currentLevel >= 3 && w == 2;
            // ② 打ち下ろし：結晶がふわっと持ち上がり、一気に落ちて地面を打つ（最初は 0.3 秒。次からは波の合間に小さく。大きな波は高く）
            float up = w == 0 ? 0.22f : 0.26f, down = 0.08f;
            float height = big ? 0.55f : w == 0 ? 0.4f : 0.22f;
            float from = crystal != null ? crystal.Lift : 0f;
            float t = 0f;
            while (t < up && CasterAlive)
            {
                t += Time.deltaTime;
                float k = Mathf.Clamp01(t / up);
                if (crystal != null) crystal.Lift = Mathf.Lerp(from, height, 1f - (1f - k) * (1f - k));
                yield return null;
            }
            t = 0f;
            while (t < down && CasterAlive)
            {
                t += Time.deltaTime;
                float k = Mathf.Clamp01(t / down);
                if (crystal != null) crystal.Lift = Mathf.Lerp(height, -0.06f, k * k);
                yield return null;
            }
            if (!CasterAlive) break;
            Vector3 at = CasterPosition;
            Slam(at, r, w == 0, big);
            if (mood != null) { mood.flameBlend = 1f; mood.spinMul = 0.6f; }
            if (w == 0 && circle != null) { circle.Close(); circle = null; }
            // ③ 波：割れ目と土の盛り上がりの輪がゆっくり外へ。通った敵に 1 回ずつ
            StartCoroutine(Wave(at, r, damage, big));
            // 次の打ち下ろしが、前の波が広がり切って waveGap たった時に重なるように待つ
            float wait = spreadSeconds + waveGap - (w + 1 < n ? 0.26f + down : 0f);
            t = 0f;
            while (t < wait && CasterAlive)
            {
                t += Time.deltaTime;
                if (crystal != null) crystal.Lift = Mathf.MoveTowards(crystal.Lift, 0f, Time.deltaTime * 0.6f);
                yield return null;
            }
        }
        // ⑤ 終わり：浮いていた小石がぱらぱら落ち、結晶と魂の火が元に戻る
        float end = 0f;
        while (end < 0.45f)
        {
            end += Time.deltaTime;
            float k = Mathf.Clamp01(end / 0.45f);
            pebbleLift = 1f - k * k;
            if (mood != null) { mood.flameBlend = 1f - k; mood.spinMul = Mathf.Lerp(0.6f, 1f, k); }
            if (crystal != null) crystal.Lift = Mathf.MoveTowards(crystal.Lift, 0f, Time.deltaTime);
            yield return null;
        }
        foreach (SpriteRenderer sr in pebbles)
            if (sr != null) SkillParticles.Burst(sr.transform.position, Dust, 1, 0.5f, 0.3f, 0.07f, 2f);
        Cleanup();
        waveRoutine = null;
    }

    // 地面を打った：「ドン」・大きく揺れる・魔法陣が割れて光るひびが四方へ
    void Slam(Vector3 at, float r, bool first, bool big)
    {
        float power = big ? 1.5f : first ? 1f : 0.7f;
        Sound.Play(Sound.BulletFall, 0.9f * Mathf.Min(1f, power), null, 0.03f, 0f);
        Sound.Play(Sound.EnemyHit, 0.6f * Mathf.Min(1f, power), null, 0.03f, 0f);
        if (big) Sound.Play(Sound.BossDeath, 0.35f, null, 0.05f, 0f);
        CameraShake.Shake(0.14f * power, 0.3f * power);
        if (PlayerSlimeVisual.Current != null && !IsEnemyCast) { PlayerSlimeVisual.Current.FlashCrystal(0.5f * power); PlayerSlimeVisual.Current.Swell(0.5f * power); }
        if (first && !IsEnemyCast) SkillBreakFx.Shatter(at, Color.Lerp(Earth, color, 0.5f), 2.4f);
        SkillFx.Burst(at, 0.4f, 1.8f * power, SkillFx.A(CrackLight, 0.8f), 0.2f, SkillFx.Glow, "Effect", 6);
        SkillParticles.Burst(at, Dust, Mathf.RoundToInt(18 * power), 3.2f * power, 0.5f, 0.13f, 4f);
        SkillParticles.Burst(at, Earth, Mathf.RoundToInt(10 * power), 2f * power, 0.6f, 0.09f, 5f);
        // 光るひび：四方へ伸びる折れ線
        int cracks = big ? 9 : 6;
        float baseAngle = Random.Range(0f, 360f);
        for (int k = 0; k < cracks; k++)
        {
            float a = (baseAngle + 360f * k / cracks + Random.Range(-12f, 12f)) * Mathf.Deg2Rad;
            Vector3 p = at;
            float seg = r * (big ? 0.34f : 0.26f);
            for (int s = 0; s < 3; s++)
            {
                float aa = a + Random.Range(-0.35f, 0.35f);
                Vector3 q = p + new Vector3(Mathf.Cos(aa), Mathf.Sin(aa) * 0.6f, 0f) * seg;
                SkillFx.Beam(p, q, SkillFx.A(s == 0 ? CrackLight : color, 0.85f - 0.2f * s), 0.45f + 0.1f * s, 0.07f - 0.015f * s);
                p = q;
            }
        }
    }

    // 波：輪が spreadSeconds で半径まで広がる。前線が通った相手に 1 回ずつ当たる
    IEnumerator Wave(Vector3 at, float r, float damage, bool big)
    {
        Color ringColor = SkillFx.A(Color.Lerp(Earth, color, 0.35f), big ? 0.95f : 0.8f);
        SpriteRenderer ring = SkillFx.Make("RumbleWave_Auto", SkillFx.Ring, at, 0.3f, ringColor, "Shadow", 5);
        SpriteRenderer ring2 = SkillFx.Make("RumbleWaveLight_Auto", SkillFx.Ring, at, 0.3f, SkillFx.A(CrackLight, 0.5f), "Shadow", 6);
        ring.transform.localScale = Vector3.one; ring2.transform.localScale = Vector3.one;
        HashSet<Component> hit = new HashSet<Component>();
        float t = 0f, dustTimer = 0f, angle = Random.Range(0f, 360f);
        while (t < spreadSeconds)
        {
            t += Time.deltaTime;
            float k = Mathf.Clamp01(t / spreadSeconds);
            float front = r * k;
            if (ring != null) { SkillFx.SetDiameter(ring, front * 2f); ring.color = SkillFx.A(ringColor, ringColor.a * (1f - 0.5f * k)); }
            if (ring2 != null) { SkillFx.SetDiameter(ring2, front * 2f * 0.9f); ring2.color = SkillFx.A(CrackLight, 0.5f * (1f - k)); }
            // 土の盛り上がり：前線に沿って土が跳ねる
            dustTimer -= Time.deltaTime;
            if (dustTimer <= 0f)
            {
                dustTimer = 0.04f;
                int n = big ? 5 : 3;
                for (int j = 0; j < n; j++)
                {
                    angle += 137.5f;
                    float a = angle * Mathf.Deg2Rad;
                    SkillParticles.Burst(at + new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f) * front, Dust, 1, 1.2f, 0.35f, big ? 0.14f : 0.1f, 4f);
                }
            }
            if (CasterAlive)
                foreach (Component c in SkillEffects.OpponentsIn(caster, at, front))
                {
                    if (c == null || !hit.Add(c)) continue;
                    if (IsEnemyCast) HitPlayer(c, damage);
                    else HitEnemy(c, damage, big);
                }
            yield return null;
        }
        if (ring != null) Destroy(ring.gameObject);
        if (ring2 != null) Destroy(ring2.gameObject);
    }

    // ④ 当たる：足元から土が跳ねる。重い敵は膝をつき、鎧に光るひび（防御が高いほど大きい）
    void HitEnemy(Component c, float damage, bool big)
    {
        Vector3 p = SkillEffects.PosOf(c);
        float defense = c is EnemyController e ? Mathf.Max(0f, e.defensePower) : 0f;
        SkillEffects.DamageByDefense(caster, c, damage, perDefense);
        SkillParticles.Burst(p + Vector3.down * 0.15f, Dust, 8, 2.4f, 0.4f, 0.11f, 5f);
        SkillFx.Burst(p, 0.2f, 0.9f, SkillFx.A(Earth, 0.7f), 0.25f, SkillFx.Ring, "Shadow", 6);
        if (defense < heavyDefense) return;   // 軽い敵はよろめくだけ
        bool elite = SkillEffects.IsElite(c) || SkillEffects.IsBoss(c);
        float sec = big ? bigKnockdown : knockdown;
        if (SkillEffects.IsBoss(c)) sec = big ? bigKnockdown : eliteKnockdown * 2f;   // ボスは Stun の中で半分になる
        else if (elite) sec = big ? bigKnockdown * 0.5f : eliteKnockdown;
        SkillEffects.Stun(caster, c, sec);
        // 鎧に光るひび
        float size = Mathf.Lerp(0.35f, 0.9f, Mathf.InverseLerp(heavyDefense, 20f, defense));
        Vector3 mid = p + Vector3.up * 0.3f;
        for (int k = 0; k < 4; k++)
        {
            float a = (k * 90f + Random.Range(-30f, 30f)) * Mathf.Deg2Rad;
            Vector3 q = mid + new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f) * size * Random.Range(0.5f, 1f);
            SkillFx.Beam(mid, q, SkillFx.A(CrackLight, 0.95f), 0.5f, 0.06f);
        }
        SkillFx.Burst(mid, 0.2f, size * 1.6f, SkillFx.A(CrackLight, 0.7f), 0.3f, SkillFx.Glow, "Effect", 8);
        Sound.Play(Sound.EnemyHitCrit, 0.5f, null, 0.08f);
    }

    // ━━━ 敵（鉱山の呪い師）━━━
    // 予告：杖で地面を 2 回突く
    IEnumerator EnemyStaffTaps(float duration)
    {
        float[] at = { duration * 0.4f, duration * 0.8f };
        float t = 0f; int k = 0;
        while (k < at.Length && IsWindingUp && CasterAlive)
        {
            t += Time.deltaTime;
            if (t >= at[k])
            {
                k++;
                Vector3 p = CasterPosition + Vector3.down * 0.15f;
                SkillFx.Burst(p, 0.2f, 1.0f + 0.5f * k, SkillFx.A(color, 0.8f), 0.3f, SkillFx.Ring, "Shadow", 6);
                SkillParticles.Burst(p, Dust, 8, 1.8f, 0.4f, 0.1f, 4f);
                Sound.Play(Sound.EnemyHit, 0.4f, null, 0.05f, 0f);
                CameraShake.Shake(0.03f, 0.1f);
            }
            yield return null;
        }
        chargeRoutine = null;
    }

    IEnumerator EnemyWaves(int n, float r, float damage)
    {
        if (enemyMark != null) { enemyMark.Close(); enemyMark = null; }
        for (int w = 0; w < n && CasterAlive; w++)
        {
            Vector3 at = CasterPosition;
            Slam(at, r, w == 0, false);
            StartCoroutine(Wave(at, r, damage, false));
            yield return new WaitForSeconds(spreadSeconds + waveGap);
        }
        waveRoutine = null;
    }

    // 波がプレイヤーを通った：小さなダメージ、武器の溜めが消える（消えた武器から光が散る）
    readonly List<WeaponBase> cleared = new List<WeaponBase>();
    void HitPlayer(Component c, float damage)
    {
        SkillEffects.Damage(caster, c, damage);
        Vector3 p = SkillEffects.PosOf(c);
        SkillParticles.Burst(p + Vector3.down * 0.15f, Dust, 8, 2.4f, 0.4f, 0.11f, 5f);
        if (!(c is PlayerController)) return;
        cleared.Clear();
        if (!WeaponBase.ClearPlayerCharge(cleared)) return;
        foreach (WeaponBase w in cleared)
        {
            if (w == null) continue;
            SkillParticles.Burst(w.transform.position, color, 8, 2.2f, 0.4f, 0.09f, 3f);
            SkillFx.Burst(w.transform.position, 0.7f, 0.15f, SkillFx.A(color, 0.8f), 0.25f, SkillFx.Ring, "Effect", 8);
        }
        Sound.Play(Sound.Block, 0.5f, null, 0.1f);
    }

    // ━━━ 説明 ━━━
    public override void Describe(List<(string label, string value)> o, SkillLevelData lv, int level)
    {
        int i = I(level);
        o.Add(("波", $"{Waves[i]}回（1回ずつ当たる）"));
        o.Add(("範囲", $"自分の周り 半径{RadiusByLv[i]:0.#}"));
        o.Add(("揺れ", $"防御を無視・防御1につき +{Pct(perDefense)}（{SkillEffects.DefenseBonusMax:0.#}倍まで）"));
        o.Add(("転倒", $"防御{heavyDefense:0}以上の敵が {Sec(knockdown)} すくむ"));
        if (level >= 3) o.Add(("大きな波", $"3つ目は 転倒 {Sec(bigKnockdown)}"));
    }
}
