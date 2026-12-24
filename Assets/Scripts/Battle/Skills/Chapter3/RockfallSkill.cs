using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
// ★ 3章：落盤（発破頭・土竜。2026-10-30。2026-11-16 作り直し：docs/CHAPTER3_SKILL_REDESIGN.md §3）自動・型B「かたまった群れに岩を落とす」
//   発動：武器の輪（1.5）の外で、半径 1.0 の中に敵が 3 体以上かたまった時。一番多くかたまった所に落とす。かたまりが無ければ使わない
//   Lv：ダメージ＝狼の HP の 5/6/6/7/7 割、半径 1.0/1.0/1.0/1.2/1.2、すくみ 1.2 秒（中ボス・ボスは半分）、MP 14〜8、CT 10〜7
//       Lv3 割れ石：破片が 3 つ外へ転がる（1.2）。半分のダメージと 0.4 秒のひるみ。（以前の Lv5「岩 2 つ」はやめた）
//   演出（プレイヤー）：結晶が縮んで光り、茶色い光の玉が上へ → 狙った所の真上に岩の文字の魔法陣が逆さに開いてひび・小石と砂・濃くなる影
//                     → 岩が魔法陣を割って落ちる（ドン・土煙・揺れ）→ 岩が崩れ、魔法陣のかけらが光の粒に。Lv3 は破片がごろごろ転がる
//   敵：発破頭（魔法陣あり）＝発破筒に火を付けて放る構え・プレイヤーの足元に印と濃くなる影 → 当たるとダメージと武器が遅くなる（0.8 秒）
//       土竜（魔法陣なし）＝地面に潜り、土の盛り上がりがプレイヤーの近くへ進む → 地面が揺れて上から岩。潜る前にすくませれば取りやめ
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
public class RockfallSkill : AutoSkillBase
{
    public override SkillChannel Channels => SkillChannel.Cast | SkillChannel.Damage | SkillChannel.Status | SkillChannel.Auto;
    protected override bool StunCancelsWindup => true;

    protected override SkillCastFx.Motif CastMotif => SkillCastFx.Motif.Quiet;
    protected override float PlayerChargeTime => 0.25f;
    protected override EnemyPartsVisual.SkillPose EnemyPose => CasterIsBeast ? EnemyPartsVisual.SkillPose.Dig : EnemyPartsVisual.SkillPose.Fuse;   // ★ 2026-12-23 土竜は掘る・発破頭は火を付ける
    protected override float DefaultEnemyWindup => 1.0f;
    protected override MagicCircleTextures.Style? CastCircle => MagicCircleTextures.Style.Rune;
    protected override Color SkillColor => color;

    [Header("=== 落盤 ===")]
    [Tooltip("武器の輪：これより遠い敵のかたまりを狙う")]
    public float weaponRing = 1.5f;
    [Tooltip("かたまりを数える半径と、要る数")]
    public float clusterRadius = 1.0f;
    public int clusterCount = 3;
    public float stun = 1.2f;
    [Tooltip("Lv3 割れ石：破片が転がる距離・ひるみの秒")]
    public float fragmentRoll = 1.2f;
    public float fragmentStun = 0.4f;
    [Tooltip("敵：届く距離・当たったプレイヤーの武器が遅くなる秒")]
    public float range = 6f;
    public float enemySlow = 0.8f;
    public Sprite rockSprite;
    public Color color = new Color(0.85f, 0.6f, 0.4f, 0.9f);

    static readonly float[] RadiusByLv = { 1.0f, 1.0f, 1.0f, 1.2f, 1.2f };
    static readonly Color Earth = new Color(0.7f, 0.58f, 0.45f, 0.9f);
    static int I(int level) => Mathf.Clamp(level, 1, 5) - 1;
    float Radius(int level) => RadiusByLv[I(level)] * Engrave.RangeMul;
    public override float PreviewRadius => Radius(currentLevel);

    EnemyController Self => caster is EnemySkillCaster ec ? ec.Enemy : null;
    bool CasterIsBeast => Beasts.IsBeast(Self);

    // ─── かたまり探し（0.15 秒ごと）───
    Vector3 aim; bool hasAim; float nextScan;
    readonly List<Vector3> scan = new List<Vector3>();

