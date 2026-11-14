using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// ★ 狼：遠吠え（2026-10-22。2026-11-14 作り直し：docs/CHAPTER1_SKILL_REDESIGN.md §4-3）自動・型C「強くて軽いがリスクあり」
//   見返り：周りの敵を長くすくませる（ボスは半分）。ひっかかれる距離（0.95）の敵は武器の輪（1.5）まで押すだけ
//   リスク：声の届かない外側（画面の外も）の敵が 3 秒間 1.5 倍の速さで寄ってくる（全レベル同じ）
//   発動：1.6 マス以内に敵が 3 体以上。Lv：すくみ 2.0/2.2/2.2/2.4/2.4 秒、半径 2.2/2.2/2.6/2.6/2.6、MP 15〜11、CT 14〜12。Lv5 は 1.5 秒後にもう一度（すくみ 1.0 秒）
//   プレイヤーの演出：結晶の後ろ上に青白い満月（縁を文字の輪が回る）→ 月が白く光る → 青白い文字の輪が 3 重に広がる → 土ぼこり → 揺れ。
//                     外の輪だけ薄くなりながら画面の外まで広がり続け、外側の敵は目が赤く光って速さの線を引いて寄ってくる
//   敵（狼）：魔法陣なし。座って頭を上げ、胸をふくらませて息を吸う（1.0 秒）→ 空気の輪 → プレイヤーがすくむ（武器がとても遅くなる 1.0 秒）。周りの狼の仲間が 3 秒速くなる（§1-10 の見せ方）
public class HowlSkill : AutoSkillBase
{
    public override SkillChannel Channels => SkillChannel.Cast | SkillChannel.Status | SkillChannel.Auto | SkillChannel.Range | SkillChannel.Duration;
    protected override bool StunCancelsWindup => true;
    protected override bool EnemyUsesCircle => false;

    public override void CollectHighlights(List<Component> into)
    {
        into.AddRange(SkillEffects.OpponentsIn(caster, CasterPosition, PreviewRadius));
    }

    protected override SkillCastFx.Motif CastMotif => SkillCastFx.Motif.Roar;   // 息を吸い込む輪
    protected override float PlayerChargeTime => 0.5f;
    public override bool PlayerUsesRange => false;
    public override bool PlayerUsesDuration => false;

    // ★ 敵が使う時の「ため」とモーション
    protected override EnemyPartsVisual.SkillPose EnemyPose => EnemyPartsVisual.SkillPose.Howl;
    protected override float DefaultEnemyWindup => 1.0f;
    protected override MagicCircleTextures.Style? CastCircle => MagicCircleTextures.Style.Rune;
    protected override Color SkillColor => color;

    [Header("=== 遠吠え ===")]
    [Tooltip("発動：この距離に敵が triggerCount 体以上")]
    public float triggerRange = 1.6f;
    public int triggerCount = 3;
    [Tooltip("押す：この距離より近い敵を pushTo まで押す")]
    public float pushFrom = 0.95f;
    public float pushTo = 1.5f;
    [Tooltip("リスク：外側の敵が速くなる倍率と秒数")]
    public float outerSpeed = 1.5f;
    public float outerSeconds = 3f;
    [Tooltip("敵（狼）：プレイヤーがすくむ秒数、仲間が速くなる倍率・秒数・範囲")]
    public float enemyStun = 1f;
    public float enemyAllySpeed = 1.5f;
    public float enemyAllySeconds = 3f;
    public float enemyAllyRadius = 3f;
    public Color color = new Color(0.65f, 0.75f, 1f, 0.8f);
    // 以前の値（Prefab に残っていても使わない）
    [HideInInspector] public float radius = 4f;
    [HideInInspector] public float stunDuration = 2f;
    [HideInInspector] public float push = 2.5f;

    static readonly float[] StunSec = { 2.0f, 2.2f, 2.2f, 2.4f, 2.4f };
    static readonly float[] Radius = { 2.2f, 2.2f, 2.6f, 2.6f, 2.6f };
    static int I(int level) => Mathf.Clamp(level, 1, 5) - 1;
    float RadiusNow => Radius[I(currentLevel)] * (IsEnemyCast ? 1f : Engrave.RangeMul);

    // ★ 発動の条件：1.6 以内に 3 体以上（敵が使う時はプレイヤーが届く所にいる時）
    protected override bool CheckCondition()
    {
        if (IsEnemyCast) return AIWantsToCast();
        return SkillEffects.OpponentsIn(caster, CasterPosition, AutoNear(triggerRange)).Count >= triggerCount;
    }
    protected override bool AIWantsToCast() => NearestOpponent(RadiusNow) != null;

