using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// ★ 村長：号令（2026-10-22。2026-11-14 作り直し：docs/CHAPTER1_SKILL_REDESIGN.md §4-7）型A「強いが重い」
//   プレイヤー：自分の武器が速く・強くなる。Lv：攻撃 ×1.25/1.3/1.3/1.3/1.35、速さ ×1.25/1.25/1.3/1.3/1.3、8/8/10/10/10 秒、MP 28〜22（2026-12-08 35〜29 から）・CT 24〜23（終わってから）。コスト 12
//   Lv5 勢い：かかっている間に敵を 1 体倒すたび +0.5 秒（+4 秒まで）。範囲（味方）はプレイヤーには無い。受けるダメージ -20% は外した
//   演出：大きな橙の六芒星が縮んで結晶へ（ため 0.6 秒。回転が速まっていく）→ 結晶が橙に光り、六芒星が一瞬広がって輪が 3 重 → 小さな揺れ
//         → 結晶から武器 1 本ずつへ橙の光の筋（0.1 秒おき）。届いた武器は一瞬光り、橙の縁取りと火の尾（§1-10）→ 魂の火は橙 → 勢い：敵を倒すたびに結晶から橙の火花 → 終わると火の尾が消え、水色に戻る
//   ★ 2026-12-14 演出の作り直し（開発者 案 a「剣と太陽の紋章」・「敵のためはもっと長く」）：足元に剣と太陽の紋章（SunCrestFx）が組み上がる
//     太陽の円をペンがなぞる → 光の筋が 1 本ずつカチッと伸びる → 光の剣が真上から落ちて真ん中にどんと突き立つ（放つ瞬間）→ 紋章が燃え上がり、武器（村長は仲間）へ光
//     自分のため 0.6→1.1 秒。村長のため 0.8→1.4 秒（×1.7 で約 2.4 秒）。六芒星はやめた
//   敵（村長・六芒星あり）：腕を振り上げて叫ぶ構え（0.8 秒）。構えの間に届く範囲の円を地面にはっきり出す。かかった仲間は §1-10 の見せ方。効き目は今のまま
public class RallySkill : SkillBase
{
    public override SkillChannel Channels => SkillChannel.Cast | SkillChannel.Buff | SkillChannel.Duration;
    protected override bool StunCancelsWindup => true;

    public override void CollectHighlights(List<Component> into) { AddPlayerWeapons(into); }

    // ★ 2026-12-14 自分は Quiet（ためは剣と太陽の紋章で見せる）。村長は縮んでくる大きな六芒星も出す（開発者「敵だけは復活させて良いかも。範囲の割に演出が小さい」）
    protected override SkillCastFx.Motif CastMotif => IsEnemyCast ? SkillCastFx.Motif.Rally : SkillCastFx.Motif.Quiet;
    protected override float PlayerChargeTime => 1.1f;   // ★ 2026-12-14 0.6 → 1.1（紋章が組み上がる間）
    public override bool PlayerUsesDuration => false;