    bool FindCluster(out Vector3 at)
    {
        at = Vector3.zero;
        scan.Clear();
        Vector3 from = CasterPosition;
        foreach (Component c in SkillEffects.OpponentsIn(caster, from, 30f))
        {
            if (c is EnemyController e && e.IsDeadNow) continue;
            Vector3 p = SkillEffects.PosOf(c);
            if (!SkillEffects.OnScreen(p, 0.02f)) continue;
            if (Vector2.Distance(from, p) <= weaponRing) continue;
            scan.Add(p);
        }
        int best = 0;
        for (int i = 0; i < scan.Count; i++)
        {
            int n = 0; Vector3 sum = Vector3.zero;
            for (int j = 0; j < scan.Count; j++)
                if (Vector2.Distance(scan[i], scan[j]) <= clusterRadius) { n++; sum += scan[j]; }
            if (n > best) { best = n; at = sum / n; }
        }
        at.z = 0f;
        return best >= clusterCount;
    }

    protected override bool CheckCondition()
    {
        if (IsEnemyCast) return AIWantsToCast();
        if (Time.time >= nextScan)
        {
            nextScan = Time.time + 0.15f;
            hasAim = FindCluster(out aim);
        }
        return hasAim;
    }
    protected override bool AIWantsToCast() => NearestOpponent(range) != null;

    public override void CollectHighlights(List<Component> into)
    {
        if (!FindCluster(out Vector3 at)) return;
        foreach (Component c in SkillEffects.OpponentsIn(caster, at, Radius(currentLevel)))
            if (!into.Contains(c)) into.Add(c);
    }

    // ─── ため ───
    object moodKey;
    SpriteRenderer warnShadow, warnMark;
    Coroutine windupRoutine;

    protected override SkillCastFx.Charge BeginChargeFx(float duration)
    {
        SkillCastFx.Charge c = base.BeginChargeFx(duration);
        if (!IsEnemyCast) StartCoroutine(LaunchOrb(duration));
        else windupRoutine = StartCoroutine(CasterIsBeast ? MoleDig(duration) : BlasterLight(duration));
        return c;
    }

    protected override void OnChargeCancelled()
    {
        if (windupRoutine != null) { StopCoroutine(windupRoutine); windupRoutine = null; }
        ClearWarn();
        ShowBody(1f);
        ClearMood();
    }

    void ClearWarn()
    {
        if (warnShadow != null) Destroy(warnShadow.gameObject);
        if (warnMark != null) Destroy(warnMark.gameObject);
        warnShadow = null; warnMark = null;
    }
    void ClearMood()
    {
        PlayerSlimeVisual v = PlayerSlimeVisual.Current;
        if (moodKey != null && v != null) v.ClearMood(moodKey);
        moodKey = null;
    }
    protected override void OnDestroy()
    {
        ClearWarn();
        ClearMood();
        base.OnDestroy();
    }

    // プレイヤー：結晶がぐっと縮んで光り、茶色い光の玉が画面の上へまっすぐ打ち上がる。魂の火は土色に
    IEnumerator LaunchOrb(float d)
    {
        PlayerSlimeVisual v = PlayerSlimeVisual.Current;
        if (v != null)
        {
            moodKey = new object();
            v.SetMood(moodKey, new PlayerSlimeVisual.Mood { flame = Earth, flameBlend = 0.85f });
            v.Shake(0.03f, d * 0.5f);
            v.FlashCrystal(0.7f);
        }
        Sound.PlayFirst("skill_charge", Sound.EnemyHit, 0.5f);
        Vector3 from = CasterPosition + Vector3.up * 0.4f;
        SpriteRenderer orb = SkillFx.Make("RockfallOrb", SkillFx.Glow, from, 0.32f, Color.Lerp(color, Color.white, 0.3f), "Effect", 30);
        SpriteRenderer halo = SkillFx.Make("RockfallOrbHalo", SkillFx.Glow, from, 0.7f, SkillFx.A(color, 0.45f), "Effect", 29);
        SkillFx.Burst(from, 0.9f, 0.2f, SkillFx.A(color, 0.7f), d * 0.5f);
        for (float t = 0f; t < d && orb != null; t += Time.deltaTime)
        {
            float k = t / d;
            Vector3 p = from + Vector3.up * (7f * k * k);
            orb.transform.position = p; halo.transform.position = p;
            SkillFx.SetDiameter(orb, 0.32f * (1f - 0.3f * k));
            if (Random.value < 0.7f) SkillParticles.Burst(p, Earth, 1, 0.4f, 0.35f, 0.07f, 2f);
            yield return null;
        }
        if (orb != null) Destroy(orb.gameObject);
        if (halo != null) Destroy(halo.gameObject);
    }