    public override float PreviewRadius => RadiusNow;

    // ─── ため（プレイヤー）：結晶の後ろ上に青白い満月（縁を文字の輪が回る）───
    SpriteRenderer moon, moonRing;
    Coroutine moonFx;
    MagicCircleFx enemyRange;
    SkillRangeMark enemyMark;
    protected override SkillCastFx.Charge BeginChargeFx(float duration)
    {
        SkillCastFx.Charge c = base.BeginChargeFx(duration);
        if (IsEnemyCast)
        {
            // 仲間を強くする範囲の円を地面にはっきり（§1-10）。★ 2026-11-14 吠え終わるまで立ち止まる（前と同じ）
            enemyMark = SkillFx.GroundRing(CasterPosition, enemyAllyRadius, SkillFx.A(color, 0.9f), duration + 0.4f, CasterTransform);
            if (caster is EnemySkillCaster ec && ec.Enemy != null) ec.Enemy.PauseMovement(duration + 0.9f);
            return c;
        }
        ClearMoon();
        moon = SkillFx.Make("Moon", SkillFx.Glow, CasterPosition, 0.1f, SkillFx.A(Color.Lerp(color, Color.white, 0.6f), 0f), "Effect", 3);
        moonRing = SkillFx.Make("MoonRing", MagicCircleTextures.Get(MagicCircleTextures.Style.Rune, MagicCircleTextures.Layer.Outer), CasterPosition, 0.1f, SkillFx.A(color, 0f), "Effect", 4);
        moonFx = StartCoroutine(MoonRise(duration));
        return c;
    }
    protected override void OnChargeCancelled() { ClearMoon(); if (enemyMark != null) enemyMark.Close(); }
    void ClearMoon()
    {
        if (moonFx != null) { StopCoroutine(moonFx); moonFx = null; }
        if (moon != null) Destroy(moon.gameObject);
        if (moonRing != null) Destroy(moonRing.gameObject);
        moon = null; moonRing = null;
    }
    Vector3 MoonPos => CasterPosition + new Vector3(0.35f, 1.35f, 0f);
    IEnumerator MoonRise(float duration)
    {
        for (float t = 0f; ; t += Time.deltaTime)
        {
            float k = Mathf.Clamp01(t / Mathf.Max(0.1f, duration));
            if (moon == null) yield break;
            moon.transform.position = MoonPos;
            moonRing.transform.position = MoonPos;
            SkillFx.SetDiameter(moon, 0.9f * (0.3f + 0.7f * k));
            SkillFx.SetDiameter(moonRing, 1.15f * (0.3f + 0.7f * k));
            moon.color = SkillFx.A(Color.Lerp(color, Color.white, 0.6f), 0.45f * k);
            moonRing.color = SkillFx.A(color, 0.8f * k);
            moonRing.transform.localRotation = Quaternion.Euler(0f, 0f, t * 70f);
            yield return null;
        }
    }

    protected override void OnActivate()
    {
        if (IsEnemyCast) { StartCoroutine(EnemyHowl()); return; }
        float d = StunSec[I(currentLevel)];
        StartCoroutine(PlayerHowl(d, 3, true));
    }

