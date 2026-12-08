using UnityEngine;
using System.Collections;
using System.Collections.Generic;

// ★ 魔物使い：獣使いの笛（2026-11-01。2026-11-14 作り直し：docs/CHAPTER1_SKILL_REDESIGN.md §4-8）型A「強いが重い」
//   プレイヤー：「獣の群れを呼んで、一緒に戦う」。狼・猪・鴉から呼ぶ（獣ごとに動きが違う）。呼ぶ場所は画面の中（約 1.6 先）。
//     身代わりはプレイヤーが使う時は無い（敵は仲間を先に狙うので守りはそれで付く）。Lv3 から笛の音で画面の中の敵の動物を 4 秒味方に。
//     Lv：呼ぶ数 2/2/2/2/1＋群れの長（2026-12-08 3〜4 から減らした。そばを 2.6 より離れない・HP が毎秒 8/8/7/7/6% 減る）、獣の 1 回の攻撃＝狼の HP の 2/2.3/2.3/2.6/2.6 割、残る 15/15/17/17/20 秒、MP 45〜39・CT 24〜23（獣が全部帰ってから）。コスト 16
//     Lv5：大きな魔狼（群れの長）が加わり、現れた時に遠吠えで周りを 1 秒すくませる
//   演出：足元に緑の獣の魔法陣、魂の火が拍子を取るようにゆらぎ、音符のような光の輪が 3 回広がる（ため 0.8 秒。光の柱なし）→ 画面の中に小さな獣の魔法陣が 0.25 秒おきに開き、獣が地面からせり上がる（AllyBeast）
//         → 名乗り → 敵へ。頭の上に緑の獣の印。敵が仲間に狙いを移す時は赤く縁取られる（EnemyController）。Lv3 の味方にした動物は緑の縁取りと粒（SkillStatusVisual）。時間が来ると緑の葉と粒にほどける
//   敵（魔物使い・魔法陣あり）：笛を構え足元に獣の魔法陣（1.0 秒）。呼ぶ場所に先に小さな魔法陣（0.6 秒前）。強くする範囲の円も地面に。効き目は今のまま（呼ぶ・範囲の動物を強くする・近くの獣が身代わり）
public class BeastLordSkill : SkillBase
{
    public override SkillChannel Channels => SkillChannel.Cast | SkillChannel.Summon | SkillChannel.Damage | SkillChannel.Duration | (currentLevel >= 3 ? SkillChannel.Status : SkillChannel.None);
    protected override bool StunCancelsWindup => true;

    protected override SkillCastFx.Motif CastMotif => SkillCastFx.Motif.Quiet;   // 光の柱はやめた（音符の輪は自分で描く）
    protected override float PlayerChargeTime => 0.8f;
    public override bool PlayerUsesRange => false;
    public override bool PlayerUsesDuration => false;
    protected override EnemyPartsVisual.SkillPose EnemyPose => EnemyPartsVisual.SkillPose.Raise;
    protected override float DefaultEnemyWindup => 1.0f;
    protected override MagicCircleTextures.Style? CastCircle => MagicCircleTextures.Style.Beast;
    protected override Color SkillColor => color;

    [Header("=== 獣使いの笛 ===")]
    [Tooltip("呼ぶ動物（敵の Prefab。名前に 狼・猪・鴉 が入っている物を使う）")]
    public GameObject[] animalPrefabs;
    [Tooltip("敵が呼んだ動物が同時にいられる数")]
    public int maxSummoned = 6;
    [Tooltip("呼ぶ場所（使い手からの距離）")]
    public float spawnDistance = 1.6f;
    [Tooltip("敵：味方にする・強くする範囲")]
    public float radius = 5f;
    [Tooltip("Lv3：画面の中の敵の動物を味方にする秒数")]
    public float charmSeconds = 4f;
    [Tooltip("敵が使った時、周りの動物が強くなる時間（秒）")]
    public float buffDuration = 6f;
    [Tooltip("敵：受けるダメージを獣が代わりに受ける時間（秒）と探す距離")]
    public float guardDuration = 8f;
    public float guardRadius = 4.5f;
    public Color color = new Color(0.55f, 0.85f, 0.45f, 0.9f);
    // 以前の値（Prefab に残っていても使わない）
    [HideInInspector] public int callCount = 2;
    [HideInInspector] public float charmDuration = 5f;
    [HideInInspector] public GameObject petPrefab;
    [HideInInspector] public Sprite[] petSprites;
    [HideInInspector] public float petMaxHP = 120f;