    // 発破頭：発破筒の火花と、プレイヤーの足元の印と濃くなる影
    IEnumerator BlasterLight(float d)
    {
        Transform target = NearestOpponent(float.MaxValue);
        EnemyController self = Self;
        if (target == null || self == null) yield break;
        float r = Radius(currentLevel);
        Vector3 at = target.position; at.z = 0f;
        BeginWarn(at, r);
        for (float t = 0f; t < d && self != null && !self.IsDeadNow; t += Time.deltaTime)
        {
            float k = t / d;
            UpdateWarn(k, r, t);
            // 導火線の火花（頭の上でぱちぱち）
            if (Random.value < 0.6f)
                SkillParticles.Burst(self.transform.position + new Vector3(Random.Range(-0.1f, 0.1f), 0.75f, 0f), new Color(1f, 0.75f, 0.3f, 1f), 1, 1.4f, 0.25f, 0.06f, 3f);
            yield return null;
        }
        windupRoutine = null;
    }

    // 土竜：その場で土を掻いて潜っていく（体が薄くなる）。魔法陣なし
    IEnumerator MoleDig(float d)
    {
        EnemyController self = Self;
        if (self == null) yield break;
        for (float t = 0f; t < d && self != null && !self.IsDeadNow; t += Time.deltaTime)
        {
            float k = t / d;
            ShowBody(1f - 0.75f * k);
            if (Random.value < 0.8f)
                SkillParticles.Burst(self.transform.position + new Vector3(Random.Range(-0.3f, 0.3f), -0.1f, 0f), Earth, 1, 1.8f, 0.4f, 0.09f, 5f);
            yield return null;
        }
        windupRoutine = null;
    }

    // 敵の体の濃さ（土竜が潜る・出てくる）
    void ShowBody(float alpha)
    {
        EnemyController self = Self;
        if (self == null || !CasterIsBeast) return;
        foreach (SpriteRenderer sr in self.GetComponentsInChildren<SpriteRenderer>())
        {
            Color c = sr.color; c.a = alpha; sr.color = c;
        }
    }

    void BeginWarn(Vector3 at, float r)
    {
        ClearWarn();
        warnShadow = SkillFx.Make("RockShadow", SkillFx.Glow, at + Vector3.down * 0.1f, r * 0.8f, new Color(0f, 0f, 0f, 0f), "Shadow", 4);
        warnMark = SkillFx.Make("RockMark", SkillFx.Ring, at, r * 2f, SkillFx.A(new Color(1f, 0.35f, 0.2f), 0.7f), "Shadow", 5);
    }
    void UpdateWarn(float k, float r, float t)
    {
        if (warnShadow != null)
        {
            float native = warnShadow.sprite.bounds.size.x;
            float s = r * 2f * (0.4f + 0.6f * k) / Mathf.Max(0.01f, native);
            warnShadow.transform.localScale = new Vector3(s, s * 0.5f, 1f);
            warnShadow.color = new Color(0f, 0f, 0f, 0.15f + 0.45f * k);
        }
        if (warnMark != null) warnMark.color = SkillFx.A(new Color(1f, 0.35f, 0.2f), 0.45f + 0.3f * Mathf.Sin(t * (10f + 20f * k)));
    }

    // ─── 発動 ───
    protected override void OnActivate()
    {
        SkillLevelData lv = LevelData;
        float damage = lv != null ? CalculateDamage(lv) : 24f;
        float r = Radius(currentLevel);
        if (IsEnemyCast)
        {
            Transform t = NearestOpponent(float.MaxValue);
            if (t == null) { ClearWarn(); ShowBody(1f); return; }
            Vector3 p = t.position; p.z = 0f;
            StartCoroutine(CasterIsBeast ? MoleRock(p, r, damage) : BlasterRock(p, r, damage));
            return;
        }
        // 狙い直す（ための間に動いた分）。かたまりが崩れていたら、ための始めに見つけた所へ
        if (FindCluster(out Vector3 now)) aim = now;
        StartCoroutine(PlayerRock(aim, r, damage));
    }

