using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// ★ 聖職者：祈りの灯（2026-10-22。2026-11-14 作り直し：docs/CHAPTER1_SKILL_REDESIGN.md §4-6。2026-11-18：発動 → 自動）型A「強いが重い」
//   プレイヤー（自動）：HP が 40% 以下になると自分で灯る（MP が足りなければ出ない。CT の後もまだ 40% 以下ならもう一度）。
//     回復だけ（Lv3・Lv5 で受けるダメージの軽減が付く）。置く・範囲・付いてくるは無い。
//   Lv：毎秒 最大HPの 3.5/4/4/4.5/4.5%、6/6/7/7/8 秒、軽減 なし/なし/-15%/-15%/-25%、MP 30/27/27/24/24・CT 30/30/30/28/25（効き目が終わってから）。コスト 12
//   2 つ付けた時：1 つ目が灯っている間に灯った 2 つ目は、回復も軽減も半分（SkillEffects.StackMul）
//   演出：出る瞬間、魂の火が小さく揺らぐ（ため 0.4 秒。結晶の回転がゆっくり）→ 金色の光の柱が立つ → 足元に金色の祈りの魔法陣（武器の輪の内側）、縁の 4 か所に灯が 0.15 秒おきに灯る → 魂の火が金色を帯びる
//         → 祈っている間：4 つの灯がゆっくり回り、0.5 秒ごとに灯から金の粒が結晶へ昇る。Lv3 からは結晶を薄い金のベールが包み、攻撃を受けると波打つ
//         → 残り 1 秒：灯が 1 つずつ小さくなって消える → 魂の火が水色に戻る。2 つ目が重なると灯が 4 つ増えて 8 つ（2 つ目は小さく）
//   敵（聖職者・魔法陣あり）：両手を掲げて祈る（1.0 秒）。聖職者から置く相手の仲間へ金の光の筋。効き目は今のまま（仲間の足元に輪 6 秒、毎秒最大HPの5%回復、受けるダメージ ×0.55。聖職者自身は受けない）。輪の範囲がはっきり見える
// ★ 2026-12-14 演出の作り直し（灯がペンになって祈りの魔法陣を描く）：
//   自分（自動・ため 0.4 → 0.75、×1.3 で約 1 秒）：魂の火が揺らいでいる間に、小さな灯が足元をぐるりと回って金色の祈りの魔法陣を描いていく。
//     灯が通った 4 か所に順に灯がともる → 描き終わると柱が立ち、魂の火が金色を帯びる（魔法陣がいきなり開くのはやめた）。祈っている間は今まで通り
//   ★ 2026-12-14 その 2（開発者「いつ終わるかが分かる魔法陣に」「プレイヤーの魔法陣も敵と同じように描く」「回復のタイミングは今のまま」）：
//     魔法陣は約 2.2 秒かけてゆっくり描く（ためは 0.75 のまま。回復は先に始まり、描くのは発動の後も続く）。灯は描き終わってから回り出す。
//     残り時間：外の輪が描いた向きを逆にたどって消えていき、灯は 4 分の 1 ずつ、ともった順に消える（最後の灯が消えると終わり）。聖職者の輪も外の輪が減っていく
//   敵（聖職者）：ため 1.0 → 1.4 秒（×1.7 で約 2.4 秒）。置く相手の足元に、祈りの魔法陣がための間に描かれていく（範囲の円と光の筋は今まで通り）→ そのまま輪になる
public class PrayerLightSkill : AutoSkillBase
{
    public override SkillChannel Channels => SkillChannel.Cast | SkillChannel.Heal | SkillChannel.Buff | SkillChannel.Duration | SkillChannel.Auto;
    protected override bool StunCancelsWindup => true;

    protected override SkillCastFx.Motif CastMotif => SkillCastFx.Motif.Holy;
    protected override float PlayerChargeTime => 0.75f;   // ★ 2026-12-14 0.4 → 0.75（約 1 秒。魔法陣を描く）
    public override bool PlayerUsesRange => false;
    public override bool PlayerUsesDuration => false;
    protected override EnemyPartsVisual.SkillPose EnemyPose => EnemyPartsVisual.SkillPose.Pray;
    protected override float DefaultEnemyWindup => 1.4f;   // ★ 2026-12-14 1.0 → 1.4
    protected override MagicCircleTextures.Style? CastCircle => null;   // ★ 2026-12-14 魔法陣は自分で描く
    protected override Color SkillColor => color;

