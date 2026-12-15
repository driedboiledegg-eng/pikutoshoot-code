using System.Collections.Generic;
using UnityEngine;

// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
// ★ ボスごとの登場の芝居（2026-12-08。docs/BOSS_ACTS_PLAN.md）
//   登場の演出（StageCinematics）でカメラがボスに寄った後、時間をほぼ止めて（ボス以外は動かない・撃たれない）芝居をする。
//   芝居の「決め」の瞬間に、判子「脅威」がどんと押される（StageCinematics が Climax − StampLead から名前の演出を始める）。
//   部品に分けた敵（EnemyPartsVisual）の手・頭・持っている武器を、ここが毎フレーム決める（act～ の欄）。光・土煙もここで、止めた時間の中で動かす。
//   EnemyProfile.entranceAct で種類を選ぶ。今あるのは：
//     SpearSpin（門番）：槍を頭の上へ掲げる → 大きく 2 回まわす（残像）→ 石突きを地面に突き立てる（決め：土煙・揺れ・音）→ 構え直す
//     SwordDraw（村長）：腰の剣に手をかける → 半分抜いて止まる → 一気に抜き放って掲げる（決め：剣先の光・光の筋）→ 胸の前に立てる
//     Prayer（聖職者ルチア）：両手を胸の前で組む → 手の間に灯りがともって大きくなる（決め）→ 灯りが村長へ飛んで、村長が光る
//     BeastCall（獣使い）：近くの獣が横から駆け込んで集まる・片手で招く → 両手で笛を口へ → 吹く（決め：音の輪）→ 獣が一斉に吠える
//     StarShot（浅瀬の弓長）：背の矢筒から矢を抜く → 真上へ弓を立てて引き絞る（矢じりに光が集まる）→ 射ち上げる（カメラが少し上がる）
//                            → 画面の上で星が弾ける（決め）→ 星屑が降って足元に光の輪 → 弓を下ろして構える
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
public class BossEntranceAct : MonoBehaviour
{
    public const float StampLead = 0.38f;
    public static float CameraLift;          // ★ 2026-12-15 芝居がカメラを上げる量（ワールド。StageCinematics が足す）   // 名前の演出が始まってから判子が押されるまで（StageCinematics.BossRoutine と同じ）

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

    float speed = 1f, prevT;         // ★ 2026-12-08 続けて出る 2 体目からは速め（speed 倍）
    public float Climax => climax / speed;   // 実際の秒
    public float Length => length / speed;

    // 芝居が無い敵は null（今まで通りの演出）
    public static BossEntranceAct Begin(EnemyController e, float speed = 1f)
    {
        if (e == null || e.profile == null || e.profile.entranceAct == BossEntranceActKind.None) return null;
        EnemyPartsVisual p = e.GetComponent<EnemyPartsVisual>();
        if (p == null || !p.enabled) return null;
        BossEntranceAct a = e.gameObject.AddComponent<BossEntranceAct>();
        a.speed = Mathf.Max(0.1f, speed);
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
            case BossEntranceActKind.SwordDraw: length = 2.4f; climax = 1.25f; break;
            case BossEntranceActKind.Prayer: length = 2.4f; climax = 1.2f; break;
            case BossEntranceActKind.BeastCall: length = 2.5f; climax = 1.4f; break;
            case BossEntranceActKind.StarShot: length = 2.7f; climax = 1.35f; break;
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
        if (k == BossEntranceActKind.BeastCall) GatherBeasts();
    }

