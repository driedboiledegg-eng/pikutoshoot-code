using System.Collections.Generic;
using UnityEngine;

// ★ 7章：フィールド（範囲を置いて、その中だけ決まりを変える。2026-11-02）
//   Poison   毒霧：中の相手に毒が重なる（0.8秒ごとに1つ。最大 maxStacks）
//   Prison   牢獄：中の相手は遅くなり、外へ出られない（プレイヤーが受けると、中の武器が遅くなる）
//   Ink      墨の帳：外から飛び込む相手の遠距離の弾が消える
//   Lava     溶岩溜まり：中の相手に強い持続ダメージ。使い手は毎秒最大HPの1%を失う
//   Execution 処刑場：中のHPが20%以下の相手をすぐ倒す（ボスは除く。プレイヤー本人には効かない）
//   Swamp    猛毒の沼：広がり続け、毒は10まで重なる
//   Table    対等の卓：中では数の差が消える（Chapter7Field が読む：プレイヤーの武器は2本だけ／敵は1体ずつしか攻撃できない）
public class FieldZone : MonoBehaviour
{
    public enum Kind { Poison, Prison, Ink, Lava, Execution, Swamp, Table, Vampiric, Trial, Rain, Gravity }   // Vampiric・Trial は8章、Rain・Gravity は10章（魔弾の豪雨・重力井戸）
    public static readonly List<FieldZone> all = new List<FieldZone>();

    public Kind kind;
    public bool enemySide;
    public float radius, until, tickDamage, growPerSecond;
    public int maxStacks = 5;
    public Transform follow;
    ISkillCaster owner;
    float tick;
    SpriteRenderer ring;
    MagicCircleFx circle;

    public static FieldZone Spawn(ISkillCaster owner, Kind kind, Vector3 at, float radius, float seconds, float tickDamage, Sprite look, Color color, Transform follow = null)
    {
        at.z = 0f;
        GameObject go = new GameObject($"Field_{kind}");
        go.transform.position = at;
        FieldZone z = go.AddComponent<FieldZone>();
        z.owner = owner; z.enemySide = owner != null && owner.IsEnemySide; z.kind = kind; z.radius = radius; z.until = Time.time + seconds;
        z.tickDamage = tickDamage; z.follow = follow;
        z.ring = go.AddComponent<SpriteRenderer>();
        z.ring.sprite = look != null ? look : SkillFx.Glow;
        z.ring.color = new Color(color.r, color.g, color.b, 0.45f);
        RenderLayers.Set(z.ring, "Effect"); z.ring.sortingOrder = 4;
        z.Resize();
        SkillFx.Burst(at, 0.4f, radius * 2.2f, color, 0.5f, SkillFx.Glow);
        all.Add(z);
        return z;
    }

    void Resize()
    {
        if (ring == null || ring.sprite == null) return;
        float k = radius * 2f / Mathf.Max(0.01f, ring.sprite.bounds.size.x);
        transform.localScale = new Vector3(k, k, 1f);
    }

    public bool Contains(Vector3 p) => Vector2.Distance(p, transform.position) <= radius;

    // 使い手から見た「相手」が中にいるか
    List<Component> Opponents() => SkillEffects.OpponentsIn(owner, transform.position, radius);

