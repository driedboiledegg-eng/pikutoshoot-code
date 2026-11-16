using System.Collections.Generic;
using UnityEngine;

// ★ 3章：岩の鱗（岩とかげ。旧名：樹皮の構え。2026-11-16 作り直し：docs/CHAPTER3_SKILL_REDESIGN.md §7）常時・型B「弾に強い岩の鱗」
//   遠距離の弾（魔法の弾も）から受けるダメージが減る。Lv3 から、何秒かに 1 回、弾を丸ごと弾く（弾は砕けて消えるだけ。返さない）。
//   近接とスキルには効かない（鉄壁は近接だけ・岩の鱗は弾だけ）。
//   Lv：弾から受けるダメージ ×0.85/0.8/0.8/0.75/0.75、鱗の弾き Lv3〜4＝6 秒に 1 回、Lv5＝4 秒に 1 回
//   演出：結晶の面にうすい岩の鱗。ときどき 1 枚が鈍く光る → 弾が当たると、その側の鱗が茶色く光って石の音
//         → 鱗の弾き：その側の宙に鱗の形の文字の輪が開き、弾を砂に砕く。使える時だけ、結晶の横に小さな鱗の印
//   敵（岩とかげ・魔法陣なし）：体の鱗がごつごつ光る。プレイヤーの遠距離の弾は ×0.7。6 秒に 1 回、弾を丸ごと弾く（体がぎらっと光る）
//   今までの「何にでも −8%・はじかれない」はやめた
public class RockScaleSkill : SkillBase
{
    public override bool IsPassive => true;
    public override SkillChannel Channels => SkillChannel.Buff;

    [Header("=== 岩の鱗 ===")]
    [Tooltip("敵（岩とかげ）：プレイヤーの弾から受けるダメージの倍率と、丸ごと弾く間隔（秒）")]
    public float enemyTaken = 0.7f;
    public float enemyDeflectEvery = 6f;
    public Color color = new Color(0.72f, 0.52f, 0.32f, 0.9f);

    static readonly float[] Taken = { 0.85f, 0.8f, 0.8f, 0.75f, 0.75f };
    static readonly float[] DeflectEvery = { 0f, 0f, 6f, 6f, 4f };
    static int I(int level) => Mathf.Clamp(level, 1, 5) - 1;

    Component Self => caster is EnemySkillCaster ec ? (Component)ec.Enemy : caster is PlayerSkillCaster pc ? pc.Player : null;
    float TakenMul => IsEnemyCast ? enemyTaken : Taken[I(currentLevel)];
    float Every => IsEnemyCast ? enemyDeflectEvery : DeflectEvery[I(currentLevel)];

    SkillStatus st;
    SkillStatus.IncomingFilter filter;
    float readyAt;                 // 次の弾きが使える時刻
    bool wasReady;

    // 結晶の面の鱗（プレイヤーだけ）と、弾きの印
    static readonly Vector2[] ScaleSpots = { new Vector2(-0.1f, 0.58f), new Vector2(0.1f, 0.5f), new Vector2(-0.07f, 0.36f), new Vector2(0.09f, 0.3f), new Vector2(0f, 0.44f) };
    SpriteRenderer[] scales;
    float[] shine;
    SpriteRenderer mark;
    float nextShine;

    protected override void OnActivate() { }