    // プレイヤー：真上に逆さの魔法陣 → ひび・小石と砂・影 → 岩が魔法陣を割って落ちる
    IEnumerator PlayerRock(Vector3 at, float r, float damage)
    {
        const float open = 0.25f;
        Vector3 sky = SkyOver(at);
        MagicCircleFx circle = MagicCircleFx.Spawn(sky, r * 2.3f, SkillFx.A(Color.Lerp(color, Color.white, 0.2f), 0.95f), MagicCircleTextures.Style.Rune,
            open + 0.4f, null, "Effect", 40, unfold: 0.15f);
        if (circle != null) circle.transform.rotation = Quaternion.Euler(0f, 0f, 180f);
        BeginWarn(at, r);
        if (warnMark != null) warnMark.color = SkillFx.A(color, 0.6f);
        Sound.PlayFirst("rock_crack", Sound.EnemyHit, 0.5f);
        int cracks = 0;
        for (float t = 0f; t < open; t += Time.deltaTime)
        {
            float k = t / open;
            UpdateWarn(k, r, t);
            if (warnMark != null) warnMark.color = SkillFx.A(color, 0.4f + 0.4f * k);
            // ひび（白い短い線が増える）
            if (k > 0.3f && cracks < 4 && k > 0.3f + cracks * 0.17f)
            {
                cracks++;
                float a = Random.Range(0f, Mathf.PI * 2f);
                Vector3 d = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f);
                SkillFx.Beam(sky + d * (r * 0.15f), sky + d * (r * 0.95f), SkillFx.A(Color.white, 0.9f), open - t + 0.1f, 0.05f);
            }
            // 小石と砂が落ちる
            if (Random.value < 0.7f)
                SkillParticles.Burst(sky + new Vector3(Random.Range(-r, r) * 0.7f, 0f, 0f), Earth, 1, 0.3f, 0.55f, Random.Range(0.04f, 0.09f), 9f);
            yield return null;
        }
        // 岩が魔法陣を割って落ちる
        if (circle != null) circle.Close();
        SkillBreakFx.Shatter(sky, color, r * 2.3f);
        yield return Drop(sky, at, r, 0.14f);
        ClearWarn();
        ClearMood();
        Impact(at, r, 0.14f);
        List<Component> hit = SkillEffects.OpponentsIn(caster, at, r);
        foreach (Component c in hit)
        {
            SkillEffects.Damage(caster, c, damage);
            // 中ボスは半分（ボスは Stun の中で半分になる）
            SkillEffects.Stun(caster, c, SkillEffects.IsElite(c) && !SkillEffects.IsBoss(c) ? stun * 0.5f : stun);
        }
        // 魔法陣のかけらが光の粒になって降る
        SkillParticles.Burst(sky, Color.Lerp(color, Color.white, 0.4f), 14, 1.6f, 0.8f, 0.08f, 3f);
        if (currentLevel >= 3)
        {
            float a0 = Random.Range(0f, 360f);
            for (int i = 0; i < 3; i++) StartCoroutine(Fragment(at, r, (a0 + i * 120f) * Mathf.Deg2Rad, damage * 0.5f));
        }
    }

    // 画面の上のほう（狙った所の真上）
    static Vector3 SkyOver(Vector3 at)
    {
        float y = at.y + 3.6f;
        Camera cam = Camera.main;
        if (cam != null)
        {
            float top = cam.ViewportToWorldPoint(new Vector3(0.5f, 0.9f, Mathf.Abs(cam.transform.position.z))).y;
            y = Mathf.Max(at.y + 1.6f, Mathf.Min(y, top));
        }
        return new Vector3(at.x, y, 0f);
    }

    // 岩が落ちる
    IEnumerator Drop(Vector3 from, Vector3 to, float r, float seconds)
    {
        SpriteRenderer rock = SkillFx.Make("Rock", rockSprite != null ? rockSprite : SkillFx.Glow, from, r * 2f,
            rockSprite != null ? Color.white : Earth, "Effect", 50);
        SkillFx.SetLongestSide(rock, r * 2f);
        for (float t = 0f; t < seconds && rock != null; t += Time.deltaTime)
        {
            float k = Mathf.Clamp01(t / seconds);
            rock.transform.position = Vector3.Lerp(from, to, k * k);
            rock.transform.Rotate(0f, 0f, 240f * Time.deltaTime);
            SkillFx.Afterimage(rock, 0.3f, 0.12f, Earth);
            yield return null;
        }
        if (rock != null) { rock.transform.position = to; StartCoroutine(Crumble(rock)); }
    }

    // 当たり：ドン・土煙・揺れ・衝撃の輪
    void Impact(Vector3 at, float r, float shake)
    {
        CameraShake.Shake(shake, 0.22f);
        Sound.PlayFirst("rockfall", Sound.EnemyHit, 0.9f);
        SkillParticles.Burst(at, Earth, 26, 3.6f, 0.6f, 0.14f, 5f);
        SkillParticles.Burst(at + Vector3.down * 0.1f, new Color(0.85f, 0.78f, 0.68f, 0.7f), 14, 1.6f, 0.9f, 0.22f, -0.4f);
        SkillFx.Burst(at, r * 0.5f, r * 2.6f, SkillFx.A(color, 0.7f), 0.35f, SkillFx.Ring, "Shadow", 6);
        SkillFx.Burst(at, r * 0.4f, r * 1.8f, SkillFx.A(Color.white, 0.55f), 0.18f);
    }

    // 岩が割れて崩れる
    IEnumerator Crumble(SpriteRenderer rock)
    {
        Vector3 scale = rock.transform.localScale;
        Color c0 = rock.color;
        for (float t = 0f; t < 0.35f && rock != null; t += Time.deltaTime)
        {
            float k = t / 0.35f;
            rock.transform.localScale = new Vector3(scale.x * (1f + 0.25f * k), scale.y * (1f - 0.5f * k), 1f);
            rock.color = SkillFx.A(c0, 1f - k);
            if (Random.value < 0.5f) SkillParticles.Burst(rock.transform.position + (Vector3)Random.insideUnitCircle * 0.4f, Earth, 1, 1.2f, 0.4f, 0.1f, 5f);
            yield return null;
        }
        if (rock != null) Destroy(rock.gameObject);
    }

    // Lv3 割れ石：破片が外へごろごろ転がる。触れた敵に半分のダメージとひるみ（1 つの破片につき 1 回）
    IEnumerator Fragment(Vector3 center, float r, float angle, float damage)
    {
        Vector3 dir = new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0f);
        Vector3 from = center + dir * r, to = from + dir * fragmentRoll;
        const float size = 0.45f, seconds = 0.5f;
        SpriteRenderer f = SkillFx.Make("RockFragment", rockSprite != null ? rockSprite : SkillFx.Glow, from, size,
            rockSprite != null ? Color.white : Earth, "Effect", 20);
        SkillFx.SetLongestSide(f, size);
        Vector3 scale = f.transform.localScale;
        HashSet<Component> done = new HashSet<Component>();
        for (float t = 0f; t < seconds && f != null; t += Time.deltaTime)
        {
            float k = t / seconds;
            float e = 1f - (1f - k) * (1f - k);   // だんだん遅くなる
            Vector3 p = Vector3.Lerp(from, to, e);
            // ごろごろ：小さく跳ねながら回る
            f.transform.position = p + Vector3.up * (Mathf.Abs(Mathf.Sin(k * Mathf.PI * 3f)) * 0.12f * (1f - k));
            f.transform.Rotate(0f, 0f, -720f * (1f - k) * Time.deltaTime * Mathf.Sign(dir.x == 0f ? 1f : dir.x));
            if (Random.value < 0.5f) SkillParticles.Burst(p + Vector3.down * 0.1f, Earth, 1, 0.6f, 0.3f, 0.07f, 2f);
            foreach (Component c in SkillEffects.OpponentsIn(caster, p, size * 0.5f + 0.2f))
            {
                if (!done.Add(c)) continue;
                SkillEffects.Damage(caster, c, damage);
                SkillEffects.Stun(caster, c, fragmentStun);
                SkillParticles.Burst(SkillEffects.PosOf(c), Earth, 5, 1.8f, 0.3f, 0.08f, 3f);
            }
            yield return null;
        }
        if (f == null) yield break;
        // 止まって砕ける
        SkillParticles.Burst(f.transform.position, Earth, 8, 1.8f, 0.4f, 0.09f, 4f);
        for (float t = 0f; t < 0.2f && f != null; t += Time.deltaTime)
        {
            f.transform.localScale = scale * (1f - 0.5f * t / 0.2f);
            f.color = SkillFx.A(f.color, 1f - t / 0.2f);
            yield return null;
        }
        if (f != null) Destroy(f.gameObject);
    }

    // ─── 敵 ───
    // 発破頭：発破筒を上へ放る → 天井が崩れて、プレイヤーの足元へ岩
    IEnumerator BlasterRock(Vector3 at, float r, float damage)
    {
        EnemyController self = Self;
        Vector3 hand = (self != null ? self.transform.position : CasterPosition) + Vector3.up * 0.7f;
        SpriteRenderer tube = SkillFx.Make("BlastTube", SkillFx.Square, hand, 0.16f, new Color(0.75f, 0.25f, 0.2f, 1f), "Effect", 30);
        for (float t = 0f; t < 0.3f && tube != null; t += Time.deltaTime)
        {
            float k = t / 0.3f;
            tube.transform.position = hand + Vector3.up * (6f * k);
            tube.transform.Rotate(0f, 0f, 900f * Time.deltaTime);
            SkillParticles.Burst(tube.transform.position, new Color(1f, 0.75f, 0.3f, 1f), 1, 0.8f, 0.2f, 0.06f, 2f);
            UpdateWarn(1f, r, Time.time);
            yield return null;
        }
        if (tube != null) Destroy(tube.gameObject);
        Sound.PlayFirst("explosion", Sound.EnemyHit, 0.6f);
        CameraShake.Shake(0.05f, 0.12f);
        yield return EnemyDrop(at, r, damage);
    }

    // 土竜：土の盛り上がりがプレイヤーの近くへ進む → 地面が揺れる → 上から岩 → 元の所に出てくる
    IEnumerator MoleRock(Vector3 at, float r, float damage)
    {
        EnemyController self = Self;
        Vector3 home = self != null ? self.transform.position : CasterPosition;
        Vector3 toward = at - home; toward.z = 0f;
        Vector3 end = at - toward.normalized * Mathf.Min(toward.magnitude, r * 0.9f);
        const float travel = 0.7f;
        if (self != null) self.PauseMovement(travel + 0.9f);
        ShowBody(0.25f);
        BeginWarn(at, r);
        SpriteRenderer mound = SkillFx.Make("MoleMound", SkillFx.Glow, home, 0.6f, new Color(0.45f, 0.34f, 0.24f, 0.95f), "Shadow", 6);
        float native = mound.sprite.bounds.size.x;
        mound.transform.localScale = new Vector3(0.7f / native, 0.32f / native, 1f);
        for (float t = 0f; t < travel && mound != null; t += Time.deltaTime)
        {
            float k = t / travel;
            Vector3 p = Vector3.Lerp(home, end, k);
            mound.transform.position = p + Vector3.up * (Mathf.Sin(t * 30f) * 0.03f);
            UpdateWarn(k, r, t);
            if (Random.value < 0.8f) SkillParticles.Burst(p, Earth, 1, 1.2f, 0.35f, 0.08f, 5f);
            yield return null;
        }
        // 地面が揺れる
        CameraShake.Shake(0.05f, 0.3f);
        Sound.PlayFirst("rumble", Sound.EnemyHit, 0.6f);
        for (float t = 0f; t < 0.3f; t += Time.deltaTime)
        {
            UpdateWarn(1f, r, Time.time);
            if (Random.value < 0.6f) SkillParticles.Burst(at + (Vector3)Random.insideUnitCircle * r, Earth, 1, 0.8f, 0.3f, 0.07f, 4f);
            yield return null;
        }
        if (mound != null) Destroy(mound.gameObject);
        yield return EnemyDrop(at, r, damage);
        // 出てくる
        for (float t = 0f; t < 0.3f; t += Time.deltaTime) { ShowBody(0.25f + 0.75f * t / 0.3f); yield return null; }
        ShowBody(1f);
        if (self != null) SkillParticles.Burst(self.transform.position, Earth, 10, 2f, 0.4f, 0.1f, 5f);
    }

    // 敵の岩：上から落ちて、プレイヤーにダメージと武器の遅さ
    IEnumerator EnemyDrop(Vector3 at, float r, float damage)
    {
        yield return Drop(at + Vector3.up * 6f, at, r, 0.18f);
        ClearWarn();
        Impact(at, r, 0.12f);
        foreach (Component c in SkillEffects.OpponentsIn(caster, at, r))
        {
            SkillEffects.Damage(caster, c, damage);
            SkillEffects.Stun(caster, c, enemySlow);   // プレイヤーのすくみ＝武器の攻撃が遅くなる
        }
    }

    public override void Describe(List<(string label, string value)> o, SkillLevelData lv, int level)
    {
        o.Add(("発動", $"武器の届かない所に 敵が{clusterCount}体以上かたまった時"));
        o.Add(("範囲", $"半径{RadiusByLv[I(level)]:0.#}"));
        o.Add(("すくみ", $"{Sec(stun)}（中ボス・ボスは半分）"));
        if (level >= 3) o.Add(("割れ石", $"破片が3つ転がる。半分のダメージと {Sec(fragmentStun)} のひるみ"));
    }
}
