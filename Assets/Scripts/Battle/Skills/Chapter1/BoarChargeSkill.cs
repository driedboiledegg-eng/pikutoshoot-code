using System.Collections.Generic;
using UnityEngine;
using System.Collections;

// ★ 猪：幻猪の突進（2026-10-22）
//   プレイヤーが使う：狙った方向へ幻の猪を走らせる。通った敵にダメージ＋はじき飛ばす（プレイヤーは動かない）
//   敵が使う：猪本体が、土煙の予告のあとプレイヤーへ突っ込んでくる
//   Lv3：幻猪+1（2頭）／敵は突進の距離+30%　Lv5：止まった所で衝撃波
public class BoarChargeSkill : DragSkillBase
{
    public override SkillChannel Channels => SkillChannel.Damage | SkillChannel.Status;   // ★ 2026-11-13 紋の経路

    // ★ 2026-10-31 選んでいる間に白く点滅させる相手（SkillTargetHighlight）
    public override void CollectHighlights(System.Collections.Generic.List<Component> into)
    {
        // 狙っている向き（指でなぞった帯）。無ければ近い相手の方。Lv3からは左右に2頭
        Vector2 d;
        if (!AimPreviewDirection(out d))
        {
            Transform t = NearestOpponent();
            d = t != null ? (Vector2)(t.position - CasterPosition) : Vector2.up;
        }
        d.Normalize();
        float len = LeveledRadius(distance);
        Vector2[] lanes = currentLevel >= 3 ? new[] { Rotate(d, 12f), Rotate(d, -12f) } : new[] { d };
        Vector2 o = CasterPosition;
        foreach (Component c in SkillEffects.OpponentsIn(caster, CasterPosition, len + hitRadius + 0.5f))
        {
            Vector2 p = (Vector2)c.transform.position - o;
            foreach (Vector2 l in lanes)
            {
                float along = Vector2.Dot(p, l);
                if (along < -hitRadius || along > len + hitRadius) continue;
                if (Mathf.Abs(l.x * p.y - l.y * p.x) <= hitRadius + 0.45f) { into.Add(c); break; }
            }
        }
    }

    protected override SkillCastFx.Motif CastMotif => SkillCastFx.Motif.Summon;   // ★ 2026-10-28 ための演出
    public override bool PlayerUsesRange => true;      // 強化の画面に「範囲」を出す

    // ★ 敵が使う時の「ため」とモーション
    protected override float DefaultEnemyWindup => 0f;  // 自分で予告する／ためは無し
    [Header("=== 幻猪の突進 ===")]
    [Tooltip("幻の猪の絵（猪の組み上げた姿）")]
    public Sprite phantomSprite;
    [Tooltip("幻の猪の大きさ（ワールド単位の幅）")]
    public float phantomSize = 1.3f;
    [Tooltip("走る速さ")]
    public float speed = 11f;
    [Tooltip("走る距離（レベルの rangeMultiplier を掛ける）")]
    public float distance = 8f;
    [Tooltip("当たり判定の半径")]
    public float hitRadius = 0.6f;
    [Tooltip("はじき飛ばす強さ（近接武器の押しの倍率）")]
    public float knockback = 3f;
    // ★ 2026-11-13 通った敵をすくませる秒数（Lv3 +0.3、Lv5 +0.3。ボスは半分）。敵のHPが増えてもダメージだけでは意味が薄いので「一直線に止める」役にする
    [Tooltip("通った敵をすくませる秒数（Lv3・Lv5 で +0.3 ずつ）")]
    public float stunDuration = 1.2f;
    float StunFor(int level) => stunDuration + (level >= 3 ? 0.3f : 0f) + (level >= 5 ? 0.3f : 0f);
    public Color phantomColor = new Color(1f, 0.6f, 0.3f, 0.75f);

    [Header("=== 敵が使う時（猪本体が突っ込む） ===")]
    [Tooltip("突っ込む前の予告（秒）")]
    public float chargeWindup = 0.6f;
    [Tooltip("突っ込む距離")]
    public float enemyDistance = 5f;
    [Tooltip("突っ込む速さ")]
    public float enemySpeed = 9f;

