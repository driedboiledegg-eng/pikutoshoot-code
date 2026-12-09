using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// ★ 村長：号令（2026-10-22。2026-11-14 作り直し：docs/CHAPTER1_SKILL_REDESIGN.md §4-7）型A「強いが重い」
//   プレイヤー：自分の武器が速く・強くなる。Lv：攻撃 ×1.25/1.3/1.3/1.3/1.35、速さ ×1.25/1.25/1.3/1.3/1.3、8/8/10/10/10 秒、MP 28〜22（2026-12-08 35〜29 から）・CT 24〜23（終わってから）。コスト 12
//   Lv5 勢い：かかっている間に敵を 1 体倒すたび +0.5 秒（+4 秒まで）。範囲（味方）はプレイヤーには無い。受けるダメージ -20% は外した
//   演出：大きな橙の六芒星が縮んで結晶へ（ため 0.6 秒。回転が速まっていく）→ 結晶が橙に光り、六芒星が一瞬広がって輪が 3 重 → 小さな揺れ
//         → 結晶から武器 1 本ずつへ橙の光の筋（0.1 秒おき）。届いた武器は一瞬光り、橙の縁取りと火の尾（§1-10）→ 魂の火は橙 → 勢い：敵を倒すたびに結晶から橙の火花 → 終わると火の尾が消え、水色に戻る
//   敵（村長・六芒星あり）：腕を振り上げて叫ぶ構え（0.8 秒）。構えの間に届く範囲の円を地面にはっきり出す。かかった仲間は §1-10 の見せ方。効き目は今のまま
public class RallySkill : SkillBase
{
    public override SkillChannel Channels => SkillChannel.Cast | SkillChannel.Buff | SkillChannel.Duration;
    protected override bool StunCancelsWindup => true;

    public override void CollectHighlights(List<Component> into) { AddPlayerWeapons(into); }

    protected override SkillCastFx.Motif CastMotif => SkillCastFx.Motif.Rally;
    protected override float PlayerChargeTime => 0.6f;
    public override bool PlayerUsesDuration => false;

    protected override EnemyPartsVisual.SkillPose EnemyPose => EnemyPartsVisual.SkillPose.Raise;
    protected override float DefaultEnemyWindup => 0.8f;
    protected override MagicCircleTextures.Style? CastCircle => MagicCircleTextures.Style.Hex;
    protected override Color SkillColor => color;

    [Header("=== 号令 ===")]
    [Tooltip("届く半径（敵が使う時）")]
    public float radius = 4f;
    [Tooltip("敵が使う時：続く時間と倍率")]
    public float enemyDuration = 8f;
    public float enemyPower = 1.3f;
    public float enemySpeed = 1.3f;
    [Tooltip("Lv5 勢い：倒すたびに延びる秒数と上限")]
    public float momentumPerKill = 0.5f;
    public float momentumCap = 4f;
    public Color color = new Color(1f, 0.55f, 0.2f, 0.8f);
    // 以前の値（Prefab に残っていても使わない）
    [HideInInspector] public float duration = 8f;
    [HideInInspector] public float powerMultiplier = 1.3f;
    [HideInInspector] public float speedMultiplier = 1.3f;

    static readonly float[] Power = { 1.25f, 1.3f, 1.3f, 1.3f, 1.35f };
    static readonly float[] Speed = { 1.25f, 1.25f, 1.3f, 1.3f, 1.3f };
    static readonly float[] Dur = { 8f, 8f, 10f, 10f, 10f };
    static int I(int level) => Mathf.Clamp(level, 1, 5) - 1;

    public override float PreviewRadius => IsEnemyCast ? radius : 0f;

    // ─── ため：プレイヤーは回転が速まる。敵は地面に範囲の円 ───
    object spinKey;
    SkillRangeMark enemyMark;
    Coroutine spinRoutine;
    protected override SkillCastFx.Charge BeginChargeFx(float duration)
    {
        SkillCastFx.Charge c = base.BeginChargeFx(duration);
        if (IsEnemyCast) { enemyMark = SkillFx.GroundRing(CasterPosition, radius, SkillFx.A(color, 0.9f), duration + 0.4f, CasterTransform); return c; }
        spinKey = new object();
        spinRoutine = StartCoroutine(SpinUp(duration));
        return c;
    }
    IEnumerator SpinUp(float duration)
    {
        PlayerSlimeVisual crystal = PlayerSlimeVisual.Current;
        if (crystal == null) yield break;
        PlayerSlimeVisual.Mood m = new PlayerSlimeVisual.Mood { spinMul = 1f };
        crystal.SetMood(spinKey, m);
        for (float t = 0f; t < duration; t += Time.deltaTime) { m.spinMul = 1f + 2.5f * (t / duration); yield return null; }
    }
    protected override void OnChargeCancelled()
    {
        if (spinRoutine != null) StopCoroutine(spinRoutine);
        if (spinKey != null && PlayerSlimeVisual.Current != null) PlayerSlimeVisual.Current.ClearMood(spinKey);
        spinKey = null;
        if (enemyMark != null) enemyMark.Close();
    }

    protected override void OnActivate()
    {
        if (spinRoutine != null) StopCoroutine(spinRoutine);
        if (spinKey != null && PlayerSlimeVisual.Current != null) { PlayerSlimeVisual.Current.ClearMood(spinKey); spinKey = null; }
        Vector3 pos = CasterPosition;
        if (IsEnemyCast) { EnemyRally(pos); return; }
        int i = I(currentLevel);
        HoldCooldown(Dur[i]);
        StartCoroutine(PlayerRally(pos, Power[i], Speed[i], Dur[i]));
    }

