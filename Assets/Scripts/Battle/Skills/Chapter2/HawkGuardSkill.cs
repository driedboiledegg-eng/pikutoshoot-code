using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// ★ 2章：鷹の呼び声（エルフの鷹匠。2026-11-14 作り直し：docs/CHAPTER2_SKILL_REDESIGN.md §3）常時・型B「常時の相棒」
//   プレイヤー：戦いの間ずっと、鷹が結晶の上にいる。武器の輪の外〜画面の端の一番近い敵へ小さく急降下してつつき、すぐ戻る。鷹は敵に狙われず倒されない。
//               敵がいない時は結晶のてっぺんにとまって休む。常時なので MP・CT 無し。今の「取り付いて受けるダメージ up」はやめた
//   Lv：鷹 1/1/1/1/2 羽、つつく＝狼の HP の 1/1.2/1.2/1.4/1.4 割、間隔 1.2/1.2/1.2/1.0/1.0 秒。Lv3 狩りの報酬：鷹がとどめを刺すと MP +2。コスト 8
//   演出：戦いの始めに茶と金の獣の魔法陣 → 茶色い粒が渦を巻いて昇り、結晶のてっぺんで集まって鷹になる → 羽をたたむ。戦う間は結晶の上をゆっくり旋回し、敵へ小さく急降下（羽が少し散る）。
//         急降下（金色の光の鷹）とは、茶色い本物らしい鷹と小さな動きで分ける。Lv3 のとどめ：鷹から青い光の粒が結晶へ
//   敵（エルフの鷹匠・魔法陣あり）：腕を掲げて笛を吹く構え（0.8 秒）と獣の魔法陣。鷹が出る場所に先に小さな魔法陣（0.5 秒前）。鷹（敵）を呼ぶ（同時に 3 羽まで）
public class HawkGuardSkill : SkillBase
{
    public override SkillChannel Channels => SkillChannel.Summon | SkillChannel.Damage;
    protected override bool StunCancelsWindup => true;
    public override bool IsPassive => !IsEnemyCast;   // プレイヤーは常時。敵（鷹匠）は今まで通り使って呼ぶ
    public override bool PlayerUsesDuration => false;

    protected override SkillCastFx.Motif CastMotif => SkillCastFx.Motif.Quiet;
    protected override EnemyPartsVisual.SkillPose EnemyPose => EnemyPartsVisual.SkillPose.Raise;
    protected override float DefaultEnemyWindup => 0.8f;
    protected override MagicCircleTextures.Style? CastCircle => MagicCircleTextures.Style.Beast;
    protected override Color SkillColor => color;

    [Header("=== 鷹の呼び声 ===")]
    [Tooltip("狩りに出る距離：武器の輪（これより近い敵は狩らない）")]
    public float weaponRing = 1.5f;
    [Tooltip("Lv3 狩りの報酬：とどめで戻る MP")]
    public float rewardMP = 2f;
    public Sprite hawkSprite;
    [Tooltip("敵が使う時に呼ぶ鷹（敵の Prefab）と、同時にいられる数")]
    public GameObject hawkEnemy;
    public int maxSummoned = 3;
    public Color color = new Color(0.75f, 0.55f, 0.3f, 0.95f);
    [Tooltip("魔法陣の金色")]
    public Color gold = new Color(1f, 0.88f, 0.4f, 0.9f);
    // 以前の値（Prefab に残っていても使わない）
    [HideInInspector] public float duration = 10f;
    [HideInInspector] public float range = 7f;
    [HideInInspector] public float peckInterval = 0.6f;
    [HideInInspector] public float markTaken = 1.2f;
    [HideInInspector] public Color markColor = new Color(1f, 0.3f, 0.25f, 0.9f);

    static readonly float[] Gap = { 1.2f, 1.2f, 1.2f, 1.0f, 1.0f };
    static int I(int level) => Mathf.Clamp(level, 1, 5) - 1;
    int Hawks => (currentLevel >= 5 ? 2 : 1) + (IsEnemyCast ? 0 : Engrave.ExtraSummons);

    readonly List<GameObject> summoned = new List<GameObject>();
    readonly List<Coroutine> hawks = new List<Coroutine>();
    readonly List<GameObject> hawkObjs = new List<GameObject>();
    bool spawned;

    public override void CollectHighlights(List<Component> into)
    {
        Component t = Prey(null);
        if (t != null) into.Add(t);
    }

    protected override bool AIWantsToCast()
    {
        summoned.RemoveAll(g => g == null);
        return summoned.Count < maxSummoned;
    }

    // ─── プレイヤー：常時。戦いの始めに鷹が生まれる ───
    protected override void Update()
    {
        base.Update();
        if (IsEnemyCast || spawned || !CasterAlive) return;
        spawned = true;
        StartCoroutine(Born());
    }