    SpriteRenderer aim;

    // ★ 2026-10-28：ためている間、幻の猪が魔法陣からせり上がり、足踏みしてから突っ込む
    SkillCastFx.Emerging emerging;
    protected override float PlayerChargeTime => 0.55f;
    protected override Vector2 CastAim => fireDirection.sqrMagnitude > 0.0001f ? fireDirection : base.CastAim;
    protected override SkillCastFx.Charge BeginChargeFx(float duration)
    {
        SkillCastFx.Charge c = base.BeginChargeFx(duration);
        if (!IsEnemyCast)
        {
            Vector2 d = fireDirection.sqrMagnitude > 0.0001f ? fireDirection.normalized : Vector2.up;
            emerging = SkillCastFx.Emerge(phantomSprite, CasterPosition - (Vector3)(d * 0.35f) + Vector3.down * 0.3f,
                phantomSize, phantomColor, duration * 0.9f, d.x < 0f);
        }
        return c;
    }
    protected override void OnChargeCancelled() { if (emerging != null) emerging.Vanish(); }

    // 敵が使う時：プレイヤーが突進の届く所にいる時だけ
    protected override bool AIWantsToCast() => NearestOpponent(enemyDistance * 1.2f) != null;

    // ─── ★ 狙いの補助（2026-10-23）：選んでいる間、幻の猪が走る帯（届く所まで）を出す。指でなぞると向きが変わる ───
    public override void ShowAimPreview(bool on)
    {
        if (!on || !CasterAlive) { base.ShowAimPreview(false); return; }
        Transform t = NearestOpponent();
        Vector2 d = t != null ? (Vector2)(t.position - CasterPosition) : Vector2.up;
        // ★ 2026-11-13 Lv3 からは2頭（±12度）なので、帯も2本
        AimPreview.ShowLane(CasterTransform, d, LeveledRadius(distance), hitRadius * 2f,
            angleOffsets: currentLevel >= 3 ? new[] { 12f, -12f } : null);
    }

    public override void UpdateAimPreview(Vector2 screenDirection)
    {
        if (screenDirection.sqrMagnitude > 4f) AimPreview.SetDirection(screenDirection);
    }

    protected override void OnActivate()
    {
        SkillLevelData lv = LevelData;
        float damage = lv != null ? CalculateDamage(lv) : 25f;
        float range = lv != null ? lv.rangeMultiplier : 1f;
        Vector2 dir = fireDirection.sqrMagnitude > 0.0001f ? fireDirection.normalized : Vector2.up;

        if (IsEnemyCast)
        {
            StartCoroutine(EnemyCharge(dir, damage, enemyDistance * range * (currentLevel >= 3 ? 1.3f : 1f)));
            return;
        }

        float len = distance * range;
        if (emerging != null) { emerging.Vanish(); emerging = null; }
        if (currentLevel >= 3)
        {
            Launch(Rotate(dir, 12f), damage, len);
            Launch(Rotate(dir, -12f), damage, len);
        }
        else Launch(dir, damage, len);
    }

    static Vector2 Rotate(Vector2 v, float deg)
    {
        float r = deg * Mathf.Deg2Rad;
        return new Vector2(v.x * Mathf.Cos(r) - v.y * Mathf.Sin(r), v.x * Mathf.Sin(r) + v.y * Mathf.Cos(r));
    }

    void Launch(Vector2 dir, float damage, float len)
    {
        GameObject obj = new GameObject("PhantomBoar_Auto");
        obj.transform.position = CasterPosition;
        PhantomBoar boar = obj.AddComponent<PhantomBoar>();
        boar.Setup(caster, dir, speed, len, hitRadius, damage, knockback,
            shockwave: currentLevel >= 5, phantomSprite, phantomSize, phantomColor, stun: StunFor(currentLevel));
    }

