using UnityEngine;
using System.Collections;
using System.Collections.Generic;

// ★ 魔物使い：獣使いの笛（2026-11-01）。獣の呼び声・獣語り・身代わりの群れを1つにまとめた
//   （2・3章のボスに比べて魔物使いのスキルが多かったため）
//   敵が使う：森の動物（狐・猪・鴉・狼）を呼び、周りの動物を強くする。獣がいる間、受けるダメージを近くの獣が代わりに受ける
//   プレイヤーが使う：動物の仲間を呼び、周りの敵の動物をしばらく味方にする。仲間・味方にした獣・分身がいる間、
//                     受けるダメージをそれらが代わりに受ける
//   Lv3：呼ぶ数+1・代わりに受ける量 80%　Lv5：仲間が2倍長く残る・味方にする時間と身代わりの時間 +3秒
public class BeastLordSkill : SkillBase
{
    public override SkillChannel Channels => SkillChannel.Summon | SkillChannel.Damage | SkillChannel.Status;   // ★ 2026-11-13 紋の経路
    protected override bool StunCancelsWindup => true;   // ★ 2026-11-14 §1-6 予告の間にすくんだら取りやめ

    protected override SkillCastFx.Motif CastMotif => SkillCastFx.Motif.Summon;
    public override bool PlayerUsesRange => true;      // 強化の画面に「範囲」を出す
    public override bool PlayerUsesDuration => true;   // 強化の画面に「持続」を出す
    protected override EnemyPartsVisual.SkillPose EnemyPose => EnemyPartsVisual.SkillPose.Raise;
    protected override float DefaultEnemyWindup => 0.8f;
    protected override MagicCircleTextures.Style? CastCircle => MagicCircleTextures.Style.Beast;
    protected override Color SkillColor => color;

    [Header("=== 獣使いの笛 ===")]
    [Tooltip("呼ぶ動物（敵の Prefab）")]
    public GameObject[] animalPrefabs;
    [Tooltip("1回に呼ぶ数（Lv3で+1）")]
    public int callCount = 2;
    [Tooltip("敵が呼んだ動物が同時にいられる数")]
    public int maxSummoned = 6;
    [Tooltip("呼ぶ場所（使い手からの距離）")]
    public float spawnDistance = 1.8f;
    [Tooltip("味方にする・強くする範囲")]
    public float radius = 5f;
    [Tooltip("プレイヤーが使った時、敵の動物が味方になっている時間（秒）")]
    public float charmDuration = 5f;
    [Tooltip("敵が使った時、周りの動物が強くなる時間（秒）")]
    public float buffDuration = 6f;
    [Tooltip("受けるダメージを獣が代わりに受ける時間（秒）")]
    public float guardDuration = 8f;
    [Tooltip("代わりに受ける獣を探す距離")]
    public float guardRadius = 4.5f;

    [Tooltip("プレイヤーの仲間（PetBase の Prefab。動物の Prefab が無い時だけ使う）")]
    public GameObject petPrefab;
    public Sprite[] petSprites;
    public float petMaxHP = 120f;
    public Color color = new Color(0.55f, 0.85f, 0.45f, 0.9f);

    readonly List<GameObject> summoned = new List<GameObject>();

    // ★ 選んでいる間に白く点滅させる相手：範囲の中の、味方にできる獣
    public override void CollectHighlights(List<Component> into)
    {
        foreach (EnemyController e in Beasts.EnemyBeastsIn(CasterPosition, PreviewRadius)) into.Add(e);
    }

    public override float PreviewRadius => LeveledRadius(radius);

    protected override bool AIWantsToCast()
    {
        summoned.RemoveAll(g => g == null);
        return summoned.Count < maxSummoned;
    }

    protected override void OnActivate()
    {
        int count = callCount + (currentLevel >= 3 ? 1 : 0) + (IsEnemyCast ? 0 : Engrave.ExtraSummons);   // ★ 2026-11-13 紋「増員」
        StartCoroutine(IsEnemyCast ? EnemyCast(count) : PlayerCast(count));
    }

    Vector3 SpotAround(int i, int count)
    {
        float a = (Random.Range(0f, 360f) + 360f / count * i) * Mathf.Deg2Rad;
        return CasterPosition + new Vector3(Mathf.Cos(a), Mathf.Sin(a)) * spawnDistance;
    }

