using UnityEngine;
using System.Collections;
using System.Collections.Generic;

// ★ 魔物使い：羽隠れ（2026-10-22。2026-11-14 作り直し：docs/CHAPTER1_SKILL_REDESIGN.md §4-9）型C「強くて軽いがリスクあり」
//   見返り：隠れている間はどんな攻撃も当たらない。敵は見失ってうろつく。リスク：隠れている間は自分の武器も攻撃しない（全レベル同じ）
//   Lv：隠れる 2.0/2.3/2.3/2.6/2.8 秒、MP 20〜16、CT 18〜17（隠れ終わってから）。コスト 10
//   Lv3 羽返し：現れる時、周り（1.5）の敵を切る（狼の HP の 3 割）。Lv5：当たった敵を 1 秒すくませる。今までの「隠れた瞬間のすくみ」は無い
//   演出：ため 0.15 秒 → 結晶から藍色の羽が噴き出し、結晶の周りで小さな羽の竜巻 → 結晶と魂の火が薄く透け、武器も薄くなって攻撃を止める
//         → 隠れている間、羽がゆっくり回る。敵は首を振ってうろつく。残り 0.5 秒で羽がまばらに → 現れる：羽が外へはじけ飛び、元の濃さに戻る。Lv3 は羽が刃のように光って切る（切り傷の線）、Lv5 は星
//   敵（魔物使い・魔法陣あり）：羽が逆立ち、足元に藍色の文字の輪（0.4 秒）→ プレイヤーから離れる方へ下がる（下がる間は当たらない）
public class FeatherHideSkill : SkillBase
{
    public override SkillChannel Channels => SkillChannel.Cast | SkillChannel.Buff | SkillChannel.Duration
        | (currentLevel >= 3 ? SkillChannel.Damage : SkillChannel.None) | (currentLevel >= 5 ? SkillChannel.Status : SkillChannel.None);
    protected override bool StunCancelsWindup => true;

    protected override SkillCastFx.Motif CastMotif => SkillCastFx.Motif.Quiet;
    protected override float PlayerChargeTime => 0.15f;   // とっさの守り
    public override bool PlayerUsesDuration => false;
    protected override EnemyPartsVisual.SkillPose EnemyPose => EnemyPartsVisual.SkillPose.Puff;
    protected override float DefaultEnemyWindup => 0.4f;
    protected override MagicCircleTextures.Style? CastCircle => MagicCircleTextures.Style.Rune;
    protected override Color SkillColor => featherColor;

    [Header("=== 羽隠れ ===")]
    [Tooltip("敵が下がる距離")]
    public float retreatDistance = 3f;
    [Tooltip("敵が使う：プレイヤーがこの距離まで近いと使う")]
    public float triggerRange = 3.5f;
    [Tooltip("Lv3 羽返しの半径・Lv5 のすくみ")]
    public float returnRadius = 1.5f;
    public float returnStun = 1f;
    public Color featherColor = new Color(0.35f, 0.4f, 0.65f, 0.9f);
    // 以前の値（Prefab に残っていても使わない）
    [HideInInspector] public float hideDuration = 2f;

    static readonly float[] Hide = { 2.0f, 2.3f, 2.3f, 2.6f, 2.8f };
    static int I(int level) => Mathf.Clamp(level, 1, 5) - 1;

    public override void CollectHighlights(List<Component> into)
    {
        base.CollectHighlights(into);
        if (currentLevel >= 3) into.AddRange(SkillEffects.OpponentsIn(caster, CasterPosition, returnRadius));
    }

    protected override bool AIWantsToCast() => NearestOpponent(triggerRange) != null;

    protected override void OnActivate()
    {
        Vector3 pos = CasterPosition;
        if (IsEnemyCast)
        {
            SkillParticles.Burst(pos + Vector3.up * 0.4f, featherColor, 30, 4f, 1.2f, 0.2f, 0.25f);
            StartCoroutine(Retreat());
            return;
        }
        float d = Hide[I(currentLevel)];
        HoldCooldown(d);
        SkillStatus.HidePlayer(d);
        StartCoroutine(HidePlayer(d));
    }

    // 羽（細長い藍色の光）を結晶の周りに回す
    SpriteRenderer MakeFeather(Vector3 p)
    {
        SpriteRenderer f = SkillFx.Make("Feather", SkillFx.Glow, p, 0.1f, SkillFx.A(featherColor, 0.95f), "Effect", 13);
        float native = f.sprite.bounds.size.x;
        f.transform.localScale = new Vector3(0.1f / native, 0.26f / native, 1f);
        return f;
    }

