using System.Collections.Generic;
using UnityEngine;

// （Chapter10Field.cs から分けた。Unity は MonoBehaviour のクラス名とファイル名が同じでないと Prefab に保存できない）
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