    // 呼ぶ場所に魔法陣が開き、そこから現れる
    IEnumerator Arrive(Vector3 p)
    {
        MagicCircleFx.Spawn(p, 1.4f, color, MagicCircleTextures.Style.Beast, 0.9f, unfold: 0.3f);
        SkillParticles.Gather(p + Vector3.up * 0.3f, color, 0.9f, 0.35f);
        yield return new WaitForSeconds(0.35f);
        SkillParticles.Burst(p + Vector3.up * 0.2f, color, 20, 3f, 0.5f, 0.15f);
        SkillParticles.Burst(p, new Color(0.6f, 0.5f, 0.35f, 0.7f), 12, 2f, 0.5f, 0.2f, -0.2f);
    }

    // 笛の音：柔らかい輪が広がる
    void Whistle(Vector3 pos, float r)
    {
        for (int i = 0; i < 3; i++)
            SkillFx.Burst(pos, 0.3f + i * 0.4f, r * 2f, SkillFx.A(color, 0.7f - i * 0.15f), 0.6f + i * 0.15f);
        SkillParticles.Burst(pos + Vector3.up * 0.3f, color, 30, 4f, 0.7f, 0.14f);
    }

    float Dur => (LevelData != null ? LevelData.durationMultiplier : 1f);
    float Range => LeveledRadius(radius);
    float Share => currentLevel >= 3 ? 0.8f : 1f;
    float GuardSeconds => (guardDuration + (currentLevel >= 5 ? 3f : 0f)) * Dur;
    float CharmSeconds => (charmDuration + (currentLevel >= 5 ? 3f : 0f)) * Dur;

