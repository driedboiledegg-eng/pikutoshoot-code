using UnityEngine;
using System.Collections;

// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
// ★ 近接武器の攻撃の動き（プレイヤーの MeleeWeapon と、敵が浮かべている武器で共通）
//
// どの型も「溜め → 速い一撃 → 余韻」。位置は毎フレーム目標の位置から決め直す（目標が動いても追う）。
//   Swing  振り抜き：目標の手前の「肩」を支点に、弧を描いて振る。連続で振る時は左右交互
//   Thrust 突き    ：少し引いてから、まっすぐ素早く突き出し、すぐ引き戻す
//   Smash  叩きつけ：大きく振り上げて叩きつける。当たった瞬間につぶれ、画面が少し揺れる
//   Bash   押し出し：盾の面を目標に向けて少し引き、体当たりのように押す
//   Sweep  薙ぎ払い：大きく後ろへ引き、広い弧（約260度）で横一文字に薙ぐ。重く、少し揺れる（2026-10-29）
// 一撃の瞬間に strike を呼ぶ（当たり判定・ダメージは呼び出し側）。当たったら少し止まる（ヒットストップ）
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
public class MeleeMotionContext
{
    public Transform transform;
    public MeleeMotion motion;
    public System.Func<Vector3> targetPos;      // 目標の今の位置
    public Vector2 dir;                          // 振る向き（武器 → 目標。正規化済み）
    public int index;                            // 何回目の振りか（振り抜き・叩きつけは左右交互）
    public System.Func<Vector2, float> angleOf;  // 向き → 武器の回転（絵の長い方を向きに合わせる）
    public System.Action<float> setRotation;     // 回転を決める（記録も必要な時に）
    public float startAngle;
    public Vector3 baseScale;
    public float size = 1f;                      // 動きの大きさの倍率（小さい武器は小さく振る）
    public System.Func<bool> strike;             // 一撃の瞬間に呼ぶ。当たったら true
    public TrailRenderer trail;                  // 振った軌跡（無くてもよい）
    public bool shake = true;                    // 叩きつけで画面を揺らすか
    // ★ 2026-11-13 振る人の位置（プレイヤー／敵）。弧の支点がこの位置に食い込まないようにする（無ければ制限なし）
    public System.Func<Vector3> origin;
    // ★ 2026-11-13 左へ曲がる鎌：振る向きに合わせて絵を裏返し、曲がりの内側（刃）が前になるようにする
    public SpriteRenderer renderer;
    public bool bladeOnLeft;
    public WeaponMotionStyle style;   // ★ 2026-12-08 武器ごとの個性（Default なら motion の基本の動き）
}

public static class MeleeMotionRunner
{
    public const float HitStopTime = 0.05f;

    public static IEnumerator Run(MeleeMotionContext c)
    {
        switch (c.style)   // ★ 2026-12-08 武器ごとの個性
        {
            case WeaponMotionStyle.ChildSwing: yield return ChildSwing(c); goto done;
            case WeaponMotionStyle.SpearDrill: yield return SpearDrill(c); goto done;
            case WeaponMotionStyle.MasterSword: yield return MasterCut(c); goto done;
            case WeaponMotionStyle.SickleReap: yield return Reap(c); goto done;
            case WeaponMotionStyle.HoeTill: yield return Till(c); goto done;
            case WeaponMotionStyle.ShieldPress: yield return Press(c); goto done;
        }
        switch (c.motion)
        {
            case MeleeMotion.Thrust: yield return Thrust(c); break;
            case MeleeMotion.Smash: yield return Smash(c); break;
            case MeleeMotion.Bash: yield return Bash(c); break;
            case MeleeMotion.Sweep: yield return Sweep(c); break;
            default: yield return Swing(c); break;
        }
        done:
        c.transform.localScale = c.baseScale;
        if (c.trail != null) c.trail.emitting = false;
        if (c.renderer != null && c.bladeOnLeft) c.renderer.flipX = false;
    }

    // 鎌：刃は曲がりの内側なので、曲がった先が「後ろ」に来るように絵を裏返す（先を前にすると背＝峰で叩いてしまう）。
    //   side：+1 は反時計回りに振る＝絵の左側が前に出る。左に曲がる絵は、反時計回りの時に裏返して先を右（後ろ）へ
    static void FaceBlade(MeleeMotionContext c, float side)
    {
        if (c.renderer != null && c.bladeOnLeft) c.renderer.flipX = side > 0f;
    }

