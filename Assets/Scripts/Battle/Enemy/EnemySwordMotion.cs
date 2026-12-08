using System.Collections;
using UnityEngine;

// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
// ★ 敵の剣の振り方（2026-12-08。docs/BOSS_ACTS_PLAN.md）
//   前は MeleeMotionRunner.Swing（相手の手前の一点を中心に弧を描く）で、剣が持ち主から離れて「仰いで」いるように見えた。
//   ここでは持ち主の手元（pivot）を中心に、剣の先を外へ向けたまま振る：
//     振りかぶる → 一瞬ねらって止まる → 相手を通り抜けるように速く斬る（真ん中を通った瞬間に当てる）→ 振り切った所で止める（残心）
//   型（Style）：
//     Kesa  袈裟斬り：肩の上から斜めに振り下ろす
//     Gyaku 逆袈裟  ：下から斜めに斬り上げる
//     Tsuki 突き    ：引いてから、まっすぐ突き出す
//   master（村長などの達人）：ねらう瞬間に剣先が光る・振りが速い・残心を長く保つ。ふつうの敵は袈裟斬りを左右交互
//   プレイヤーの近接武器の動き（MeleeMotionRunner）は変えない
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
public static class EnemySwordMotion
{
    public enum Style { Kesa, Gyaku, Tsuki, Child, Reap }   // ★ Child＝木の枝（小さく速く・ぶれる）、Reap＝草刈り鎌（低く手前へ引いて切る）

    const float HitStop = 0.05f;

    public static IEnumerator Cut(Transform t, SpriteRenderer sr, System.Func<Vector3> pivot, System.Func<Vector3> target,
                                  Style style, float side, System.Func<bool> strike, TrailRenderer trail,
                                  bool master, float angleOffset, bool bladeOnLeft)
    {
        if (t == null || sr == null) yield break;
        float length = Mathf.Max(sr.bounds.size.x, sr.bounds.size.y);
        float half = length * 0.5f;
        if (sr != null && bladeOnLeft) sr.flipX = side > 0f;

        Vector2 Aim()
        {
            Vector2 d = target() - pivot();
            return d.sqrMagnitude > 0.0001f ? d.normalized : Vector2.down;
        }
        // 剣の真ん中を、手元から a 度まわした向きの reach の所に置き、先を外へ向ける
        void Place(float a, float reach)
        {
            if (t == null) return;
            Vector2 d = Rotate(Aim(), a);
            t.position = pivot() + (Vector3)(d * reach);
            t.rotation = Quaternion.Euler(0f, 0f, MeleeMotionRunner.AngleAlong(sr, d, angleOffset));
        }
        float hold = half * 0.85f + 0.06f;           // 構えた時の、手元から剣の真ん中まで
        Vector3 startPos = t.position;
        float startRot = t.eulerAngles.z;

        // ★ 2026-12-08（2）振りかぶり・ねらいを少し長く（なめらかに入り、何が来るか分かるように）。斬る・残心も少し長く
        float wind = master ? 0.14f : 0.2f;            // 振りかぶる
        float aim = master ? 0.12f : 0.1f;             // ねらって止まる（ふつうの剣は剣先が小刻みに震える）
        float cut = master ? 0.06f : 0.085f;           // 斬る
        float zanshin = master ? 0.18f : 0.1f;         // 振り切った所で止める

        if (style == Style.Tsuki)
        {
            // 突き：手元へ引き寄せ → ねらう → まっすぐ突き出す → 止める → 少し戻す
            yield return Tween(wind, k =>
            {
                Vector2 d = Aim();
                t.position = Vector3.Lerp(startPos, pivot() + (Vector3)(d * half * 0.35f), EaseOut(k));
                t.rotation = Quaternion.Euler(0f, 0f, Mathf.LerpAngle(startRot, MeleeMotionRunner.AngleAlong(sr, d, angleOffset), EaseOut(k)));
            });
            if (master) Glint(t, sr, half);
            yield return Tween(aim, k => { Vector2 d = Aim(); t.position = pivot() + (Vector3)(d * half * 0.35f); });
            TrailOn(trail);
            yield return Tween(cut, k => { Vector2 d = Aim(); t.position = pivot() + (Vector3)(d * Mathf.Lerp(half * 0.35f, hold + 0.4f, EaseIn(k))); });
            bool hitT = strike();
            yield return new WaitForSeconds(hitT ? HitStop + 0.02f : 0.03f);
            TrailOff(trail);
            yield return new WaitForSeconds(zanshin * 0.6f);
            Vector3 from = t.position;
            yield return Tween(0.08f, k => { Vector2 d = Aim(); t.position = Vector3.Lerp(from, pivot() + (Vector3)(d * hold), EaseOut(k)); });
            yield break;
        }

        // 袈裟・逆袈裟：振りかぶる角度と、振り切る角度（木の枝は小さく、鎌は向こうから手前へ）
        float a0 = style == Style.Kesa ? side * 118f : style == Style.Gyaku ? -side * 105f : style == Style.Child ? side * 75f + Random.Range(-12f, 12f) : side * 100f;
        float a1 = style == Style.Kesa ? -side * 72f : style == Style.Gyaku ? side * 80f : style == Style.Child ? -side * 55f : -side * 60f;
        if (style == Style.Child) { wind *= 0.6f; aim = 0f; cut *= 0.85f; zanshin *= 0.5f; }
        if (style == Style.Reap) { aim *= 0.5f; hold *= 0.8f; }
        float a2 = a1 + (a1 - a0) * 0.07f;                               // 残心で少し行き過ぎる

        // ① 振りかぶる（手元へ寄せながら）
        yield return Tween(wind, k =>
        {
            float e = k * k * (3f - 2f * k);   // ゆっくり始まり、ゆっくり止まる
            Vector2 d = Rotate(Aim(), a0);
            t.position = Vector3.Lerp(startPos, pivot() + (Vector3)(d * hold * 0.92f), e);
            t.rotation = Quaternion.Euler(0f, 0f, Mathf.LerpAngle(startRot, MeleeMotionRunner.AngleAlong(sr, d, angleOffset), e));
        });
        // ② ねらって止まる（達人は剣先が光る）
        if (master) Glint(t, sr, half);
        yield return Tween(aim, k => Place(a0 + (master ? 0f : Mathf.Sin(k * 50f) * 4f), hold * 0.92f));
        // ③ 斬る：相手を通り抜けるように一気に（真ん中＝相手の向きを通った瞬間に当てる）
        bool struck = false, hit = false;
        TrailOn(trail);
        yield return Tween(cut, k =>
        {
            float a = Mathf.Lerp(a0, a1, EaseIn(k));
            Place(a, hold + 0.08f * Mathf.Sin(k * Mathf.PI));   // 真ん中で少し伸びる（相手へ届かせる）
            if (!struck && (a0 > a1 ? a <= 0f : a >= 0f)) { struck = true; hit = strike(); }
        });
        if (!struck) hit = strike();
        if (hit) yield return new WaitForSeconds(HitStop);
        // ④ 残心：振り切った所で止める
        yield return Tween(zanshin, k => Place(Mathf.Lerp(a1, a2, EaseOut(k)), hold));
        TrailOff(trail);
    }

