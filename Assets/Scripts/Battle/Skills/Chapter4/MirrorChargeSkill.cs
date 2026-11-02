using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

// ★ 4章：写し身の突撃（エルフの王子。2026-11-02）
//   自分と装備している武器の写し身を出し、狙った向きへ突撃させる。写し身は敵を引きつけながら進み（おとり）、
//   相手にぶつかった所で、写した武器が一斉に1回攻撃して消える（装備している武器それぞれの一撃の合計）
//   王子が使うと、王子の写し身が武器ごと突っ込んでくる。守りの武器で受けるか、近接の武器で写し身を壊す（当たると消える）
//   Lv3：突撃の距離+30%　Lv5：写し身が消える時、もう一度小さく攻撃する
public class MirrorChargeSkill : DragSkillBase
{
    public override void CollectHighlights(List<Component> into)
    {
        Vector2 d;
        if (!AimPreviewDirection(out d)) { Transform t = NearestOpponent(); d = t != null ? (Vector2)(t.position - CasterPosition) : Vector2.up; }
        d.Normalize();
        Vector2 o = CasterPosition;
        foreach (Component c in SkillEffects.OpponentsIn(caster, CasterPosition, LeveledRadius(distance) + 1f))
        {
            Vector2 p = (Vector2)c.transform.position - o;
            float along = Vector2.Dot(p, d);
            if (along > -0.5f && along <= LeveledRadius(distance) + 0.8f && Mathf.Abs(d.x * p.y - d.y * p.x) <= 1.0f) into.Add(c);
        }
    }
    protected override SkillCastFx.Motif CastMotif => SkillCastFx.Motif.Mirror;
    public override bool PlayerUsesRange => true;
    protected override EnemyPartsVisual.SkillPose EnemyPose => EnemyPartsVisual.SkillPose.Crouch;
    protected override float DefaultEnemyWindup => 0.8f;
    protected override MagicCircleTextures.Style? CastCircle => MagicCircleTextures.Style.Hex;
    protected override Color SkillColor => new Color(0.55f, 0.88f, 1f, 0.85f);

    [Header("=== 写し身の突撃 ===")]
    public float distance = 6f;
    public float speed = 7f;
    public float hitRadius = 1.3f;
    public float attractRadius = 5f;
    [Tooltip("敵（王子）の写し身の一撃（スキルのダメージに掛ける）")]
    public float enemyHitRate = 1.5f;

    public override void ShowAimPreview(bool on)
    {
        if (!on || !CasterAlive) { base.ShowAimPreview(false); return; }
        Transform t = NearestOpponent();
        Vector2 d = t != null ? (Vector2)(t.position - CasterPosition) : Vector2.up;
        AimPreview.ShowLane(CasterTransform, d, LeveledRadius(distance), 1.0f, endCircle: true, endRadius: hitRadius);
    }
    public override void UpdateAimPreview(Vector2 screenDirection) { if (screenDirection.sqrMagnitude > 4f) AimPreview.SetDirection(screenDirection); }
    protected override bool AIWantsToCast() => NearestOpponent(distance * 1.2f) != null;

    protected override void OnActivate()
    {
        Vector2 dir = fireDirection.sqrMagnitude > 0.0001f ? fireDirection.normalized : Vector2.up;
        float len = distance * Rng(LevelData) * (currentLevel >= 3 ? 1.3f : 1f);
        // 一斉攻撃のダメージ：プレイヤーは装備している武器の一撃の合計、敵はスキルのダメージ
        float burst = 0f;
        List<WeaponBase> weapons = new List<WeaponBase>();
        if (!IsEnemyCast)
        {
            WeaponSlotManager slots = WeaponSlotManager.Instance;
            if (slots != null)
                foreach (WeaponBase w in slots.ActiveWeapons)
                    if (w != null && w.gameObject.activeInHierarchy) { weapons.Add(w); burst += w.AllOutDamage(out _); }
            if (burst <= 0f) burst = CalculateDamage(LevelData);
        }
        else burst = CalculateDamage(LevelData) * enemyHitRate;
        MirrorGhost.Spawn(caster, CasterPosition, dir, len, speed, hitRadius, attractRadius, burst, currentLevel >= 5, weapons, SkillColor);
    }