    [Header("=== 祈りの灯 ===")]
    [Tooltip("プレイヤー：HP がこの割合以下になると自分で灯る")]
    public float autoHpRatio = 0.4f;
    [Tooltip("回復する間隔（秒）")]
    public float tickInterval = 0.5f;
    [Tooltip("灯が回る半径（武器の輪の内側）")]
    public float lampRadius = 0.95f;
    [Header("=== 敵（聖職者）が使う時 ===")]
    [Tooltip("輪の半径・残る時間")]
    public float radius = 2f;
    public float duration = 6f;
    [Tooltip("仲間を探す距離")]
    public float allySearchRadius = 6f;
    [Tooltip("毎秒、輪の中の仲間の最大HPのこの割合を回復する")]
    public float enemyHealRatioPerSecond = 0.05f;
    [Tooltip("輪の中の仲間が受けるダメージの倍率")]
    public float enemyDamageTaken = 0.55f;
    [Tooltip("灯の色")]
    public Color color = new Color(1f, 0.88f, 0.45f, 0.8f);

    static readonly float[] Dur = { 6f, 6f, 7f, 7f, 8f };
    static readonly float[] Reduce = { 0f, 0f, 0.15f, 0.15f, 0.25f };
    static int I(int level) => Mathf.Clamp(level, 1, 5) - 1;

    public override float PreviewRadius => IsEnemyCast ? radius : 0f;

    // ★ 2026-11-18 自動：HP が 40% 以下・効き目が切れている・MP が足りる（敵は EnemySkillController が決める）
    EnemyController Tender => caster is EnemySkillCaster t && t.Enemy != null && t.Enemy.IsTender ? t.Enemy : null;   // ★ 2026-12-26 1 章の雑魚の聖職者
    protected override bool CheckCondition()
    {
        if (IsEnemyCast) return Tender == null || Tender.FolkMayPray();
        return caster != null && caster.HPRatio <= AutoHp(autoHpRatio) && EffectLeft <= 0f && PlayerHasMP;
    }

    // ─── ため：プレイヤーは結晶の回転がゆっくり。敵は置く相手へ光の筋と、相手の足元に範囲の円 ───
    object slowKey;
    Transform enemyTarget;
    SkillRangeMark enemyMark;
    Coroutine beamRoutine;
    protected override SkillCastFx.Charge BeginChargeFx(float duration)
    {
        SkillCastFx.Charge c = base.BeginChargeFx(duration);
        if (IsEnemyCast)
        {
            enemyTarget = PickPlace();
            if (Tender != null) Tender.FolkPray(duration);
            if (enemyTarget != null && BodyOnly)
            {
                // ★ 2026-12-26 コードで描く聖職者：体の糸がほどけて、相手のまわりに編まれる（光の線・予告の輪は出さない）
                if (enemyRing != null) enemyRing.Close();
                enemyRing = PrayerRingFx.Spawn(enemyTarget.position, enemyTarget, enemyTarget != CasterTransform ? CasterTransform : null, radius, duration * 0.95f);
            }
            else if (enemyTarget != null)
            {
                enemyMark = SkillFx.WarnRing(enemyTarget.position, radius, SkillFx.A(color, 0.9f), duration, enemyTarget);
                // ★ 2026-12-14 置く相手の足元に、祈りの魔法陣がための間に描かれていく（そのまま輪になる）
                if (enemyCircle != null) enemyCircle.Close();
                enemyCircle = MagicCircleFx.Spawn(enemyTarget.position, radius * 2f, color, MagicCircleTextures.Style.Holy, duration + this.duration + 0.5f, Tender != null ? enemyTarget : null, buildTime: duration * 0.9f);
                beamRoutine = StartCoroutine(EnemyBeams(duration));
            }
            return c;
        }
        slowKey = new object();
        if (PlayerSlimeVisual.Current != null)
        {
            PlayerSlimeVisual.Current.SetMood(slowKey, new PlayerSlimeVisual.Mood { spinMul = 0.35f, flameHeightMul = 0.45f });
            StartCoroutine(Flicker(slowKey, duration));
        }
        // ★ 2026-12-14 1 つ目だけ：灯がペンになって足元に祈りの魔法陣を描き、通った 4 か所に灯がともる
        ClearPre();
        if (caster is PlayerSkillCaster psc && psc.Player != null && SkillEffects.StackCount(psc.Player, skillData) == 0)
            penRun = StartCoroutine(DrawCircle(duration));
        return c;
    }

