using System.Collections.Generic;
using UnityEngine;

// ★ 4章：ボイラー人形（人形技師。2026-11-02）
//   狙った向きへ、小さなボイラーの人形が歩いていく。歩いた距離が長いほど大きく爆発する（最大 maxRadius）。
//   途中で相手に触れるか、相手の弾を受けると、その場で（小さく）爆発する
//   敵が使うと、人形がプレイヤーへ歩いてくる。守りの武器・振っている近接の武器・遠距離の弾で早めに壊せば、遠くで小さく爆発するだけ
//   Lv3：歩く距離+20%　Lv5：人形が2体
public class BoilerDollSkill : DragSkillBase
{
    public override void CollectHighlights(List<Component> into) { }
    protected override SkillCastFx.Motif CastMotif => SkillCastFx.Motif.Summon;
    public override bool PlayerUsesRange => true;
    protected override EnemyPartsVisual.SkillPose EnemyPose => EnemyPartsVisual.SkillPose.Point;
    protected override MagicCircleTextures.Style? CastCircle => MagicCircleTextures.Style.Rune;
    protected override Color SkillColor => new Color(1f, 0.6f, 0.25f, 0.9f);

    [Header("=== ボイラー人形 ===")]
    public Sprite dollSprite;
    public float dollSize = 0.7f;
    public float walkSpeed = 1.6f;
    [Tooltip("歩く距離（レベルの rangeMultiplier を掛ける）")]
    public float distance = 6f;
    [Tooltip("歩き切った時の爆発の半径（画面の3分の1くらい）")]
    public float maxRadius = 2.4f;
    public float minRadius = 0.8f;

    public override void ShowAimPreview(bool on)
    {
        if (!on || !CasterAlive) { base.ShowAimPreview(false); return; }
        Transform t = NearestOpponent();
        Vector2 d = t != null ? (Vector2)(t.position - CasterPosition) : Vector2.up;
        AimPreview.ShowLane(CasterTransform, d, LeveledRadius(distance), 0.6f, endCircle: true, endRadius: maxRadius);
    }
    public override void UpdateAimPreview(Vector2 screenDirection) { if (screenDirection.sqrMagnitude > 4f) AimPreview.SetDirection(screenDirection); }
    protected override bool AIWantsToCast() => NearestOpponent(distance * 1.1f) != null;

    protected override void OnActivate()
    {
        float damage = CalculateDamage(LevelData);
        float len = distance * Rng(LevelData) * (currentLevel >= 3 ? 1.2f : 1f);
        Vector2 dir = fireDirection.sqrMagnitude > 0.0001f ? fireDirection.normalized : Vector2.up;
        Vector3 from = CasterPosition + (Vector3)(dir * 0.5f);
        BoilerDoll.Spawn(caster, from, dir, len, walkSpeed, damage, minRadius, maxRadius, dollSprite, dollSize);
        if (currentLevel >= 5)
        {
            Vector2 side = new Vector2(-dir.y, dir.x);
            BoilerDoll.Spawn(caster, from + (Vector3)(side * 0.6f), dir, len, walkSpeed, damage, minRadius, maxRadius, dollSprite, dollSize);
        }
    }

    public override void Describe(List<(string label, string value)> o, SkillLevelData lv, int level)
    {
        o.Add(("歩く", $"{distance * Rng(lv) * (level >= 3 ? 1.2f : 1f):0.#}"));
        o.Add(("爆発", $"{minRadius:0.#}〜{maxRadius:0.#}"));
        if (level >= 5) o.Add(("人形", "2体"));
    }
}

// 歩く人形
public class BoilerDoll : MonoBehaviour
{
    ISkillCaster owner;
    bool enemySide;
    Vector2 dir;
    float len, walked, speed, damage, minR, maxR, bob, guardCheck;
    SpriteRenderer sr;

    static readonly Color Fire = new Color(1f, 0.55f, 0.2f, 0.9f);

