using UnityEngine;
using System.Collections.Generic;

// ★ 長押しを「今離したら」どこに当たるかを見せる（2026-10-23。離す時が分かりにくかったため）
//   ・近接武器：プレイヤーの周りに、薙ぎ払いが届く範囲の円。溜まる前は淡く、離して薙ぎ払える溜めになると明るく光り、範囲の中の敵に印
//   ・遠距離武器：満タン（光った）になると、射程の外でも撃つ相手（一番近い敵）に照準と、そこへの線
public class ReleaseRangePreview : MonoBehaviour
{
    static readonly Color MeleeColor = new Color(1f, 0.85f, 0.4f, 1f);
    static readonly Color RangedColor = new Color(1f, 0.6f, 0.3f, 1f);

    SpriteRenderer disk, ring, reticle, line;
    readonly List<SpriteRenderer> marks = new List<SpriteRenderer>();
    float time;

    void Start()
    {
        disk = SkillFx.Make("ReleaseDisk", SkillFx.Glow, transform.position, 1f, new Color(1f, 1f, 1f, 0f), "Effect", 0, null);
        ring = SkillFx.Make("ReleaseRing", SkillFx.Ring, transform.position, 1f, new Color(1f, 1f, 1f, 0f), "Effect", 1, null);
        reticle = SkillFx.Make("ReleaseReticle", SkillFx.Ring, transform.position, 0.9f, new Color(1f, 1f, 1f, 0f), "Effect", 6, null);
        line = SkillFx.Make("ReleaseLine", SkillFx.Glow, transform.position, 1f, new Color(1f, 1f, 1f, 0f), "Effect", 5, null);
    }

    void OnDestroy()
    {
        foreach (SpriteRenderer s in new[] { disk, ring, reticle, line }) if (s != null) Destroy(s.gameObject);
        foreach (SpriteRenderer m in marks) if (m != null) Destroy(m.gameObject);
    }

    void LateUpdate()
    {
        if (disk == null) return;
        time += Time.unscaledDeltaTime;
        float pulse = 0.5f + 0.5f * Mathf.Sin(time * 8f);

        float reach = 0f;
        bool holding = false, charged = false;
        WeaponBase ranged = null;
        foreach (WeaponBase w in GetComponentsInChildren<WeaponBase>())
        {
            if (w == null || !w.HasPlayerHold || !w.IsHoldInput) continue;
            if (w.IsMeleeOrbit)
            {
                holding = true;
                reach = Mathf.Max(reach, w.ReleaseReach);
                charged |= w.ReleaseCharged;
            }
            else if (w.IsReleaseShotReady && ranged == null) ranged = w;
        }

        // 近接：薙ぎ払いの円
        bool showMelee = holding && reach > 0f;
        disk.gameObject.SetActive(showMelee);
        ring.gameObject.SetActive(showMelee);
        int marked = 0;
        if (showMelee)
        {
            Vector3 c = transform.position;
            disk.transform.position = c;
            ring.transform.position = c;
            SkillFx.SetDiameter(disk, reach * 2.3f);
            SkillFx.SetDiameter(ring, reach * 2f * (charged ? 1f + 0.03f * pulse : 1f));
            disk.color = SkillFx.A(MeleeColor, charged ? 0.18f + 0.1f * pulse : 0.07f);
            ring.color = SkillFx.A(MeleeColor, charged ? 0.65f + 0.3f * pulse : 0.25f);
            if (charged)
                foreach (Collider2D hit in Physics2D.OverlapCircleAll(c, reach))
                {
                    EnemyController e = hit.GetComponentInParent<EnemyController>();
                    if (e == null || e.GetCurrentHP() <= 0f) continue;
                    Mark(marked++, e.transform.position, MeleeColor, pulse);
                }
        }
        for (int i = marked; i < marks.Count; i++) if (marks[i] != null) marks[i].gameObject.SetActive(false);

        // 遠距離：満タンなら、撃つ相手に照準と線
        GameObject target = ranged != null ? ranged.ReleaseShotTarget() : null;
        reticle.gameObject.SetActive(target != null);
        line.gameObject.SetActive(target != null);
        if (target != null)
        {
            Vector3 from = ranged.transform.position, to = target.transform.position;
            reticle.transform.position = to;
            SkillFx.SetDiameter(reticle, 0.9f + 0.15f * pulse);
            reticle.color = SkillFx.A(RangedColor, 0.7f + 0.3f * pulse);
            Vector3 d = to - from;
            line.transform.position = (from + to) * 0.5f;
            line.transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg);
            float native = line.sprite != null ? line.sprite.bounds.size.x : 1f;
            line.transform.localScale = new Vector3(d.magnitude / native, 0.12f / native, 1f);
            line.color = SkillFx.A(RangedColor, 0.35f + 0.25f * pulse);
        }
    }

    // 範囲の中の敵の足元に、小さな光の輪
    void Mark(int i, Vector3 pos, Color c, float pulse)
    {
        while (marks.Count <= i)
            marks.Add(SkillFx.Make("ReleaseMark", SkillFx.Ring, pos, 0.7f, new Color(1f, 1f, 1f, 0f), "Effect", 6, null));
        SpriteRenderer m = marks[i];
        m.gameObject.SetActive(true);
        m.transform.position = pos;
        SkillFx.SetDiameter(m, 0.7f + 0.12f * pulse);
        m.color = SkillFx.A(c, 0.8f);
    }
}