    // ─── ★ 2026-12-14 ため：灯のペン ───
    MagicCircleFx enemyCircle, preCircle;
    PrayerRingFx enemyRing;
    protected override bool BodyOnly => IsEnemyCast && DrawnCaster != null;
    readonly List<SpriteRenderer> preLamps = new List<SpriteRenderer>();
    readonly List<SpriteRenderer> preHalos = new List<SpriteRenderer>();
    SpriteRenderer pen;
    Coroutine penRun;
    void ClearPre()
    {
        if (penRun != null) StopCoroutine(penRun);
        penRun = null;
        if (pen != null) Destroy(pen.gameObject);
        foreach (SpriteRenderer l in preLamps) if (l != null) Destroy(l.gameObject);
        foreach (SpriteRenderer h in preHalos) if (h != null) Destroy(h.gameObject);
        preLamps.Clear(); preHalos.Clear();
        if (preCircle != null) { preCircle.Close(); preCircle = null; }
    }
    Vector3 LampPos(Vector3 pos, float deg, float r) => pos + new Vector3(Mathf.Cos(deg * Mathf.Deg2Rad) * r, Mathf.Sin(deg * Mathf.Deg2Rad) * r * 0.42f - 0.15f, 0f);
    const float PlayerBuild = 2.2f;   // ★ 2026-12-14 敵と同じくらいゆっくり描く
    readonly float[] litTime = new float[4];
    readonly int[] litOrder = new int[4];
    int litCount;
    bool praying;
    IEnumerator DrawCircle(float charge)
    {
        float build = PlayerBuild;
        praying = false; litCount = 0;
        for (int i = 0; i < 4; i++) litTime[i] = -1f;
        float life = charge + Dur[I(currentLevel)] + 1f;
        preCircle = MagicCircleFx.Spawn(CasterPosition, lampRadius * 2.4f, SkillFx.A(color, 0.85f), MagicCircleTextures.Style.Holy, life, CasterTransform, buildTime: build);
        Color lampCol = Color.Lerp(color, Color.white, 0.5f);
        for (int i = 0; i < 4; i++)
        {
            SpriteRenderer lamp = SkillFx.Make("PrayerLamp", SkillFx.DiskRing, CasterPosition, 0.01f, SkillFx.A(lampCol, 0f), "Effect", 8);
            SpriteRenderer halo = SkillFx.Make("PrayerHalo", SkillFx.Glow, CasterPosition, 0.01f, SkillFx.A(color, 0f), "Effect", 7);
            preLamps.Add(lamp); preHalos.Add(halo);
        }
        pen = SkillFx.Make("PrayerPen", SkillFx.Glow, CasterPosition, 0.22f, lampCol, "Effect", 9);
        bool[] lit = new bool[4];
        for (float t = 0f; t < build; t += Time.deltaTime)
        {
            float k = t / build;
            float a = 90f + 360f * k;   // 上から左回りに一周
            Vector3 pos = CasterPosition;
            Vector3 p = LampPos(pos, a, lampRadius);
            if (pen != null)
            {
                pen.transform.position = p;
                SkillFx.SetDiameter(pen, 0.22f + 0.05f * Mathf.Sin(t * 30f));
                if (Random.value < 0.6f) SkillParticles.Burst(p, color, 1, 0.3f, 0.35f, 0.05f, -0.2f);   // 通った跡に金の粉
            }
            for (int i = 0; i < 4; i++)
            {
                float need = Mathf.Repeat(i * 90f - 90f, 360f) / 360f;   // 灯 i の場所を通る時
                if (!lit[i] && k >= need)
                {
                    lit[i] = true; litTime[i] = Time.time; litOrder[litCount++] = i;
                    SkillFx.Burst(LampPos(pos, i * 90f, lampRadius), 0.1f, 0.6f, SkillFx.A(Color.white, 0.9f), 0.2f, SkillFx.Glow, "Effect", 9);
                    SkillParticles.Burst(LampPos(pos, i * 90f, lampRadius), color, 5, 1f, 0.35f, 0.06f, -0.3f);
                }
                if (praying || i >= preLamps.Count || preLamps[i] == null) continue;   // 祈りが始まったら灯は祈りの側が動かす
                Vector3 lp = LampPos(pos, i * 90f, lampRadius);
                preLamps[i].transform.position = lp; preHalos[i].transform.position = lp;
                float on = lit[i] ? 1f : 0f;
                SkillFx.SetDiameter(preLamps[i], Mathf.Max(0.01f, 0.45f * on));
                SkillFx.SetDiameter(preHalos[i], Mathf.Max(0.01f, 1.0f * on));
                preLamps[i].color = SkillFx.A(lampCol, on);
                preHalos[i].color = SkillFx.A(color, 0.55f * on);
            }
            yield return null;
        }
        if (pen != null) { Destroy(pen.gameObject); pen = null; }
        penRun = null;
    }
    // 出る瞬間：魂の火が小さく揺らぐ（消えかけの火）
    IEnumerator Flicker(object key, float duration)
    {
        for (float t = 0f; t < duration && slowKey == key; t += Time.deltaTime)
        {
            PlayerSlimeVisual crystal = PlayerSlimeVisual.Current;
            if (crystal == null) yield break;
            PlayerSlimeVisual.Mood m = crystal.GetMood(key);
            if (m == null) yield break;
            m.flameHeightMul = 0.4f + 0.18f * Mathf.Sin(t * 55f) * (1f - t / duration);
            if (Random.value < 0.25f) SkillParticles.Burst(CasterPosition + Vector3.up * 0.45f, color, 1, 0.5f, 0.3f, 0.05f, -0.4f);
            yield return null;
        }
    }
    // 金色の光の柱が立つ（出た瞬間）
    void Pillar()
    {
        Vector3 pos = CasterPosition;
        SkillFx.Beam(pos + Vector3.down * 0.2f, pos + Vector3.up * 4f, SkillFx.A(Color.Lerp(color, Color.white, 0.4f), 0.9f), 0.5f, 0.9f);
        SkillFx.Beam(pos + Vector3.down * 0.2f, pos + Vector3.up * 4f, SkillFx.A(color, 0.45f), 0.7f, 1.6f);
        SkillFx.Burst(pos, 0.5f, 2.4f, SkillFx.A(color, 0.7f), 0.4f);
        SkillParticles.Burst(pos + Vector3.up * 0.3f, color, 16, 2.2f, 0.7f, 0.08f, -0.6f);
        if (PlayerSlimeVisual.Current != null) PlayerSlimeVisual.Current.Swell(0.35f);
    }
    IEnumerator EnemyBeams(float duration)
    {
        for (float t = 0f; t < duration && enemyTarget != null; t += 0.2f)
        {
            if (enemyTarget != CasterTransform) SkillFx.Beam(CasterPosition + Vector3.up * 0.5f, enemyTarget.position + Vector3.up * 0.2f, SkillFx.A(color, 0.7f), 0.3f, 0.15f);
            yield return new WaitForSeconds(0.2f);
        }
    }
    protected override void OnChargeCancelled()
    {
        ClearPre();
        if (enemyCircle != null) { enemyCircle.Close(); enemyCircle = null; }
        if (enemyRing != null) { enemyRing.Close(); enemyRing = null; }
        if (slowKey != null && PlayerSlimeVisual.Current != null) PlayerSlimeVisual.Current.ClearMood(slowKey);
        slowKey = null;
        if (enemyMark != null) enemyMark.Close();
        if (beamRoutine != null) StopCoroutine(beamRoutine);
    }

