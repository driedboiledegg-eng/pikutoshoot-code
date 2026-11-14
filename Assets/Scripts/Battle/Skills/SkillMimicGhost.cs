using UnityEngine;
using System.Collections;
using System.Collections.Generic;

// ★ 頭上の魂（2026-10-23。2026-11-14 作り直し → 同日、開発者の希望で前の出方に戻した）
//   スキルを使った時、そのスキルを持つ敵の姿を青く透ける魂として頭の上に大きめに出し、敵と同じ構え（スキルのモーション）をして、ゆっくり消える。
//   「結晶から玉がひゅっと出て、構えて、戻る」は寂しかったのでやめた。現れる瞬間は光の輪と青白い粒。名前の札などの文字は出さない（名前は頭上の文字で出る）
public class SkillMimicGhost : MonoBehaviour
{
    public static readonly Color GhostColor = new Color(0.55f, 0.88f, 1f, 0.85f);
    public static readonly Color GhostColorDefault = new Color(0.55f, 0.88f, 1f, 1f);
    const float GhostScale = 2.0f;       // ★ 2026-11-14 大きめ（前は 1.6）
    const float AutoScale = 1.5f;
    const float Height = 1.3f;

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

    // ★ そのスキルを使う敵の Prefab（無ければ null）。スキルを選んでいる時の右側の姿や、小さな鴉の絵にも使う
    public static GameObject OwnerPrefab(SkillData data)
    {
        if (data == null) return null;
        Prepare();
        return owners.TryGetValue(data, out GameObject prefab) ? prefab : null;
    }

    public static void Play(SkillData data, Vector3 casterPos, EnemyPartsVisual.SkillPose pose, float duration = 1.8f)
        => Play(data, null, pose, duration, false, GhostColorDefault, casterPos);

    // caster：結晶（プレイヤー。付いていく）　hold：ための長さ（魂は ため＋余韻 の間出る）　auto：自動のスキル（少し小さめ）
    public static void Play(SkillData data, Transform caster, EnemyPartsVisual.SkillPose pose, float hold, bool auto, Color color, Vector3? at = null)
    {
        if (data == null) return;
        Prepare();
        if (!owners.TryGetValue(data, out GameObject prefab) || prefab == null) return;

        Vector3 basePos = caster != null ? caster.position : (at ?? Vector3.zero);
        Vector3 pos = basePos + new Vector3(0f, Height, 0f);
        GameObject g = EnemyVisualClone.Create(prefab, pos);
        if (g == null) return;
        g.transform.localScale = Vector3.one * (auto ? AutoScale : GhostScale);
        // 現れる瞬間：光の輪が広がり、青白い光の粒が舞い上がる
        SkillFx.Burst(pos, 0.4f, 2.6f, new Color(GhostColor.r, GhostColor.g, GhostColor.b, 0.9f), 0.35f, SkillFx.Ring);
        SkillFx.Burst(pos, 0.6f, 2.2f, new Color(0.8f, 0.95f, 1f, 0.7f), 0.3f, SkillFx.Glow);
        SkillParticles.Burst(pos, GhostColor, 18, 2.6f, 0.6f, 0.1f);
        EnemyVisualClone.Tint(g, new Color(GhostColor.r, GhostColor.g, GhostColor.b, 0f));
        SkillMimicGhost ghost = g.AddComponent<SkillMimicGhost>();
        ghost.pose = pose;
        ghost.duration = Mathf.Max(1.8f, hold + 1.2f);
        ghost.caster = caster;
        ghost.offset = new Vector3(0f, Height, 0f);
    }

    // ★ 予告（ため）が延ばされた：魂も長く出る
    public static void ExtendHold(float seconds) { foreach (SkillMimicGhost g in FindObjectsOfType<SkillMimicGhost>()) g.duration += Mathf.Max(0f, seconds); }

    EnemyPartsVisual.SkillPose pose;
    float duration;
    Transform caster;
    Vector3 offset;
    void Start() => StartCoroutine(Run(pose));

    IEnumerator Run(EnemyPartsVisual.SkillPose pose)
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
            if (caster != null) basePos = caster.position + offset;
            // ふわっと現れて、ゆらゆら浮き、すうっと消える
            float a = k < 0.2f ? k / 0.2f : k > 0.7f ? 1f - (k - 0.7f) / 0.3f : 1f;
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