    // ★ 2026-12-08 強すぎた：呼ぶ数 3〜4 → 2（Lv5 は 1 体＋群れの長で 2）。そばを離れない（Leash）・HP が毎秒減る（Drain）
    static readonly int[] Calls = { 2, 2, 2, 2, 1 };
    static readonly float[] Life = { 15f, 15f, 17f, 17f, 20f };
    static readonly float[] Drain = { 0.08f, 0.08f, 0.07f, 0.07f, 0.06f };   // HP の割合／秒（何も受けなければ 12.5／14.3／16.7 秒）
    public const float Leash = 2.6f;
    static int EnemyCalls(int level) => level >= 3 ? 3 : 2;   // 敵の獣使いは今まで通り（2〜3）
    static int I(int level) => Mathf.Clamp(level, 1, 5) - 1;

    readonly List<GameObject> summoned = new List<GameObject>();

    public override void CollectHighlights(List<Component> into)
    {
        if (currentLevel < 3) return;
        foreach (EnemyController e in Beasts.EnemyBeastsIn(CasterPosition, 20f))
            if (SkillEffects.OnScreen(e.transform.position)) into.Add(e);
    }
    public override float PreviewRadius => IsEnemyCast ? radius : 0f;

    protected override bool AIWantsToCast()
    {
        summoned.RemoveAll(g => g == null);
        return summoned.Count < maxSummoned;
    }

    // ─── ため：プレイヤーは魂の火が拍子を取り、音符の輪が 3 回広がる。敵は呼ぶ場所に小さな魔法陣（0.6 秒前）と範囲の円 ───
    Coroutine chargeFx;
    List<Vector3> enemySpots;
    SkillRangeMark enemyMark;
    protected override SkillCastFx.Charge BeginChargeFx(float duration)
    {
        SkillCastFx.Charge c = base.BeginChargeFx(duration);
        if (IsEnemyCast)
        {
            enemyMark = SkillFx.GroundRing(CasterPosition, radius, SkillFx.A(color, 0.9f), duration + 0.4f, CasterTransform);
            chargeFx = StartCoroutine(EnemyPreCircles(duration));
        }
        else chargeFx = StartCoroutine(WhistleBeat(duration));
        return c;
    }
    IEnumerator WhistleBeat(float duration)
    {
        PlayerSlimeVisual crystal = PlayerSlimeVisual.Current;
        float gap = duration / 3f;
        for (int i = 0; i < 3; i++)
        {
            if (crystal != null) crystal.Swell(0.6f);
            Vector3 p = CasterPosition + Vector3.up * 0.4f;
            SkillFx.Burst(p, 0.3f, 2.2f + i * 0.3f, SkillFx.A(color, 0.7f), 0.5f, null, "Effect", 10);
            SkillFx.Burst(p, 0.2f, 1.2f, SkillFx.A(Color.Lerp(color, Color.white, 0.5f), 0.5f), 0.3f, SkillFx.Glow, "Effect", 9);
            yield return new WaitForSeconds(gap);
        }
    }
    IEnumerator EnemyPreCircles(float duration)
    {
        int count = EnemyCalls(currentLevel);   // 敵は今まで通り少なめ（2〜3）
        enemySpots = new List<Vector3>();
        for (int i = 0; i < count; i++) enemySpots.Add(SpotAround(i, count));
        yield return new WaitForSeconds(Mathf.Max(0f, duration - 0.6f));
        foreach (Vector3 p in enemySpots) MagicCircleFx.Spawn(p, 1.1f, SkillFx.A(color, 0.8f), MagicCircleTextures.Style.Beast, 1.2f, unfold: 0.3f);
    }
    protected override void OnChargeCancelled()
    {
        if (chargeFx != null) StopCoroutine(chargeFx);
        if (enemyMark != null) enemyMark.Close();
    }

