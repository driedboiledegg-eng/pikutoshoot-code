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
//     ElfSummon（浅瀬の弓長）：足元に葉の魔法陣が描かれ、光の柱と舞う葉の中に、少し浮いた姿で現れる → 降りて着地（波紋・葉が散る）
//                            → 腕を伸ばすと、手元に小さな魔法陣が描かれ、葉が集まって弓が現れる（決め）→ 構える
//     VowGuard（樹の巫女＋守り人）：巫女が本を開き、足元に根の魔法陣・種と花びらが舞う → 守り人が巫女の前へ出て大剣を突き立て片膝
//                            → 本から光の粒が守り人へ流れ込む → 守り人が立ち上がって剣を抜き、大きく横に薙ぐ（決め）→ 2 人とも構える
//   ★ 2026-12-15 スキルの構えにも使える（BeginSkill：時間を止めない・カメラを動かさない・ふつうの時間で動く）。
//     StarShot（浅瀬の弓長の矢雨の構え。もとは登場）：背の矢筒から矢を抜く → 真上へ弓を立てて引き絞る（矢じりに光が集まる）→ 射ち上げる（カメラが少し上がる）
//                            → 画面の上で星が弾ける（決め）→ 星屑が降って足元に光の輪 → 弓を下ろして構える
//   ★ 2026-12-23 GroundSplit（鉱山の親方）：破城棍を肩に担ぐ → 両手をこする → 背中へ担いで沈む（赤熱・小石が浮く）
//                            → 叩きつける（決め：地割れが左右へ・大きく揺れる・天井から小石と土ぼこり）→ 引き抜いて担ぎ直す
//   ★ 2026-12-23 ThroneRise（ドワーフの王）：石の玉座に座っている → ゆっくり立ち上がる → 斧をつかんで頭の上で大きく回す → 石突きを床に突く（決め）→ 玉座が沈んで消える
//   ★ 2026-12-23 WindUp（からくりの番兵）：止まったまま → 背中のゼンマイがきりきり回って震える → 胸の炉に火が入る（しゅっと蒸気）→ 覗き穴に光
//                            → 両腕を開いて胸の前で打ち合わせる（決め：両側へ蒸気が吹き出す・金物の音）→ 構える
//   ★ 2026-12-23 Quench（鍛冶の名工）：鉄輪刃を指先で回す（回るほど赤熱・火花）→ ぱしっとつかむ → 足元の水へ突っ込む
//                            → 決め「ジュッ」（白い湯気が吹き上がる・刃が青白く光る）→ 湯気の中で体の前に立てて構える
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
[DefaultExecutionOrder(1000)]   // 体の透け具合を、目の色などを決めた後に上書きする
public class BossEntranceAct : MonoBehaviour
{
    public const float StampLead = 0.38f;
    public static float CameraWide = 1f;    // ★ 2026-12-27 芝居がカメラを引く倍率（獣使い：闇から出て来る獣まで映す）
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
    public bool KeepsCamera => kind == BossEntranceActKind.Prayer && length == LampEnd && t < length - 0.2f;
    bool skill;                      // ★ 2026-12-15 スキルの構え（時間を止めない・カメラを動かさない）
    float bodyAlpha = 1f, weaponAlpha = 1f; bool alphaCtl;   // ★ 2026-12-15 体・武器の透け具合（召喚で現れる）
    readonly Dictionary<SpriteRenderer, float> baseAlpha = new Dictionary<SpriteRenderer, float>();

    // ★ 2026-12-15 召喚で現れるボス（ElfSummon）は、出た瞬間から芝居が始まるまで見えなくしておく（カメラが寄る間に立っていないように）
    bool waiting;
    public static void HideUntilAct(EnemyController e)
    {
        if (e == null || e.profile == null) return;
        BossEntranceActKind k = e.profile.entranceAct;
        if (k == BossEntranceActKind.SpearSpin && CodeFigureView.WillDraw(e) && e.GetComponent<EnemyPartsVisual>() is EnemyPartsVisual gp && gp.enabled && e.GetComponent<BossEntranceAct>() == null) { BossEntranceAct w = e.gameObject.AddComponent<BossEntranceAct>(); w.waiting = true; w.kind = k; return; }   // ★ 2026-12-26 門番：光の無いまま、うなだれて待つ
        if (k != BossEntranceActKind.ElfSummon && k != BossEntranceActKind.VowGuard && k != BossEntranceActKind.PrinceDescend) return;   // 王子の分身：光の柱の中に現れる   // ★ 2026-12-15 樹の巫女：本は芝居の終わりまで持たない
        EnemyPartsVisual p = e.GetComponent<EnemyPartsVisual>();
        if (p == null || !p.enabled || e.GetComponent<BossEntranceAct>() != null) return;
        BossEntranceAct a = e.gameObject.AddComponent<BossEntranceAct>();
        if (k == BossEntranceActKind.ElfSummon && CodeFigureView.WillDraw(e)) { a.waiting = a.misty = true; return; }   // ★ 2026-12-26 弓長：カメラが寄る間から霧がかかり、うずくまった影が見える
        a.waiting = true; a.alphaCtl = true; a.bodyAlpha = k == BossEntranceActKind.VowGuard ? 1f : 0f; a.weaponAlpha = 0f;
        EnemyVisualController v = e.GetComponent<EnemyVisualController>();
        a.weapon = v != null ? v.GetHeldWeaponRenderer(0) : null;
    }

    // ★ 2026-12-15 スキルの構えとして演じる。climax（決め）が releaseAt 秒後に来るよう速さを合わせる。部品に分けた敵でなければ null
    public static BossEntranceAct BeginSkill(EnemyController e, BossEntranceActKind kind, float releaseAt)
    {
        if (e == null || kind == BossEntranceActKind.None) return null;
        EnemyPartsVisual p = e.GetComponent<EnemyPartsVisual>();
        if (p == null || !p.enabled || p.actActive) return null;
        BossEntranceAct a = e.gameObject.AddComponent<BossEntranceAct>();
        a.skill = true;
        a.Setup(p, kind);
        a.speed = Mathf.Clamp(a.climax / Mathf.Max(0.2f, releaseAt), 0.5f, 3f);
        return a;
    }

    // 芝居が無い敵は null（今まで通りの演出）
    public static BossEntranceAct Begin(EnemyController e, float speed = 1f)
    {
        if (e != null && vowWaiting != null && vowWaiting.warden == e) { BossEntranceAct v = vowWaiting; v.ReleaseHold(); return v; }   // 守り人の番：巫女の芝居の続き

        if (e == null || e.profile == null || e.profile.entranceAct == BossEntranceActKind.None) return null;
        EnemyPartsVisual p = e.GetComponent<EnemyPartsVisual>();
        BossEntranceAct waitingAct = e.GetComponent<BossEntranceAct>();
        if (p == null || !p.enabled) { if (waitingAct != null && waitingAct.waiting) Destroy(waitingAct); return null; }
        BossEntranceAct a = waitingAct != null && waitingAct.waiting ? waitingAct : e.gameObject.AddComponent<BossEntranceAct>();
        a.waiting = false;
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
            case BossEntranceActKind.SpearSpin:
                gate = CodeFigureView.For(GetComponent<EnemyController>());
                if (gate != null) { length = (float)GatekeeperFigure.EnterLength; climax = (float)GatekeeperFigure.EnterLit; } else { length = 2.3f; climax = 1.55f; }
                break;
            case BossEntranceActKind.SwordDraw: if (CodeFigureView.For(GetComponent<EnemyController>()) != null) { length = (float)ChiefFigure.EnterLength; climax = (float)ChiefFigure.EnterLit; } else { length = 2.4f; climax = 1.25f; } break;
            case BossEntranceActKind.Prayer: { bool drawn = CodeFigureView.For(GetComponent<EnemyController>()) != null; length = drawn ? LampEnd : 2.4f; climax = drawn ? 2.4f : 1.2f; if (drawn) speed = 1f; break; }
            case BossEntranceActKind.BeastCall: if (CodeFigureView.For(GetComponent<EnemyController>()) != null) { length = (float)TamerFigure.EnterLength; climax = (float)TamerFigure.EnterLit; } else { length = 2.5f; climax = 1.4f; } break;
            case BossEntranceActKind.StarShot: length = skill ? 2.35f : 2.7f; climax = 1.35f; break;
            case BossEntranceActKind.ElfSummon:
                misty = CodeFigureView.For(GetComponent<EnemyController>()) != null;
                if (misty) { length = (float)HeronFigure.EnterLength; climax = (float)HeronFigure.EnterClimax; } else { length = 3.3f; climax = 2.5f; }
                break;
            case BossEntranceActKind.PrinceDescend: length = 3.4f; climax = 2.6f; break;
            case BossEntranceActKind.VowGuard: length = VowEnd; climax = VowA; break;   // 決めは 2 つ（巫女 VowA・守り人 VowB）。守り人がいれば VowHold で止めて待つ
            case BossEntranceActKind.GroundSplit: length = 2.7f; climax = 1.65f; if (!skill) CameraLift = 0.45f; break;   // 頭の上へ担いだ棍と、天井から降る小石が画面に入るように
            case BossEntranceActKind.Quench: length = 2.7f; climax = 1.5f; break;
            case BossEntranceActKind.WindUp: length = 2.6f; climax = 1.7f; break;
            case BossEntranceActKind.ThroneRise: length = 3.3f; climax = 2.35f; break;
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
        if (!skill) SlowMotion.Request(freeze, 0.05f);   // ボス以外はほぼ止まる
        parts.actActive = true;
        parts.actScaled = skill;
        if (k == BossEntranceActKind.BeastCall) GatherBeasts();
        if (k == BossEntranceActKind.VowGuard) FindWarden();
    }

    void Update()
    {
        if (waiting) { if (misty) MistEnter(0f); else if (kind == BossEntranceActKind.SpearSpin) { if (gate == null) gate = CodeFigureView.For(GetComponent<EnemyController>()); if (gate != null) gate.enterAt = 0f; } return; }
        if (parts == null) { Destroy(this); return; }
        float dt = (skill ? Time.deltaTime : Time.unscaledDeltaTime) * speed;
        prevT = t;
        t += dt;
        clock += dt;
        if (holdAt > 0f && t >= holdAt)   // 守り人の番を待つ（巫女の名前の間）。来なければ 8 秒で続ける
        {
            t = holdAt; prevT = Mathf.Min(prevT, holdAt);
            holdTimer += dt;
            if (holdTimer > 8f) ReleaseHold();
        }
        switch (kind)
        {
            case BossEntranceActKind.SpearSpin: SpearSpin(); break;
            case BossEntranceActKind.SwordDraw: SwordDraw(); break;
            case BossEntranceActKind.Prayer: Prayer(); break;
            case BossEntranceActKind.BeastCall: BeastCall(); break;
            case BossEntranceActKind.StarShot: StarShot(); break;
            case BossEntranceActKind.ElfSummon: if (misty) MistEnter(t); else ElfSummon(); break;
            case BossEntranceActKind.VowGuard: VowGuard(); break;
            case BossEntranceActKind.PrinceDescend: PrinceDescend(); break;
            case BossEntranceActKind.GroundSplit: GroundSplit(); break;
            case BossEntranceActKind.Quench: Quench(); break;
            case BossEntranceActKind.WindUp: WindUp(); break;
            case BossEntranceActKind.ThroneRise: ThroneRise(); break;
        }
        UpdateFx(dt);
        if (t >= length) Destroy(this);
    }

    static float Ease(float k) { k = Mathf.Clamp01(k); return k * k * (3f - 2f * k); }
    static float EaseIn(float k) { k = Mathf.Clamp01(k); return k * k * k; }
    static float K(float a, float b, float x) => Mathf.Clamp01((x - a) / (b - a));