    IEnumerator HidePlayer(float d)
    {
        PlayerController p = caster is PlayerSkillCaster pc ? pc.Player : null;
        if (p == null) yield break;
        Vector3 pos = CasterPosition;
        // 結晶から藍色の羽がぶわっと噴き出す
        SkillParticles.Burst(pos + Vector3.up * 0.4f, featherColor, 24, 4f, 1f, 0.16f, 0.25f);
        SkillParticles.Burst(pos + Vector3.up * 0.4f, new Color(0.85f, 0.85f, 0.95f, 0.7f), 10, 3f, 0.9f, 0.14f, 0.2f);
        List<SpriteRenderer> feathers = new List<SpriteRenderer>();
        for (int i = 0; i < 12; i++) feathers.Add(MakeFeather(pos + Vector3.up * 0.3f));

        // 薄くする物：結晶（元の絵の色）と武器
        List<SpriteRenderer> rs = new List<SpriteRenderer>();
        SpriteRenderer orig = p.GetComponent<SpriteRenderer>();
        if (orig != null) rs.Add(orig);
        if (WeaponSlotManager.Instance != null)
            foreach (WeaponBase w in WeaponSlotManager.Instance.ActiveWeapons)
            {
                SpriteRenderer sr = w != null ? w.GetComponent<SpriteRenderer>() : null;
                if (sr != null) rs.Add(sr);
            }
        float t = 0f;
        while (t < d && CasterAlive)
        {
            t += Time.deltaTime;
            float left = d - t;
            // 0〜0.3：羽の竜巻（速く回って広がる）→ その後ゆっくり回る。残り 0.5 でまばらに
            float spin = t < 0.3f ? 900f : 120f;
            float radius = t < 0.3f ? Mathf.Lerp(0.2f, 0.75f, t / 0.3f) : 0.75f;
            float a = t < 0.3f ? Mathf.Lerp(1f, 0.3f, t / 0.3f) : (left < 0.2f ? Mathf.Lerp(1f, 0.3f, (0.2f - left) / 0.2f) : 0.3f);
            int visible = left < 0.5f ? Mathf.CeilToInt(feathers.Count * Mathf.Clamp01(left / 0.5f)) : feathers.Count;
            for (int i = 0; i < feathers.Count; i++)
            {
                SpriteRenderer f = feathers[i];
                if (f == null) continue;
                float ang = (i * 30f + t * spin) * Mathf.Deg2Rad;
                float h = 0.3f + 0.35f * Mathf.Sin(ang * 1.5f + i);
                f.transform.position = CasterPosition + new Vector3(Mathf.Cos(ang) * radius, h + Mathf.Sin(ang) * radius * 0.35f, 0f);
                f.transform.rotation = Quaternion.Euler(0f, 0f, ang * Mathf.Rad2Deg + 90f);
                f.color = SkillFx.A(featherColor, i < visible ? 0.9f : 0f);
            }
            foreach (SpriteRenderer r in rs) if (r != null) { Color c = r.color; c.a = a; r.color = c; }
            yield return null;
        }
        foreach (SpriteRenderer r in rs) if (r != null) { Color c = r.color; c.a = 1f; r.color = c; }

        // 現れる：羽が外へはじけ飛ぶ。Lv3 は刃のように光って周りの敵を切る
        pos = CasterPosition;
        SkillLevelData lv = LevelData;
        bool blade = currentLevel >= 3;
        float dmg = blade && lv != null ? CalculateDamage(lv) : 0f;
        for (int i = 0; i < feathers.Count; i++)
        {
            SpriteRenderer f = feathers[i];
            if (f == null) continue;
            float ang = i * 30f * Mathf.Deg2Rad;
            Vector3 dir = new Vector3(Mathf.Cos(ang), Mathf.Sin(ang), 0f);
            Vector3 from = pos + Vector3.up * 0.3f + dir * 0.3f;
            SkillFx.Beam(from, from + dir * (blade ? returnRadius : 0.9f), SkillFx.A(blade ? Color.Lerp(featherColor, Color.white, 0.6f) : featherColor, 0.9f), blade ? 0.3f : 0.4f, 0.08f);
            Destroy(f.gameObject);
        }
        SkillParticles.Burst(pos + Vector3.up * 0.4f, featherColor, 16, 3f, 0.8f, 0.14f, 0.2f);
        if (blade)
        {
            SkillFx.Burst(pos, 0.5f, returnRadius * 2f, SkillFx.A(Color.Lerp(featherColor, Color.white, 0.5f), 0.8f), 0.3f);
            foreach (Component c in SkillEffects.OpponentsIn(caster, pos, returnRadius))
            {
                SkillEffects.Damage(caster, c, dmg);
                Vector3 cp = SkillEffects.PosOf(c) + Vector3.up * 0.3f;
                Vector3 s = new Vector3(0.25f, 0.2f, 0f);
                SkillFx.Beam(cp - s, cp + s, SkillFx.A(Color.white, 0.9f), 0.25f, 0.06f);   // 小さな切り傷の線
                if (currentLevel >= 5) SkillEffects.Stun(caster, c, returnStun);
            }
        }
    }

    // 敵：プレイヤーから離れる方へ、すっと下がる
    IEnumerator Retreat()
    {
        if (!(caster is EnemySkillCaster ec) || ec.Enemy == null) yield break;
        EnemyController enemy = ec.Enemy;
        Transform target = NearestOpponent();
        Vector2 away = target != null ? ((Vector2)(enemy.transform.position - target.position)).normalized : Vector2.up;
        away = (away + Random.insideUnitCircle * 0.4f).normalized;
        const float time = 0.35f;
        enemy.PauseMovement(time + 0.2f);
        enemy.SetShield(true);
        float t = 0f;
        while (t < time && enemy != null)
        {
            enemy.transform.position += (Vector3)(away * retreatDistance / time * Time.deltaTime);
            if (Random.value < 0.5f)
                SkillFx.Burst(enemy.transform.position + Vector3.up * 0.3f, 0.8f, 1.2f, SkillFx.A(featherColor, 0.35f), 0.25f, SkillFx.Glow);
            t += Time.deltaTime;
            yield return null;
        }
        if (enemy != null)
        {
            enemy.SetShield(false);
            SkillParticles.Burst(enemy.transform.position + Vector3.up * 0.4f, featherColor, 16, 2f, 0.8f, 0.16f, 0.2f);
        }
    }

    public override void Describe(List<(string label, string value)> o, SkillLevelData lv, int level)
    {
        int i = I(level);
        o.Add(("隠れる", Sec(Hide[i])));
        o.Add(("リスク", "隠れている間は武器も攻撃しない"));
        if (level >= 3) o.Add(("羽返し", $"現れる時、半径{returnRadius:0.#}の敵を切る"));
        if (level >= 5) o.Add(("Lv5", $"羽返しに当たった敵を{Sec(returnStun)}すくませる"));
        o.Add(("CT", "隠れ終わってから"));
    }
}
