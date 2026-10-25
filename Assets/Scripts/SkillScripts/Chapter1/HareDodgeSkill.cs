using UnityEngine;

// ★ 野うさぎ：脱兎（2026-10-22）自動で発動・消費なし
//   「よけ」が1回たまる（クールタイムごと）。たまっていると、次に受ける攻撃を1回よける
//   Lv3：クールタイム短め（SkillLevelData で設定）　Lv5：よけた瞬間に周りの相手をすくませる
public class HareDodgeSkill : AutoSkillBase
{

    // ★ 敵が使う時の「ため」とモーション
    protected override float DefaultEnemyWindup => 0f;  // 自分で予告する／ためは無し
    [Header("=== 脱兎 ===")]
    [Tooltip("Lv5：よけた時にすくませる半径と時間")]
    public float counterRadius = 1.5f;
    public float counterStun = 0.8f;
    public Color color = new Color(0.85f, 1f, 0.85f, 0.85f);

    SkillStatus hooked;

    Component Self => caster is EnemySkillCaster ec ? (Component)ec.Enemy
                    : caster is PlayerSkillCaster pc ? pc.Player : null;

    // よけがたまっていない時だけ使う
    protected override bool CheckCondition()
    {
        Component self = Self;
        if (self == null) return false;
        SkillStatus s = self.GetComponent<SkillStatus>();
        return s == null || s.DodgeCharges < 1;
    }

    protected override void NotifyActivation() { } // たまるたびに名前は出さない（よけた時に出す）

    protected override void OnActivate()
    {
        Component self = Self;
        if (self == null) return;
        SkillStatus s = SkillStatus.Of(self);
        s.AddDodge(1);
        if (hooked != s)
        {
            if (hooked != null) hooked.OnDodged -= OnDodged;
            hooked = s;
            hooked.OnDodged += OnDodged;
        }
        SkillFx.Burst(CasterPosition, 0.3f, 1f, SkillFx.A(color, 0.5f), 0.35f, SkillFx.Glow);
    }

    static int lastDodgeFrame = -1;
    static Component lastDodgeOwner;

    void OnDodged()
    {
        if (!CasterAlive) return;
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
                SkillEffects.Stun(t, counterStun);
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
}