    // ━━━ 門番：槍をまわして突き立てる ━━━
    CodeFigureView gate;   // ★ 2026-12-26 コードで描く門番：同じ時刻で、描いた体が槍をまわす（GatekeeperFigure.Enter）
    // 鐘を被った門番（2026-12-26 §35）：体の動きと時間割は GatekeeperFigure.Enter。槍を叩きつけて鐘が鳴り、決め（EnterLit）でひびが光る
    void TollIn()
    {
        gate.enterAt = t;
        parts.actRootOffset = Vector3.zero; parts.actRootScale = Vector3.one;
        WildDots.RealUntil = Time.unscaledTime + 1.2f;   // 止めた時間の中でも、藁と土ぼこりは動く
        // 持ち上げた槍が画面に入るようにカメラが上がり、叩きつけると同時に落ちる
        CameraLift = 0.95f * Ease(K(0.62f, 1.15f, t)) * (1f - EaseIn(K(1.52f, (float)GatekeeperFigure.EnterToll, t)));
        if (climaxed || t < (float)GatekeeperFigure.EnterToll) return;
        climaxed = true; BellToll.Slam(gate, gate.Butt);
    }
    void SpearSpin()
    {
        if (gate != null) { TollIn(); return; }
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

    // ━━━ 鉱山の親方：破城棍を叩きつけて地割れ（2026-12-23）━━━
    //   ① 肩に担ぐ → ② 両手をこする → ③ 握り直して背中へ大きく担ぐ → ④ ぐっと沈む（棍が赤熱・足元の小石が浮く）
    //   → ⑤ 真上から叩きつける（決め：地割れが左右へ走る・大きく揺れる・天井から小石と土ぼこり）→ ⑥ 刺さったまま → ⑦ ひねって引き抜き担ぎ直す → ⑧ 構える
    static readonly Color HeatCol = new Color(1f, 0.42f, 0.18f, 1f);
    static readonly Color SparkCol = new Color(1f, 0.78f, 0.35f, 1f);
    static readonly Color RockCol = new Color(0.45f, 0.36f, 0.28f, 1f);
    static readonly Color CrackCol = new Color(1f, 0.5f, 0.2f, 1f);   // 地割れの奥が赤く光る（暗い床でも見えるように）
    SpriteRenderer heatGlow;
    float nextPebble;
    float SideDeg(float deg) => face > 0f ? deg : 180f - deg;   // 右向きの角度を、相手のいる側に合わせて裏返す

    // 握り（grip）と先の向き（deg）から、棍を置く（握りは柄の端寄り）
    void Club(Vector3 grip, float deg)
    {
        float a = SideDeg(deg);
        SetWeapon(grip + Dir(a) * half * 0.75f, EnemyPartsVisual.WeaponAngleFor(weapon, a));
    }
    Vector3 ClubTip() => lastPos + Dir(clubDeg) * half * 0.95f;
    float clubDeg;

    void GroundSplit()
    {
        Bounds b = parts.BodyBounds;
        float px = 1f / 16f;
        Vector3 shoulder = new Vector3(b.center.x - face * 0.04f, b.center.y + b.extents.y * 0.45f, 0f);
        Vector3 overhead = new Vector3(b.center.x - face * 0.02f, b.center.y + b.extents.y * 0.95f, 0f);
        Vector3 front = new Vector3(b.center.x + face * 0.2f, b.center.y - b.extents.y * 0.05f, 0f);
        float dy = front.y - (b.min.y - 0.02f);
        float hitDeg = -Mathf.Asin(Mathf.Clamp(dy / Mathf.Max(0.1f, half * 1.7f), 0f, 0.95f)) * Mathf.Rad2Deg;   // 先が地面に届く向き
        parts.actWeapon = weapon != null;
        parts.actHands = true;
        float deg; Vector3 grip;

        if (t < 0.35f)   // ① 肩に担ぐ
        {
            float k = Ease(t / 0.35f);
            deg = 135f; grip = shoulder;
            float a = SideDeg(deg);
            Vector3 c = grip + Dir(a) * half * 0.75f;
            SetWeapon(Vector3.Lerp(startPos, c, k), Mathf.LerpAngle(startAngle, EnemyPartsVisual.WeaponAngleFor(weapon, a), k));
            clubDeg = a;
            parts.actRightHand = Vector3.Lerp(grip + new Vector3(face * 0.1f, -0.1f, 0f), grip + new Vector3(face * 0.02f, 0f, 0f), k);
            parts.actLeftHand = grip + new Vector3(face * 0.14f, -0.12f, 0f);
        }
        else if (t < 0.8f)   // ② 棍を肩に乗せたまま、両手をこすり合わせる
        {
            deg = 140f; grip = shoulder + new Vector3(0f, -0.02f, 0f);
            Club(grip, deg); clubDeg = SideDeg(deg);
            Vector3 chest = new Vector3(b.center.x + face * 0.14f, b.center.y + 0.02f, 0f);
            float rub = Mathf.Sin((t - 0.35f) * 38f) * 0.045f;
            parts.actRightHand = chest + new Vector3(rub, 0.01f, 0f);
            parts.actLeftHand = chest + new Vector3(-rub, -0.01f, 0f);
            parts.actHeadAngle = -face * 6f * Ease(K(0.35f, 0.5f, t)) * (1f - Ease(K(0.7f, 0.8f, t)));   // 手元を見る
            if (Cross(0.5f) || Cross(0.65f)) Sound.Play(Sound.MeleeSwing, 0.2f, null, 0.05f, 0.2f);
        }
        else if (t < 1.05f)   // ③ 握り直して、背中へ大きく担ぐ
        {
            float k = Ease(K(0.8f, 1.05f, t));
            deg = Mathf.Lerp(140f, 165f, k); grip = Vector3.Lerp(shoulder, overhead, k);
            Club(grip, deg); clubDeg = SideDeg(deg);
            parts.actHeadAngle = 0f;
            parts.actRootOffset = new Vector3(0f, Mathf.Round(1f * k) * px, 0f);
            HandsOn(grip);
        }
        else if (t < 1.45f)   // ④ ぐっと沈む（震えが強くなり、棍が赤熱・小石が浮く）
        {
            float k = K(1.05f, 1.45f, t);
            deg = 165f + 6f * k + Mathf.Sin(t * 70f) * 2.5f * k; grip = overhead + new Vector3(0f, -0.05f * Ease(k), 0f);
            Club(grip, deg); clubDeg = SideDeg(deg);
            HandsOn(grip);
            parts.actRootOffset = new Vector3(Mathf.Sin(t * 60f) * 0.01f * k, -Mathf.Round(2f * Ease(k)) * px, 0f);
            parts.actRootScale = new Vector3(1f + 0.06f * Ease(k), 1f - 0.06f * Ease(k), 1f);
            Heat(ClubTip(), 0.25f + 0.55f * k, 0.25f + 0.5f * k);
            if (t >= nextPebble) { nextPebble = t + 0.05f; Pebble(new Vector3(b.center.x + Random.Range(-0.5f, 0.5f), b.min.y + 0.02f, 0f), new Vector3(Random.Range(-0.1f, 0.1f), Random.Range(0.35f, 0.7f), 0f), 0f); }
            if (Cross(1.1f)) Sound.Play(Sound.EnemyWindup, 0.7f, null, 0.1f);
        }
        else if (t < climax)   // ⑤ 真上から叩きつける（だんだん速く）
        {
            float k = EaseIn(K(1.45f, climax, t));
            deg = Mathf.Lerp(171f, hitDeg, k); grip = Vector3.Lerp(overhead, front, k);
            Club(grip, deg); clubDeg = SideDeg(deg);
            HandsOn(grip);
            parts.actRootOffset = new Vector3(face * 0.04f * k, Mathf.Round(Mathf.Lerp(-2f, 0f, k)) * px, 0f);
            parts.actRootScale = new Vector3(Mathf.Lerp(1.06f, 0.96f, k), Mathf.Lerp(0.94f, 1.05f, k), 1f);
            Heat(ClubTip(), 0.8f, 0.8f);
            if (t >= nextGhost) { nextGhost = t + 0.025f; Ghost(); }
        }
        else if (t < 2.1f)   // ⑥ 決め：刺さったまま、体が沈んで戻る
        {
            float since = t - climax;
            float squash = Mathf.Exp(-since * 8f);
            float tug = t > 1.85f ? Mathf.Max(0f, Mathf.Sin((t - 1.85f) * 30f)) : 0f;   // 抜こうと揺する
            deg = hitDeg + tug * 3f; grip = front;
            Club(grip, deg); clubDeg = SideDeg(deg);
            HandsOn(grip);
            // 決めの光・地割れは、叩きつけた形に置いてから（前のフレームの、振り下ろしの途中の位置にならないように）
            if (!climaxed)
            {
                climaxed = true;
                Vector3 hit = ClubTip(); hit.y = Mathf.Max(hit.y, b.min.y - 0.06f);
                Dust(hit);
                CrackLine(hit, 1f); CrackLine(hit, -1f);
                for (int i = 0; i < 14; i++) Spark(hit);
                for (int i = 0; i < 10; i++) Pebble(hit, new Vector3(Random.Range(-2f, 2f), Random.Range(1f, 2.6f), 0f), 7f);
                CeilingFall(b.center.x);
                Burst(hit, SkillFx.Glow, 0.3f, 1.8f, HeatCol, 0.3f, 0.7f);
                CameraShake.Shake(0.32f, 0.4f);
                Haptics.Medium();
                Sound.PlayFirst("rockfall", Sound.EnemyHitCrit, 1f, null, 0.05f);
                Sound.PlayFirst(Sound.HitCombined, Sound.EnemyHitCrit, 0.8f, null, 0.05f);
            }
            parts.actRootOffset = new Vector3(face * 0.04f - face * 0.02f * tug, -Mathf.Round(2f * squash) * px, 0f);
            parts.actRootScale = new Vector3(1f + 0.08f * squash, 1f - 0.08f * squash, 1f);
            Heat(ClubTip(), 0.8f * (1f - K(climax, 2.1f, t) * 0.5f), 0.8f);
            if (t >= nextPebble && since < 0.35f) { nextPebble = t + 0.03f; CeilingPebble(b.center.x); }
        }
        else if (t < 2.4f)   // ⑦ ひねって引き抜き、肩に担ぎ直す（土が跳ねる）
        {
            float k = Ease(K(2.1f, 2.4f, t));
            if (Cross(2.12f)) { Vector3 tip = ClubTip(); for (int i = 0; i < 8; i++) Pebble(tip, new Vector3(Random.Range(-1f, 1f), Random.Range(0.8f, 1.8f), 0f), 6f); Sound.Play(Sound.MeleeSwing, 0.4f); }
            deg = Mathf.Lerp(hitDeg, 135f, k) + 25f * Mathf.Sin(k * Mathf.PI); grip = Vector3.Lerp(front, shoulder, k);
            Club(grip, deg); clubDeg = SideDeg(deg);
            HandsOn(grip);
            parts.actRootOffset = new Vector3(face * 0.04f * (1f - k), 0f, 0f); parts.actRootScale = Vector3.one;
            Heat(ClubTip(), 0.4f * (1f - k), 0.6f);
        }
        else   // ⑧ いつもの構えへ
        {
            float k = Ease(K(2.4f, length, t));
            Vector3 dp = lastPos; float da = lastAngle;
            PlayerController pl = PlayerController.Current;
            if (weapon != null && parts.DefaultWeaponPose(weapon, weaponData, pl != null ? pl.transform.position : transform.position + Vector3.down, out Vector3 p, out float a)) { dp = p; da = a; }
            if (!holdSet) { holdSet = true; holdPos = lastPos; holdAngle = lastAngle; }
            parts.actWeaponPos = Vector3.Lerp(holdPos, dp, k);
            parts.actWeaponAngle = Mathf.LerpAngle(holdAngle, da, k);
            parts.actHands = false;
            parts.actRootOffset = Vector3.zero; parts.actRootScale = Vector3.one;
            Heat(Vector3.zero, 0f, 0f);
        }
    }
    bool holdSet; Vector3 holdPos; float holdAngle;

    // ━━━ 鍛冶の名工：鉄輪刃を回して、水で焼き入れ（2026-12-23）━━━
    //   ① 片手で掲げる → ② 指先でくるくる回す（だんだん速く・赤熱・火花。顔は輪を見上げる）→ ③ ぱしっとつかんで止める
    //   → ④ 足元の水たまりへ突っ込む → ⑤ 決め「ジュッ」（白い湯気が吹き上がる・しぶき・刃が青白く光る）→ ⑥ 湯気の中で持ち上げ、体の前に立てて構える
    static readonly Color SteamCol = new Color(0.92f, 0.95f, 1f, 1f);
    static readonly Color WaterCol = new Color(0.45f, 0.7f, 1f, 1f);
    static readonly Color TemperCol = new Color(0.6f, 0.85f, 1f, 1f);   // 焼き入れた刃の青白い光
    SpriteRenderer puddle;
    float spinAngle;

    void Quench()
    {
        Bounds b = parts.BodyBounds;
        float px = 1f / 16f;
        float upright = EnemyPartsVisual.WeaponAngleFor(weapon, 90f);
        Vector3 hand0 = new Vector3(b.center.x + face * 0.2f, b.center.y + b.extents.y * 0.35f, 0f);   // 掲げた手（指先）
        Vector3 ringUp = hand0 + new Vector3(0f, half * 0.9f, 0f);                                     // 指先の上で回る輪の真ん中
        Vector3 water = new Vector3(b.center.x + face * 0.5f, b.min.y + 0.02f, 0f);                    // 足元の水たまり
        Vector3 ringIn = water + new Vector3(0f, half * 0.35f, 0f);                                    // 半分沈めた輪
        Vector3 rest = new Vector3(b.center.x - face * 0.16f, b.center.y - b.extents.y * 0.25f, 0f);   // 空いた手は腰へ
        parts.actWeapon = weapon != null;
        parts.actHands = true;

        if (t < 0.3f)   // ① 片手で掲げる
        {
            float k = Ease(t / 0.3f);
            SetWeapon(Vector3.Lerp(startPos, ringUp, k), Mathf.LerpAngle(startAngle, upright, k));
            parts.actRightHand = Vector3.Lerp(startPos, hand0, k);
            parts.actLeftHand = rest;
            parts.actRootOffset = new Vector3(0f, Mathf.Round(1f * k) * px, 0f);
        }
        else if (t < 1.05f)   // ② 指先でくるくる回す（だんだん速く・赤熱・火花）
        {
            float k = K(0.3f, 1.05f, t);
            spinAngle = 1080f * k * k;
            Vector3 wob = new Vector3(Mathf.Sin(t * 26f) * 0.012f, 0f, 0f) * k;
            SetWeapon(ringUp + wob, upright + spinAngle * face);
            parts.actRightHand = hand0 + wob * 0.5f;
            parts.actLeftHand = rest;
            parts.actHeadAngle = face * 8f * Ease(K(0.3f, 0.5f, t));   // 輪を見上げる
            parts.actRootOffset = new Vector3(0f, px, 0f);
            Heat(ringUp, 0.2f + 0.6f * k, 0.35f + 0.45f * k);
            if (Random.value < 0.15f + 0.7f * k) Spark(ringUp + (Vector3)(Random.insideUnitCircle.normalized * half * 0.8f));
            if (k > 0.4f && t >= nextGhost) { nextGhost = t + 0.04f; Ghost(); }
            if (Cross(0.6f) || Cross(0.82f) || Cross(0.98f)) Sound.Play(Sound.Release, 0.45f, null, 0.05f, 0.15f);
        }
        else if (t < 1.2f)   // ③ ぱしっとつかんで止める
        {
            float k = Ease(K(1.05f, 1.2f, t));
            if (Cross(1.06f)) { Sound.Play(Sound.MeleeSwing, 0.45f, null, 0.05f); for (int i = 0; i < 8; i++) Spark(ringUp); }
            SetWeapon(ringUp + new Vector3(0f, -0.03f * k, 0f), upright + Mathf.Round(spinAngle / 180f) * 180f * face);
            parts.actRightHand = Vector3.Lerp(hand0, ringUp + new Vector3(face * half * 0.3f, 0f, 0f), k);
            parts.actLeftHand = rest;
            parts.actHeadAngle = face * 8f * (1f - k);
            Heat(ringUp, 0.85f, 0.85f);
        }
        else if (t < climax)   // ④ 足元の水へ突っ込む（だんだん速く）
        {
            float k = EaseIn(K(1.2f, climax, t));
            if (puddle == null)
            {
                puddle = SkillFx.Make("ActPuddle", SkillFx.Glow, water, 0.9f, SkillFx.A(WaterCol, 0f), "Shadow", 4);
                puddle.transform.localScale = new Vector3(puddle.transform.localScale.x, puddle.transform.localScale.x * 0.3f, 1f);
            }
            puddle.color = SkillFx.A(WaterCol, 0.55f * Ease(K(1.2f, 1.35f, t)));
            Vector3 from = ringUp + new Vector3(0f, -0.03f, 0f);
            SetWeapon(Vector3.Lerp(from, ringIn, k), lastAngle);
            parts.actRightHand = lastPos + new Vector3(face * half * 0.3f, half * 0.2f * k, 0f);
            parts.actLeftHand = Vector3.Lerp(rest, lastPos + new Vector3(-face * half * 0.3f, half * 0.2f, 0f), k);
            parts.actRootOffset = new Vector3(face * 0.03f * k, Mathf.Round(Mathf.Lerp(1f, -2f, k)) * px, 0f);
            parts.actRootScale = new Vector3(1f + 0.04f * k, 1f - 0.05f * k, 1f);
            Heat(lastPos, 0.85f, 0.85f);
            if (t >= nextGhost) { nextGhost = t + 0.025f; Ghost(); }
        }
        else if (t < 2.05f)   // ⑤ 決め「ジュッ」：湯気が吹き上がり、刃が青白く光る
        {
            float since = t - climax;
            if (!climaxed)
            {
                climaxed = true;
                Sound.PlayFirst("quench_hiss", Sound.EnemySkill, 1f, null, 0.05f);
                Sound.PlayFirst(Sound.HitCombined, Sound.EnemyHitCrit, 0.5f, null, 0.05f);
                for (int i = 0; i < 8; i++) Steam(water + new Vector3(Random.Range(-0.3f, 0.3f), 0.05f, 0f), Random.Range(0f, 0.25f), 1f);
                for (int i = 0; i < 12; i++) Splash(water);
                Burst(water, SkillFx.Ring, 0.3f, 1.0f, WaterCol, 0.45f, 0.6f, 0f, "Shadow");
                Burst(ringIn, SkillFx.Glow, 0.3f, 1.0f, TemperCol, 0.35f, 0.4f);
                CameraShake.Shake(0.14f, 0.25f);
                Haptics.Medium();
            }
            float squash = Mathf.Exp(-since * 8f);
            SetWeapon(ringIn + new Vector3(Mathf.Sin(t * 60f) * 0.006f * squash, 0f, 0f), lastAngle);
            parts.actRightHand = lastPos + new Vector3(face * half * 0.3f, half * 0.2f, 0f);
            parts.actLeftHand = lastPos + new Vector3(-face * half * 0.3f, half * 0.2f, 0f);
            parts.actRootOffset = new Vector3(face * 0.03f, -Mathf.Round(2f * (0.5f + 0.5f * squash)) * px, 0f);
            parts.actRootScale = new Vector3(1f + 0.04f * squash, 1f - 0.05f * squash, 1f);
            float cool = K(climax, climax + 0.25f, t);   // 赤熱 → 青白
            Heat(lastPos, 0.85f - 0.25f * cool, 0.85f + 0.3f * cool, Color.Lerp(HeatCol, TemperCol, cool));
            if (t >= nextPebble) { nextPebble = t + 0.04f; Steam(water + new Vector3(Random.Range(-0.3f, 0.3f), 0.05f, 0f), 0f, 0.6f); }
        }
        else   // ⑥ 湯気の中で持ち上げ、体の前に立てて構える
        {
            float k = Ease(K(2.05f, length, t));
            Vector3 dp = lastPos; float da = lastAngle;
            PlayerController pl = PlayerController.Current;
            if (weapon != null && parts.DefaultWeaponPose(weapon, weaponData, pl != null ? pl.transform.position : transform.position + Vector3.down, out Vector3 p, out float a)) { dp = p; da = a; }
            if (!holdSet) { holdSet = true; holdPos = lastPos; holdAngle = lastAngle; }
            parts.actWeaponPos = Vector3.Lerp(holdPos, dp, k) + new Vector3(0f, 0.12f * Mathf.Sin(k * Mathf.PI), 0f);
            parts.actWeaponAngle = Mathf.LerpAngle(holdAngle, da, k);
            parts.actHands = false;
            parts.actRootOffset = Vector3.zero; parts.actRootScale = Vector3.one;
            Heat(parts.actWeaponPos, 0.6f * (1f - k), 1.1f, TemperCol);
            if (puddle != null) puddle.color = SkillFx.A(WaterCol, 0.55f * (1f - k));
            if (t >= nextPebble && k < 0.6f) { nextPebble = t + 0.07f; Steam(water + new Vector3(Random.Range(-0.3f, 0.3f), 0.05f, 0f), 0f, 0.6f); }
        }
    }

    // ━━━ からくりの番兵：ゼンマイを巻いて動き出す（2026-12-23）━━━
    //   ① 止まったまま、背中のゼンマイがきりきり回る（体ががくがく震える・かちかち）→ ② 胸の炉に火が入る（しゅっと蒸気）→ ③ 覗き穴に光
    //   → ④ 両腕を大きく開いて → 胸の前で打ち合わせる（決め：両側へ蒸気・金物の音・火花）→ ⑤ 構える
    static readonly Color FurnaceCol = new Color(1f, 0.55f, 0.2f, 1f);
    static readonly Color EyeCol = new Color(1f, 0.75f, 0.35f, 1f);
    SpriteRenderer windKey, windKey2, furnaceGlow, eyeGlow;
    Vector3 handR0, handL0; bool handsSet;

    void WindUp()
    {
        Bounds b = parts.BodyBounds;
        float px = 1f / 16f;
        Vector3 chest = new Vector3(b.center.x, b.center.y - b.extents.y * 0.05f, 0f);
        SpriteRenderer hr = parts.HeadRenderer;
        Vector3 eye = hr != null ? hr.bounds.center + new Vector3(0f, -hr.bounds.extents.y * 0.1f, 0f) : new Vector3(b.center.x, b.max.y + 0.1f, 0f);
        Vector3 keyAt = new Vector3(b.center.x - face * b.extents.x * 0.55f, b.max.y - 0.02f, 0f);   // 背中のゼンマイ（体の後ろ・肩の上に羽根がのぞく）
        if (!handsSet)
        {
            handsSet = true;
            handR0 = new Vector3(b.center.x + b.extents.x * 0.95f, b.center.y - b.extents.y * 0.25f, 0f);
            handL0 = new Vector3(b.center.x - b.extents.x * 0.95f, b.center.y - b.extents.y * 0.25f, 0f);
            SpriteRenderer bodySr = visual != null ? visual.MainBody : null;
            int baseOrder = bodySr != null ? bodySr.sortingOrder : 0;
            string layer = bodySr != null ? RenderLayers.GetName(bodySr) : "Enemy";
            windKey = SkillFx.Make("ActWindKey", SkillFx.Square, keyAt, 1f, new Color(0.55f, 0.42f, 0.22f, 1f), layer, baseOrder - 1);
            windKey2 = SkillFx.Make("ActWindKey2", SkillFx.Square, keyAt, 1f, new Color(0.42f, 0.3f, 0.16f, 1f), layer, baseOrder - 1);
            furnaceGlow = SkillFx.Make("ActFurnace", SkillFx.Glow, chest, 0.4f, SkillFx.A(FurnaceCol, 0f), "Effect", 41);
            eyeGlow = SkillFx.Make("ActEye", SkillFx.Glow, eye, 0.2f, SkillFx.A(EyeCol, 0f), "Effect", 42);
        }
        parts.actHands = true;
        // ゼンマイ（横から見た羽根が回る：横幅を cos で縮める）
        float keyTurn = t < 1.0f ? 900f * Ease(K(0f, 1.0f, t)) : 900f + 120f * (t - 1.0f);
        float kc = Mathf.Cos(keyTurn * Mathf.Deg2Rad);
        float keyAlpha = 1f - K(2.0f, length, t);
        SetBar(windKey, keyAt + new Vector3(0f, 0.12f, 0f), 0.36f * Mathf.Abs(kc) + 0.04f, 0.07f, keyAlpha);
        SetBar(windKey2, keyAt + new Vector3(0f, 0.02f, 0f), 0.06f, 0.16f, keyAlpha);   // 軸

        if (t < 1.0f)   // ① ゼンマイが回り、体ががくがく震える（だんだん強く）
        {
            float k = K(0f, 1.0f, t);
            float jolt = Mathf.Round(Mathf.Sin(t * 47f) * 1.5f * k) * px * 0.5f;
            parts.actRootOffset = new Vector3(jolt, Mathf.Round(Mathf.Abs(Mathf.Sin(t * 31f)) * k) * px * 0.5f, 0f);
            parts.actRightHand = handR0 + new Vector3(0f, jolt, 0f);
            parts.actLeftHand = handL0 + new Vector3(0f, -jolt, 0f);
            parts.actHeadAngle = Mathf.Round(Mathf.Sin(t * 23f) * 2f * k) * 2f;
            if (Cross(0.15f) || Cross(0.35f) || Cross(0.52f) || Cross(0.66f) || Cross(0.78f) || Cross(0.88f) || Cross(0.96f)) Sound.Play(Sound.MeleeSwing, 0.18f, null, 0.05f, 0.25f);
            Glow(furnaceGlow, chest, 0f, 0.4f, FurnaceCol);
            Glow(eyeGlow, eye, 0f, 0.2f, EyeCol);
        }
        else if (t < 1.25f)   // ② 胸の炉に火が入る（しゅっと蒸気）
        {
            float k = Ease(K(1.0f, 1.25f, t));
            if (Cross(1.02f))
            {
                Sound.PlayFirst("quench_hiss", Sound.EnemySkill, 0.5f, null, 0.05f);
                for (int i = 0; i < 4; i++) Steam(new Vector3(b.center.x + Random.Range(-0.2f, 0.2f), b.max.y, 0f), Random.Range(0f, 0.1f), 0.7f);
                Burst(chest, SkillFx.Glow, 0.2f, 0.9f, FurnaceCol, 0.3f, 0.7f);
            }
            parts.actRootOffset = new Vector3(0f, Mathf.Round(1f * k) * px, 0f);
            parts.actHeadAngle = 0f;
            parts.actRightHand = handR0; parts.actLeftHand = handL0;
            Glow(furnaceGlow, chest, 0.7f * k, 0.45f, FurnaceCol);
            Glow(eyeGlow, eye, 0f, 0.2f, EyeCol);
        }
        else if (t < 1.4f)   // ③ 覗き穴に光
        {
            float k = Ease(K(1.25f, 1.4f, t));
            if (Cross(1.27f)) Sound.Play(Sound.Release, 0.4f, null, 0.05f, 0.1f);
            parts.actRightHand = handR0; parts.actLeftHand = handL0;
            parts.actRootOffset = new Vector3(0f, px, 0f);
            Glow(furnaceGlow, chest, 0.7f, 0.45f, FurnaceCol);
            Glow(eyeGlow, eye, 0.9f * k, 0.22f + 0.1f * (1f - k), EyeCol);
        }
        else if (t < climax)   // ④ 両腕を大きく開いて → 胸の前で打ち合わせる（だんだん速く）
        {
            float open = Ease(K(1.4f, 1.55f, t)), shut = EaseIn(K(1.55f, climax, t));
            Vector3 wideR = handR0 + new Vector3(0.25f, 0.18f, 0f), wideL = handL0 + new Vector3(-0.25f, 0.18f, 0f);
            Vector3 meet = chest + new Vector3(0f, b.extents.y * 0.15f, 0f);
            parts.actRightHand = Vector3.Lerp(Vector3.Lerp(handR0, wideR, open), meet + new Vector3(0.04f, 0f, 0f), shut);
            parts.actLeftHand = Vector3.Lerp(Vector3.Lerp(handL0, wideL, open), meet + new Vector3(-0.04f, 0f, 0f), shut);
            parts.actRootOffset = new Vector3(0f, Mathf.Round(Mathf.Lerp(2f, 0f, shut)) * px, 0f);
            parts.actRootScale = new Vector3(Mathf.Lerp(1.04f, 0.97f, shut), Mathf.Lerp(0.97f, 1.03f, shut), 1f);
            Glow(furnaceGlow, chest, 0.7f + 0.2f * shut, 0.45f + 0.1f * shut, FurnaceCol);
            Glow(eyeGlow, eye, 0.9f, 0.22f, EyeCol);
        }
        else   // ⑤ 決め：蒸気が両側へ吹き出す → 構える
        {
            float since = t - climax;
            Vector3 meet = chest + new Vector3(0f, b.extents.y * 0.15f, 0f);
            if (!climaxed)
            {
                climaxed = true;
                Sound.PlayFirst(Sound.HitCombined, Sound.EnemyHitCrit, 0.9f, null, 0.05f);
                Sound.PlayFirst("quench_hiss", Sound.EnemySkill, 0.8f, null, 0.05f);
                for (int i = 0; i < 10; i++) Spark(meet);
                for (int s = -1; s <= 1; s += 2)
                    for (int i = 0; i < 6; i++)
                    {
                        Vector3 at = new Vector3(b.center.x + s * b.extents.x * 0.8f, b.center.y + Random.Range(-0.1f, 0.15f), 0f);
                        float sz = Random.Range(0.18f, 0.3f);
                        SpriteRenderer sr = SkillFx.Make("ActSteamSide", SkillFx.Glow, at, sz, SkillFx.A(SteamCol, 0f), "Effect", 12);
                        fx.Add(new Fx { sr = sr, life = Random.Range(0.6f, 0.9f), from = sz, to = sz * 2f, a0 = 0.4f, vel = new Vector3(s * Random.Range(1.4f, 2.4f), Random.Range(0.1f, 0.6f), 0f), age = -i * 0.03f });
                    }
                Burst(meet, SkillFx.Glow, 0.3f, 1.2f, FurnaceCol, 0.3f, 0.6f);
                CameraShake.Shake(0.2f, 0.3f);
                Haptics.Medium();
            }
            float squash = Mathf.Exp(-since * 9f);
            float back = Ease(K(2.0f, length, t));
            parts.actRightHand = Vector3.Lerp(meet + new Vector3(0.04f, 0f, 0f), handR0, back);
            parts.actLeftHand = Vector3.Lerp(meet + new Vector3(-0.04f, 0f, 0f), handL0, back);
            if (back >= 0.99f) parts.actHands = false;
            parts.actRootOffset = new Vector3(0f, -Mathf.Round(2f * squash) * px, 0f);
            parts.actRootScale = new Vector3(1f + 0.06f * squash, 1f - 0.06f * squash, 1f);
            Glow(furnaceGlow, chest, 0.9f - 0.3f * back, 0.5f, FurnaceCol);
            Glow(eyeGlow, eye, 0.9f - 0.4f * back, 0.22f, EyeCol);
        }
    }

    // ━━━ ドワーフの王：玉座から立ち上がる（2026-12-23）━━━
    //   ① 石の玉座に座っている（右手はひじ掛け・斧は横に立てかけてある）→ ② ゆっくり立ち上がる（玉座から小石）・斧をつかむ
    //   → ③ 頭の上で 1 回大きく回す（金のきらめき）→ ④ 石突きを床に突く（決め：土ぼこりの輪・揺れ・重い音）→ ⑤ 玉座が沈んで消える → ⑥ 構える
    static readonly Color ThroneStone = new Color(0.27f, 0.25f, 0.27f, 1f);
    static readonly Color ThroneDark = new Color(0.17f, 0.15f, 0.17f, 1f);
    static readonly Color ThroneEdge = new Color(0.4f, 0.37f, 0.38f, 1f);
    static readonly Color ThroneGold = new Color(0.85f, 0.68f, 0.3f, 1f);
    SpriteRenderer throneBack, throneSeat, throneArmL, throneArmR, throneTrim, throneTop, throneCrest, throneSeam1, throneSeam2, throneSeatEdge;
    Vector3 throneBase; float throneW;

    void ThroneRise()
    {
        Bounds b = parts.BodyBounds;
        float px = 1f / 16f;
        float flat = EnemyPartsVisual.WeaponAngleFor(weapon, 0f);
        float spinDir = face > 0f ? 1f : -1f;
        Vector3 overhead = new Vector3(b.center.x, b.center.y + b.extents.y * 0.95f, 0f);
        Vector3 lean = new Vector3(b.center.x + face * (b.extents.x + 0.22f), b.center.y - b.extents.y * 0.1f, 0f);
        float leanAngle = EnemyPartsVisual.WeaponAngleFor(weapon, face > 0f ? 75f : 105f);
        if (throneBack == null)
        {
            SpriteRenderer bodySr = visual != null ? visual.MainBody : null;
            int baseOrder = bodySr != null ? bodySr.sortingOrder : 0;
            string layer = bodySr != null ? RenderLayers.GetName(bodySr) : "Enemy";
            throneBase = new Vector3(b.center.x, b.min.y, 0f);
            throneW = b.size.x * 1.25f;
            throneBack = SkillFx.Make("ThroneBack", SkillFx.Square, throneBase, 1f, ThroneDark, layer, baseOrder - 4);
            throneTop = SkillFx.Make("ThroneTop", SkillFx.Square, throneBase, 1f, ThroneDark, layer, baseOrder - 4);
            throneSeam1 = SkillFx.Make("ThroneSeam1", SkillFx.Square, throneBase, 1f, ThroneStone, layer, baseOrder - 3);
            throneSeam2 = SkillFx.Make("ThroneSeam2", SkillFx.Square, throneBase, 1f, ThroneStone, layer, baseOrder - 3);
            throneTrim = SkillFx.Make("ThroneTrim", SkillFx.Square, throneBase, 1f, ThroneGold, layer, baseOrder - 3);
            throneCrest = SkillFx.Make("ThroneCrest", SkillFx.Square, throneBase, 1f, ThroneGold, layer, baseOrder - 3);
            throneSeatEdge = SkillFx.Make("ThroneSeatEdge", SkillFx.Square, throneBase, 1f, ThroneEdge, layer, baseOrder - 1);
            throneSeat = SkillFx.Make("ThroneSeat", SkillFx.Square, throneBase, 1f, ThroneStone, layer, baseOrder - 2);
            throneArmL = SkillFx.Make("ThroneArmL", SkillFx.Square, throneBase, 1f, ThroneStone, layer, baseOrder + 1);
            throneArmR = SkillFx.Make("ThroneArmR", SkillFx.Square, throneBase, 1f, ThroneStone, layer, baseOrder + 1);
        }
        // 玉座（⑤で沈んで消える）
        float sink = Ease(K(2.45f, 3.0f, t));
        float ta = 1f - K(2.75f, 3.05f, t);
        float h = b.size.y;
        Vector3 tb = throneBase + new Vector3(0f, -sink * h * 0.9f, 0f);
        // 背もたれ：体より少し狭く、頭の上で段になってとがる（暗い石・継ぎ目・金の縁と飾り）
        float bw = throneW * 0.78f;
        SetBar(throneBack, tb + new Vector3(0f, h * 0.62f, 0f), bw, h * 1.04f, ta);
        SetBar(throneTop, tb + new Vector3(0f, h * 1.2f, 0f), bw * 0.55f, h * 0.18f, ta);
        SetBar(throneTrim, tb + new Vector3(0f, h * 1.13f, 0f), bw * 1.04f, 0.045f, ta);
        SetBar(throneCrest, tb + new Vector3(0f, h * 1.31f, 0f), 0.08f, 0.08f, ta);
        SetBar(throneSeam1, tb + new Vector3(0f, h * 0.78f, 0f), bw * 0.96f, 0.03f, ta * 0.8f);
        SetBar(throneSeam2, tb + new Vector3(0f, h * 0.98f, 0f), bw * 0.96f, 0.03f, ta * 0.8f);
        // 座面とひじ掛け（明るい縁で、背もたれと分ける）
        SetBar(throneSeat, tb + new Vector3(0f, h * 0.17f, 0f), throneW * 1.05f, h * 0.34f, ta);
        SetBar(throneSeatEdge, tb + new Vector3(0f, h * 0.34f, 0f), throneW * 1.05f, 0.035f, ta);
        SetBar(throneArmL, tb + new Vector3(-throneW * 0.55f, h * 0.3f, 0f), 0.11f, h * 0.3f, ta);
        SetBar(throneArmR, tb + new Vector3(throneW * 0.55f, h * 0.3f, 0f), 0.11f, h * 0.3f, ta);
        if (t > 2.45f && t < 3.0f && Random.value < 0.5f) SkillParticles.Burst(throneBase + new Vector3(Random.Range(-throneW * 0.5f, throneW * 0.5f), 0.02f, 0f), new Color(0.6f, 0.55f, 0.5f, 0.9f), 1, 1.2f, 0.3f, 0.06f, 3f);

        parts.actWeapon = weapon != null;
        Vector3 armR = new Vector3(b.center.x + face * b.extents.x * 0.95f, b.center.y - b.extents.y * 0.35f, 0f);
        Vector3 knee = new Vector3(b.center.x - face * b.extents.x * 0.5f, b.min.y + b.extents.y * 0.3f, 0f);

        if (t < 0.8f)   // ① 座っている（ゆっくり息をする・うつむき気味）
        {
            float breath = Mathf.Sin(t * 5f) * 0.5f + 0.5f;
            parts.actHands = true;
            parts.actRightHand = armR; parts.actLeftHand = knee;
            parts.actRootOffset = new Vector3(0f, -Mathf.Round(3f - breath) * px, 0f);
            parts.actRootScale = new Vector3(1.05f, 0.93f + 0.01f * breath, 1f);
            parts.actHeadAngle = -face * 6f;
            SetWeapon(lean, leanAngle);
        }
        else if (t < 1.3f)   // ② ゆっくり立ち上がる・斧をつかむ
        {
            float k = Ease(K(0.8f, 1.3f, t));
            if (Cross(0.82f)) { Sound.Play(Sound.MeleeSwing, 0.25f, null, 0.05f, 0.4f); SkillParticles.Burst(throneBase + new Vector3(0f, h * 0.36f, 0f), new Color(0.6f, 0.55f, 0.5f, 0.9f), 6, 1.4f, 0.35f, 0.06f, 4f); }
            parts.actRootOffset = new Vector3(0f, -Mathf.Round(3f * (1f - k)) * px, 0f);
            parts.actRootScale = new Vector3(Mathf.Lerp(1.05f, 1f, k), Mathf.Lerp(0.93f, 1.02f, k), 1f);
            parts.actHeadAngle = Mathf.Lerp(-face * 6f, 0f, k);
            float grab = Ease(K(0.95f, 1.2f, t));
            if (grab < 1f)
            {
                parts.actHands = true;
                Vector3 handle = lean + new Vector3(-face * 0.02f, -0.05f, 0f);
                parts.actRightHand = Vector3.Lerp(armR, handle, grab);
                parts.actLeftHand = Vector3.Lerp(knee, knee + new Vector3(0f, 0.15f, 0f), k);
                SetWeapon(lean, leanAngle);
            }
            else
            {
                parts.actHands = false;
                SetWeapon(Vector3.Lerp(lean, overhead, Ease(K(1.2f, 1.3f, t)) * 0.3f), leanAngle);
            }
            if (Cross(1.2f)) Sound.Play(Sound.Release, 0.4f, null, 0.05f, 0.1f);
        }
        else if (t < 2.05f)   // ③ 頭の上へ掲げて 1 回大きく回す（金のきらめき）
        {
            parts.actHands = false;
            float k = K(1.3f, 2.05f, t);
            float up = Ease(Mathf.Min(1f, k * 3f));
            float turn = 360f * Ease(k);
            Vector3 wob = new Vector3(Mathf.Sin(t * 18f) * 0.015f, 0f, 0f);
            SetWeapon(Vector3.Lerp(lean, overhead, up) + wob * up, Mathf.LerpAngle(leanAngle, flat, up) + turn * spinDir * up);
            parts.actRootOffset = new Vector3(0f, Mathf.Round(2f * up) * px, 0f);
            parts.actRootScale = new Vector3(1f, 1f + 0.04f * up, 1f);
            parts.actHeadAngle = face * 6f * up;
            if (t >= nextGhost) { nextGhost = t + 0.035f; Ghost(); }
            if (Cross(1.6f)) { Sound.Play(Sound.Release, 0.6f, null, 0.05f, 0.1f); Burst(overhead, SkillFx.Glow, 0.15f, 0.7f, ThroneGold, 0.3f, 0.8f); }
            if (Random.value < 0.3f * up) Spark(overhead + (Vector3)(Random.insideUnitCircle * half));
        }
        else if (t < climax)   // ④ 振り下ろして、石突きを床へ（だんだん速く）
        {
            float k = EaseIn(K(2.05f, climax, t));
            Vector3 plant = new Vector3(b.center.x + face * 0.36f, b.min.y - 0.04f + half, 0f);
            SetWeapon(Vector3.Lerp(overhead, plant, k), Mathf.LerpAngle(lastAngle, EnemyPartsVisual.WeaponAngleFor(weapon, 90f), Mathf.Clamp01(k * 1.4f)));
            parts.actRootOffset = new Vector3(0f, Mathf.Round(Mathf.Lerp(2f, -1f, k)) * px, 0f);
            parts.actRootScale = new Vector3(1f, Mathf.Lerp(1.04f, 0.97f, k), 1f);
            parts.actHeadAngle = 0f;
            if (t >= nextGhost) { nextGhost = t + 0.03f; Ghost(); }
        }
        else if (t < 2.8f)   // ⑤ 決め：突き立てたまま沈んで戻る・玉座が沈む
        {
            if (!climaxed)
            {
                climaxed = true;
                Vector3 butt = new Vector3(b.center.x + face * 0.36f, b.min.y - 0.04f, 0f);
                Dust(butt);
                Burst(butt, SkillFx.Ring, 0.3f, 2.6f, SkillFx.A(ThroneGold, 0.8f), 0.45f, 0.7f, 0f, "Shadow");
                CameraShake.Shake(0.25f, 0.3f);
                Haptics.Heavy();
                Sound.PlayFirst(Sound.HitCombined, Sound.EnemyHitCrit, 0.95f, null, 0.05f);
            }
            float squash = Mathf.Exp(-(t - climax) * 9f);
            parts.actRootOffset = new Vector3(0f, -Mathf.Round(2f * squash) * px, 0f);
            parts.actRootScale = new Vector3(1f + 0.07f * squash, 1f - 0.07f * squash, 1f);
            SetWeapon(lastPos, lastAngle);
        }
        else   // ⑥ 構え直す
        {
            float k = Ease(K(2.8f, length, t));
            Vector3 dp = lastPos; float da = lastAngle;
            PlayerController pl = PlayerController.Current;
            if (weapon != null && parts.DefaultWeaponPose(weapon, weaponData, pl != null ? pl.transform.position : transform.position + Vector3.down, out Vector3 p, out float a)) { dp = p; da = a; }
            parts.actWeaponPos = Vector3.Lerp(lastPos, dp, k);
            parts.actWeaponAngle = Mathf.LerpAngle(lastAngle, da, k);
            parts.actRootOffset = Vector3.zero; parts.actRootScale = Vector3.one;
        }
    }

    void SetBar(SpriteRenderer sr, Vector3 at, float w, float h, float alpha)
    {
        if (sr == null) return;
        Vector2 n = sr.sprite != null ? (Vector2)sr.sprite.bounds.size : Vector2.one;
        sr.transform.position = at;
        sr.transform.localScale = new Vector3(w / n.x, h / n.y, 1f);
        Color c = sr.color; c.a = alpha; sr.color = c;
    }

    void Glow(SpriteRenderer sr, Vector3 at, float alpha, float size, Color col)
    {
        if (sr == null) return;
        sr.transform.position = at;
        SkillFx.SetDiameter(sr, size * (0.94f + 0.06f * Mathf.Sin(clock * 24f)));
        sr.color = SkillFx.A(col, Mathf.Clamp01(alpha));
    }

    // 湯気（ふくらみながら昇って消える）
    void Steam(Vector3 at, float delay, float strength)
    {
        float s = Random.Range(0.16f, 0.3f) * strength;
        SpriteRenderer sr = SkillFx.Make("ActSteam", SkillFx.Glow, at, s, SkillFx.A(SteamCol, 0f), "Effect", 12);
        fx.Add(new Fx { sr = sr, life = Random.Range(0.7f, 1.1f), from = s, to = s * 1.9f, a0 = 0.32f * strength, vel = new Vector3(Random.Range(-0.25f, 0.25f), Random.Range(0.9f, 1.7f) * strength, 0f), keepVel = true, age = -delay });
    }

    // 水しぶき（はねて落ちる）
    void Splash(Vector3 at)
    {
        SpriteRenderer sr = SkillFx.Make("ActSplash", SkillFx.Square, at, Random.Range(0.03f, 0.05f), WaterCol, "Effect", 10);
        float a = Random.Range(40f, 140f) * Mathf.Deg2Rad;
        fx.Add(new Fx { sr = sr, life = Random.Range(0.3f, 0.5f), from = 1f, to = 1f, a0 = 0.9f, vel = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f) * Random.Range(1.2f, 2.6f), fall = 7f });
    }

