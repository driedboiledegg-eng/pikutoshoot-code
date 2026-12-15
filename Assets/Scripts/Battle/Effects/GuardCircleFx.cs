using System.Collections.Generic;
using UnityEngine;

// ★ 2026-12-10 守り系の魔法陣（docs/MAGIC_CIRCLE_PLAN.md「守り＝はまる → 立つ」）
//   ① 一瞬で本来の大きさに出る（外の輪が白く光って出る。広がって現れない）
//   ② 模様・芯が順に「カチッ」とはまる（少し大きく出て一瞬で収まり、白く光る）
//   ③ 回らない（動かない＝固い）。少しだけ明るさが脈打つ
//   ④ 発動：縁が立ち上がる（輪が何枚も上へ昇って薄れる＝壁）→ 魔法陣は薄れて消える
//   地面に描く（"Shadow" の並び）。時間はふつうの時間
public class GuardCircleFx : MonoBehaviour
{
    Color color;
    float diameter, assemble, t;
    readonly List<SpriteRenderer> layers = new List<SpriteRenderer>();
    readonly float[] snapAt = { 0f, 0.45f, 0.85f };
    readonly bool[] snapped = new bool[3];
    readonly float[] snapK = { 1f, 1f, 1f };
    Transform follow; Vector3 offset;
    bool closing; float closeT, closeTime;
    int wallsLeft;
    string layer; int order;

    public static GuardCircleFx Spawn(Vector3 center, float diameter, Color color, MagicCircleTextures.Style style, float assemble,
                                      string layer = "Shadow", int order = 2)
    {
        GameObject g = new GameObject("GuardCircle_" + style);
        g.transform.position = new Vector3(center.x, center.y, 0f);
        GuardCircleFx fx = g.AddComponent<GuardCircleFx>();
        fx.color = color; fx.diameter = diameter; fx.assemble = Mathf.Max(0.05f, assemble); fx.layer = layer; fx.order = order;
        foreach (MagicCircleTextures.Layer l in new[] { MagicCircleTextures.Layer.Outer, MagicCircleTextures.Layer.Middle, MagicCircleTextures.Layer.Core })
            fx.layers.Add(SkillFx.Make("Layer", MagicCircleTextures.Get(style, l), g.transform.position, diameter, SkillFx.A(color, 0f), layer, order + fx.layers.Count, g.transform));
        return fx;
    }

    public void Follow(Transform target, Vector3 off) { follow = target; offset = off; }

    // 発動：縁が立ち上がって壁になり、魔法陣は薄れて消える
    public void RaiseWall(float seconds)
    {
        if (closing) return;
        Vector3 c = transform.position;
        for (int i = 0; i < 4; i++) StartWallRing(c, i * seconds * 0.18f, seconds);
        Close(seconds);
    }
    public void Close(float seconds) { if (closing) return; closing = true; closeT = 0f; closeTime = Mathf.Max(0.05f, seconds); }

    void StartWallRing(Vector3 c, float delay, float life) => StartCoroutine(WallRing(c, delay, life));
    System.Collections.IEnumerator WallRing(Vector3 c, float delay, float life)
    {
        wallsLeft++;
        for (float w = 0f; w < delay; w += Time.deltaTime) yield return null;
        SpriteRenderer r = SkillFx.Make("GuardWall", SkillFx.Ring, c, diameter, SkillFx.A(Color.white, 0.9f), "Effect", 2);
        r.transform.SetParent(null, true);
        for (float k = 0f; k < 1f && r != null; k += Time.deltaTime / life)
        {
            r.transform.position = c + Vector3.up * 0.7f * k;
            SkillFx.SetDiameter(r, diameter);
            r.transform.localScale = new Vector3(r.transform.localScale.x, r.transform.localScale.y * 0.5f, 1f);   // 地面に寝た輪のまま昇る
            r.color = SkillFx.A(Color.Lerp(Color.white, color, k), 0.85f * (1f - k));
            yield return null;
        }
        if (r != null) Destroy(r.gameObject);
        wallsLeft--;
    }

    void Update()
    {
        float dt = Time.deltaTime;
        t += dt;
        if (follow != null) transform.position = follow.position + offset;
        float close = closing ? Mathf.Clamp01((closeT += dt) / closeTime) : 0f;
        float fade = 1f - close;
        for (int i = 0; i < layers.Count; i++)
        {
            SpriteRenderer sr = layers[i];
            if (!snapped[i] && t >= assemble * snapAt[i])
            {
                snapped[i] = true; snapK[i] = 0f;
                // カチッ：白い光の輪が一瞬
                SkillFx.Burst(transform.position, diameter * (i == 0 ? 1f : 0.55f), diameter * (i == 0 ? 1.12f : 0.7f), SkillFx.A(Color.white, 0.8f), 0.12f, null, layer, order + 5);
            }
            if (!snapped[i]) { sr.color = SkillFx.A(color, 0f); continue; }
            snapK[i] = Mathf.Min(1f, snapK[i] + dt / 0.07f);
            float k = snapK[i];
            // 少し大きく出て一瞬で収まる（回らない）
            SkillFx.SetDiameter(sr, diameter * Mathf.Lerp(1.08f, 1f, k));
            sr.transform.localRotation = Quaternion.identity;
            float pulse = 0.9f + 0.1f * Mathf.Sin(t * 4f);
            sr.color = SkillFx.A(Color.Lerp(Color.white, color, k), color.a * pulse * fade);
        }
        // ★ 2026-12-15 立ち上がる輪が昇り終わるまで消さない（前は先に消えて、輪が止まったまま残っていた）
        if (closing && close >= 1f && wallsLeft <= 0) Destroy(gameObject);
    }
}