    public static void Spawn(ISkillCaster owner, Vector3 from, Vector2 dir, float len, float speed, float damage,
        float minR, float maxR, Sprite sprite, float size)
    {
        from.z = 0f;
        GameObject go = new GameObject(owner != null && owner.IsEnemySide ? "BoilerDoll_Enemy" : "BoilerDoll");
        go.transform.position = from;
        BoilerDoll d = go.AddComponent<BoilerDoll>();
        d.owner = owner; d.enemySide = owner != null && owner.IsEnemySide;
        d.dir = dir; d.len = len; d.speed = speed; d.damage = damage; d.minR = minR; d.maxR = maxR;
        d.sr = go.AddComponent<SpriteRenderer>();
        d.sr.sprite = sprite;
        RenderLayers.Set(d.sr, "Effect");
        d.sr.sortingOrder = 25;
        if (sprite != null)
        {
            float k = size / Mathf.Max(0.01f, sprite.bounds.size.y);
            go.transform.localScale = new Vector3(k, k, 1f);
        }
        if (d.enemySide) go.tag = "Enemy";   // プレイヤーの武器の狙いになる
        CircleCollider2D col = go.AddComponent<CircleCollider2D>();
        col.isTrigger = true; col.radius = 0.3f;
        Rigidbody2D rb = go.AddComponent<Rigidbody2D>(); rb.bodyType = RigidbodyType2D.Kinematic;
    }

    float Radius => Mathf.Lerp(minR, maxR, Mathf.Clamp01(walked / len));

    void Update()
    {
        float step = speed * Time.deltaTime;
        walked += step;
        bob += Time.deltaTime * 12f;
        transform.position += (Vector3)(dir * step);
        transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Sin(bob) * 8f);
        if (sr != null) sr.color = Color.Lerp(Color.white, new Color(1f, 0.5f, 0.4f), Mathf.Clamp01(walked / len) * (0.5f + 0.5f * Mathf.Sin(bob * 2f)));
        if (Random.value < 0.4f) SkillParticles.Burst(transform.position + Vector3.up * 0.3f, new Color(0.95f, 0.95f, 1f, 0.6f), 1, 1f, 0.4f, 0.1f, -1f);

        // 相手に触れたら爆発
        foreach (Component c in SkillEffects.OpponentsIn(owner, transform.position, 0.45f)) { Explode(); return; }
        // 相手の弾を受けたら、その場で爆発
        foreach (WeaponProjectile p in WeaponProjectile.Active)
        {
            if (p == null || p.isEnemyProjectile == enemySide) continue;
            if (Vector2.Distance(p.transform.position, transform.position) > 0.4f) continue;
            Destroy(p.gameObject); Explode(); return;
        }
        // 敵の人形：プレイヤーの守りの武器・振っている近接の武器が壊す
        if (enemySide)
        {
            guardCheck -= Time.deltaTime;
            if (guardCheck <= 0f)
            {
                guardCheck = 0.1f;
                WeaponSlotManager slots = WeaponSlotManager.Instance;
                if (slots != null)
                    foreach (WeaponBase w in slots.ActiveWeapons)
                    {
                        if (w == null || !w.gameObject.activeInHierarchy) continue;
                        bool guard = w.weaponType == WeaponType.Defense;
                        bool swing = w is MeleeWeapon && w.CurrentState == WeaponState.Firing;
                        if (!guard && !swing) continue;
                        if (Vector2.Distance(w.transform.position, transform.position) > 0.6f) continue;
                        MeleeImpactEffect.PlayParry(transform.position, transform.position - w.transform.position);
                        BattleEvents.RaisePlayerBlocked(transform.position);
                        Explode(); return;
                    }
            }
        }
        if (walked >= len) Explode();
    }

    void Explode()
    {
        float r = Radius;
        Vector3 p = transform.position;
        SkillFx.Burst(p, 0.4f, r * 2.2f, Fire, 0.4f, SkillFx.Glow);
        SkillFx.Burst(p, 0.3f, r * 2.4f, new Color(1f, 0.85f, 0.5f, 0.85f), 0.35f);
        SkillParticles.Burst(p, Fire, Mathf.RoundToInt(12 + 20 * r / maxR), 4f, 0.5f, 0.15f);
        CameraShake.Shake(0.05f + 0.1f * r / maxR, 0.2f);
        Sound.PlayFirst("explosion", Sound.EnemyHit, 0.9f);
        float dmg = damage * Mathf.Lerp(0.5f, 1.5f, Mathf.Clamp01(walked / len));
        foreach (Component c in SkillEffects.OpponentsIn(owner, p, r))
        {
            SkillEffects.Damage(c, dmg);
            SkillEffects.Push(c, c.transform.position - p, 2f);
        }
        // 爆風は相手の弾を消す
        for (int i = WeaponProjectile.Active.Count - 1; i >= 0; i--)
        {
            WeaponProjectile w = WeaponProjectile.Active[i];
            if (w == null || w.isEnemyProjectile == enemySide) continue;
            if (Vector2.Distance(w.transform.position, p) <= r) Destroy(w.gameObject);
        }
        Destroy(gameObject);
    }
}
