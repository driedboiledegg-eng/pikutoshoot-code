using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// （Chapter11Field.cs から分けた。Unity は MonoBehaviour のクラス名とファイル名が同じでないと Prefab に保存できない）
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