    IEnumerator Born()
    {
        Vector3 pos = CasterPosition;
        MagicCircleFx.Spawn(pos, 1.7f, SkillFx.A(gold, 0.85f), MagicCircleTextures.Style.Beast, 1.4f, CasterTransform, unfold: 0.3f);
        int n = Hawks;
        for (int i = 0; i < n; i++)
        {
            Vector3 perch = Perch(i, n);
            // 茶色い粒が渦を巻いて昇り、てっぺんで集まって鷹になる
            StartCoroutine(SpiralUp(perch, 0.6f));
            yield return new WaitForSeconds(0.6f);
            GameObject hawk = MakeHawk(perch);
            hawkObjs.Add(hawk);
            SkillFx.Burst(perch, 0.2f, 1f, SkillFx.A(gold, 0.8f), 0.25f, SkillFx.Glow, "Effect", 13);
            SkillParticles.Burst(perch, color, 10, 1.5f, 0.4f, 0.08f);
            hawks.Add(StartCoroutine(Companion(hawk, i, n)));
            yield return new WaitForSeconds(0.2f);
        }
    }

    Vector3 Perch(int i, int n) => CasterPosition + new Vector3(n > 1 ? (i == 0 ? -0.25f : 0.25f) : 0f, 1.05f, 0f);

    IEnumerator SpiralUp(Vector3 to, float d)
    {
        for (float t = 0f; t < d; t += Time.deltaTime)
        {
            float k = t / d;
            Vector3 c = Vector3.Lerp(CasterPosition + Vector3.down * 0.2f, to, k);
            float a = k * 18f;
            float r = 0.5f * (1f - k);
            SkillParticles.Burst(c + new Vector3(Mathf.Cos(a) * r, Mathf.Sin(a) * r * 0.5f, 0f), color, 2, 0.3f, 0.3f, 0.08f, -0.4f);
            yield return null;
        }
    }

    GameObject MakeHawk(Vector3 pos)
    {
        GameObject g = new GameObject("CompanionHawk");
        g.transform.position = pos;
        SpriteRenderer sr = g.AddComponent<SpriteRenderer>();
        sr.sprite = hawkSprite != null ? hawkSprite : SkillFx.Glow;
        RenderLayers.Set(sr, "Effect"); sr.sortingOrder = 55;
        sr.color = Color.white;
        if (hawkSprite != null) SkillFx.SetLongestSide(sr, 0.6f); else SkillFx.SetDiameter(sr, 0.4f);
        return g;
    }

    // 画面の中・武器の輪の外で一番近い敵
    Component Prey(Component except)
    {
        Vector3 from = CasterPosition;
        Component best = null; float bd = float.MaxValue;
        foreach (Component c in SkillEffects.OpponentsIn(caster, from, 30f))
        {
            if (c == except || (c is EnemyController e && e.IsDeadNow)) continue;
            Vector3 p = SkillEffects.PosOf(c);
            if (!SkillEffects.OnScreen(p, 0.02f)) continue;
            float d = Vector2.Distance(from, p);
            if (d <= weaponRing || d >= bd) continue;
            bd = d; best = c;
        }
        return best;
    }