    protected override EnemyPartsVisual.SkillPose EnemyPose => EnemyPartsVisual.SkillPose.Rally;
    protected override float DefaultEnemyWindup => 1.4f;   // ★ 2026-12-14 0.8 → 1.4（開発者「敵のためはもっと長く」）
    protected override MagicCircleTextures.Style? CastCircle => null;   // ★ 2026-12-14 共通の魔法陣はやめ、剣と太陽の紋章（SunCrestFx）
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
    SunCrestFx crest;
    // ★ 2026-12-27 コードで描く村長：剣を天へ掲げ、足元の石畳の目地に灯が染みていく（JointLightFx）。大きな円・紋章は出さない
    protected override bool BodyOnly => IsEnemyCast && DrawnCaster != null;
    JointLightFx joints; float waitFrom = -1f;
    // 踏み込み・居合の途中では掲げない（終わった所で掲げる）
    protected override bool AIWantsToCast()
    {
        if (!BodyOnly) return true;
        if (caster is EnemySkillCaster ec && ec.Enemy.bossMove != null && ec.Enemy.bossMove.Acting) return false;
        if (StageCinematics.BossBusy || Time.time - StageCinematics.BossDoneAt >= 0f && Time.time - StageCinematics.BossDoneAt < 4f) return false;   // 登場の後、少し歩いてから（登場の「掲げる」と続けて同じ形にならないように）
        Camera cam = Camera.main;   // 掲げた剣が、画面の上の HP の帯に隠れない所まで来てから
        if (cam == null || DrawnCaster.Feet.y + 3.3f < cam.transform.position.y + cam.orthographicSize * 0.82f) { waitFrom = -1f; return true; }
        if (waitFrom < 0f || Time.time - waitFrom > 8f) waitFrom = Time.time;   // 縦の短い画面では、そこまで来ないこともある：2.5 秒待ったら掲げる
        if (Time.time - waitFrom < 2.5f) return false;
        waitFrom = -1f; return true;
    }
    protected override SkillCastFx.Charge BeginChargeFx(float duration)
    {
        if (BodyOnly) { if (joints != null) joints.Close(); joints = JointLightFx.Spawn(DrawnCaster.Feet, radius, duration); return base.BeginChargeFx(duration); }
        SkillCastFx.Charge c = IsEnemyCast ? base.BeginChargeFx(duration) : null;
        if (crest != null) crest.Close();
        crest = SunCrestFx.Spawn(CasterTransform, Vector3.zero, IsEnemyCast ? 3.4f : 3.0f, SkillFx.A(color, 1f), duration);
        SunCrestFx me = crest;
        crest.OnRay = i =>
        {
            if (me == null) return;
            float a = (90f - i * 30f) * Mathf.Deg2Rad;
            Vector3 tip = me.transform.position + new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f) * (IsEnemyCast ? 3.4f : 3.0f) * (i % 2 == 0 ? 0.45f : 0.34f);
            SkillParticles.Burst(tip, SkillFx.A(color, 0.9f), 3, 1f, 0.25f, 0.06f);
            if (!IsEnemyCast && PlayerSlimeVisual.Current != null && i % 3 == 0) PlayerSlimeVisual.Current.Swell(0.25f);
        };
        crest.OnSlam = () =>
        {
            if (me == null) return;
            Vector3 p = me.transform.position;
            StartCoroutine(HitStop(0.07f));
            CameraShake.Shake(0.18f, 0.3f);
            SkillFx.Burst(p, 0.4f, 3.6f, SkillFx.A(Color.white, 0.85f), 0.3f, SkillFx.Glow, "Effect", 4);
            SkillFx.Burst(p, 0.6f, 4f, SkillFx.A(color, 0.9f), 0.45f, null, "Effect", 11);
            SkillParticles.Burst(p, new Color(0.6f, 0.45f, 0.3f, 0.8f), 18, 3f, 0.5f, 0.14f, 0.4f);   // 土ぼこり
            SkillParticles.Burst(p + Vector3.up * 0.3f, Color.Lerp(color, Color.white, 0.4f), 20, 4f, 0.5f, 0.1f);
            if (IsEnemyCast)
            {
                // 村長：剣が突き立った衝撃が、届く範囲いっぱいまで 2 重に走る
                SkillFx.Burst(p, 0.5f, radius * 2f, SkillFx.A(color, 0.85f), 0.5f, null, "Effect", 11);
                SkillFx.Burst(p, 0.4f, radius * 1.6f, SkillFx.A(Color.Lerp(color, Color.white, 0.5f), 0.6f), 0.4f, null, "Effect", 11);
                SkillParticles.Burst(p, color, 30, 6f, 0.6f, 0.14f);
            }
        };
        if (IsEnemyCast) { enemyMark = SkillFx.WarnRing(CasterPosition, radius, SkillFx.A(color, 0.9f), duration, CasterTransform); return c; }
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
        if (joints != null) { joints.Close(); joints = null; if (DrawnCaster != null) ChiefFx.Choke(DrawnCaster); }
        if (enemyMark != null) enemyMark.Close();
        if (crest != null) { SkillBreakFx.Shatter(crest.transform.position, color, 3f); crest.Close(); crest = null; }
    }

    IEnumerator HitStop(float realSeconds)
    {
        object key = new object();
        SlowMotion.Request(key, 0.05f);
        yield return new WaitForSecondsRealtime(realSeconds);
        SlowMotion.Release(key);
    }

    // 紋章が燃え上がり、少し残ってから消える
    IEnumerator FlareAndClose(SunCrestFx c, float stay)
    {
        if (c == null) yield break;
        c.Flare();
        yield return new WaitForSeconds(stay);
        if (c != null) c.Close();
    }

    protected override void OnActivate()
    {
        if (spinRoutine != null) StopCoroutine(spinRoutine);
        if (spinKey != null && PlayerSlimeVisual.Current != null) { PlayerSlimeVisual.Current.ClearMood(spinKey); spinKey = null; }
        Vector3 pos = CasterPosition;
        if (crest != null) { StartCoroutine(FlareAndClose(crest, 1.2f)); crest = null; }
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
        if (joints != null)
        {
            ChiefFx.Call(DrawnCaster); List<Vector3> feet = new List<Vector3>();
            foreach (Component ally in SkillEffects.AlliesIn(caster, pos, radius))
            {
                SkillStatus.Of(ally).Add(enemyDuration, speed: enemySpeed, power: enemyPower, color: color);
                EnemyController who = ally as EnemyController; CodeFigureView v = who != null ? CodeFigureView.For(who) : null; feet.Add(v != null ? v.Feet : SkillEffects.PosOf(ally));
            }
            joints.Run(feet); joints = null; return;
        }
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
