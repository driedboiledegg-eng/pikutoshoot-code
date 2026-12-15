using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// ★ 熊：荒熊の怒り（2026-10-22。2026-11-14 作り直し：docs/CHAPTER1_SKILL_REDESIGN.md §4-4）型C「強くて軽いがリスクあり」
//   見返り：攻撃力の倍率。怒っている間に攻撃を受けるたび、攻撃力がさらに上がる（上限あり）。怒っている間はすくみ・遅さが効かない
//   リスク：最大 HP の 20% を払う（全レベル同じ）。MP 0、コスト 8。CT は怒りが終わってから数える
//   Lv：攻撃 ×1.2/1.25/1.25/1.3/1.3、殴られるたび +3%（Lv5 +4%）、上限 +15/15/20/20/30%、時間 8/8/9/9/10 秒、CT 22〜20
//   プレイヤーの演出：HP のバーが赤く光って減る → 結晶から赤い光のしずくが昇って頭の上で集まり、結晶の後ろに大きな半透明の熊の霊（目が赤い）→ 吠える：赤い衝撃の輪・爪痕 3 本・揺れ
//                     → 熊の霊が結晶に飛び込む → 怒っている間は魂の火が赤く燃え、面の境目の線も赤く、武器に赤い火の粉の尾。殴られるたびに火がぼっと大きくなり、爪痕の印が 1 本ずつ増える → 終わると湯気のようにほどける
//   ★ 2026-12-14 演出の作り直し（開発者「熊の霊を爪あとの魔法陣から組み上がらせる」「発動系は押したのに発動しなかったにならないように」）
//     自分：ため 0.7→0.25 秒（HP のバーが赤く光り、足元の獣の魔法陣が一気に描かれる）。押してすぐ怒る（効き目は放った瞬間から）。
//       演出は効いてから：爪が 3 本、魔法陣を引き裂く（止め・揺れ）→ 裂け目から熊の霊の部品が飛び出して、背中に組み上がる → 目が光って吠える（衝撃の輪 2 重）→ 結晶に飛び込む
//     敵（熊）：ため 0.9→1.5 秒（×1.7 で約 2.6 秒）。湯気が立ち、地面を 2 回かきむしる（爪あとが地面に残る）→ 吠える時に大きな爪 3 本と衝撃の輪
//   敵（熊）：魔法陣なし。HP が半分を切ると後ろ足で立って胸を叩き吠える（0.9 秒）。8 秒、攻撃 ×1.3・はじかれない。体が赤く熱を帯びて湯気
public class BearRageSkill : SkillBase
{
    public override SkillChannel Channels => SkillChannel.Cast | SkillChannel.Buff | SkillChannel.Duration;
    protected override bool StunCancelsWindup => true;
    protected override bool EnemyUsesCircle => false;

    public override void CollectHighlights(List<Component> into) { AddPlayerWeapons(into); }

    protected override SkillCastFx.Motif CastMotif => IsEnemyCast ? SkillCastFx.Motif.Rage : SkillCastFx.Motif.Quiet;   // ★ 2026-12-14 自分は魔法陣と爪で見せる
    protected override float PlayerChargeTime => 0.25f;   // ★ 2026-12-14 0.7 → 0.25（押してすぐ怒る）
    public override bool PlayerUsesDuration => false;

    protected override EnemyPartsVisual.SkillPose EnemyPose => EnemyPartsVisual.SkillPose.Rage;
    protected override float DefaultEnemyWindup => 1.5f;   // ★ 2026-12-14 0.9 → 1.5（開発者「敵のためはもっと長く」）
    protected override MagicCircleTextures.Style? CastCircle => null;   // ★ 2026-12-14 自分の足元の魔法陣は自分で出す（引き裂くため）
    protected override Color SkillColor => color;

    [Header("=== 荒熊の怒り ===")]
    [Tooltip("敵（熊）：続く時間と攻撃の倍率")]
    public float enemyDuration = 8f;
    public float enemyPower = 1.3f;
    public Color color = new Color(1f, 0.15f, 0.1f, 0.85f);
    // 以前の値（Prefab に残っていても使わない）
    [HideInInspector] public float duration = 8f;
    [HideInInspector] public float powerMultiplier = 1.3f;
    [HideInInspector] public float hpCostLv3 = 0.12f;

