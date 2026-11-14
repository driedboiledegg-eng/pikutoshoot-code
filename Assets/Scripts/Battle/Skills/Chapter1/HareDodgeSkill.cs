using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// ★ 野うさぎ：脱兎（2026-10-22。2026-11-14 作り直し：docs/CHAPTER1_SKILL_REDESIGN.md §4-5）自動・型B「弱いけど軽い」
//   「よけ」が 1 回たまる。たまっている時に最大 HP の 4% 以上の攻撃を受けると反応し、最大 HP の「消せる量」までのダメージを消す。
//   小さい攻撃はまるごとよけ、大きい攻撃は消せる量だけ減らして残りを受ける。MP はためる時に払う（足りなければためない）。CT はよけを使った時から。
//   何個付けても持てるよけは全部で 2 つまで。Lv：消せる量 15/15/20/20/25%、MP 10〜7、CT 20〜14。Lv5：よけた瞬間、周り（1.5）を 0.8 秒すくませる
//   プレイヤーの演出：たまる（0.3 秒）＝足元に小さな緑の文字の輪 → 緑の風の粒が 2 筋、うさぎの耳の形の光になって結晶の上に立つ（たまっている印。ときどきぴくっと動く）
//     まるごとよけた：一瞬ゆっくり（0.05 秒）→ 結晶が緑の残像 2 つに分かれて左右へずれ、本体は半透明 → 魂の火が緑にゆらぐ → 耳の光が緑の葉になって散る → 戻る
//     軽減：残像に分かれかけたところで届く → 耳の光がガラスのように割れて散る → 結晶が少し揺れる。文字は出さない
//   敵（野うさぎ）：魔法陣なし。よけを持っている間は耳がぴんと立ってときどき光る。よけた後は耳が寝る。横へ跳ぶ動きは今のまま
public class HareDodgeSkill : AutoSkillBase
{
    public override SkillChannel Channels => SkillChannel.Cast | SkillChannel.Buff | SkillChannel.Auto | SkillChannel.Status;
    protected override bool EnemyUsesCircle => false;

    protected override SkillCastFx.Motif CastMotif => SkillCastFx.Motif.Quiet;
    protected override float PlayerChargeTime => 0.3f;
    protected override float DefaultEnemyWindup => 0f;   // 自分で予告する／ためは無し
    protected override MagicCircleTextures.Style? CastCircle => MagicCircleTextures.Style.Rune;
    protected override Color SkillColor => color;

    [Header("=== 脱兎 ===")]
    [Tooltip("この割合（最大HP比）以上の攻撃に反応する")]
    public float threshold = 0.04f;
    [Tooltip("持てるよけの上限（何個付けても）")]
    public int maxCharges = 2;
    [Tooltip("Lv5：よけた時にすくませる半径と時間")]
    public float counterRadius = 1.5f;
    public float counterStun = 0.8f;
    public Color color = new Color(0.6f, 1f, 0.65f, 0.95f);

    static readonly float[] CapRatio = { 0.15f, 0.15f, 0.2f, 0.2f, 0.25f };
    static int I(int level) => Mathf.Clamp(level, 1, 5) - 1;

    SkillStatus hooked;
    readonly List<SpriteRenderer> ears = new List<SpriteRenderer>();
    Coroutine earRoutine;

    // ★ クールタイムは「よけを使った時」から数える（ためた時ではなく）
    protected override void Start()
    {
        base.Start();
        manualCooldown = true;
    }

    void Hook(SkillStatus s)
    {
        if (s == null || hooked == s) return;
        if (hooked != null) hooked.OnDodged -= OnDodged;
        hooked = s;
        hooked.OnDodged += OnDodged;
    }