    // 相棒の鷹：結晶の上をゆっくり旋回 → 敵へ小さく急降下してつつく → 戻る。敵がいなければてっぺんにとまって休む
    IEnumerator Companion(GameObject hawk, int index, int count)
    {
        SpriteRenderer sr = hawk.GetComponent<SpriteRenderer>();
        float phase = index * Mathf.PI;
        float rest = 0f;
        while (CasterAlive && hawk != null)
        {
            Component prey = Prey(null);
            if (prey == null)
            {
                // 休む：てっぺんにとまって羽をたたむ（ときどき首を振る）
                rest += Time.deltaTime;
                Vector3 perch = Perch(index, count) + new Vector3(0f, 0.02f * Mathf.Sin(rest * 3f), 0f);
                hawk.transform.position = Vector3.Lerp(hawk.transform.position, perch, 1f - Mathf.Exp(-6f * Time.deltaTime));
                hawk.transform.rotation = Quaternion.identity;
                sr.flipX = Mathf.Sin(rest * 0.7f + phase) > 0f;
                yield return null;
                continue;
            }
            // 旋回（間隔のあいだ）
            float gap = Gap[I(currentLevel)];
            for (float t = 0f; t < gap && hawk != null; t += Time.deltaTime)
            {
                float a = Time.time * 2.2f + phase;
                Vector3 want = CasterPosition + new Vector3(Mathf.Cos(a) * 0.7f, 1.15f + Mathf.Sin(a) * 0.25f, 0f);
                hawk.transform.position = Vector3.Lerp(hawk.transform.position, want, 1f - Mathf.Exp(-8f * Time.deltaTime));
                sr.flipX = Mathf.Sin(a) > 0f;
                hawk.transform.rotation = Quaternion.identity;
                yield return null;
            }
            prey = Prey(null);
            if (prey == null || hawk == null) continue;
            // 小さく急降下：0.18 秒で敵へ → つつく → 0.3 秒で戻る
            Vector3 from = hawk.transform.position;
            Vector3 to = SkillEffects.PosOf(prey) + Vector3.up * 0.35f;
            for (float t = 0f; t < 0.18f && hawk != null; t += Time.deltaTime)
            {
                float k = t / 0.18f;
                if (prey != null) to = SkillEffects.PosOf(prey) + Vector3.up * 0.35f;
                Vector3 p = Vector3.Lerp(from, to, k * k);
                Vector3 d = to - from;
                hawk.transform.position = p;
                hawk.transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg + (sr.flipX ? 0f : 180f));
                yield return null;
            }
            if (hawk == null) break;
            if (prey != null && !(prey is EnemyController pe && pe.IsDeadNow))
            {
                float dmg = LevelData != null ? CalculateDamage(LevelData) : 7f;
                Vector3 tp = SkillEffects.PosOf(prey);
                SkillEffects.Damage(caster, prey, dmg);
                SkillParticles.Burst(tp + Vector3.up * 0.3f, color, 5, 1.6f, 0.4f, 0.08f, 0.2f);
                SkillFx.Beam(tp + new Vector3(-0.15f, 0.5f, 0f), tp + new Vector3(0.15f, 0.2f, 0f), SkillFx.A(Color.white, 0.9f), 0.2f, 0.05f);
                // Lv3 狩りの報酬：とどめなら MP +2（鷹から青い光の粒が結晶へ）
                if (currentLevel >= 3 && prey is EnemyController dead && dead.IsDeadNow && caster is PlayerSkillCaster pc && pc.Player != null)
                {
                    pc.Player.RecoverMPInstant(rewardMP);
                    StartCoroutine(MpMotes(hawk.transform.position));
                }
            }
            Vector3 back = hawk.transform.position;
            for (float t = 0f; t < 0.3f && hawk != null; t += Time.deltaTime)
            {
                float k = t / 0.3f;
                Vector3 want = CasterPosition + new Vector3(0f, 1.15f, 0f);
                hawk.transform.position = Vector3.Lerp(back, want, Mathf.Sin(k * Mathf.PI * 0.5f));
                hawk.transform.rotation = Quaternion.identity;
                yield return null;
            }
        }
        if (hawk != null) { SkillParticles.Burst(hawk.transform.position, color, 10, 1.5f, 0.4f, 0.08f); Destroy(hawk); }
    }

    IEnumerator MpMotes(Vector3 from)
    {
        Color blue = new Color(0.45f, 0.75f, 1f, 1f);
        for (int i = 0; i < 4; i++)
        {
            SpriteRenderer m = SkillFx.Make("MpMote", SkillFx.Glow, from, 0.1f, blue, "Effect", 14);
            StartCoroutine(MoteFly(m, from, i * 0.05f));
        }
        yield break;
    }
    IEnumerator MoteFly(SpriteRenderer m, Vector3 from, float delay)
    {
        yield return new WaitForSeconds(delay);
        for (float t = 0f; t < 0.4f && m != null; t += Time.deltaTime)
        {
            float k = t / 0.4f;
            m.transform.position = Vector3.Lerp(from, CasterPosition + Vector3.up * 0.3f, k * k) + Vector3.up * Mathf.Sin(k * Mathf.PI) * 0.2f;
            yield return null;
        }
        if (m != null) Destroy(m.gameObject);
    }

    // ─── 敵（鷹匠）：先に小さな魔法陣 → 鷹（敵）を呼ぶ ───
    Vector3 enemySpot;
    protected override SkillCastFx.Charge BeginChargeFx(float duration)
    {
        SkillCastFx.Charge c = base.BeginChargeFx(duration);
        if (IsEnemyCast)
        {
            enemySpot = CasterPosition + new Vector3(Random.Range(-1.5f, 1.5f), 1.5f);
            StartCoroutine(PreCircle(Mathf.Max(0f, duration - 0.5f)));
        }
        return c;
    }
    IEnumerator PreCircle(float wait)
    {
        yield return new WaitForSeconds(wait);
        if (CasterAlive) MagicCircleFx.Spawn(enemySpot, 1.2f, SkillFx.A(gold, 0.8f), MagicCircleTextures.Style.Beast, 1.0f, unfold: 0.3f);
    }

    protected override void OnActivate()
    {
        if (!IsEnemyCast || hawkEnemy == null) return;
        SkillParticles.Burst(enemySpot + Vector3.up * 0.2f, gold, 16, 3f, 0.5f, 0.12f);
        GameObject obj = Instantiate(hawkEnemy, enemySpot, Quaternion.identity);
        EnemyController e = obj.GetComponent<EnemyController>();
        if (e != null) { e.isSummoned = true; e.goldDrop = 0; }
        summoned.Add(obj);
    }

    protected override void OnDestroy()
    {
        base.OnDestroy();
        foreach (GameObject h in hawkObjs) if (h != null) Destroy(h);
    }

    public override void Describe(List<(string label, string value)> o, SkillLevelData lv, int level)
    {
        o.Add(("発動", "常に（戦いの間ずっと鷹がいる）"));
        o.Add(("鷹", $"{(level >= 5 ? 2 : 1)}羽"));
        o.Add(("つつく", $"{Sec(Gap[I(level)])}ごと・武器の輪の外〜画面の端の一番近い敵"));
        if (level >= 3) o.Add(("狩りの報酬", $"鷹がとどめを刺すと MP +{rewardMP:0}"));
    }
}