    const float EnemyExtraHpCost = 0.08f;   // ★ 2026-12-08 敵の熊だけ足す（hpCostRatio 0.12 ＋ これ ＝ 前の 0.2）
    static readonly float[] Power = { 1.2f, 1.25f, 1.25f, 1.3f, 1.3f };
    static readonly float[] PerHit = { 0.03f, 0.03f, 0.03f, 0.03f, 0.04f };
    static readonly float[] Cap = { 0.15f, 0.15f, 0.2f, 0.2f, 0.3f };
    static readonly float[] Dur = { 8f, 8f, 9f, 9f, 10f };
    static int I(int level) => Mathf.Clamp(level, 1, 5) - 1;

    // 怒っている間
    float rageUntil, stacked;
    object rageKey;
    PlayerController hooked;
    readonly List<SpriteRenderer> clawMarks = new List<SpriteRenderer>();
    Coroutine rageRoutine;

    // ─── ため（プレイヤー）：HP のバーが赤く光り、赤い光のしずくが昇って集まり、熊の霊が浮かぶ ───
    GameObject spirit;
    readonly List<SpriteRenderer> spiritExtras = new List<SpriteRenderer>();
    Coroutine chargeFx;
    MagicCircleFx groundCircle;
    Coroutine enemyClaws;
    protected override SkillCastFx.Charge BeginChargeFx(float duration)
    {
        SkillCastFx.Charge c = base.BeginChargeFx(duration);
        if (!IsEnemyCast)
        {
            // ★ 2026-12-14 押した瞬間：HP のバーが赤く光り、足元の獣の魔法陣が一気に描かれる
            HPBarUI.FlashHp(new Color(1f, 0.2f, 0.15f), 0.4f);
            if (groundCircle != null) groundCircle.Close();
            groundCircle = MagicCircleFx.Spawn(CasterPosition, 2.4f, SkillFx.A(color, 0.85f), MagicCircleTextures.Style.Beast, 3f, CasterTransform, buildTime: Mathf.Max(0.15f, duration * 0.9f));
            SkillParticles.Burst(CasterPosition + Vector3.up * 0.2f, color, 10, 1.6f, 0.35f, 0.1f, -0.4f);
        }
        else enemyClaws = StartCoroutine(EnemyScratch(duration));
        return c;
    }
    protected override void OnChargeCancelled()
    {
        if (enemyClaws != null) StopCoroutine(enemyClaws);
        if (groundCircle != null) { groundCircle.Close(); groundCircle = null; }
        ClearSpirit();
    }
    void ClearSpirit()
    {
        if (spirit != null) Destroy(spirit);
        spirit = null;
        foreach (SpriteRenderer s in spiritExtras) if (s != null) Destroy(s.gameObject);
        spiritExtras.Clear();
    }

    // 敵（熊）のため：湯気が立ち、地面を 2 回かきむしる（爪あとが地面に残る）
    IEnumerator EnemyScratch(float duration)
    {
        float t0 = Time.time;
        float steam = 0f;
        int done = 0;
        float[] at = { 0.35f, 0.7f };
        while (Time.time - t0 < duration && CasterAlive)
        {
            float k = (Time.time - t0) / duration;
            if ((steam -= Time.deltaTime) <= 0f)
            {
                steam = Mathf.Lerp(0.18f, 0.06f, k);
                SkillParticles.Burst(CasterPosition + new Vector3(Random.Range(-0.4f, 0.4f), 0.6f, 0f), SkillFx.A(Color.Lerp(color, Color.white, 0.5f), 0.45f), 1, 0.5f, 0.8f, 0.14f, -0.6f);
            }
            if (done < at.Length && k >= at[done])
            {
                float side = done % 2 == 0 ? -1f : 1f;
                GroundClaw(CasterPosition + new Vector3(side * 0.6f, -0.3f, 0f), 0.9f, side, 1.4f);
                SkillParticles.Burst(CasterPosition + new Vector3(side * 0.55f, -0.4f, 0f), new Color(0.55f, 0.4f, 0.3f, 0.8f), 8, 1.8f, 0.4f, 0.1f, 0.4f);
                CameraShake.Shake(0.04f, 0.1f);
                done++;
            }
            yield return null;
        }
    }