    void HandsOn(Vector3 grip)
    {
        Vector3 d = Dir(clubDeg);
        parts.actRightHand = grip;
        parts.actLeftHand = grip + d * Mathf.Min(0.16f, half * 0.35f);
    }

    // 棍の先の赤熱（止めた時間の中で、ここが位置と濃さを決める）
    void Heat(Vector3 at, float alpha, float size) => Heat(at, alpha, size, HeatCol);
    void Heat(Vector3 at, float alpha, float size, Color col)
    {
        if (alpha <= 0.01f) { if (heatGlow != null) heatGlow.color = SkillFx.A(col, 0f); return; }
        if (heatGlow == null) heatGlow = SkillFx.Make("ActHeat", SkillFx.Glow, at, size, SkillFx.A(col, 0f), "Effect", 41);
        heatGlow.transform.position = at;
        SkillFx.SetDiameter(heatGlow, size * (0.92f + 0.08f * Mathf.Sin(clock * 30f)));
        heatGlow.color = SkillFx.A(col, Mathf.Clamp01(alpha));
    }

    // 小石（fall＞0 で落ちる。0 ならふわっと浮いて消える）
    void Pebble(Vector3 at, Vector3 vel, float fall)
    {
        SpriteRenderer sr = SkillFx.Make("ActPebble", SkillFx.Square, at, Random.Range(0.04f, 0.08f), Color.Lerp(RockCol, Color.black, Random.value * 0.3f), "Effect", 8);
        fx.Add(new Fx { sr = sr, life = fall > 0f ? Random.Range(0.5f, 0.8f) : 0.5f, from = 1f, to = 1f, a0 = 1f, vel = vel, fall = fall, keepVel = fall <= 0f });
    }