    protected override void Update()
    {
        base.Update();
        Component self = Self;
        if (self == null || !CasterAlive) { Show(false); return; }
        if (st == null)
        {
            st = SkillStatus.Of(self);
            filter = Guard;
            st.AddFilter(filter);
            readyAt = Time.time + Every;
        }
        bool ready = Every > 0f && Time.time >= readyAt;
        if (IsEnemyCast)
        {
            // 体の鱗が、ときどき岩のようにごつごつ光る
            if (Time.time >= nextShine)
            {
                nextShine = Time.time + Random.Range(0.8f, 1.6f);
                Vector3 p = CasterPosition + new Vector3(Random.Range(-0.3f, 0.3f), Random.Range(0.15f, 0.5f), 0f);
                SkillFx.Burst(p, 0.22f, 0.05f, SkillFx.A(ready ? Color.white : color, ready ? 0.75f : 0.55f), 0.35f, SkillFx.Square, "Effect", 9);
            }
            return;
        }
        if (scales == null) MakeScales();
        Show(true);
        Vector3 c = CasterPosition;
        PlayerSlimeVisual crystal = PlayerSlimeVisual.Current;
        Vector3 off = crystal != null ? new Vector3(crystal.Sway, crystal.Lift, 0f) : Vector3.zero;
        if (Time.time >= nextShine)
        {
            nextShine = Time.time + Random.Range(1.2f, 2.4f);
            shine[Random.Range(0, scales.Length)] = 1f;
        }
        for (int i = 0; i < scales.Length; i++)
        {
            shine[i] = Mathf.MoveTowards(shine[i], 0f, Time.deltaTime * 2.2f);
            scales[i].transform.position = c + off + (Vector3)ScaleSpots[i];
            scales[i].color = Color.Lerp(SkillFx.A(color, 0.22f), new Color(0.95f, 0.8f, 0.55f, 0.85f), shine[i]);
        }
        // 弾きが使える時だけ、結晶の横に小さな鱗の印
        mark.enabled = ready;
        mark.transform.position = c + new Vector3(0.42f, 0.62f + 0.02f * Mathf.Sin(Time.time * 2.5f), 0f);
        if (ready && !wasReady) SkillFx.Burst(mark.transform.position, 0.1f, 0.4f, SkillFx.A(Color.white, 0.8f), 0.2f, SkillFx.Glow, "Effect", 13);
        wasReady = ready;
    }

    void MakeScales()
    {
        Vector3 c = CasterPosition;
        scales = new SpriteRenderer[ScaleSpots.Length];
        shine = new float[ScaleSpots.Length];
        for (int i = 0; i < scales.Length; i++)
        {
            scales[i] = SkillFx.Make("RockScale", SkillFx.Square, c, 0.085f, SkillFx.A(color, 0.22f), "Player", 3);
            scales[i].transform.rotation = Quaternion.Euler(0f, 0f, 45f);     // ひし形の鱗
        }
        mark = SkillFx.Make("RockScaleMark", SkillFx.Square, c, 0.11f, new Color(0.9f, 0.72f, 0.45f, 0.95f), "Effect", 12);
        mark.transform.rotation = Quaternion.Euler(0f, 0f, 45f);
        mark.enabled = false;
    }

    void Show(bool on)
    {
        if (scales != null) foreach (SpriteRenderer s in scales) if (s != null) s.enabled = on;
        if (!on && mark != null) mark.enabled = false;
    }