    // 地面に残る爪あと（3 本の線）。stay 秒残って薄れる
    void GroundClaw(Vector3 at, float len, float side, float stay)
    {
        for (int i = -1; i <= 1; i++)
        {
            Vector3 a = at + new Vector3(i * len * 0.28f - side * len * 0.3f, len * 0.35f, 0f);
            Vector3 b = a + new Vector3(side * len * 0.55f, -len * 0.7f, 0f);
            Slash(a, b, SkillFx.A(Color.white, 0.9f), 0.2f, 0.08f);
            Slash(a, b, SkillFx.A(color, 0.95f), stay, 0.16f);
        }
    }

    // 組み上がった熊の霊：背中で浮かび、赤く透ける。目が光る
    IEnumerator TintSpirit()
    {
        float t = 0f;
        while (spirit != null)
        {
            t += Time.deltaTime;
            Vector3 p = CasterPosition + new Vector3(0f, 1.0f + 0.05f * Mathf.Sin(t * 4f), 0f);
            spirit.transform.position = p;
            float a = Mathf.Lerp(0.85f, 0.6f, Mathf.Clamp01(t / 0.25f));
            EnemyVisualClone.Tint(spirit, new Color(1f, 0.3f, 0.25f, a));
            foreach (SpriteRenderer sr in spirit.GetComponentsInChildren<SpriteRenderer>()) { RenderLayers.Set(sr, "Player"); sr.sortingOrder = -2; }
            for (int i = 0; i < spiritExtras.Count; i++)
                if (spiritExtras[i] != null)
                {
                    spiritExtras[i].transform.position = p + new Vector3((i == 0 ? -0.22f : 0.22f), 0.85f, 0f);
                    spiritExtras[i].color = new Color(1f, 0.2f, 0.15f, Mathf.Clamp01(t / 0.15f) * (0.8f + 0.2f * Mathf.Sin(t * 12f)));
                }
            yield return null;
        }
    }

    protected override void OnActivate()
    {
        if (!CasterAlive) return;
        // ★ 2026-12-08 プレイヤーの払う HP を 20% → 12% にした。敵の熊は 1 章の難しさを変えないよう、残りの 8% を足して 20% のまま
        if (IsEnemyCast) { if (caster != null) caster.PayHP(caster.MaxHP * EnemyExtraHpCost); EnemyRage(); return; }
        int i = I(currentLevel);
        float d = Dur[i];
        HoldCooldown(d);
        if (rageRoutine != null) StopCoroutine(rageRoutine);
        rageRoutine = StartCoroutine(PlayerRage(d, Power[i], PerHit[i], Cap[i]));
    }

    IEnumerator PlayerRage(float d, float power, float perHit, float cap)
    {
        PlayerController self = caster is PlayerSkillCaster pc ? pc.Player : null;
        if (self == null) yield break;

        // ★ 2026-12-14 押してすぐ怒る（効き目は放った瞬間から。演出はその後に続く）
        rageKey = new object();
        stacked = 0f;
        rageUntil = Time.time + d;
        SkillStatus st = SkillStatus.Of(self);
        st.ClearStun();
        Apply(st, power);
        hooked = self;
        self.OnDamaged += OnHit;
        PlayerSlimeVisual crystal = PlayerSlimeVisual.Current;
        if (crystal != null) crystal.SetMood(rageKey, new PlayerSlimeVisual.Mood { flame = new Color(1f, 0.25f, 0.15f), flameBlend = 0.85f, edge = new Color(1f, 0.35f, 0.3f), flameHeightMul = 1.15f });
        StartCoroutine(SpiritShow());

        while (Time.time < rageUntil && CasterAlive)
        {
            float left = rageUntil - Time.time;
            // 終わる前に火を少し落ち着かせる
            if (crystal != null && left < 0.6f) crystal.GetMood(rageKey).flameBlend = 0.85f * Mathf.Clamp01(left / 0.6f);
            yield return null;
        }
        EndRage();
    }

