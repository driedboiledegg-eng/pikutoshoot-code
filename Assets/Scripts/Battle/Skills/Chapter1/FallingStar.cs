using UnityEngine;
using System.Collections;
using System.Collections.Generic;

// ★ 2026-11-14 上から降ってくる星（docs/CHAPTER1_SKILL_REDESIGN.md §2-3・§4-2 星降り）
//   落ちる先は「落ちる瞬間の相手の位置」（相手を追いかけるので外れない）。相手がいなければ決めた場所へ。
//   流れ：落ちる warn 秒前に落ちる所に光の丸 → 星が斜めに尾を引いて落ちる（fallTime）→ 着いて白く光る → 火 → 揺れ → 範囲の相手にダメージ（＋ひるみ）
public class FallingStar : MonoBehaviour
{
    ISkillCaster owner;
    Component target;
    Vector3 spot;
    float radius, damage, stun, warn, fallTime, size, delay, t;
    bool big, launched, landed;
    Color color;
    SpriteRenderer star, mark, tail;
    System.Action<Vector3> onLand;

    // delay：落ち始めるまで待つ　warn：落ちる所の光を出してから着くまで　fallTime：落ちる時間（warn 以下）
    public static FallingStar Drop(ISkillCaster owner, Component target, Vector3 fallback, float radius, float damage, float stun,
                                   bool big, float delay, Color color, float warn = 0.45f, float fallTime = 0.35f, System.Action<Vector3> onLand = null)
    {
        GameObject g = new GameObject(big ? "BigStar_Auto" : "SmallStar_Auto");
        FallingStar f = g.AddComponent<FallingStar>();
        f.owner = owner; f.target = target; f.spot = fallback; f.radius = radius; f.damage = damage; f.stun = stun;
        f.big = big; f.delay = delay; f.color = color; f.warn = warn; f.fallTime = Mathf.Min(fallTime, warn);
        f.size = big ? 0.7f : 0.3f;
        f.onLand = onLand;
        return f;
    }

    Vector3 Spot
    {
        get
        {
            if (target != null && (!(target is EnemyController e) || !e.IsDeadNow)) spot = target.transform.position;
            return spot;
        }
    }

    void Update()
    {
        t += Time.deltaTime;
        if (landed) return;
        if (t < delay) return;
        float k = t - delay;   // 0 → warn で着く
        Vector3 p = Spot;
        if (mark == null)
        {
            mark = SkillFx.Make("Mark", SkillFx.Glow, p, radius * 2f, SkillFx.A(color, 0f), "Shadow", 4);
            if (big) SkillFx.Burst(p, radius * 0.5f, radius * 2.6f, SkillFx.A(color, 0.7f), warn, null, "Shadow", 5);
        }
        mark.transform.position = p;
        float mk = Mathf.Clamp01(k / warn);
        mark.color = SkillFx.A(color, (big ? 0.5f : 0.35f) * mk * (mk > 0.7f ? (Mathf.Sin(t * 40f) > 0f ? 1f : 0.6f) : 1f));
        SkillFx.SetDiameter(mark, radius * 2f * (0.6f + 0.4f * mk));

        float fk = (k - (warn - fallTime)) / fallTime;   // 0 → 1 で落ちる
        if (fk < 0f) return;
        if (star == null)
        {
            star = SkillFx.Make("Star", SkillFx.Glow, p, size, Color.Lerp(color, Color.white, 0.5f), "Effect", 14);
            tail = SkillFx.Make("Tail", SkillFx.Glow, p, size, SkillFx.A(color, 0.7f), "Effect", 13);
        }
        Vector3 from = p + new Vector3(2.2f, 5.5f, 0f) * (big ? 1.3f : 1f);
        float e = fk * fk;
        Vector3 pos = Vector3.Lerp(from, p, e);
        star.transform.position = pos;
        SkillFx.SetDiameter(star, size * (0.9f + 0.2f * Mathf.Sin(t * 50f)));
        // 尾：星から後ろへ伸びる光
        Vector3 d = from - p;
        float len = (big ? 1.6f : 0.9f) * (0.4f + 0.6f * Mathf.Clamp01(fk * 2f));
        tail.transform.position = pos + d.normalized * len * 0.5f;
        tail.transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg);
        float native = Mathf.Max(0.001f, tail.sprite.bounds.size.x);
        tail.transform.localScale = new Vector3(len / native, size * 0.8f / native, 1f);
        if (Random.value < (big ? 0.9f : 0.5f)) SkillParticles.Burst(pos, color, 1, 0.5f, 0.3f, size * 0.35f);
        if (fk >= 1f) Land(p);
    }

    void Land(Vector3 p)
    {
        landed = true;
        if (star != null) Destroy(star.gameObject);
        if (tail != null) Destroy(tail.gameObject);
        if (mark != null) Destroy(mark.gameObject);
        bool hitPlayer = false;
        // ★ 2026-11-14 追っていた相手には必ず当てる（「落ちる瞬間の位置に落ちる＝外れない」。当たり判定の輪に頼らない）。周りの相手にも半径で当てる
        List<Component> hits = SkillEffects.OpponentsIn(owner, p, radius);
        if (target != null && !(target is EnemyController te && te.IsDeadNow) && !hits.Contains(target)
            && Vector2.Distance(SkillEffects.PosOf(target), p) <= radius + 0.5f) hits.Add(target);
        foreach (Component c in hits)
        {
            SkillEffects.Damage(owner, c, damage);
            if (stun > 0f) SkillEffects.Stun(owner, c, stun);
            if (c is PlayerController) hitPlayer = true;
        }
        // 着いて白く光る → 火 → 揺れ
        SkillFx.Burst(p, radius * 0.6f, radius * (big ? 3.2f : 2.2f), SkillFx.A(Color.white, 0.9f), 0.18f, SkillFx.Glow, "Effect", 12);
        SkillFx.Burst(p, radius * 0.5f, radius * (big ? 3.6f : 2.4f), SkillFx.A(color, 0.85f), big ? 0.5f : 0.35f, null, "Effect", 11);
        Color fire = new Color(1f, 0.55f, 0.2f, 0.95f);
        SkillFx.Burst(p + Vector3.up * 0.2f, radius * 0.5f, radius * (big ? 1.6f : 0.9f), fire, big ? 0.5f : 0.3f, SkillFx.Glow, "Effect", 11);
        SkillParticles.Burst(p, fire, big ? 36 : 12, big ? 5f : 2.5f, 0.6f, big ? 0.2f : 0.12f, -0.3f);
        if (big)
        {
            // 火柱
            SkillFx.Beam(p, p + Vector3.up * 2.4f, SkillFx.A(fire, 0.85f), 0.4f, radius * 1.2f);
            SkillFx.Beam(p, p + Vector3.up * 1.6f, SkillFx.A(Color.white, 0.8f), 0.25f, radius * 0.5f);
            CameraShake.Shake(hitPlayer ? 0.2f : 0.22f, 0.3f);
        }
        else CameraShake.Shake(hitPlayer ? 0.1f : 0.05f, 0.12f);
        onLand?.Invoke(p);
        Destroy(gameObject, 0.1f);
    }

    void OnDestroy()
    {
        if (star != null) Destroy(star.gameObject);
        if (tail != null) Destroy(tail.gameObject);
        if (mark != null) Destroy(mark.gameObject);
    }
}
