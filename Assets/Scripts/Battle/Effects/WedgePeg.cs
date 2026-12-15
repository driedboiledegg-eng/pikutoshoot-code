using UnityEngine;

// ★ 2026-12-15 楔の結界（樹の巫女）の楔：小さな葉の魔法陣の上で、正四面体のクリスタルがくるくる回る（SpinCrystal。開発者「杭は世界観に合わない」）。中身は「動かない敵」（EnemyController.isObjective）なので、
//   武器・スキルで叩いて壊せる。1 本でも壊れると結界が消える（WedgeWardSkill が見る）。
//   自分（プレイヤー）が使う時の楔は絵だけ（壊れない）なので、これは使わない
public class WedgePeg : MonoBehaviour
{
    EnemyController enemy;
    SpriteRenderer body, barBack, barFill;
    SpinCrystal crystal;
    MagicCircleFx circle;
    Color color;
    float lastHp, flash, born;
    bool quiet;

    public bool Broken => enemy == null || enemy.IsDeadNow;

    public static WedgePeg Spawn(Vector3 pos, float hp, Color color)
    {
        GameObject go = new GameObject("WedgePeg");
        go.SetActive(false);   // 設定が終わるまで EnemyController を動かさない
        go.tag = "Enemy";
        go.transform.position = new Vector3(pos.x, pos.y, 0f);

        SpinCrystal cr = SpinCrystal.Make(go.transform, go.transform.position + Vector3.up * WedgeWardSkill.CrystalLift, color, WedgeWardSkill.CrystalSize);
        SpriteRenderer sr = cr.Renderer;

        CircleCollider2D col = go.AddComponent<CircleCollider2D>();
        col.isTrigger = true;
        col.radius = 0.26f;
        col.offset = new Vector2(0f, WedgeWardSkill.CrystalLift);
        Rigidbody2D rb = go.AddComponent<Rigidbody2D>();
        rb.bodyType = RigidbodyType2D.Kinematic;
        rb.gravityScale = 0f;

        EnemyController ec = go.AddComponent<EnemyController>();
        ec.isObjective = true;
        StageData stage = GameManager.Instance != null ? GameManager.Instance.currentStageData : null;
        float hpScale = stage != null ? Mathf.Max(0.1f, stage.enemyHpScale) : 1f;
        ec.maxHP = Mathf.Max(1f, hp) / hpScale;   // Awake が面の倍率を掛けるので先に割る
        ec.defensePower = 0f;
        ec.moveSpeed = 0f;
        ec.goldDrop = 0;
        foreach (EnemyController e in EnemyController.Active)
            if (e != null && e.damageTextPrefab != null) { ec.damageTextPrefab = e.damageTextPrefab; break; }

        WedgePeg p = go.AddComponent<WedgePeg>();
        p.enemy = ec; p.body = sr; p.crystal = cr; p.color = color; p.born = Time.time;
        p.circle = MagicCircleFx.Spawn(go.transform.position, WedgeWardSkill.PegCircle, SkillFx.A(color, 0.85f), MagicCircleTextures.Style.Leaf, 999f, go.transform, "Shadow", 11, buildTime: 0.15f);
        p.BuildBar();
        go.SetActive(true);
        return p;
    }

    void BuildBar()
    {
        barBack = SkillFx.Make("BarBack", SkillFx.Square, transform.position, 1f, new Color(0.05f, 0.1f, 0.05f, 0.85f), "Effect", 40, transform);
        barFill = SkillFx.Make("BarFill", SkillFx.Square, transform.position, 1f, color, "Effect", 41, transform);
        barBack.transform.localPosition = new Vector3(0f, 0.95f, 0f);
        barFill.transform.localPosition = new Vector3(0f, 0.95f, 0f);
        Size(barBack, 0.5f, 0.09f);
        Size(barFill, 0.44f, 0.05f);
    }
    static void Size(SpriteRenderer r, float w, float h)
    {
        Vector2 n = r.sprite.bounds.size;
        r.transform.localScale = new Vector3(w / n.x, h / n.y, 1f);
    }

    void Start() { lastHp = enemy != null ? enemy.maxHP : 0f; }

    void Update()
    {
        if (enemy == null) return;
        float hp = enemy.GetCurrentHP();
        if (hp < lastHp - 0.01f) { flash = 0.1f; SkillParticles.Burst(transform.position + Vector3.up * 0.4f, new Color(0.75f, 0.6f, 0.4f, 0.9f), 3, 1.4f, 0.3f, 0.06f, 2f); }
        lastHp = hp;
        float r = Mathf.Clamp01(hp / Mathf.Max(1f, enemy.maxHP));
        if (barFill != null)
        {
            Size(barFill, 0.44f * r, 0.05f);
            barFill.transform.localPosition = new Vector3(-0.22f * (1f - r), 0.95f, 0f);
        }
        flash = Mathf.Max(0f, flash - Time.deltaTime);
        if (body != null) body.color = flash > 0f ? new Color(1f, 0.75f, 0.75f) : Color.white;
    }

    // 結界が終わった時：静かに土へ沈む（壊れた扱いにしない）
    public void Remove()
    {
        quiet = true;
        SkillParticles.Burst(transform.position + Vector3.up * WedgeWardSkill.CrystalLift, Color.Lerp(color, Color.white, 0.4f), 6, 1.2f, 0.35f, 0.06f, -0.5f);
        Destroy(gameObject);
    }

    // 武器で壊された時（EnemyController.Die が消す）：木っ端と葉が散る
    void OnDestroy()
    {
        if (circle != null) circle.Close();
        if (quiet || enemy == null || !enemy.IsDeadNow) return;
        Vector3 p = transform.position + Vector3.up * WedgeWardSkill.CrystalLift;
        SkillParticles.Burst(p, Color.Lerp(color, Color.white, 0.6f), 14, 3f, 0.45f, 0.08f, 2f);   // クリスタルが砕ける
        SkillParticles.Burst(p, Color.Lerp(color, Color.white, 0.3f), 8, 2.2f, 0.5f, 0.07f, 1f);
        SkillFx.Burst(p, 0.3f, 1.3f, SkillFx.A(Color.white, 0.85f), 0.2f);
        CameraShake.Shake(0.06f, 0.12f);
        Sound.Play(Sound.EnemyDeath, 0.8f);
    }
}
