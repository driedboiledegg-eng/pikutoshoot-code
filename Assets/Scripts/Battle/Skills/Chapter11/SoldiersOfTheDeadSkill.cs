using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// （DeadSkills.cs から分けた。Unity は MonoBehaviour のクラス名とファイル名が同じでないと Prefab に保存できない）
//   死者の兵（SoldiersOfTheDead）：seconds 秒の間に倒した敵が骸骨の兵として起き上がり、life 秒こちらの味方として戦う。敵（墓守）が使うと、倒れた英霊がすぐ骸骨（敵）になる
//   呪い（Curse）：狙った1体に seconds 秒、受けるダメージ +30%。呪われた敵が倒れると、近くの敵へ移る
//   衰弱（Weakness）：範囲の相手の攻撃 −30%
//   鎮魂の鐘（RequiemBell）：周りの相手の魂・分身・呼び出された物を消し、少し傷つける
//   英霊の加護（BlessingOfHeroicSpirits・自動、戦いで1回）：倒れた後に霊になり、10秒戦い続ける。その10秒で敵を5体倒せばHP30%で起き上がる。倒せなければ負け
//   死者の行軍（MarchOfTheDead）：この戦いで倒れた敵の数だけ骸骨を起こす（最大10体）
public class SoldiersOfTheDeadSkill : SkillBase
{
    protected override SkillCastFx.Motif CastMotif => SkillCastFx.Motif.Summon;
    public override bool PlayerUsesDuration => true;
    protected override EnemyPartsVisual.SkillPose EnemyPose => EnemyPartsVisual.SkillPose.Raise;
    protected override MagicCircleTextures.Style? CastCircle => MagicCircleTextures.Style.Rune;
    protected override Color SkillColor => new Color(0.6f, 0.4f, 0.9f, 0.9f);
    public GameObject skeletonPrefab;
    public float seconds = 10f, life = 5f;
    public int maxAlive = 6;
    float until; bool hooked; readonly List<GameObject> raised = new List<GameObject>();

    protected override void Start() { base.Start(); if (!hooked) { Chapter6Field.EnemyDied += OnDied; hooked = true; } }
    protected override void OnDestroy() { base.OnDestroy(); if (hooked) Chapter6Field.EnemyDied -= OnDied; }

    protected override void OnActivate()
    {
        until = Time.time + seconds * Dur(LevelData);
        SkillFx.Burst(CasterPosition, 0.4f, 3f, SkillColor, 0.5f, SkillFx.Glow);
    }

    void OnDied(EnemyController e)
    {
        if (e == null || Time.time >= until || skeletonPrefab == null || !CasterAlive) return;
        raised.RemoveAll(g => g == null);
        if (raised.Count >= maxAlive) return;
        Vector3 at = e.transform.position;
        float dur = life * (currentLevel >= 5 ? 1.5f : 1f);
        if (!IsEnemyCast) { AllyBeast b = AllyBeast.Spawn(caster, skeletonPrefab, at, CalculateDamage(LevelData), dur, SkillColor); if (b != null) raised.Add(b.gameObject); }
        else
        {
            GameObject g = Instantiate(skeletonPrefab, at, Quaternion.identity);
            EnemyController ec = g.GetComponent<EnemyController>();
            if (ec != null) ec.isSummoned = true;
            raised.Add(g);
            Destroy(g, dur * 2f);
        }
        SkillParticles.Burst(at, SkillColor, 10, 2f, 0.4f, 0.1f);
    }

    public override void Describe(List<(string label, string value)> o, SkillLevelData lv, int level) { o.Add(("倒した敵が", $"骸骨として{Sec(life * (level >= 5 ? 1.5f : 1f))}戦う")); o.Add(("使える間", Sec(seconds * Dur(lv)))); }
}