    // 敵：猪本体が予告のあと突っ込む
    IEnumerator EnemyCharge(Vector2 dir, float damage, float len)
    {
        if (!(caster is EnemySkillCaster ec) || ec.Enemy == null) yield break;
        EnemyController enemy = ec.Enemy;
        float dashTime = len / Mathf.Max(0.1f, enemySpeed);
        enemy.PauseMovement(chargeWindup + dashTime + 0.1f);

        // ★ 身をかがめて足で地面をかく（予告）
        EnemyPartsVisual parts = enemy.GetComponent<EnemyPartsVisual>();
        Transform aimAt = NearestOpponent();
        if (parts != null)
            parts.PlaySkillPose(EnemyPartsVisual.SkillPose.Crouch, chargeWindup,
                aimAt != null ? aimAt.position : enemy.transform.position);
        // 突っ込む方向に、うっすら線を出す
        if (aimAt != null)
        {
            Vector2 d0 = ((Vector2)(aimAt.position - enemy.transform.position)).normalized;
            SpriteRenderer line = SkillFx.Make("BoarWarn_Auto", SkillFx.Glow,
                enemy.transform.position + (Vector3)(d0 * len * 0.5f), 1f, SkillFx.A(phantomColor, 0.35f), "Shadow", 3);
            line.transform.rotation = Quaternion.Euler(0, 0, Mathf.Atan2(d0.y, d0.x) * Mathf.Rad2Deg);
            float native = line.sprite != null ? line.sprite.bounds.size.x : 1f;
            line.transform.localScale = new Vector3(len / native, 0.5f / native, 1f);
            Destroy(line.gameObject, chargeWindup);
        }

        // 予告：足元の土煙。狙いは予告の最後に取り直す
        float t = 0f;
        while (t < chargeWindup)
        {
            if (enemy == null) yield break;
            if (Random.value < 0.15f)
                SkillParticles.Burst(enemy.transform.position + Vector3.down * 0.3f, new Color(0.7f, 0.6f, 0.45f, 0.7f), 4, 1.5f, 0.5f, 0.18f, -0.2f);
            if (Random.value < 0.5f)
                SkillFx.Burst(enemy.transform.position + (Vector3)(Random.insideUnitCircle * 0.3f) + Vector3.down * 0.3f,
                    0.2f, 0.7f, new Color(0.7f, 0.6f, 0.45f, 0.7f), 0.4f, SkillFx.Glow, "Shadow", 4);
            t += Time.deltaTime;
            yield return null;
        }
        Transform target = NearestOpponent();
        if (target != null && enemy != null)
            dir = ((Vector2)(target.position - enemy.transform.position)).normalized;

        bool hit = false;
        t = 0f;
        while (t < dashTime)
        {
            if (enemy == null) yield break;
            enemy.transform.position += (Vector3)(dir * enemySpeed * Time.deltaTime);
            if (!hit && Random.value < 0.6f)
                SkillFx.Burst(enemy.transform.position + Vector3.down * 0.3f, 0.2f, 0.6f,
                    new Color(0.7f, 0.6f, 0.45f, 0.6f), 0.3f, SkillFx.Glow, "Shadow", 4);
            if (!hit)
                foreach (Component c in SkillEffects.OpponentsIn(caster, enemy.transform.position, hitRadius + 0.2f))
                {
                    SkillEffects.Damage(caster, c, damage);
                    hit = true;
                }
            t += Time.deltaTime;
            yield return null;
        }
        if (enemy != null) SkillParticles.Burst(enemy.transform.position, new Color(0.7f, 0.6f, 0.45f, 0.8f), 20, 3f, 0.6f, 0.22f);
        if (enemy != null && currentLevel >= 5) PhantomBoar.Shockwave(caster, enemy.transform.position, damage * 0.5f, phantomColor);
    }

    public override void Describe(List<(string label, string value)> o, SkillLevelData lv, int level)
    {
        o.Add(("幻猪", level >= 3 ? "2頭" : "1頭"));
        o.Add(("距離", $"{distance * Rng(lv):0.#}"));
        o.Add(("すくむ", Sec(StunFor(level))));
        o.Add(("ほか", "はじき飛ばす"));
        if (level >= 5) o.Add(("Lv5", "止まった所で衝撃波"));
    }
}