    // 弾だけ：減らす／丸ごと弾く
    float Guard(float damage, bool pierce)
    {
        if (pierce || damage <= 0f || !CasterAlive) return damage;
        if (HitContext.kind != HitContext.Kind.Projectile) return damage;   // 近接とスキルには効かない
        Vector3 pos = CasterPosition + Vector3.up * (IsEnemyCast ? 0.35f : 0.45f);
        Component by = HitContext.attacker;
        Vector2 dir = by != null ? (Vector2)(by.transform.position - CasterPosition) : Vector2.down;
        dir = dir.sqrMagnitude > 0.0001f ? dir.normalized : Vector2.down;
        Vector3 side = pos + (Vector3)(dir * (IsEnemyCast ? 0.4f : 0.3f));

        if (Every > 0f && Time.time >= readyAt)
        {
            // 鱗の弾き：弾を丸ごと砂に砕く
            readyAt = Time.time + Every;
            if (IsEnemyCast)
            {
                SkillFx.Burst(pos, 0.3f, 1.5f, new Color(1f, 0.97f, 0.85f, 0.95f), 0.22f, SkillFx.Glow, "Effect", 12);   // 体がぎらっと光る
                SkillFx.Burst(side, 0.2f, 0.9f, SkillFx.A(color, 0.9f), 0.2f, SkillFx.Ring, "Effect", 12);
            }
            else
            {
                Vector3 at = pos + (Vector3)(dir * 0.55f);
                SpriteRenderer rune = SkillFx.Make("RockScaleRune", MagicCircleTextures.Get(MagicCircleTextures.Style.Hex, MagicCircleTextures.Layer.Outer), at, 0.2f, new Color(0.95f, 0.8f, 0.55f, 0.95f), "Effect", 13);
                rune.transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg);
                rune.transform.localScale = new Vector3(rune.transform.localScale.x * 0.45f, rune.transform.localScale.y, 1f);   // 弾に向いた鱗の形
                StartCoroutine(Open(rune, 0.9f));
                SkillFx.Burst(at, 0.15f, 0.8f, SkillFx.A(Color.white, 0.8f), 0.15f, SkillFx.Glow, "Effect", 12);
                if (shine != null) for (int i = 0; i < shine.Length; i++) shine[i] = 1f;
                CameraShake.Shake(0.04f, 0.1f);
            }
            SkillParticles.Burst(side, new Color(0.85f, 0.72f, 0.5f, 0.95f), 16, 2.2f, 0.5f, 0.08f, 2.5f);   // 砂
            Sound.PlayFirst("rock_scale_deflect", Sound.Block, 0.8f);
            return 0f;
        }

        // 弾が当たる：その側の鱗が茶色く光り、弾は砕けて小さくなる
        SkillFx.Burst(side, 0.3f, 0.08f, SkillFx.A(color, 0.85f), 0.2f, SkillFx.Square, "Effect", 12);
        SkillParticles.Burst(side, SkillFx.A(color, 0.9f), 5, 1.4f, 0.35f, 0.07f, 2f);
        if (shine != null)
        {
            int best = 0; float bestDot = -99f;
            for (int i = 0; i < ScaleSpots.Length; i++)
            {
                float d = Vector2.Dot(ScaleSpots[i] - new Vector2(0f, 0.45f), dir);
                if (d > bestDot) { bestDot = d; best = i; }
            }
            shine[best] = 1f;
        }
        Sound.PlayFirst("rock_scale_hit", Sound.BulletFall, 0.5f, null, 0.08f);
        return damage * TakenMul;
    }

    System.Collections.IEnumerator Open(SpriteRenderer sr, float size)
    {
        float t = 0f;
        Vector3 baseScale = sr.transform.localScale;
        float unit = size / 0.2f;
        Color c0 = sr.color;
        while (t < 0.3f && sr != null)
        {
            t += Time.deltaTime;
            float k = t / 0.3f;
            float grow = Mathf.Lerp(0.3f, 1f, 1f - (1f - Mathf.Min(1f, k * 3f)) * (1f - Mathf.Min(1f, k * 3f)));
            sr.transform.localScale = baseScale * unit * grow;
            sr.color = SkillFx.A(c0, c0.a * (1f - Mathf.Clamp01((k - 0.4f) / 0.6f)));
            yield return null;
        }
        if (sr != null) Destroy(sr.gameObject);
    }

    protected override void OnDestroy()
    {
        base.OnDestroy();
        if (st != null && filter != null) st.RemoveFilter(filter);
        if (scales != null) foreach (SpriteRenderer s in scales) if (s != null) Destroy(s.gameObject);
        if (mark != null) Destroy(mark.gameObject);
    }

    public override void Describe(List<(string label, string value)> o, SkillLevelData lv, int level)
    {
        int i = I(level);
        o.Add(("弾から受けるダメージ", Mul(Taken[i])));
        if (DeflectEvery[i] > 0f) o.Add(("鱗の弾き", $"{Sec(DeflectEvery[i])}に 1 回、弾を丸ごと弾く"));
        o.Add(("効かない物", "近接とスキル"));
    }
}