    // ─── 演出（効いてから）：爪が魔法陣を引き裂く → 裂け目から熊の霊の部品が飛び出して組み上がる → 吠える → 結晶に飛び込む ───
    IEnumerator SpiritShow()
    {
        Vector3 pos = CasterPosition;
        // ① 爪が 3 本、魔法陣を引き裂く
        Vector3[] tearA = new Vector3[3], tearB = new Vector3[3];
        for (int i = 0; i < 3; i++)
        {
            tearA[i] = pos + new Vector3(-0.95f + i * 0.5f, 0.75f, 0f);
            tearB[i] = tearA[i] + new Vector3(0.85f, -1.45f, 0f);
        }
        for (int i = 0; i < 3; i++)
        {
            Slash(tearA[i], tearB[i], SkillFx.A(Color.white, 0.95f), 0.2f, 0.07f);
            Slash(tearA[i], tearB[i], SkillFx.A(color, 0.95f), 0.9f, 0.16f);
            SkillParticles.Burst((tearA[i] + tearB[i]) * 0.5f, color, 6, 2.5f, 0.35f, 0.08f);
            yield return new WaitForSeconds(0.04f);
        }
        if (groundCircle != null) { groundCircle.Flash(); groundCircle.SetColor(Color.Lerp(color, Color.white, 0.2f)); }
        StartCoroutine(HitStop(0.06f));
        CameraShake.Shake(0.12f, 0.2f);
        SkillFx.Burst(pos, 0.4f, 2.8f, SkillFx.A(color, 0.85f), 0.3f, null, "Effect", 11);

        // ② 裂け目から熊の霊の部品が飛び出して、背中に組み上がる
        GameObject prefab = SkillMimicGhost.OwnerPrefab(skillData);
        Vector3 home = CasterPosition + Vector3.up * 1.0f;
        if (prefab != null)
        {
            ClearSpirit();
            spirit = EnemyVisualClone.Create(prefab, home);
            spirit.transform.localScale = Vector3.one * 2.6f;
            for (int w = 0; w < 3; w++)   // EnemyVisualClone は 1 フレーム後に出て、その後に部品が組まれる。その間も見せない
            {
                yield return null;
                if (spirit != null) EnemyVisualClone.Tint(spirit, new Color(1f, 0.3f, 0.25f, 0f));
            }
            if (spirit != null)
            {
                // 部品の写しを作って動かす（本物は EnemyPartsVisual が毎フレーム動かすので、組み上がるまで隠しておく）
                List<SpriteRenderer> real = new List<SpriteRenderer>();
                foreach (SpriteRenderer sr in spirit.GetComponentsInChildren<SpriteRenderer>())
                    if (sr.sprite != null && sr.enabled) real.Add(sr);
                real.Sort((x, y) => x.transform.position.y.CompareTo(y.transform.position.y));   // 下から組む
                int n = real.Count;
                SpriteRenderer[] copy = new SpriteRenderer[n];
                Vector3[] offs = new Vector3[n], from = new Vector3[n];
                for (int i = 0; i < n; i++)
                {
                    SpriteRenderer r = real[i];
                    GameObject g = new GameObject("SpiritPart");
                    g.transform.position = r.transform.position;
                    g.transform.rotation = r.transform.rotation;
                    g.transform.localScale = r.transform.lossyScale;
                    SpriteRenderer c = g.AddComponent<SpriteRenderer>();
                    c.sprite = r.sprite; c.flipX = r.flipX; c.flipY = r.flipY;
                    RenderLayers.Set(c, "Player"); c.sortingOrder = -2;
                    c.color = new Color(1f, 0.3f, 0.25f, 0f);
                    copy[i] = c;
                    offs[i] = r.transform.position - spirit.transform.position;
                    int tear = i % 3;
                    from[i] = Vector3.Lerp(tearA[tear], tearB[tear], 0.3f + 0.5f * ((i * 0.37f) % 1f));
                    r.enabled = false;
                }
                const float T = 0.5f, each = 0.22f;
                float gap = n > 1 ? (T - each) / (n - 1) : 0f;
                bool[] stuck = new bool[n];
                for (float t = 0f; t < T + 0.03f && spirit != null; t += Time.deltaTime)
                {
                    home = CasterPosition + Vector3.up * 1.0f;
                    spirit.transform.position = home;
                    EnemyVisualClone.Tint(spirit, new Color(1f, 0.3f, 0.25f, 0f));   // 後から組まれた本物の部品も、組み上がるまで見せない
                    for (int i = 0; i < n; i++)
                    {
                        if (copy[i] == null) continue;
                        float q = Mathf.Clamp01((t - i * gap) / each);
                        float e = q * q * (3f - 2f * q);
                        copy[i].transform.position = Vector3.LerpUnclamped(from[i], home + offs[i], e) + (Vector3)(Random.insideUnitCircle * 0.04f * (1f - q));
                        copy[i].transform.localScale = real[i] != null ? real[i].transform.lossyScale * Mathf.Lerp(0.4f, 1f, e) : copy[i].transform.localScale;
                        copy[i].color = new Color(1f, Mathf.Lerp(0.55f, 0.3f, q), Mathf.Lerp(0.5f, 0.25f, q), q > 0f ? Mathf.Lerp(0.95f, 0.85f, q) : 0f);   // 赤い霊の色で飛ぶ
                        if (q >= 1f && !stuck[i])
                        {
                            stuck[i] = true;
                            SkillParticles.Burst(copy[i].transform.position, color, 3, 1f, 0.25f, 0.06f);
                        }
                    }
                    yield return null;
                }
                for (int i = 0; i < n; i++) { if (copy[i] != null) Destroy(copy[i].gameObject); if (real[i] != null) real[i].enabled = true; }
                if (spirit != null)
                {
                    foreach (SpriteRenderer sr in spirit.GetComponentsInChildren<SpriteRenderer>()) { RenderLayers.Set(sr, "Player"); sr.sortingOrder = -2; }
                    EnemyVisualClone.Tint(spirit, new Color(1f, 0.3f, 0.25f, 0.85f));
                }
                for (int i = 0; i < 2; i++) spiritExtras.Add(SkillFx.Make("SpiritEye", SkillFx.Glow, home, 0.16f, new Color(1f, 0.2f, 0.15f, 1f), "Effect", 1));
                StartCoroutine(TintSpirit());
            }
        }

        // ③ 目が光って吠える
        pos = CasterPosition;
        SkillFx.Burst(home, 0.5f, 2.6f, SkillFx.A(Color.white, 0.7f), 0.2f, SkillFx.Glow, "Effect", 10);
        SkillFx.Burst(pos + Vector3.up * 0.5f, 0.5f, 3.4f, SkillFx.A(color, 0.9f), 0.45f, null, "Effect", 11);
        SkillFx.Burst(pos + Vector3.up * 0.5f, 0.4f, 2.4f, SkillFx.A(color, 0.7f), 0.38f, null, "Effect", 11);
        ClawMarks(pos + Vector3.up * 0.6f, 0.45f, 1.1f);
        CameraShake.Shake(0.18f, 0.35f);
        SkillParticles.Burst(pos + Vector3.up * 0.4f, color, 30, 5f, 0.7f, 0.18f, -0.4f);
        if (PlayerSlimeVisual.Current != null) PlayerSlimeVisual.Current.Swell(0.8f);
        yield return new WaitForSeconds(0.45f);

        // ④ 熊の霊が結晶に飛び込んで消える
        if (spirit != null)
        {
            Vector3 from = spirit.transform.position;
            for (float t = 0f; t < 0.2f && spirit != null; t += Time.deltaTime)
            {
                float k = t / 0.2f;
                spirit.transform.position = Vector3.Lerp(from, CasterPosition, k * k);
                spirit.transform.localScale = Vector3.one * Mathf.Lerp(2.6f, 0.3f, k);
                yield return null;
            }
        }
        ClearSpirit();
        if (groundCircle != null) { groundCircle.Close(); groundCircle = null; }
        if (PlayerSlimeVisual.Current != null) { PlayerSlimeVisual.Current.FlashCrystal(0.9f); PlayerSlimeVisual.Current.Swell(1f); }
        SkillFx.Burst(CasterPosition + Vector3.up * 0.3f, 0.3f, 1.8f, SkillFx.A(color, 0.8f), 0.3f, SkillFx.Glow, "Effect", 12);
    }

