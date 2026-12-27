using UnityEngine;

// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
// ★ 2026-12-16 敵の動きの個性（docs/WEAPON_ENEMY_TYPES_PLAN.md §9）。動きは「どの武器で答えるか」の問い。
//   タイプごとに 1 つ。雑魚なので、どれも短く・一目で分かる動きにする。EnemyTuning が名前で決める（Prefab は触らない）
//   movementType（直進・距離を取る・揺れる・突進）の上に重ねる
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
public enum EnemyMoveStyle
{
    None,
    March,      // 行進：遠いうちは真下へまっすぐ下りる（横の位置を保つ）→ 貫通
    Encircle,   // 回り込み：遠くで横・斜め後ろへ回ってから寄る → 広い薙ぎ
    Pack,       // 塊で動く：同じ種類どうしくっついて動く → 範囲・爆発
    Leap,       // 飛び込み：間合いの少し外で止まり、ためてから一気に跳ぶ。ため中に近接で叩くと止まる → 長い突き
    Strafe,     // 横歩き撃ち：止まって撃つ間、横へ歩いて狙いをずらす → 速い弾・曲射
    HitAndRun,  // 撃っては下がる：寄って撃ち、下がる → 近くの弾消し・守り
    Skitter,    // ★ 2026-12-26 駆けては止まる（狐。EnemyAnimalMoves.cs）→ 止まった所を狙う
    Prowl,      // ★ 2026-12-26 かんでは離れる（狼。EnemyAnimalMoves.cs）→ 跳び込んできた所を叩く・遠くへ届く武器
    Burrow,     // ★ 2026-12-21 潜って現れる（3 章 土竜。EnemyHardTypes.cs）：潜って寄り、予告の後に近くで飛び出す → 近接・守り
    // ★ 2026-12-26 1 章の近づいて斬る村人（EnemyFolkMoves.cs）。ここより下は IsFolk
    File,       // 足並みをそろえて縦一列・突くのは先頭だけ（見回り兵の槍）→ 貫通
    Row,        // 横一列で重く迫る・鍬が刺さる（農民）→ 広い薙ぎ
    Stalk,      // 沈んで止まる → 低く横へ回り込む（草刈りの娘）→ 周りを回る近接
    Huddle,     // 固まって来て、1 人が踏み出すと続く（名もなき民）→ 範囲・爆発
    Guard,      // 撃つ仲間・治す仲間の前に立つ動く壁（盾持ち）→ 手数・曲射
    Tend,       // 傷ついた仲間の後ろへ寄って祈る（聖職者）→ 先に倒す
    // 離れて撃つ村人。ここより下は IsFolkGunner
    Sentry,     // 2 本撃つごとに横へ移る（見回り兵の弓）
    Hewer,      // 投げるたびに近づき、3 本で抜き直す（木こり）
    Whirler,    // いちばん後ろで回す。当てると石が軽くなる（羊飼い）
    Lookout,    // 仲間へ来る弾を石で落とす。石は 2 個（見張り番）→ 続けて撃つ
    Snipe,      // ★ 2026-12-27 いちばん遠くで伏せ、長く引いて 1 本だけ撃つ（狩人）→ 引いている間に倒す・遠くへ届く武器
    Harpoon,    // ★ 2026-12-27 銛を投げ、綱でたぐり戻すまで投げられない（漁師）→ たぐっている間に叩く
}

public partial class EnemyController
{
    [System.NonSerialized] public EnemyMoveStyle moveStyle;

    // ── 行進 ──
    const float MarchUntil = 3.2f;   // 相手との縦の差がこれより小さくなったら、普通に寄る
    // 遠いうちは真下へ（向かう所を自分の真下にする）。画面の横からはみ出ない。true なら行進中
    bool ApplyMarch()
    {
        if (moveStyle != EnemyMoveStyle.March) return false;
        float dy = transform.position.y - MoveTargetPos.y;
        if (dy < MarchUntil) return false;
        float x = transform.position.x;
        Camera cam = Camera.main;
        if (cam != null && cam.orthographic)
        {
            float half = cam.orthographicSize * cam.aspect - 0.5f;
            x = Mathf.Clamp(x, cam.transform.position.x - half, cam.transform.position.x + half);
        }
        MoveTargetPos = new Vector3(x, MoveTargetPos.y, 0f);
        return true;
    }