    // 火花（はねて落ちる）
    void Spark(Vector3 at)
    {
        SpriteRenderer sr = SkillFx.Make("ActSpark", SkillFx.Square, at, Random.Range(0.03f, 0.05f), SparkCol, "Effect", 10);
        float a = Random.Range(20f, 160f) * Mathf.Deg2Rad;
        fx.Add(new Fx { sr = sr, life = Random.Range(0.25f, 0.45f), from = 1f, to = 1f, a0 = 1f, vel = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f) * Random.Range(1.5f, 3.5f), fall = 6f });
    }

    // 地面を走る地割れ（ぎざぎざの線が、少しずつ伸びていく）
    void CrackLine(Vector3 from, float dir)
    {
        Vector3 p = from;
        for (int i = 0; i < 7; i++)
        {
            float len = Random.Range(0.18f, 0.28f) * (1f - i * 0.06f);
            Vector3 q = p + new Vector3(dir * len, Random.Range(-0.06f, 0.06f), 0f);
            Vector3 mid = (p + q) * 0.5f, d = q - p;
            SpriteRenderer sr = SkillFx.Make("ActCrack", SkillFx.Square, mid, 1f, SkillFx.A(CrackCol, 0f), "Effect", 6);
            Vector2 n = sr.sprite != null ? (Vector2)sr.sprite.bounds.size : Vector2.one;
            sr.transform.localScale = new Vector3(d.magnitude / n.x, (0.08f - i * 0.007f) / n.y, 1f);
            sr.transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg);
            fx.Add(new Fx { sr = sr, life = 1.1f, from = 1f, to = 1f, a0 = 0.9f, age = -i * 0.035f });
            if (i % 2 == 0) { SpriteRenderer g = SkillFx.Make("ActCrackGlow", SkillFx.Glow, mid, 0.22f, SkillFx.A(HeatCol, 0f), "Effect", 5); fx.Add(new Fx { sr = g, life = 0.45f, from = 0.22f, to = 0.35f, a0 = 0.55f, age = -i * 0.035f }); }
            p = q;
        }
    }

    // 天井から小石と土ぼこりが降る（画面の上の端から）
    void CeilingFall(float cx)
    {
        for (int i = 0; i < 18; i++) CeilingPebble(cx);
        Camera cam = Camera.main;
        float top = cam != null && cam.orthographic ? cam.transform.position.y + cam.orthographicSize : transform.position.y + 3f;
        for (int i = 0; i < 6; i++)
        {
            Vector3 at = new Vector3(cx + Random.Range(-2.2f, 2.2f), top - Random.Range(0.1f, 0.4f), 0f);
            SpriteRenderer puff = SkillFx.Make("ActCeilDust", SkillFx.Glow, at, 0.4f, new Color(0.72f, 0.64f, 0.52f, 0.5f), "Effect", 6);
            fx.Add(new Fx { sr = puff, life = Random.Range(0.8f, 1.2f), from = 0.4f, to = 1.1f, a0 = 0.5f, vel = new Vector3(0f, -Random.Range(0.3f, 0.7f), 0f), keepVel = true, age = -Random.Range(0f, 0.2f) });
        }
    }
    void CeilingPebble(float cx)
    {
        Camera cam = Camera.main;
        float top = cam != null && cam.orthographic ? cam.transform.position.y + cam.orthographicSize : transform.position.y + 3f;
        Vector3 at = new Vector3(cx + Random.Range(-2.6f, 2.6f), top + Random.Range(0f, 0.3f), 0f);
        SpriteRenderer sr = SkillFx.Make("ActCeilPebble", SkillFx.Square, at, Random.Range(0.04f, 0.09f), Color.Lerp(RockCol, Color.black, Random.value * 0.35f), "Effect", 8);
        fx.Add(new Fx { sr = sr, life = Random.Range(0.9f, 1.3f), from = 1f, to = 1f, a0 = 1f, vel = new Vector3(Random.Range(-0.2f, 0.2f), -Random.Range(0.5f, 1.5f), 0f), fall = 7f, age = -Random.Range(0f, 0.25f) });
    }


    static readonly Color Gold = new Color(1f, 0.86f, 0.42f, 1f);
    static readonly Color Warm = new Color(1f, 0.92f, 0.62f, 1f);
    static Vector3 Dir(float deg) => new Vector3(Mathf.Cos(deg * Mathf.Deg2Rad), Mathf.Sin(deg * Mathf.Deg2Rad), 0f);

    // ━━━ ★ 2026-12-27 コードで描く村長とルチア：2 人で 1 つの芝居（開発者「剣を掲げる動きを、登場とスキルで大事に」）━━━
    //   村長：戸口の上着の山が起き上がり、剣を天へ掲げる（決め）→ 掲げたまま待つ
    //   ルチア：翅が開いて胸の火が伸びる（決め）→ 火が夫の剣先へ飛ぶ → 刃を伝って石の溝にともる → 2 人とも構える
    const float LampFly = 2.9f, LampLand = 4.2f, LampEnd = 6.2f;
    void Hoist()
    {
        gate.enterAt = t; parts.actWeapon = false; parts.actHands = false;
        parts.actRootOffset = Vector3.zero; parts.actRootScale = Vector3.one;
        WildDots.RealUntil = Time.unscaledTime + 1.2f;
        CameraLift = 0.5f * Ease(K((float)ChiefFigure.EnterProper, (float)ChiefFigure.EnterLit, t)) * (1f - Ease(K(length - 0.4f, length, t)));
        if (Cross((float)ChiefFigure.EnterStir)) ChiefFx.Grip(gate);
        if (t > (float)ChiefFigure.EnterRise && t < (float)ChiefFigure.EnterBack && t >= nextGhost) { nextGhost = t + 0.09f; ChiefFx.Scrape(gate); }
        if (!climaxed && t >= climax) { climaxed = true; ChiefFx.Hoist(gate); }
        // 妻が続けて出る時は、掲げたまま待つ
        if (t + Time.unscaledDeltaTime * speed * 2f >= length && !gate.hail && Kin() != null && StageCinematics.MoreBosses) gate.Hail(true);
    }
    EnemyController Kin()
    {
        foreach (EnemyController e in EnemyController.Active) if (e != null && !e.IsDeadNow && e.profile != null && e.profile.entranceAct == BossEntranceActKind.Prayer) return e;
        return null;
    }
    SpriteRenderer[] flames;
    void GiveLamp()
    {
        gate.enterAt = t; parts.actWeapon = false; parts.actHands = false; parts.actRootOffset = Vector3.zero; parts.actRootScale = Vector3.one;
        WildDots.RealUntil = Time.unscaledTime + 1.2f;
        if (!climaxed && t >= climax) { climaxed = true; ChiefFx.Open(gate); chief = FindChief(); }
        CodeFigureView he = chief != null ? CodeFigureView.For(chief) : null;
        if (t >= LampFly && t < LampLand)
        {
            if (flames == null)
            {
                lampFrom = gate.Muzzle + new Vector3(0f, 0.12f, 0f); flames = new SpriteRenderer[7];
                for (int i = 0; i < flames.Length; i++) { flames[i] = new GameObject("GivenLamp").AddComponent<SpriteRenderer>(); RenderLayers.Set(flames[i], "Effect"); flames[i].sortingOrder = 20 - i; flames[i].transform.localScale = Vector3.one * (i == 0 ? 1.8f : 1.5f - i * 0.16f); }
            }
            Vector3 to = he != null && he.hail ? he.SwordTip : he != null ? he.Feet + Vector3.up * 1.9f : lampFrom + new Vector3(0f, 2.2f, 0f), mid = (lampFrom + to) * 0.5f + new Vector3(0f, 0.8f, 0f);
            for (int i = 0; i < flames.Length; i++)
            {
                float k = Ease(K(LampFly, LampLand, t - i * 0.03f)); flames[i].enabled = t - i * 0.03f >= LampFly; flames[i].sprite = PrayerRingFx.Fire((int)(t * 14f) + i);
                Vector3 p = Vector3.Lerp(Vector3.Lerp(lampFrom, mid, k), Vector3.Lerp(mid, to, k), k); flames[i].transform.position = new Vector3(Mathf.Round(p.x * 48f) / 48f, Mathf.Round(p.y * 48f) / 48f, 0f);
            }
        }
        if (Cross(LampLand)) { DropFlames(); if (he != null) { he.LampLands(); ChiefFx.Lit(he); } }
        if (Cross(LampEnd - 0.6f) && he != null) he.Hail(false);
    }
    void DropFlames() { if (flames != null) foreach (SpriteRenderer f in flames) if (f != null) Destroy(f.gameObject); flames = null; }

    // ━━━ 村長：剣を抜き放つ ━━━
    void SwordDraw()
    {
        Bounds b = parts.BodyBounds;
        gate = CodeFigureView.For(GetComponent<EnemyController>());   // ★ 2026-12-26 コードで描く村長：同じ時刻で、描いた体が剣を抜く（ChiefFigure.Enter）
        if (gate != null) { Hoist(); return; }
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
                Vector3 tip = gate != null ? gate.Feet + new Vector3(face * 1.28f, 2.95f, 0f) : raised + Dir(raiseDeg) * half * 0.85f;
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
        gate = CodeFigureView.For(GetComponent<EnemyController>());   // ★ 2026-12-26 コードで描くルチア：翅がひらき、胸の火が高く燃える（MothFigure）
        if (gate != null) { GiveLamp(); return; }
        float px = 1f / 16f;
        Vector3 chest = new Vector3(b.center.x, b.center.y + b.extents.y * 0.12f, 0f);
        parts.actWeapon = false;
        parts.actHands = t < 2.0f;
        float inK = Ease(t / 0.45f);
        parts.actRightHand = Vector3.Lerp(chest + new Vector3(0.3f, -0.2f, 0f), chest + new Vector3(0.03f, 0f, 0f), inK);
        parts.actLeftHand = Vector3.Lerp(chest + new Vector3(-0.3f, -0.2f, 0f), chest + new Vector3(-0.03f, 0f, 0f), inK);
        parts.actRootOffset = new Vector3(0f, -Mathf.Round(1f * inK) * px, 0f);   // 少しうつむく
        Vector3 lampAt = gate != null ? gate.Muzzle + new Vector3(0f, 0.12f, 0f) : chest + new Vector3(0f, 0.06f, 0f);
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
            Vector3 to = chief != null ? chief.transform.position + new Vector3(0f, CodeFigureView.For(chief) != null ? 0.9f : 0.35f, 0f) : lampFrom + new Vector3(0f, 2.2f, 0f);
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

    // ━━━ ★ 2026-12-27 コードで描く獣使い（§37）：奥を振り返る → 面を直す → 長い一音。草が波のように伏せ、左右の闇に目がともり、獣が出て来る ━━━
    GrassWaveFx grass; ForestEyesFx[] lairEyes;
    void LongNote()
    {
        gate.enterAt = t; parts.actWeapon = false; parts.actHands = false; parts.actRootOffset = Vector3.zero; parts.actRootScale = Vector3.one;
        WildDots.RealUntil = Time.unscaledTime + 1.2f;
        CameraWide = 1f + 0.5f * Ease(K(climax + 0.1f, climax + 0.75f, t));
        if (Cross((float)TamerFigure.EnterHear)) TamerFx.Hear(gate); if (Cross((float)TamerFigure.EnterVow - 0.15f)) TamerFx.Grip(gate);
        if (Cross((float)TamerFigure.EnterRaise)) grass = GrassWaveFx.Spawn(gate.Feet, 4.5f);
        if (!climaxed && t >= climax) { climaxed = true; TamerFx.Long(gate); if (grass != null) grass.Beat(3.5f, 4.2f); }
        if (Cross(climax + 0.55f) && grass != null) grass.Beat(3f, 4.2f);
        const float EyesAt = 0.7f, RunAt = 1.35f;   // 決めからの秒：カメラが引いてから目がともる → 出て来る
        if (Cross(climax + EyesAt)) { lairEyes = new ForestEyesFx[beasts.Count]; for (int i = 0; i < beasts.Count; i++) { Beast b = beasts[i]; b.from = TamerFx.Edge(b.to + new Vector3(0f, i < 2 ? 0.55f : -0.1f, 0f), b.to.x < transform.position.x ? -1f : 1f); beasts[i] = b; lairEyes[i] = ForestEyesFx.Open(b.from, i * 0.11f, 4f); } }
        for (int i = 0; i < beasts.Count; i++)
        {
            Beast b = beasts[i]; if (b.e == null) continue; float k = K(climax + RunAt + i * 0.12f, climax + RunAt + i * 0.12f + 0.75f, t); if (k <= 0f) { if (t > climax + EyesAt) Set(b, b.from); continue; }
            CodeFigureView v = CodeFigureView.For(b.e); if (v != null && !v.called) { v.called = true; if (lairEyes != null && lairEyes[i] != null) lairEyes[i].Close(); WildDots.Burst(WildDots.Kind.Leaf, b.from, 6, 1.6f, 0.7f, 0.2f); }
            Set(b, Vector3.Lerp(b.from, b.to, 1f - (1f - k) * (1f - k)));
        }
        void Set(Beast b, Vector3 p) { b.e.transform.position = p; if (b.rb != null) b.rb.position = p; }
    }
    void BeastCall()
    {
        gate = CodeFigureView.For(GetComponent<EnemyController>()); if (gate != null) { LongNote(); return; }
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
        // ★ 2026-12-25 コードで描く弓長：矢は描いた絵が持つので、光と射ち上げを描いた矢の先に合わせる
        CodeFigureView figure = CodeFigureView.For(GetComponent<EnemyController>());
        if (figure != null) upPos = figure.Muzzle + Vector3.down * (ArrowLen - 0.2f);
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
            parts.actBowPull = draw;   // 弦も引く
            parts.actLeftHand = bow;
            parts.actRightHand = nock;
            ShowArrow(nock + Vector3.up * ArrowLen * 0.5f, 1f);
            parts.actRootOffset = new Vector3(0f, Mathf.Round(1f * draw) * px, 0f);
            parts.actRootScale = new Vector3(1f - 0.02f * draw, 1f + 0.04f * draw, 1f);   // 背を伸ばす
            parts.actHeadAngle = face * 8f * draw;   // 空を見上げる
            Vector3 tip = nock + Vector3.up * ArrowLen;
            if (t >= nextGhost) { nextGhost = t + 0.09f; Burst(tip, SkillFx.Ring, 0.55f, 0.08f, Star, 0.3f, 0.6f); }   // 光が矢じりへ集まる
            if (arrowTip != null) { arrowTip.transform.position = tip; SkillFx.SetDiameter(arrowTip, 0.12f + 0.25f * draw); arrowTip.color = SkillFx.A(Star, 0.4f + 0.6f * draw); }
            if (Cross(0.98f)) StarGlint.Spawn(tip, 0.6f, Star, 0.3f, !skill);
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
            parts.actBowPull = 0f;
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
                StarGlint.Spawn(skyAt, 1.4f, Star, 0.5f, !skill);
                if (!skill) Haptics.Medium();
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
        if (figure != null && arrow != null) arrow.enabled = false;
        // カメラ：放つ瞬間から上がり、構え直す時に戻る
        float lift = t < 1.12f ? 0f : t < 2.0f ? Ease(K(1.12f, 1.35f, t)) : 1f - Ease(K(2.0f, length, t));
        if (!skill) CameraLift = Lift * lift;
    }

    // ━━━ 樹の巫女＋守り人：守りの誓い（2026-12-15。開発者「a：守りの誓い」）━━━
    static readonly Color VowGreen = new Color(0.62f, 1f, 0.6f, 1f);
    static readonly Color Petal = new Color(1f, 0.7f, 0.82f, 1f);
    // ★ 2026-12-15 紹介は 2 人別々・芝居は 1 つ（開発者「巫女と守り手の紹介は別々で演出がワンセット」）：
    //   巫女の番＝本を開く・守り人が突き立てて片膝 → 巫女の決め（VowA・巫女の判子）→ VowHold で止めて待つ（巫女の名前の間）
    //   → 守り人の番（StageCinematics が守り人の Begin を呼ぶと続きから）＝光が流れ込む → 立って薙ぐ（VowB・守り人の判子）
    const float VowA = 1.15f, VowHold = 1.45f, VowRise = 2.45f, VowB = 2.85f, VowEnd = 3.85f;
    static BossEntranceAct vowWaiting;   // 守り人の番を待っている巫女の芝居
    float holdAt = -1f, holdTimer, clock;
    public float StampIn => Mathf.Max(0f, (climax - t) / speed);   // 次の決めまでの実際の秒
    void ReleaseHold()
    {
        holdAt = -1f; climax = VowB; speed = 1f;
        if (vowWaiting == this) vowWaiting = null;
    }
    EnemyController warden; EnemyPartsVisual wp; SpriteRenderer wSword; WeaponData wData; Rigidbody2D wrb;
    Vector3 wFrom, wTo, wSwordStart; float wSwordStartAng, wHalf; int wSwordOrder;
    MagicCircleFx vowCircle;
    float nextMote;
    void FindWarden()
    {
        foreach (EnemyController e in EnemyController.Active)
        {
            if (e == null || e.gameObject == gameObject || e.IsDeadNow) continue;
            if (!e.gameObject.name.Contains("守り人")) continue;
            if (Vector2.Distance(e.transform.position, transform.position) > 12f) continue;
            EnemyPartsVisual p = e.GetComponent<EnemyPartsVisual>();
            if (p == null || !p.enabled) continue;
            warden = e; wp = p; wrb = e.GetComponent<Rigidbody2D>();
            EnemyVisualController v = e.GetComponent<EnemyVisualController>();
            wSword = v != null ? v.GetHeldWeaponRenderer(0) : null;
            wData = v != null ? v.GetHeldWeaponData(0) : null;
            if (wSword != null && wSword.sprite != null)
            {
                Vector2 size = wSword.sprite.bounds.size;
                wHalf = Mathf.Max(size.x, size.y) * 0.5f * Mathf.Abs(wSword.transform.lossyScale.y);
                wSwordStart = wSword.transform.position; wSwordStartAng = wSword.transform.eulerAngles.z;
                wSwordOrder = wSword.sortingOrder; wSword.sortingOrder = 40;
            }
            wFrom = e.transform.position;
            PlayerController pl = PlayerController.Current;
            Vector3 toPl = pl != null ? pl.transform.position - transform.position : Vector3.down;
            toPl.z = 0f;
            if (toPl.sqrMagnitude < 0.01f) toPl = Vector3.down;
            float sx = Mathf.Abs(toPl.x) > 0.3f ? Mathf.Sign(toPl.x) : (wFrom.x >= transform.position.x ? 1f : -1f);
            wTo = transform.position + new Vector3(sx * 0.8f, -0.4f, 0f);   // 巫女の斜め前（カメラが寄った画面に 2 人とも入る）
            wp.actActive = true; wp.actWeapon = wSword != null;
            if (!skill) { holdAt = VowHold; vowWaiting = this; }
            return;
        }
    }

    void VowGuard()
    {
        alphaCtl = true;
        Bounds b = parts.BodyBounds;
        float px = 1f / 16f;
        PlayerController pl = PlayerController.Current;
        Vector3 target = pl != null ? pl.transform.position : transform.position + Vector3.down * 4f;
        Vector3 feet = new Vector3(b.center.x, b.min.y + 0.04f, 0f);
        // ── 巫女：★ 2026-12-15 素手で祈る（開発者「最初は武器を持っていない状態に」「祈るようなポーズ・後光が差す感じ・神々しく」）
        //   手を胸の前で組んでうつむく → 頭の後ろに後光（光の輪と、ゆっくり回る光の筋）・上から光の柱が差す
        //   → 決め（VowA）で後光が強く光る → 守り人の決め（VowB）の後、手の間に光から本が現れて構える
        Vector3 chest = new Vector3(b.center.x, b.center.y + b.extents.y * 0.12f, 0f);
        Vector3 head = HeadPos(b);   // 顔（目）の位置
        float inK = Ease(K(0f, 0.45f, t));
        float back = Ease(K(VowB + 0.3f, length, t));
        float bookIn = Ease(K(VowB, VowB + 0.4f, t));
        weaponAlpha = bookIn;
        weaponPop = 1f;
        Vector3 dp = chest; float da = startAngle;
        if (weapon != null && parts.DefaultWeaponPose(weapon, weaponData, target, out Vector3 p0, out float a0)) { dp = p0; da = a0; }
        if (weapon != null)
        {
            parts.actWeapon = true;
            SetWeapon(Vector3.Lerp(chest + Vector3.up * 0.04f, dp, back), Mathf.LerpAngle(da, da, back));
        }
        bool pray = t < VowB;
        parts.actHands = t < VowB + 0.5f;
        if (parts.actHands)
        {
            float sway = Mathf.Sin(clock * 2.2f) * 0.006f;
            Vector3 r = pray ? Vector3.Lerp(chest + new Vector3(0.3f, -0.2f, 0f), chest + new Vector3(0.03f, sway, 0f), inK) : lastPos + Vector3.right * 0.07f;
            Vector3 l = pray ? Vector3.Lerp(chest + new Vector3(-0.3f, -0.2f, 0f), chest + new Vector3(-0.03f, sway, 0f), inK) : lastPos + Vector3.left * 0.07f;
            parts.actRightHand = r; parts.actLeftHand = l;
        }
        float bow = inK * (1f - Ease(K(VowB, VowB + 0.3f, t)));
        parts.actRootOffset = new Vector3(0f, -Mathf.Round(1f * bow) * px, 0f);   // 少しうつむく
        parts.actRootScale = new Vector3(1f, 1f + 0.02f * bow, 1f);
        parts.actHeadAngle = 0f;
        Halo(head, feet, b);
        if (vowCircle == null && t < 0.2f)
        {
            vowCircle = MagicCircleFx.Spawn(feet, 2.4f, SkillFx.A(VowGreen, 0.9f), MagicCircleTextures.Style.Leaf, 60f, null, "Shadow", 3, 0.45f, 0f, 0.5f);   // 守り人の決めで閉じる（巫女の名前の間も残す）
            vowCircle.unscaled = !skill;
            Sound.PlayFirst(Sound.SkillCast, Sound.EnemySkill, 0.6f, null, 0.05f);
        }
        if (Cross(VowA))   // ★ 巫女の決め：後光が強く光り、花びらが弾ける（ここで巫女の判子）
        {
            Burst(head, SkillFx.Glow, 1.6f, 0.4f, HaloGold, 0.3f, 0.9f, 0f, "Shadow");
            Burst(head, SkillFx.Ring, 0.5f, 2.2f, HaloGold, 0.45f, 0.8f, 0f, "Shadow");
            Burst(feet, SkillFx.Ring, 0.4f, 2.4f, VowGreen, 0.45f, 0.7f, 0f, "Shadow");
            for (int i = 0; i < 12; i++)
            {
                SpriteRenderer pt = Leaf(chest); pt.color = Petal;
                float ang = Random.Range(0f, Mathf.PI * 2f);
                fx.Add(new Fx { sr = pt, leaf = true, spin = Random.Range(-500f, 500f), life = Random.Range(0.6f, 0.9f), from = 1f, to = 1f, a0 = 1f,
                                vel = new Vector3(Mathf.Cos(ang), Mathf.Sin(ang) + 0.5f, 0f) * Random.Range(1.4f, 2.4f), fall = 1.5f });
            }
            if (!skill) { CameraShake.Shake(0.06f, 0.15f); Haptics.Light(); }
            Sound.PlayFirst(Sound.EnemySkill, Sound.SkillCast, 0.7f, null, 0.05f);
        }
        if (Cross(VowB + 0.02f))   // 手の間の光から本が現れる
        {
            Burst(chest, SkillFx.Glow, 0.2f, 0.8f, Color.white, 0.35f, 0.9f);
            Burst(chest, SkillFx.Ring, 0.15f, 0.9f, HaloGold, 0.35f, 0.8f);
        }
        Vector3 src = chest + Vector3.up * 0.04f;   // 光・種の出どころ（組んだ手）
        if (t >= 0.25f && t < VowRise && clock >= nextGhost)   // 本から種と花びらが舞い上がる（巫女の名前の間も）
        {
            nextGhost = clock + (holdAt > 0f && t >= holdAt ? 0.09f : 0.05f);
            bool petal = Random.value < 0.5f;
            SpriteRenderer sr = petal ? Leaf(src) : SkillFx.Make("VowSeed", SkillFx.Glow, src, 0.08f, SkillFx.A(VowGreen, 0.9f), "Effect", 44);
            if (petal) sr.color = Petal;
            fx.Add(new Fx { sr = sr, leaf = petal, spin = Random.Range(-300f, 300f), life = Random.Range(0.7f, 1.1f), from = petal ? 1f : 0.08f, to = petal ? 1f : 0.04f, a0 = 0.95f,
                            vel = new Vector3(Random.Range(-0.7f, 0.7f), Random.Range(0.8f, 1.5f), 0f), fall = petal ? -0.2f : 0f, keepVel = !petal });
        }

        // ── 守り人：巫女の前へ出る → 大剣を突き立てて片膝 → 光を受ける → 立ち上がって抜き、大きく薙ぐ → 構える ──
        if (warden == null || wp == null) return;
        Vector3 wpos = Vector3.Lerp(wFrom, wTo, 1f - Mathf.Pow(1f - K(0f, 0.6f, t), 3f));
        warden.transform.position = wpos;
        if (wrb != null) wrb.position = wpos;
        Bounds wb = wp.BodyBounds;
        float wface = target.x >= wpos.x ? 1f : -1f;
        Vector3 plant = new Vector3(wb.center.x + wface * 0.22f, wb.min.y + wHalf * 0.75f, 0f);   // 剣先が地面に刺さる所の上（剣の真ん中）
        float plantAng = wSword != null ? EnemyPartsVisual.WeaponAngleFor(wSword, -90f) : 0f;
        float kneel = Ease(K(0.55f, 0.85f, t)) * (1f - Ease(K(VowRise, VowRise + 0.25f, t)));
        wp.actRootOffset = new Vector3(0f, -Mathf.Round(3f * kneel) * px, 0f);
        wp.actRootScale = new Vector3(1f + 0.04f * kneel, 1f - 0.1f * kneel, 1f);
        wp.actHeadAngle = -wface * 6f * kneel;   // うつむく
        Vector3 wdp = plant; float wda = plantAng;
        if (wSword != null && wp.DefaultWeaponPose(wSword, wData, target, out Vector3 p1, out float a1)) { wdp = p1; wda = a1; }
        Vector3 swordPos; float swordAng;
        Vector3 pivot = new Vector3(wb.center.x, wb.center.y + wb.extents.y * 0.1f, 0f);
        if (t < 0.55f) { float k = Ease(K(0.2f, 0.55f, t)); swordPos = Vector3.Lerp(wSwordStart, plant + Vector3.up * 0.3f, k); swordAng = Mathf.LerpAngle(wSwordStartAng, plantAng, k); }
        else if (t < VowRise) { float k = EaseIn(K(0.55f, 0.7f, t)); swordPos = Vector3.Lerp(plant + Vector3.up * 0.3f, plant, k); swordAng = plantAng; }
        else if (t < VowB - 0.08f)   // 立ち上がりながら引き抜いて、頭の上の後ろへ振りかぶる
        {
            float k = Ease(K(VowRise, VowB - 0.08f, t));
            Vector3 raised = pivot + Dir(90f + wface * 40f) * wHalf * 0.7f;
            swordPos = Vector3.Lerp(plant, raised, k);
            swordAng = Mathf.LerpAngle(plantAng, EnemyPartsVisual.WeaponAngleFor(wSword, 90f + wface * 40f), k);
        }
        else if (t < VowB + 0.12f)   // 決め：大きく横に薙ぐ（後ろの上 → 前を通って反対の下へ）
        {
            float k = K(VowB - 0.08f, VowB + 0.12f, t);
            float sw = k < 0.5f ? EaseIn(k * 2f) * 0.5f : 0.5f + (1f - (1f - (k - 0.5f) * 2f) * (1f - (k - 0.5f) * 2f)) * 0.5f;
            float deg = Mathf.LerpAngle(90f + wface * 40f, 90f + wface * 40f - wface * 230f, sw);
            deg = (90f + wface * 40f) - wface * 230f * sw;
            swordPos = pivot + Dir(deg) * wHalf * 0.7f;
            swordAng = EnemyPartsVisual.WeaponAngleFor(wSword, deg);
            if (t >= nextMote) { nextMote = t + 0.02f; WardenGhost(); }
        }
        else   // 振り抜いた所から、いつもの構えへ
        {
            float end = (90f + wface * 40f) - wface * 230f;
            float k = Ease(K(VowB + 0.12f, length, t));
            swordPos = Vector3.Lerp(pivot + Dir(end) * wHalf * 0.7f, wdp, k);
            swordAng = Mathf.LerpAngle(EnemyPartsVisual.WeaponAngleFor(wSword, end), wda, k);
        }
        wp.actWeaponPos = swordPos; wp.actWeaponAngle = swordAng;
        Vector3 hilt = swordPos - Dir(swordAng + (wSword != null && wSword.sprite != null && wSword.sprite.bounds.size.y >= wSword.sprite.bounds.size.x ? 90f : 0f)) * wHalf * 0.75f;
        wp.actHands = t < VowB + 0.5f;
        if (wp.actHands) { wp.actRightHand = hilt; wp.actLeftHand = hilt + Vector3.down * 0.05f; }
        if (Cross(0.7f))   // 剣先が地面に刺さる
        {
            Vector3 tip = plant + Vector3.down * wHalf * 0.75f;
            Dust(tip);
            if (!skill) CameraShake.Shake(0.05f, 0.1f);
            Sound.Play(Sound.MeleeSwing, 0.4f);
        }
        if (t >= VowA + 0.3f && t < VowRise && clock >= nextMote && (holdAt < 0f || t < holdAt))   // 本から光の粒が守り人へ流れ込む（弧を描いて。守り人の番になってから）
        {
            nextMote = clock + 0.04f;
            Vector3 from = src, to = new Vector3(wb.center.x, wb.center.y + wb.extents.y * 0.3f, 0f);
            Vector3 mid = (from + to) * 0.5f + Vector3.up * Random.Range(0.4f, 0.8f) + Vector3.right * Random.Range(-0.3f, 0.3f);
            SpriteRenderer mote = SkillFx.Make("VowMote", SkillFx.Glow, from, 0.12f, SkillFx.A(VowGreen, 0.95f), "Effect", 44);
            fx.Add(new Fx { sr = mote, path = true, p0 = from, p1 = mid, p2 = to, life = 0.45f, from = 0.12f, to = 0.08f, a0 = 0.95f });
        }
        if (t >= VowA + 0.4f && t < VowRise && Mathf.Repeat(t, 0.14f) < Mathf.Repeat(prevT, 0.14f))   // 守り人の足元に光が集まる（輪は地面に。体には重ねない）
            Burst(new Vector3(wb.center.x, wb.min.y + 0.04f, 0f), SkillFx.Ring, 1.3f, 0.3f, VowGreen, 0.3f, 0.55f, 0f, "Shadow");
        if (Cross(VowB))   // 決め：薙いだ所から葉と光が弾ける
        {
            Vector3 at = pivot + Dir(90f + wface * 40f - wface * 115f) * wHalf;
            Burst(at, SkillFx.Glow, 1.2f, 0.25f, Color.white, 0.2f, 0.9f);
            Burst(new Vector3(wb.center.x, wb.min.y + 0.04f, 0f), SkillFx.Ring, 0.3f, 2.6f, VowGreen, 0.4f, 0.8f, 0f, "Shadow");
            Rays(pivot, 8, 0.4f, 1.5f, VowGreen, 0.25f);
            for (int i = 0; i < 16; i++)
            {
                SpriteRenderer lf = Leaf(at);
                float ang = Random.Range(0f, Mathf.PI * 2f);
                fx.Add(new Fx { sr = lf, leaf = true, spin = Random.Range(-600f, 600f), life = Random.Range(0.6f, 0.9f), from = 1f, to = 1f, a0 = 1f,
                                vel = new Vector3(Mathf.Cos(ang), Mathf.Sin(ang), 0f) * Random.Range(1.8f, 3.2f), fall = 2f });
            }
            if (vowCircle != null) { vowCircle.Close(); vowCircle = null; }
            if (!skill) { CameraShake.Shake(0.12f, 0.22f); Haptics.Medium(); }
            Sound.PlayFirst(Sound.EnemySkill, Sound.SkillCast, 0.9f, null, 0.05f);
        }
    }

    // ━━━ エルフの王子の分身：光の降臨（2026-12-15。開発者「a」）━━━
    SpriteRenderer descendBeam, descendCore;
    float nextMote2;
    void PrinceDescend()
    {
        alphaCtl = true;
        Bounds b = parts.BodyBounds;
        float px = 1f / 16f;
        Vector3 feet = new Vector3(b.center.x, b.min.y + 0.04f, 0f);
        Vector3 head = HeadPos(b);
        Vector3 side = Vector3.right * face;
        // ① 空から光の柱が降りてくる（体の後ろ）
        float top = b.max.y + 5f;
        float down = Ease(K(0f, 0.55f, t));
        float beamOut = Ease(K(1.3f, 1.9f, t));
        if (descendBeam == null)
        {
            descendBeam = SkillFx.Make("DescendBeam", SkillFx.Glow, feet, 1f, SkillFx.A(HaloGold, 0f), "Shadow", 60);
            descendCore = SkillFx.Make("DescendCore", SkillFx.Square, feet, 1f, new Color(1f, 1f, 0.9f, 0f), "Shadow", 61);
        }
        float bottom = Mathf.Lerp(top, feet.y - 0.1f, down);
        float native = descendBeam.sprite != null ? descendBeam.sprite.bounds.size.x : 1f;
        descendBeam.transform.position = new Vector3(b.center.x, (top + bottom) * 0.5f, 0f);
        descendBeam.transform.localScale = new Vector3(Mathf.Lerp(0.9f, 0.15f, beamOut) / native, Mathf.Max(0.1f, (top - bottom) * 1.1f) / native, 1f);
        descendBeam.color = SkillFx.A(HaloGold, 0.95f * (1f - beamOut) * (0.9f + 0.1f * Mathf.Sin(clock * 9f)));
        Vector2 cn = descendCore.sprite != null ? (Vector2)descendCore.sprite.bounds.size : Vector2.one;   // 柱の芯（はっきり見える白い光）
        descendCore.transform.position = descendBeam.transform.position;
        descendCore.transform.localScale = new Vector3(Mathf.Lerp(0.32f, 0.04f, beamOut) / cn.x, Mathf.Max(0.1f, top - bottom) / cn.y, 1f);
        descendCore.color = new Color(1f, 1f, 0.9f, 0.55f * (1f - beamOut));
        if (t < 0.05f && prevT == 0f) Sound.Play(Sound.EnemyWindup, 0.7f, null, 0.1f);
        if (Cross(0.55f))   // 柱が地面に届く
        {
            Burst(feet, SkillFx.Ring, 0.3f, 2.2f, HaloGold, 0.45f, 0.8f, 0f, "Shadow");
            Burst(feet + Vector3.up * 0.3f, SkillFx.Glow, 1.4f, 0.3f, Color.white, 0.3f, 0.8f);
            if (!skill) CameraShake.Shake(0.05f, 0.12f);
            Sound.PlayFirst(Sound.SkillCast, Sound.EnemySkill, 0.6f, null, 0.05f);
        }
        if (t >= 0.2f && t < 1.6f && clock >= nextMote2)   // 柱の中を光の粒が降る
        {
            nextMote2 = clock + 0.035f;
            Vector3 at = new Vector3(b.center.x + Random.Range(-0.35f, 0.35f), Mathf.Min(top, b.max.y + Random.Range(0.6f, 2.2f)), 0f);
            SpriteRenderer m = SkillFx.Make("DescendMote", SkillFx.Glow, at, 0.08f, SkillFx.A(HaloGold, 0.9f), "Effect", 44);
            fx.Add(new Fx { sr = m, life = Random.Range(0.6f, 0.9f), from = 0.09f, to = 0.04f, a0 = 0.9f, vel = new Vector3(0f, -Random.Range(1.6f, 2.6f), 0f), keepVel = true });
        }
        // ② 柱の中に、うつむいた王子が現れる → ③ 葉冠が光って顔を上げる
        bodyAlpha = Ease(K(0.55f, 1.25f, t));
        float bow = Ease(K(0.55f, 0.8f, t)) * (1f - Ease(K(1.3f, 1.55f, t)));
        parts.actRootOffset = new Vector3(0f, -Mathf.Round(1f * bow) * px, 0f);
        parts.actRootScale = new Vector3(1f, 1f - 0.02f * bow, 1f);
        parts.actHeadAngle = 0f;
        if (Cross(1.3f))
        {
            Vector3 crown = new Vector3(head.x, b.max.y - 0.04f, 0f);
            StarGlint.Spawn(crown, 0.55f, HaloGold, 0.35f, !skill);
            Burst(crown, SkillFx.Glow, 0.6f, 0.15f, Color.white, 0.2f, 0.9f);
            Sound.Play(Sound.Release, 0.35f, null, 0.05f, 0.1f);
        }
        // ④ 片手を高く掲げると、頭の上に魔法陣が開く → 陣の中から弓が降りてきて、掲げた手でつかむ
        // ⑤ 弓を前へ下ろし、両手で構える（決め：構えが決まった所で光が弾ける）
        //   ★ 2026-12-15 関係ない所へ矢を放つのは違和感（開発者「片手を上に掲げ、魔法陣が展開。弓が現れてそれをキャッチ。両手で構え」）
        Vector3 aimTarget = new Vector3(b.center.x, b.center.y, 0f) + side * 6f;
        Vector3 dp = transform.position; float da = startAngle;
        if (weapon != null && parts.DefaultWeaponPose(weapon, weaponData, aimTarget, out Vector3 p0, out float a0)) { dp = p0; da = a0; }
        float upAng = da;   // 掲げた手でも弓は縦（横にすると棒に見える）
        Vector3 shoulder = new Vector3(b.center.x + face * 0.12f, b.center.y + b.extents.y * 0.35f, 0f);
        Vector3 raised = new Vector3(b.center.x + face * 0.22f, b.max.y + 0.12f, 0f);    // 掲げた手
        Vector3 circleAt = raised + Vector3.up * 0.3f;                                    // 頭の上の魔法陣
        Vector3 holdAt = new Vector3(b.center.x, b.center.y + b.extents.y * 0.05f, 0f) + side * 0.42f;   // 両手の構え
        float lift = Ease(K(1.45f, 1.75f, t)) * (1f - Ease(K(2.2f, 2.5f, t)));   // 手を掲げている度合い
        Vector3 hand = Vector3.Lerp(shoulder, raised, lift);
        weaponAlpha = Ease(K(1.85f, 2.05f, t));
        weaponPop = 0.7f + 0.3f * Ease(K(1.85f, 2.1f, t));
        parts.actBowPull = 0f;
        if (weapon != null)
        {
            parts.actWeapon = true;
            Vector3 pos; float ang;
            if (t < 2.1f)   // 陣の中から降りてくる（くるりと回りながら）
            {
                float k = Ease(K(1.85f, 2.1f, t));
                pos = Vector3.Lerp(circleAt + Vector3.up * 0.1f, raised + Vector3.up * 0.05f, k);
                ang = upAng + (1f - k) * 180f;
            }
            else if (t < 2.2f)   // つかんだ（少し沈む）
            {
                pos = raised + Vector3.up * 0.05f - Vector3.up * 0.04f * Mathf.Sin(Mathf.PI * K(2.1f, 2.2f, t));
                ang = upAng;
            }
            else if (t < climax)   // 前へ下ろして構える
            {
                float k = Ease(K(2.2f, climax, t));
                pos = Vector3.Lerp(raised + Vector3.up * 0.05f, holdAt, k);
                ang = Mathf.LerpAngle(upAng, da, k);
            }
            else   // 構えたまま少しこらえて、いつもの構えへ
            {
                float since = t - climax;
                pos = Vector3.Lerp(holdAt + side * 0.03f * Mathf.Exp(-since * 9f), dp, Ease(K(climax + 0.35f, length, t)));
                ang = Mathf.LerpAngle(da, da, 1f);
            }
            SetWeapon(pos, ang);
        }
        parts.actHands = t < climax + 0.45f;
        if (parts.actHands)
        {
            Vector3 low = new Vector3(b.center.x, b.center.y - b.extents.y * 0.15f, 0f);
            Vector3 up = t < 2.1f ? hand : lastPos;   // 掲げた手（弓をつかんでからは弓の握り）
            Vector3 other = t < 2.3f ? low - side * 0.06f : lastPos - side * 0.14f;   // 構えでは弦に手を添える
            parts.actRightHand = face > 0f ? up : other;
            parts.actLeftHand = face > 0f ? other : up;
        }
        if (Cross(1.7f))   // 頭の上に魔法陣が開く
        {
            MagicCircleFx c = MagicCircleFx.Spawn(circleAt, 0.9f, SkillFx.A(HaloGold, 0.95f), MagicCircleTextures.Style.Leaf, 0.75f, null, "Effect", 8, 0.18f, 0f, 0.25f);
            c.unscaled = !skill;
            Burst(circleAt, SkillFx.Glow, 0.3f, 1.2f, HaloGold, 0.3f, 0.7f);
            Sound.Play(Sound.EnemyWindup, 0.5f, null, 0.1f);
        }
        if (t >= 1.75f && t < 2.05f && clock >= nextMote2)   // 陣から光の粒がこぼれる
        {
            nextMote2 = clock + 0.03f;
            Vector3 at = circleAt + new Vector3(Random.Range(-0.4f, 0.4f), Random.Range(-0.05f, 0.05f), 0f);
            SpriteRenderer m = SkillFx.Make("CircleMote", SkillFx.Glow, at, 0.07f, SkillFx.A(HaloGold, 0.9f), "Effect", 44);
            fx.Add(new Fx { sr = m, life = 0.5f, from = 0.08f, to = 0.03f, a0 = 0.9f, vel = new Vector3(0f, -1.4f, 0f), keepVel = true });
        }
        if (Cross(2.1f))   // つかむ
        {
            Burst(raised + Vector3.up * 0.05f, SkillFx.Glow, 0.7f, 0.15f, Color.white, 0.18f, 0.9f);
            StarGlint.Spawn(raised + Vector3.up * 0.05f, 0.45f, HaloGold, 0.3f, !skill);
            Sound.Play(Sound.Release, 0.4f, null, 0.05f, 0.1f);
        }
        if (Cross(climax))   // 決め：両手で構える
        {
            Burst(holdAt, SkillFx.Glow, 1.3f, 0.25f, Color.white, 0.22f, 0.9f);
            Burst(new Vector3(b.center.x, b.center.y, 0f), SkillFx.Ring, 0.3f, 2.4f, HaloGold, 0.4f, 0.8f, 0f, "Shadow");
            Rays(holdAt, 8, 0.3f, 1.1f, HaloGold, 0.25f);
            if (!skill) { CameraShake.Shake(0.08f, 0.16f); Haptics.Medium(); }
            Sound.PlayFirst(Sound.EnemySkill, Sound.SkillCast, 0.8f, null, 0.05f);
        }
    }

    // 後光：頭の後ろの柔らかい光・光の輪・ゆっくり回る光の筋、上から差す光の柱（敵より下の層＝体の後ろ）。守り人の決めの後に消える
    static readonly Color HaloGold = new Color(1f, 0.9f, 0.6f, 1f);
    SpriteRenderer haloGlow, haloRing, haloBeam;
    readonly List<SpriteRenderer> haloRays = new List<SpriteRenderer>();
    void Halo(Vector3 head, Vector3 feet, Bounds b)
    {
        float k = Ease(K(0.15f, 0.9f, t)) * (1f - Ease(K(VowB + 0.1f, VowB + 0.7f, t)));
        float flare = t >= VowA && t < VowA + 0.5f ? 1f - (t - VowA) / 0.5f : 0f;
        float pulse = 1f + Mathf.Sin(clock * 3f) * 0.05f;
        if (haloGlow == null)
        {
            haloGlow = SkillFx.Make("HaloGlow", SkillFx.Glow, head, 0.1f, SkillFx.A(HaloGold, 0f), "Shadow", 60);
            haloRing = SkillFx.Make("HaloRing", SkillFx.Ring, head, 0.1f, SkillFx.A(HaloGold, 0f), "Shadow", 62);
            haloBeam = SkillFx.Make("HaloBeam", SkillFx.Glow, head, 1f, SkillFx.A(HaloGold, 0f), "Shadow", 59);
            for (int i = 0; i < 12; i++) haloRays.Add(SkillFx.Make("HaloRay", SkillFx.Glow, head, 1f, SkillFx.A(HaloGold, 0f), "Shadow", 61));
        }
        haloGlow.transform.position = head;
        SkillFx.SetDiameter(haloGlow, Mathf.Lerp(0.3f, 1.5f, k) * pulse * (1f + 0.4f * flare));
        haloGlow.color = SkillFx.A(HaloGold, (0.55f + 0.35f * flare) * k);
        haloRing.transform.position = head;
        SkillFx.SetDiameter(haloRing, Mathf.Lerp(0.2f, 0.75f, k) * (1f + 0.15f * flare));
        haloRing.color = SkillFx.A(HaloGold, (0.75f + 0.25f * flare) * k);
        // 上から差す光の柱（頭の上から足元まで、細長く）
        float top = b.max.y + 2.5f, bottom = feet.y;
        haloBeam.transform.position = new Vector3(head.x, (top + bottom) * 0.5f, 0f);
        float native = haloBeam.sprite != null ? haloBeam.sprite.bounds.size.x : 1f;
        haloBeam.transform.localScale = new Vector3(Mathf.Lerp(0.2f, 0.75f, k) / native, (top - bottom) * 1.1f / native, 1f);
        haloBeam.color = SkillFx.A(HaloGold, (0.28f + 0.2f * flare) * k * (0.9f + 0.1f * Mathf.Sin(clock * 5f)));
        for (int i = 0; i < haloRays.Count; i++)
        {
            SpriteRenderer r = haloRays[i];
            float ang = clock * 14f + 360f / haloRays.Count * i;
            float len = (i % 2 == 0 ? 1.1f : 0.7f) * Mathf.Lerp(0.2f, 1f, k) * (1f + 0.35f * flare);
            Vector3 d = Dir(ang);
            r.transform.position = head + d * (0.2f + len * 0.5f);
            r.transform.rotation = Quaternion.Euler(0f, 0f, ang);
            float n = r.sprite != null ? r.sprite.bounds.size.x : 1f;
            r.transform.localScale = new Vector3(len / n, 0.07f / n, 1f);
            r.color = SkillFx.A(HaloGold, (0.4f + 0.3f * flare) * k * (0.8f + 0.2f * Mathf.Sin(clock * 4f + i)));
        }
    }
    // 顔の位置：目の位置（絵に対する割合）から。無ければ体の上の方
    Vector3 HeadPos(Bounds b)
    {
        Vector2 eye = visual != null && visual.overrideEyeAnchor ? visual.eyeAnchor : new Vector2(0.5f, 0.75f);
        return new Vector3(b.center.x, Mathf.Lerp(b.min.y, b.max.y, eye.y) + 0.03f, 0f);
    }
    void DestroyHalo()
    {
        if (haloGlow != null) Destroy(haloGlow.gameObject);
        if (haloRing != null) Destroy(haloRing.gameObject);
        if (haloBeam != null) Destroy(haloBeam.gameObject);
        foreach (SpriteRenderer r in haloRays) if (r != null) Destroy(r.gameObject);
        haloRays.Clear();
    }

    // 薙いでいる大剣の残像
    void WardenGhost()
    {
        if (wSword == null || wSword.sprite == null) return;
        GameObject g = new GameObject("VowGhost");
        g.transform.SetPositionAndRotation(wSword.transform.position, wSword.transform.rotation);
        g.transform.localScale = wSword.transform.lossyScale;
        SpriteRenderer sr = g.AddComponent<SpriteRenderer>();
        sr.sprite = wSword.sprite;
        sr.sortingLayerID = wSword.sortingLayerID;
        sr.sortingOrder = 39;
        sr.color = new Color(0.8f, 1f, 0.75f, 0.6f);
        fx.Add(new Fx { sr = sr, life = 0.18f, from = 1f, to = 1f, a0 = 0.6f });
    }

    // ━━━ 浅瀬の弓長（コードで描く姿）：霧の中の鷺（2026-12-26。開発者「登場をゲームに入れてください」）━━━
    //   霧の中にうずくまった影 → 首をもたげる → 沈む → 外套が一気に開き、霧が輪の形に退く（決め）→ 弓を背へ戻す
    //   体の動きと時間割は HeronFigure.Enter、霧は EntranceMist。前の絵で出す時は、下の葉の繭のまま
    static readonly Color WaterGlow = new Color(0.8f, 0.93f, 0.9f, 1f);
    bool misty; EntranceMist mist; float mistIn;
    // ルチアの番は、灯を待つ夫も一緒に映す
    public static Vector3 PairShift(EnemyController e)
    {
        if (e == null || e.profile == null || e.profile.entranceAct != BossEntranceActKind.Prayer) return Vector3.zero;
        foreach (EnemyController o in EnemyController.Active) { CodeFigureView v = o != null && o != e ? CodeFigureView.For(o) : null; if (v != null && v.hail) return (o.transform.position - e.transform.position) * 0.5f; }
        return Vector3.zero;
    }
    // カメラの引き・上げ（背が高いので、いつもの寄り方だと頭と弓が切れる）
    public static void Framing(EnemyController e, out float wide, out float lift)
    {
        bool tall = e != null && e.profile != null && e.profile.entranceAct == BossEntranceActKind.ElfSummon && CodeFigureView.WillDraw(e);
        wide = tall ? 1.2f : 1f; lift = tall ? 0.5f : 0f;
        if (e != null && e.profile != null && e.profile.entranceAct == BossEntranceActKind.SpearSpin && CodeFigureView.WillDraw(e)) { wide = 1.38f; lift = 1.62f; }
        if (e != null && e.profile != null && (e.profile.entranceAct == BossEntranceActKind.SwordDraw || e.profile.entranceAct == BossEntranceActKind.Prayer || e.profile.entranceAct == BossEntranceActKind.BeastCall) && CodeFigureView.WillDraw(e)) { wide = 1.15f; lift = 0.7f; if (e.profile.entranceAct != BossEntranceActKind.BeastCall) { bool wife = e.profile.entranceAct == BossEntranceActKind.Prayer; wide = wife ? 1.9f : 1.4f; lift = wife ? 1.45f : 1f; } }   // 門番：背が高いので角の先まで入れる
    }
    void MistEnter(float at)
    {
        CodeFigureView figure = CodeFigureView.For(GetComponent<EnemyController>());
        if (figure == null) return;
        const float Open = (float)HeronFigure.EnterOpen;
        Vector3 feet = figure.transform.position;
        if (mist == null) mist = EntranceMist.Spawn(feet);
        mistIn = Mathf.MoveTowards(mistIn, 1f, Time.unscaledDeltaTime / 0.4f);
        mist.feet = feet;
        mist.open = at >= Open ? at - Open : -1f;
        mist.amount = Ease(mistIn) * (1f - Ease(K(2.3f, length > 1f ? length - 0.05f : 3.3f, at)));
        figure.enterAt = at;
        figure.enterAlpha = Ease(K(0.3f, 1f, mistIn));
        figure.hide = (1f - 0.35f * Ease(K(0.85f, 1.5f, at))) * (1f - Ease(K(Open, Open + 0.1f, at)));
        if (waiting) return;

        if (at < 0.1f && prevT <= 0f) MistRipple(feet, 0.3f, 2.1f, 1.3f, 0.45f);
        if (Cross(0.75f)) { MistRipple(feet, 0.3f, 2.1f, 1.3f, 0.45f); Sound.Play(Sound.EnemyWindup, 0.4f, null, 0.05f); }
        if (Cross(1.62f)) Sound.Play(Sound.MeleeSwing, 0.35f, null, 0.05f);
        if (Cross(Open))   // 外套が開く
        {
            Vector3 mid = feet + Vector3.up * 1.0f;
            for (int i = 0; i < 3; i++) MistRipple(feet, 0.4f, 6f - i * 1.5f, 0.95f, 0.85f, -0.11f * i);
            Burst(mid, SkillFx.Ring, 0.6f, 4.2f, WaterGlow, 0.35f, 0.7f);
            for (int i = 0; i < 12; i++)
            {
                SpriteRenderer f = SkillFx.Make("MistFeather", PixelSpark.Feather(i % 3), mid + new Vector3(Random.Range(-0.5f, 0.5f), Random.Range(0f, 0.7f), 0f), 1f, i % 3 == 0 ? new Color(0.45f, 0.42f, 0.45f, 1f) : new Color(0.95f, 0.88f, 0.78f, 1f), "Effect", 45);
                f.transform.localScale = Vector3.one * 1.4f;
                float a = (i + Random.value * 0.6f) / 12f * Mathf.PI * 2f;
                fx.Add(new Fx { sr = f, leaf = true, spin = Random.Range(-220f, 220f), life = Random.Range(1.1f, 1.5f), from = 1f, to = 1f, a0 = 1f,
                                vel = new Vector3(Mathf.Cos(a) * 3.2f, Mathf.Sin(a) * 1.8f + 1.6f, 0f), fall = 1.5f });
            }
            Sound.PlayFirst(Sound.SkillCast, Sound.EnemySkill, 0.8f, null, 0.05f);
            Sound.Play(Sound.Release, 0.7f, null, 0.05f);
        }
        if (Cross(climax)) { CameraShake.Shake(0.16f, 0.18f); if (!skill) Haptics.Medium(); }
    }
    // 水面の波紋（つぶした輪）
    void MistRipple(Vector3 at, float from, float to, float life, float alpha, float delay = 0f)
    {
        SpriteRenderer ring = SkillFx.Make("MistRipple", SkillFx.Ring, at, from, SkillFx.A(WaterGlow, delay < 0f ? 0f : alpha), "Enemy", -40);
        ring.transform.localScale = new Vector3(ring.transform.localScale.x, ring.transform.localScale.y * 0.36f, 1f);
        fx.Add(new Fx { sr = ring, life = life, from = from, to = to, a0 = alpha, age = delay });
    }

    // ━━━ 浅瀬の弓長：エルフの魔法で現れる（2026-12-15。開発者「魔法陣がかかれて葉っぱが舞う中、少し浮遊した状態で召喚。着地して腕を伸ばすと、武器が同じように召喚される」）━━━
    static readonly Color LeafGlow = new Color(0.62f, 1f, 0.68f, 1f);
    MagicCircleFx summonCircle, handCircle;
    SpriteRenderer pillar;
    bool landed, armed;
    void ElfSummon()
    {
        // ★ 2026-12-15 2 回目：開発者「葉っぱの枚数を増やして、葉っぱが散っていったら弓長がいる」「どんっじゃなくて、ふわっと着地」
        //   葉の繭（渦を巻く葉）の中で姿が現れ、葉が一斉に散ると浮いた弓長がいる → ゆっくり降りて、そっと足が着く
        Bounds b = parts.BodyBounds;
        alphaCtl = true;
        const float Float = 0.38f, Scatter = 1.25f, Land = 2.0f;
        Vector3 feet = new Vector3(transform.position.x, b.min.y + 0.04f, 0f);
        Vector3 mid = new Vector3(transform.position.x, b.center.y, 0f);
        Vector3 cocoon = mid + Vector3.up * Float;
        Vector3 reach = new Vector3(b.center.x + face * (b.extents.x + 0.32f), b.center.y + b.extents.y * 0.15f, 0f);
        Vector3 rest = new Vector3(b.center.x - face * b.extents.x * 0.6f, b.center.y - b.extents.y * 0.1f, 0f);
        float aimAng = startAngle;
        PlayerController pl = PlayerController.Current;
        Vector3 target = pl != null ? pl.transform.position : transform.position + Vector3.right * face * 4f;
        if (weapon != null && parts.DefaultWeaponPose(weapon, weaponData, target, out Vector3 _, out float a0)) aimAng = a0;
        parts.actWeapon = weapon != null;

        // ① 足元に葉の魔法陣が描かれ、光の柱が立つ
        if (summonCircle == null && !landed && t < 0.1f)
        {
            summonCircle = MagicCircleFx.Spawn(feet, 2.3f, SkillFx.A(LeafGlow, 0.9f), MagicCircleTextures.Style.Leaf, 2.6f, null, "Shadow", 3, 0.45f, 0f, 0.55f);
            summonCircle.unscaled = !skill;
            Sound.PlayFirst(Sound.SkillCast, Sound.EnemySkill, 0.6f, null, 0.05f);
        }
        // ② 葉が足元から渦を巻いて昇り、浮いた所で繭になる（たくさん。体が透けて見えないほど）
        if (t >= 0.2f && t < Scatter - 0.05f)
        {
            if (nextGhost < t - 0.05f) nextGhost = t;
            while (nextGhost <= t)
            {
                nextGhost += 0.012f;
                bool rising = t < 0.55f || Random.value < 0.25f;
                SpriteRenderer lf = Leaf(rising ? feet : cocoon);
                fx.Add(new Fx { sr = lf, orbit = true, center = rising ? feet + Vector3.up * Random.Range(0f, 0.15f) : cocoon + Vector3.up * Random.Range(-0.35f, 0.35f),
                                radius = rising ? Random.Range(0.55f, 0.9f) : Random.Range(0.18f, 0.5f), angle = Random.Range(0f, 360f),
                                spin = face * Random.Range(300f, 460f), rise = rising ? Random.Range(1.0f, 1.6f) : Random.Range(-0.15f, 0.15f),
                                squash = rising ? 0.35f : 0.75f, life = 3f, a0 = 1f, vel = new Vector3(rising ? -0.5f : 0f, 0f, 0f) });
            }
        }
        if (t >= 0.25f && pillar == null && t < 1.2f)
            pillar = SkillFx.Make("SummonPillar", SkillFx.Glow, feet + Vector3.up * 0.7f, 1f, SkillFx.A(LeafGlow, 0f), "Effect", 2);
        if (pillar != null)   // 光の柱：伸びて → 葉が散ると消える
        {
            float grow = Ease(K(0.25f, 0.65f, t)), fade = 1f - Ease(K(1.1f, 1.5f, t));
            float native = pillar.sprite != null ? pillar.sprite.bounds.size.x : 1f;
            float h = 1.9f * grow, w = Mathf.Lerp(0.9f, 0.45f, K(0.65f, 1.25f, t));
            pillar.transform.position = feet + Vector3.up * h * 0.45f;
            pillar.transform.localScale = new Vector3(w / native, Mathf.Max(0.01f, h) / native, 1f);
            pillar.color = SkillFx.A(LeafGlow, 0.55f * grow * fade);
            if (t >= 1.5f) { Destroy(pillar.gameObject); pillar = null; }
        }
        // 繭の中で姿が現れる（葉に隠れて見えない間に）
        bodyAlpha = Ease(K(0.75f, 1.2f, t));
        // ③ 葉が一斉に散る → 浮いた弓長がいる
        if (Cross(Scatter))
        {
            foreach (Fx f in fx)
            {
                if (!f.orbit || f.sr == null) continue;
                Vector3 from = f.sr.transform.position - cocoon;
                Vector3 dir = from.sqrMagnitude > 0.0001f ? from.normalized : Random.insideUnitCircle.normalized;
                f.orbit = false; f.leaf = true; f.spin = Random.Range(-600f, 600f);
                f.vel = dir * Random.Range(2.2f, 3.6f) + Vector3.up * 0.6f; f.fall = Random.Range(1.2f, 2f);
                f.age = 0f; f.life = Random.Range(0.7f, 1.1f); f.from = f.to = 1f; f.a0 = 1f;
            }
            for (int i = 0; i < 24; i++)
            {
                SpriteRenderer lf = Leaf(cocoon);
                float ang = i / 24f * Mathf.PI * 2f;
                fx.Add(new Fx { sr = lf, leaf = true, spin = Random.Range(-600f, 600f), life = Random.Range(0.7f, 1.1f), from = 1f, to = 1f, a0 = 1f,
                                vel = new Vector3(Mathf.Cos(ang), Mathf.Sin(ang) * 0.8f, 0f) * Random.Range(2.4f, 3.8f) + Vector3.up * 0.5f, fall = Random.Range(1.2f, 2f) });
            }
            Burst(cocoon, SkillFx.Glow, 1.4f, 0.4f, LeafGlow, 0.3f, 0.6f);
            Burst(cocoon, SkillFx.Ring, 0.4f, 2.2f, LeafGlow, 0.45f, 0.6f);
            Sound.Play(Sound.MeleeSwing, 0.45f);
        }
        // ④ 浮いたまま少し漂い、ゆっくり降りる（ふわっと）。足が着く時は小さな光の輪だけ
        float y = t < Scatter ? Float : Float * (1f - Ease(K(Scatter + 0.15f, Land, t)));
        y += Mathf.Sin(t * 4f) * 0.025f * (1f - K(Land - 0.3f, Land, t));
        parts.actRootOffset = new Vector3(0f, y, 0f);
        parts.actRootScale = Vector3.one;
        parts.actHeadAngle = 0f;
        if (!landed && t >= Land)
        {
            landed = true;
            SpriteRenderer ring = SkillFx.Make("SummonRipple", SkillFx.Ring, feet, 0.3f, SkillFx.A(LeafGlow, 0.55f), "Effect", 5);
            ring.transform.localScale = new Vector3(ring.transform.localScale.x, ring.transform.localScale.y * 0.45f, 1f);
            fx.Add(new Fx { sr = ring, life = 0.7f, from = 0.3f, to = 1.4f, a0 = 0.55f });
            for (int i = 0; i < 5; i++)   // 足元に葉が数枚、そっと舞う
            {
                SpriteRenderer lf = Leaf(feet + new Vector3(Random.Range(-0.3f, 0.3f), 0.05f, 0f));
                fx.Add(new Fx { sr = lf, leaf = true, spin = Random.Range(-200f, 200f), life = 0.8f, from = 1f, to = 1f, a0 = 0.9f,
                                vel = new Vector3(Random.Range(-0.6f, 0.6f), Random.Range(0.3f, 0.6f), 0f), fall = 0.6f });
            }
            if (summonCircle != null) { summonCircle.Close(); summonCircle = null; }
        }

        // ⑤ 腕を伸ばす → 手元に小さな魔法陣 → 葉が集まって、弓が現れる（決め）
        float ext = Ease(K(Land + 0.05f, Land + 0.3f, t)) * (1f - Ease(K(climax + 0.4f, climax + 0.75f, t)));
        parts.actHands = t >= Land && t < climax + 0.75f;
        if (parts.actHands)
        {
            Vector3 hand = Vector3.Lerp(rest + Vector3.right * face * 0.15f, reach, ext);
            if (face > 0f) { parts.actRightHand = hand; parts.actLeftHand = rest; }
            else { parts.actLeftHand = hand; parts.actRightHand = rest; }
        }
        Vector3 bowAt = reach + Vector3.right * face * 0.05f;
        if (t >= Land + 0.12f && handCircle == null && !armed)
        {
            handCircle = MagicCircleFx.Spawn(bowAt, 0.75f, SkillFx.A(LeafGlow, 0.95f), MagicCircleTextures.Style.Leaf, 0.75f, null, "Effect", 8, 0.2f, 0f, 0.2f);
            handCircle.unscaled = !skill;
        }
        if (t >= Land + 0.12f && t < climax && t >= nextGhost)   // 葉が手元へ吸い込まれる
        {
            nextGhost = t + 0.035f;
            float ang = Random.Range(0f, Mathf.PI * 2f);
            Vector3 from = bowAt + new Vector3(Mathf.Cos(ang), Mathf.Sin(ang), 0f) * 0.7f;
            SpriteRenderer lf = Leaf(from);
            fx.Add(new Fx { sr = lf, leaf = true, spin = 600f, life = 0.22f, from = 1f, to = 1f, a0 = 1f, vel = (bowAt - from) / 0.2f, keepVel = true });
        }
        weaponAlpha = Ease(K(climax - 0.18f, climax, t));
        if (!armed && t >= climax)
        {
            armed = true;
            Burst(bowAt, SkillFx.Glow, 1.1f, 0.2f, Color.white, 0.22f, 0.9f);
            Burst(bowAt, SkillFx.Ring, 0.2f, 1.3f, LeafGlow, 0.35f, 0.85f);
            Rays(bowAt, 6, 0.15f, 0.7f, LeafGlow, 0.25f);
            StarGlint.Spawn(bowAt, 0.8f, Star, 0.35f, !skill);
            for (int i = 0; i < 10; i++)
            {
                SpriteRenderer lf = Leaf(bowAt);
                float ang = i / 10f * Mathf.PI * 2f;
                fx.Add(new Fx { sr = lf, leaf = true, spin = Random.Range(-540f, 540f), life = 0.6f, from = 1f, to = 1f, a0 = 1f, vel = new Vector3(Mathf.Cos(ang), Mathf.Sin(ang), 0f) * 1.6f, fall = 2f });
            }
            if (handCircle != null) { handCircle.Close(); handCircle = null; }
            if (!skill) Haptics.Medium();
            Sound.PlayFirst(Sound.SkillCast, Sound.EnemySkill, 0.9f, null, 0.05f);
        }
        // 弓：手元で現れる（狙いの向き・少し大きく現れて縮む）→ いつもの構えへ
        if (weapon != null)
        {
            Vector3 dp = bowAt; float da = aimAng;
            if (parts.DefaultWeaponPose(weapon, weaponData, target, out Vector3 p2, out float a2)) { dp = p2; da = a2; }
            float back = Ease(K(climax + 0.25f, length, t));
            SetWeapon(Vector3.Lerp(bowAt, dp, back), Mathf.LerpAngle(aimAng, da, back));
            weaponPop = t < climax ? 1.25f - 0.25f * Ease(K(climax - 0.18f, climax, t)) : 1f + 0.12f * Mathf.Exp(-(t - climax) * 12f);
        }
    }
    static SpriteRenderer Leaf(Vector3 at)
    {
        SpriteRenderer lf = SkillFx.Make("SummonLeaf", HareDodgeSkill.LeafSprite, at, 1f, Color.white, "Effect", 45);
        lf.transform.localScale = Vector3.one;   // 葉はドットのままの大きさ
        lf.transform.rotation = Quaternion.Euler(0f, 0f, Random.Range(0f, 360f));
        return lf;
    }
    float weaponPop = 1f; Vector3 weaponBaseScale; bool weaponScaled;

    // 体・武器の透け具合（芝居が決める時だけ）。目の色などを決めた後に上書きする
    // ★ 2026-12-15 体が透けている間は、光る目も消す（現れる前に目だけ浮いていた）
    readonly List<SpriteRenderer> hiddenEyes = new List<SpriteRenderer>();
    void LateUpdate()
    {
        if (!alphaCtl) return;
        if (bodyAlpha < 0.6f)
        {
            foreach (SpriteRenderer e in GetComponentsInChildren<SpriteRenderer>())
                if (e != null && e.enabled && e.name.StartsWith("EnemyEye")) { e.enabled = false; hiddenEyes.Add(e); }
        }
        else if (hiddenEyes.Count > 0)
        {
            foreach (SpriteRenderer e in hiddenEyes) if (e != null) e.enabled = true;
            hiddenEyes.Clear();
        }
        foreach (SpriteRenderer sr in GetComponentsInChildren<SpriteRenderer>(true))
        {
            if (sr == null) continue;
            if (!baseAlpha.TryGetValue(sr, out float ba)) { ba = sr.color.a; baseAlpha[sr] = ba; }
            Color c = sr.color; c.a = ba * (sr == weapon ? weaponAlpha : bodyAlpha); sr.color = c;
        }
        if (weapon != null && !weapon.transform.IsChildOf(transform))
        {
            if (!baseAlpha.TryGetValue(weapon, out float ba)) { ba = weapon.color.a; baseAlpha[weapon] = ba; }
            Color c = weapon.color; c.a = ba * weaponAlpha; weapon.color = c;
        }
        if (weapon != null)
        {
            if (!weaponScaled) { weaponScaled = true; weaponBaseScale = weapon.transform.localScale; }
            weapon.transform.localScale = weaponBaseScale * weaponPop;
        }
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
    void Burst(Vector3 at, Sprite sprite, float from, float to, Color c, float life, float alpha, float delay = 0f, string layer = "Effect")
    {
        SpriteRenderer sr = SkillFx.Make("ActBurst", sprite, at, from, SkillFx.A(c, delay < 0f ? 0f : alpha), layer, layer == "Effect" ? 9 : 4);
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
    class Fx { public SpriteRenderer sr; public float life, age, from, to, a0; public Vector3 vel; public float fall; public bool keepVel;
               public bool path; public Vector3 p0, p1, p2;   // ★ 2026-12-15 弧を描いて飛ぶ光の粒
               public bool orbit; public Vector3 center; public float radius, angle, spin, rise, squash; public bool leaf; }   // ★ 2026-12-15 渦を巻いて舞う葉
    readonly List<Fx> fx = new List<Fx>();

    // 武器の残像（まわしている間）
    void Ghost()
    {
        if (gate != null || weapon == null || weapon.sprite == null) return;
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
            if (f.path)   // 弧を描いて飛ぶ（2 次ベジエ）
            {
                float u = 1f - (1f - k) * (1f - k);
                f.sr.transform.position = (1f - u) * (1f - u) * f.p0 + 2f * (1f - u) * u * f.p1 + u * u * f.p2;
                SkillFx.SetDiameter(f.sr, Mathf.Lerp(f.from, f.to, k));
                Color pc = f.sr.color; pc.a = f.a0 * (k < 0.85f ? 1f : (1f - k) / 0.15f); f.sr.color = pc;
                if (k >= 1f) { Destroy(f.sr.gameObject); fx.RemoveAt(i); }
                continue;
            }
            if (f.orbit)   // 中心のまわりを回りながら昇る（奥行きは縦につぶした円）
            {
                f.angle += f.spin * dt; f.center.y += f.rise * dt; f.radius += f.vel.x * dt;
                float rad = f.angle * Mathf.Deg2Rad;
                f.sr.transform.position = f.center + new Vector3(Mathf.Cos(rad) * f.radius, Mathf.Sin(rad) * f.radius * f.squash, 0f);
                f.sr.sortingOrder = Mathf.Sin(rad) > 0f ? 3 : 45;   // 奥は体の後ろ、手前は体の前
                f.sr.transform.Rotate(0f, 0f, f.spin * 1.5f * dt);
                Color oc = f.sr.color; oc.a = f.a0 * Mathf.Clamp01(f.age / 0.15f) * Mathf.Clamp01((f.life - f.age) / 0.3f); f.sr.color = oc;
                if (k >= 1f) { Destroy(f.sr.gameObject); fx.RemoveAt(i); }
                continue;
            }
            if (f.leaf) f.sr.transform.Rotate(0f, 0f, f.spin * dt);
            f.sr.transform.position += f.vel * dt;
            if (f.fall > 0f) { f.vel.x *= Mathf.Exp(-3f * dt); f.vel.y -= f.fall * dt; }   // 星屑：ふわっと散って、ゆっくり落ちる
            else if (!f.keepVel) f.vel *= Mathf.Exp(-4f * dt);
            Color c = f.sr.color; c.a = f.a0 * (1f - k); f.sr.color = c;
            if (k >= 1f) { Destroy(f.sr.gameObject); fx.RemoveAt(i); }
        }
    }

    void OnDestroy()
    {
        if (!skill && !waiting) { SlowMotion.Release(freeze); CameraLift = 0f; CameraWide = 1f; }
        if (mist != null) Destroy(mist.gameObject);
        CodeFigureView mistFigure = misty ? CodeFigureView.For(GetComponent<EnemyController>()) : null;
        DropFlames(); if (kind == BossEntranceActKind.Prayer && chief != null && CodeFigureView.For(chief) is CodeFigureView waitingKin) waitingKin.Hail(false);
        if (gate != null) gate.enterAt = -1f;
        if (mistFigure != null) { mistFigure.enterAt = -1f; mistFigure.hide = 0f; mistFigure.enterAlpha = 1f; }
        if (summonCircle != null) summonCircle.Close();
        if (handCircle != null) handCircle.Close();
        foreach (var kv in baseAlpha) if (kv.Key != null) { Color c = kv.Key.color; c.a = kv.Value; kv.Key.color = c; }
        if (arrow != null) Destroy(arrow.gameObject);
        if (heatGlow != null) Destroy(heatGlow.gameObject);
        if (puddle != null) Destroy(puddle.gameObject);
        if (windKey != null) Destroy(windKey.gameObject);
        foreach (SpriteRenderer sr in new[] { throneBack, throneSeat, throneArmL, throneArmR, throneTrim, throneTop, throneCrest, throneSeam1, throneSeam2, throneSeatEdge }) if (sr != null) Destroy(sr.gameObject);
        if (windKey2 != null) Destroy(windKey2.gameObject);
        if (furnaceGlow != null) Destroy(furnaceGlow.gameObject);
        if (eyeGlow != null) Destroy(eyeGlow.gameObject);
        if (arrowTip != null) Destroy(arrowTip.gameObject);
        if (parts != null)
        {
            parts.actActive = false; parts.actScaled = false; parts.actBowPull = -1f; parts.actWeapon = false; parts.actHands = false;
            parts.actRootOffset = Vector3.zero; parts.actRootScale = Vector3.one; parts.actHeadAngle = 0f;
        }
        foreach (Fx f in fx) if (f.sr != null) Destroy(f.sr.gameObject);
        if (wind != null) Destroy(wind.gameObject);
        if (waiting) return;
        if (weapon != null) weapon.sortingOrder = weaponOrder;
        if (weapon != null && weaponScaled) weapon.transform.localScale = weaponBaseScale;
        if (pillar != null) Destroy(pillar.gameObject);
        if (vowCircle != null) vowCircle.Close();
        if (vowWaiting == this) vowWaiting = null;
        DestroyHalo();
        if (descendBeam != null) Destroy(descendBeam.gameObject);
        if (descendCore != null) Destroy(descendCore.gameObject);
        foreach (SpriteRenderer e in hiddenEyes) if (e != null) e.enabled = true;
        if (wp != null)
        {
            wp.actActive = false; wp.actScaled = false; wp.actWeapon = false; wp.actHands = false;
            wp.actRootOffset = Vector3.zero; wp.actRootScale = Vector3.one; wp.actHeadAngle = 0f;
        }
        if (wSword != null) wSword.sortingOrder = wSwordOrder;
        if (lamp != null) Destroy(lamp.gameObject);
        foreach (Beast x in beasts)
            if (x.p != null) { x.p.actActive = false; x.p.actRootOffset = Vector3.zero; x.p.actRootScale = Vector3.one; x.p.actHeadAngle = 0f; }
        beasts.Clear();
        fx.Clear();
    }
}
