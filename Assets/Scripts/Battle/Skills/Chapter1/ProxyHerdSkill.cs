using System.Collections.Generic;
using UnityEngine;

// ★ 魔物使い：身代わりの群れ（2026-10-22）
//   しばらくの間、受けるダメージを近くの仲間が代わりに受ける
//   敵が使う：近くの動物が代わりに受ける（動物がいる間は本人に当たらない＝時間稼ぎ）
//   プレイヤーが使う：呼んだ仲間（ペット）・狐の分身が代わりに受ける
//   Lv3：代わりに受ける量 −20%　Lv5：時間+3秒
public class ProxyHerdSkill : SkillBase
{
    protected override SkillCastFx.Motif CastMotif => SkillCastFx.Motif.Summon;   // ★ 2026-10-28 ための演出
    public override bool PlayerUsesDuration => true;   // 強化の画面に「持続」を出す
    protected override EnemyPartsVisual.SkillPose EnemyPose => EnemyPartsVisual.SkillPose.Raise;
    protected override float DefaultEnemyWindup => 0.6f;
    protected override MagicCircleTextures.Style? CastCircle => MagicCircleTextures.Style.Beast;
    protected override Color SkillColor => color;

    [Header("=== 身代わりの群れ ===")]
    public float duration = 6f;
    [Tooltip("代わりに受ける仲間を探す距離")]
    public float radius = 4.5f;
    public Color color = new Color(0.95f, 0.75f, 0.35f, 0.9f);

    protected override bool AIWantsToCast() =>
        caster is EnemySkillCaster ec && Beasts.EnemyBeastsIn(CasterPosition, radius, ec.Enemy).Count > 0;

    public override float PreviewRadius => radius;   // ★ 範囲の円（代わりに受ける仲間を探す範囲）

    protected override void OnActivate()
    {
        SkillLevelData lv = LevelData;
        float d = (duration + (currentLevel >= 5 ? 3f : 0f)) * (lv != null ? lv.durationMultiplier : 1f);
        float share = currentLevel >= 3 ? 0.8f : 1f;
        Component self = caster is EnemySkillCaster ec ? (Component)ec.Enemy
                       : caster is PlayerSkillCaster pc ? pc.Player : null;
        if (self == null) return;

        ISkillCaster owner = caster;
        Transform me = self.transform;
        SkillStatus.Of(self).SetRedirect(damage =>
        {
            if (me == null) return false;
            Component guard = FindGuard(owner, me.position);
            if (guard == null) return false;
            Vector3 gp = guard.transform.position;
            SkillFx.Beam(me.position + Vector3.up * 0.3f, gp + Vector3.up * 0.3f, color, 0.25f, 0.2f);
            SkillParticles.Burst(gp + Vector3.up * 0.3f, color, 8, 2f, 0.4f, 0.12f);
            if (guard is EnemyController e) e.TakeDamage(damage * share);
            else if (guard is PetBase pet) pet.TakeDamage(damage * share);
            else if (guard is SkillDecoy decoy) decoy.Absorb();
            return true;
        }, d);

        // 使っている間：足元の獣の魔法陣
        MagicCircleFx.Spawn(me.position, 1.6f, SkillFx.A(color, 0.75f), MagicCircleTextures.Style.Beast, d, me);
        SkillParticles.Burst(me.position + Vector3.up * 0.3f, color, 24, 3f, 0.6f, 0.14f);
    }

    // 代わりに受ける仲間：敵 → 近くの動物、プレイヤー → 近くのペット・分身
    Component FindGuard(ISkillCaster owner, Vector3 pos)
    {
        float r = radius;
        if (owner != null && owner.IsEnemySide)
        {
            EnemyController self = owner is EnemySkillCaster ec ? ec.Enemy : null;
            EnemyController best = null; float bd = r;
            foreach (EnemyController b in Beasts.EnemyBeastsIn(pos, r, self))
            {
                float d = Vector2.Distance(pos, b.transform.position);
                if (d < bd) { bd = d; best = b; }
            }
            return best;
        }
        Component found = null; float fd = r;
        foreach (PetBase pet in FindObjectsOfType<PetBase>())
        {
            if (pet.isEnemyPet) continue;
            float d = Vector2.Distance(pos, pet.transform.position);
            if (d < fd) { fd = d; found = pet; }
        }
        SkillDecoy decoy = SkillDecoy.NearestPlayerSide(pos, fd);
        return decoy != null ? decoy : found;
    }

    public override void Describe(List<(string label, string value)> o, SkillLevelData lv, int level)
    {
        o.Add(("時間", Sec((duration + (level >= 5 ? 3f : 0f)) * Dur(lv))));
        o.Add(("代わりに受ける量", level >= 3 ? "80%" : "100%"));
    }
}
