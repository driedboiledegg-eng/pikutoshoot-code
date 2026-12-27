using UnityEngine;
using System.Collections;

// ★ 武器を持たない敵（狼・猪・狐・鴉・野うさぎ・熊・名もなき民など）の攻撃（2026-10-25）
//   以前は体が触れたらダメージ（突進＋体当たりでとても痛く、いつ攻撃したのか分からなかった）。
//   今は：近くまで来て止まる → のけぞってためる（赤く光る予兆）→ 乗り出して前脚でひっかく・かみつく → しばらく攻撃しない。
//   体が触れただけではダメージにならない。
[RequireComponent(typeof(EnemyController))]
public class EnemyNaturalAttack : MonoBehaviour
{
    public const float Reach = 0.95f;        // この距離（中心どうし）まで来たら攻撃する
    const float Windup = 0.42f;               // ため（予兆）
    const float StrikeTime = 0.3f;            // 振る〜戻る
    static readonly Vector2 CooldownRange = new Vector2(1.8f, 2.6f);   // 攻撃した後、しばらく攻撃しない

    EnemyController enemy;
    EnemyPartsVisual parts;
    Transform player;
    float cooldown;
    bool attacking;
    public bool Ready => !attacking && cooldown <= 0f;   // ★ 2026-12-26 狼が、跳び込む時を決めるため
    public void Rest(float seconds) => cooldown = Mathf.Max(cooldown, seconds);   // ★ 2026-12-26 技の後の休み（鴉）
    public int Done { get; private set; }                 // 攻撃を終えた回数

    void Start()
    {
        enemy = GetComponent<EnemyController>();
        parts = GetComponent<EnemyPartsVisual>();
        GameObject p = GameObject.FindGameObjectWithTag("Player");
        if (p != null) player = p.transform;
        cooldown = Random.Range(0.4f, 0.9f);   // 着いてすぐには攻撃しない
    }

    void Update()
    {
        if (attacking || enemy == null || enemy.IsDeadNow || player == null) return;
        if (cooldown > 0f) { cooldown -= Time.deltaTime; return; }
        if (enemy.IsCharmed || SkillStatus.PlayerHidden) return;
        if (enemy.Burrowed) return;   // ★ 2026-12-21 潜っている間（土竜）
        if (enemy.Status != null && enemy.Status.Stunned) return;
        if (parts != null && parts.PoseNow != EnemyPartsVisual.SkillPose.None && CodeFigureView.For(enemy) != null) return;   // ★ 2026-12-26 スキルの構えの間はかみつかない（化かしの構えが途中で消えていた）
        if (SkillStatus.AttacksHeld(enemy)) return;   // ★ 2026-11-16 王の玉座
        // ★ 2026-10-26：近くに呼び出した動物がいれば、プレイヤーより先に動物を襲う
        Transform standIn = EnemyTargets.For(transform.position, null);   // 分身・呼び出した動物
        Transform victim = standIn != null ? standIn : player;
        if (Vector2.Distance(transform.position, victim.position) > Reach) return;
        StartCoroutine(Attack(victim, standIn != null));
    }

    IEnumerator Attack(Transform victim, bool standIn)
    {
        attacking = true;
        Vector3 target = victim.position;
        enemy.PauseMovement(Windup + StrikeTime + 0.2f);
        if (parts != null) parts.PlaySkillPose(EnemyPartsVisual.SkillPose.Attack, Windup + StrikeTime, target);

        Sound.Play(Sound.EnemyWindup, 0.6f, null, 0.1f);   // ★ 2026-10-26
        // 予兆：体が赤く光って縮む（何をしてくるか分かるように）
        SkillFx.Burst(transform.position + Vector3.up * 0.25f, 0.9f, 0.4f, new Color(1f, 0.25f, 0.2f, 0.55f), Windup, SkillFx.Glow);
        yield return new WaitForSeconds(Windup);
        if (enemy == null || enemy.IsDeadNow || !EnemyTargets.Alive(victim)) { attacking = false; yield break; }

        // 振る：相手の方へ少し飛び込み、届けば当たる。ひっかき傷の光
        Vector3 to = victim.position - transform.position; to.z = 0f;
        Vector3 hop = to.sqrMagnitude > 0.0001f ? to.normalized * Mathf.Min(0.3f, Mathf.Max(0f, to.magnitude - 0.6f)) : Vector3.zero;
        transform.position += hop;
        Vector3 hitPos = Vector3.Lerp(transform.position, victim.position, 0.6f);
        MeleeImpactEffect.PlaySlash(hitPos + Vector3.up * 0.1f, to, WeaponElement.Physical, false);
        bool inReach = Vector2.Distance(transform.position, victim.position) <= Reach + 0.35f;
        if (standIn)
        {
            if (inReach) EnemyTargets.HitStandIn(victim, enemy.BasePower);
        }
        else if (!SkillStatus.PlayerHidden && inReach)
        {
            PlayerController pc = player.GetComponent<PlayerController>();
            HitContext.Saved hc = HitContext.Push(HitContext.Kind.Melee, enemy);   // ★ 2026-11-16 3章 §0
            if (pc != null) pc.TakeDamage(enemy.BasePower);
            HitContext.Pop(hc);
        }
        yield return new WaitForSeconds(StrikeTime);
        if (this != null) transform.position -= hop * 0.8f;   // 少し下がる（重ならないように）

        cooldown = Random.Range(CooldownRange.x, CooldownRange.y);
        attacking = false; Done++;
        if (enemy != null && (enemy.moveStyle == EnemyMoveStyle.Prowl || enemy.IsFolk)) enemy.PauseMovement(0f);   // すぐ跳びのく
    }
}
