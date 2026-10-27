using UnityEngine;
using System.Collections;
using System.Collections.Generic;

// ★ スキルを使った時、そのスキルを持つ敵の姿を、青く透ける魂のように出して、敵と同じモーションで「真似る」（2026-10-23）
//   例：魔族の魔物使いの「獣の呼び声」→ プレイヤーの後ろに、青く透けた魔物使いが両手を掲げる
//   どの敵のスキルかは図鑑の情報（敵が使うスキル）から探す。持ち主のいないスキルは出さない
public class SkillMimicGhost : MonoBehaviour
{
    public static readonly Color GhostColor = new Color(0.55f, 0.88f, 1f, 0.85f);   // ★ 2026-10-23：もっと目立つように（以前は 0.45,0.78,1 / 0.55）
    const float GhostScale = 1.6f;   // 以前は 1.25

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

    // ★ 2026-10-26：そのスキルを使う敵の Prefab（無ければ null）。スキルを選んでいる時、右側に姿を出すのに使う
    public static GameObject OwnerPrefab(SkillData data)
    {
        if (data == null) return null;
        Prepare();
        return owners.TryGetValue(data, out GameObject prefab) ? prefab : null;
    }

    public static void Play(SkillData data, Vector3 casterPos, EnemyPartsVisual.SkillPose pose, float duration = 1.8f)
    {
        if (data == null) return;
        Prepare();
        if (!owners.TryGetValue(data, out GameObject prefab) || prefab == null) return;

        // プレイヤーの少し後ろ（上）に、少し大きく
        Vector3 pos = casterPos + new Vector3(0f, 1.1f, 0f);
        GameObject g = EnemyVisualClone.Create(prefab, pos);
        if (g == null) return;
        g.transform.localScale = Vector3.one * GhostScale;
        // 現れる瞬間：光の輪が広がり、青白い光の粒が舞い上がる
        SkillFx.Burst(pos, 0.4f, 2.6f, new Color(GhostColor.r, GhostColor.g, GhostColor.b, 0.9f), 0.35f, SkillFx.Ring);
        SkillFx.Burst(pos, 0.6f, 2.2f, new Color(0.8f, 0.95f, 1f, 0.7f), 0.3f, SkillFx.Glow);
        SkillParticles.Burst(pos, GhostColor, 18, 2.6f, 0.6f, 0.1f);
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

        // 後ろの光（体の周りの青白いもや）。脈打って、体の形が背景から浮き上がるように
        SpriteRenderer aura = SkillFx.Make("GhostAura", SkillFx.Glow, transform.position, 2.4f,
            new Color(GhostColor.r, GhostColor.g, GhostColor.b, 0f), "Effect", -5, null);
        float particleTimer = 0f;

        Vector3 basePos = transform.position;
        float t = 0f;
        while (t < duration)
        {
            t += Time.deltaTime;
            float k = t / duration;
            // ふわっと現れて、ゆらゆら浮き、すうっと消える
            float a = k < 0.2f ? k / 0.2f : k > 0.7f ? 1f - (k - 0.7f) / 0.3f : 1f;
            // 体は明るく脈打つ（白に寄る瞬間がある）
            float pulse = 0.5f + 0.5f * Mathf.Sin(t * 9f);
            Color body = Color.Lerp(GhostColor, new Color(0.9f, 0.98f, 1f, GhostColor.a), 0.25f * pulse);
            EnemyVisualClone.Tint(gameObject, new Color(body.r, body.g, body.b, GhostColor.a * a));
            transform.position = basePos + new Vector3(0f, 0.15f * k + Mathf.Sin(t * 5f) * 0.04f, 0f);
            if (aura != null)
            {
                aura.transform.position = transform.position + new Vector3(0f, 0.4f, 0f);
                SkillFx.SetDiameter(aura, 2.4f + 0.3f * pulse);
                aura.color = new Color(GhostColor.r, GhostColor.g, GhostColor.b, 0.45f * a);
            }
            // 体から光の粒が立ちのぼる
            particleTimer -= Time.deltaTime;
            if (particleTimer <= 0f && a > 0.3f)
            {
                particleTimer = 0.15f;
                SkillParticles.Burst(transform.position + new Vector3(Random.Range(-0.4f, 0.4f), Random.Range(0f, 0.8f), 0f),
                    GhostColor, 2, 0.8f, 0.6f, 0.07f);
            }
            yield return null;
        }
        if (aura != null) Destroy(aura.gameObject);
        Destroy(gameObject);
    }
}