    // 月が白く光る → 文字の輪が 3 重に広がる → 土ぼこり → 揺れ。輪に触れた敵はすくむ（＋小さな月の印）、外側の敵は速くなる
    IEnumerator PlayerHowl(float stun, int rings, bool first)
    {
        Vector3 pos = CasterPosition;
        float r = RadiusNow;
        if (moon != null)
        {
            SkillFx.Burst(moon.transform.position, 0.9f, 2.2f, SkillFx.A(Color.white, 0.9f), 0.25f, SkillFx.Glow, "Effect", 5);
            if (first) StartCoroutine(MoonFade());
        }
        StartCoroutine(RuneWaves(pos, r, rings));
        SkillParticles.Burst(pos + Vector3.down * 0.2f, new Color(0.8f, 0.75f, 0.65f, 0.7f), 30, 6f, 0.6f, 0.2f);
        CameraShake.Shake(first ? 0.14f : 0.08f, 0.25f);
        if (PlayerSlimeVisual.Current != null) PlayerSlimeVisual.Current.Swell(0.8f);

        // 届く中：すくむ。近すぎる敵は武器の輪まで押す
        foreach (Component t in SkillEffects.OpponentsIn(caster, pos, r))
        {
            Vector3 tp = SkillEffects.PosOf(t);
            SkillEffects.Stun(caster, t, stun);
            float dist = Vector2.Distance(pos, tp);
            if (dist < pushFrom) SkillEffects.Push(t, tp - pos, Mathf.Clamp((pushTo - dist) * 2.5f, 0.5f, 1.6f));
            SkillParticles.Burst(tp + Vector3.up * 0.5f, color, 8, 2f, 0.5f, 0.12f);
            StartCoroutine(MoonMark(t, stun));
        }
        if (!first) yield break;
        // リスク：外側（画面の外も）の敵が速くなる。目が赤く光り、速さの線
        foreach (Component t in SkillEffects.OpponentsIn(caster, pos, 30f))
        {
            if (Vector2.Distance(pos, SkillEffects.PosOf(t)) <= r) continue;
            if (!(t is EnemyController e)) continue;
            SkillStatus.Of(e).Add(outerSeconds, speed: outerSpeed, color: new Color(1f, 0.25f, 0.2f, 1f));
            EnemyVisualController v = e.GetComponent<EnemyVisualController>();
            if (v != null) v.SetEyeColor(new Color(1f, 0.15f, 0.1f, 1f), outerSeconds);
            StartCoroutine(SpeedLines(e, outerSeconds));
        }
        if (currentLevel >= 5)
        {
            yield return new WaitForSeconds(1.5f);
            if (!CasterAlive) yield break;
            // 月がもう一度光り、輪 2 重の小さな遠吠え（すくみ 1.0 秒）
            if (moon != null) { moon.color = SkillFx.A(Color.white, 0.6f); SkillFx.Burst(MoonPos, 0.6f, 1.6f, SkillFx.A(Color.white, 0.8f), 0.2f, SkillFx.Glow, "Effect", 5); }
            yield return PlayerHowl(1f, 2, false);
        }
    }

    IEnumerator MoonFade()
    {
        float wait = currentLevel >= 5 ? 2.2f : 0.7f;
        for (float t = 0f; t < wait; t += Time.deltaTime)
        {
            if (moon == null) yield break;
            moon.transform.position = MoonPos; moonRing.transform.position = MoonPos;
            moonRing.transform.localRotation = Quaternion.Euler(0f, 0f, Time.time * 70f);
            float a = t < wait - 0.6f ? 1f : (wait - t) / 0.6f;
            moon.color = SkillFx.A(Color.Lerp(color, Color.white, 0.6f), 0.45f * a);
            moonRing.color = SkillFx.A(color, 0.8f * a);
            yield return null;
        }
        ClearMoon();
    }

    // 青白い文字の輪が 0.08 秒おきに速く広がって消える（風の筋）。いちばん外の輪だけ薄くなりながら画面の外まで
    //   ★ 2026-11-14 輪が何重にも残って見にくかったので、数を減らし（文字の輪 2 つまで。白い輪は無し）、広がりを速く・消えるのを早く
    IEnumerator RuneWaves(Vector3 pos, float r, int rings)
    {
        Sprite rune = MagicCircleTextures.Get(MagicCircleTextures.Style.Rune, MagicCircleTextures.Layer.Outer);
        int n = Mathf.Min(rings, 2);
        for (int i = 0; i < n; i++)
        {
            SkillFx.Burst(pos, 0.5f, r * 2f * (1f - i * 0.15f), SkillFx.A(color, 0.85f - i * 0.2f), 0.28f, rune, "Effect", 11);
            if (i == 0) SkillFx.Burst(pos, r * 2f, 12f, SkillFx.A(color, 0.3f), 0.6f, rune, "Effect", 9);   // 外まで広がる薄い輪
            yield return new WaitForSeconds(0.08f);
        }
    }

    // すくんだ敵の頭の上に小さな青白い月の印（すくんでいる間）
    IEnumerator MoonMark(Component t, float d)
    {
        if (t == null) yield break;
        SpriteRenderer m = SkillFx.Make("MoonMark", SkillFx.Glow, SkillEffects.PosOf(t), 0.22f, SkillFx.A(Color.Lerp(color, Color.white, 0.5f), 0.8f), "Effect", 12);
        float head = 0.75f;
        Collider2D col = t.GetComponent<Collider2D>();
        if (col != null) head = col.bounds.max.y - t.transform.position.y + 0.55f;
        for (float k = 0f; k < d && t != null; k += Time.deltaTime)
        {
            m.transform.position = t.transform.position + new Vector3(-0.3f, head + 0.04f * Mathf.Sin(k * 4f), 0f);
            m.color = SkillFx.A(Color.Lerp(color, Color.white, 0.5f), 0.8f * Mathf.Clamp01((d - k) / 0.3f));
            yield return null;
        }
        if (m != null) Destroy(m.gameObject);
    }

