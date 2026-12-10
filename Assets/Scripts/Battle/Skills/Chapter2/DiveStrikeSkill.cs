using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// ★ 2章：急降下（鷹。2026-10-28。2026-11-14 作り直し：docs/CHAPTER2_SKILL_REDESIGN.md §2）自動・型B「遠くの射手を狩る鷹」
//   役：単体ダメージ（自動）。武器の届かない遠くの敵を狙う。発動：画面の中に武器の輪（1.5）より遠い敵がいる時。狙う順：距離を取る敵（KeepDistance）→ 一番遠い敵
//   Lv：1 撃＝狼の HP の 7/8/8/9/9 割、MP 15〜11、CT 10〜7。Lv3 舞い上がってもう 1 体（2 番目に遠い敵）へ半分。Lv5 爪で 0.5 秒ひるみ。コスト 6
//   演出：金色の風の文字の輪（Emerge で鷹が出る作りはやめた）→ 結晶から光の羽が 1 枚上へ → 狙う敵の足元に金色の輪と鷹の影（濃くなる）→ 画面の上から金色の光の鷹が尾を引いて降りる → 爪の跡 3 本・羽・揺れ → 舞い上がって金色の羽にほどける
//   敵（鷹）：今のまま（舞い上がる → プレイヤーの足元に影 → 体ごと急降下して戻る）。魔法陣なし
public class DiveStrikeSkill : AutoSkillBase
{
    public override SkillChannel Channels => SkillChannel.Cast | SkillChannel.Damage | SkillChannel.Auto | (currentLevel >= 5 ? SkillChannel.Status : SkillChannel.None);
    protected override bool StunCancelsWindup => true;

    protected override SkillCastFx.Motif CastMotif => SkillCastFx.Motif.Quiet;
    protected override float PlayerChargeTime => 0.3f;
    protected override EnemyPartsVisual.SkillPose EnemyPose => EnemyPartsVisual.SkillPose.Spread;
    protected override float DefaultEnemyWindup => 0.5f;
    protected override MagicCircleTextures.Style? CastCircle => MagicCircleTextures.Style.Rune;
    protected override Color SkillColor => color;

    [Header("=== 急降下 ===")]
    [Tooltip("武器の輪：これより遠い敵がいる時に出る")]
    public float weaponRing = 1.5f;
    [Tooltip("敵（鷹）：届く距離と予告")]
    public float range = 6f;
    public float warn = 0.5f;
    [Tooltip("Lv5：爪で当たった敵がひるむ秒")]
    public float clawStun = 0.5f;
    public Sprite hawkSprite;
    public Color color = new Color(1f, 0.85f, 0.4f, 0.9f);

    static int I(int level) => Mathf.Clamp(level, 1, 5) - 1;

    public override void CollectHighlights(List<Component> into)
    {
        Component t = PickTarget(null);
        if (t != null) into.Add(t);
    }

    // 画面の中で武器の輪より遠い敵：距離を取る敵（弓・杖）→ 一番遠い敵
    Component PickTarget(Component except)
    {
        Vector3 from = CasterPosition;
        Component best = null; float bestD = -1f; bool bestKeep = false;
        foreach (Component c in SkillEffects.OpponentsIn(caster, from, 30f))
        {
            if (c == except || (c is EnemyController e && e.IsDeadNow)) continue;
            Vector3 p = SkillEffects.PosOf(c);
            if (!SkillEffects.OnScreen(p, 0.02f)) continue;
            float d = Vector2.Distance(from, p);
            if (d <= weaponRing) continue;
            bool keep = c is EnemyController ec && ec.movementType == EnemyMovementType.KeepDistance;
            if (keep != bestKeep ? keep : d > bestD) { best = c; bestD = d; bestKeep = keep; }
        }
        return best;
    }

    protected override bool CheckCondition() => IsEnemyCast ? AIWantsToCast() : PickTarget(null) != null;
    protected override bool AIWantsToCast() => NearestOpponent(range) != null;

    // ─── ため（プレイヤー）：結晶から光の羽が 1 枚、画面の上へまっすぐ飛ぶ ───
    protected override SkillCastFx.Charge BeginChargeFx(float duration)
    {
        SkillCastFx.Charge c = base.BeginChargeFx(duration);
        if (!IsEnemyCast) StartCoroutine(FeatherUp(duration));
        return c;
    }
    IEnumerator FeatherUp(float d)
    {
        SpriteRenderer f = SkillFx.Make("LightFeather", SkillFx.Glow, CasterPosition + Vector3.up * 0.4f, 0.1f, Color.Lerp(color, Color.white, 0.4f), "Effect", 13);
        float native = f.sprite.bounds.size.x;
        f.transform.localScale = new Vector3(0.1f / native, 0.3f / native, 1f);
        Vector3 from = f.transform.position;
        for (float t = 0f; t < d && f != null; t += Time.deltaTime)
        {
            float k = t / d;
            f.transform.position = from + Vector3.up * (5f * k * k) + new Vector3(Mathf.Sin(k * 10f) * 0.08f, 0f, 0f);
            f.color = SkillFx.A(Color.Lerp(color, Color.white, 0.4f), 1f - k * 0.5f);
            if (Random.value < 0.5f) SkillParticles.Burst(f.transform.position, color, 1, 0.3f, 0.3f, 0.06f);
            yield return null;
        }
        if (f != null) Destroy(f.gameObject);
    }

