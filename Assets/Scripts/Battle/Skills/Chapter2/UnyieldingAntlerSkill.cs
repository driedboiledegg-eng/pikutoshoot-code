using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// ★ 2章：不倒の角（大鹿。2026-11-14 作り直し：docs/CHAPTER2_SKILL_REDESIGN.md §7）常時・型C「倒れずに起き上がる」
//   倒れるダメージを受けても HP 1 で踏みとどまり、無敵の間に結晶が組み直されて、起き上がる時に回復する。
//   Lv：無敵 4/4.5/4.5/4.5/4.5 秒、起き上がる時の回復 15/15/15/20/20%、回数 1（Lv5 2 回）。Lv3 起き上がりざまに角の光で周りの敵を武器の輪の外へ押しのける。コスト 10
//   演出：使えるうちは結晶のてっぺんに小さな金色の角の光がきらめく → 倒れる一撃で時間 0.3 倍（0.4 秒）、結晶に大きなひびが走ってかけらが浮き上がる → 結晶の後ろに大きな金色の角の光、足元に金色の文字の輪、魂の火が金色がかった白
//         → 無敵の間：かけらがゆっくり元の場所へ戻る（残り時間が分かる）。金の膜に包まれ、当たった攻撃は弾ける → かけらがはまって結晶が光る → 回復 → 水色に。Lv3 は角の光が横に払われて敵が押しのけられる
//   敵（大鹿・魔法陣なし）：倒れる一撃で膝をつきかけて踏みとどまる。角が光り、鼻から白い息（4 秒無敵）→ 起き上がって最大 HP の 15% 回復
public class UnyieldingAntlerSkill : SkillBase
{
    public override SkillChannel Channels => SkillChannel.Buff | SkillChannel.Heal | (currentLevel >= 3 ? SkillChannel.Status : SkillChannel.None);
    public override bool IsPassive => true;
    protected override MagicCircleTextures.Style? CastCircle => MagicCircleTextures.Style.Rune;
    protected override Color SkillColor => color;

    [Header("=== 不倒の角 ===")]
    [Tooltip("Lv3：起き上がる時に押しのける半径（武器の輪の外へ）")]
    public float pushRadius = 2.0f;
    public float pushTo = 1.6f;
    [Tooltip("敵（大鹿）：無敵の秒数と回復")]
    public float enemyInvincible = 4f;
    public float enemyHeal = 0.15f;
    public Color color = new Color(1f, 0.88f, 0.4f, 0.9f);

    static readonly float[] Inv = { 4f, 4.5f, 4.5f, 4.5f, 4.5f };
    static readonly float[] HealR = { 0.15f, 0.15f, 0.15f, 0.2f, 0.2f };
    static int I(int level) => Mathf.Clamp(level, 1, 5) - 1;
    int Uses => currentLevel >= 5 ? 2 : 1;

    Component Self => caster is EnemySkillCaster ec ? (Component)ec.Enemy : caster is PlayerSkillCaster pc ? pc.Player : null;
    SkillStatus st;
    int left = -1;
    bool armed;
    SpriteRenderer antlerMark;
    System.Action handler;

    protected override void Update()
    {
        base.Update();
        if (!CasterAlive) return;
        Component self = Self;
        if (self == null) return;
        if (left < 0) left = Uses;
        if (st == null) st = SkillStatus.Of(self);
        if (!armed && left > 0)
        {
            armed = true;
            st.ArmLastStand(IsEnemyCast ? enemyInvincible : Inv[I(currentLevel)]);
            handler = () => { armed = false; left--; StartCoroutine(IsEnemyCast ? EnemyStand(self as EnemyController) : PlayerStand(self as PlayerController)); };
            st.OnLastStand += handler;
        }
        // 残っている印：結晶のてっぺんに小さな金色の角の形の光（ときどききらめく）
        if (!IsEnemyCast)
        {
            bool show = left > 0 && armed && !st.Invincible;
            if (show && antlerMark == null) antlerMark = SkillFx.Make("AntlerMark", MagicCircleTextures.Get(MagicCircleTextures.Style.Beast, MagicCircleTextures.Layer.Core), CasterPosition, 0.22f, SkillFx.A(color, 0.8f), "Effect", 12);
            if (antlerMark != null)
            {
                if (!show) { Destroy(antlerMark.gameObject); antlerMark = null; }
                else
                {
                    antlerMark.transform.position = CasterPosition + new Vector3(0f, 1.0f + 0.03f * Mathf.Sin(Time.time * 3f), 0f);
                    float tw = Mathf.PerlinNoise(Time.time * 1.3f, 0.5f) > 0.75f ? 1f : 0.5f;
                    antlerMark.color = SkillFx.A(color, tw * 0.9f);
                    SkillFx.SetDiameter(antlerMark, 0.22f + (tw > 0.9f ? 0.06f : 0f));
                }
            }
        }
    }