    // ★ 2026-12-14 爪の線：はっきりした棒（SkillFx.Beam の光は細いとほとんど見えないため）。細くなりながら消える。先は細い
    void Slash(Vector3 a, Vector3 b, Color c, float life, float width) { StartCoroutine(SlashRun(a, b, c, life, width)); }
    IEnumerator SlashRun(Vector3 a, Vector3 b, Color c, float life, float width)
    {
        Vector3 d = b - a;
        float ang = Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg;
        // 真ん中が太く、両端が細い 3 本の棒で爪の形に
        SpriteRenderer[] bars = new SpriteRenderer[3];
        float[] lenK = { 1f, 0.7f, 0.4f }, widK = { 0.45f, 0.75f, 1f };
        for (int i = 0; i < 3; i++)
        {
            bars[i] = SkillFx.Make("Claw", SkillFx.Square, (a + b) * 0.5f, 0.1f, c, "Effect", (c.g > 0.9f ? 14 : 9) + i);   // 白い芯は上に
            bars[i].transform.rotation = Quaternion.Euler(0f, 0f, ang);
            Destroy(bars[i].gameObject, life + 0.2f);   // 使い手が消えても残らない
        }
        float native = bars[0].sprite.bounds.size.x;
        for (float t = 0f; t < life; t += Time.deltaTime)
        {
            float k = t / life;
            float grow = Mathf.Clamp01(t / 0.06f);   // 一瞬で引かれる
            for (int i = 0; i < 3; i++)
            {
                if (bars[i] == null) continue;
                float len = d.magnitude * lenK[i] * grow;
                bars[i].transform.position = a + d.normalized * (d.magnitude * 0.5f * grow);
                bars[i].transform.localScale = new Vector3(len / native, width * widK[i] * (1f - 0.6f * k) / native, 1f);
                bars[i].color = SkillFx.A(c, c.a * (1f - k * k));
            }
            yield return null;
        }
        foreach (SpriteRenderer r in bars) if (r != null) Destroy(r.gameObject);
    }

