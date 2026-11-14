using UnityEngine;
using System.Collections.Generic;

// ★ 占い師：星読みの火（2026-10-22）
//   相手の足元に「予言の印」を出し、少し後にそこへ火が降る
//   敵が使う：プレイヤーの足元に印（プレイヤーは動けないので、降る前に占い師を倒すか耐える）
//   プレイヤーが使う：近い敵の足元に印。足の遅い敵によく当たる
//   Lv3：印+2　Lv5：火が落ちた所が2秒燃える
public class StarFireSkill : SkillBase
{
    public override SkillChannel Channels => SkillChannel.Damage;   // ★ 2026-11-13 紋の経路
    protected override bool StunCancelsWindup => true;   // ★ 2026-11-14 §1-6 予告の間にすくんだら取りやめ

    // ★ 2026-10-31 選んでいる間に白く点滅させる相手（SkillTargetHighlight）
    public override void CollectHighlights(System.Collections.Generic.List<Component> into)
    {
        // 印が落ちる敵（近い敵から順に）
        into.AddRange(NearestOpponents(float.MaxValue, markCount + (currentLevel >= 3 ? 2 : 0)));
    }

    protected override SkillCastFx.Motif CastMotif => SkillCastFx.Motif.Star;   // ★ 2026-10-28 ための演出
    public override bool PlayerUsesRange => true;      // 強化の画面に「範囲」を出す

    // ★ 敵が使う時の「ため」とモーション
    protected override EnemyPartsVisual.SkillPose EnemyPose => EnemyPartsVisual.SkillPose.Point;
    protected override float DefaultEnemyWindup => 0.8f;
    protected override MagicCircleTextures.Style? CastCircle => MagicCircleTextures.Style.Star;
    protected override Color SkillColor => markColor;
    [Header("=== 星読みの火 ===")]
    [Tooltip("印の数（Lv3で+2）")]
    public int markCount = 3;
    [Tooltip("印が出てから火が降るまで（秒）")]
    public float delay = 1.2f;
    [Tooltip("火の半径（レベルの rangeMultiplier を掛ける）")]
    public float radius = 0.9f;
    [Tooltip("魔法陣の絵（無ければ輪で描く）")]
    public Sprite markSprite;
    public Color markColor = new Color(0.75f, 0.45f, 1f, 0.85f);
    public Color fireColor = new Color(1f, 0.5f, 0.15f, 0.95f);

    // 敵が使う時：プレイヤーがある程度近い時だけ
    protected override bool AIWantsToCast() => NearestOpponent(9f) != null;

    protected override void OnActivate()
    {
        SkillLevelData lv = LevelData;
        float r = radius * (lv != null ? lv.rangeMultiplier : 1f);
        float damage = lv != null ? CalculateDamage(lv) : 20f;
        int count = markCount + (currentLevel >= 3 ? 2 : 0);

        foreach (Vector3 p in PickSpots(count))
        {
            GameObject obj = new GameObject("StarFireMark_Auto");
            obj.transform.position = p;
            StarFireMark mark = obj.AddComponent<StarFireMark>();
            mark.Setup(caster, r, delay, damage, burn: currentLevel >= 5,
                markSprite != null ? markSprite : SkillFx.Ring, markColor, fireColor);
        }
    }

    // 印を出す場所：敵が使う → プレイヤーの足元に1つ＋周りに少しずらして。プレイヤーが使う → 近い敵から順に
    List<Vector3> PickSpots(int count)
    {
        List<Vector3> spots = new List<Vector3>();
        if (IsEnemyCast)
        {
            Transform target = NearestOpponent();
            if (target == null) return spots;
            spots.Add(target.position);
            for (int i = 1; i < count; i++)
            {
                float a = (360f / (count - 1)) * i * Mathf.Deg2Rad;
                spots.Add(target.position + new Vector3(Mathf.Cos(a), Mathf.Sin(a)) * 1.6f);
            }
            return spots;
        }

        List<GameObject> enemies = new List<GameObject>(GameObject.FindGameObjectsWithTag("Enemy"));
        Vector3 from = CasterPosition;
        enemies.Sort((a, b) => Vector2.Distance(from, a.transform.position).CompareTo(Vector2.Distance(from, b.transform.position)));
        for (int i = 0; i < enemies.Count && spots.Count < count; i++)
            spots.Add(enemies[i].transform.position);
        return spots;
    }

    public override void Describe(List<(string label, string value)> o, SkillLevelData lv, int level)
    {
        o.Add(("印", $"{markCount + (level >= 3 ? 2 : 0)}か所"));
        o.Add(("範囲", $"半径{radius * Rng(lv):0.#}"));
        o.Add(("降るまで", Sec(delay)));
        if (level >= 5) o.Add(("Lv5", "落ちた所が2秒燃える"));
    }
}
