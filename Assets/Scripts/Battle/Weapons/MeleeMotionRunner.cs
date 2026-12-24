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
    public bool stayStuck;            // ★ 2026-12-15 大樹薙ぎ：地面に食い込んだまま終わる（守り人のふらつく隙で引き抜く）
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
            case WeaponMotionStyle.TreeCleave: yield return Cleave(c); goto done;
            case WeaponMotionStyle.DaggerDance: yield return DaggerDance(c); goto done;   // ★ 2026-12-19 2 章のふつうの武器
            case WeaponMotionStyle.KnightThrust: yield return KnightThrust(c); goto done;
            case WeaponMotionStyle.LeafParry: yield return LeafParry(c); goto done;
            case WeaponMotionStyle.TwinThrust: yield return TwinThrust(c); goto done;
            case WeaponMotionStyle.MirrorParry: yield return MirrorParry(c); goto done;
            case WeaponMotionStyle.PickDig: yield return PickDig(c); goto done;   // ★ 2026-12-23 3 章
            case WeaponMotionStyle.ForgeStrike: yield return ForgeStrike(c); goto done;
            case WeaponMotionStyle.GroundBreak: yield return GroundBreak(c); goto done;
            case WeaponMotionStyle.RingSpin: yield return RingSpin(c); goto done;
            case WeaponMotionStyle.FlailSwing: yield return FlailSwing(c); goto done;
            case WeaponMotionStyle.WallBash: yield return WallBash(c); goto done;
            case WeaponMotionStyle.RuneWard: yield return RuneWard(c); goto done;
            case WeaponMotionStyle.BannerPlant: yield return BannerPlant(c); goto done;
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

    // ★ 2026-12-08（2）振りかぶりを少し長く、軌道の位置からなめらかに（ゆっくり始まりゆっくり止まる）入り、
    //   最初の一振り（index 0）の前に武器ごとの予告（ぷるぷる震える・止まって光る など）を見せる。一撃・余韻も少し長く
    static float Smooth(float t) { t = Mathf.Clamp01(t); return t * t * (3f - 2f * t); }
    static float Jit(float seed) => Mathf.PerlinNoise(Time.time * 38f, seed) * 2f - 1f;   // 決まった揺れ（-1〜1）
    static bool First(MeleeMotionContext c) => c.index == 0;

    static IEnumerator Swing(MeleeMotionContext c)
    {
        float side = c.index % 2 == 0 ? 1f : -1f;
        Vector3 startPos = c.transform.position;
        FaceBlade(c, side);

        // 溜め：反対側へ振りかぶる
        yield return Tween(First(c) ? 0.13f : 0.1f, t =>
            PlaceOnArc(c, startPos, 1.0f, 0.75f, Mathf.Lerp(-side * 20f, -side * 95f, Smooth(t)), Smooth(t)));
        if (First(c)) yield return Tween(0.1f, t => PlaceOnArc(c, startPos, 1.0f, 0.75f, -side * (95f + 6f * t) + 3f * Jit(1.7f), 1f));   // 力を込めて震える

        // 一撃：一気に振り抜く（真ん中を通った瞬間に当てる）
        bool struck = false, hit = false;
        TrailOn(c);
        yield return Tween(0.085f, t =>
        {
            float sweep = Mathf.Lerp(-side * (First(c) ? 101f : 95f), side * 80f, EaseIn(t));
            PlaceOnArc(c, startPos, 1.0f, 0.75f, sweep, 1f);
            if (!struck && sweep * side >= 0f) { struck = true; hit = c.strike(); }
        });
        if (!struck) hit = c.strike();
        if (hit) yield return new WaitForSeconds(HitStopTime);

        // 余韻：少し行き過ぎて戻る
        yield return Tween(0.09f, t =>
            PlaceOnArc(c, startPos, 1.0f, 0.75f, Mathf.Lerp(side * 80f, side * 62f, EaseOut(t)), 1f));
        TrailOff(c);
    }

    static IEnumerator Thrust(MeleeMotionContext c)
    {
        Vector3 startPos = c.transform.position;
        float aim = c.angleOf(c.dir);
        Vector2 perp = new Vector2(-c.dir.y, c.dir.x);
        Vector3 Back() => c.targetPos() - (Vector3)(c.dir * 0.9f * c.size);
        Vector3 Front() => c.targetPos() - (Vector3)(c.dir * 0.12f * c.size);

        yield return Tween(First(c) ? 0.14f : 0.1f, t =>
        {
            c.transform.position = Vector3.Lerp(startPos, Back(), Smooth(t));
            c.setRotation(Mathf.LerpAngle(c.startAngle, aim, Smooth(t)));
        });
        if (First(c)) yield return Tween(0.1f, t => c.transform.position = Back() + (Vector3)(perp * 0.018f * Jit(2.3f)));   // 穂先が震える

        TrailOn(c);
        yield return Tween(0.06f, t => c.transform.position = Vector3.Lerp(Back(), Front(), EaseIn(t)));
        bool hit = c.strike();
        yield return new WaitForSeconds(hit ? HitStopTime + 0.03f : 0.05f);
        TrailOff(c);

        Vector3 from = c.transform.position;
        yield return Tween(0.1f, t =>
            c.transform.position = Vector3.Lerp(from, c.targetPos() - (Vector3)(c.dir * 0.55f * c.size), EaseOut(t)));
    }

    static IEnumerator Smash(MeleeMotionContext c)
    {
        float side = c.index % 2 == 0 ? 1f : -1f;
        Vector3 startPos = c.transform.position;
        FaceBlade(c, side);
        Vector3 s = c.baseScale;
        Vector3 squashed = new Vector3(s.x * 1.18f, s.y * 0.82f, s.z);

        // 溜め：大きく振り上げる（少しゆっくり）→ 上で止めて震える
        yield return Tween(First(c) ? 0.2f : 0.15f, t =>
            PlaceOnArc(c, startPos, 0.95f, 0.8f, Mathf.Lerp(-side * 30f, -side * 130f, Smooth(t)), Smooth(t)));
        if (First(c)) yield return Tween(0.1f, t => PlaceOnArc(c, startPos, 0.95f, 0.8f, -side * (130f + 8f * t) + 3f * Jit(3.1f), 1f));

        TrailOn(c);
        yield return Tween(0.075f, t =>
            PlaceOnArc(c, startPos, 0.95f, 0.8f, Mathf.Lerp(-side * (First(c) ? 138f : 130f), side * 5f, EaseIn(t)), 1f));
        bool hit = c.strike();
        if (c.shake) CameraShake.Shake(hit ? 0.035f : 0.02f, 0.08f);
        TrailOff(c);

        // 当たった瞬間につぶれて、ゆっくり戻る
        c.transform.localScale = squashed;
        if (hit) yield return new WaitForSeconds(HitStopTime);
        yield return Tween(0.12f, t => c.transform.localScale = Vector3.Lerp(squashed, s, EaseOut(t)));
    }

    // 薙ぎ払い：支点を目標の手前に深く取り、刃を遠くまで伸ばして、反対側から大きく横に払う
    static IEnumerator Sweep(MeleeMotionContext c)
    {
        float side = c.index % 2 == 0 ? 1f : -1f;
        Vector3 startPos = c.transform.position;
        const float back = 1.25f, reach = 1.1f;

        // 溜め：体の後ろまで大きく引く（ゆっくり・重く）→ 震える
        yield return Tween(First(c) ? 0.24f : 0.18f, t =>
            PlaceOnArc(c, startPos, back, reach, Mathf.Lerp(-side * 40f, -side * 135f, Smooth(t)), Smooth(t)));
        if (First(c)) yield return Tween(0.1f, t => PlaceOnArc(c, startPos, back, reach, -side * (135f + 6f * t) + 3f * Jit(4.2f), 1f));

        // 一撃：広い弧で一気に払う（真ん中を通った瞬間に当てる）
        bool struck = false, hit = false;
        TrailOn(c);
        yield return Tween(0.13f, t =>
        {
            float sweep = Mathf.Lerp(-side * (First(c) ? 141f : 135f), side * 130f, t < 0.5f ? EaseIn(t * 2f) * 0.5f : 0.5f + EaseOut((t - 0.5f) * 2f) * 0.5f);
            PlaceOnArc(c, startPos, back, reach, sweep, 1f);
            if (!struck && sweep * side >= 0f)
            {
                struck = true;
                hit = c.strike();
                if (c.shake) CameraShake.Shake(hit ? 0.03f : 0.015f, 0.08f);
            }
        });
        if (!struck) hit = c.strike();
        if (hit) yield return new WaitForSeconds(HitStopTime);

        // 余韻：勢いで行き過ぎてから、ゆっくり止まる
        yield return Tween(0.14f, t =>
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

        yield return Tween(First(c) ? 0.12f : 0.09f, t =>
        {
            c.transform.position = Vector3.Lerp(startPos, Back(), Smooth(t));
            c.setRotation(Mathf.LerpAngle(c.startAngle, face, Smooth(t)));
        });
        if (First(c)) yield return Tween(0.08f, t =>   // 身を縮めて、がたがた震える
        {
            c.transform.position = Back() + (Vector3)(new Vector2(Jit(5.1f), Jit(6.3f)) * 0.015f);
            c.transform.localScale = new Vector3(s.x * (1f + 0.06f * t), s.y * (1f - 0.08f * t), s.z);
        });
        yield return Tween(0.07f, t =>
        {
            c.transform.position = Vector3.Lerp(Back(), Front(), EaseIn(t));
            c.transform.localScale = s * Mathf.Lerp(1f, 1.12f, t);
        });
        bool hit = c.strike();
        if (hit) yield return new WaitForSeconds(HitStopTime);

        Vector3 from = c.transform.position;
        yield return Tween(0.1f, t =>
        {
            c.transform.position = Vector3.Lerp(from, c.targetPos() - (Vector3)(c.dir * 0.45f * c.size), EaseOut(t));
            c.transform.localScale = s * Mathf.Lerp(1.12f, 1f, EaseOut(t));
        });
    }

    // ━━━ ★ 2026-12-08 武器ごとの個性（docs/WEAPON_MOTION_PLAN.md）━━━
    // 持つ手が無いプレイヤーの武器も、相手の手前に「見えない持ち主の手」（支点）を置いて、その型で振る（PlaceOnArc と同じ形）

    // 木の枝：子どものちゃんばら。頭の上まで大きく振りかぶり、わくわくして小刻みに揺らしてから、ぶれながら横に払う
    static IEnumerator ChildSwing(MeleeMotionContext c)
    {
        float side = c.index % 2 == 0 ? 1f : -1f;
        Vector3 startPos = c.transform.position;
        float wob = Random.Range(-12f, 12f);
        float top = -side * (First(c) ? 115f : 75f) + wob;
        yield return Tween(First(c) ? 0.12f : 0.08f, t => PlaceOnArc(c, startPos, 0.8f, 0.6f, Mathf.Lerp(-side * 15f, top, Smooth(t)), Smooth(t)));
        if (First(c)) yield return Tween(0.12f, t => PlaceOnArc(c, startPos, 0.8f, 0.6f, top + Mathf.Sin(t * 40f) * 9f, 1f));   // 枝を小刻みに揺らす
        bool struck = false, hit = false;
        TrailOn(c);
        yield return Tween(0.075f, t =>
        {
            float sweep = Mathf.Lerp(top, side * 60f - wob, EaseIn(t)) + Mathf.Sin(t * 30f) * 6f;   // ぶれる
            PlaceOnArc(c, startPos, 0.8f, 0.6f, sweep, 1f);
            if (!struck && sweep * side >= 0f) { struck = true; hit = c.strike(); }
        });
        if (!struck) hit = c.strike();
        if (hit) { c.transform.localScale = new Vector3(c.baseScale.x * 0.9f, c.baseScale.y * 1.1f, c.baseScale.z); yield return new WaitForSeconds(HitStopTime); }   // 枝がしなる
        c.transform.localScale = c.baseScale;
        yield return Tween(0.07f, t => PlaceOnArc(c, startPos, 0.8f, 0.6f, Mathf.Lerp(side * 60f - wob, side * 75f, EaseOut(t)), 1f));
        TrailOff(c);
    }

    // 粗末な槍：兵の三段突き。腰だめに深く引き、穂先をぷるぷる震わせてから、一突きごとに少し深く。最後の突きは深く、少し長く止める
    static IEnumerator SpearDrill(MeleeMotionContext c)
    {
        int k = c.index % 3;
        float depth = k == 2 ? 0.0f : 0.25f - 0.08f * k;      // 目標の手前の距離（小さいほど深い）
        Vector3 startPos = c.transform.position;
        float aim = c.angleOf(c.dir);
        Vector2 perp = new Vector2(-c.dir.y, c.dir.x);
        Vector3 Back() => c.targetPos() - (Vector3)(c.dir * ((k == 0 ? 1.0f : 0.85f) - 0.1f * k) * c.size);
        Vector3 Front() => c.targetPos() - (Vector3)(c.dir * depth * c.size);
        yield return Tween(k == 0 ? 0.13f : 0.08f, t =>
        {
            c.transform.position = Vector3.Lerp(startPos, Back(), Smooth(t));
            c.setRotation(Mathf.LerpAngle(c.startAngle, aim, Smooth(t)));
        });
        if (k == 0) yield return Tween(0.12f, t => c.transform.position = Back() + (Vector3)(perp * 0.022f * Jit(7.7f)));   // 穂先が震える
        TrailOn(c);
        yield return Tween(k == 2 ? 0.075f : 0.055f, t => c.transform.position = Vector3.Lerp(Back(), Front(), EaseIn(t)));
        bool hit = c.strike();
        yield return new WaitForSeconds((hit ? HitStopTime : 0f) + (k == 2 ? 0.1f : 0.03f));
        TrailOff(c);
        Vector3 from = c.transform.position;
        yield return Tween(0.08f, t => c.transform.position = Vector3.Lerp(from, c.targetPos() - (Vector3)(c.dir * 0.6f * c.size), EaseOut(t)));
    }

    // 古木の木剣（村長の剣・ボスの武器）：剣術の三連（袈裟斬り → 逆袈裟 → 突き）。
    //   最初は中段に構えてぴたりと止まり、剣先が大きく光ってから斬る。ねらう瞬間に剣先が光り、振り切った所で止める（残心）
    static IEnumerator MasterCut(MeleeMotionContext c)
    {
        int k = c.index % 3;
        Vector3 startPos = c.transform.position;
        if (k == 2)   // 突き
        {
            float aim = c.angleOf(c.dir);
            Vector3 Back() => c.targetPos() - (Vector3)(c.dir * 0.85f * c.size);
            Vector3 Front() => c.targetPos() - (Vector3)(c.dir * 0.05f * c.size);
            yield return Tween(0.11f, t => { c.transform.position = Vector3.Lerp(startPos, Back(), Smooth(t)); c.setRotation(Mathf.LerpAngle(c.startAngle, aim, Smooth(t))); });
            Glint(c);
            yield return new WaitForSeconds(0.07f);
            TrailOn(c);
            yield return Tween(0.05f, t => c.transform.position = Vector3.Lerp(Back(), Front(), EaseIn(t)));
            bool hitT = c.strike();
            yield return new WaitForSeconds((hitT ? HitStopTime : 0f) + 0.12f);   // 残心
            TrailOff(c);
            yield break;
        }
        float side = k == 0 ? 1f : -1f;
        float a0 = k == 0 ? side * 125f : -side * 110f, a1 = k == 0 ? -side * 72f : side * 80f;
        if (k == 0)
        {
            // 中段に構える（剣先を相手へ）→ ぴたりと止まって大きく光る → 振りかぶる
            yield return Tween(0.12f, t => PlaceOnArc(c, startPos, 1.0f, 0.75f, 0f, Smooth(t)));
            GlintBig(c);
            yield return new WaitForSeconds(0.14f);
            yield return Tween(0.09f, t => PlaceOnArc(c, startPos, 1.0f, 0.75f, Mathf.Lerp(0f, a0, Smooth(t)), 1f));
        }
        else yield return Tween(0.1f, t => PlaceOnArc(c, startPos, 1.0f, 0.75f, Mathf.Lerp(0f, a0, Smooth(t)), Smooth(t)));
        Glint(c);
        yield return new WaitForSeconds(0.06f);   // ねらう
        bool struck = false, hit = false;
        TrailOn(c);
        yield return Tween(0.055f, t =>
        {
            float a = Mathf.Lerp(a0, a1, EaseIn(t));
            PlaceOnArc(c, startPos, 1.0f, 0.75f, a, 1f);
            if (!struck && (a0 > a1 ? a <= 0f : a >= 0f)) { struck = true; hit = c.strike(); }
        });
        if (!struck) hit = c.strike();
        if (hit) yield return new WaitForSeconds(HitStopTime);
        yield return Tween(0.14f, t => PlaceOnArc(c, startPos, 1.0f, 0.75f, Mathf.Lerp(a1, a1 * 1.08f, EaseOut(t)), 1f));   // 残心
        TrailOff(c);
    }

    // 草刈り鎌：刈り払い。低く構えて手首を小刻みに返し、相手の向こうから手前へ引き寄せて切る ×2、3 回目は一回転してから
    static IEnumerator Reap(MeleeMotionContext c)
    {
        int k = c.index % 3;
        float side = k == 1 ? -1f : 1f;
        Vector3 startPos = c.transform.position;
        FaceBlade(c, -side);
        if (k == 2)   // 手首を返してくるっと一回転
        {
            float spin0 = 0f;
            yield return Tween(0.16f, t => { spin0 = Mathf.Lerp(0f, 360f, Smooth(t)); PlaceOnArc(c, startPos, 0.85f, 0.55f, side * 100f + spin0, Smooth(t)); });
        }
        else
        {
            yield return Tween(k == 0 ? 0.11f : 0.08f, t => PlaceOnArc(c, startPos, 0.85f, 0.7f, Mathf.Lerp(0f, side * 110f, Smooth(t)), Smooth(t)));
            if (k == 0) yield return Tween(0.1f, t => PlaceOnArc(c, startPos, 0.85f, 0.7f, side * 110f + Mathf.Sin(t * 36f) * 12f, 1f));   // 手首を返す
        }
        bool struck = false, hit = false;
        TrailOn(c);
        yield return Tween(0.07f, t =>
        {
            float sweep = Mathf.Lerp(side * (k == 2 ? 100f : 110f), -side * 60f, EaseIn(t));
            PlaceOnArc(c, startPos, Mathf.Lerp(0.85f, 1.1f, t), Mathf.Lerp(0.7f, 0.45f, t), sweep, 1f);   // 手前へ引き寄せる
            if (!struck && sweep * side <= 0f) { struck = true; hit = c.strike(); }
        });
        if (!struck) hit = c.strike();
        if (hit) yield return new WaitForSeconds(HitStopTime);
        TrailOff(c);
    }

    // 鍬：耕す。高く振り上げて上で重そうに止め（ぷるぷる震える）、真下へ打ち下ろし、刺さったまま一瞬止まって（土が跳ねる）、ぐっと引き抜く
    static IEnumerator Till(MeleeMotionContext c)
    {
        float side = c.index % 2 == 0 ? 1f : -1f;
        Vector3 startPos = c.transform.position;
        yield return Tween(First(c) ? 0.2f : 0.15f, t => PlaceOnArc(c, startPos, 0.95f, 0.85f, Mathf.Lerp(-side * 20f, -side * 155f, Smooth(t)), Smooth(t)));
        if (First(c)) yield return Tween(0.14f, t => PlaceOnArc(c, startPos, 0.95f, 0.85f, -side * (155f + 6f * t) + 4f * Jit(8.4f), 1f));
        TrailOn(c);
        yield return Tween(0.07f, t => PlaceOnArc(c, startPos, 0.95f, 0.85f, Mathf.Lerp(-side * (First(c) ? 161f : 155f), side * 8f, EaseIn(t)), 1f));
        bool hit = c.strike();
        if (c.shake) CameraShake.Shake(hit ? 0.04f : 0.025f, 0.09f);
        Vector3 at = c.targetPos();
        SkillParticles.Burst(at, new Color(0.55f, 0.42f, 0.28f, 0.95f), 10, 2.6f, 0.35f, 0.07f, 4f);   // 土が跳ねる
        TrailOff(c);
        Vector3 s = c.baseScale;
        c.transform.localScale = new Vector3(s.x * 1.12f, s.y * 0.88f, s.z);
        yield return new WaitForSeconds(0.13f + (hit ? HitStopTime : 0f));   // 刺さって止まる
        Vector3 from = c.transform.position;
        yield return Tween(0.12f, t =>   // 引き抜く
        {
            c.transform.position = Vector3.Lerp(from, from - (Vector3)(c.dir * 0.35f * c.size) + new Vector3(0f, 0.1f, 0f), EaseOut(t));
            c.transform.localScale = Vector3.Lerp(new Vector3(s.x * 1.12f, s.y * 0.88f, s.z), s, EaseOut(t));
        });
    }

    // 板盾：身を縮めてがたがた震え、半歩ずつ詰めて、どんと押す → すぐ盾を立て直す
    static IEnumerator Press(MeleeMotionContext c)
    {
        Vector3 startPos = c.transform.position;
        float face = c.angleOf(new Vector2(-c.dir.y, c.dir.x));
        Vector3 s = c.baseScale;
        Vector3 P(float back) => c.targetPos() - (Vector3)(c.dir * back * c.size);
        yield return Tween(0.09f, t => { c.transform.position = Vector3.Lerp(startPos, P(0.8f), Smooth(t)); c.setRotation(Mathf.LerpAngle(c.startAngle, face, Smooth(t))); });
        if (First(c)) yield return Tween(0.09f, t =>
        {
            c.transform.position = P(0.8f) + (Vector3)(new Vector2(Jit(9.2f), Jit(1.4f)) * 0.016f);
            c.transform.localScale = new Vector3(s.x * (1f + 0.06f * t), s.y * (1f - 0.08f * t), s.z);
        });
        yield return Tween(0.06f, t => { c.transform.position = Vector3.Lerp(P(0.8f), P(0.6f), EaseOut(t)); c.transform.localScale = s; });   // 半歩
        yield return new WaitForSeconds(0.04f);
        yield return Tween(0.06f, t => { c.transform.position = Vector3.Lerp(P(0.6f), P(0.15f), EaseIn(t)); c.transform.localScale = s * Mathf.Lerp(1f, 1.15f, t); });
        bool hit = c.strike();
        if (c.shake) CameraShake.Shake(hit ? 0.03f : 0.015f, 0.08f);
        if (hit) yield return new WaitForSeconds(HitStopTime);
        Vector3 from = c.transform.position;
        yield return Tween(0.09f, t => { c.transform.position = Vector3.Lerp(from, P(0.5f), EaseOut(t)); c.transform.localScale = s * Mathf.Lerp(1.15f, 1f, EaseOut(t)); });
    }

    // ★ 2026-12-15 大樹薙ぎの大剣（守り人）：肩の上の後ろへ担いで踏ん張る（葉が集まる）→ 大きく横に薙ぐ（葉と草が舞う）
    //   → 勢いのまま地面に食い込み（土が跳ねる）、こらえて引き抜く
    static readonly Color LeafColor = new Color(0.55f, 0.9f, 0.45f, 0.95f);
    static IEnumerator Cleave(MeleeMotionContext c)
    {
        float side = c.index % 2 == 0 ? 1f : -1f;
        Vector3 startPos = c.transform.position;
        const float back = 1.3f, reach = 1.15f;
        // 担ぐ：ゆっくり重く、肩の上の後ろまで
        yield return Tween(First(c) ? 0.3f : 0.22f, t =>
            PlaceOnArc(c, startPos, back, reach, Mathf.Lerp(-side * 40f, -side * 165f, Smooth(t)), Smooth(t)));
        // 踏ん張る：震えながら力をためる。葉が剣へ集まる
        if (c.transform != null) SkillParticles.Gather(c.transform.position, LeafColor, 0.6f, 0.16f, c.transform);
        yield return Tween(0.16f, t => PlaceOnArc(c, startPos, back, reach, -side * (165f + 8f * t) + 4f * Jit(3.3f), 1f));
        // 薙ぐ：真ん中を通った瞬間に当てる。葉と草が振る向きへ舞う
        bool struck = false, hit = false;
        TrailOn(c);
        yield return Tween(0.15f, t =>
        {
            float sweep = Mathf.Lerp(-side * 173f, side * 120f, t < 0.5f ? EaseIn(t * 2f) * 0.5f : 0.5f + EaseOut((t - 0.5f) * 2f) * 0.5f);
            PlaceOnArc(c, startPos, back, reach, sweep, 1f);
            if (!struck && sweep * side >= 0f)
            {
                struck = true;
                hit = c.strike();
                if (c.shake) CameraShake.Shake(hit ? 0.05f : 0.03f, 0.12f);
                if (c.transform != null)
                {
                    SkillParticles.Burst(c.transform.position, LeafColor, 12, 3.2f, 0.45f, 0.07f, 2f);
                    SkillParticles.Burst(c.transform.position, new Color(0.85f, 0.95f, 0.55f, 0.9f), 6, 2.2f, 0.35f, 0.05f, 1f);
                }
            }
        });
        if (!struck) hit = c.strike();
        if (hit) yield return new WaitForSeconds(HitStopTime * 1.5f);
        TrailOff(c);
        if (c.transform == null) yield break;
        // 食い込む：勢いで下へ。剣先が地面に刺さる
        Vector3 from = c.transform.position; float a0 = c.transform.eulerAngles.z;
        Vector3 ground = from + Vector3.down * 0.22f * c.size + (Vector3)(c.dir * 0.08f * c.size);
        float stuckAng = c.angleOf((Vector2.down + c.dir * 0.45f).normalized);
        yield return Tween(0.08f, t =>
        {
            c.transform.position = Vector3.Lerp(from, ground, EaseIn(t));
            c.setRotation(Mathf.LerpAngle(a0, stuckAng, EaseIn(t)));
        });
        SkillParticles.Burst(ground + Vector3.down * 0.15f * c.size, new Color(0.55f, 0.42f, 0.28f, 0.95f), 10, 2.4f, 0.35f, 0.07f, 4f);   // 土が跳ねる
        if (c.shake) CameraShake.Shake(0.02f, 0.06f);
        yield return Tween(0.16f, t => c.transform.position = ground + (Vector3)(new Vector2(Jit(6.1f), Jit(2.7f)) * 0.012f));   // こらえる
        if (c.stayStuck) { c.transform.position = ground; yield break; }
        // 引き抜く
        yield return Tween(0.14f, t =>
        {
            c.transform.position = Vector3.Lerp(ground, ground + Vector3.up * 0.2f * c.size - (Vector3)(c.dir * 0.12f * c.size), EaseOut(t));
            c.setRotation(Mathf.LerpAngle(stuckAng, stuckAng + side * 25f, EaseOut(t)));
        });
    }

    // ねらう瞬間の剣先の光
    static void Glint(MeleeMotionContext c)
    {
        if (c.transform == null) return;
        SkillFx.Burst(c.transform.position, 0.45f, 0.1f, new Color(1f, 1f, 1f, 0.9f), 0.1f, SkillFx.Glow, "Effect", 9);
    }

    // ★ 2026-12-08（2）構えた所の大きな光（ボスの剣）：光が縮んで剣先に集まり、輪が広がる
    static void GlintBig(MeleeMotionContext c)
    {
        if (c.transform == null) return;
        SkillFx.Burst(c.transform.position, 1.1f, 0.15f, new Color(1f, 0.97f, 0.8f, 0.95f), 0.16f, SkillFx.Glow, "Effect", 9);
        SkillFx.Burst(c.transform.position, 0.2f, 1.3f, new Color(1f, 0.95f, 0.7f, 0.5f), 0.22f, SkillFx.Glow, "Effect", 8);
    }
    // ━━━ ★ 2026-12-19 2 章のふつうの武器（エルフらしく静か・しなやか・葉と光。1 章の力任せ・道具の手つきと分ける）━━━
    static readonly Color ElfLight = new Color(0.75f, 1f, 0.7f, 0.9f);

    // 弧の上に置いて、さらに武器を自分の軸で回す（くるりと回る・逆手）
    static void PlaceSpin(MeleeMotionContext c, Vector3 startPos, float pivotBack, float reach, float sweep, float blend, float extra)
    {
        PlaceOnArc(c, startPos, pivotBack, reach, sweep, blend);
        c.setRotation(c.angleOf(Rotate(c.dir, sweep)) + extra);
    }
    static Vector3 Tip(MeleeMotionContext c, float along = 0.3f) => c.transform.position + (Vector3)(c.dir * along * c.size);

    // 葉擦れの短剣（エルフの剣士）：逆手に持ち、くるりと回りながら左右に小さく速く 4 回 → 最後だけ大きく横へ払う。振るたびに葉が舞う
    static IEnumerator DaggerDance(MeleeMotionContext c)
    {
        int k = c.index % 5;
        bool last = k == 4;
        float side = k % 2 == 0 ? 1f : -1f;
        Vector3 startPos = c.transform.position;
        float back = 0.6f, reach = last ? 0.7f : 0.48f;
        float a0 = side * (last ? 150f : 80f), a1 = -side * (last ? 115f : 55f);
        const float Reverse = 180f;   // 逆手：刃を手前へ向けて持つ
        if (First(c))   // くるりと一回転しながら構える
            yield return Tween(0.16f, t => PlaceSpin(c, startPos, back, reach, Mathf.Lerp(0f, a0, Smooth(t)), Smooth(t), Reverse + side * 360f * (1f - Smooth(t))));
        else if (last)  // 最後：少し大きく引いて、一瞬ためる
        {
            yield return Tween(0.1f, t => PlaceSpin(c, startPos, back, reach, Mathf.Lerp(-a0 * 0.4f, a0, Smooth(t)), Smooth(t), Reverse));
            yield return Tween(0.06f, t => PlaceSpin(c, startPos, back, reach, a0 + Mathf.Sin(t * 30f) * 4f, 1f, Reverse));
        }
        else yield return Tween(0.05f, t => PlaceSpin(c, startPos, back, reach, Mathf.Lerp(-a0 * 0.5f, a0, Smooth(t)), Smooth(t), Reverse));
        bool struck = false, hit = false;
        TrailOn(c);
        yield return Tween(last ? 0.08f : 0.045f, t =>
        {
            float a = Mathf.Lerp(a0, a1, EaseIn(t));
            PlaceSpin(c, startPos, back, reach, a, 1f, Reverse);
            if (!struck && a * side <= 0f)
            {
                struck = true; hit = c.strike();
                if (c.transform != null) LeafDrift.Spawn(c.transform.position, Rotate(c.dir, -side * 90f), last ? 2.4f : 1.6f, last ? 4 : 1);
            }
        });
        if (!struck) hit = c.strike();
        if (hit) yield return new WaitForSeconds(HitStopTime);
        if (last) yield return Tween(0.12f, t => PlaceSpin(c, startPos, back, reach, Mathf.Lerp(a1, a1 * 1.1f, EaseOut(t)), 1f, Reverse));   // 払い切って止まる
        TrailOff(c);
    }

    // 森騎士の長剣（エルフの騎士）：切っ先を相手へ向けて顔の横に水平に構え、切っ先に光が集まる →
    //   一直線に深く突き出す（光の筋が伸びる）→ 一瞬止めて引き戻し、剣を立てて構え直す
    static IEnumerator KnightThrust(MeleeMotionContext c)
    {
        Vector3 startPos = c.transform.position;
        float aim = c.angleOf(c.dir);
        Vector2 perp = new Vector2(-c.dir.y, c.dir.x);
        float side = c.index % 2 == 0 ? 1f : -1f;
        Vector3 Back() => c.targetPos() - (Vector3)(c.dir * 1.05f * c.size) + (Vector3)(perp * side * 0.14f * c.size);
        Vector3 Front() => c.targetPos() + (Vector3)(c.dir * 0.15f * c.size);
        yield return Tween(First(c) ? 0.14f : 0.1f, t => { c.transform.position = Vector3.Lerp(startPos, Back(), Smooth(t)); c.setRotation(Mathf.LerpAngle(c.startAngle, aim, Smooth(t))); });
        if (c.transform != null) SkillParticles.Gather(Tip(c, 0.35f), ElfLight, 0.4f, 0.16f, c.transform);
        yield return Tween(First(c) ? 0.16f : 0.1f, t => c.transform.position = Back() + (Vector3)(c.dir * -0.04f * Smooth(t) * c.size));   // 光をためる（ほんの少し引く）
        Glint(c);
        TrailOn(c);
        Vector3 from = c.transform.position;
        yield return Tween(0.06f, t => c.transform.position = Vector3.Lerp(from, Front(), EaseIn(t)));
        bool hit = c.strike();
        if (c.transform != null)
        {
            Vector3 tip = Tip(c, 0.35f);
            SkillFx.Beam(tip, tip + (Vector3)(c.dir * 1.6f), new Color(0.85f, 1f, 0.8f, 0.8f), 0.18f, 0.16f);   // 光の筋が伸びる
        }
        yield return new WaitForSeconds((hit ? HitStopTime : 0f) + 0.1f);   // 突き切って止める
        TrailOff(c);
        Vector3 end = c.transform.position;
        float up = c.angleOf(Vector2.up);
        yield return Tween(0.14f, t =>
        {
            c.transform.position = Vector3.Lerp(end, c.targetPos() - (Vector3)(c.dir * 0.75f * c.size), EaseOut(t));
            c.setRotation(Mathf.LerpAngle(aim, up, Smooth(t)));   // 剣を立てる
        });
    }

    // 葉守りの短剣（障壁番）：胸の前で短剣を立てて待ち、来たら短く鋭く斜めに払う（切った所に葉の光が散る）→ すぐ立て直す
    static IEnumerator LeafParry(MeleeMotionContext c)
    {
        float side = c.index % 2 == 0 ? 1f : -1f;
        Vector3 startPos = c.transform.position;
        const float back = 0.55f, reach = 0.4f;
        yield return Tween(0.07f, t => PlaceOnArc(c, startPos, back, reach, Mathf.Lerp(0f, side * 35f, Smooth(t)), Smooth(t)));   // 立てて構える
        yield return new WaitForSeconds(0.03f);
        bool struck = false, hit = false;
        TrailOn(c);
        yield return Tween(0.04f, t =>
        {
            float a = Mathf.Lerp(side * 35f, -side * 50f, EaseIn(t));
            PlaceOnArc(c, startPos, back, reach, a, 1f);
            if (!struck && a * side <= 0f)
            {
                struck = true; hit = c.strike();
                Vector3 at = c.transform.position + (Vector3)(c.dir * 0.2f * c.size);
                SkillFx.Burst(at, 0.15f, 0.7f, new Color(0.8f, 1f, 0.75f, 0.85f), 0.16f, SkillFx.Glow);
                LeafDrift.Spawn(at, Rotate(c.dir, side * 70f), 1.4f, 2);
            }
        });
        if (!struck) hit = c.strike();
        if (hit) yield return new WaitForSeconds(HitStopTime);
        TrailOff(c);
        yield return Tween(0.07f, t => PlaceOnArc(c, startPos, back, reach, Mathf.Lerp(-side * 50f, side * 10f, Smooth(t)), 1f));   // すぐ立て直す
    }

    // 対の近衛剣（近衛）：2 本を胸の前で交差させて構え → 左右へ開きながら同時にそれぞれの相手へ突く → 交差に戻す。
    //   本体（index が偶数）と写し（奇数）で向きが逆になり、交差して見える
    static IEnumerator TwinThrust(MeleeMotionContext c)
    {
        float side = c.index % 2 == 0 ? 1f : -1f;
        Vector3 startPos = c.transform.position;
        Vector2 perp = new Vector2(-c.dir.y, c.dir.x);
        float aim = c.angleOf(c.dir);
        float cross = aim + side * 38f;   // 交差：切っ先が反対側へ倒れる
        Vector3 Cross() => c.targetPos() - (Vector3)(c.dir * 0.95f * c.size) - (Vector3)(perp * side * 0.1f * c.size);
        Vector3 Front() => c.targetPos() - (Vector3)(c.dir * 0.05f * c.size) + (Vector3)(perp * side * 0.06f * c.size);
        yield return Tween(First(c) ? 0.14f : 0.1f, t => { c.transform.position = Vector3.Lerp(startPos, Cross(), Smooth(t)); c.setRotation(Mathf.LerpAngle(c.startAngle, cross, Smooth(t))); });
        if (side > 0f) Glint(c);   // 交差した所がきらっと光る（1 本だけ）
        yield return new WaitForSeconds(First(c) ? 0.1f : 0.05f);
        TrailOn(c);
        yield return Tween(0.06f, t => { c.transform.position = Vector3.Lerp(Cross(), Front(), EaseIn(t)); c.setRotation(Mathf.LerpAngle(cross, aim, EaseOut(t))); });
        bool hit = c.strike();
        yield return new WaitForSeconds((hit ? HitStopTime : 0f) + 0.05f);
        TrailOff(c);
        Vector3 end = c.transform.position;
        yield return Tween(0.09f, t => { c.transform.position = Vector3.Lerp(end, Cross(), EaseOut(t)); c.setRotation(Mathf.LerpAngle(aim, cross, Smooth(t))); });
    }

    // 白枝の近衛剣（王子の分身）：細い剣を立てて構え、払う → 切っ先で小さく円を描いて戻る。
    //   反対側の分身の剣も鏡写しに同じ動きで払う（MeleeWeapon.EchoMirror。分身の剣は当たりを出さない）
    static IEnumerator MirrorParry(MeleeMotionContext c)
    {
        float side = c.index % 2 == 0 ? 1f : -1f;
        Vector3 startPos = c.transform.position;
        const float back = 0.6f, reach = 0.5f;
        yield return Tween(0.08f, t => PlaceOnArc(c, startPos, back, reach, Mathf.Lerp(0f, side * 45f, Smooth(t)), Smooth(t)));
        yield return new WaitForSeconds(0.03f);
        bool struck = false, hit = false;
        TrailOn(c);
        yield return Tween(0.05f, t =>
        {
            float a = Mathf.Lerp(side * 45f, -side * 45f, EaseIn(t));
            PlaceOnArc(c, startPos, back, reach, a, 1f);
            if (!struck && a * side <= 0f) { struck = true; hit = c.strike(); }
        });
        if (!struck) hit = c.strike();
        if (hit) yield return new WaitForSeconds(HitStopTime);
        TrailOff(c);
        // 切っ先で小さく円を描く
        Vector3 center = c.transform.position;
        float baseRot = c.angleOf(Rotate(c.dir, -side * 45f));
        yield return Tween(0.16f, t =>
        {
            float ang = t * Mathf.PI * 2f * side;
            c.transform.position = center + new Vector3(Mathf.Cos(ang) - 1f, Mathf.Sin(ang), 0f) * 0.05f * c.size;
            c.setRotation(baseRot + Mathf.Sin(t * Mathf.PI * 2f) * 10f);
        });
    }

    // ━━━ ★ 2026-12-23 3 章（ドワーフらしく重い・確か・職人の手つき。飾りは火花・石のかけら・土ぼこり・赤熱の光）━━━
    public static readonly Color Spark = new Color(1f, 0.78f, 0.35f, 0.95f);
    public static readonly Color Heat = new Color(1f, 0.42f, 0.18f, 0.9f);
    static readonly Color RockChip = new Color(0.58f, 0.52f, 0.46f, 0.95f);
    static readonly Color Dust = new Color(0.62f, 0.52f, 0.4f, 0.8f);
    static readonly Color RuneBlue = new Color(0.5f, 0.85f, 1f, 0.9f);

    static void Sparks(Vector3 at, int n, float speed = 3f) => SkillParticles.Burst(at, Spark, n, speed, 0.3f, 0.05f, 3f);
    static void Chips(Vector3 at, int n) => SkillParticles.Burst(at, RockChip, n, 2.4f, 0.4f, 0.07f, 5f);
    static void DustPuff(Vector3 at, int n = 8) => SkillParticles.Burst(at, Dust, n, 1.6f, 0.45f, 0.09f, -0.5f);
    static void HeatGlow(MeleeMotionContext c, float size, float time)
    {
        if (c.transform == null) return;
        SkillFx.Burst(c.transform.position, size * 0.4f, size, SkillFx.A(Heat, 0.7f), time, SkillFx.Glow, "Effect", 9);
    }

    // 鉱山用つるはし（鉱夫）：肩の上から短く速く打ち下ろす（2 回で 1 組）。当たるたびに石のかけらと火花。2 回目の後こつんと引き抜く
    static IEnumerator PickDig(MeleeMotionContext c)
    {
        float side = 1f;   // いつも同じ肩から（左右に振らない）
        bool second = c.index % 2 == 1;
        Vector3 startPos = c.transform.position;
        FaceBlade(c, side);
        yield return Tween(First(c) ? 0.12f : 0.07f, t => PlaceOnArc(c, startPos, 0.85f, 0.7f, Mathf.Lerp(-side * 20f, -side * 120f, Smooth(t)), Smooth(t)));
        if (First(c)) yield return Tween(0.08f, t => PlaceOnArc(c, startPos, 0.85f, 0.7f, -side * (120f + 5f * t) + 3f * Jit(7.3f), 1f));
        TrailOn(c);
        yield return Tween(0.055f, t => PlaceOnArc(c, startPos, 0.85f, 0.7f, Mathf.Lerp(-side * 122f, side * 10f, EaseIn(t)), 1f));
        bool hit = c.strike();
        if (c.shake) CameraShake.Shake(hit ? 0.02f : 0.012f, 0.05f);
        if (c.transform != null) { Vector3 at = c.transform.position + (Vector3)(c.dir * 0.25f * c.size); Sparks(at, 5); Chips(at, 4); }
        TrailOff(c);
        yield return new WaitForSeconds(0.05f + (hit ? HitStopTime : 0f));   // 刺さる
        if (!second || c.transform == null) yield break;
        Vector3 from = c.transform.position;
        float a0 = c.transform.eulerAngles.z;
        yield return Tween(0.1f, t =>   // こつんと引き抜く（手前へこじる）
        {
            c.transform.position = Vector3.Lerp(from, from - (Vector3)(c.dir * 0.25f * c.size) + Vector3.up * 0.06f, EaseOut(t));
            c.setRotation(a0 + side * 20f * Mathf.Sin(t * Mathf.PI));
        });
    }

    // 鉄槌（鍛冶屋）：頭の上で一瞬止め（槌の頭が赤く光る）→ 真下へ打ち下ろす → 火花が散り、金床の上のように小さく一度跳ね返る
    static IEnumerator ForgeStrike(MeleeMotionContext c)
    {
        float side = c.index % 2 == 0 ? 1f : -1f;
        Vector3 startPos = c.transform.position;
        FaceBlade(c, side);
        yield return Tween(First(c) ? 0.2f : 0.15f, t => PlaceOnArc(c, startPos, 0.95f, 0.8f, Mathf.Lerp(-side * 30f, -side * 150f, Smooth(t)), Smooth(t)));
        HeatGlow(c, 0.55f, 0.22f);
        yield return Tween(First(c) ? 0.16f : 0.1f, t => PlaceOnArc(c, startPos, 0.95f, 0.8f, -side * (150f + 4f * t) + 2f * Jit(5.9f), 1f));   // 止めて、赤く光る
        TrailOn(c);
        yield return Tween(0.07f, t => PlaceOnArc(c, startPos, 0.95f, 0.8f, Mathf.Lerp(-side * 154f, side * 5f, EaseIn(t)), 1f));
        bool hit = c.strike();
        if (c.shake) CameraShake.Shake(hit ? 0.04f : 0.025f, 0.09f);
        TrailOff(c);
        if (c.transform == null) yield break;
        Vector3 at = c.transform.position + (Vector3)(c.dir * 0.2f * c.size);
        Sparks(at, 12, 3.6f);
        SkillFx.Burst(at, 0.15f, 0.8f, SkillFx.A(Spark, 0.8f), 0.14f, SkillFx.Glow, "Effect", 9);
        Vector3 s = c.baseScale;
        c.transform.localScale = new Vector3(s.x * 1.15f, s.y * 0.85f, s.z);
        if (hit) yield return new WaitForSeconds(HitStopTime);
        Vector3 from = c.transform.position;
        yield return Tween(0.14f, t =>   // 金床で跳ね返るように、小さく一度跳ねる
        {
            c.transform.position = from + Vector3.up * 0.12f * c.size * Mathf.Sin(t * Mathf.PI);
            c.transform.localScale = Vector3.Lerp(new Vector3(s.x * 1.15f, s.y * 0.85f, s.z), s, EaseOut(t));
        });
    }

    // 破城棍（鉱山の親方・ボス）：両手で背中へ担ぎ、ぐぐっと沈んでためる（棍が赤熱・足元の小石が浮く）→ 真上から叩きつけ、
    //   地割れが前へ走る（大きく揺れる）→ 刺さったまま止まり、ひねって引き抜く。ボスの武器なので極端に分かりやすく
    static IEnumerator GroundBreak(MeleeMotionContext c)
    {
        float side = c.index % 2 == 0 ? 1f : -1f;
        Vector3 startPos = c.transform.position;
        FaceBlade(c, side);
        const float back = 1.0f, reach = 0.9f;
        yield return Tween(First(c) ? 0.28f : 0.2f, t => PlaceOnArc(c, startPos, back, reach, Mathf.Lerp(-side * 30f, -side * 170f, Smooth(t)), Smooth(t)));
        if (c.transform != null)
        {
            SkillParticles.Gather(c.transform.position, Heat, 0.55f, 0.22f, c.transform);
            HeatGlow(c, 0.9f, 0.3f);
            Vector3 feet = c.origin != null ? c.origin() : c.targetPos() - (Vector3)(c.dir * back * c.size);
            SkillParticles.Burst(feet + Vector3.down * 0.15f, RockChip, 6, 0.8f, 0.5f, 0.06f, -2.5f);   // 足元の小石が浮く
        }
        Vector3 s = c.baseScale;
        yield return Tween(First(c) ? 0.24f : 0.16f, t =>   // ぐぐっと沈む（震えが強くなる）
        {
            PlaceOnArc(c, startPos, back, reach, -side * (170f + 6f * t) + 5f * t * Jit(2.9f), 1f);
            c.transform.position += Vector3.down * 0.06f * c.size * Smooth(t);
        });
        TrailOn(c);
        yield return Tween(0.08f, t => PlaceOnArc(c, startPos, back, reach, Mathf.Lerp(-side * 176f, side * 5f, EaseIn(t)), 1f));
        bool hit = c.strike();
        if (c.shake) CameraShake.Shake(hit ? 0.07f : 0.05f, 0.16f);
        TrailOff(c);
        if (c.transform == null) yield break;
        Vector3 at = c.transform.position + (Vector3)(c.dir * 0.25f * c.size);
        Chips(at, 12); Sparks(at, 8, 3.2f); DustPuff(at, 10);
        SkillFx.Beam(at, at + (Vector3)(c.dir * 1.8f), new Color(0.35f, 0.24f, 0.16f, 0.85f), 0.35f, 0.16f);   // 地割れが前へ走る
        SkillFx.Burst(at, 0.3f, 1.6f, SkillFx.A(Heat, 0.6f), 0.25f, SkillFx.Glow, "Effect", 8);
        c.transform.localScale = new Vector3(s.x * 1.14f, s.y * 0.86f, s.z);
        if (c.stayStuck) { yield return new WaitForSeconds(0.12f); c.transform.localScale = s; yield break; }   // ★ 2026-12-23 親方の地割り：刺さったまま終わる（BossMovement が揺すって引き抜く）
        yield return new WaitForSeconds(0.2f + (hit ? HitStopTime : 0f));   // 刺さったまま止まる
        Vector3 from = c.transform.position; float a0 = c.transform.eulerAngles.z;
        yield return Tween(0.16f, t =>   // ひねって引き抜く
        {
            c.transform.position = Vector3.Lerp(from, from + Vector3.up * 0.15f * c.size - (Vector3)(c.dir * 0.2f * c.size), EaseOut(t));
            c.setRotation(a0 + side * 30f * Mathf.Sin(t * Mathf.PI));
            c.transform.localScale = Vector3.Lerp(new Vector3(s.x * 1.14f, s.y * 0.86f, s.z), s, EaseOut(t));
        });
    }

    // 鉄輪刃（鍛冶の名工・ボス）：輪を体の前に立てて回す（回し始めは赤熱の光の輪・回るほど火花）→ 頭の上から叩きつけ、火花が大きく散る
    //   （弾を受けて数秒回る動きは MeleeWeapon.SpinGuard。ここはふつうの一撃）
    static IEnumerator RingSpin(MeleeMotionContext c)
    {
        float side = c.index % 2 == 0 ? 1f : -1f;
        Vector3 startPos = c.transform.position;
        Vector3 Front() => c.targetPos() - (Vector3)(c.dir * 0.8f * c.size);
        float a0 = c.startAngle;
        HeatGlow(c, 1.1f, 0.3f);
        float spinT = First(c) ? 0.36f : 0.26f;
        yield return Tween(spinT, t =>   // 立てて回す（だんだん速く）
        {
            c.transform.position = Vector3.Lerp(startPos, Front() + Vector3.up * 0.15f * c.size, Smooth(t));
            c.setRotation(a0 + side * 540f * EaseIn(t));
            if (c.transform != null && Random.value < 0.2f + 0.6f * t) SkillParticles.Burst(c.transform.position + (Vector3)Random.insideUnitCircle * 0.25f * c.size, Spark, 1, 2.2f, 0.25f, 0.05f, 2f);
        });
        // 頭の上から叩きつける
        Vector3 top = c.transform.position + Vector3.up * 0.25f * c.size;
        Vector3 down = c.targetPos() - (Vector3)(c.dir * 0.15f * c.size);
        float aTop = c.transform.eulerAngles.z;
        yield return Tween(0.08f, t => c.transform.position = Vector3.Lerp(c.transform.position, top, Smooth(t)));
        TrailOn(c);
        yield return Tween(0.07f, t => { c.transform.position = Vector3.Lerp(top, down, EaseIn(t)); c.setRotation(aTop + side * 90f * EaseIn(t)); });
        bool hit = c.strike();
        if (c.shake) CameraShake.Shake(hit ? 0.05f : 0.03f, 0.1f);
        TrailOff(c);
        if (c.transform == null) yield break;
        Sparks(c.transform.position, 16, 4f);
        SkillFx.Burst(c.transform.position, 0.2f, 1.2f, SkillFx.A(Spark, 0.75f), 0.18f, SkillFx.Glow, "Effect", 9);
        if (hit) yield return new WaitForSeconds(HitStopTime);
        Vector3 from = c.transform.position;
        yield return Tween(0.12f, t => c.transform.position = Vector3.Lerp(from, c.targetPos() - (Vector3)(c.dir * 0.6f * c.size), EaseOut(t)));
    }

    // 鉄球鎖：頭の上で鉄球をぐるりと回して勢いをつけ（回るほど速く）→ 大きな弧で払う → 鎖がたるんで戻る
    static IEnumerator FlailSwing(MeleeMotionContext c)
    {
        float side = c.index % 2 == 0 ? 1f : -1f;
        Vector3 startPos = c.transform.position;
        const float back = 1.2f, reach = 1.05f;
        // 頭の上で回す：持ち主の頭の上を中心に、小さな円をだんだん速く
        Vector3 Hub() => (c.origin != null ? c.origin() : c.targetPos() - (Vector3)(c.dir * back * c.size)) + Vector3.up * 0.35f * c.size;
        float turns = First(c) ? 1.5f : 1f, spinT = First(c) ? 0.36f : 0.24f;
        yield return Tween(spinT, t =>
        {
            float ang = side * turns * Mathf.PI * 2f * EaseIn(t);
            Vector2 d = new Vector2(Mathf.Cos(ang), Mathf.Sin(ang) * 0.45f);
            Vector3 pos = Hub() + (Vector3)(d * 0.4f * c.size);
            c.transform.position = Vector3.Lerp(startPos, pos, Smooth(t * 3f));
            c.setRotation(c.angleOf(d));
        });
        // 払う（広い弧。真ん中で当てる）
        Vector3 from0 = c.transform.position;
        bool struck = false, hit = false;
        TrailOn(c);
        yield return Tween(0.14f, t =>
        {
            float sweep = Mathf.Lerp(-side * 135f, side * 130f, t < 0.5f ? EaseIn(t * 2f) * 0.5f : 0.5f + EaseOut((t - 0.5f) * 2f) * 0.5f);
            PlaceOnArc(c, from0, back, reach, sweep, Smooth(t * 4f));
            if (!struck && sweep * side >= 0f)
            {
                struck = true; hit = c.strike();
                if (c.shake) CameraShake.Shake(hit ? 0.035f : 0.018f, 0.08f);
                if (c.transform != null) Sparks(c.transform.position, 6);
            }
        });
        if (!struck) hit = c.strike();
        if (hit) yield return new WaitForSeconds(HitStopTime);
        TrailOff(c);
        if (c.transform == null) yield break;
        // 鎖がたるむ：勢いが抜けて、下へだらんと落ちて揺れる
        Vector3 from = c.transform.position; float a1 = c.transform.eulerAngles.z;
        yield return Tween(0.2f, t =>
        {
            c.transform.position = from + Vector3.down * 0.18f * c.size * EaseOut(t);
            c.setRotation(Mathf.LerpAngle(a1, c.angleOf(Vector2.down), EaseOut(t)) + 14f * Mathf.Sin(t * 14f) * (1f - t));
        });
    }

    // 鉄の大盾（坑道の衛兵）：盾を地面にどしんと立てて腰を落とす（土ぼこり）→ 一歩踏み込んで盾ごと叩きつける → すぐ据え直す
    static IEnumerator WallBash(MeleeMotionContext c)
    {
        Vector3 startPos = c.transform.position;
        float face = c.angleOf(new Vector2(-c.dir.y, c.dir.x));
        Vector3 s = c.baseScale;
        Vector3 P(float back) => c.targetPos() - (Vector3)(c.dir * back * c.size);
        yield return Tween(First(c) ? 0.12f : 0.09f, t => { c.transform.position = Vector3.Lerp(startPos, P(0.8f) + Vector3.up * 0.06f, Smooth(t)); c.setRotation(Mathf.LerpAngle(c.startAngle, face, Smooth(t))); });
        yield return Tween(0.05f, t => c.transform.position = P(0.8f) + Vector3.up * 0.06f * (1f - EaseIn(t)));   // どしんと据える
        if (c.shake) CameraShake.Shake(0.012f, 0.05f);
        if (c.transform != null) DustPuff(c.transform.position + Vector3.down * 0.2f * c.size, 6);
        c.transform.localScale = new Vector3(s.x * 1.06f, s.y * 0.94f, s.z);
        yield return new WaitForSeconds(First(c) ? 0.12f : 0.06f);   // 腰を落として踏ん張る
        yield return Tween(0.07f, t => { c.transform.position = Vector3.Lerp(P(0.8f), P(0.12f), EaseIn(t)); c.transform.localScale = Vector3.Lerp(new Vector3(s.x * 1.06f, s.y * 0.94f, s.z), s * 1.15f, t); });
        bool hit = c.strike();
        if (c.shake) CameraShake.Shake(hit ? 0.035f : 0.018f, 0.08f);
        if (c.transform != null) Sparks(c.transform.position + (Vector3)(c.dir * 0.15f * c.size), hit ? 6 : 3);
        if (hit) yield return new WaitForSeconds(HitStopTime);
        Vector3 from = c.transform.position;
        yield return Tween(0.1f, t => { c.transform.position = Vector3.Lerp(from, P(0.5f), EaseOut(t)); c.transform.localScale = Vector3.Lerp(s * 1.15f, s, EaseOut(t)); });
    }

    // 魔法盾（ルーン刻み）：盾の面のルーンが光って浮かぶ → 短く押し出し、光の輪が広がる
    static IEnumerator RuneWard(MeleeMotionContext c)
    {
        Vector3 startPos = c.transform.position;
        float face = c.angleOf(new Vector2(-c.dir.y, c.dir.x));
        Vector3 s = c.baseScale;
        Vector3 P(float back) => c.targetPos() - (Vector3)(c.dir * back * c.size);
        yield return Tween(First(c) ? 0.1f : 0.07f, t => { c.transform.position = Vector3.Lerp(startPos, P(0.7f), Smooth(t)); c.setRotation(Mathf.LerpAngle(c.startAngle, face, Smooth(t))); });
        if (c.transform != null)
        {
            SkillFx.Burst(c.transform.position, 0.5f, 0.25f, SkillFx.A(RuneBlue, 0.85f), First(c) ? 0.16f : 0.1f, SkillFx.Glow, "Effect", 9);   // ルーンが灯る
            SkillParticles.Gather(c.transform.position, RuneBlue, 0.35f, 0.12f, c.transform);
        }
        yield return Tween(First(c) ? 0.12f : 0.07f, t => c.transform.position = P(0.7f) + Vector3.up * 0.04f * Mathf.Sin(t * Mathf.PI));   // ふわっと浮かぶ
        yield return Tween(0.05f, t => { c.transform.position = Vector3.Lerp(P(0.7f), P(0.2f), EaseIn(t)); c.transform.localScale = s * Mathf.Lerp(1f, 1.1f, t); });
        bool hit = c.strike();
        if (c.transform != null) SkillFx.Burst(c.transform.position, 0.2f, 1.1f, SkillFx.A(RuneBlue, 0.6f), 0.2f, SkillFx.Ring, "Effect", 8);   // 光の輪
        if (hit) yield return new WaitForSeconds(HitStopTime);
        Vector3 from = c.transform.position;
        yield return Tween(0.09f, t => { c.transform.position = Vector3.Lerp(from, P(0.45f), EaseOut(t)); c.transform.localScale = Vector3.Lerp(s * 1.1f, s, EaseOut(t)); });
    }

    // 王家の戦旗：竿を高く掲げて旗をなびかせる → 前へ突き下ろして地面に突き立てる（どん・土ぼこり）→ 引き抜いて担ぐ
    static IEnumerator BannerPlant(MeleeMotionContext c)
    {
        Vector3 startPos = c.transform.position;
        float up = c.angleOf(Vector2.up);
        float aim = c.angleOf((c.dir + Vector2.down * 0.35f).normalized);
        Vector3 High() => c.targetPos() - (Vector3)(c.dir * 0.9f * c.size) + Vector3.up * 0.3f * c.size;
        Vector3 Plant() => c.targetPos() - (Vector3)(c.dir * 0.1f * c.size);
        yield return Tween(First(c) ? 0.14f : 0.1f, t => { c.transform.position = Vector3.Lerp(startPos, High(), Smooth(t)); c.setRotation(Mathf.LerpAngle(c.startAngle, up, Smooth(t))); });
        yield return Tween(First(c) ? 0.2f : 0.12f, t => { c.transform.position = High(); c.setRotation(up + 9f * Mathf.Sin(t * 22f)); });   // 旗をなびかせる
        TrailOn(c);
        yield return Tween(0.07f, t => { c.transform.position = Vector3.Lerp(High(), Plant(), EaseIn(t)); c.setRotation(Mathf.LerpAngle(up, aim, EaseIn(t))); });
        bool hit = c.strike();
        if (c.shake) CameraShake.Shake(hit ? 0.03f : 0.02f, 0.08f);
        TrailOff(c);
        if (c.transform == null) yield break;
        DustPuff(c.transform.position + (Vector3)(c.dir * 0.2f * c.size), 8);
        yield return new WaitForSeconds(0.1f + (hit ? HitStopTime : 0f));
        Vector3 from = c.transform.position;
        yield return Tween(0.12f, t => { c.transform.position = Vector3.Lerp(from, c.targetPos() - (Vector3)(c.dir * 0.6f * c.size), EaseOut(t)); c.setRotation(Mathf.LerpAngle(aim, up, Smooth(t))); });
    }
}