    // ねらう瞬間の剣先の光（達人）
    static void Glint(Transform t, SpriteRenderer sr, float half)
    {
        if (t == null) return;
        Vector3 tip = t.position + (Vector3)(Rotate(Vector2.up, t.eulerAngles.z) * half * 0.9f);
        SkillFx.Burst(tip, 0.5f, 0.1f, new Color(1f, 1f, 1f, 0.95f), 0.12f, SkillFx.Glow, "Effect", 9);
        SkillFx.Burst(tip, 0.1f, 0.55f, new Color(1f, 0.9f, 0.55f, 0.7f), 0.16f, null, "Effect", 9);
    }

    static IEnumerator Tween(float duration, System.Action<float> step)
    {
        float t = 0f;
        while (t < duration)
        {
            step(t / duration);
            yield return null;
            t += Time.deltaTime;
        }
        step(1f);
    }

    static float EaseOut(float t) => 1f - (1f - t) * (1f - t);
    static float EaseIn(float t) => t * t;

    static Vector2 Rotate(Vector2 v, float degrees)
    {
        float r = degrees * Mathf.Deg2Rad;
        float cs = Mathf.Cos(r), sn = Mathf.Sin(r);
        return new Vector2(v.x * cs - v.y * sn, v.x * sn + v.y * cs);
    }

    static void TrailOn(TrailRenderer trail) { if (trail == null) return; trail.Clear(); trail.emitting = true; }
    static void TrailOff(TrailRenderer trail) { if (trail != null) trail.emitting = false; }
}
