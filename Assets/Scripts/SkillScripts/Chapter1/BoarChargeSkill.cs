using UnityEngine;
using System.Collections;

// ★ 猪：幻猪の突進（2026-10-22）
//   プレイヤーが使う：狙った方向へ幻の猪を走らせる。通った敵にダメージ＋はじき飛ばす（プレイヤーは動かない）
//   敵が使う：猪本体が、土煙の予告のあとプレイヤーへ突っ込んでくる
//   Lv3：幻猪+1（2頭）／敵は突進の距離+30%　Lv5：止まった所で衝撃波
public class BoarChargeSkill : DragSkillBase
{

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
    public Color phantomColor = new Color(1f, 0.6f, 0.3f, 0.75f);

    [Header("=== 敵が使う時（猪本体が突っ込む） ===")]
    [Tooltip("突っ込む前の予告（秒）")]
    public float chargeWindup = 0.6f;
    [Tooltip("突っ込む距離")]
    public float enemyDistance = 5f;
    [Tooltip("突っ込む速さ")]
    public float enemySpeed = 9f;

    SpriteRenderer aim;

    // 敵が使う時：プレイヤーが突進の届く所にいる時だけ
    protected override bool AIWantsToCast() => NearestOpponent(enemyDistance * 1.2f) != null;

    // ─── 狙い（ドラッグ中の矢印）───
    protected override void OnDragStarted(Vector2 screenPos)
    {
        if (aim == null)
            aim = SkillFx.Make("BoarAim", SkillFx.Glow, CasterPosition, 1f, SkillFx.A(phantomColor, 0.5f), "Effect", 3, transform);
        aim.gameObject.SetActive(true);
    }

    protected override void OnDragging(Vector2 currentPos)
    {
        if (aim == null) return;
        Vector2 dir = (currentPos - dragStartPos);
        if (dir.sqrMagnitude < 1f) return;
        dir.Normalize();
        float len = distance * (LevelData != null ? LevelData.rangeMultiplier : 1f);
        aim.transform.position = CasterPosition + (Vector3)(dir * len * 0.5f);
        aim.transform.rotation = Quaternion.Euler(0, 0, Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg);
        float native = aim.sprite != null ? aim.sprite.bounds.size.x : 1f;
        aim.transform.localScale = new Vector3(len / native, 0.35f / native, 1f);
    }

    protected override void OnDragCancelled() { if (aim != null) aim.gameObject.SetActive(false); }
    protected override void OnDragEnded(Vector2 direction) { if (aim != null) aim.gameObject.SetActive(false); }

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
            shockwave: currentLevel >= 5, phantomSprite, phantomSize, phantomColor);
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
                    SkillEffects.Damage(c, damage);
                    hit = true;
                }
            t += Time.deltaTime;
            yield return null;
        }
        if (enemy != null) SkillParticles.Burst(enemy.transform.position, new Color(0.7f, 0.6f, 0.45f, 0.8f), 20, 3f, 0.6f, 0.22f);
        if (enemy != null && currentLevel >= 5) PhantomBoar.Shockwave(caster, enemy.transform.position, damage * 0.5f, phantomColor);
    }
}
