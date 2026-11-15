using UnityEngine;
using System.Collections;
using System.Collections.Generic;

// ★ 2026-11-14 上から降ってくる星（docs/CHAPTER1_SKILL_REDESIGN.md §2-3・§4-2 星降り）
//   落ちる先は「落ちる瞬間の相手の位置」（相手を追いかけるので外れない）。相手がいなければ決めた場所へ。
//   流れ（2026-11-14 分かりやすく作り直し）：
//     ① 落ちる所に「狙いの輪」：大きな輪が落ちる所へ縮んで閉じていく＋真ん中の点。着く直前は速く点滅
//     ② 星が高い所から尾を引いて落ちる。白い芯＋色の光で大きく、通った道に残像を残す。足元には影が広がって濃くなる（何かが落ちてくる合図）
//     ③ 着いて白く光り、星形に光の筋が散る → 火 → 揺れ → 範囲の相手にダメージ（＋ひるみ）。地面に焦げ跡の光が少し残る
public class FallingStar : MonoBehaviour
{
    ISkillCaster owner;
    Component target;
    Vector3 spot;
    float radius, damage, stun, warn, fallTime, size, delay, t;
    bool big, landed;
    Color color;
    SpriteRenderer star, core, mark, ring, dot, shadow, tail;
    Vector3 lastGhost;
    System.Action<Vector3> onLand;