    // ── 回り込み ──
    float encircleAngle;      // 相手から見た角度（真上が 0。+ で左、- で右）
    bool encircleDone;
    static int encircleSide;
    float encircleTime;
    // 回り込んでいる間は true（ふつうの動きはしない）
    bool UpdateEncircle()
    {
        if (moveStyle != EnemyMoveStyle.Encircle || encircleDone) return false;
        if (encircleTime == 0f) encircleAngle = ((encircleSide++ & 1) == 0 ? 1f : -1f) * Random.Range(70f, 135f);   // 左右へ代わる代わる回る
        encircleTime += Time.deltaTime;
        Vector2 p = MoveTargetPos;
        Vector2 v = (Vector2)transform.position - p;
        float r = v.magnitude;
        float cur = Vector2.SignedAngle(Vector2.up, v);
        if (Mathf.Abs(Mathf.DeltaAngle(cur, encircleAngle)) < 12f || encircleTime > 6f || r < 1.4f)
        {
            encircleDone = true;
            return false;
        }
        // 少し先の角度・少し内側を目がけて進むと、弧を描いて回り込む
        float next = Mathf.MoveTowardsAngle(cur, encircleAngle, 40f);
        float wantR = Mathf.Max(2.3f, r - 1f);
        Vector2 goal = p + (Vector2)(Quaternion.Euler(0f, 0f, next) * Vector2.up) * wantR;
        Vector2 dir = (goal - (Vector2)transform.position).normalized;
        transform.position += (Vector3)(dir * CurrentSpeed * 1.2f * Time.deltaTime);
        return true;
    }

    // ── 塊で動く ──
    const float PackRadius = 2.4f;
    // 近くの同じ種類の真ん中へ少し寄る（押し合いは同じ種類どうしだけ弱い）
    void Cohere()
    {
        if (moveStyle != EnemyMoveStyle.Pack && moveStyle != EnemyMoveStyle.Huddle) return;
        Vector2 me = transform.position;
        Vector2 sum = Vector2.zero;
        int n = 0;
        for (int i = 0; i < Active.Count; i++)
        {
            EnemyController o = Active[i];
            if (o == this || o == null || o.isDead || o.moveStyle != moveStyle || o.name != name) continue;
            Vector2 d = (Vector2)o.transform.position - me;
            if (d.sqrMagnitude > PackRadius * PackRadius) continue;
            sum += (Vector2)o.transform.position;
            n++;
        }
        if (n == 0) return;
        Vector2 c = sum / n;
        Vector2 to = c - me;
        if (to.magnitude < 0.45f) return;
        transform.position += (Vector3)(to.normalized * CurrentSpeed * 0.45f * Time.deltaTime);
    }
    bool? bearCache; bool IsBear => bearCache ??= name.StartsWith("熊");   // 体が大きいので、ほかの敵は少し離れて立つ
    float SeparateRadiusWith(EnemyController o) =>
        (moveStyle == EnemyMoveStyle.Pack || moveStyle == EnemyMoveStyle.Huddle) && o.moveStyle == moveStyle && o.name == name ? 0.38f : IsFolk && KeepsFar && o.IsFolk && o.KeepsFar ? 1.2f : IsBear || o.IsBear ? 0.95f : SeparateRadius;   // 離れて戦う村人どうしは横へ広がる

