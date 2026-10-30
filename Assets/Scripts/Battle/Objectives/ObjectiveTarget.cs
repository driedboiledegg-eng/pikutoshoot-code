using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
// ★ 壊す置物（2026-10-30。WaveGoal.Destroy の Wave に置く：火薬の樽・水門の歯車など）
//   中身は「動かない敵」（EnemyController.isObjective）。だから武器・スキルが敵と同じように狙って攻撃できる
//   ・現れる時：上から落ちてきて、どすんと着く（土ぼこり）
//   ・いる間：足元に赤い印がゆっくり脈打つ（壊す物だとわかるように）。頭の上にHPのバー
//   ・当たった時：白く光って、少し震える
//   ・壊れた時：破片が飛び散る。爆発する物（explodeRadius）は、周りの敵を巻き込む
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
public class ObjectiveTarget : MonoBehaviour
{
    public static readonly List<ObjectiveTarget> Active = new List<ObjectiveTarget>();
    public static event System.Action<ObjectiveTarget> OnBroken;

    WaveObjective data;
    EnemyController enemy;
    SpriteRenderer body, marker, barBack, barFill;
    Collider2D col;
    Vector3 home;
    // 落ち着く場所（落ちてくる前から分かる。護衛の敵を周りに置くため）
    public Vector3 Home => home;
    float lastHp, flash, shake, born;
    bool landed;

    static Sprite pixel, pixelLeft;
    static Sprite Pixel
    {
        get
        {
            if (pixel != null) return pixel;
            Texture2D t = new Texture2D(1, 1) { filterMode = FilterMode.Point };
            t.SetPixel(0, 0, Color.white); t.Apply();
            return pixel = Sprite.Create(t, new Rect(0, 0, 1, 1), new Vector2(0.5f, 0.5f), 1f);
        }
    }
    // 左端を支点にした1点（HPのバーを左から縮めるため）
    static Sprite PixelLeft => pixelLeft != null ? pixelLeft : (pixelLeft = Sprite.Create(Pixel.texture, new Rect(0, 0, 1, 1), new Vector2(0f, 0.5f), 1f));

    public static ObjectiveTarget Spawn(WaveObjective o, Vector3 position, int index)
    {
        if (o == null || o.sprite == null) return null;
        GameObject go = new GameObject("Objective_" + o.sprite.name);
        go.SetActive(false);   // 設定が終わるまで EnemyController を動かさない
        go.tag = "Enemy";
        go.transform.position = position;

        SpriteRenderer sr = new GameObject("Body").AddComponent<SpriteRenderer>();
        sr.transform.SetParent(go.transform, false);
        sr.sprite = o.sprite;
        sr.transform.localScale = Vector3.one * Mathf.Max(0.1f, o.scale);
        RenderLayers.Set(sr, "Enemy");

        // 当たり判定：絵の大きさに合わせる（敵と同じ。触れるだけの判定、動かない体）
        Vector2 size = sr.bounds.size;
        CircleCollider2D col = go.AddComponent<CircleCollider2D>();
        col.isTrigger = true;
        col.radius = Mathf.Max(0.25f, Mathf.Min(size.x, size.y) * 0.45f);
        col.enabled = false;   // 落ちてきて着くまでは当たらない
        Rigidbody2D rb = go.AddComponent<Rigidbody2D>();
        rb.bodyType = RigidbodyType2D.Kinematic;
        rb.gravityScale = 0f;

        EnemyController ec = go.AddComponent<EnemyController>();
        ec.isObjective = true;
        // EnemyController の Awake がステージの HP の倍率を掛けるので、その分を先に割っておく（置物の HP は設定どおりにする）
        StageData stage = GameManager.Instance != null ? GameManager.Instance.currentStageData : null;
        float hpScale = stage != null ? Mathf.Max(0.1f, stage.enemyHpScale) : 1f;
        ec.maxHP = Mathf.Max(1f, o.hp) / hpScale;
        ec.defensePower = Mathf.Max(0f, o.defense);
        ec.moveSpeed = 0f;
        ec.goldDrop = 0;
        ec.damageTextPrefab = FindDamageText();

        ObjectiveTarget t = go.AddComponent<ObjectiveTarget>();
        t.data = o;
        t.enemy = ec;
        t.body = sr;
        t.col = col;
        t.home = position;
        t.born = Time.time + index * 0.18f;   // 何個もある時は、順に落ちてくる
        t.BuildMarker(size);
        t.BuildBar(size);
        go.SetActive(true);
        return t;
    }