    protected override void OnActivate()
    {
        int i = I(currentLevel);
        if (IsEnemyCast) { StartCoroutine(EnemyCast(EnemyCalls(currentLevel))); return; }
        int count = Calls[i] + Engrave.ExtraSummons;   // 紋「増員」
        float life = Mathf.Min(Life[i], 1f / Drain[i] + 1f) * Engrave.SummonLingerMul;  // 紋「居残り」。HP が減り切るより少し長く
        HoldCooldown(life + 0.25f * count + 1.5f);       // 獣が全部帰ってから CT
        StartCoroutine(PlayerCast(count, life));
    }

    // 呼ぶ場所：使い手から spawnDistance、画面の中（上寄りの扇）
    Vector3 SpotAround(int i, int count)
    {
        float a = Mathf.Lerp(25f, 155f, count > 1 ? (float)i / (count - 1) : 0.5f) * Mathf.Deg2Rad;
        Vector3 p = CasterPosition + new Vector3(Mathf.Cos(a), Mathf.Sin(a) * 0.8f, 0f) * spawnDistance;
        if (!SkillEffects.OnScreen(p, -0.05f)) p = CasterPosition + Vector3.up * spawnDistance;
        return p;
    }

    GameObject PrefabOf(string key)
    {
        if (animalPrefabs == null) return null;
        foreach (GameObject g in animalPrefabs) if (g != null && g.name.Contains(key)) return g;
        return animalPrefabs.Length > 0 ? animalPrefabs[0] : null;
    }

    // ━━━ プレイヤーが使う ━━━
    IEnumerator PlayerCast(int count, float life)
    {
        SkillLevelData lv = LevelData;
        float dmg = lv != null ? CalculateDamage(lv) : 14f;
        Vector3 pos = CasterPosition;
        // Lv3：笛の音の輪に触れた画面の中の敵の動物が味方に
        if (currentLevel >= 3)
        {
            SkillFx.Burst(pos, 0.5f, 9f, SkillFx.A(color, 0.6f), 0.7f, null, "Effect", 10);
            foreach (EnemyController beast in Beasts.EnemyBeastsIn(pos, 20f))
            {
                if (!SkillEffects.OnScreen(beast.transform.position)) continue;
                SkillStatus.Of(beast).Charm(charmSeconds * (IsEnemyCast ? 1f : Engrave.DurationMul));
                SkillFx.Beam(pos + Vector3.up * 0.4f, beast.transform.position + Vector3.up * 0.3f, color, 0.3f, 0.18f);
                SkillParticles.Burst(beast.transform.position + Vector3.up * 0.3f, color, 10, 2f, 0.5f, 0.1f);
            }
        }
        string[] kinds = { "狼", "猪", "鴉" };
        for (int i = 0; i < count; i++)
        {
            if (!CasterAlive) yield break;
            Vector3 p = SpotAround(i, count + (currentLevel >= 5 ? 1 : 0));
            MagicCircleFx.Spawn(p, 1.1f, SkillFx.A(color, 0.85f), MagicCircleTextures.Style.Beast, 1.0f, unfold: 0.25f);
            GameObject prefab = PrefabOf(kinds[i % kinds.Length]);
            Tether(AllyBeast.Spawn(caster, prefab, p, dmg, life, color, 0.45f));
            yield return new WaitForSeconds(0.25f);
        }
        if (currentLevel >= 5 && CasterAlive)
        {
            // 群れの長：一回り大きな魔法陣 → 大きな魔狼がせり上がって遠吠え（AllyBeast が行う）
            Vector3 p = SpotAround(count, count + 1);
            MagicCircleFx.Spawn(p, 1.8f, SkillFx.A(color, 0.9f), MagicCircleTextures.Style.Beast, 1.4f, unfold: 0.3f);
            yield return new WaitForSeconds(0.2f);
            Tether(AllyBeast.Spawn(caster, PrefabOf("狼"), p, dmg, life, color, 0.6f, lord: true));
        }
    }

    void Tether(AllyBeast b)
    {
        if (b == null) return;
        b.leash = Leash;
        b.drainPerSecond = Drain[I(currentLevel)] / Engrave.SummonLingerMul;   // 紋「居残り」は減りも遅く
    }