    protected override void Update()
    {
        if (hooked == null && caster != null)
        {
            Component self = Self;
            if (self != null) Hook(SkillStatus.Of(self));
        }
        // 敵（野うさぎ）：よけを持っている間は耳がぴんと立つ
        if (IsEnemyCast && caster is EnemySkillCaster ec && ec.Enemy != null)
        {
            EnemyPartsVisual parts = ec.Enemy.GetComponent<EnemyPartsVisual>();
            if (parts != null)
            {
                float want = charged ? 1f : (Time.time < earsDownUntil ? -1f : 0f);
                parts.earPerk = Mathf.MoveTowards(parts.earPerk, want, Time.deltaTime * 4f);
                if (charged && Random.value < 0.02f)
                    foreach (SpriteRenderer ear in parts.PartsOf(EnemyPartsVisual.Role.Ear))
                        SkillFx.Burst(ear.bounds.center, 0.2f, 0.5f, SkillFx.A(color, 0.6f), 0.25f, SkillFx.Glow);
            }
        }
        base.Update();
    }
    float earsDownUntil;

    Component Self => caster is EnemySkillCaster ec ? (Component)ec.Enemy
                    : caster is PlayerSkillCaster pc ? pc.Player : null;

    // ★ 脱兎は1つずつ独立して動く。この脱兎が「よけ」を持っていない時だけためる（持てるよけは全部で maxCharges まで）
    bool charged;
    int handledSerial;
    static readonly Dictionary<SkillStatus, int> claimedSerial = new Dictionary<SkillStatus, int>();

    protected override bool CheckCondition()
    {
        if (charged) return false;
        Component self = Self;
        if (self == null) return false;
        SkillStatus s = SkillStatus.Of(self);
        return s.DodgeCharges < maxCharges;
    }

    protected override void NotifyActivation() { }   // たまるたびに魂は出さない（よけた時に出す）

    protected override void OnActivate()
    {
        Component self = Self;
        if (self == null) return;
        SkillStatus s = SkillStatus.Of(self);
        charged = true;
        s.AddDodge(maxCharges, CapRatio[I(currentLevel)], threshold);
        Hook(s);
        if (IsEnemyCast) return;
        // 緑の風の粒が 2 筋、耳の形の光になって結晶の上に立つ
        if (earRoutine != null) StopCoroutine(earRoutine);
        earRoutine = StartCoroutine(RaiseEars());
    }

    Vector3 EarPos(int i, float lift) => CasterPosition + new Vector3(i == 0 ? -0.16f : 0.16f, 0.95f + lift, 0f);

    IEnumerator RaiseEars()
    {
        ClearEars();
        for (int i = 0; i < 2; i++)
        {
            SpriteRenderer e = SkillFx.Make("EarLight", SkillFx.Glow, CasterPosition, 0.1f, SkillFx.A(color, 0f), "Effect", 13);
            ears.Add(e);
        }
        float t = 0f;
        while (true)
        {
            t += Time.deltaTime;
            float k = Mathf.Clamp01(t / 0.3f);
            for (int i = 0; i < ears.Count; i++)
            {
                SpriteRenderer e = ears[i];
                if (e == null) continue;
                // 立ち上がる間は粒が筋になって昇る
                if (k < 1f && Random.value < 0.6f) SkillParticles.Burst(CasterPosition + new Vector3(i == 0 ? -0.2f : 0.2f, 0.3f + 0.6f * k, 0f), color, 1, 0.5f, 0.3f, 0.07f, -0.5f);
                float twitch = Mathf.PerlinNoise(t * 1.5f + i * 7f, 0f) > 0.75f ? Mathf.Sin(t * 30f) * 8f : 0f;
                e.transform.position = EarPos(i, 0.02f * Mathf.Sin(t * 3f + i));
                e.transform.rotation = Quaternion.Euler(0f, 0f, (i == 0 ? 12f : -12f) + twitch);
                float native = e.sprite.bounds.size.x;
                e.transform.localScale = new Vector3(0.12f / native, 0.42f * k / native + 0.001f, 1f);
                e.color = SkillFx.A(color, (0.6f + 0.25f * Mathf.Sin(t * 5f + i)) * k);
            }
            yield return null;
        }
    }