    // 倒れる一撃 → ゆっくり → ひびとかけら → 角の光 → 無敵の間にかけらが戻る → 回復
    IEnumerator PlayerStand(PlayerController p)
    {
        if (p == null) yield break;
        float inv = Inv[I(currentLevel)];
        PlayerSlimeVisual crystal = PlayerSlimeVisual.Current;
        object key = new object();
        PlayerSlimeVisual.Mood mood = new PlayerSlimeVisual.Mood { cracks = 1f, cracksColor = new Color(1f, 0.9f, 0.5f), spinMul = 0f, flame = new Color(1f, 0.95f, 0.7f), flameBlend = 0.7f };
        if (crystal != null) crystal.SetMood(key, mood);
        SlowMotion.Request(key, 0.3f);
        Vector3 pos = CasterPosition;
        // かけら：結晶の絵の写しが浮き上がって砕けかける
        List<SpriteRenderer> shards = new List<SpriteRenderer>();
        List<Vector3> offs = new List<Vector3>();
        SpriteRenderer body = crystal != null ? crystal.BodyRenderer : null;
        for (int i = 0; i < 5; i++)
        {
            SpriteRenderer sh = body != null ? SkillFx.Afterimage(body, 0.9f, inv + 1f, Color.white, 2) : null;
            if (sh == null) continue;
            sh.transform.localScale = body.transform.lossyScale * 0.3f;
            shards.Add(sh);
            offs.Add(new Vector3(Random.Range(-0.5f, 0.5f), Random.Range(0.3f, 0.9f), 0f));
        }
        float real = 0f;
        while (real < 0.4f)
        {
            real += Time.unscaledDeltaTime;
            float k = real / 0.4f;
            for (int i = 0; i < shards.Count; i++) if (shards[i] != null) shards[i].transform.position = pos + offs[i] * k;
            yield return null;
        }
        SlowMotion.Release(key);
        // 大きな金色の角の光（結晶の後ろに 2 本の弧）、足元に金色の文字の輪、揺れ
        MagicCircleFx.Spawn(pos, 2.0f, SkillFx.A(color, 0.85f), MagicCircleTextures.Style.Rune, inv + 0.5f, CasterTransform, unfold: 0.3f);
        List<SpriteRenderer> antlers = new List<SpriteRenderer>();
        for (int side = -1; side <= 1; side += 2)
            for (int seg = 0; seg < 4; seg++)
            {
                SpriteRenderer a = SkillFx.Make("AntlerLight", SkillFx.Glow, pos, 0.1f, SkillFx.A(color, 0f), "Player", -1);
                antlers.Add(a);
            }
        SkillFx.Burst(pos + Vector3.up * 0.3f, 0.5f, 3f, SkillFx.A(color, 0.9f), 0.45f, null, "Effect", 11);
        CameraShake.Shake(0.15f, 0.3f);
        SkillParticles.Burst(pos + Vector3.up * 0.4f, color, 30, 4f, 0.7f, 0.14f);
        // 無敵の間：かけらが戻る。角の光は後ろで揺れる。膜（SkillStatusVisual の無敵の輪）に当たると弾ける
        float t0 = Time.time;
        while (Time.time - t0 < inv && CasterAlive)
        {
            float k = (Time.time - t0) / inv;
            pos = CasterPosition;
            for (int i = 0; i < shards.Count; i++)
                if (shards[i] != null) shards[i].transform.position = pos + offs[i] * (1f - k) + new Vector3(Mathf.Sin(Time.time * 4f + i) * 0.03f, 0f, 0f) * (1f - k);
            for (int i = 0; i < antlers.Count; i++)
            {
                SpriteRenderer a = antlers[i];
                if (a == null) continue;
                int side = i < 4 ? -1 : 1; int seg = i % 4;
                float ang = (60f + seg * 18f) * Mathf.Deg2Rad;
                float r = 0.5f + seg * 0.28f;
                Vector3 pp = pos + new Vector3(side * Mathf.Cos(ang) * r, 0.5f + Mathf.Sin(ang) * r * 0.9f, 0f);
                a.transform.position = pp;
                a.transform.rotation = Quaternion.Euler(0f, 0f, side * (ang * Mathf.Rad2Deg + 90f));
                float native = a.sprite.bounds.size.x;
                float grow = Mathf.Clamp01((Time.time - t0) * 3f - seg * 0.4f);
                a.transform.localScale = new Vector3(0.09f / native, 0.34f * grow / native + 0.001f, 1f);
                a.color = SkillFx.A(Color.Lerp(color, Color.white, 0.3f + 0.2f * Mathf.Sin(Time.time * 6f + seg)), 0.85f * grow * (k > 0.85f ? (1f - k) / 0.15f : 1f));
            }
            mood.cracks = 1f - k;
            yield return null;
        }
        foreach (SpriteRenderer sh in shards) if (sh != null) Destroy(sh.gameObject);
        foreach (SpriteRenderer a in antlers) if (a != null) Destroy(a.gameObject);
        if (crystal != null) { crystal.ClearMood(key); crystal.FlashCrystal(1f); crystal.Swell(0.8f); }
        if (!CasterAlive) yield break;
        // かけらがはまって結晶が光る → 回復。Lv3 は角の光が横に払われて敵が押しのけられる
        pos = CasterPosition;
        SkillEffects.Heal(caster, p, p.MaxHP * HealR[I(currentLevel)] * Engrave.HealMul);
        SkillFx.Burst(pos + Vector3.up * 0.3f, 0.4f, 2.2f, SkillFx.A(Color.white, 0.8f), 0.3f, SkillFx.Glow, "Effect", 12);
        if (currentLevel >= 3)
        {
            SkillFx.Beam(pos + new Vector3(-pushRadius, 0.4f, 0f), pos + new Vector3(pushRadius, 0.4f, 0f), SkillFx.A(color, 0.9f), 0.3f, 0.3f);
            foreach (Component c in SkillEffects.OpponentsIn(caster, pos, pushRadius))
            {
                Vector3 cp = SkillEffects.PosOf(c);
                float d = Vector2.Distance(pos, cp);
                if (d < pushTo) SkillEffects.Push(c, cp - pos, Mathf.Clamp((pushTo - d) * 2.5f, 0.6f, 2f));
            }
        }
    }

