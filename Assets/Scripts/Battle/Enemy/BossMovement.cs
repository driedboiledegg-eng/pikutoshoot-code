using UnityEngine;
using System.Collections;

// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
// ★ ボス固有の動き（2026-11-09）
//   今までのボスは「固くて攻撃の強い雑魚」と同じ動き（直進・一定距離で止まる）だった。
//   このスクリプトが付いている敵は、EnemyController の movementType の代わりにこちらが動かす（Tick が true を返している間）。
//   Prefab に付けなくても、BossMoves（敵の名前 → 型と値）が出現時に付ける。Prefab に付けてあれば Inspector の値をそのまま使う。
//
//   GateGuard（村の門番）：
//     ・槍の間合い（holdRange）を保ち、横に歩いて狙いを外す（周回する武器に当たりにくい）
//     ・lungeInterval ごとに「踏み込み」：赤く光ってため → 一気に近づいて槍で突く（BasePower × lungeDamageRate）→ 元の間合いまで下がる
//     ・HP が phase2Hp を切ると、踏み込みの間隔が短く・横歩きが速く・槍を投げる間隔も短くなる
//   画面の外へは出ない（カメラの範囲の内側で止まる）。
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
public class BossMovement : MonoBehaviour
{
    public enum Pattern { GateGuard }

    [Tooltip("動きの型")]
    public Pattern pattern = Pattern.GateGuard;

    [Header("=== 間合い ===")]
    [Tooltip("ここで止まって撃つ（中心どうしの距離）")]
    public float holdRange = 4.2f;
    [Tooltip("この幅の中なら近づきも離れもしない")]
    public float holdSlack = 0.6f;
    [Tooltip("横歩きの速さ（moveSpeed に対する倍率。0 で横に歩かない）")]
    public float strafeSpeed = 0.9f;
    [Tooltip("横歩きの向きを変える間隔（秒。最小〜最大）")]
    public Vector2 strafeFlip = new Vector2(1.8f, 3.2f);

    [Header("=== 踏み込み ===")]
    [Tooltip("踏み込みの間隔（秒）。0 以下で踏み込まない")]
    public float lungeInterval = 7f;
    [Tooltip("ため（赤く光る予兆）の長さ（秒）")]
    public float lungeWindup = 0.55f;
    [Tooltip("近づく速さ（moveSpeed に対する倍率）")]
    public float lungeSpeedMul = 3.2f;
    [Tooltip("近づくのにかける最長の時間（秒。届かなければ空振り）")]
    public float lungeMaxSeconds = 1.3f;
    [Tooltip("この距離まで来たら突く")]
    public float lungeReach = 1.35f;
    [Tooltip("突きのダメージ（BasePower に対する倍率）")]
    public float lungeDamageRate = 1.6f;
    [Tooltip("下がる速さ（moveSpeed に対する倍率）")]
    public float retreatSpeedMul = 1.9f;

    [Header("=== HP が減ってから ===")]
    [Tooltip("この HP 割合を切ると構えを変える（0 で変えない）")]
    public float phase2Hp = 0.5f;
    [Tooltip("踏み込みの間隔の倍率")]
    public float phase2IntervalRate = 0.65f;
    [Tooltip("遠距離の武器を撃つ間隔の倍率")]
    public float phase2FireRate = 0.7f;
    [Tooltip("横歩きの速さの倍率")]
    public float phase2StrafeRate = 1.4f;
    [Tooltip("構えを変えた時に出す言葉（空なら出さない）")]
    public string phase2Text = "門番が構えを変えた";

    enum State { Hold, Lunge, Retreat }

    EnemyController enemy;
    EnemyVisualController visual;
    EnemyWeapon[] weapons;
    State state = State.Hold;
    float lungeTimer;
    float strafeDir = 1f;
    float strafeTimer;
    bool phase2;
    bool busy;          // コルーチン（踏み込み）が動かしている間

    void Awake()
    {
        enemy = GetComponent<EnemyController>();
    }

    void Start()
    {
        visual = GetComponent<EnemyVisualController>();
        weapons = GetComponentsInChildren<EnemyWeapon>();
        lungeTimer = lungeInterval * 0.6f;   // 出てきてすぐには踏み込まない
        strafeDir = Random.value < 0.5f ? -1f : 1f;
        strafeTimer = Random.Range(strafeFlip.x, strafeFlip.y);
    }

