using System.Collections.Generic;
using UnityEngine;

// ★ 狐：化かし（2026-10-22）
//   使い手の分身（おとり）を少し離れた所に出す（5秒）
//   プレイヤーが使う：近くの敵は分身へ寄っていく（敵の群れを引きはがす）
//   敵が使う：狐が増えて見え、プレイヤーの武器が分身も狙う
//   Lv3：分身+1　Lv5：分身が消える時に小さく爆ぜる
public class FoxTrickSkill : DragSkillBase
{
    public override SkillChannel Channels => SkillChannel.Summon | SkillChannel.Damage;   // ★ 2026-11-13 紋の経路
    protected override bool StunCancelsWindup => true;   // ★ 2026-11-14 §1-6 予告の間にすくんだら取りやめ
    protected override bool EnemyUsesCircle => false;    // ★ 2026-11-14 §1-4 動物は魔法陣を出さない

    // ★ 2026-10-31 選んでいる間に白く点滅させる相手（SkillTargetHighlight）
    public override void CollectHighlights(System.Collections.Generic.List<Component> into)
    {
        // おとりを置くだけなので、光らせる相手は無い
    }

    protected override SkillCastFx.Motif CastMotif => SkillCastFx.Motif.Summon;   // ★ 2026-10-28 ための演出
    public override bool PlayerUsesDuration => true;   // 強化の画面に「持続」を出す

    // ★ 敵が使う時の「ため」とモーション
    protected override EnemyPartsVisual.SkillPose EnemyPose => EnemyPartsVisual.SkillPose.Puff;
    protected override float DefaultEnemyWindup => 0.5f;
    protected override MagicCircleTextures.Style? CastCircle => MagicCircleTextures.Style.Rune;
    protected override Color SkillColor => new Color(1f, 0.75f, 0.45f, 0.9f);
    [Header("=== 化かし ===")]
    public int decoyCount = 2;
    [Tooltip("分身が残る時間（秒。レベルの durationMultiplier を掛ける）")]
    public float lifetime = 5f;
    [Tooltip("分身を出す距離（プレイヤー）")]
    public float playerSpawnDistance = 2.5f;
    [Tooltip("分身を出す距離（敵）")]
    public float enemySpawnDistance = 1.2f;
    [Tooltip("プレイヤーの分身が敵を引き寄せる半径")]
    public float attractRadius = 6f;
    // ★ 2026-11-13 プレイヤーの分身は、選んだ向きを真ん中にした扇形に並べる（2体なら ±22.5度、3体なら −45・0・+45度）。
    //   前は等間隔（2体なら反対側、3体なら120度ずつ）で、なぞった向きと関係ない所にも出ていた
    [Tooltip("扇形に並べる時の、分身と分身の角度（度）")]
    public float fanStep = 45f;
    float[] FanOffsets(int count)
    {
        float[] a = new float[count];
        for (int i = 0; i < count; i++) a[i] = (i - (count - 1) * 0.5f) * fanStep;
        return a;
    }
    int PlayerDecoyCount => decoyCount + (currentLevel >= 3 ? 1 : 0) + (IsEnemyCast ? 0 : Engrave.ExtraSummons);   // ★ 2026-11-13 紋「増員」

    // ★ 狙いの補助（2026-10-23）：選んでいる間、1体目の分身を出す所（向き＋円）を出す。画面をなぞる／押した向きに出る
    public override void ShowAimPreview(bool on)
    {
        if (!on || !CasterAlive) { base.ShowAimPreview(false); return; }
        Transform t = NearestOpponent();
        Vector2 d = t != null ? (Vector2)(t.position - CasterPosition) : Vector2.up;
        // 分身の数だけ帯を出す（扇形）
        AimPreview.ShowLane(CasterTransform, d, playerSpawnDistance, 0.35f, endCircle: true, endRadius: 0.6f,
            angleOffsets: FanOffsets(PlayerDecoyCount));
    }

    public override void UpdateAimPreview(Vector2 screenDirection)
    {
        if (screenDirection.sqrMagnitude > 4f) AimPreview.SetDirection(screenDirection);
    }

    protected override void OnActivate()
    {
        SkillLevelData lv = LevelData;
        float life = lifetime * (lv != null ? lv.durationMultiplier : 1f) * Engrave.SummonLingerMul;   // ★ 2026-11-13 紋「居残り」
        int count = PlayerDecoyCount;   // ★ 紋「増員」込み
        float pop = currentLevel >= 5 ? (lv != null ? CalculateDamage(lv) : 15f) : 0f;
        float dist = IsEnemyCast ? enemySpawnDistance : playerSpawnDistance;
        float speed = 0f;
        if (caster is EnemySkillCaster ec && ec.Enemy != null) speed = ec.Enemy.moveSpeed;

        Vector3 pos = CasterPosition;
        if (!IsEnemyCast)
        {
            // プレイヤー：選んだ向きを真ん中にした扇形（狙いの帯と同じ並び）
            Vector2 d = fireDirection.sqrMagnitude > 0.0001f ? fireDirection.normalized : Vector2.up;
            foreach (float off in FanOffsets(count))
            {
                Vector3 p = pos + (Vector3)(SkillAimPreview.Rotate(d, off) * dist);
                SkillDecoy.Spawn(caster, pos, p, life, attractRadius, speed, pop);
            }
        }
        else
        {
            // 敵：周りに等間隔
            float start = Random.Range(0f, 360f);
            for (int i = 0; i < count; i++)
            {
                float a = (start + 360f / count * i) * Mathf.Deg2Rad;
                Vector3 p = pos + new Vector3(Mathf.Cos(a), Mathf.Sin(a)) * dist;
                SkillDecoy.Spawn(caster, pos, p, life, attractRadius, speed, pop);
            }
        }
        // 煙の「ぼん」（本体から）
        SkillFx.Burst(pos, 0.4f, 2.2f, new Color(1f, 1f, 1f, 0.7f), 0.5f, SkillFx.Glow);
        SkillFx.Burst(pos, 0.3f, 2.6f, new Color(1f, 0.85f, 0.6f, 0.6f), 0.5f);
        SkillParticles.Burst(pos + Vector3.up * 0.3f, new Color(0.9f, 0.9f, 0.95f, 0.6f), 30, 2.5f, 0.9f, 0.3f, -0.2f);
    }

    public override void Describe(List<(string label, string value)> o, SkillLevelData lv, int level)
    {
        o.Add(("分身", $"{decoyCount + (level >= 3 ? 1 : 0)}体"));
        o.Add(("残る", Sec(lifetime * Dur(lv))));
        o.Add(("引き寄せ", $"半径{attractRadius:0.#}"));
        if (level >= 5) o.Add(("Lv5", "消える時に爆ぜる"));
    }
}