    protected override void OnActivate()
    {
        SkillLevelData lv = LevelData;
        float damage = lv != null ? CalculateDamage(lv) : 40f;
        if (IsEnemyCast)
        {
            Transform t = NearestOpponent(range);
            if (t != null) StartCoroutine(EnemyDive(t, damage));
            return;
        }
        Component target = PickTarget(null);
        if (target == null) return;
        StartCoroutine(GoldenDive(target, damage, currentLevel >= 3));
    }

    // 金色の光の鷹：狙う敵の足元に輪と影 → 上から降りる → 爪 → 舞い上がる（Lv3 はもう 1 体へ）
    IEnumerator GoldenDive(Component target, float damage, bool second)
    {
        Vector3 tp = SkillEffects.PosOf(target);
        SkillFx.Burst(tp, 0.3f, 1.4f, SkillFx.A(color, 0.9f), 0.3f, null, "Shadow", 5);
        SpriteRenderer shadow = SkillFx.Make("HawkShadow", hawkSprite != null ? hawkSprite : SkillFx.Glow, tp, 0.5f, new Color(0f, 0f, 0f, 0f), "Shadow", 4);
        SpriteRenderer mark = SkillFx.Make("DiveMark", SkillFx.TargetRing, tp, 0.9f, SkillFx.A(color, 0.8f), "Shadow", 5);
        for (float t = 0f; t < 0.3f; t += Time.deltaTime)
        {
            float k = t / 0.3f;
            tp = target != null ? SkillEffects.PosOf(target) : tp;
            shadow.transform.position = tp + new Vector3(-0.4f * (1f - k), -0.15f, 0f);
            float ss = 0.6f + 0.6f * k;
            shadow.transform.localScale = new Vector3(ss, ss * 0.5f, 1f);
            shadow.color = new Color(0f, 0f, 0f, 0.1f + 0.35f * k);
            mark.transform.position = tp;
            mark.color = SkillFx.A(color, 0.6f + 0.3f * Mathf.Sin(t * 30f));
            yield return null;
        }
        // 画面の上から金色の鷹が尾を引いて降りる
        Vector3 start = tp + new Vector3(1.6f, 5.5f, 0f);
        SpriteRenderer hawk = SkillFx.Make("GoldenHawk", hawkSprite != null ? hawkSprite : SkillFx.Glow, start, 1.1f, Color.Lerp(color, Color.white, 0.35f), "Effect", 60);
        SpriteRenderer halo = SkillFx.Make("GoldenHawkHalo", SkillFx.Glow, start, 1.4f, SkillFx.A(color, 0.5f), "Effect", 59);
        hawk.flipX = true;
        Vector3 from = start;
        for (float t = 0f; t < 0.2f; t += Time.deltaTime)
        {
            float k = t / 0.2f;
            tp = target != null ? SkillEffects.PosOf(target) : tp;
            Vector3 p = Vector3.Lerp(from, tp + Vector3.up * 0.2f, k * k);
            hawk.transform.position = p; halo.transform.position = p;
            Vector3 d = tp - from;
            hawk.transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg + 180f);
            SkillFx.Afterimage(hawk, 0.35f, 0.15f, color);
            shadow.transform.position = tp + Vector3.down * 0.15f;
            shadow.color = new Color(0f, 0f, 0f, 0.45f + 0.2f * k);
            yield return null;
        }
        Destroy(shadow.gameObject); Destroy(mark.gameObject);
        // 当たる：爪の跡 3 本 → 羽が散る → 小さな揺れ
        if (target != null && !(target is EnemyController e && e.IsDeadNow))
        {
            tp = SkillEffects.PosOf(target);
            SkillEffects.Damage(caster, target, damage);
            if (currentLevel >= 5) SkillEffects.Stun(caster, target, clawStun);
            for (int i = -1; i <= 1; i++)
            {
                Vector3 a = tp + new Vector3(-0.3f + i * 0.18f, 0.45f, 0f);
                SkillFx.Beam(a, a + new Vector3(0.4f, -0.6f, 0f), SkillFx.A(Color.white, 0.95f), 0.3f, 0.07f);
            }
            SkillFx.Burst(tp + Vector3.up * 0.2f, 0.3f, 1.4f, SkillFx.A(color, 0.8f), 0.3f);
            SkillParticles.Burst(tp + Vector3.up * 0.3f, color, 14, 2.5f, 0.5f, 0.1f, 0.2f);
            CameraShake.Shake(0.06f, 0.12f);
        }
        // 羽ばたいて舞い上がり、金色の羽にほどける。Lv3 は向きを変えてもう 1 体へ
        Component next = second ? PickTarget(target) : null;
        Vector3 up = tp + new Vector3(-0.8f, 2.2f, 0f);
        Vector3 at = hawk.transform.position;
        hawk.transform.rotation = Quaternion.identity;
        for (float t = 0f; t < 0.3f; t += Time.deltaTime)
        {
            float k = t / 0.3f;
            Vector3 p = Vector3.Lerp(at, up, Mathf.Sin(k * Mathf.PI * 0.5f));
            hawk.transform.position = p; halo.transform.position = p;
            hawk.transform.localScale = new Vector3(hawk.transform.localScale.x, hawk.transform.localScale.y * (1f + 0.15f * Mathf.Sin(t * 40f)), 1f);
            if (next == null) { hawk.color = SkillFx.A(hawk.color, 1f - k); halo.color = SkillFx.A(color, 0.5f * (1f - k)); }
            if (Random.value < 0.5f) SkillParticles.Burst(p, color, 1, 1f, 0.5f, 0.08f, 0.3f);
            yield return null;
        }
        if (next != null)
        {
            Destroy(hawk.gameObject); Destroy(halo.gameObject);
            yield return GoldenDive(next, damage * 0.5f, false);
            yield break;
        }
        SkillParticles.Burst(hawk.transform.position, color, 16, 2f, 0.6f, 0.1f, 0.2f);
        Destroy(hawk.gameObject); Destroy(halo.gameObject);
    }

    // 敵の鷹：舞い上がる → プレイヤーの足元に影 → 体ごと急降下して戻る
    IEnumerator EnemyDive(Transform target, float damage)
    {
        EnemyController self = caster is EnemySkillCaster ec ? ec.Enemy : null;
        if (self == null) yield break;
        SkillFx.Burst(target.position, warn, 1.4f, SkillFx.A(color, 0.45f), warn);
        SpriteRenderer shadow = SkillFx.Make("DiveHawkShadow", hawkSprite != null ? hawkSprite : SkillFx.Glow, target.position, 0.6f, new Color(0f, 0f, 0f, 0f), "Shadow", 4);
        Transform body = self.transform;
        Vector3 home = body.position;
        self.PauseMovement(warn + 0.2f + 0.45f + 0.2f);
        Vector3 upPos = home + new Vector3(0f, 0.7f, 0f);
        for (float t = 0f; t < warn && self != null && !self.IsDeadNow; t += Time.deltaTime)
        {
            float k = t / warn;
            body.position = Vector3.Lerp(home, upPos, 1f - (1f - k) * (1f - k));
            if (target != null) { shadow.transform.position = target.position + Vector3.down * 0.15f; shadow.transform.localScale = new Vector3(0.7f + 0.5f * k, (0.7f + 0.5f * k) * 0.5f, 1f); shadow.color = new Color(0f, 0f, 0f, 0.15f + 0.35f * k); }
            yield return null;
        }
        if (shadow != null) Destroy(shadow.gameObject);
        if (self == null || self.IsDeadNow) yield break;
        Vector3 from = body.position;
        Vector3 to = target != null ? target.position : from;
        Vector3 dir = (to - from).normalized;
        Vector3 stop = to - dir * 0.35f;
        for (float t = 0f; t < 0.2f && self != null && !self.IsDeadNow; t += Time.deltaTime)
        {
            float k = t / 0.2f;
            body.position = Vector3.Lerp(from, stop, k * k);
            if (Random.value < 0.6f) SkillParticles.Burst(body.position, SkillFx.A(color, 0.6f), 1, 0.5f, 0.2f, 0.08f);
            yield return null;
        }
        if (self == null || self.IsDeadNow) yield break;
        if (target != null && Vector2.Distance(body.position, target.position) < 1.2f)
        {
            Component c = target.GetComponent<PlayerController>();
            if (c != null) SkillEffects.Damage(caster, c, damage);
            SkillFx.Burst(target.position, 0.3f, 1.6f, color, 0.4f);
            SkillParticles.Burst(target.position + Vector3.up * 0.2f, color, 16, 3f, 0.4f, 0.12f);
            CameraShake.Shake(0.08f, 0.12f);
        }
        Vector3 back = body.position;
        for (float t = 0f; t < 0.45f && self != null && !self.IsDeadNow; t += Time.deltaTime)
        {
            float k = t / 0.45f;
            body.position = Vector3.Lerp(back, home, 1f - (1f - k) * (1f - k));
            yield return null;
        }
    }

    public override void Describe(List<(string label, string value)> o, SkillLevelData lv, int level)
    {
        o.Add(("出る時", $"画面の中に武器の輪（{weaponRing:0.#}）より遠い敵がいる時"));
        o.Add(("狙う", "距離を取る敵（弓・杖）→ 一番遠い敵"));
        if (level >= 3) o.Add(("Lv3", "舞い上がって 2 番目に遠い敵へ（半分のダメージ）"));
        if (level >= 5) o.Add(("Lv5", $"爪で当たった敵が{Sec(clawStun)}ひるむ"));
    }
}