    public override void Describe(List<(string label, string value)> o, SkillLevelData lv, int level)
    {
        o.Add(("突撃", $"{distance * Rng(lv) * (level >= 3 ? 1.3f : 1f):0.#}"));
        o.Add(("一斉攻撃", "武器の一撃の合計"));
        if (level >= 5) o.Add(("消える時", "もう一度"));
    }
}

// 突撃する写し身
public class MirrorGhost : MonoBehaviour
{
    ISkillCaster owner;
    bool enemySide, echo, done;
    Vector2 dir;
    float len, walked, speed, hitR, attractR, burst, guardCheck;
    Color tint;
    readonly List<SpriteRenderer> renderers = new List<SpriteRenderer>();
    readonly List<Transform> weaponGhosts = new List<Transform>();

    // 敵が向かう先（プレイヤーの写し身はおとり）
    static readonly List<MirrorGhost> all = new List<MirrorGhost>();
    public static Transform NearestFor(Vector3 pos, bool forEnemySide)
    {
        Transform best = null; float bd = float.MaxValue;
        foreach (MirrorGhost g in all)
        {
            if (g == null || g.done || g.enemySide == forEnemySide) continue;
            float d = Vector2.Distance(pos, g.transform.position);
            if (d <= g.attractR && d < bd) { bd = d; best = g.transform; }
        }
        return best;
    }
    void OnEnable() => all.Add(this);
    void OnDisable() => all.Remove(this);

    public static void Spawn(ISkillCaster owner, Vector3 from, Vector2 dir, float len, float speed, float hitR, float attractR,
        float burst, bool echo, List<WeaponBase> weapons, Color tint)
    {
        from.z = 0f;
        GameObject go = new GameObject(owner != null && owner.IsEnemySide ? "MirrorGhost_Enemy" : "MirrorGhost");
        go.transform.position = from;
        MirrorGhost g = go.AddComponent<MirrorGhost>();
        g.owner = owner; g.enemySide = owner != null && owner.IsEnemySide;
        g.dir = dir; g.len = len; g.speed = speed; g.hitR = hitR; g.attractR = attractR; g.burst = burst; g.echo = echo; g.tint = tint;
        g.CopyLook(owner != null ? owner.Transform : null);
        foreach (WeaponBase w in weapons)
        {
            SpriteRenderer src = w.GetComponent<SpriteRenderer>();
            if (src == null || src.sprite == null) continue;
            GameObject c = new GameObject("GhostWeapon");
            c.transform.SetParent(go.transform, false);
            c.transform.localPosition = w.transform.position - from;
            c.transform.localRotation = w.transform.rotation;
            c.transform.localScale = w.transform.lossyScale;
            SpriteRenderer r = c.AddComponent<SpriteRenderer>();
            r.sprite = src.sprite; r.color = tint; r.sortingLayerID = src.sortingLayerID; r.sortingOrder = src.sortingOrder;
            g.renderers.Add(r); g.weaponGhosts.Add(c.transform);
        }
        if (g.enemySide) go.tag = "Enemy";   // プレイヤーの武器の狙いになる
        CircleCollider2D col = go.AddComponent<CircleCollider2D>(); col.isTrigger = true; col.radius = 0.4f;
        Rigidbody2D rb = go.AddComponent<Rigidbody2D>(); rb.bodyType = RigidbodyType2D.Kinematic;
        SkillFx.Burst(from, 0.4f, 2f, tint, 0.4f, SkillFx.Glow);
    }