    IEnumerator HitStop(float realSeconds)
    {
        object key = new object();
        SlowMotion.Request(key, 0.05f);
        yield return new WaitForSecondsRealtime(realSeconds);
        SlowMotion.Release(key);
    }

    void Apply(SkillStatus st, float basePower)
    {
        float left = Mathf.Max(0.05f, rageUntil - Time.time);
        st.Keep(rageKey, left, power: basePower + stacked, knockbackImmune: true, color: color, stunImmune: true);
    }

    // 殴られた：上乗せが溜まる（上限まで）。赤い火がぼっと大きくなり、結晶の横に爪痕の印が 1 本増える
    void OnHit()
    {
        if (hooked == null || rageKey == null || Time.time >= rageUntil) return;
        int i = I(currentLevel);
        if (stacked >= Cap[i] - 0.0001f) return;
        stacked = Mathf.Min(Cap[i], stacked + PerHit[i]);
        Apply(SkillStatus.Of(hooked), Power[i]);
        PlayerSlimeVisual crystal = PlayerSlimeVisual.Current;
        if (crystal != null) crystal.Swell(0.9f);
        SkillFx.Burst(CasterPosition + Vector3.up * 0.3f, 0.6f, 1.6f, SkillFx.A(color, 0.6f), 0.25f, SkillFx.Glow, "Effect", 10);
        int n = clawMarks.Count;
        SpriteRenderer m = SkillFx.Make("ClawStack", SkillFx.Glow, CasterPosition, 0.1f, SkillFx.A(color, 0.9f), "Effect", 12);
        clawMarks.Add(m);
        StartCoroutine(HoldClaw(m, n));
    }

    IEnumerator HoldClaw(SpriteRenderer m, int index)
    {
        while (m != null && rageKey != null && Time.time < rageUntil)
        {
            float side = index % 2 == 0 ? 1f : -1f;
            int row = index / 2;
            Vector3 p = CasterPosition + new Vector3(side * (0.62f + 0.05f * row), 0.25f + row * 0.16f, 0f);
            m.transform.position = p;
            m.transform.rotation = Quaternion.Euler(0f, 0f, side * -35f);
            float native = m.sprite.bounds.size.x;
            m.transform.localScale = new Vector3(0.22f / native, 0.05f / native, 1f);
            m.color = SkillFx.A(color, 0.75f + 0.2f * Mathf.Sin(Time.time * 8f + index));
            yield return null;
        }
        if (m != null) Destroy(m.gameObject);
    }

