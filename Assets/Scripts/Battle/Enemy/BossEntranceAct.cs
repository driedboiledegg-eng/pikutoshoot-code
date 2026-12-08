using System.Collections.Generic;
using UnityEngine;

// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
// ★ ボスごとの登場の芝居（2026-12-08。docs/BOSS_ACTS_PLAN.md）
//   登場の演出（StageCinematics）でカメラがボスに寄った後、時間をほぼ止めて（ボス以外は動かない・撃たれない）芝居をする。
//   芝居の「決め」の瞬間に、判子「脅威」がどんと押される（StageCinematics が Climax − StampLead から名前の演出を始める）。
//   部品に分けた敵（EnemyPartsVisual）の手・頭・持っている武器を、ここが毎フレーム決める（act～ の欄）。光・土煙もここで、止めた時間の中で動かす。
//   EnemyProfile.entranceAct で種類を選ぶ。今あるのは：
//     SpearSpin（門番）：槍を頭の上へ掲げる → 大きく 2 回まわす（残像）→ 石突きを地面に突き立てる（決め：土煙・揺れ・音）→ 構え直す
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
public class BossEntranceAct : MonoBehaviour
{
    public const float StampLead = 0.38f;   // 名前の演出が始まってから判子が押されるまで（StageCinematics.BossRoutine と同じ）

    EnemyPartsVisual parts;
    EnemyVisualController visual;
    BossEntranceActKind kind;
    float t, length, climax;
    bool climaxed;
    readonly object freeze = new object();
    float face = 1f;                 // プレイヤーのいる側（+1＝右）
    SpriteRenderer weapon;
    int weaponOrder;
    WeaponData weaponData;
    float half;                      // 武器の長さの半分（ワールド）
    Vector3 startPos; float startAngle;
    Vector3 lastPos; float lastAngle;
    float nextGhost;

    public float Climax => climax;
    public float Length => length;

    // 芝居が無い敵は null（今まで通りの演出）
    public static BossEntranceAct Begin(EnemyController e)
    {
        if (e == null || e.profile == null || e.profile.entranceAct == BossEntranceActKind.None) return null;
        EnemyPartsVisual p = e.GetComponent<EnemyPartsVisual>();
        if (p == null || !p.enabled) return null;
        BossEntranceAct a = e.gameObject.AddComponent<BossEntranceAct>();
        a.Setup(p, e.profile.entranceAct);
        return a;
    }

    void Setup(EnemyPartsVisual p, BossEntranceActKind k)
    {
        parts = p;
        visual = GetComponent<EnemyVisualController>();
        kind = k;
        switch (k)
        {
            case BossEntranceActKind.SpearSpin: length = 2.3f; climax = 1.55f; break;
            default: length = 0.01f; climax = 0f; break;
        }
        PlayerController pl = PlayerController.Current;
        if (pl != null) face = pl.transform.position.x >= transform.position.x ? 1f : -1f;
        weapon = visual != null ? visual.GetHeldWeaponRenderer(0) : null;
        weaponData = visual != null ? visual.GetHeldWeaponData(0) : null;
        if (weapon != null && weapon.sprite != null)
        {
            Vector2 size = weapon.sprite.bounds.size;
            half = Mathf.Max(size.x, size.y) * 0.5f * Mathf.Abs(weapon.transform.lossyScale.y);
            startPos = weapon.transform.position; startAngle = weapon.transform.eulerAngles.z;
            weaponOrder = weapon.sortingOrder;
            weapon.sortingOrder = 40;   // 芝居の間は、武器を体・頭より手前に（頭の上でまわす槍が隠れないように）
        }
        SlowMotion.Request(freeze, 0.05f);   // ボス以外はほぼ止まる
        parts.actActive = true;
    }

    void Update()
    {
        if (parts == null) { Destroy(this); return; }
        float dt = Time.unscaledDeltaTime;
        t += dt;
        switch (kind)
        {
            case BossEntranceActKind.SpearSpin: SpearSpin(); break;
        }
        UpdateFx(dt);
        if (t >= length) Destroy(this);
    }

    static float Ease(float k) { k = Mathf.Clamp01(k); return k * k * (3f - 2f * k); }
    static float EaseIn(float k) { k = Mathf.Clamp01(k); return k * k * k; }
    static float K(float a, float b, float x) => Mathf.Clamp01((x - a) / (b - a));