    // ━━━ 敵が使う（効き目は今のまま）━━━
    IEnumerator EnemyCast(int count)
    {
        EnemyController self = caster is EnemySkillCaster ec ? ec.Enemy : null;
        if (self == null) yield break;
        if (enemyMark != null) { enemyMark.Close(); enemyMark = null; }
        Vector3 pos = CasterPosition;
        for (int i = 0; i < 3; i++) SkillFx.Burst(pos, 0.3f + i * 0.4f, radius * 2f, SkillFx.A(color, 0.7f - i * 0.15f), 0.6f + i * 0.15f);
        SkillParticles.Burst(pos + Vector3.up * 0.3f, color, 30, 4f, 0.7f, 0.14f);

        // 周りの動物を強くする（§1-10：光の筋。縁取り・昇る粒は SkillStatusVisual）
        foreach (EnemyController beast in Beasts.EnemyBeastsIn(pos, radius, self))
        {
            Vector3 bp = beast.transform.position;
            SkillFx.Beam(pos + Vector3.up * 0.4f, bp + Vector3.up * 0.3f, color, 0.35f, 0.2f);
            SkillStatus.Of(beast).Add(buffDuration, speed: 1.4f, power: 1.3f, color: color);
        }

        // 獣が代わりに受ける
        Transform me = self.transform;
        float gr = guardRadius;
        SkillStatus.Of(self).SetRedirect(damage =>
        {
            if (me == null) return false;
            EnemyController guard = null; float bd = gr;
            foreach (EnemyController b in Beasts.EnemyBeastsIn(me.position, gr, self))
            {
                float d = Vector2.Distance(me.position, b.transform.position);
                if (d < bd) { bd = d; guard = b; }
            }
            if (guard == null) return false;
            SkillFx.Beam(me.position + Vector3.up * 0.3f, guard.transform.position + Vector3.up * 0.3f, color, 0.25f, 0.2f);
            SkillParticles.Burst(guard.transform.position + Vector3.up * 0.3f, color, 8, 2f, 0.4f, 0.12f);
            guard.TakeDamage(damage);
            return true;
        }, guardDuration);
        MagicCircleFx.Spawn(me.position, 1.6f, SkillFx.A(color, 0.75f), MagicCircleTextures.Style.Beast, guardDuration, me);

        // 動物を呼ぶ（先に開いた小さな魔法陣の所へ）
        if (animalPrefabs == null || animalPrefabs.Length == 0) yield break;
        for (int i = 0; i < count; i++)
        {
            summoned.RemoveAll(g => g == null);
            if (summoned.Count >= maxSummoned || !CasterAlive) yield break;
            Vector3 p = enemySpots != null && i < enemySpots.Count ? enemySpots[i] : SpotAround(i, count);
            SkillParticles.Burst(p + Vector3.up * 0.2f, color, 16, 3f, 0.5f, 0.15f);
            GameObject prefab = animalPrefabs[Random.Range(0, animalPrefabs.Length)];
            if (prefab == null) continue;
            GameObject obj = Instantiate(prefab, p, Quaternion.identity);
            EnemyController e = obj.GetComponent<EnemyController>();
            if (e != null) { e.isSummoned = true; e.goldDrop = 0; }
            summoned.Add(obj);
            yield return new WaitForSeconds(0.2f);
        }
    }

    public override void Describe(List<(string label, string value)> o, SkillLevelData lv, int level)
    {
        int i = I(level);
        o.Add(("呼ぶ数", $"{Calls[i]}体{(level >= 5 ? "＋群れの長" : "")}（狼・猪・鴉）"));
        o.Add(("獣の1回の攻撃", lv != null ? $"{lv.baseDamage:0}＋攻撃×{lv.attackReferenceRate:0.##}" : "—"));
        o.Add(("残る", Sec(Life[i])));
        if (level >= 3) o.Add(("Lv3", $"画面の中の敵の動物を{Sec(charmSeconds)}味方に"));
        if (level >= 5) o.Add(("Lv5", "群れの長が現れた時、周りを1秒すくませる"));
        o.Add(("CT", "獣が全部帰ってから"));
    }
}
