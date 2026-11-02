using System.Collections.Generic;
using UnityEngine;

// ★ 10章（魔力の大陸）の仕組み（2026-11-02）：血を魔力に
//   ・払ったHP（PlayerController.PayHP）をこの戦いの間ためる。血魔の大剣・血唱の魔導書はそれで重くなる
//   ・血魔変換（常時）：払ったHPの20%がMPになる
//   ・日輪の大剣：払ったHPが熱としてたまり、満ちると周りを4秒焼く
//   ・敵の精霊：頭の上のMPの印はまだ無い。敵はいつも通りクールタイムでスキルを使う【仮】
public static class Chapter10Field
{
    static float paid, heat, bloodToManaUntil;
    static readonly Dictionary<int, int> shots = new Dictionary<int, int>();   // 武器ごとの撃った数（血唱の3発目）

    public static float Paid => paid;
    public static void KeepBloodToMana(float seconds) => bloodToManaUntil = Time.time + seconds;

    public static void OnPaid(PlayerController pc, float amount)
    {
        if (pc == null || amount <= 0f) return;
        paid += amount;
        heat += amount;
        if (Time.time < bloodToManaUntil)
        {
            pc.RecoverMPInstant(amount * 0.2f);
            SkillParticles.Burst(pc.transform.position + Vector3.up * 0.5f, new Color(0.4f, 0.6f, 1f, 0.9f), 3, 1.5f, 0.4f, 0.07f, -1f);
        }
    }

    // 一撃に足す分（血魔の大剣：いつも。血唱の魔導書：3発目だけ）
    public static float PaidBonus(PlayerController pc, WeaponData d, WeaponBase w)
    {
        if (d == null || pc == null) return 0f;
        if (d.everyThirdShot)
        {
            int id = w != null ? w.GetInstanceID() : 0;
            shots.TryGetValue(id, out int n);
            n++;
            shots[id] = n % 3;
            if (n % 3 != 0) return 0f;
            SkillFx.Burst(w != null ? w.transform.position : pc.transform.position, 0.3f, 1.6f, new Color(0.9f, 0.2f, 0.3f, 0.8f), 0.3f, SkillFx.Glow);
        }
        float bonus = Mathf.Min(paid, pc.MaxHP * 2f) * d.paidHpPowerRate;
        // 日輪の大剣：熱が満ちると周りを焼く
        if (d.solarHeatRatio > 0f && heat >= pc.MaxHP * d.solarHeatRatio)
        {
            heat = 0f;
            FieldZone.Spawn(new PlayerSkillCaster(pc), FieldZone.Kind.Lava, pc.transform.position, 2.2f, 4f, bonus * 0.25f + 10f, null, new Color(1f, 0.75f, 0.2f, 0.9f), pc.transform);
        }
        return bonus;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Reset() { paid = heat = bloodToManaUntil = 0f; shots.Clear(); }
}

// ★ 海王星・天王星の精霊：2人の命がつながっている（2026-11-02）
//   片方が倒れると、6秒後にもう片方が起こす（相方の Prefab をHP半分で出す）。近い時間に両方倒すと起こせない
public class LinkedLife : MonoBehaviour
{
    public GameObject partnerPrefab;
    public string partnerName;
    public float reviveAfter = 6f;
    EnemyController self;
    bool hooked;

    void Start()
    {
        self = GetComponent<EnemyController>();
        Chapter6Field.EnemyDied += OnDied;
        hooked = true;
    }

    void OnDestroy() { if (hooked) Chapter6Field.EnemyDied -= OnDied; }

    void OnDied(EnemyController e)
    {
        if (e == null || e == self || self == null || self.IsDeadNow) return;
        if (e.name.Replace("(Clone)", "").Trim() != partnerName) return;
        StartCoroutine(Revive(e.transform.position));
    }

    System.Collections.IEnumerator Revive(Vector3 at)
    {
        float t = 0f;
        while (t < reviveAfter)
        {
            t += 0.25f;
            if (self == null || self.IsDeadNow) yield break;
            if (t > reviveAfter - 2f) SkillParticles.Burst(at + Vector3.up * 0.3f, new Color(0.5f, 0.8f, 1f, 0.9f), 4, 1.5f, 0.4f, 0.08f);
            yield return new WaitForSeconds(0.25f);
        }
        if (self == null || self.IsDeadNow || partnerPrefab == null) yield break;
        GameObject g = Instantiate(partnerPrefab, at, Quaternion.identity);
        EnemyController ec = g.GetComponent<EnemyController>();
        if (ec != null) { ec.isSummoned = true; ec.PayHP(ec.maxHP * 0.5f); }
        SkillFx.Burst(at, 0.4f, 2.4f, new Color(0.5f, 0.8f, 1f, 0.8f), 0.5f, SkillFx.Glow);
    }
}