    // ━━━ 門番：槍をまわして突き立てる ━━━
    void SpearSpin()
    {
        Bounds b = parts.BodyBounds;
        Vector3 overhead = new Vector3(b.center.x, b.center.y + b.extents.y * 0.85f, 0f);   // 頭のすぐ上（手が届く所）で、槍の真ん中を持ってまわす
        float flat = EnemyPartsVisual.WeaponAngleFor(weapon, 0f);
        float spinDir = face > 0f ? 1f : -1f;
        float px = 1f / 16f;
        parts.actWeapon = weapon != null;
        parts.actHands = t < 1.25f;   // ①② は両手で槍の真ん中を持つ。③から先は持ち手に付いていく
        Vector3 grip = lastPos == Vector3.zero ? startPos : lastPos;
        parts.actRightHand = grip + new Vector3(0.07f, -0.02f, 0f);
        parts.actLeftHand = grip + new Vector3(-0.07f, -0.02f, 0f);

        if (t < 0.3f)   // ① 頭の上へ掲げる
        {
            float k = Ease(t / 0.3f);
            SetWeapon(Vector3.Lerp(startPos, overhead, k), Mathf.LerpAngle(startAngle, flat, k));
            parts.actRootOffset = new Vector3(0f, Mathf.Round(2f * k) * px, 0f);
            parts.actRootScale = new Vector3(1f, 1f + 0.04f * k, 1f);
        }
        else if (t < 1.25f)   // ② 大きく 2 回まわす（速くなって、最後に少しゆるむ）
        {
            float k = K(0.3f, 1.25f, t);
            float turn = 720f * (k < 0.8f ? Ease(k / 0.8f * 0.5f) * 2f * 0.9f : 0.9f + 0.1f * Ease((k - 0.8f) / 0.2f));
            Vector3 wob = new Vector3(Mathf.Sin(t * 22f) * 0.02f, Mathf.Cos(t * 22f) * 0.015f, 0f);
            SetWeapon(overhead + wob, flat + turn * spinDir);
            parts.actRootOffset = new Vector3(0f, Mathf.Round(2f) * px, 0f);
            parts.actRootScale = new Vector3(1f, 1.04f, 1f);
            if (t >= nextGhost) { nextGhost = t + 0.03f; Ghost(); }
            SpinDisc(overhead, k);
            if (Cross(0.55f)) Sound.Play(Sound.Release, 0.55f, null, 0.05f, 0.1f);
            if (Cross(0.95f)) Sound.Play(Sound.Release, 0.65f, null, 0.05f, 0.1f);
        }
        else if (t < climax)   // ③ 振り下ろして、石突きを地面へ（だんだん速く）
        {
            SpinDisc(overhead, 1f);
            float k = EaseIn(K(1.25f, climax, t));
            Vector3 plant = new Vector3(b.center.x + face * 0.34f, b.min.y - 0.04f + half, 0f);
            SetWeapon(Vector3.Lerp(overhead, plant, k), Mathf.LerpAngle(lastAngle, EnemyPartsVisual.WeaponAngleFor(weapon, 90f), Mathf.Clamp01(k * 1.4f)));
            parts.actRootOffset = new Vector3(0f, Mathf.Round(Mathf.Lerp(2f, -1f, k)) * px, 0f);
            parts.actRootScale = new Vector3(1f, Mathf.Lerp(1.04f, 0.97f, k), 1f);
            if (t >= nextGhost) { nextGhost = t + 0.03f; Ghost(); }
        }
        else if (t < 2.0f)   // ④ 決め：突き立てたまま、体が沈んで戻る
        {
            if (!climaxed)
            {
                climaxed = true;
                Vector3 butt = new Vector3(b.center.x + face * 0.34f, b.min.y - 0.04f, 0f);
                Dust(butt);
                CameraShake.Shake(0.22f, 0.25f);
                Haptics.Medium();
                Sound.PlayFirst(Sound.HitCombined, Sound.EnemyHitCrit, 0.85f, null, 0.05f);
            }
            float since = t - climax;
            float squash = Mathf.Exp(-since * 9f);
            parts.actRootOffset = new Vector3(0f, -Mathf.Round(2f * squash) * px, 0f);
            parts.actRootScale = new Vector3(1f + 0.07f * squash, 1f - 0.07f * squash, 1f);
            SetWeapon(lastPos, lastAngle);
        }
        else   // ⑤ 構え直す（いつもの構えへ）
        {
            float k = Ease(K(2.0f, length, t));
            Vector3 dp = lastPos; float da = lastAngle;
            PlayerController pl = PlayerController.Current;
            if (weapon != null && parts.DefaultWeaponPose(weapon, weaponData, pl != null ? pl.transform.position : transform.position + Vector3.down, out Vector3 p, out float a)) { dp = p; da = a; }
            Vector3 hold = lastPos; float holdA = lastAngle;   // ④で止めた所から
            parts.actWeaponPos = Vector3.Lerp(hold, dp, k);
            parts.actWeaponAngle = Mathf.LerpAngle(holdA, da, k);
            parts.actRootOffset = Vector3.zero; parts.actRootScale = Vector3.one;
        }
    }

    bool Cross(float at) => t >= at && t - Time.unscaledDeltaTime < at;

    void SetWeapon(Vector3 pos, float angle)
    {
        parts.actWeaponPos = pos; parts.actWeaponAngle = angle;
        lastPos = pos; lastAngle = angle;
    }