    // ── 飛び込み ──
    enum LeapState { Approach, Windup, Dash, Recover }
    LeapState leapState;
    float leapTimer, leapCooldown;
    Vector2 leapDir;
    const float LeapWindup = 0.5f, LeapDash = 0.32f, LeapRecover = 0.45f, LeapCooldownTime = 2.2f;
    float LeapRange => chargeTriggerRange > 3.5f ? 3.0f : 2.4f;   // 槍衛士（突進を始める距離が長い）は遠くから
    // 飛び込みの動きをしている間は true
    bool UpdateLeap()
    {
        if (moveStyle != EnemyMoveStyle.Leap) return false;
        float dist = Vector2.Distance(transform.position, MoveTargetPos);
        switch (leapState)
        {
            case LeapState.Approach:
                if (leapCooldown > 0f) leapCooldown -= Time.deltaTime;
                if (leapCooldown <= 0f && dist <= LeapRange && dist > StopDistance + 0.4f)
                {
                    leapState = LeapState.Windup;
                    leapTimer = LeapWindup;
                    leapDir = ((Vector2)MoveTargetPos - (Vector2)transform.position).normalized;
                    EnemyVisualController vc = GetComponent<EnemyVisualController>();
                    if (vc != null) vc.SetSkillOutline(new Color(1f, 0.85f, 0.35f, 1f), LeapWindup);
                    return true;
                }
                // 突進の敵（鹿・槍衛士）は、飛び込みの代わりに突進はしない。ふつうに歩いて寄る
                if (movementType == EnemyMovementType.Charge) { MoveStraight(); return true; }
                return false;
            case LeapState.Windup:
                // 身を沈めるように少し下がる（何か来ると分かるように）
                leapTimer -= Time.deltaTime;
                transform.position -= (Vector3)(leapDir * 0.5f * Time.deltaTime);
                if (leapTimer <= 0f)
                {
                    leapState = LeapState.Dash;
                    leapTimer = LeapDash;
                    leapDir = ((Vector2)MoveTargetPos - (Vector2)transform.position).normalized;
                }
                return true;
            case LeapState.Dash:
                leapTimer -= Time.deltaTime;
                transform.position += (Vector3)(leapDir * Mathf.Max(5f, CurrentSpeed * 7.5f) * Time.deltaTime);
                if (leapTimer <= 0f || dist <= StopDistance) { leapState = LeapState.Recover; leapTimer = LeapRecover; }
                return true;
            default:   // Recover：跳んだ後は少し止まる（ここが叩きどころ）
                leapTimer -= Time.deltaTime;
                if (leapTimer <= 0f) { leapState = LeapState.Approach; leapCooldown = LeapCooldownTime; }
                return true;
        }
    }
    // ためている間に近接で叩かれたら、跳ばずに止まる
    void LeapInterrupted()
    {
        if (moveStyle != EnemyMoveStyle.Leap || leapState != LeapState.Windup) return;
        leapState = LeapState.Recover;
        leapTimer = 0.7f;
        EnemyVisualController vc = GetComponent<EnemyVisualController>();
        if (vc != null) vc.SetSkillOutline(null, 0f);
    }

    // ── 横歩き撃ち ──
    float strafeTimer, strafeSign = 1f;
    void Strafe(Vector2 toTarget)
    {
        strafeTimer -= Time.deltaTime;
        if (strafeTimer <= 0f) { strafeTimer = Random.Range(1.2f, 2.2f); strafeSign = Random.value < 0.5f ? 1f : -1f; }
        Vector2 side = new Vector2(-toTarget.y, toTarget.x) * strafeSign;
        Vector3 next = transform.position + (Vector3)(side * CurrentSpeed * 0.7f * Time.deltaTime);
        Camera cam = Camera.main;
        if (cam != null && cam.orthographic)
        {
            float half = cam.orthographicSize * cam.aspect - 0.6f;
            float cx = cam.transform.position.x;
            if (next.x < cx - half || next.x > cx + half) { strafeSign = -strafeSign; return; }   // 端まで来たら向きを変える
        }
        transform.position = next;
    }

    // ── 撃っては下がる ──
    bool hitRunNear;          // true：寄る番、false：下がる番
    float hitRunTimer;
    // 距離を取る敵の止まる距離を、寄る番・下がる番で変える
    float HitAndRunStop(float keep, float dist)
    {
        float near = Mathf.Max(1.8f, keep * 0.5f);
        hitRunTimer -= Time.deltaTime;
        if (hitRunNear)
        {
            if (dist <= near + 0.15f && hitRunTimer > 1.4f) hitRunTimer = 1.4f;   // 着いたら 1.4 秒撃って下がる
            if (hitRunTimer <= 0f) { hitRunNear = false; hitRunTimer = 2.2f; }
            return near;
        }
        if (hitRunTimer <= 0f) { hitRunNear = true; hitRunTimer = 6f; }
        return keep;
    }
}