    void CopyLook(Transform source)
    {
        if (source == null) return;
        SortingGroup srcGroup = source.GetComponentInChildren<SortingGroup>();
        if (srcGroup != null) { SortingGroup sg = gameObject.AddComponent<SortingGroup>(); sg.sortingLayerID = srcGroup.sortingLayerID; sg.sortingOrder = srcGroup.sortingOrder; }
        foreach (SpriteRenderer src in source.GetComponentsInChildren<SpriteRenderer>())
        {
            if (!src.enabled || src.sprite == null || !src.gameObject.activeInHierarchy) continue;
            if (src.GetComponentInParent<WeaponBase>() != null) continue;
            if (src.name.StartsWith("HeldWeapon") || src.name.StartsWith("Charge") || src.name.StartsWith("Release")) continue;
            GameObject c = new GameObject(src.name);
            c.transform.SetParent(transform, false);
            c.transform.localPosition = source.InverseTransformPoint(src.transform.position);
            c.transform.localRotation = Quaternion.Inverse(source.rotation) * src.transform.rotation;
            c.transform.localScale = src.transform.lossyScale;
            SpriteRenderer r = c.AddComponent<SpriteRenderer>();
            r.sprite = src.sprite; r.flipX = src.flipX; r.flipY = src.flipY; r.sharedMaterial = src.sharedMaterial;
            r.sortingLayerID = src.sortingLayerID; r.sortingOrder = src.sortingOrder; r.color = src.color * tint;
            renderers.Add(r);
        }
    }

    void Update()
    {
        if (done) return;
        float step = speed * Time.deltaTime;
        walked += step;
        transform.position += (Vector3)(dir * step);
        for (int i = 0; i < weaponGhosts.Count; i++)
            weaponGhosts[i].RotateAround(transform.position, Vector3.forward, 360f * Time.deltaTime);
        if (Random.value < 0.5f) SkillParticles.Burst(transform.position, tint, 1, 0.8f, 0.3f, 0.08f);

        // 相手にぶつかった
        if (SkillEffects.OpponentsIn(owner, transform.position, 0.6f).Count > 0) { Strike(); return; }
        // 敵の写し身：プレイヤーの守りの武器・振っている近接の武器で壊れる
        if (enemySide)
        {
            guardCheck -= Time.deltaTime;
            if (guardCheck <= 0f)
            {
                guardCheck = 0.08f;
                WeaponSlotManager slots = WeaponSlotManager.Instance;
                if (slots != null)
                    foreach (WeaponBase w in slots.ActiveWeapons)
                    {
                        if (w == null || !w.gameObject.activeInHierarchy) continue;
                        bool guard = w.weaponType == WeaponType.Defense;
                        bool swing = w is MeleeWeapon && w.CurrentState == WeaponState.Firing;
                        if (!guard && !swing) continue;
                        if (Vector2.Distance(w.transform.position, transform.position) > 0.7f) continue;
                        MeleeImpactEffect.PlayParry(transform.position, transform.position - w.transform.position);
                        BattleEvents.RaisePlayerBlocked(transform.position);
                        Vanish(); return;
                    }
            }
        }
        if (walked >= len) Strike();
    }

    // 写した武器が一斉に1回攻撃
    void Strike()
    {
        Vector3 p = transform.position;
        SkillFx.Burst(p, 0.4f, hitR * 2.2f, tint, 0.4f, SkillFx.Glow);
        SkillParticles.Burst(p, tint, 24, 4f, 0.5f, 0.14f);
        CameraShake.Shake(0.08f, 0.15f);
        foreach (Component c in SkillEffects.OpponentsIn(owner, p, hitR))
        {
            SkillEffects.Damage(c, burst);
            SkillEffects.Push(c, c.transform.position - p, 1.5f);
            MeleeImpactEffect.PlaySlash(c.transform.position + Vector3.up * 0.15f, c.transform.position - p, WeaponElement.Magic, true);
        }
        if (echo)
        {
            foreach (Component c in SkillEffects.OpponentsIn(owner, p, hitR * 1.5f)) SkillEffects.Damage(c, burst * 0.4f);
            SkillFx.Burst(p, 0.3f, hitR * 3f, tint, 0.5f);
        }
        Vanish();
    }

    void Vanish()
    {
        done = true;
        SkillParticles.Burst(transform.position, tint, 10, 2f, 0.4f, 0.1f);
        Destroy(gameObject);
    }

    // 敵の写し身にプレイヤーの弾が当たった：壊れる
    void OnTriggerEnter2D(Collider2D other)
    {
        if (done) return;
        WeaponProjectile proj = other.GetComponent<WeaponProjectile>();
        if (proj == null || proj.isEnemyProjectile != enemySide) return;
        if (enemySide) { Vanish(); }
        else { Destroy(proj.gameObject); }   // プレイヤーの写し身は敵の弾を代わりに受ける
    }
}
