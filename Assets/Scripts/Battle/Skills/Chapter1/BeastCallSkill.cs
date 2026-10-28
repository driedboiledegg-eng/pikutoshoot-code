using UnityEngine;
using System.Collections;
using System.Collections.Generic;

// ★ 魔物使い：獣の呼び声（2026-10-22）
//   敵が使う：森の動物（狐・猪・鴉・狼）を呼ぶ。呼んだ敵はWaveの撃破数・奪取・お金に数えない
//   プレイヤーが使う：動物の仲間を呼ぶ（以前のペット召喚の後継。しばらく一緒に戦って消える）
//   Lv3：+1体　Lv5：仲間（プレイヤー）は2倍長く残る
public class BeastCallSkill : SkillBase
{
    protected override SkillCastFx.Motif CastMotif => SkillCastFx.Motif.Summon;   // ★ 2026-10-28 ための演出
    public override bool PlayerUsesDuration => true;   // 強化の画面に「持続」を出す
    protected override EnemyPartsVisual.SkillPose EnemyPose => EnemyPartsVisual.SkillPose.Raise;
    protected override float DefaultEnemyWindup => 0.8f;
    protected override MagicCircleTextures.Style? CastCircle => MagicCircleTextures.Style.Beast;
    protected override Color SkillColor => color;

    [Header("=== 獣の呼び声 ===")]
    [Tooltip("敵が呼ぶ動物（敵の Prefab）")]
    public GameObject[] animalPrefabs;
    [Tooltip("1回に呼ぶ数（Lv3で+1）")]
    public int callCount = 2;
    [Tooltip("敵が呼んだ動物が同時にいられる数")]
    public int maxSummoned = 6;
    [Tooltip("呼ぶ場所（使い手からの距離）")]
    public float spawnDistance = 1.8f;

    [Tooltip("プレイヤーの仲間（PetBase の Prefab。見た目は下の動物の絵に差し替える）")]
    public GameObject petPrefab;
    [Tooltip("プレイヤーの仲間の見た目（動物の組み上げた姿）")]
    public Sprite[] petSprites;
    [Tooltip("仲間の最大HP（自然に減って、約20秒で消える）")]
    public float petMaxHP = 120f;
    public Color color = new Color(0.55f, 0.85f, 0.45f, 0.9f);

    readonly List<GameObject> summoned = new List<GameObject>();

    protected override bool AIWantsToCast()
    {
        summoned.RemoveAll(g => g == null);
        return summoned.Count < maxSummoned;
    }

    protected override void OnActivate()
    {
        int count = callCount + (currentLevel >= 3 ? 1 : 0);
        StartCoroutine(IsEnemyCast ? CallAnimals(count) : CallPets(count));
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

    IEnumerator CallAnimals(int count)
    {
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
            if (e != null)
            {
                e.isSummoned = true;
                e.goldDrop = 0;
            }
            summoned.Add(obj);
            yield return new WaitForSeconds(0.15f);
        }
    }

    // ★ 2026-10-23：プレイヤーの仲間は、敵の動物と同じ見た目・動き（足・羽の動き、速さ）で作る（AllyBeast）。
    //   以前のペット召喚（狼の Prefab の絵を差し替えただけ）は、敵の動物の Prefab が無い時だけ使う
    IEnumerator CallPets(int count)
    {
        if (animalPrefabs != null && animalPrefabs.Length > 0)
        {
            SkillLevelData lvA = LevelData;
            float dmg = lvA != null ? CalculateDamage(lvA) : 20f;
            float life = 20f * (lvA != null ? lvA.durationMultiplier : 1f) * (currentLevel >= 5 ? 2f : 1f);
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
        SkillLevelData lv = LevelData;
        float damage = lv != null ? CalculateDamage(lv) : 20f;
        float hp = petMaxHP * (lv != null ? lv.durationMultiplier : 1f);
        for (int i = 0; i < count; i++)
        {
            if (!CasterAlive) yield break;
            Vector3 p = SpotAround(i, count);
            yield return Arrive(p);
            GameObject obj = Instantiate(petPrefab, p, Quaternion.identity);
            PetBase pet = obj.GetComponent<PetBase>();
            if (pet != null)
            {
                pet.attackDamage = damage;
                pet.maxHP = hp;
                pet.isEnemyPet = false;
                if (currentLevel >= 5) pet.hpDecayRate *= 0.5f;
            }
            // 見た目を動物に差し替え、少し明るい緑の縁で味方と分かるようにする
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

    public override void Describe(List<(string label, string value)> o, SkillLevelData lv, int level)
    {
        o.Add(("呼ぶ数", $"{callCount + (level >= 3 ? 1 : 0)}体"));
        o.Add(("残る", Sec(20f * Dur(lv) * (level >= 5 ? 2f : 1f))));
    }
}
