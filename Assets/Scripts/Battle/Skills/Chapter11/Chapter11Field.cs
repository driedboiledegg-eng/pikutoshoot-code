using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
// ★ 11章（大戦跡地）の仕組み（2026-11-02）：起き上がる
//   ・RisesAgain が付いた敵（英霊）は、倒れると魂（Soul）が残り、riseAfter 秒後に一度だけ起き上がる（HPは半分）
//   ・魂はプレイヤーの武器（回る武器・弾）が触れると砕ける（起き上がらない）
//   ・宰相は、砕かれずに起き上がった魂の数だけ強くなる。三英傑もその数で強くなる（HeroPower）
//   ・鎮魂の鐘（RequiemBell）は魂を全部砕く。呪いの鐘楼（10ステージ）は鐘がある間すぐ起き上がる【仮：riseAfter を短くするだけ】
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
public static class Chapter11Field
{
    public static int SoulsCollected { get; private set; }
    public static int EnemiesDiedThisBattle { get; private set; }
    static bool hooked;
    static StageScrollManager scroll;

    public static float HeroPower => 1f + 0.05f * Mathf.Min(SoulsCollected, 20);

    static void Hook()
    {
        if (hooked) return;
        hooked = true;
        Chapter6Field.EnemyDied += OnDied;
    }

    static void OnDied(EnemyController e)
    {
        EnemiesDiedThisBattle++;
        if (e == null) return;
        RisesAgain r = e.GetComponent<RisesAgain>();
        if (r == null || r.used || r.prefab == null || e.isSummoned && !r.evenIfSummoned) return;
        Soul.Spawn(e.transform.position, r.prefab, RiseAfter(r.riseAfter), r.soulSprite);
    }

    public static void OnSoulRevived() => SoulsCollected++;

    // 呪いの鐘楼：壊す物（鐘）が残っている Wave の間は短い
    static float RiseAfter(float normal)
    {
        if (scroll == null) scroll = Object.FindObjectOfType<StageScrollManager>();
        WaveData w = scroll != null ? scroll.CurrentWave : null;
        if (w == null || w.soulRiseAfter <= 0f) return normal;
        foreach (GameObject o in GameObject.FindGameObjectsWithTag("Enemy")) if (o != null && o.GetComponent<ObjectiveTarget>() != null) return w.soulRiseAfter;
        return normal;
    }

    // 宰相の王笏：近くの魂を吸ってダメージが増える
    public static void SoulDrainHit(EnemyController enemy, float damage, WeaponElement element)
    {
        if (enemy == null) return;
        int n = 0;
        for (int i = Soul.all.Count - 1; i >= 0; i--)
        {
            Soul s = Soul.all[i];
            if (s == null || Vector2.Distance(s.transform.position, enemy.transform.position) > 3.5f) continue;
            s.Shatter(false);
            n++;
        }
        if (n == 0) return;
        enemy.TakeDamage(damage * 0.5f * n, 0f, true, element);
        SkillFx.Burst(enemy.transform.position, 0.3f, 1.6f + 0.3f * n, new Color(0.6f, 0.95f, 1f, 0.8f), 0.4f, SkillFx.Glow);
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Reset() { SoulsCollected = 0; EnemiesDiedThisBattle = 0; scroll = null; hooked = false; Hook(); }

    // 場面が始まった後でも必ず聞いているように
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void HookLate() => Hook();
}

// 倒れた英霊が残す魂
public class Soul : MonoBehaviour
{
    public static readonly List<Soul> all = new List<Soul>();
    GameObject prefab;
    float until;
    SpriteRenderer sr;
    bool done;

    public static void Spawn(Vector3 at, GameObject prefab, float seconds, Sprite sprite)
    {
        at.z = 0f;
        GameObject go = new GameObject("Soul");
        go.transform.position = at + Vector3.up * 0.3f;
        Soul s = go.AddComponent<Soul>();
        s.prefab = prefab; s.until = Time.time + seconds;
        s.sr = go.AddComponent<SpriteRenderer>();
        s.sr.sprite = sprite != null ? sprite : SkillFx.Glow;
        s.sr.color = new Color(0.6f, 0.95f, 1f, 0.9f);
        RenderLayers.Set(s.sr, "Effect"); s.sr.sortingOrder = 30;
        if (sprite == null) go.transform.localScale = Vector3.one * 0.5f;
        all.Add(s);
    }

    void Update()
    {
        if (done) return;
        transform.position += Vector3.up * Mathf.Sin(Time.time * 4f) * 0.003f;
        if (sr != null) sr.color = new Color(0.6f, 0.95f, 1f, 0.6f + 0.3f * Mathf.Sin(Time.time * 8f));
        if (Random.value < 0.3f) SkillParticles.Burst(transform.position, new Color(0.6f, 0.95f, 1f, 0.8f), 1, 0.8f, 0.4f, 0.06f, -0.5f);
        // プレイヤーの武器・弾が触れると砕ける
        WeaponSlotManager slots = WeaponSlotManager.Instance;
        if (slots != null)
            foreach (WeaponBase w in slots.ActiveWeapons)
                if (w != null && w.gameObject.activeInHierarchy && Vector2.Distance(w.transform.position, transform.position) < 0.5f) { Shatter(true); return; }
        foreach (WeaponProjectile p in WeaponProjectile.Active)
            if (p != null && !p.isEnemyProjectile && Vector2.Distance(p.transform.position, transform.position) < 0.4f) { Shatter(true); return; }
        if (Time.time >= until) Rise();
    }

    public void Shatter(bool byPlayer)
    {
        if (done) return;
        done = true;
        SkillParticles.Burst(transform.position, new Color(0.6f, 0.95f, 1f, 0.9f), 10, 2.5f, 0.4f, 0.08f);
        if (byPlayer) BattleEvents.RaisePlayerBlocked(transform.position);
        Destroy(gameObject);
    }

    void Rise()
    {
        done = true;
        if (prefab != null)
        {
            GameObject g = Instantiate(prefab, transform.position + Vector3.down * 0.3f, Quaternion.identity);
            EnemyController ec = g.GetComponent<EnemyController>();
            if (ec != null) { ec.isSummoned = true; ec.PayHP(ec.maxHP * 0.5f); }
            RisesAgain r = g.GetComponent<RisesAgain>();
            if (r != null) r.used = true;
            Chapter11Field.OnSoulRevived();
            SkillFx.Burst(transform.position, 0.3f, 2f, new Color(0.6f, 0.95f, 1f, 0.8f), 0.5f, SkillFx.Glow);
        }
        Destroy(gameObject);
    }

    void OnDestroy() => all.Remove(this);
}

// 起き上がる敵（英霊）に付ける
public class RisesAgain : MonoBehaviour
{
    public GameObject prefab;
    public float riseAfter = 3f;
    public Sprite soulSprite;
    public bool evenIfSummoned = false;
    [HideInInspector] public bool used;
}

// 三英傑：出た時に、宰相が集めた魂の数だけ強くなる
public class SoulPowered : MonoBehaviour
{
    void Start()
    {
        EnemyController e = GetComponent<EnemyController>();
        if (e == null) return;
        float p = Chapter11Field.HeroPower;
        if (p > 1f) { SkillStatus.Of(e).Add(9999f, power: p, damageTaken: 1f / p); SkillFx.Burst(transform.position, 0.4f, 2.4f, new Color(0.6f, 0.95f, 1f, 0.8f), 0.6f, SkillFx.Glow); }
    }
}