    // ダメージの数字：いま出ている敵の物を借りる
    static GameObject FindDamageText()
    {
        foreach (EnemyController e in EnemyController.Active)
            if (e != null && e.damageTextPrefab != null) return e.damageTextPrefab;
        return null;
    }

    void BuildMarker(Vector2 size)
    {
        marker = new GameObject("Marker").AddComponent<SpriteRenderer>();
        marker.transform.SetParent(transform, false);
        marker.sprite = SkillFx.Glow;
        RenderLayers.Set(marker, "MidBackground");
        marker.sortingOrder = 25;
        float w = Mathf.Max(0.8f, size.x * 1.3f);
        float native = marker.sprite != null ? marker.sprite.bounds.size.x : 1f;
        marker.transform.localPosition = new Vector3(0f, -size.y * 0.42f, 0f);
        marker.transform.localScale = new Vector3(w / native, w * 0.4f / native, 1f);
        marker.color = new Color(1f, 0.3f, 0.2f, 0f);
    }

    void BuildBar(Vector2 size)
    {
        float w = Mathf.Clamp(size.x * 0.9f, 0.6f, 1.6f);
        float y = size.y * 0.55f + 0.18f;
        barBack = MakeBar("BarBack", new Color(0.08f, 0.04f, 0.03f, 0.85f), w + 0.06f, 0.14f, y, 40);
        barFill = MakeBar("BarFill", new Color(1f, 0.62f, 0.2f, 1f), w, 0.08f, y, 41);
        barFill.transform.localPosition = new Vector3(-w * 0.5f, y, 0f);
    }

    SpriteRenderer MakeBar(string name, Color c, float w, float h, float y, int order)
    {
        SpriteRenderer r = new GameObject(name).AddComponent<SpriteRenderer>();
        r.transform.SetParent(transform, false);
        r.sprite = Pixel;
        RenderLayers.Set(r, "Effect");
        r.sortingOrder = order;
        r.color = c;
        r.transform.localPosition = new Vector3(0f, y, 0f);
        r.transform.localScale = new Vector3(w, h, 1f);
        if (name == "BarFill") r.sprite = PixelLeft;   // 左端を支点にして縮める
        return r;
    }

    void OnEnable() { if (!Active.Contains(this)) Active.Add(this); }
    void OnDisable() => Active.Remove(this);

    void Start()
    {
        lastHp = enemy != null ? enemy.maxHP : 0f;
        SetVisible(false);
        StartCoroutine(Land());
    }

    void SetVisible(bool on)
    {
        if (body != null) body.enabled = on;
        if (barBack != null) barBack.enabled = on;
        if (barFill != null) barFill.enabled = on;
    }

    // 上から落ちてきて、どすんと着く
    IEnumerator Land()
    {
        while (Time.time < born) yield return null;
        SetVisible(true);
        Transform b = body.transform;
        const float fall = 0.32f;
        float t = 0f;
        while (t < fall)
        {
            t += Time.deltaTime;
            float k = Mathf.Clamp01(t / fall);
            b.localPosition = new Vector3(0f, Mathf.Lerp(3.5f, 0f, k * k), 0f);
            yield return null;
        }
        b.localPosition = Vector3.zero;
        landed = true;
        if (col != null) col.enabled = true;
        Vector3 foot = transform.position + new Vector3(0f, -body.bounds.size.y * 0.4f, 0f);
        SkillParticles.Burst(foot, new Color(0.75f, 0.62f, 0.5f, 0.8f), 14, 2.2f, 0.45f, 0.12f);
        SkillFx.Burst(foot, 0.3f, 1.6f, new Color(1f, 0.85f, 0.7f, 0.5f), 0.3f);
        CameraShake.Shake(0.06f, 0.12f);
        // 着いた時に少しつぶれて戻る
        t = 0f;
        Vector3 s0 = b.localScale;
        while (t < 0.18f)
        {
            t += Time.deltaTime;
            float k = Mathf.Sin(Mathf.Clamp01(t / 0.18f) * Mathf.PI);
            b.localScale = new Vector3(s0.x * (1f + 0.12f * k), s0.y * (1f - 0.12f * k), 1f);
            yield return null;
        }
        b.localScale = s0;
    }