    protected override void OnActivate()
    {
        if (slowKey != null && PlayerSlimeVisual.Current != null) { PlayerSlimeVisual.Current.ClearMood(slowKey); slowKey = null; }
        SkillLevelData lv = LevelData;   // ★ 2026-12-14 灯のペンは発動の後も描き続ける
        if (IsEnemyCast) { EnemyCast(lv); return; }
        PlayerController self = caster is PlayerSkillCaster pc ? pc.Player : null;
        if (self == null) return;
        int i = I(currentLevel);
        float d = Dur[i];
        float healPerSecond = lv != null ? CalculateHeal(lv) : self.MaxHP * 0.035f;
        float reduce = Reduce[i];
        // 2 つ付けている時：1 つ目が灯っている間の 2 つ目は半分
        int stack = SkillEffects.StackCount(self, skillData);
        float mul = SkillEffects.StackMul(self, skillData, d);
        HoldCooldown(d);
        if (stack == 0) Pillar();
        StartCoroutine(Pray(self, d, healPerSecond * mul, reduce * mul, stack));
    }

    IEnumerator Pray(PlayerController self, float d, float healPerSecond, float reduce, int stack)
    {
        object key = new object();
        PlayerSlimeVisual crystal = PlayerSlimeVisual.Current;
        Color gold = new Color(1f, 0.85f, 0.4f);
        if (crystal != null) crystal.SetMood(key, new PlayerSlimeVisual.Mood { flame = gold, flameBlend = 0.5f, spinMul = 0.7f });
        if (reduce > 0f) SkillStatus.Of(self).Keep(key, d, damageTaken: 1f - reduce, color: color);

        // 足元に金色の祈りの魔法陣（1 つ目だけ。2 つ目は灯だけ増える）
        // ★ 2026-12-14 ためで描いた魔法陣と灯をそのまま使う（無い時だけ、ここで描く）
        bool preLit = stack == 0 && preLamps.Count == 4;
        MagicCircleFx circle = stack != 0 ? null : preCircle != null ? preCircle : MagicCircleFx.Spawn(CasterPosition, lampRadius * 2.4f, SkillFx.A(color, 0.85f), MagicCircleTextures.Style.Holy, d + 0.5f, CasterTransform, buildTime: 0.3f);
        preCircle = null;
        // 縁の 4 か所に灯（0.15 秒おき）。2 つ目は小さく、少し内側
        float lampSize = stack == 0 ? 0.45f : 0.2f;   // ★ 2026-12-14 0.3 → 0.45（残り時間の目印なので、魔法陣に埋もれないように）
        float r = lampRadius * (stack == 0 ? 1f : 0.8f);
        List<SpriteRenderer> lamps = new List<SpriteRenderer>();
        List<SpriteRenderer> halos = new List<SpriteRenderer>();
        if (preLit) { praying = true; lamps.AddRange(preLamps); halos.AddRange(preHalos); }
        else for (int i = 0; i < 4; i++)
        {
            SpriteRenderer lamp = SkillFx.Make("PrayerLamp", SkillFx.DiskRing, CasterPosition, lampSize, Color.Lerp(color, Color.white, 0.5f), "Effect", 8);
            SpriteRenderer halo = SkillFx.Make("PrayerHalo", SkillFx.Glow, CasterPosition, lampSize * 2.2f, SkillFx.A(color, 0.35f), "Effect", 7);
            lamps.Add(lamp); halos.Add(halo);
            lamp.color = SkillFx.A(lamp.color, 0f); halo.color = SkillFx.A(halo.color, 0f);
        }
        // Lv3 から：結晶を薄い金のベールが包む（攻撃を受けると波打つ）
        SpriteRenderer veil = null;
        float ripple = 0f;
        System.Action onHit = () => { ripple = 1f; };
        if (reduce > 0f)
        {
            veil = SkillFx.Make("PrayerVeil", SkillFx.Glow, CasterPosition + Vector3.up * 0.3f, 1.5f, SkillFx.A(color, 0.22f), "Effect", 2);
            self.OnDamaged += onHit;
        }
        float t = 0f, tick = 0f, mote = 0f, angle0 = stack * 45f, spinT = 0f;
        while (t < d && CasterAlive)
        {
            t += Time.deltaTime;
            tick += Time.deltaTime;
            if (tick >= tickInterval)
            {
                tick -= tickInterval;
                SkillEffects.Heal(caster, self, healPerSecond * tickInterval);
            }
            Vector3 pos = CasterPosition;
            float left = d - t;
            // ★ 2026-12-14 残り時間：外の輪が減っていく。灯は描き終わってから回り出す
            if (circle != null && stack == 0) circle.SetRemain(1f - t / d);
            if (!preLit || penRun == null) spinT += Time.deltaTime;
            for (int i = 0; i < 4; i++)
            {
                float appear, fade;
                if (preLit)
                {
                    appear = litTime[i] >= 0f ? Mathf.Clamp01((Time.time - litTime[i]) / 0.15f) : 0f;
                    int m = System.Array.IndexOf(litOrder, i, 0, litCount);   // ともった順に、4 分の 1 ずつ消える
                    float outAt = d * ((m < 0 ? 3 : m) + 1) / 4f;
                    fade = Mathf.Clamp01((outAt - t) / 0.3f);
                    if (fade <= 0f && halos[i] != null && halos[i].color.a > 0.01f) SkillParticles.Burst(lamps[i].transform.position, color, 6, 1f, 0.5f, 0.06f, -0.4f);   // 消えた灯から煙のような粒
                }
                else
                {
                    appear = Mathf.Clamp01((t - i * 0.15f) / 0.2f);
                    fade = left < 1f ? Mathf.Clamp01((left - i * 0.25f) / 0.25f) : 1f;   // 2 つ目：残り 1 秒で 1 つずつ消える
                }
                float a = (spinT * 40f + i * 90f + angle0) * Mathf.Deg2Rad;
                Vector3 p = pos + new Vector3(Mathf.Cos(a) * r, Mathf.Sin(a) * r * 0.42f - 0.15f, 0f);
                float s = lampSize * appear * fade * (0.9f + 0.1f * Mathf.Sin(t * 12f + i));
                if (lamps[i] != null) { lamps[i].transform.position = p; SkillFx.SetDiameter(lamps[i], Mathf.Max(0.01f, s)); lamps[i].color = SkillFx.A(Color.Lerp(color, Color.white, 0.5f), appear * fade); }
                if (halos[i] != null) { halos[i].transform.position = p; SkillFx.SetDiameter(halos[i], Mathf.Max(0.01f, s * 2.2f)); halos[i].color = SkillFx.A(color, (stack == 0 ? 0.55f : 0.35f) * appear * fade); }
                if (appear > 0f && appear < 1f && Random.value < 0.3f) SkillParticles.Burst(p, color, 2, 0.8f, 0.3f, 0.06f);
            }
            // 0.5 秒ごとに灯から金の粒が結晶へ昇る
            mote += Time.deltaTime;
            if (mote >= 0.5f && left > 1f)
            {
                mote = 0f;
                for (int i = 0; i < 4; i++)
                    if (lamps[i] != null) StartCoroutine(Mote(lamps[i].transform.position, i * 0.05f));
            }
            if (veil != null)
            {
                ripple = Mathf.MoveTowards(ripple, 0f, Time.deltaTime * 2.5f);
                veil.transform.position = pos + Vector3.up * 0.3f;
                float w = 1f + 0.25f * Mathf.Sin(ripple * Mathf.PI * 3f) * ripple;
                SkillFx.SetDiameter(veil, 1.5f * w * (left < 0.5f ? left / 0.5f : 1f));
                veil.color = SkillFx.A(color, (0.22f + 0.25f * ripple) * (left < 0.5f ? left / 0.5f : 1f));
                if (ripple > 0.9f) SkillFx.Burst(pos + Vector3.up * 0.3f, 1.4f, 2.2f, SkillFx.A(color, 0.5f), 0.3f, null, "Effect", 3);
            }
            if (crystal != null && left < 0.8f) crystal.GetMood(key).flameBlend = 0.5f * Mathf.Clamp01(left / 0.8f);
            yield return null;
        }
        if (reduce > 0f) { self.OnDamaged -= onHit; SkillStatus st = SkillStatus.Find(self); if (st != null) st.Drop(key); }
        foreach (SpriteRenderer l in lamps) if (l != null) Destroy(l.gameObject);
        foreach (SpriteRenderer h in halos) if (h != null) Destroy(h.gameObject);
        if (veil != null) Destroy(veil.gameObject);
        if (circle != null) circle.Close();
        if (crystal != null) crystal.ClearMood(key);
        if (preLit) { praying = false; preLamps.Clear(); preHalos.Clear(); if (penRun != null) StopCoroutine(penRun); penRun = null; if (pen != null) { Destroy(pen.gameObject); pen = null; } }
    }