    // 速くなった敵の後ろに速さの線（絵の写しを短く残す）
    IEnumerator SpeedLines(EnemyController e, float d)
    {
        EnemyVisualController v = e != null ? e.GetComponent<EnemyVisualController>() : null;
        SpriteRenderer body = v != null ? v.MainBody : (e != null ? e.GetComponentInChildren<SpriteRenderer>() : null);
        Vector3 last = e != null ? e.transform.position : Vector3.zero;
        for (float k = 0f; k < d && e != null && !e.IsDeadNow; k += 0.08f)
        {
            if (body != null && (e.transform.position - last).sqrMagnitude > 0.0004f && SkillEffects.OnScreen(e.transform.position, 0.1f))
                SkillFx.Afterimage(body, 0.3f, 0.18f, new Color(1f, 0.45f, 0.4f, 1f));
            last = e.transform.position;
            yield return new WaitForSeconds(0.08f);
        }
    }

    // ─── 敵（狼）：空気の輪 → プレイヤーがすくむ（武器がとても遅くなる）。周りの狼の仲間が速くなる ───
    IEnumerator EnemyHowl()
    {
        EnemyController self = caster is EnemySkillCaster ec ? ec.Enemy : null;
        if (self == null) yield break;
        Vector3 pos = CasterPosition;
        float r = RadiusNow;
        if (enemyMark != null) { enemyMark.Close(); enemyMark = null; }
        // 立ち止まって頭を上げ、吠える（0.6 秒）。輪は 2 つ、速く広がって消える
        self.PauseMovement(0.8f);
        EnemyPartsVisual parts = self.GetComponent<EnemyPartsVisual>();
        if (parts != null) parts.PlaySkillPose(EnemyPartsVisual.SkillPose.Howl, 0.6f, pos + Vector3.up * 3f);
        for (int i = 0; i < 2; i++)
        {
            SkillFx.Burst(pos, 0.4f, r * 2f * (1f - i * 0.15f), SkillFx.A(color, 0.8f - i * 0.2f), 0.3f, null, "Effect", 11);
            yield return new WaitForSeconds(0.08f);
        }
        SkillParticles.Burst(pos, new Color(0.8f, 0.75f, 0.65f, 0.7f), 24, 5f, 0.5f, 0.18f);
        CameraShake.Shake(0.08f, 0.2f);
        foreach (Component t in SkillEffects.OpponentsIn(caster, pos, r))
        {
            SkillEffects.Stun(caster, t, enemyStun);   // プレイヤー：武器の攻撃がとても遅くなる
            SkillParticles.Burst(SkillEffects.PosOf(t) + Vector3.up * 0.5f, color, 8, 2f, 0.5f, 0.12f);
        }
        // 仲間が速くなる（§1-10：使い手から各敵へ光の筋。かかった敵は縁取りと昇る粒＝SkillStatusVisual）
        foreach (Component ally in SkillEffects.AlliesIn(caster, pos, enemyAllyRadius))
        {
            if (ally == self) continue;
            Vector3 ap = SkillEffects.PosOf(ally);
            SkillStatus.Of(ally).Add(enemyAllySeconds, speed: enemyAllySpeed, color: color);
            SkillFx.Beam(pos + Vector3.up * 0.4f, ap + Vector3.up * 0.3f, color, 0.3f, 0.2f);
        }
    }

    public override void Describe(List<(string label, string value)> o, SkillLevelData lv, int level)
    {
        int i = I(level);
        o.Add(("出る時", $"{triggerRange:0.#}以内に敵が{triggerCount}体以上"));
        o.Add(("すくむ", $"{Sec(StunSec[i])}（ボス半分）・半径{Radius[i]:0.#}"));
        o.Add(("押す", $"{pushFrom:0.##}より近い敵を{pushTo:0.#}まで"));
        o.Add(("リスク", $"外の敵が{Sec(outerSeconds)}・{Mul(outerSpeed)}の速さで寄る"));
        if (level >= 5) o.Add(("Lv5", "1.5秒後にもう一度（すくみ1秒）"));
    }
}