    void Update()
    {
        if (enemy == null) return;
        float hp = enemy.GetCurrentHP();
        if (hp < lastHp - 0.01f) { flash = 0.1f; shake = 0.12f; }
        lastHp = hp;

        if (barFill != null)
        {
            float w = barBack.transform.localScale.x - 0.06f;
            float r = Mathf.Clamp01(hp / Mathf.Max(1f, enemy.maxHP));
            barFill.transform.localScale = new Vector3(w * r, barFill.transform.localScale.y, 1f);
            barFill.color = Color.Lerp(new Color(1f, 0.25f, 0.15f), new Color(1f, 0.62f, 0.2f), r);
        }

        if (marker != null)
        {
            float a = landed ? 0.35f + 0.2f * Mathf.Sin((Time.time - born) * 3.5f) : 0f;
            marker.color = new Color(1f, 0.3f, 0.2f, a);
        }

        if (body != null && landed)
        {
            flash = Mathf.Max(0f, flash - Time.deltaTime);
            shake = Mathf.Max(0f, shake - Time.deltaTime);
            body.color = flash > 0f ? new Color(1f, 0.75f, 0.75f) : Color.white;
            body.transform.localPosition = shake > 0f ? (Vector3)(Random.insideUnitCircle * 0.05f) : Vector3.zero;
        }
    }

    // 壊れた後の絵を、その場に残す（地面と一緒に流れて、画面の外で消える）
    void LeaveDebris()
    {
        if (data == null || data.brokenSprite == null || body == null) return;
        SpriteRenderer d = new GameObject("Debris_" + data.brokenSprite.name).AddComponent<SpriteRenderer>();
        d.sprite = data.brokenSprite;
        RenderLayers.Set(d, "Enemy");
        d.sortingOrder = -1;
        d.transform.position = transform.position;
        d.transform.localScale = body.transform.lossyScale;
        GroundTileGenerator g = FindObjectOfType<GroundTileGenerator>();
        if (g != null && g.GridTransform != null) d.transform.SetParent(g.GridTransform, true);
        Destroy(d.gameObject, 30f);
    }

    // EnemyController.Die から呼ばれる
    public void Broken()
    {
        Vector3 p = transform.position;
        Color dust = new Color(0.8f, 0.68f, 0.55f, 0.9f);
        SkillParticles.Burst(p, dust, 22, 3.5f, 0.6f, 0.14f, 6f);
        HitEffectManager.PlayKillEffect(p);
        LeaveDebris();
        CameraShake.Shake(0.1f, 0.18f);
        Sound.PlayFirst(Sound.BossDeath, Sound.EnemyDeath, 0.9f);

        if (data != null && data.explodeRadius > 0f)
        {
            Color fire = new Color(1f, 0.55f, 0.2f, 0.9f);
            SkillFx.Burst(p, 0.4f, data.explodeRadius * 2f, fire, 0.4f, SkillFx.Glow);
            SkillFx.Burst(p, 0.3f, data.explodeRadius * 2.2f, new Color(1f, 0.85f, 0.5f, 0.8f), 0.35f);
            SkillParticles.Burst(p, fire, 30, 5f, 0.5f, 0.16f);
            CameraShake.Shake(0.22f, 0.3f);
            List<EnemyController> hit = new List<EnemyController>();
            foreach (EnemyController e in EnemyController.Active)
            {
                if (e == null || e == enemy || e.isObjective || e.IsDeadNow) continue;
                if (Vector2.Distance(p, e.transform.position) <= data.explodeRadius) hit.Add(e);
            }
            foreach (EnemyController e in hit)
            {
                e.TakeDamage(data.explodeDamage);
                e.OnMeleeHit(e.transform.position - p, false, 2f);
            }
        }
        OnBroken?.Invoke(this);
    }
}