    IEnumerator PlayerRally(Vector3 pos, float power, float speed, float d)
    {
        PlayerController self = caster is PlayerSkillCaster pc ? pc.Player : null;
        if (self == null) yield break;
        // 結晶が橙に光る → 足元から六芒星が一瞬広がり、輪が 3 重に走る → 小さな揺れ
        PlayerSlimeVisual crystal = PlayerSlimeVisual.Current;
        if (crystal != null) { crystal.FlashCrystal(0.8f); crystal.Swell(0.6f); }
        MagicCircleFx.Spawn(pos, 3.2f, SkillFx.A(color, 0.7f), MagicCircleTextures.Style.Hex, 0.8f, unfold: 0.2f);
        for (int r = 0; r < 3; r++) SkillFx.Burst(pos, 0.5f, 3.6f - r * 0.5f, SkillFx.A(color, 0.8f - r * 0.15f), 0.5f + r * 0.08f, null, "Effect", 11);
        SkillParticles.Burst(pos, color, 30, 5f, 0.6f, 0.14f);
        CameraShake.Shake(0.07f, 0.15f);

        // 効き目（武器の縁取り・火の尾・魂の火の色は SkillStatusVisual が色から出す）
        object key = new object();
        float until = Time.time + d;
        float extended = 0f;
        SkillStatus st = SkillStatus.Of(self);
        st.Keep(key, d, speed: speed, power: power, color: color);

        // 結晶から回っている武器 1 本ずつへ橙の光の筋（0.1 秒おき）。届いた武器は一瞬光る
        if (WeaponSlotManager.Instance != null)
            foreach (WeaponBase w in WeaponSlotManager.Instance.ActiveWeapons)
            {
                if (w == null || !w.gameObject.activeInHierarchy) continue;
                SkillFx.Beam(CasterPosition + Vector3.up * 0.3f, w.transform.position, SkillFx.A(color, 0.95f), 0.25f, 0.18f);
                SkillFx.Burst(w.transform.position, 0.3f, 1f, SkillFx.A(Color.white, 0.8f), 0.2f, SkillFx.Glow, "Effect", 12);
                yield return new WaitForSeconds(0.1f);
            }

        // Lv5 勢い：敵を倒すたびに +0.5 秒（+4 秒まで）。結晶から橙の火花
        System.Action<EnemyController> onKill = null;
        if (currentLevel >= 5)
        {
            onKill = e =>
            {
                if (extended >= momentumCap - 0.001f) return;
                float add = Mathf.Min(momentumPerKill, momentumCap - extended);
                extended += add;
                until += add;
                ExtendEffect(add);
                SkillStatus s = SkillStatus.Find(self);
                if (s != null) s.Keep(key, until - Time.time, speed: speed, power: power, color: color);
                SkillParticles.Burst(CasterPosition + Vector3.up * 0.4f, color, 10, 2.5f, 0.4f, 0.1f, -0.3f);
            };
            EnemyController.AnyDied += onKill;
        }
        while (Time.time < until && CasterAlive) yield return null;
        if (onKill != null) EnemyController.AnyDied -= onKill;
        SkillStatus st2 = SkillStatus.Find(self);
        if (st2 != null) st2.Drop(key);
    }

    // ─── 敵（村長）：周りの仲間が強くなる（§1-10：各敵へ光の筋。縁取り・昇る粒は SkillStatusVisual）───
    void EnemyRally(Vector3 pos)
    {
        if (enemyMark != null) { enemyMark.Close(); enemyMark = null; }
        MagicCircleFx.Spawn(pos, radius * 2f, SkillFx.A(color, 0.7f), MagicCircleTextures.Style.Hex, 0.9f, unfold: 0.25f);
        SkillFx.Burst(pos, 0.5f, radius * 2f, color, 0.6f);
        SkillFx.Burst(pos, 0.3f, radius * 1.4f, SkillFx.A(color, 0.6f), 0.45f);
        SkillParticles.Burst(pos, color, 40, 6f, 0.7f, 0.16f);
        foreach (Component ally in SkillEffects.AlliesIn(caster, pos, radius))
        {
            SkillStatus.Of(ally).Add(enemyDuration, speed: enemySpeed, power: enemyPower, color: color);
            Vector3 ap = SkillEffects.PosOf(ally);
            if (Vector2.Distance(ap, pos) > 0.3f) SkillFx.Beam(pos + Vector3.up * 0.4f, ap + Vector3.up * 0.3f, color, 0.3f, 0.25f);
            SkillParticles.Burst(ap + Vector3.up * 0.3f, color, 12, 2f, 0.5f, 0.12f);
        }
    }

    public override void Describe(List<(string label, string value)> o, SkillLevelData lv, int level)
    {
        int i = I(level);
        o.Add(("攻撃", Mul(Power[i])));
        o.Add(("速さ", Mul(Speed[i])));
        o.Add(("時間", Sec(Dur[i])));
        if (level >= 5) o.Add(("勢い", $"敵を倒すたび +{Sec(momentumPerKill)}（+{Sec(momentumCap)}まで）"));
    }

    public override bool Preview(SkillLevelData lv, int level, float maxHP, out Outcome o)
    {
        o = Neutral;
        int i = I(level);
        o.power = Power[i]; o.speed = Speed[i]; o.duration = Dur[i];
        return true;
    }
}