    void ClearEars()
    {
        foreach (SpriteRenderer e in ears) if (e != null) Destroy(e.gameObject);
        ears.Clear();
    }

    static int lastDodgeFrame = -1;
    static Component lastDodgeOwner;

    void OnDodged()
    {
        if (!CasterAlive || hooked == null) return;
        int serial = hooked.DodgeSerial;
        if (serial == handledSerial) return;
        handledSerial = serial;
        if (!charged) return;
        if (claimedSerial.TryGetValue(hooked, out int c) && c == serial) return;   // ほかの脱兎が使った
        claimedSerial[hooked] = serial;
        charged = false;
        StartCooldown();
        Component self = Self;
        if (Time.frameCount == lastDodgeFrame && self == lastDodgeOwner) return;
        lastDodgeFrame = Time.frameCount;
        lastDodgeOwner = self;
        bool full = hooked.LastDodgeFull;
        Vector3 pos = CasterPosition;

        if (IsEnemyCast)
        {
            if (caster is EnemySkillCaster ec && ec.Enemy != null)
            {
                earsDownUntil = Time.time + 2f;
                SkillFx.Burst(pos + Vector3.up * 0.3f, 0.6f, 1.4f, SkillFx.A(color, 0.6f), 0.3f, SkillFx.Glow);
                SkillParticles.Burst(pos + Vector3.up * 0.3f, color, 12, 2.5f, 0.5f, 0.1f);
                BattleEvents.RaiseEnemyDodged(ec.Enemy);   // ★ 0章の説明（敵もスキルを使う）
                EnemyPartsVisual parts = ec.Enemy.GetComponent<EnemyPartsVisual>();
                if (parts != null) parts.PlaySkillPose(EnemyPartsVisual.SkillPose.Hop, 0.4f, pos);
                StartCoroutine(SideHop(ec.Enemy));
            }
            return;
        }

        NotifyPlayerUse();
        if (earRoutine != null) { StopCoroutine(earRoutine); earRoutine = null; }
        StartCoroutine(full ? FullDodge() : Reduced());
        if (currentLevel >= 5)
        {
            SkillFx.Burst(pos, 0.4f, counterRadius * 2f, SkillFx.A(color, 0.7f), 0.35f);
            foreach (Component t in SkillEffects.OpponentsIn(caster, pos, counterRadius))
                SkillEffects.Stun(caster, t, counterStun);
        }
    }

    // まるごとよけた：一瞬ゆっくり → 結晶が緑の残像 2 つに分かれて左右へ、本体は半透明 → 魂の火が緑にゆらぐ → 耳が葉になって散る → 戻る（0.4 秒）
    IEnumerator FullDodge()
    {
        PlayerController p = caster is PlayerSkillCaster pc ? pc.Player : null;
        PlayerSlimeVisual crystal = PlayerSlimeVisual.Current;
        object key = new object();
        SlowMotion.Request(key, 0.12f);
        float real = 0f;
        while (real < 0.05f) { real += Time.unscaledDeltaTime; yield return null; }
        SlowMotion.Release(key);
        if (crystal != null) crystal.SetMood(key, new PlayerSlimeVisual.Mood { flame = color, flameBlend = 0.8f });
        SpriteRenderer body = crystal != null ? crystal.BodyRenderer : null;
        SpriteRenderer orig = p != null ? p.GetComponent<SpriteRenderer>() : null;
        List<SpriteRenderer> images = new List<SpriteRenderer>();
        for (int i = 0; i < 2; i++)
        {
            SpriteRenderer a = body != null ? SkillFx.Afterimage(body, 0.55f, 0.4f, Color.Lerp(color, Color.white, 0.2f), 1) : null;
            if (a != null) images.Add(a);
        }
        LeafScatter();
        for (float t = 0f; t < 0.4f; t += Time.deltaTime)
        {
            float k = t / 0.4f;
            float off = Mathf.Sin(k * Mathf.PI) * 0.45f;   // 離れて戻る
            for (int i = 0; i < images.Count; i++)
                if (images[i] != null) images[i].transform.position = CasterPosition + new Vector3(i == 0 ? -off : off, 0.05f, 0f);
            if (orig != null) { Color c = orig.color; c.a = Mathf.Lerp(0.35f, 1f, k); orig.color = c; }
            yield return null;
        }
        if (orig != null) { Color c = orig.color; c.a = 1f; orig.color = c; }
        if (crystal != null) crystal.ClearMood(key);
    }