    IEnumerator Mote(Vector3 from, float delay)
    {
        yield return new WaitForSeconds(delay);
        SpriteRenderer m = SkillFx.Make("PrayerMote", SkillFx.Glow, from, 0.1f, Color.Lerp(color, Color.white, 0.4f), "Effect", 9);
        for (float t = 0f; t < 0.4f && m != null; t += Time.deltaTime)
        {
            float k = t / 0.4f;
            Vector3 to = CasterPosition + Vector3.up * 0.35f;
            m.transform.position = Vector3.Lerp(from, to, k * k) + Vector3.up * Mathf.Sin(k * Mathf.PI) * 0.15f;
            m.color = SkillFx.A(Color.Lerp(color, Color.white, 0.4f), 1f - k * 0.5f);
            yield return null;
        }
        if (m != null) Destroy(m.gameObject);
        if (PlayerSlimeVisual.Current != null) PlayerSlimeVisual.Current.Swell(0.2f);
    }

    // ─── 敵（聖職者）：いちばん傷ついている仲間の足元に輪（効き目は今のまま）───
    void EnemyCast(SkillLevelData lv)
    {
        if (enemyMark != null) { enemyMark.Close(); enemyMark = null; }
        if (beamRoutine != null) StopCoroutine(beamRoutine);
        Transform at = enemyTarget != null ? enemyTarget : PickPlace();
        Vector3 pos = at != null ? at.position : CasterPosition;
        float healPerSecond = lv != null ? CalculateHeal(lv) : 4f;
        EnemyController target = at != null ? at.GetComponent<EnemyController>() : null;
        if (target != null) healPerSecond = Mathf.Max(healPerSecond, target.maxHP * (Tender != null ? 0.04f : enemyHealRatioPerSecond));
        if (BodyOnly && (enemyRing == null || enemyRing.Closing)) enemyRing = PrayerRingFx.Spawn(pos, at, null, radius, 0.3f);
        if (at != null && at != CasterTransform && !BodyOnly) SkillFx.Beam(CasterPosition + Vector3.up * 0.4f, pos, color, 0.35f);
        GameObject obj = new GameObject("PrayerLight_Auto");
        obj.transform.position = pos;
        PrayerLightZone zone = obj.AddComponent<PrayerLightZone>();
        zone.Setup(caster, radius, duration, tickInterval, healPerSecond, damageTaken: Tender != null ? 0.75f : enemyDamageTaken, follow: Tender != null ? at : null, color: color, drawn: enemyCircle, ring: enemyRing);
        enemyRing = null;
        if (Tender != null) { zone.keeper = Tender; Tender.FolkPrayed(); }   // 輪は治す仲間について行き、聖職者が倒れると消える
        enemyCircle = null;   // ためで描いた魔法陣がそのまま輪になる（時間で消える）
    }