    // 敵（大鹿）：膝をつきかけて踏みとどまる。角が光り、鼻から白い息 → 起き上がって回復
    IEnumerator EnemyStand(EnemyController e)
    {
        if (e == null) yield break;
        EnemyPartsVisual parts = e.GetComponent<EnemyPartsVisual>();
        if (parts != null) parts.PlaySkillPose(EnemyPartsVisual.SkillPose.Crouch, 0.6f, e.transform.position + Vector3.down);
        float t0 = Time.time;
        while (Time.time - t0 < enemyInvincible && e != null && !e.IsDeadNow)
        {
            Vector3 p = e.transform.position;
            SkillFx.Burst(p + new Vector3(-0.2f, 0.9f, 0f), 0.15f, 0.5f, SkillFx.A(color, 0.6f), 0.3f, SkillFx.Glow, "Effect", 8);
            SkillFx.Burst(p + new Vector3(0.2f, 0.9f, 0f), 0.15f, 0.5f, SkillFx.A(color, 0.6f), 0.3f, SkillFx.Glow, "Effect", 8);
            SkillParticles.Burst(p + new Vector3(0.3f, 0.3f, 0f), new Color(1f, 1f, 1f, 0.6f), 2, 0.6f, 0.5f, 0.1f, -0.2f);   // 白い息
            yield return new WaitForSeconds(0.3f);
        }
        if (e != null && !e.IsDeadNow)
        {
            e.HealHP(e.maxHP * enemyHeal);
            SkillFx.Burst(e.transform.position, 0.4f, 2.4f, color, 0.5f);
            SkillParticles.Burst(e.transform.position + Vector3.up * 0.3f, color, 24, 3f, 0.6f, 0.14f);
        }
    }

    protected override void OnDestroy()
    {
        base.OnDestroy();
        if (st != null && handler != null) st.OnLastStand -= handler;
        if (antlerMark != null) Destroy(antlerMark.gameObject);
    }

    protected override void OnActivate() { }

    public override void Describe(List<(string label, string value)> o, SkillLevelData lv, int level)
    {
        int i = I(level);
        o.Add(("発動", "常に（倒れるダメージを受けた時）"));
        o.Add(("無敵", Sec(Inv[i])));
        o.Add(("起き上がる時の回復", "最大HPの" + Pct(HealR[i])));
        o.Add(("回数", level >= 5 ? "1ステージ2回" : "1ステージ1回"));
        if (level >= 3) o.Add(("Lv3", "起き上がりざまに周りの敵を武器の輪の外へ押しのける"));
    }

    public override bool Preview(SkillLevelData lv, int level, float maxHP, out Outcome o)
    {
        o = Neutral; o.heal = maxHP * HealR[I(level)]; o.duration = Inv[I(level)]; return true;
    }
}