    // 軽減：残像に分かれかけたところで届く → 耳の光がガラスのように割れて散る → 結晶が少し揺れる
    IEnumerator Reduced()
    {
        PlayerSlimeVisual crystal = PlayerSlimeVisual.Current;
        SpriteRenderer body = crystal != null ? crystal.BodyRenderer : null;
        SpriteRenderer a = body != null ? SkillFx.Afterimage(body, 0.4f, 0.2f, color, 1) : null;
        Vector3 pos = CasterPosition;
        for (int i = 0; i < ears.Count; i++)
            if (ears[i] != null) SkillParticles.Burst(ears[i].transform.position, Color.Lerp(color, Color.white, 0.6f), 8, 2.2f, 0.4f, 0.06f, 0.6f);
        ClearEars();
        if (crystal != null) crystal.Shake(1.5f, 0.2f);
        for (float t = 0f; t < 0.2f; t += Time.deltaTime)
        {
            if (a != null) a.transform.position = pos + new Vector3(Mathf.Sin(t / 0.2f * Mathf.PI) * 0.2f, 0.05f, 0f);
            yield return null;
        }
    }

    // 耳の光が緑の風の葉になって散る
    void LeafScatter()
    {
        foreach (SpriteRenderer e in ears)
        {
            if (e == null) continue;
            for (int i = 0; i < 4; i++)
            {
                Vector3 p = e.transform.position + (Vector3)(Random.insideUnitCircle * 0.1f);
                Vector3 d = new Vector3(Random.Range(-1f, 1f), Random.Range(0.2f, 1f), 0f).normalized;
                SkillFx.Beam(p, p + d * 0.35f, SkillFx.A(color, 0.9f), 0.35f, 0.08f);
            }
            SkillParticles.Burst(e.transform.position, color, 6, 1.5f, 0.5f, 0.08f, -0.2f);
        }
        ClearEars();
    }

    // 横へ0.8ほど跳ぶ（0.3秒）
    IEnumerator SideHop(EnemyController enemy)
    {
        enemy.PauseMovement(0.35f);
        Vector2 side = Random.value < 0.5f ? Vector2.left : Vector2.right;
        float t = 0f;
        while (t < 0.3f && enemy != null)
        {
            enemy.transform.position += (Vector3)(side * (0.8f / 0.3f) * Time.deltaTime);
            t += Time.deltaTime;
            yield return null;
        }
    }

    protected override void OnDestroy()
    {
        base.OnDestroy();
        if (hooked != null) hooked.OnDodged -= OnDodged;
        ClearEars();
    }

    public override void Describe(List<(string label, string value)> o, SkillLevelData lv, int level)
    {
        o.Add(("反応する攻撃", "最大HPの" + Pct(threshold) + "以上"));
        o.Add(("消せる量", "最大HPの" + Pct(CapRatio[I(level)])));
        o.Add(("たまる", "MPを払ってためる・CTはよけた時から"));
        o.Add(("持てる数", $"全部で{maxCharges}つまで"));
        if (level >= 5) o.Add(("Lv5", $"よけた時、半径{counterRadius:0.#}を{Sec(counterStun)}すくませる"));
    }

    public override bool Preview(SkillLevelData lv, int level, float maxHP, out Outcome o)
    {
        o = Neutral; o.guard = 1; return true;
    }
}