    // ━━━ 止めた時間の中で動く光・土煙（SkillFx は止まった時間に合わせて止まるので、ここで動かす）━━━
    class Fx { public SpriteRenderer sr; public float life, age, from, to, a0; public Vector3 vel; }
    readonly List<Fx> fx = new List<Fx>();

    // 武器の残像（まわしている間）
    void Ghost()
    {
        if (weapon == null || weapon.sprite == null) return;
        GameObject g = new GameObject("SpinGhost");
        g.transform.SetParent(weapon.transform.parent, false);
        g.transform.SetPositionAndRotation(weapon.transform.position, weapon.transform.rotation);
        g.transform.localScale = weapon.transform.localScale;
        SpriteRenderer sr = g.AddComponent<SpriteRenderer>();
        sr.sprite = weapon.sprite;
        sr.sortingLayerID = weapon.sortingLayerID;
        sr.sortingOrder = 39;
        sr.color = new Color(1f, 0.9f, 0.65f, 0.6f);
        fx.Add(new Fx { sr = sr, life = 0.18f, from = 1f, to = 1f, a0 = 0.6f });
    }

    // まわっている槍の、ぼやけた円（槍の長さの輪。速さに合わせて濃く）。k が 1 で消える
    SpriteRenderer disc;
    void SpinDisc(Vector3 center, float k)
    {
        if (weapon == null) return;
        if (k >= 1f) { if (disc != null) { Destroy(disc.gameObject); disc = null; } return; }
        if (disc == null) disc = SkillFx.Make("SpinDisc", SkillFx.Ring, center, half * 1.9f, new Color(1f, 0.92f, 0.7f, 0f), "Effect", 4);
        disc.transform.position = center;
        float speed = k < 0.8f ? k / 0.8f : 1f - (k - 0.8f) / 0.2f * 0.6f;
        disc.color = new Color(1f, 0.92f, 0.7f, 0.45f * speed);
    }

    // 石突きが地面を打った所：広がる輪と土煙
    void Dust(Vector3 at)
    {
        SpriteRenderer ring = SkillFx.Make("PlantRing", SkillFx.Ring, at, 0.3f, new Color(0.95f, 0.88f, 0.7f, 0.8f), "Effect", 6);
        ring.transform.localScale = new Vector3(ring.transform.localScale.x, ring.transform.localScale.y * 0.45f, 1f);   // 地面に寝かせる
        fx.Add(new Fx { sr = ring, life = 0.4f, from = 0.3f, to = 2.2f, a0 = 0.8f });
        for (int i = 0; i < 9; i++)
        {
            float side = i % 2 == 0 ? 1f : -1f;
            Vector3 v = new Vector3(side * Random.Range(0.8f, 2.2f), Random.Range(0.1f, 0.7f), 0f);
            SpriteRenderer puff = SkillFx.Make("PlantDust", SkillFx.Glow, at + new Vector3(Random.Range(-0.1f, 0.1f), 0.02f, 0f), 0.25f, new Color(0.7f, 0.6f, 0.45f, 0.75f), "Effect", 5);
            fx.Add(new Fx { sr = puff, life = Random.Range(0.35f, 0.55f), from = 0.25f, to = Random.Range(0.5f, 0.8f), a0 = 0.75f, vel = v });
        }
    }

    void UpdateFx(float dt)
    {
        for (int i = fx.Count - 1; i >= 0; i--)
        {
            Fx f = fx[i];
            if (f.sr == null) { fx.RemoveAt(i); continue; }
            f.age += dt;
            float k = Mathf.Clamp01(f.age / f.life);
            if (f.from != f.to)
            {
                float yRatio = f.sr.transform.localScale.x != 0f ? f.sr.transform.localScale.y / f.sr.transform.localScale.x : 1f;
                SkillFx.SetDiameter(f.sr, Mathf.Lerp(f.from, f.to, 1f - (1f - k) * (1f - k)));
                f.sr.transform.localScale = new Vector3(f.sr.transform.localScale.x, f.sr.transform.localScale.x * yRatio, 1f);
            }
            f.sr.transform.position += f.vel * dt;
            f.vel *= Mathf.Exp(-4f * dt);
            Color c = f.sr.color; c.a = f.a0 * (1f - k); f.sr.color = c;
            if (k >= 1f) { Destroy(f.sr.gameObject); fx.RemoveAt(i); }
        }
    }

    void OnDestroy()
    {
        SlowMotion.Release(freeze);
        if (parts != null)
        {
            parts.actActive = false; parts.actWeapon = false; parts.actHands = false;
            parts.actRootOffset = Vector3.zero; parts.actRootScale = Vector3.one; parts.actHeadAngle = 0f;
        }
        foreach (Fx f in fx) if (f.sr != null) Destroy(f.sr.gameObject);
        if (disc != null) Destroy(disc.gameObject);
        if (weapon != null) weapon.sortingOrder = weaponOrder;
        fx.Clear();
    }
}