    // 絵の「長い方」を dir に向ける角度。縦長の絵は上が先端、横長の絵は右が先端。正方形に近い絵は fallbackOffset
    public static float AngleAlong(SpriteRenderer sr, Vector2 dir, float fallbackOffset)
    {
        float theta = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;
        if (sr != null && sr.sprite != null)
        {
            Vector2 size = sr.sprite.bounds.size;
            if (size.y > size.x * 1.3f) return theta - 90f;   // ★ 2026-11-13 1.6 → 1.3（鎌 40×64 が外れていた）
            if (size.x > size.y * 1.3f) return theta;
        }
        return theta + fallbackOffset;
    }

    // 振った軌跡（一撃の間だけ emitting を ON にする）。刃の先寄りから出す
    public static TrailRenderer CreateTrail(Transform weapon, SpriteRenderer sr, Color tint, float width,
                                            string sortingLayer, int sortingOrder)
    {
        GameObject obj = new GameObject("SwingTrail");
        obj.transform.SetParent(weapon, false);
        if (sr != null && sr.sprite != null)
        {
            Vector2 ext = sr.sprite.bounds.extents;
            if (ext.y > ext.x * 1.6f) obj.transform.localPosition = new Vector3(0f, ext.y * 0.6f, 0f);
            else if (ext.x > ext.y * 1.6f) obj.transform.localPosition = new Vector3(ext.x * 0.6f, 0f, 0f);
        }

        TrailRenderer trail = obj.AddComponent<TrailRenderer>();
        trail.time = 0.09f;
        trail.minVertexDistance = 0.02f;
        trail.widthCurve = new AnimationCurve(new Keyframe(0f, width), new Keyframe(1f, 0f));
        Shader shader = Shader.Find("Sprites/Default");
        if (shader != null) trail.material = new Material(shader);
        Gradient g = new Gradient();
        g.SetKeys(
            new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(tint, 1f) },
            new[] { new GradientAlphaKey(0.65f, 0f), new GradientAlphaKey(0f, 1f) });
        trail.colorGradient = g;
        RenderLayers.Set(trail, sortingLayer);
        trail.sortingOrder = sortingOrder;
        trail.emitting = false;
        return trail;
    }

    // ━━━ 中身 ━━━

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

    static void TrailOn(MeleeMotionContext c)
    {
        if (c.trail == null) return;
        c.trail.Clear();
        c.trail.emitting = true;
    }

    static void TrailOff(MeleeMotionContext c)
    {
        if (c.trail != null) c.trail.emitting = false;
    }

    // 弧の上に置く：支点（目標の手前）から、sweep 度回した向きへ reach だけ離れた所
    static void PlaceOnArc(MeleeMotionContext c, Vector3 startPos, float pivotBack, float reach, float sweep, float blend)
    {
        Vector2 d = Rotate(c.dir, sweep);
        Vector3 target = c.targetPos();
        float back = pivotBack * c.size;
        // ★ 2026-11-13 支点は振る人の手前までにする。目標が近いと支点が自分の後ろへ回り、武器が自分の体を横切って振られていた
        if (c.origin != null)
            back = Mathf.Min(back, Mathf.Max(0.2f, Vector2.Distance(c.origin(), target) - 0.3f));
        Vector3 pos = target - (Vector3)(c.dir * back) + (Vector3)(d * reach * c.size);
        c.transform.position = Vector3.Lerp(startPos, pos, blend);
        c.setRotation(Mathf.LerpAngle(c.startAngle, c.angleOf(d), blend));
    }

    static IEnumerator Swing(MeleeMotionContext c)
    {
        float side = c.index % 2 == 0 ? 1f : -1f;
        Vector3 startPos = c.transform.position;
        FaceBlade(c, side);

        // 溜め：反対側へ振りかぶる
        yield return Tween(0.08f, t =>
            PlaceOnArc(c, startPos, 1.0f, 0.75f, Mathf.Lerp(-side * 20f, -side * 85f, EaseOut(t)), EaseOut(t)));

        // 一撃：一気に振り抜く（真ん中を通った瞬間に当てる）
        bool struck = false, hit = false;
        TrailOn(c);
        yield return Tween(0.07f, t =>
        {
            float sweep = Mathf.Lerp(-side * 85f, side * 80f, EaseIn(t));
            PlaceOnArc(c, startPos, 1.0f, 0.75f, sweep, 1f);
            if (!struck && sweep * side >= 0f) { struck = true; hit = c.strike(); }
        });
        if (hit) yield return new WaitForSeconds(HitStopTime);

        // 余韻：少し行き過ぎて戻る
        yield return Tween(0.07f, t =>
            PlaceOnArc(c, startPos, 1.0f, 0.75f, Mathf.Lerp(side * 80f, side * 62f, EaseOut(t)), 1f));
        TrailOff(c);
    }

    static IEnumerator Thrust(MeleeMotionContext c)
    {
        Vector3 startPos = c.transform.position;
        float aim = c.angleOf(c.dir);
        Vector3 Back() => c.targetPos() - (Vector3)(c.dir * 0.9f * c.size);
        Vector3 Front() => c.targetPos() - (Vector3)(c.dir * 0.12f * c.size);

        yield return Tween(0.09f, t =>
        {
            c.transform.position = Vector3.Lerp(startPos, Back(), EaseOut(t));
            c.setRotation(Mathf.LerpAngle(c.startAngle, aim, EaseOut(t)));
        });

        TrailOn(c);
        yield return Tween(0.05f, t => c.transform.position = Vector3.Lerp(Back(), Front(), EaseIn(t)));
        bool hit = c.strike();
        yield return new WaitForSeconds(hit ? HitStopTime + 0.03f : 0.04f);
        TrailOff(c);

        Vector3 from = c.transform.position;
        yield return Tween(0.08f, t =>
            c.transform.position = Vector3.Lerp(from, c.targetPos() - (Vector3)(c.dir * 0.55f * c.size), EaseOut(t)));
    }

    static IEnumerator Smash(MeleeMotionContext c)
    {
        float side = c.index % 2 == 0 ? 1f : -1f;
        Vector3 startPos = c.transform.position;
        FaceBlade(c, side);
        Vector3 s = c.baseScale;
        Vector3 squashed = new Vector3(s.x * 1.18f, s.y * 0.82f, s.z);

        // 溜め：大きく振り上げる（少しゆっくり）
        yield return Tween(0.13f, t =>
            PlaceOnArc(c, startPos, 0.95f, 0.8f, Mathf.Lerp(-side * 30f, -side * 120f, EaseOut(t)), EaseOut(t)));

        TrailOn(c);
        yield return Tween(0.06f, t =>
            PlaceOnArc(c, startPos, 0.95f, 0.8f, Mathf.Lerp(-side * 120f, side * 5f, EaseIn(t)), 1f));
        bool hit = c.strike();
        if (c.shake) CameraShake.Shake(hit ? 0.035f : 0.02f, 0.08f);
        TrailOff(c);

        // 当たった瞬間につぶれて、ゆっくり戻る
        c.transform.localScale = squashed;
        if (hit) yield return new WaitForSeconds(HitStopTime);
        yield return Tween(0.1f, t => c.transform.localScale = Vector3.Lerp(squashed, s, EaseOut(t)));
    }

    // 薙ぎ払い：支点を目標の手前に深く取り、刃を遠くまで伸ばして、反対側から大きく横に払う
    static IEnumerator Sweep(MeleeMotionContext c)
    {
        float side = c.index % 2 == 0 ? 1f : -1f;
        Vector3 startPos = c.transform.position;
        const float back = 1.25f, reach = 1.1f;

        // 溜め：体の後ろまで大きく引く（ゆっくり・重く）
        yield return Tween(0.17f, t =>
            PlaceOnArc(c, startPos, back, reach, Mathf.Lerp(-side * 40f, -side * 130f, EaseOut(t)), EaseOut(t)));

        // 一撃：広い弧で一気に払う（真ん中を通った瞬間に当てる）
        bool struck = false, hit = false;
        TrailOn(c);
        yield return Tween(0.11f, t =>
        {
            float sweep = Mathf.Lerp(-side * 130f, side * 130f, t < 0.5f ? EaseIn(t * 2f) * 0.5f : 0.5f + EaseOut((t - 0.5f) * 2f) * 0.5f);
            PlaceOnArc(c, startPos, back, reach, sweep, 1f);
            if (!struck && sweep * side >= 0f)
            {
                struck = true;
                hit = c.strike();
                if (c.shake) CameraShake.Shake(hit ? 0.03f : 0.015f, 0.08f);
            }
        });
        if (hit) yield return new WaitForSeconds(HitStopTime);

        // 余韻：勢いで行き過ぎてから、ゆっくり止まる
        yield return Tween(0.12f, t =>
            PlaceOnArc(c, startPos, back, reach, Mathf.Lerp(side * 130f, side * 150f, EaseOut(t)), 1f));
        TrailOff(c);
    }

    static IEnumerator Bash(MeleeMotionContext c)
    {
        Vector3 startPos = c.transform.position;
        float face = c.angleOf(new Vector2(-c.dir.y, c.dir.x));   // 長い方を向きと直角に（面を目標へ）
        Vector3 s = c.baseScale;
        Vector3 Back() => c.targetPos() - (Vector3)(c.dir * 0.75f * c.size);
        Vector3 Front() => c.targetPos() - (Vector3)(c.dir * 0.2f * c.size);

        yield return Tween(0.08f, t =>
        {
            c.transform.position = Vector3.Lerp(startPos, Back(), EaseOut(t));
            c.setRotation(Mathf.LerpAngle(c.startAngle, face, EaseOut(t)));
        });
        yield return Tween(0.06f, t =>
        {
            c.transform.position = Vector3.Lerp(Back(), Front(), EaseIn(t));
            c.transform.localScale = s * Mathf.Lerp(1f, 1.12f, t);
        });
        bool hit = c.strike();
        if (hit) yield return new WaitForSeconds(HitStopTime);

        Vector3 from = c.transform.position;
        yield return Tween(0.08f, t =>
        {
            c.transform.position = Vector3.Lerp(from, c.targetPos() - (Vector3)(c.dir * 0.45f * c.size), EaseOut(t));
            c.transform.localScale = s * Mathf.Lerp(1.12f, 1f, EaseOut(t));
        });
    }

    // ━━━ ★ 2026-12-08 武器ごとの個性（docs/WEAPON_MOTION_PLAN.md）━━━
    // 持つ手が無いプレイヤーの武器も、相手の手前に「見えない持ち主の手」（支点）を置いて、その型で振る（PlaceOnArc と同じ形）

    // 木の枝：子どものちゃんばら。小さく速く振りかぶり、ぶれながら横に払う
    static IEnumerator ChildSwing(MeleeMotionContext c)
    {
        float side = c.index % 2 == 0 ? 1f : -1f;
        Vector3 startPos = c.transform.position;
        float wob = Random.Range(-12f, 12f);
        yield return Tween(0.06f, t => PlaceOnArc(c, startPos, 0.8f, 0.6f, Mathf.Lerp(-side * 15f, -side * 70f + wob, EaseOut(t)), EaseOut(t)));
        bool struck = false, hit = false;
        TrailOn(c);
        yield return Tween(0.06f, t =>
        {
            float sweep = Mathf.Lerp(-side * 70f + wob, side * 60f - wob, EaseIn(t)) + Mathf.Sin(t * 30f) * 6f;   // ぶれる
            PlaceOnArc(c, startPos, 0.8f, 0.6f, sweep, 1f);
            if (!struck && sweep * side >= 0f) { struck = true; hit = c.strike(); }
        });
        if (!struck) hit = c.strike();
        if (hit) { c.transform.localScale = new Vector3(c.baseScale.x * 0.9f, c.baseScale.y * 1.1f, c.baseScale.z); yield return new WaitForSeconds(HitStopTime); }   // 枝がしなる
        c.transform.localScale = c.baseScale;
        yield return Tween(0.05f, t => PlaceOnArc(c, startPos, 0.8f, 0.6f, Mathf.Lerp(side * 60f - wob, side * 75f, EaseOut(t)), 1f));
        TrailOff(c);
    }

    // 粗末な槍：兵の三段突き。腰だめに構え、一突きごとに少し深く。最後の突きは深く、少し長く止める
    static IEnumerator SpearDrill(MeleeMotionContext c)
    {
        int k = c.index % 3;
        float depth = k == 2 ? 0.0f : 0.25f - 0.08f * k;      // 目標の手前の距離（小さいほど深い）
        Vector3 startPos = c.transform.position;
        float aim = c.angleOf(c.dir);
        Vector3 Back() => c.targetPos() - (Vector3)(c.dir * (0.85f - 0.1f * k) * c.size);
        Vector3 Front() => c.targetPos() - (Vector3)(c.dir * depth * c.size);
        yield return Tween(0.07f, t =>
        {
            c.transform.position = Vector3.Lerp(startPos, Back(), EaseOut(t));
            c.setRotation(Mathf.LerpAngle(c.startAngle, aim, EaseOut(t)));
        });
        TrailOn(c);
        yield return Tween(k == 2 ? 0.06f : 0.045f, t => c.transform.position = Vector3.Lerp(Back(), Front(), EaseIn(t)));
        bool hit = c.strike();
        yield return new WaitForSeconds((hit ? HitStopTime : 0f) + (k == 2 ? 0.08f : 0.02f));
        TrailOff(c);
        Vector3 from = c.transform.position;
        yield return Tween(0.06f, t => c.transform.position = Vector3.Lerp(from, c.targetPos() - (Vector3)(c.dir * 0.6f * c.size), EaseOut(t)));
    }

    // 古木の木剣：剣術の三連（袈裟斬り → 逆袈裟 → 突き）。ねらう瞬間に剣先が光り、振り切った所で止める（残心）
    static IEnumerator MasterCut(MeleeMotionContext c)
    {
        int k = c.index % 3;
        Vector3 startPos = c.transform.position;
        if (k == 2)   // 突き
        {
            float aim = c.angleOf(c.dir);
            Vector3 Back() => c.targetPos() - (Vector3)(c.dir * 0.8f * c.size);
            Vector3 Front() => c.targetPos() - (Vector3)(c.dir * 0.05f * c.size);
            yield return Tween(0.08f, t => { c.transform.position = Vector3.Lerp(startPos, Back(), EaseOut(t)); c.setRotation(Mathf.LerpAngle(c.startAngle, aim, EaseOut(t))); });
            Glint(c);
            yield return new WaitForSeconds(0.04f);
            TrailOn(c);
            yield return Tween(0.04f, t => c.transform.position = Vector3.Lerp(Back(), Front(), EaseIn(t)));
            bool hitT = c.strike();
            yield return new WaitForSeconds((hitT ? HitStopTime : 0f) + 0.1f);   // 残心
            TrailOff(c);
            yield break;
        }
        float side = k == 0 ? 1f : -1f;
        float a0 = k == 0 ? side * 118f : -side * 105f, a1 = k == 0 ? -side * 72f : side * 80f;
        yield return Tween(0.08f, t => PlaceOnArc(c, startPos, 1.0f, 0.75f, Mathf.Lerp(0f, a0, EaseOut(t)), EaseOut(t)));
        Glint(c);
        yield return new WaitForSeconds(0.04f);   // ねらう
        bool struck = false, hit = false;
        TrailOn(c);
        yield return Tween(0.045f, t =>
        {
            float a = Mathf.Lerp(a0, a1, EaseIn(t));
            PlaceOnArc(c, startPos, 1.0f, 0.75f, a, 1f);
            if (!struck && (a0 > a1 ? a <= 0f : a >= 0f)) { struck = true; hit = c.strike(); }
        });
        if (!struck) hit = c.strike();
        if (hit) yield return new WaitForSeconds(HitStopTime);
        yield return Tween(0.12f, t => PlaceOnArc(c, startPos, 1.0f, 0.75f, Mathf.Lerp(a1, a1 * 1.08f, EaseOut(t)), 1f));   // 残心
        TrailOff(c);
    }

    // 草刈り鎌：刈り払い。低く構えて、相手の向こうから手前へ引き寄せて切る ×2、3 回目は一回転してから
    static IEnumerator Reap(MeleeMotionContext c)
    {
        int k = c.index % 3;
        float side = k == 1 ? -1f : 1f;
        Vector3 startPos = c.transform.position;
        FaceBlade(c, -side);
        if (k == 2)   // 手首を返してくるっと一回転
        {
            float spin0 = 0f;
            yield return Tween(0.12f, t => { spin0 = Mathf.Lerp(0f, 360f, EaseOut(t)); PlaceOnArc(c, startPos, 0.85f, 0.55f, side * 100f + spin0, EaseOut(t)); });
        }
        else yield return Tween(0.06f, t => PlaceOnArc(c, startPos, 0.85f, 0.7f, Mathf.Lerp(0f, side * 100f, EaseOut(t)), EaseOut(t)));
        bool struck = false, hit = false;
        TrailOn(c);
        yield return Tween(0.06f, t =>
        {
            float sweep = Mathf.Lerp(side * 100f, -side * 60f, EaseIn(t));
            PlaceOnArc(c, startPos, Mathf.Lerp(0.85f, 1.1f, t), Mathf.Lerp(0.7f, 0.45f, t), sweep, 1f);   // 手前へ引き寄せる
            if (!struck && sweep * side <= 0f) { struck = true; hit = c.strike(); }
        });
        if (!struck) hit = c.strike();
        if (hit) yield return new WaitForSeconds(HitStopTime);
        TrailOff(c);
    }

    // 鍬：耕す。高く振り上げて真下へ打ち下ろし、刺さったまま一瞬止まって（土が跳ねる）、ぐっと引き抜く
    static IEnumerator Till(MeleeMotionContext c)
    {
        float side = c.index % 2 == 0 ? 1f : -1f;
        Vector3 startPos = c.transform.position;
        yield return Tween(0.14f, t => PlaceOnArc(c, startPos, 0.95f, 0.85f, Mathf.Lerp(-side * 20f, -side * 150f, EaseOut(t)), EaseOut(t)));
        TrailOn(c);
        yield return Tween(0.06f, t => PlaceOnArc(c, startPos, 0.95f, 0.85f, Mathf.Lerp(-side * 150f, side * 8f, EaseIn(t)), 1f));
        bool hit = c.strike();
        if (c.shake) CameraShake.Shake(hit ? 0.04f : 0.025f, 0.09f);
        Vector3 at = c.targetPos();
        SkillParticles.Burst(at, new Color(0.55f, 0.42f, 0.28f, 0.95f), 10, 2.6f, 0.35f, 0.07f, 4f);   // 土が跳ねる
        TrailOff(c);
        Vector3 s = c.baseScale;
        c.transform.localScale = new Vector3(s.x * 1.12f, s.y * 0.88f, s.z);
        yield return new WaitForSeconds(0.12f + (hit ? HitStopTime : 0f));   // 刺さって止まる
        Vector3 from = c.transform.position;
        yield return Tween(0.1f, t =>   // 引き抜く
        {
            c.transform.position = Vector3.Lerp(from, from - (Vector3)(c.dir * 0.35f * c.size) + new Vector3(0f, 0.1f, 0f), EaseOut(t));
            c.transform.localScale = Vector3.Lerp(new Vector3(s.x * 1.12f, s.y * 0.88f, s.z), s, EaseOut(t));
        });
    }

    // 板盾：半歩ずつ詰めて、どんと押す → すぐ盾を立て直す
    static IEnumerator Press(MeleeMotionContext c)
    {
        Vector3 startPos = c.transform.position;
        float face = c.angleOf(new Vector2(-c.dir.y, c.dir.x));
        Vector3 s = c.baseScale;
        Vector3 P(float back) => c.targetPos() - (Vector3)(c.dir * back * c.size);
        yield return Tween(0.06f, t => { c.transform.position = Vector3.Lerp(startPos, P(0.8f), EaseOut(t)); c.setRotation(Mathf.LerpAngle(c.startAngle, face, EaseOut(t))); });
        yield return Tween(0.05f, t => c.transform.position = Vector3.Lerp(P(0.8f), P(0.6f), EaseOut(t)));   // 半歩
        yield return new WaitForSeconds(0.03f);
        yield return Tween(0.05f, t => { c.transform.position = Vector3.Lerp(P(0.6f), P(0.15f), EaseIn(t)); c.transform.localScale = s * Mathf.Lerp(1f, 1.15f, t); });
        bool hit = c.strike();
        if (c.shake) CameraShake.Shake(hit ? 0.03f : 0.015f, 0.08f);
        if (hit) yield return new WaitForSeconds(HitStopTime);
        Vector3 from = c.transform.position;
        yield return Tween(0.07f, t => { c.transform.position = Vector3.Lerp(from, P(0.5f), EaseOut(t)); c.transform.localScale = s * Mathf.Lerp(1.15f, 1f, EaseOut(t)); });
    }

    // ねらう瞬間の剣先の光
    static void Glint(MeleeMotionContext c)
    {
        if (c.transform == null) return;
        SkillFx.Burst(c.transform.position, 0.45f, 0.1f, new Color(1f, 1f, 1f, 0.9f), 0.1f, SkillFx.Glow, "Effect", 9);
    }
}
