using System.Collections;
using UnityEngine;

// ★ スキルの紋の、遅れて起きる効き目を動かす係（2026-11-13）。残響（0.4 秒後にもう一度）など
public class SkillEngraveFx : MonoBehaviour
{
    static SkillEngraveFx instance;
    static SkillEngraveFx Instance
    {
        get
        {
            if (instance == null)
            {
                GameObject g = new GameObject("SkillEngraveFx");
                instance = g.AddComponent<SkillEngraveFx>();
            }
            return instance;
        }
    }

    public static void Echo(Component target, float damage, float delay)
    {
        if (target == null || damage <= 0f) return;
        Instance.StartCoroutine(Instance.EchoRoutine(target, damage, delay));
    }

    IEnumerator EchoRoutine(Component target, float damage, float delay)
    {
        yield return new WaitForSeconds(delay);
        if (target == null) yield break;
        if (target is EnemyController e && e.IsDeadNow) yield break;
        Vector3 pos = target.transform.position;
        SkillFx.Burst(pos + Vector3.up * 0.3f, 0.2f, 1.2f, new Color(1f, 0.95f, 0.75f, 0.6f), 0.25f, SkillFx.Ring);
        // 紋の効き目は二重に掛けない（SkillEffects を通さず直接）
        if (target is EnemyController en) en.TakeDamage(damage);
        else if (target is PlayerController p) p.TakeDamage(damage);
    }
}