    // 置く場所：近くでいちばん傷ついている仲間（自分以外を優先）
    Transform PickPlace()
    {
        if (!IsEnemyCast || !(caster is EnemySkillCaster ec) || ec.Enemy == null) return CasterTransform;
        if (Tender != null && Tender.FolkWard != null) return Tender.FolkWard.transform;
        EnemyController best = null;
        float bestScore = float.MaxValue;
        foreach (Collider2D hit in Physics2D.OverlapCircleAll(ec.Enemy.transform.position, allySearchRadius))
        {
            EnemyController e = hit != null ? hit.GetComponent<EnemyController>() : null;
            if (e == null || e == ec.Enemy) continue;
            float score = e.HPRatio - 0.05f * Physics2D.OverlapCircleAll(e.transform.position, radius).Length;
            if (score < bestScore) { bestScore = score; best = e; }
        }
        return best != null ? best.transform : ec.Enemy.transform;
    }

    public override void Describe(List<(string label, string value)> o, SkillLevelData lv, int level)
    {
        int i = I(level);
        o.Add(("出る時", "HPが" + Pct(autoHpRatio) + "以下"));
        o.Add(("毎秒の回復", "最大HPの" + Pct(lv != null ? lv.hpReferenceRate : 0.035f)));
        o.Add(("時間", Sec(Dur[i])));
        o.Add(("受けるダメージ", Reduce[i] > 0f ? "-" + Pct(Reduce[i]) : "変わらない"));
        o.Add(("2つ付けた時", "2つ目は半分"));
    }

    public override bool Preview(SkillLevelData lv, int level, float maxHP, out Outcome o)
    {
        o = Neutral;
        int i = I(level);
        o.taken = 1f - Reduce[i];
        o.duration = Dur[i];
        float perSecond = lv != null ? lv.baseHeal + maxHP * lv.hpReferenceRate : 0f;
        o.heal = perSecond * Dur[i];
        return true;
    }
}
