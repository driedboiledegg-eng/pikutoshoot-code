using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// ★ 2章：不倒の角（大鹿。2026-11-14 作り直し：docs/CHAPTER2_SKILL_REDESIGN.md §7）常時・型C「倒れずに起き上がる」
//   倒れるダメージを受けても HP 1 で踏みとどまり、無敵の間に結晶が組み直されて、起き上がる時に回復する。
//   Lv：無敵 4/4.5/4.5/4.5/4.5 秒、起き上がる時の回復 15/15/15/20/20%、回数 1（Lv5 2 回）。Lv3 起き上がりざまに角の光で周りの敵を武器の輪の外へ押しのける。コスト 10
//   演出：使えるうちは結晶のてっぺんに小さな金色の角の光がきらめく → 倒れる一撃で時間 0.3 倍（0.4 秒）、結晶に大きなひびが走ってかけらが浮き上がる → 結晶の後ろに大きな金色の角の光、足元に金色の文字の輪、魂の火が金色がかった白
//         → 無敵の間：かけらがゆっくり元の場所へ戻る（残り時間が分かる）。金の膜に包まれ、当たった攻撃は弾ける → かけらがはまって結晶が光る → 回復 → 水色に。Lv3 は角の光が横に払われて敵が押しのけられる
//   ★ 2026-12-12 演出の作り直し（開発者 案 a「角の紋章が組み上がる」）：倒れる一撃 → 結晶の後ろに枝角の紋章（AntlerCrestFx）が根元から先へ枝ごとに生え、丸い枠が一周、枝先に星
//     2026-12-13：組み上がりをやめ、できた紋章が真ん中へどんと叩きつけられて構える（止め・揺れ・衝撃の輪・土ぼこり）
//     → 無敵の間は枝先が 1 本ずつ消える（残り時間）→ 最後の 1 本が消えると紋章が白く光って結晶へ吸い込まれ、起き上がって回復。大鹿も体の後ろに同じ紋章（橙寄り）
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
        // ★ 2026-12-13 角の紋章がどんと構える（開発者「しっかり真ん中に」「どんとどっしり構える感じ」）：
        //   できあがった紋章が大きく出て、結晶の真ん中へ叩きつけられる → 止め・大きな揺れ・地面の衝撃の輪と土ぼこり
        AntlerCrestFx crest = AntlerCrestFx.Spawn(CasterTransform, Vector3.zero, 2.0f, color, 0f, "Player", -1);
        yield return new WaitForSecondsRealtime(AntlerCrestFx.SlamTime);
        pos = CasterPosition;
        Slam(crest, pos, 2.0f, color);
        // 無敵の間：かけらが戻る。枝先が 1 本ずつ消える（残りの数＝残り時間）
        float t0 = Time.time;
        int dimmed = 0;
        while (Time.time - t0 < inv && CasterAlive)
        {
            float k = (Time.time - t0) / inv;
            pos = CasterPosition;
            for (int i = 0; i < shards.Count; i++)
                if (shards[i] != null) shards[i].transform.position = pos + offs[i] * (1f - k) + new Vector3(Mathf.Sin(Time.time * 4f + i) * 0.03f, 0f, 0f) * (1f - k);
            dimmed = DimTines(crest, k, dimmed);
            mood.cracks = 1f - k;
            yield return null;
        }
        // 紋章が白く光って結晶へ吸い込まれる（回復は待たずにすぐ。HP 1 のまま隙を作らない）
        if (crest != null) crest.Absorb();
        foreach (SpriteRenderer sh in shards) if (sh != null) Destroy(sh.gameObject);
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

    // 紋章が叩きつけられた瞬間：止め・揺れ・白い光・地面の衝撃の輪（2 重）・土ぼこり・金の粒
    void Slam(AntlerCrestFx crest, Vector3 at, float size, Color c)
    {
        StartCoroutine(HitStop(0.09f));
        CameraShake.Shake(0.3f, 0.4f);
        if (crest != null) crest.Flash(1f);
        SkillFx.Burst(at, 0.4f, size * 1.6f, SkillFx.A(Color.white, 0.9f), 0.3f, SkillFx.Glow, "Effect", 4);
        SkillFx.Burst(at, size * 0.4f, size * 1.9f, SkillFx.A(c, 0.95f), 0.4f);
        SkillFx.Burst(at, size * 0.3f, size * 1.3f, SkillFx.A(Color.white, 0.8f), 0.25f);
        SkillParticles.Burst(at + Vector3.down * size * 0.3f, new Color(0.55f, 0.42f, 0.28f, 0.8f), 26, 3.5f, 0.6f, 0.16f, 0.4f);   // 土ぼこり
        SkillParticles.Burst(at, c, 24, 4.5f, 0.6f, 0.12f);
    }
    IEnumerator HitStop(float realSeconds)
    {
        object key = new object();
        SlowMotion.Request(key, 0.05f);
        yield return new WaitForSecondsRealtime(realSeconds);
        SlowMotion.Release(key);
    }

    // 枝先を消す順（上の枝から、左右かわるがわる）。最後の 1 本は無敵が終わる直前に消える
    static readonly int[] DimOrder = { 3, 7, 2, 6, 1, 5, 0, 4 };
    static int DimTines(AntlerCrestFx crest, float k, int dimmed)
    {
        if (crest == null) return dimmed;
        int n = crest.TineCount;
        int should = Mathf.Min(n, Mathf.FloorToInt(k * (n + 0.15f)));
        while (dimmed < should) { crest.DimTine(DimOrder[dimmed % DimOrder.Length]); dimmed++; }
        return dimmed;
    }

    // 敵（大鹿）：膝をつきかけて踏みとどまる。体の後ろに角の紋章が組み上がり（橙寄りの金）、鼻から白い息。枝先が 1 本ずつ消え、最後に紋章が吸い込まれて起き上がり、回復
    IEnumerator EnemyStand(EnemyController e)
    {
        if (e == null) yield break;
        EnemyPartsVisual parts = e.GetComponent<EnemyPartsVisual>();
        if (parts != null) parts.PlaySkillPose(EnemyPartsVisual.SkillPose.Crouch, 0.6f, e.transform.position + Vector3.down);
        EnemyVisualController vis = e.GetComponentInChildren<EnemyVisualController>();
        SpriteRenderer body = vis != null ? vis.MainBody : null;
        float hgt = body != null ? body.bounds.size.y : 1.5f;
        string layer = body != null ? SortingLayer.IDToName(body.sortingLayerID) : "Default";
        int order = body != null ? body.sortingOrder - 5 : -5;
        Vector3 off = body != null ? body.bounds.center - e.transform.position : Vector3.up * 0.6f;   // 体の真ん中
        float csize = Mathf.Clamp(hgt * 1.3f, 1.8f, 3.4f);
        AntlerCrestFx crest = AntlerCrestFx.Spawn(e.transform, off, csize, SkillFx.WarnColor(color), 0f, layer, order);
        yield return new WaitForSecondsRealtime(AntlerCrestFx.SlamTime);
        if (e != null) Slam(crest, e.transform.position + off, csize, SkillFx.WarnColor(color));
        float t0 = Time.time, nextPuff = 0f;
        int dimmed = 0;
        while (Time.time - t0 < enemyInvincible && e != null && !e.IsDeadNow)
        {
            dimmed = DimTines(crest, (Time.time - t0) / enemyInvincible, dimmed);
            if (Time.time >= nextPuff)
            {
                nextPuff = Time.time + 0.3f;
                SkillParticles.Burst(e.transform.position + new Vector3(0.3f, 0.3f, 0f), new Color(1f, 1f, 1f, 0.6f), 2, 0.6f, 0.5f, 0.1f, -0.2f);   // 白い息
            }
            yield return null;
        }
        if (crest != null) { if (e == null || e.IsDeadNow) Destroy(crest.gameObject); else crest.Absorb(); }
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