    void Update()
    {
        if (parts == null) { Destroy(this); return; }
        float dt = Time.unscaledDeltaTime * speed;
        prevT = t;
        t += dt;
        switch (kind)
        {
            case BossEntranceActKind.SpearSpin: SpearSpin(); break;
            case BossEntranceActKind.SwordDraw: SwordDraw(); break;
            case BossEntranceActKind.Prayer: Prayer(); break;
            case BossEntranceActKind.BeastCall: BeastCall(); break;
            case BossEntranceActKind.StarShot: StarShot(); break;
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

    bool Cross(float at) => t >= at && prevT < at;

    static readonly Color Gold = new Color(1f, 0.86f, 0.42f, 1f);
    static readonly Color Warm = new Color(1f, 0.92f, 0.62f, 1f);
    static Vector3 Dir(float deg) => new Vector3(Mathf.Cos(deg * Mathf.Deg2Rad), Mathf.Sin(deg * Mathf.Deg2Rad), 0f);

    // ━━━ 村長：剣を抜き放つ ━━━
    void SwordDraw()
    {
        Bounds b = parts.BodyBounds;
        float px = 1f / 16f;
        Vector3 hip = new Vector3(b.center.x - face * 0.16f, b.center.y - b.extents.y * 0.3f, 0f);
        float sheathDeg = face > 0f ? -115f : -65f;            // 鞘の向き（下・相手と反対へ）
        float raiseDeg = face > 0f ? 62f : 118f;               // 抜き放って掲げる向き
        Vector3 raised = new Vector3(b.center.x + face * 0.3f, b.center.y + b.extents.y * 0.55f, 0f);
        Vector3 chest = new Vector3(b.center.x + face * 0.12f, b.center.y + 0.04f, 0f);
        parts.actWeapon = weapon != null;
        Vector3 sheathed = hip + Dir(sheathDeg) * half * 0.55f;
        Vector3 halfOut = hip + Dir(sheathDeg) * half * 0.1f;
        if (t < 1.05f)
        {
            // ①② 柄に手をかけ、半分抜いて止まる（刃の下半分は体の後ろ＝鞘の中に見える）
            if (weapon != null) weapon.sortingOrder = 1;
            parts.actHands = true;
            parts.actRightHand = Vector3.Lerp(parts.actRightHand == Vector3.zero ? startPos : parts.actRightHand, hip + new Vector3(face * 0.02f, 0.02f, 0f), Ease(t / 0.4f));
            parts.actLeftHand = hip + new Vector3(-face * 0.08f, -0.04f, 0f);
            float drawK = Ease(K(0.4f, 0.75f, t));
            Vector3 pos = Vector3.Lerp(sheathed, halfOut, drawK);
            float inK = Ease(t / 0.25f);   // 構えから腰の鞘へ納める（瞬間移動しないように）
            if (inK < 1f) { SetWeapon(Vector3.Lerp(startPos, sheathed, inK), Mathf.LerpAngle(startAngle, EnemyPartsVisual.WeaponAngleFor(weapon, sheathDeg), inK)); return; }
            if (t > 0.75f) pos += new Vector3(Mathf.Sin(t * 70f) * 0.006f, 0f, 0f);   // 力をためて震える
            SetWeapon(pos, EnemyPartsVisual.WeaponAngleFor(weapon, sheathDeg));
            parts.actRootOffset = new Vector3(0f, -Mathf.Round(1f * Ease(t / 0.4f)) * px, 0f);
            parts.actRootScale = new Vector3(1f + 0.03f * Ease(t / 0.4f), 1f - 0.03f * Ease(t / 0.4f), 1f);
        }
        else if (t < climax)
        {
            // ③ 一気に抜き放つ：腰から弧を描いて掲げる（残像）
            if (weapon != null) weapon.sortingOrder = 40;
            parts.actHands = false;
            float k = 1f - (1f - K(1.05f, climax, t)) * (1f - K(1.05f, climax, t));
            float deg = Mathf.LerpAngle(sheathDeg, raiseDeg + (face > 0f ? -360f : 360f) * 0f, k);
            SetWeapon(Vector3.Lerp(halfOut, raised, k), EnemyPartsVisual.WeaponAngleFor(weapon, deg));
            Ghost();
            parts.actRootOffset = new Vector3(0f, Mathf.Round(1f * k) * px, 0f);
            parts.actRootScale = new Vector3(1f, 1f + 0.04f * k, 1f);
        }
        else if (t < 1.8f)
        {
            // ④ 決め：剣先が光る（太陽の紋）
            if (!climaxed)
            {
                climaxed = true;
                Vector3 tip = raised + Dir(raiseDeg) * half * 0.85f;
                Burst(tip, SkillFx.Glow, 1.6f, 0.2f, Color.white, 0.18f, 0.95f);
                Burst(tip, SkillFx.Ring, 0.2f, 1.8f, Gold, 0.35f, 0.85f);
                Rays(tip, 10, 0.35f, 1.3f, Gold, 0.25f);
                CameraShake.Shake(0.15f, 0.2f);
                Haptics.Medium();
                Sound.Play(Sound.Release, 0.9f, null, 0.05f, 0.02f);
                Sound.PlayFirst(Sound.HitCombined, Sound.EnemyHitCrit, 0.6f, null, 0.05f);
            }
            float since = t - climax;
            SetWeapon(raised + new Vector3(0f, Mathf.Sin(since * 6f) * 0.01f, 0f), EnemyPartsVisual.WeaponAngleFor(weapon, raiseDeg));
            parts.actRootOffset = new Vector3(0f, Mathf.Round(1f) * px, 0f);
            parts.actRootScale = new Vector3(1f, 1.04f, 1f);
        }
        else
        {
            // ⑤ 胸の前に立てて構え、いつもの構えへ
            float k = Ease(K(1.8f, 2.1f, t));
            float back = Ease(K(2.1f, length, t));
            Vector3 pos = Vector3.Lerp(raised, chest, k);
            float deg = Mathf.LerpAngle(raiseDeg, 90f, k);
            Vector3 dp = pos; float da = EnemyPartsVisual.WeaponAngleFor(weapon, deg);
            PlayerController pl = PlayerController.Current;
            if (back > 0f && weapon != null && parts.DefaultWeaponPose(weapon, weaponData, pl != null ? pl.transform.position : transform.position + Vector3.down, out Vector3 p, out float a))
            { dp = Vector3.Lerp(pos, p, back); da = Mathf.LerpAngle(da, a, back); }
            parts.actWeaponPos = dp; parts.actWeaponAngle = da;
            parts.actRootOffset = new Vector3(0f, Mathf.Round(1f - k) * px, 0f);
            parts.actRootScale = new Vector3(1f, 1f + 0.04f * (1f - k), 1f);
        }
    }

    // ━━━ 聖職者ルチア：祈って灯りをともし、村長へ送る ━━━
    SpriteRenderer lamp;
    EnemyController chief;
    Vector3 lampFrom;
    void Prayer()
    {
        Bounds b = parts.BodyBounds;
        float px = 1f / 16f;
        Vector3 chest = new Vector3(b.center.x, b.center.y + b.extents.y * 0.12f, 0f);
        parts.actWeapon = false;
        parts.actHands = t < 2.0f;
        float inK = Ease(t / 0.45f);
        parts.actRightHand = Vector3.Lerp(chest + new Vector3(0.3f, -0.2f, 0f), chest + new Vector3(0.03f, 0f, 0f), inK);
        parts.actLeftHand = Vector3.Lerp(chest + new Vector3(-0.3f, -0.2f, 0f), chest + new Vector3(-0.03f, 0f, 0f), inK);
        parts.actRootOffset = new Vector3(0f, -Mathf.Round(1f * inK) * px, 0f);   // 少しうつむく
        Vector3 lampAt = chest + new Vector3(0f, 0.06f, 0f);
        if (t >= 0.45f && t < climax)
        {
            // 手の間に灯りがともって、ゆらぎながら大きくなる
            if (lamp == null) lamp = SkillFx.Make("PrayerLamp", SkillFx.Glow, lampAt, 0.1f, SkillFx.A(Warm, 0f), "Effect", 9);
            float k = K(0.45f, climax, t);
            SkillFx.SetDiameter(lamp, Mathf.Lerp(0.18f, 0.7f, k) * (1f + Mathf.Sin(t * 18f) * 0.06f));
            lamp.transform.position = lampAt;
            lamp.color = SkillFx.A(Warm, Mathf.Lerp(0.5f, 1f, k));
            if (t >= nextGhost) { nextGhost = t + 0.12f; Burst(lampAt, SkillFx.Ring, 0.5f, 0.15f, Warm, 0.35f, 0.45f); }   // 光が手の間へ集まる
        }
        else if (t >= climax && t < 1.95f)
        {
            if (!climaxed)
            {
                climaxed = true;
                Burst(lampAt, SkillFx.Glow, 1.3f, 0.3f, Color.white, 0.2f, 0.9f);
                Burst(lampAt, SkillFx.Ring, 0.2f, 1.6f, Warm, 0.4f, 0.8f);
                Rays(lampAt, 8, 0.25f, 0.9f, Warm, 0.3f);
                CameraShake.Shake(0.08f, 0.15f);
                Haptics.Light();
                Sound.PlayFirst(Sound.SkillCast, Sound.EnemySkill, 0.8f, null, 0.05f);
                chief = FindChief();
                lampFrom = lampAt;
            }
            // 灯りが村長へ飛ぶ（いなければ、上へのぼって消える）
            float k = Ease(K(climax + 0.15f, 1.85f, t));
            Vector3 to = chief != null ? chief.transform.position + new Vector3(0f, 0.35f, 0f) : lampFrom + new Vector3(0f, 2.2f, 0f);
            Vector3 mid = (lampFrom + to) * 0.5f + new Vector3(0f, 0.9f, 0f);
            Vector3 p = Vector3.Lerp(Vector3.Lerp(lampFrom, mid, k), Vector3.Lerp(mid, to, k), k);
            if (lamp != null)
            {
                lamp.transform.position = p;
                SkillFx.SetDiameter(lamp, 0.7f * (1f - 0.35f * k));
                if (t >= nextGhost) { nextGhost = t + 0.03f; Burst(p, SkillFx.Glow, 0.45f, 0.1f, Warm, 0.35f, 0.6f); }
            }
            if (Cross(1.85f) && lamp != null)
            {
                Burst(to, SkillFx.Glow, 1.4f, 0.4f, Warm, 0.3f, chief != null ? 0.9f : 0.5f);
                if (chief != null) Burst(to, SkillFx.Ring, 0.3f, 1.4f, Gold, 0.4f, 0.8f);
                Destroy(lamp.gameObject); lamp = null;
            }
        }
        else if (t >= 1.95f && lamp != null) { Destroy(lamp.gameObject); lamp = null; }
    }

    // 同じ場にいる村長（聖職者ルチアの夫）
    EnemyController FindChief()
    {
        foreach (EnemyController e in EnemyController.Active)
            if (e != null && !e.IsDeadNow && e.profile != null && e.profile.name.Contains("VillageChief")) return e;
        return null;
    }

    // ━━━ 獣使い：獣を呼び集めて、笛を吹く ━━━
    class Beast { public EnemyController e; public EnemyPartsVisual p; public Vector3 from, to; public Rigidbody2D rb; public float delay, seed; }
    readonly List<Beast> beasts = new List<Beast>();

    void GatherBeasts()
    {
        Vector3[] slots = { new Vector3(-1.1f, -0.45f, 0f), new Vector3(1.1f, -0.45f, 0f), new Vector3(-0.6f, -1.0f, 0f), new Vector3(0.6f, -1.0f, 0f) };
        foreach (EnemyController e in EnemyController.Active)
        {
            if (beasts.Count >= slots.Length) break;
            if (e == null || e.gameObject == gameObject || e.IsDeadNow) continue;
            if (Vector2.Distance(e.transform.position, transform.position) > 10f) continue;
            EnemyPartsVisual p = e.GetComponent<EnemyPartsVisual>();
            if (p == null || !p.IsBeast) continue;
            Vector3 to = transform.position + slots[beasts.Count];
            float side = slots[beasts.Count].x < 0f ? -1f : 1f;
            beasts.Add(new Beast { e = e, p = p, to = to, from = to + new Vector3(side * 4.2f, 0.4f, 0f), rb = e.GetComponent<Rigidbody2D>(), delay = beasts.Count * 0.12f, seed = Random.value * 6f });
            p.actActive = true;
        }
    }

    void BeastCall()
    {
        Bounds b = parts.BodyBounds;
        float px = 1f / 16f;
        Vector3 mouth = new Vector3(b.center.x, b.center.y + b.extents.y * 0.45f, 0f);
        parts.actWeapon = false;
        parts.actHands = t < 2.1f;
        if (t < 0.9f)
        {
            // ① 片手を挙げて招く（獣が横から駆け込んでくる）
            float wave = Mathf.Sin(t * 14f) * 0.05f;
            parts.actRightHand = new Vector3(b.center.x + 0.3f, b.max.y + 0.05f + wave, 0f);
            parts.actLeftHand = new Vector3(b.center.x - 0.22f, b.center.y - 0.05f, 0f);
        }
        else
        {
            // ② 両手で笛を口へ（背を少し反らす）
            float k = Ease(K(0.9f, 1.15f, t));
            parts.actRightHand = Vector3.Lerp(parts.actRightHand, mouth + new Vector3(0.05f, -0.02f, 0f), k);
            parts.actLeftHand = Vector3.Lerp(parts.actLeftHand, mouth + new Vector3(-0.05f, -0.03f, 0f), k);
            parts.actRootScale = new Vector3(1f - 0.02f * k, 1f + 0.05f * k, 1f);
            parts.actRootOffset = new Vector3(0f, Mathf.Round(1f * k) * px, 0f);
        }
        if (Cross(climax))
        {
            // 決め：笛の音の輪
            Burst(mouth, SkillFx.Glow, 0.9f, 0.2f, new Color(0.85f, 0.7f, 1f, 1f), 0.18f, 0.9f);
            for (int i = 0; i < 3; i++) Burst(mouth, SkillFx.Ring, 0.2f, 2.2f + i * 0.6f, new Color(0.8f, 0.65f, 1f, 1f), 0.45f + i * 0.08f, 0.8f - i * 0.2f, -i * 0.09f);
            CameraShake.Shake(0.14f, 0.25f);
            Haptics.Medium();
            Sound.PlayFirst(Sound.EnemySkill, Sound.SkillCast, 0.9f, null, 0.05f);
        }
        // 獣：横から駆け込む → 決めで一斉に吠える（跳ねて背を伸ばし、頭を振る）
        foreach (Beast x in beasts)
        {
            if (x.e == null || x.p == null) continue;
            float k = 1f - Mathf.Pow(1f - K(x.delay, x.delay + 0.85f, t), 3f);
            Vector3 pos = Vector3.Lerp(x.from, x.to, k);
            x.e.transform.position = pos;
            if (x.rb != null) x.rb.position = pos;
            float howl = t >= climax ? Mathf.Clamp01(1f - (t - climax - 0.6f) / 0.4f) : 0f;
            float hop = t >= climax ? Mathf.Max(0f, Mathf.Sin((t - climax) * 9f)) * Mathf.Exp(-(t - climax) * 2.5f) : 0f;
            x.p.actRootOffset = new Vector3(0f, Mathf.Round(3f * hop) * px, 0f);
            x.p.actRootScale = new Vector3(1f - 0.05f * howl, 1f + 0.12f * howl, 1f);
            x.p.actHeadAngle = Mathf.Sin((t + x.seed) * 26f) * 8f * howl;
        }
    }

    // ━━━ 浅瀬の弓長：星を射ち上げる ━━━
    static readonly Color Star = new Color(1f, 0.95f, 0.7f, 1f);
    SpriteRenderer arrow, arrowTip;
    Vector3 skyAt;
    void StarShot()
    {
        Bounds b = parts.BodyBounds;
        float px = 1f / 16f;
        const float Lift = 0.9f;
        Vector3 head = new Vector3(b.center.x, b.max.y, 0f);
        Vector3 quiver = new Vector3(b.center.x - face * 0.16f, b.center.y + b.extents.y * 0.55f, 0f);   // 背の矢筒（肩の後ろ）
        // 弓を真上へ向けた構え（矢雨の構えと同じ決め方）
        Vector3 upPos = head + new Vector3(face * 0.12f, 0.05f, 0f); float upAng = startAngle;
        if (weapon != null && parts.DefaultWeaponPose(weapon, weaponData, transform.position + Vector3.up * 8f, out Vector3 up2, out float ua)) upAng = ua;
        upPos = new Vector3(b.center.x + face * 0.04f, b.max.y + 0.12f, 0f);   // 弓は頭の上へ掲げる（矢は真上）
        float draw = 0f;   // 引き絞り 0〜1
        parts.actWeapon = weapon != null;
        parts.actHands = t < 2.0f;

        if (t < 0.45f)   // ① 背の矢筒から矢を抜く（弓は胸の前へ）
        {
            float k = Ease(t / 0.45f);
            SetWeapon(Vector3.Lerp(startPos, upPos + Vector3.down * 0.25f, k), Mathf.LerpAngle(startAngle, upAng, k * 0.6f));
            Vector3 hand = t < 0.22f ? Vector3.Lerp(startPos, quiver, Ease(t / 0.22f)) : Vector3.Lerp(quiver, upPos + Vector3.down * 0.2f, Ease(K(0.22f, 0.45f, t)));
            parts.actRightHand = hand;
            parts.actLeftHand = lastPos;
            if (t >= 0.22f) ShowArrow(hand + Vector3.up * ArrowLen * 0.4f, 1f);
            parts.actHeadAngle = -face * 6f * Mathf.Sin(Mathf.PI * Mathf.Clamp01(t / 0.3f));   // 肩越しに振り返る
        }
        else if (t < 1.12f)   // ② 真上へ弓を立て、ゆっくり引き絞る（矢じりに光が集まる）
        {
            float k = Ease(K(0.45f, 0.65f, t));
            draw = Ease(K(0.55f, 1.0f, t));
            Vector3 bow = Vector3.Lerp(upPos + Vector3.down * 0.25f, upPos, k);
            if (t > 0.95f) bow += new Vector3(Mathf.Sin(t * 80f) * 0.006f, 0f, 0f);   // こらえて震える
            SetWeapon(bow, upAng);
            Vector3 nock = bow + Vector3.down * (0.04f + 0.16f * draw);
            parts.actLeftHand = bow;
            parts.actRightHand = nock;
            ShowArrow(nock + Vector3.up * ArrowLen * 0.5f, 1f);
            parts.actRootOffset = new Vector3(0f, Mathf.Round(1f * draw) * px, 0f);
            parts.actRootScale = new Vector3(1f - 0.02f * draw, 1f + 0.04f * draw, 1f);   // 背を伸ばす
            parts.actHeadAngle = face * 8f * draw;   // 空を見上げる
            Vector3 tip = nock + Vector3.up * ArrowLen;
            if (t >= nextGhost) { nextGhost = t + 0.09f; Burst(tip, SkillFx.Ring, 0.55f, 0.08f, Star, 0.3f, 0.6f); }   // 光が矢じりへ集まる
            if (arrowTip != null) { arrowTip.transform.position = tip; SkillFx.SetDiameter(arrowTip, 0.12f + 0.25f * draw); arrowTip.color = SkillFx.A(Star, 0.4f + 0.6f * draw); }
            if (Cross(0.98f)) StarGlint.Spawn(tip, 0.6f, Star, 0.3f, true);
        }
        else if (t < climax)   // ③ 射ち上げる：光の筋が真上へ抜ける。弓が反る。カメラが少し上がる
        {
            if (arrow != null)
            {
                Vector3 from = arrow.transform.position;
                Burst(from + Vector3.up * 0.3f, SkillFx.Glow, 0.6f, 0.2f, Color.white, 0.18f, 0.9f);
                Streak(from, 3.2f);
                Destroy(arrow.gameObject); arrow = null;
                if (arrowTip != null) { Destroy(arrowTip.gameObject); arrowTip = null; }
                CameraShake.Shake(0.06f, 0.1f);
                Sound.Play(Sound.Release, 0.9f, null, 0.05f, 0.05f);
            }
            float since = t - 1.12f;
            SetWeapon(upPos + Vector3.down * 0.03f * Mathf.Exp(-since * 10f), upAng + Mathf.Sin(since * 40f) * 12f * Mathf.Exp(-since * 6f));
            parts.actLeftHand = lastPos; parts.actRightHand = lastPos + Vector3.down * 0.12f;
            parts.actHeadAngle = face * 8f;
        }
        else if (t < 2.0f)   // ④ 決め：空で星が弾ける → 星屑が降る
        {
            if (!climaxed)
            {
                climaxed = true;
                skyAt = new Vector3(b.center.x, b.max.y + 1.75f, 0f);
                Burst(skyAt, SkillFx.Glow, 1.8f, 0.3f, Color.white, 0.22f, 0.95f);
                Burst(skyAt, SkillFx.Ring, 0.2f, 2.4f, Star, 0.4f, 0.85f);
                Rays(skyAt, 8, 0.3f, 1.4f, Star, 0.3f);
                StarGlint.Spawn(skyAt, 1.4f, Star, 0.5f, true);
                Haptics.Medium();
                Sound.PlayFirst(Sound.SkillCast, Sound.EnemySkill, 0.9f, null, 0.05f);
                for (int i = 0; i < 22; i++)
                {
                    Vector3 at = skyAt + new Vector3(Random.Range(-0.3f, 0.3f), Random.Range(-0.1f, 0.2f), 0f);
                    Vector3 v = new Vector3(Random.Range(-1.6f, 1.6f), Random.Range(-1.2f, 0.4f), 0f);
                    SpriteRenderer dust = SkillFx.Make("StarDust", SkillFx.Glow, at, 0.12f, SkillFx.A(Star, 0.95f), "Effect", 9);
                    fx.Add(new Fx { sr = dust, life = Random.Range(0.9f, 1.3f), from = Random.Range(0.1f, 0.16f), to = 0.05f, a0 = 0.95f, vel = v, fall = Random.Range(1.6f, 2.4f) });
                }
            }
            float since = t - climax;
            SetWeapon(upPos, upAng);
            parts.actLeftHand = lastPos; parts.actRightHand = lastPos + Vector3.down * 0.12f;
            parts.actHeadAngle = face * 8f * (1f - Ease(since / 0.6f));
            if (since > 0.25f && t >= nextGhost)   // 足元の浅瀬に、星屑の小さな光の輪
            {
                nextGhost = t + 0.08f;
                Vector3 g = new Vector3(b.center.x + Random.Range(-1.1f, 1.1f), b.min.y + Random.Range(-0.35f, 0.15f), 0f);
                SpriteRenderer ring = SkillFx.Make("StarRipple", SkillFx.Ring, g, 0.1f, SkillFx.A(Star, 0.8f), "Effect", 5);
                ring.transform.localScale = new Vector3(ring.transform.localScale.x, ring.transform.localScale.y * 0.45f, 1f);
                fx.Add(new Fx { sr = ring, life = 0.45f, from = 0.1f, to = 0.55f, a0 = 0.8f });
            }
        }
        else   // ⑤ 弓を下ろして、いつもの構えへ。カメラが戻る
        {
            float k = Ease(K(2.0f, length, t));
            Vector3 dp = upPos; float da = upAng;
            PlayerController pl = PlayerController.Current;
            if (weapon != null && parts.DefaultWeaponPose(weapon, weaponData, pl != null ? pl.transform.position : transform.position + Vector3.down, out Vector3 p, out float a)) { dp = p; da = a; }
            parts.actWeaponPos = Vector3.Lerp(upPos, dp, k);
            parts.actWeaponAngle = Mathf.LerpAngle(upAng, da, k);
            parts.actRootOffset = Vector3.zero; parts.actRootScale = Vector3.one; parts.actHeadAngle = 0f;
        }
        // カメラ：放つ瞬間から上がり、構え直す時に戻る
        float lift = t < 1.12f ? 0f : t < 2.0f ? Ease(K(1.12f, 1.35f, t)) : 1f - Ease(K(2.0f, length, t));
        CameraLift = Lift * lift;
    }

    // 手に持った矢（コードで描く細い棒＋光る矢じり）
    const float ArrowLen = 0.42f;
    void ShowArrow(Vector3 center, float alpha)
    {
        if (arrow == null)
        {
            arrow = SkillFx.Make("ActArrow", SkillFx.Square, center, 1f, new Color(0.93f, 0.86f, 0.66f, 1f), "Effect", 41);
            Vector2 n = arrow.sprite.bounds.size;
            arrow.transform.localScale = new Vector3((1f / 16f) / n.x, ArrowLen / n.y, 1f);   // 1 ドットの細い矢
            arrowTip = SkillFx.Make("ActArrowTip", SkillFx.Glow, center + Vector3.up * ArrowLen * 0.5f, 0.12f, SkillFx.A(Star, 0.4f), "Effect", 42);
        }
        arrow.transform.position = center;
        arrow.transform.rotation = Quaternion.identity;
        if (arrowTip != null && t < 0.45f) arrowTip.transform.position = center + Vector3.up * ArrowLen * 0.5f;
    }

    // 真上へ抜ける光の筋（伸びながら上へ走って薄れる）
    void Streak(Vector3 from, float length)
    {
        SpriteRenderer sr = SkillFx.Make("ActStreak", SkillFx.Glow, from + Vector3.up * length * 0.5f, 1f, SkillFx.A(Star, 0.95f), "Effect", 9);
        float native = sr.sprite != null ? sr.sprite.bounds.size.x : 1f;
        sr.transform.localScale = new Vector3(0.14f / native, length / native, 1f);
        fx.Add(new Fx { sr = sr, life = 0.25f, from = 1f, to = 1f, a0 = 0.95f, vel = Vector3.up * 9f, keepVel = true });
        SpriteRenderer head = SkillFx.Make("ActStreakHead", SkillFx.Glow, from, 0.35f, SkillFx.A(Color.white, 0.95f), "Effect", 10);
        fx.Add(new Fx { sr = head, life = 0.25f, from = 0.35f, to = 0.35f, a0 = 0.95f, vel = Vector3.up * 14f, keepVel = true });
    }

    // ━━━ 光（止めた時間の中で動く）━━━
    // 縮む・広がる光（delay が負なら、その分あとから出る）
    void Burst(Vector3 at, Sprite sprite, float from, float to, Color c, float life, float alpha, float delay = 0f)
    {
        SpriteRenderer sr = SkillFx.Make("ActBurst", sprite, at, from, SkillFx.A(c, delay < 0f ? 0f : alpha), "Effect", 9);
        fx.Add(new Fx { sr = sr, life = life, from = from, to = to, a0 = alpha, age = delay });
    }

    // 放射状の光の筋
    void Rays(Vector3 at, int n, float near, float far, Color c, float life)
    {
        float spin = Random.Range(0f, 360f);
        for (int i = 0; i < n; i++)
        {
            Vector3 d = Dir(spin + 360f / n * i);
            float len = far * (i % 2 == 0 ? 1f : 0.6f);
            SpriteRenderer sr = SkillFx.Make("ActRay", SkillFx.Glow, at + d * (near + len) * 0.5f, 1f, SkillFx.A(c, 0.9f), "Effect", 9);
            sr.transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg);
            float native = sr.sprite != null ? sr.sprite.bounds.size.x : 1f;
            sr.transform.localScale = new Vector3(len / native, 0.08f / native, 1f);
            fx.Add(new Fx { sr = sr, life = life, from = 1f, to = 1f, a0 = 0.9f });
        }
    }

    void SetWeapon(Vector3 pos, float angle)
    {
        parts.actWeaponPos = pos; parts.actWeaponAngle = angle;
        lastPos = pos; lastAngle = angle;
    }

    // ━━━ 止めた時間の中で動く光・土煙（SkillFx は止まった時間に合わせて止まるので、ここで動かす）━━━
    class Fx { public SpriteRenderer sr; public float life, age, from, to, a0; public Vector3 vel; public float fall; public bool keepVel; }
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

    // まわっている槍の先が空気を切る白い弧（風切り。2026-12-09 ぼやけた円から変更）。k が 1 で消える
    WindSlashFx wind;
    void SpinDisc(Vector3 center, float k)
    {
        if (weapon == null) return;
        if (k >= 1f) { if (wind != null) { wind.Release(); wind = null; } return; }
        if (wind == null) wind = WindSlashFx.Spawn(new Color(1f, 0.95f, 0.82f, 1f), 2, "Effect", 4);
        float speed = k < 0.8f ? k / 0.8f : 1f - (k - 0.8f) / 0.2f * 0.6f;
        float tip = lastAngle - EnemyPartsVisual.WeaponAngleFor(weapon, 0f);   // 槍を寝かせた角度からどれだけ回ったか＝先の向き
        wind.Draw(center, half * 0.95f, tip, face > 0f ? 1f : -1f, Mathf.Clamp01(speed * 1.1f));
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
            if (f.age < 0f) continue;
            float k = Mathf.Clamp01(f.age / f.life);
            if (f.from != f.to)
            {
                float yRatio = f.sr.transform.localScale.x != 0f ? f.sr.transform.localScale.y / f.sr.transform.localScale.x : 1f;
                SkillFx.SetDiameter(f.sr, Mathf.Lerp(f.from, f.to, 1f - (1f - k) * (1f - k)));
                f.sr.transform.localScale = new Vector3(f.sr.transform.localScale.x, f.sr.transform.localScale.x * yRatio, 1f);
            }
            f.sr.transform.position += f.vel * dt;
            if (f.fall > 0f) { f.vel.x *= Mathf.Exp(-3f * dt); f.vel.y -= f.fall * dt; }   // 星屑：ふわっと散って、ゆっくり落ちる
            else if (!f.keepVel) f.vel *= Mathf.Exp(-4f * dt);
            Color c = f.sr.color; c.a = f.a0 * (1f - k); f.sr.color = c;
            if (k >= 1f) { Destroy(f.sr.gameObject); fx.RemoveAt(i); }
        }
    }

    void OnDestroy()
    {
        SlowMotion.Release(freeze);
        CameraLift = 0f;
        if (arrow != null) Destroy(arrow.gameObject);
        if (arrowTip != null) Destroy(arrowTip.gameObject);
        if (parts != null)
        {
            parts.actActive = false; parts.actWeapon = false; parts.actHands = false;
            parts.actRootOffset = Vector3.zero; parts.actRootScale = Vector3.one; parts.actHeadAngle = 0f;
        }
        foreach (Fx f in fx) if (f.sr != null) Destroy(f.sr.gameObject);
        if (wind != null) Destroy(wind.gameObject);
        if (weapon != null) weapon.sortingOrder = weaponOrder;
        if (lamp != null) Destroy(lamp.gameObject);
        foreach (Beast x in beasts)
            if (x.p != null) { x.p.actActive = false; x.p.actRootOffset = Vector3.zero; x.p.actRootScale = Vector3.one; x.p.actHeadAngle = 0f; }
        beasts.Clear();
        fx.Clear();
    }
}