    void ClawMarks(Vector3 at, float gap, float len)
    {
        for (int i = -1; i <= 1; i++)
        {
            Vector3 a = at + new Vector3(i * gap - len * 0.35f, len * 0.4f + i * 0.05f, 0f);
            Vector3 b = a + new Vector3(len * 0.7f, -len * 0.8f, 0f);
            Slash(a, b, SkillFx.A(color, 0.95f), 0.45f, 0.14f);
        }
    }

    void EndRage()
    {
        if (hooked != null) { hooked.OnDamaged -= OnHit; SkillStatus st = SkillStatus.Find(hooked); if (st != null && rageKey != null) st.Drop(rageKey); }
        PlayerSlimeVisual crystal = PlayerSlimeVisual.Current;
        if (crystal != null && rageKey != null) crystal.ClearMood(rageKey);
        // 赤い火が湯気のようにほどける
        if (CasterAlive) SkillParticles.Burst(CasterPosition + Vector3.up * 0.5f, SkillFx.A(color, 0.6f), 16, 0.8f, 1f, 0.2f, -0.5f);
        rageKey = null; hooked = null; stacked = 0f;
        foreach (SpriteRenderer m in clawMarks) if (m != null) Destroy(m.gameObject);
        clawMarks.Clear();
    }

    protected override void OnDestroy() { base.OnDestroy(); if (rageKey != null) EndRage(); ClearSpirit(); }

    // ─── 敵（熊）：立って胸を叩いた後、8 秒 攻撃 ×1.3・はじかれない。体が赤く熱を帯びて湯気（SkillStatusVisual の縁取り・昇る粒） ───
    void EnemyRage()
    {
        EnemyController self = caster is EnemySkillCaster ec ? ec.Enemy : null;
        if (self == null) return;
        SkillStatus.Of(self).Add(enemyDuration, power: enemyPower, knockbackImmune: true, color: color);
        Vector3 pos = CasterPosition;
        if (enemyClaws != null) { StopCoroutine(enemyClaws); enemyClaws = null; }
        SkillFx.Burst(pos, 0.5f, 3f, color, 0.5f);
        SkillFx.Burst(pos, 0.5f, 2.2f, color, 0.4f);
        SkillFx.Burst(pos, 0.8f, 2.2f, SkillFx.A(color, 0.6f), 0.35f, SkillFx.Glow);
        // ★ 2026-12-14 吠える時に大きな爪 3 本（白い芯つき・太め）
        for (int i = -1; i <= 1; i++)
        {
            Vector3 a = pos + new Vector3(i * 0.5f - 0.5f, 1.2f + i * 0.05f, 0f);
            Vector3 b = a + new Vector3(1.0f, -1.3f, 0f);
            Slash(a, b, SkillFx.A(Color.white, 0.95f), 0.25f, 0.1f);
            Slash(a, b, SkillFx.A(color, 0.95f), 0.7f, 0.22f);
        }
        SkillParticles.Burst(pos + Vector3.up * 0.4f, color, 30, 4f, 0.8f, 0.2f, -0.5f);
        CameraShake.Shake(0.1f, 0.3f);
        EnemyVisualController v = self.GetComponent<EnemyVisualController>();
        if (v != null) v.Flash(0.2f);
    }

    public override void Describe(List<(string label, string value)> o, SkillLevelData lv, int level)
    {
        int i = I(level);
        o.Add(("払うHP", "最大HPの" + Pct(hpCostRatio)));
        o.Add(("攻撃", Mul(Power[i])));
        o.Add(("殴られるたび", $"+{Pct(PerHit[i])}（上限 +{Pct(Cap[i])}）"));
        o.Add(("時間", Sec(Dur[i])));
        o.Add(("ほか", "すくみ・遅さが効かない"));
    }

    public override bool Preview(SkillLevelData lv, int level, float maxHP, out Outcome o)
    {
        o = Neutral;
        int i = I(level);
        o.power = Power[i];
        o.duration = Dur[i];
        o.heal = -hpCostRatio * maxHP;   // 払うHP（マイナスの回復）
        return true;
    }
}