    // EnemyController.Update から毎フレーム呼ばれる。true を返すと EnemyController は自分では動かない
    public bool Tick(Vector3 target)
    {
        if (enemy == null || enemy.IsDeadNow) return false;
        if (!phase2 && phase2Hp > 0f && enemy.HPRatio <= phase2Hp) EnterPhase2();
        if (busy) return true;

        float dt = Time.deltaTime;
        Vector3 pos = transform.position;
        Vector3 to = target - pos; to.z = 0f;
        float dist = to.magnitude;
        Vector3 dir = dist > 0.001f ? to / dist : Vector3.up;
        float speed = enemy.MoveSpeedNow;

        switch (state)
        {
            case State.Hold:
                if (lungeInterval > 0f)
                {
                    lungeTimer -= dt;
                    if (lungeTimer <= 0f && dist <= holdRange + 2.5f) { StartCoroutine(Lunge()); return true; }
                }
                if (dist > holdRange + holdSlack) pos += dir * speed * dt;
                else if (dist < holdRange - holdSlack) pos -= dir * speed * 0.8f * dt;
                if (strafeSpeed > 0f)
                {
                    strafeTimer -= dt;
                    if (strafeTimer <= 0f) { strafeDir = -strafeDir; strafeTimer = Random.Range(strafeFlip.x, strafeFlip.y); }
                    Vector3 side = new Vector3(-dir.y, dir.x, 0f) * strafeDir;
                    pos += side * speed * strafeSpeed * (phase2 ? phase2StrafeRate : 1f) * dt;
                }
                Vector3 clamped = ClampToView(pos);
                if ((clamped - pos).sqrMagnitude > 0.0001f) { strafeDir = -strafeDir; strafeTimer = Random.Range(strafeFlip.x, strafeFlip.y); }   // 端に着いたら向きを変える
                transform.position = clamped;
                return true;

            case State.Retreat:
                if (dist >= holdRange + holdSlack * 0.5f) { state = State.Hold; return true; }
                Vector3 next = ClampToView(pos - dir * speed * retreatSpeedMul * dt);
                if ((next - pos).sqrMagnitude < 0.000001f) { state = State.Hold; return true; }   // 画面の端で下がれない
                transform.position = next;
                return true;
        }
        return true;
    }

    IEnumerator Lunge()
    {
        busy = true;
        state = State.Lunge;

        // 予兆：赤く光ってためる（何をしてくるか分かるように）
        Sound.Play(Sound.EnemyWindup, 0.7f, null, 0.1f);
        SkillFx.Burst(transform.position + Vector3.up * 0.3f, 1.1f, 0.5f, new Color(1f, 0.3f, 0.2f, 0.55f), lungeWindup, SkillFx.Glow);
        if (visual != null) visual.Flash(lungeWindup * 0.5f);
        float t = 0f;
        while (t < lungeWindup)
        {
            if (Dead) { busy = false; yield break; }
            t += Time.deltaTime;
            yield return null;
        }

        // 近づく：相手（分身・呼び出した動物がいればそちら）を追いかけて、届く所まで速く寄る
        Transform standIn = EnemyTargets.For(transform.position, null);
        Transform victim = standIn != null ? standIn : PlayerTransform;
        t = 0f;
        float dist = float.MaxValue;
        while (t < lungeMaxSeconds && victim != null)
        {
            if (Dead) { busy = false; yield break; }
            if (enemy.Status != null && enemy.Status.Stunned) { yield return null; continue; }
            Vector3 to = victim.position - transform.position; to.z = 0f;
            dist = to.magnitude;
            if (dist <= lungeReach) break;
            transform.position += to.normalized * enemy.MoveSpeedNow * lungeSpeedMul * Time.deltaTime;
            t += Time.deltaTime;
            yield return null;
        }

        // 突く：届いていればダメージ
        if (victim != null && !Dead)
        {
            Vector3 to = victim.position - transform.position; to.z = 0f;
            dist = to.magnitude;
            Vector3 hitPos = Vector3.Lerp(transform.position, victim.position, 0.6f);
            MeleeImpactEffect.PlaySlash(hitPos + Vector3.up * 0.1f, to, WeaponElement.Physical, false);
            bool inReach = dist <= lungeReach + 0.4f;
            if (inReach && EnemyTargets.Alive(victim))
            {
                float damage = enemy.BasePower * lungeDamageRate;
                if (standIn != null) EnemyTargets.HitStandIn(victim, damage);
                else if (!SkillStatus.PlayerHidden)
                {
                    PlayerController pc = victim.GetComponent<PlayerController>();
                    if (pc != null) pc.TakeDamage(damage);
                }
            }
        }
        yield return new WaitForSeconds(0.25f);

        lungeTimer = lungeInterval * (phase2 ? phase2IntervalRate : 1f);
        state = State.Retreat;
        busy = false;
    }

    void EnterPhase2()
    {
        phase2 = true;
        if (weapons != null)
            foreach (EnemyWeapon w in weapons)
                if (w != null) w.cooldownScale = phase2FireRate;
        if (visual != null) visual.Flash(0.3f);
        SkillFx.Burst(transform.position + Vector3.up * 0.3f, 0.6f, 2.2f, new Color(1f, 0.35f, 0.2f, 0.5f), 0.5f, SkillFx.Ring);
        if (!string.IsNullOrEmpty(phase2Text))
        {
            BossPhaseTextUI textUI = FindObjectOfType<BossPhaseTextUI>();
            if (textUI != null) textUI.ShowPhaseText(phase2Text, new Color(1f, 0.55f, 0.3f));
        }
    }

    bool Dead => enemy == null || enemy.IsDeadNow;

    static Transform PlayerTransform
    {
        get
        {
            if (PlayerController.Current != null) return PlayerController.Current.transform;
            GameObject p = GameObject.FindGameObjectWithTag("Player");
            return p != null ? p.transform : null;
        }
    }

    // 画面の内側に収める（端から margin だけ内側）
    static Vector3 ClampToView(Vector3 pos, float margin = 0.7f)
    {
        Camera cam = Camera.main;
        if (cam == null || !cam.orthographic) return pos;
        Vector3 c = cam.transform.position;
        float halfH = cam.orthographicSize, halfW = halfH * cam.aspect;
        pos.x = Mathf.Clamp(pos.x, c.x - halfW + margin, c.x + halfW - margin);
        pos.y = Mathf.Clamp(pos.y, c.y - halfH + margin, c.y + halfH - margin);
        return pos;
    }
}
