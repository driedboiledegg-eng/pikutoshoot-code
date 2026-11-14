using System.Collections.Generic;
using UnityEngine;

// ★ 野うさぎ：脱兎（2026-10-22）自動で発動・消費なし
//   「よけ」が1回たまる（クールタイムごと）。たまっていると、次に受ける攻撃を1回よける
//   Lv3：クールタイム短め（SkillLevelData で設定）　Lv5：よけた瞬間に周りの相手をすくませる
public class HareDodgeSkill : AutoSkillBase
{
    public override SkillChannel Channels => SkillChannel.Buff | SkillChannel.Status;   // ★ 2026-11-13 紋の経路
    protected override bool StunCancelsWindup => true;   // ★ 2026-11-14 §1-6 予告の間にすくんだら取りやめ
    protected override bool EnemyUsesCircle => false;    // ★ 2026-11-14 §1-4 動物は魔法陣を出さない

    protected override SkillCastFx.Motif CastMotif => SkillCastFx.Motif.Wind;   // ★ 2026-10-28 ための演出
    protected override float PlayerChargeTime => 0.15f;   // 危ない時の助けなので、ためは短く

    // ★ 敵が使う時の「ため」とモーション
    protected override float DefaultEnemyWindup => 0f;  // 自分で予告する／ためは無し
    [Header("=== 脱兎 ===")]
    [Tooltip("Lv5：よけた時にすくませる半径と時間")]
    public float counterRadius = 1.5f;
    public float counterStun = 0.8f;
    public Color color = new Color(0.85f, 1f, 0.85f, 0.85f);

    SkillStatus hooked;

    // ★ 2026-10-26：クールタイムは「よけを使った時」から数える（ためた時ではなく）。
    //   以前は、ステージの始めの1回目がクールタイムに入らない決まりのため、1回よけるとすぐに次の「よけ」がたまり、
    //   クールタイム中なのに何度も発動したり、続けて飛んできた2発目の球までよけたりしていた
    protected override void Start()
    {
        base.Start();
        manualCooldown = true;
    }

    // よけを使ったことを知る（まだ一度も「よけ」をためていない脱兎も、最初から知るようにする。
    //   そうしないと、2つ目以降の脱兎が、よけを使った直後にすぐためてしまう）
    void Hook(SkillStatus s)
    {
        if (s == null || hooked == s) return;
        if (hooked != null) hooked.OnDodged -= OnDodged;
        hooked = s;
        hooked.OnDodged += OnDodged;
    }

    protected override void Update()
    {
        if (hooked == null && caster != null)
        {
            Component self = Self;
            if (self != null) Hook(SkillStatus.Of(self));
        }
        base.Update();
    }

    Component Self => caster is EnemySkillCaster ec ? (Component)ec.Enemy
                    : caster is PlayerSkillCaster pc ? pc.Player : null;

    // ★ 2026-10-26：脱兎は1つずつ独立して動く。この脱兎が「よけ」を持っていない時だけためる
    //   （2つ付ければ「よけ」を2つまで持てる。1つ使うと、使った脱兎だけがクールタイムに入り、ほかの脱兎のよけは残る）
    bool charged;
    int handledSerial;
    static readonly System.Collections.Generic.Dictionary<SkillStatus, int> claimedSerial =
        new System.Collections.Generic.Dictionary<SkillStatus, int>();

    protected override bool CheckCondition() => !charged && Self != null;

    protected override void NotifyActivation() { } // たまるたびに名前は出さない（よけた時に出す）

    protected override void OnActivate()
    {
        Component self = Self;
        if (self == null) return;
        SkillStatus s = SkillStatus.Of(self);
        charged = true;
        s.AddDodge(99);   // 上限は付けている脱兎の数（よけを持っている脱兎の数だけたまる）
        Hook(s);
        SkillFx.Burst(CasterPosition, 0.3f, 1f, SkillFx.A(color, 0.5f), 0.35f, SkillFx.Glow);
    }

    static int lastDodgeFrame = -1;
    static Component lastDodgeOwner;

    void OnDodged()
    {
        if (!CasterAlive || hooked == null) return;
        // ★ このよけを使ったのは、よけを持っている脱兎のうち最初の1つだけ。その脱兎だけがクールタイムへ
        int serial = hooked.DodgeSerial;
        if (serial == handledSerial) return;
        handledSerial = serial;
        if (!charged) return;
        if (claimedSerial.TryGetValue(hooked, out int c) && c == serial) return;   // ほかの脱兎が使った
        claimedSerial[hooked] = serial;
        charged = false;
        StartCooldown();
        // ★ 2026-10-25：脱兎を2つ付けていると、2つとも名前を出していた。同じ使い手・同じフレームでは1回だけ
        Component self = Self;
        if (Time.frameCount == lastDodgeFrame && self == lastDodgeOwner) return;
        lastDodgeFrame = Time.frameCount;
        lastDodgeOwner = self;
        Vector3 pos = CasterPosition;
        // 跳ねてかわす：残像と、名前
        SkillFx.Burst(pos + Vector3.up * 0.3f, 0.6f, 1.4f, SkillFx.A(color, 0.6f), 0.3f, SkillFx.Glow);
        SkillFx.Burst(pos, 0.4f, 1.6f, color, 0.3f);
        SkillParticles.Burst(pos + Vector3.up * 0.3f, color, 18, 3f, 0.5f, 0.12f);
        if (IsEnemyCast)
        {
            EnemySkillEffect.Play(null, pos, skillName, color);
            // ★ 跳ねて横へかわす
            if (caster is EnemySkillCaster ec && ec.Enemy != null)
            {
                BattleEvents.RaiseEnemyDodged(ec.Enemy);   // ★ 0章の説明（敵もスキルを使う）
                EnemyPartsVisual parts = ec.Enemy.GetComponent<EnemyPartsVisual>();
                if (parts != null) parts.PlaySkillPose(EnemyPartsVisual.SkillPose.Hop, 0.4f, pos);
                StartCoroutine(SideHop(ec.Enemy));
            }
        }
        else NotifyPlayerUse();

        if (currentLevel >= 5)
            foreach (Component t in SkillEffects.OpponentsIn(caster, pos, counterRadius))
                SkillEffects.Stun(caster, t, counterStun);
    }

    // 横へ0.8ほど跳ぶ（0.3秒）
    System.Collections.IEnumerator SideHop(EnemyController enemy)
    {
        enemy.PauseMovement(0.35f);
        Vector2 side = Random.value < 0.5f ? Vector2.left : Vector2.right;
        float t = 0f;
        while (t < 0.3f && enemy != null)
        {
            enemy.transform.position += (Vector3)(side * (0.8f / 0.3f) * Time.deltaTime);
            t += Time.deltaTime;
            yield return null;
        }
    }

    protected override void OnDestroy()
    {
        base.OnDestroy();
        if (hooked != null) hooked.OnDodged -= OnDodged;
    }

    public override void Describe(List<(string label, string value)> o, SkillLevelData lv, int level)
    {
        o.Add(("よけ", "次の攻撃を1回よける"));
        o.Add(("たまる", "クールタイムごと（よけた時から数える）"));
        if (level >= 5) o.Add(("Lv5", $"よけた時、半径{counterRadius:0.#}をすくませる"));
    }
}