    void Update()
    {
        if (Time.time >= until) { Destroy(gameObject); return; }
        if (follow != null) transform.position = follow.position;
        if (growPerSecond > 0f) { radius += growPerSecond * Time.deltaTime; Resize(); }
        tick += Time.deltaTime;
        if (ring != null) ring.transform.Rotate(0f, 0f, 12f * Time.deltaTime);

        switch (kind)
        {
            case Kind.Prison: Prison(); break;
            case Kind.Ink: Ink(); break;
            case Kind.Gravity: Gravity(); break;
        }
        if (tick < (kind == Kind.Lava ? 0.4f : 0.8f)) return;
        tick = 0f;
        switch (kind)
        {
            case Kind.Poison:
            case Kind.Swamp:
                foreach (Component c in Opponents()) Chapter7Hits.AddPoison(c, tickDamage, maxStacks);
                break;
            case Kind.Lava:
                foreach (Component c in Opponents()) SkillEffects.Damage(c, tickDamage);
                if (owner != null && owner.IsAlive) owner.PayHP(owner.MaxHP * 0.004f);
                SkillParticles.Burst(transform.position + (Vector3)(Random.insideUnitCircle * radius), new Color(1f, 0.5f, 0.15f, 0.9f), 3, 1.5f, 0.4f, 0.1f, 1f);
                break;
            case Kind.Rain:
                foreach (Component c in Opponents())
                {
                    SkillEffects.Damage(c, tickDamage);
                    Vector3 at = c.transform.position + Vector3.up * 1.5f;
                    Chapter4Runner.Line(at, c.transform.position, new Color(0.6f, 0.7f, 1f, 0.9f), 0.05f, 0.15f);
                }
                for (int i = 0; i < 3; i++)
                    SkillParticles.Burst(transform.position + (Vector3)(Random.insideUnitCircle * radius) + Vector3.up * 0.5f, new Color(0.6f, 0.7f, 1f, 0.9f), 2, 2f, 0.3f, 0.08f, -4f);
                break;
            case Kind.Vampiric:
                foreach (Component c in Opponents())
                {
                    SkillEffects.Damage(c, tickDamage);
                    if (owner != null && owner.IsAlive) owner.Heal(tickDamage * 0.3f);
                    Chapter4Runner.Line(c.transform.position, owner != null ? owner.Position : transform.position, new Color(0.9f, 0.2f, 0.3f, 0.6f), 0.04f, 0.3f);
                }
                break;
            case Kind.Execution:
                foreach (Component c in Opponents())
                {
                    if (!(c is EnemyController e) || e.IsDeadNow || e.isObjective || SkillEffects.IsBoss(e)) continue;
                    if (e.HPRatio > 0.2f) continue;
                    SkillFx.Burst(e.transform.position, 0.3f, 1.4f, new Color(1f, 0.3f, 0.3f, 0.9f), 0.3f);
                    e.TakeDamage(e.maxHP * 2f, 1f, true, WeaponElement.Physical);
                }
                break;
        }
    }

    // 牢獄：中の相手は遅く、外へ出られない
    void Prison()
    {
        foreach (Component c in Opponents())
        {
            if (c is EnemyController e)
            {
                if (e.isObjective) continue;
                e.ApplySlow(0.5f, 0.5f);
                Vector2 rel = e.transform.position - transform.position;
                if (rel.magnitude > radius - 0.2f) e.transform.position = transform.position + (Vector3)(rel.normalized * (radius - 0.2f));
            }
            else if (c is PlayerController pc) SkillStatus.Of(pc).Keep(this, 0.3f, speed: 0.5f);
        }
    }

    // 重力井戸：中の相手と相手の弾を中心へ引き寄せる（プレイヤーが受けると武器が遅くなる）
    void Gravity()
    {
        Vector3 c = transform.position;
        foreach (Component o in Opponents())
        {
            if (o is EnemyController e) { if (!e.isObjective) e.transform.position = Vector3.MoveTowards(e.transform.position, c, 1.6f * Time.deltaTime); }
            else if (o is PlayerController pc) SkillStatus.Of(pc).Keep(this, 0.3f, speed: 0.5f);
        }
        for (int i = WeaponProjectile.Active.Count - 1; i >= 0; i--)
        {
            WeaponProjectile p = WeaponProjectile.Active[i];
            if (p == null || p.isEnemyProjectile == enemySide || !Contains(p.transform.position)) continue;
            p.Steer(c - p.transform.position, 6f);
            if (Vector2.Distance(p.transform.position, c) < 0.4f) Destroy(p.gameObject);
        }
        if (Random.value < 0.3f) SkillParticles.Burst(c + (Vector3)(Random.insideUnitCircle * radius), new Color(0.5f, 0.3f, 0.7f, 0.8f), 1, -2f, 0.4f, 0.07f);
    }

    // 墨の帳：外から飛び込む相手の弾が消える
    void Ink()
    {
        for (int i = WeaponProjectile.Active.Count - 1; i >= 0; i--)
        {
            WeaponProjectile p = WeaponProjectile.Active[i];
            if (p == null || p.isEnemyProjectile == enemySide) continue;
            if (!Contains(p.transform.position)) continue;
            SkillParticles.Burst(p.transform.position, new Color(0.15f, 0.15f, 0.2f, 0.9f), 5, 1.5f, 0.3f, 0.08f);
            Destroy(p.gameObject);
        }
    }

    void OnDestroy() => all.Remove(this);

    // この種類のフィールドに p が入っているか（enemySide：その側が置いた物）
    public static bool Inside(Kind kind, Vector3 p, bool enemySide)
    {
        foreach (FieldZone z in all) if (z != null && z.kind == kind && z.enemySide == enemySide && z.Contains(p)) return true;
        return false;
    }

    // 対等の卓の中か（side：その側が置いた卓）
    public static FieldZone TableAt(Vector3 p, bool enemySide)
    {
        foreach (FieldZone z in all) if (z != null && z.kind == Kind.Table && z.enemySide == enemySide && z.Contains(p)) return z;
        return null;
    }
}