    // ━━━ 敵が使う ━━━
    IEnumerator EnemyCast(int count)
    {
        EnemyController self = caster is EnemySkillCaster ec ? ec.Enemy : null;
        if (self == null) yield break;
        Vector3 pos = CasterPosition;
        Whistle(pos, Range);

        // 周りの動物を強くする
        foreach (EnemyController beast in Beasts.EnemyBeastsIn(pos, Range, self))
        {
            Vector3 bp = beast.transform.position;
            SkillFx.Beam(pos + Vector3.up * 0.4f, bp + Vector3.up * 0.3f, color, 0.35f, 0.2f);
            SkillStatus.Of(beast).Add(buffDuration * Dur, speed: 1.4f, power: 1.3f);
            EnemySkillEffect.Play(null, bp, "！", color);
        }

        // 獣が代わりに受ける
        Transform me = self.transform;
        float share = Share, gr = guardRadius;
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
            GuardFx(me.position, guard.transform.position);
            guard.TakeDamage(damage * share);
            return true;
        }, GuardSeconds);
        MagicCircleFx.Spawn(me.position, 1.6f, SkillFx.A(color, 0.75f), MagicCircleTextures.Style.Beast, GuardSeconds, me);

        // 動物を呼ぶ
        if (animalPrefabs == null || animalPrefabs.Length == 0) yield break;
        for (int i = 0; i < count; i++)
        {
            summoned.RemoveAll(g => g == null);
            if (summoned.Count >= maxSummoned || !CasterAlive) yield break;
            Vector3 p = SpotAround(i, count);
            yield return Arrive(p);
            GameObject prefab = animalPrefabs[Random.Range(0, animalPrefabs.Length)];
            if (prefab == null) continue;
            GameObject obj = Instantiate(prefab, p, Quaternion.identity);
            EnemyController e = obj.GetComponent<EnemyController>();
            if (e != null) { e.isSummoned = true; e.goldDrop = 0; }
            summoned.Add(obj);
            yield return new WaitForSeconds(0.15f);
        }
    }

    // ━━━ プレイヤーが使う ━━━
    IEnumerator PlayerCast(int count)
    {
        PlayerController self = caster is PlayerSkillCaster pc ? pc.Player : null;
        if (self == null) yield break;
        Vector3 pos = CasterPosition;
        Whistle(pos, Range);

        // 周りの敵の動物を味方にする
        float charm = CharmSeconds;
        foreach (EnemyController beast in Beasts.EnemyBeastsIn(pos, Range))
        {
            Vector3 bp = beast.transform.position;
            SkillFx.Beam(pos + Vector3.up * 0.4f, bp + Vector3.up * 0.3f, color, 0.35f, 0.2f);
            SkillStatus.Of(beast).Charm(charm);
            EnemySkillEffect.Play(null, bp, "♪", color);
            SkillParticles.Burst(bp + Vector3.up * 0.3f, color, 12, 2f, 0.5f, 0.12f);
        }

        // 仲間・味方にした獣・分身が代わりに受ける
        Transform me = self.transform;
        float share = Share, gr = guardRadius;
        SkillStatus.Of(self).SetRedirect(damage =>
        {
            if (me == null) return false;
            Component guard = FindPlayerGuard(me.position, gr);
            if (guard == null) return false;
            GuardFx(me.position, guard.transform.position);
            if (guard is AllyBeast ally) ally.TakeDamage(damage * share);
            else if (guard is EnemyController charmed) charmed.TakeDamage(damage * share);
            else if (guard is PetBase pet) pet.TakeDamage(damage * share);
            else if (guard is SkillDecoy decoy) decoy.Absorb();
            return true;
        }, GuardSeconds);
        MagicCircleFx.Spawn(me.position, 1.6f, SkillFx.A(color, 0.75f), MagicCircleTextures.Style.Beast, GuardSeconds, me);

        // 仲間を呼ぶ（敵の動物と同じ見た目・動き。AllyBeast）
        SkillLevelData lv = LevelData;
        float dmg = lv != null ? CalculateDamage(lv) : 20f;
        float life = 20f * Dur * (currentLevel >= 5 ? 2f : 1f);
        if (animalPrefabs != null && animalPrefabs.Length > 0)
        {
            for (int i = 0; i < count; i++)
            {
                if (!CasterAlive) yield break;
                Vector3 p = SpotAround(i, count);
                yield return Arrive(p);
                GameObject prefab = animalPrefabs[Random.Range(0, animalPrefabs.Length)];
                AllyBeast.Spawn(caster, prefab, p, dmg, life, color);
                yield return new WaitForSeconds(0.15f);
            }
            yield break;
        }
        if (petPrefab == null) yield break;
        for (int i = 0; i < count; i++)
        {
            if (!CasterAlive) yield break;
            Vector3 p = SpotAround(i, count);
            yield return Arrive(p);
            GameObject obj = Instantiate(petPrefab, p, Quaternion.identity);
            PetBase pet = obj.GetComponent<PetBase>();
            if (pet != null)
            {
                pet.attackDamage = dmg;
                pet.maxHP = petMaxHP * Dur;
                pet.isEnemyPet = false;
                if (currentLevel >= 5) pet.hpDecayRate *= 0.5f;
            }
            if (petSprites != null && petSprites.Length > 0)
            {
                SpriteRenderer sr = obj.GetComponentInChildren<SpriteRenderer>();
                Sprite s = petSprites[Random.Range(0, petSprites.Length)];
                if (sr != null && s != null) { sr.sprite = s; sr.color = new Color(0.85f, 1f, 0.85f, 1f); }
            }
            RallyGlow.Attach(obj.transform, 9999f, color, 1.1f);
            yield return new WaitForSeconds(0.15f);
        }
    }

    // 代わりに受ける相手：いちばん近い 仲間の獣 → 味方になっている敵の獣 → ペット → 分身
    static Component FindPlayerGuard(Vector3 pos, float r)
    {
        AllyBeast ally = AllyBeast.Nearest(pos, r);
        if (ally != null) return ally;
        EnemyController charmed = null; float cd = r;
        foreach (EnemyController b in Beasts.EnemyBeastsIn(pos, r))
        {
            if (!SkillStatus.Of(b).Charmed) continue;
            float d = Vector2.Distance(pos, b.transform.position);
            if (d < cd) { cd = d; charmed = b; }
        }
        if (charmed != null) return charmed;
        PetBase found = null; float fd = r;
        foreach (PetBase pet in FindObjectsOfType<PetBase>())
        {
            if (pet.isEnemyPet) continue;
            float d = Vector2.Distance(pos, pet.transform.position);
            if (d < fd) { fd = d; found = pet; }
        }
        SkillDecoy decoy = SkillDecoy.NearestPlayerSide(pos, fd);
        return decoy != null ? (Component)decoy : found;
    }

    void GuardFx(Vector3 from, Vector3 to)
    {
        SkillFx.Beam(from + Vector3.up * 0.3f, to + Vector3.up * 0.3f, color, 0.25f, 0.2f);
        SkillParticles.Burst(to + Vector3.up * 0.3f, color, 8, 2f, 0.4f, 0.12f);
    }

    public override void Describe(List<(string label, string value)> o, SkillLevelData lv, int level)
    {
        float dur = Dur(lv);
        o.Add(("呼ぶ数", $"{callCount + (level >= 3 ? 1 : 0)}体"));
        o.Add(("残る", Sec(20f * dur * (level >= 5 ? 2f : 1f))));
        o.Add(("範囲", $"半径{radius * Rng(lv):0.#}"));
        o.Add(("味方にする", Sec((charmDuration + (level >= 5 ? 3f : 0f)) * dur)));
        o.Add(("身代わり", Sec((guardDuration + (level >= 5 ? 3f : 0f)) * dur)));
        o.Add(("代わりに受ける量", level >= 3 ? "80%" : "100%"));
    }
}
