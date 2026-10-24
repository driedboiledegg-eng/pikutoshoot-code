using UnityEngine;
using System.Collections;
using System.Collections.Generic;

// ★ スキルを使った時、そのスキルを持つ敵の姿を、青く透ける魂のように出して、敵と同じモーションで「真似る」（2026-10-23）
//   例：魔族の魔物使いの「獣の呼び声」→ プレイヤーの後ろに、青く透けた魔物使いが両手を掲げる
//   どの敵のスキルかは図鑑の情報（敵が使うスキル）から探す。持ち主のいないスキルは出さない
public class SkillMimicGhost : MonoBehaviour
{
    public static readonly Color GhostColor = new Color(0.45f, 0.78f, 1f, 0.55f);

    static Dictionary<SkillData, GameObject> owners;

    // 戦闘の始めに1回（最初のスキルで止まらないように）
    public static void Prepare()
    {
        if (owners != null) return;
        owners = new Dictionary<SkillData, GameObject>();
        EncyclopediaDatabase.Build();
        foreach (EncyclopediaDatabase.EnemyEntry e in EncyclopediaDatabase.Enemies)
        {
            if (e == null || e.prefab == null) continue;
            foreach (SkillData s in e.useSkills)
                if (s != null && !owners.ContainsKey(s)) owners[s] = e.prefab;
        }
    }

    public static void Play(SkillData data, Vector3 casterPos, EnemyPartsVisual.SkillPose pose, float duration = 1.4f)
    {
        if (data == null) return;
        Prepare();
        if (!owners.TryGetValue(data, out GameObject prefab) || prefab == null) return;

        // プレイヤーの少し後ろ（上）に、少し大きく
        Vector3 pos = casterPos + new Vector3(0f, 0.9f, 0f);
        GameObject g = EnemyVisualClone.Create(prefab, pos);
        if (g == null) return;
        g.transform.localScale = Vector3.one * 1.25f;
        EnemyVisualClone.Tint(g, new Color(GhostColor.r, GhostColor.g, GhostColor.b, 0f));
        SkillMimicGhost ghost = g.AddComponent<SkillMimicGhost>();   // 表示されてから（1フレーム後）Start で動き出す
        ghost.pose = pose;
        ghost.duration = duration;
    }

    EnemyPartsVisual.SkillPose pose;
    float duration;
    void Start() => StartCoroutine(Run(pose, duration));

    IEnumerator Run(EnemyPartsVisual.SkillPose pose, float duration)
    {
        yield return null;   // 部品が組み上がるのを待つ
        EnemyPartsVisual parts = GetComponent<EnemyPartsVisual>();
        if (parts != null && pose != EnemyPartsVisual.SkillPose.None)
            parts.PlaySkillPose(pose, duration, transform.position + Vector3.up * 3f);

        Vector3 basePos = transform.position;
        float t = 0f;
        while (t < duration)
        {
            t += Time.deltaTime;
            float k = t / duration;
            // ふわっと現れて、ゆらゆら浮き、すうっと消える
            float a = k < 0.2f ? k / 0.2f : k > 0.7f ? 1f - (k - 0.7f) / 0.3f : 1f;
            EnemyVisualClone.Tint(gameObject, new Color(GhostColor.r, GhostColor.g, GhostColor.b, GhostColor.a * a));
            transform.position = basePos + new Vector3(0f, 0.15f * k + Mathf.Sin(t * 5f) * 0.04f, 0f);
            yield return null;
        }
        Destroy(gameObject);
    }
}