    // delay：落ち始めるまで待つ　warn：落ちる所の輪を出してから着くまで　fallTime：落ちる時間（warn 以下）
    public static FallingStar Drop(ISkillCaster owner, Component target, Vector3 fallback, float radius, float damage, float stun,
                                   bool big, float delay, Color color, float warn = 0.6f, float fallTime = 0.45f, System.Action<Vector3> onLand = null)
    {
        GameObject g = new GameObject(big ? "BigStar_Auto" : "SmallStar_Auto");
        FallingStar f = g.AddComponent<FallingStar>();
        f.owner = owner; f.target = target; f.spot = fallback; f.radius = radius; f.damage = damage; f.stun = stun;
        f.big = big; f.delay = delay; f.color = color; f.warn = warn; f.fallTime = Mathf.Min(fallTime, warn);
        f.size = big ? 1.0f : 0.45f;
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
        float mk = Mathf.Clamp01(k / warn);

        // ① 狙いの輪：大きく出て、落ちる所の大きさまで縮む。中身の光は徐々に濃く、真ん中に点。直前は速い点滅
        if (mark == null)
        {
            mark = SkillFx.Make("Mark", SkillFx.Glow, p, radius * 2f, SkillFx.A(color, 0f), "Shadow", 4);
            ring = SkillFx.Make("Ring", SkillFx.Ring, p, radius * 2f, SkillFx.A(color, 0f), "Shadow", 5);
            dot = SkillFx.Make("Dot", SkillFx.Glow, p, radius * 0.45f, SkillFx.A(Color.white, 0f), "Shadow", 6);
            shadow = SkillFx.Make("Shadow", SkillFx.Glow, p, 0.1f, new Color(0f, 0f, 0f, 0f), "Shadow", 3);
            if (big) SkillFx.Burst(p, radius * 0.5f, radius * 3.2f, SkillFx.A(color, 0.8f), 0.3f, null, "Shadow", 5);
        }
        mark.transform.position = p; ring.transform.position = p; dot.transform.position = p; shadow.transform.position = p;
        float blink = mk > 0.7f ? (Mathf.Sin(t * 45f) > 0f ? 1f : 0.45f) : 1f;
        float shrink = 1f - Mathf.Pow(1f - mk, 2f);   // 速く縮んでから、ゆっくり合う
        SkillFx.SetDiameter(ring, radius * 2f * Mathf.Lerp(big ? 2.6f : 2.2f, 1f, shrink));
        ring.color = SkillFx.A(color, (0.55f + 0.45f * mk) * blink);
        SkillFx.SetDiameter(mark, radius * 2f);
        mark.color = SkillFx.A(color, (big ? 0.45f : 0.3f) * mk * blink);
        SkillFx.SetDiameter(dot, radius * (0.3f + 0.15f * Mathf.Sin(t * 12f)));
        dot.color = SkillFx.A(Color.white, 0.8f * Mathf.Clamp01(mk * 1.5f) * blink);

        // ② 落ちる
        float fk = (k - (warn - fallTime)) / fallTime;   // 0 → 1 で落ちる
        if (fk < 0f) return;
        if (star == null)
        {
            star = SkillFx.Make("Star", SkillFx.Glow, p, size, SkillFx.A(color, 0.95f), "Effect", 13);
            core = SkillFx.Make("Core", SkillFx.Glow, p, size * 0.5f, Color.white, "Effect", 14);
            tail = SkillFx.Make("Tail", SkillFx.Glow, p, size, SkillFx.A(color, 0.75f), "Effect", 12);
            lastGhost = p + new Vector3(99f, 99f, 0f);
        }
        Vector3 from = p + new Vector3(1.8f, 7f, 0f) * (big ? 1.25f : 1f);
        float e = fk * fk * (0.6f + 0.4f * fk);   // 落ちるほど速く
        Vector3 pos = Vector3.Lerp(from, p, e);
        star.transform.position = pos; core.transform.position = pos;
        float flicker = 0.9f + 0.15f * Mathf.Sin(t * 50f);
        SkillFx.SetDiameter(star, size * flicker * (1f + 0.4f * fk));   // 近づくほど大きく見える
        SkillFx.SetDiameter(core, size * 0.5f * flicker * (1f + 0.4f * fk));
        // 尾：星から後ろへ伸びる光
        Vector3 d = from - p;
        float len = (big ? 2.4f : 1.4f) * (0.4f + 0.6f * Mathf.Clamp01(fk * 2f));
        tail.transform.position = pos + d.normalized * len * 0.5f;
        tail.transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg);
        float native = Mathf.Max(0.001f, tail.sprite.bounds.size.x);
        tail.transform.localScale = new Vector3(len / native, size * 0.7f / native, 1f);
        // 通った道に残像（星の大きさの 0.6 倍ごとに 1 つ）
        if (Vector3.Distance(pos, lastGhost) > size * 0.6f)
        {
            SkillFx.Afterimage(star, 0.45f, big ? 0.35f : 0.25f, color, -2);
            lastGhost = pos;
        }
        if (Random.value < (big ? 0.9f : 0.6f)) SkillParticles.Burst(pos, Color.Lerp(color, Color.white, 0.5f), 1, 0.6f, 0.35f, size * 0.3f);
        // 足元の影：近づくほど広がって濃くなる
        SkillFx.SetDiameter(shadow, radius * 2f * Mathf.Lerp(0.3f, 0.9f, fk));
        shadow.color = new Color(0f, 0f, 0f, 0.45f * fk);
        if (fk >= 1f) Land(p);
    }

    void Land(Vector3 p)
    {
        landed = true;
        if (star != null) Destroy(star.gameObject);
        if (core != null) Destroy(core.gameObject);
        if (tail != null) Destroy(tail.gameObject);
        if (mark != null) Destroy(mark.gameObject);
        if (ring != null) Destroy(ring.gameObject);
        if (dot != null) Destroy(dot.gameObject);
        if (shadow != null) Destroy(shadow.gameObject);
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
        // ③ 着いて白く光る → 星形に光の筋 → 火 → 揺れ。地面に焦げ跡の光
        SkillFx.Burst(p, radius * 0.6f, radius * (big ? 3.4f : 2.4f), SkillFx.A(Color.white, 0.95f), 0.18f, SkillFx.Glow, "Effect", 12);
        SkillFx.Burst(p, radius * 0.5f, radius * (big ? 3.8f : 2.6f), SkillFx.A(color, 0.9f), big ? 0.5f : 0.35f, null, "Effect", 11);
        int rays = big ? 8 : 5;
        float rayLen = radius * (big ? 2.2f : 1.5f);
        for (int i = 0; i < rays; i++)
        {
            float a = (90f + 360f * i / rays) * Mathf.Deg2Rad;
            Vector3 dir = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f);
            SkillFx.Beam(p, p + dir * rayLen, SkillFx.A(Color.Lerp(color, Color.white, 0.6f), 0.9f), big ? 0.3f : 0.22f, big ? 0.2f : 0.12f);
        }
        Color fire = new Color(1f, 0.55f, 0.2f, 0.95f);
        SkillFx.Burst(p + Vector3.up * 0.2f, radius * 0.5f, radius * (big ? 1.6f : 0.9f), fire, big ? 0.5f : 0.3f, SkillFx.Glow, "Effect", 11);
        SkillParticles.Burst(p, fire, big ? 36 : 14, big ? 5f : 2.8f, 0.6f, big ? 0.2f : 0.12f, -0.3f);
        SkillParticles.Burst(p, Color.Lerp(color, Color.white, 0.5f), big ? 16 : 6, big ? 3f : 2f, 0.45f, 0.1f);
        SkillFx.Burst(p, radius * 1.6f, radius * 1.4f, SkillFx.A(color, 0.5f), big ? 0.9f : 0.6f, SkillFx.Glow, "Shadow", 4);   // 焦げ跡の光
        if (big)
        {
            // 火柱
            SkillFx.Beam(p, p + Vector3.up * 2.6f, SkillFx.A(fire, 0.85f), 0.4f, radius * 1.2f);
            SkillFx.Beam(p, p + Vector3.up * 1.8f, SkillFx.A(Color.white, 0.8f), 0.25f, radius * 0.5f);
            CameraShake.Shake(hitPlayer ? 0.2f : 0.24f, 0.3f);
        }
        else CameraShake.Shake(hitPlayer ? 0.1f : 0.07f, 0.14f);
        onLand?.Invoke(p);
        Destroy(gameObject, 0.1f);
    }

    void OnDestroy()
    {
        foreach (SpriteRenderer sr in new[] { star, core, tail, mark, ring, dot, shadow })
            if (sr != null) Destroy(sr.gameObject);
    }
}
