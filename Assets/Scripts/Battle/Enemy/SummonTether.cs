using UnityEngine;

// ★ 2026-10-28：呼ばれた敵を、呼んだ敵につなぐ。呼んだ敵が倒れたら（消えたら）、いっしょに消える
//   （王子の分身が呼んだ弓・剣の分身など。倒した扱いにはしない）
public class SummonTether : MonoBehaviour
{
    EnemyController owner;

    public static void Bind(GameObject summoned, EnemyController owner)
    {
        if (summoned == null || owner == null) return;
        SummonTether t = summoned.GetComponent<SummonTether>();
        if (t == null) t = summoned.AddComponent<SummonTether>();
        t.owner = owner;
    }

    void Update()
    {
        if (owner != null && !owner.IsDeadNow) return;
        HitEffectManager.PlayKillEffect(transform.position);
        Destroy(gameObject);
    }
}
