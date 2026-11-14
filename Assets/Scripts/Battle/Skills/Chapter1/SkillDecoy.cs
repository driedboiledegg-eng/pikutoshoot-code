using UnityEngine;
using UnityEngine.Rendering;
using System.Collections.Generic;

// ★ 狐の「化かし」の分身（おとり）（2026-10-22）
//   ・プレイヤーの分身：近くの敵は、プレイヤーではなく分身へ向かう（EnemyController.MoveTarget）
//   ・敵の分身：タグ「Enemy」なので、プレイヤーの武器が分身も狙う。プレイヤーの弾が当たると消える
public class SkillDecoy : MonoBehaviour
{
    static readonly List<SkillDecoy> all = new List<SkillDecoy>();

    ISkillCaster owner;
    bool enemySide;
    // ★ 本体から分かれて出てくる（2026-10-22）
    Vector3 emergeFrom, emergeTo;
    const float EmergeTime = 0.5f;
    float attractRadius, lifetime, timer, moveSpeed, popDamage, sway;
    bool popped;
    SpriteRenderer[] renderers;
    Color tint = new Color(1f, 1f, 1f, 0.6f);

    // 敵が向かう先：近くにあるプレイヤーの分身（無ければ null）
    public static Transform NearestFor(Vector3 pos, bool forEnemySide)
    {
        Transform best = null;
        float bestDist = float.MaxValue;
        foreach (SkillDecoy d in all)
        {
            if (d == null || d.popped || d.enemySide == forEnemySide) continue;
            float dist = Vector2.Distance(pos, d.transform.position);
            if (dist <= d.attractRadius && dist < bestDist) { bestDist = dist; best = d.transform; }
        }
        return best;
    }

    // ★ 2026-10-26：敵の分身（タグ Enemy）のうち、maxRange より近い物（プレイヤーの武器・スキルが狙う。無ければ null）
    public static Transform NearestEnemySide(Vector3 pos, float maxRange)
    {
        Transform best = null;
        float bd = maxRange;
        foreach (SkillDecoy d in all)
        {
            if (d == null || d.popped || !d.enemySide) continue;
            float dist = Vector2.Distance(pos, d.transform.position);
            if (dist < bd) { bd = dist; best = d.transform; }
        }
        return best;
    }

    public static void AddEnemySide(List<GameObject> list)
    {
        foreach (SkillDecoy d in all)
            if (d != null && !d.popped && d.enemySide) list.Add(d.gameObject);
    }

    // ★ 近くのプレイヤーの分身（身代わりの群れ）
    public static SkillDecoy NearestPlayerSide(Vector3 pos, float radius)
    {
        SkillDecoy best = null;
        float bd = radius;
        foreach (SkillDecoy d in all)
        {
            if (d == null || d.popped || d.enemySide) continue;
            float dist = Vector2.Distance(pos, d.transform.position);
            if (dist <= bd) { bd = dist; best = d; }
        }
        return best;
    }

    // 代わりに攻撃を受けて消える
    public void Absorb() => Pop();
    public bool Alive => !popped && this != null;

    // 使い手の姿を写して分身を作る
    //   from：本体の位置（ここから pos へ分かれて出てくる）
    public static SkillDecoy Spawn(ISkillCaster owner, Vector3 from, Vector3 pos, float lifetime, float attractRadius,
                                   float moveSpeed, float popDamage)
    {
        GameObject obj = new GameObject("FoxDecoy_Auto");
        obj.transform.position = from;
        SkillDecoy d = obj.AddComponent<SkillDecoy>();
        d.owner = owner;
        d.enemySide = owner != null && owner.IsEnemySide;
        d.lifetime = lifetime;
        d.attractRadius = attractRadius;
        d.moveSpeed = moveSpeed;
        d.popDamage = popDamage;
        d.sway = Random.Range(0f, 10f);
        d.emergeFrom = from;
        d.emergeTo = pos;
        d.CopyLook(owner != null ? owner.Transform : null);

        // 当たり判定：敵の分身はプレイヤーの弾が、プレイヤーの分身は敵の弾が当たると消える（2026-10-26 プレイヤーの分身にも付けた）
        if (d.enemySide) obj.tag = "Enemy";
        CircleCollider2D col = obj.AddComponent<CircleCollider2D>();
        col.isTrigger = true;
        col.radius = 0.35f;
        Rigidbody2D rb = obj.AddComponent<Rigidbody2D>();
        rb.bodyType = RigidbodyType2D.Kinematic;
        return d;
    }

    void CopyLook(Transform source)
    {
        if (source == null) return;
        SortingGroup srcGroup = source.GetComponentInChildren<SortingGroup>();
        if (srcGroup != null)
        {
            SortingGroup g = gameObject.AddComponent<SortingGroup>();
            g.sortingLayerID = srcGroup.sortingLayerID;
            g.sortingOrder = srcGroup.sortingOrder;
        }

        List<SpriteRenderer> copies = new List<SpriteRenderer>();
        foreach (SpriteRenderer src in source.GetComponentsInChildren<SpriteRenderer>())
        {
            if (!src.enabled || src.sprite == null || !src.gameObject.activeInHierarchy) continue;
            if (src.GetComponentInParent<RallyGlow>() != null) continue;
            // ★ 2026-10-25：本体だけを写す（周りを回る武器・その光は写さない。画面がごちゃごちゃするので）
            if (src.GetComponentInParent<WeaponBase>() != null) continue;
            if (src.name.StartsWith("HeldWeapon") || src.name.StartsWith("Charge") || src.name.StartsWith("Release")) continue;
            GameObject c = new GameObject(src.name);
            c.transform.SetParent(transform, false);
            c.transform.localPosition = source.InverseTransformPoint(src.transform.position);
            c.transform.localRotation = Quaternion.Inverse(source.rotation) * src.transform.rotation;
            c.transform.localScale = src.transform.lossyScale;
            SpriteRenderer r = c.AddComponent<SpriteRenderer>();
            r.sprite = src.sprite;
            r.flipX = src.flipX; r.flipY = src.flipY;
            r.sharedMaterial = src.sharedMaterial;
            r.sortingLayerID = src.sortingLayerID;
            r.sortingOrder = src.sortingOrder;
            r.color = src.color * tint;
            copies.Add(r);
        }
        renderers = copies.ToArray();
    }

    void OnEnable() => all.Add(this);
    void OnDisable() => all.Remove(this);

    void Update()
    {
        timer += Time.deltaTime;

        // ★ はじめは本体に重なっていて、横へすべるように分かれて出てくる（色も本体から薄くなっていく）
        if (timer < EmergeTime)
        {
            float k = timer / EmergeTime;
            k = 1f - (1f - k) * (1f - k);
            transform.position = Vector3.Lerp(emergeFrom, emergeTo, k);
            SetAlpha(Mathf.Lerp(1f, 0.6f, k));
            if (Random.value < 0.4f)
                SkillFx.Burst(transform.position, 0.3f, 0.7f, new Color(1f, 1f, 1f, 0.35f), 0.3f, SkillFx.Glow);
            return;
        }

        // 敵の分身は、狐のようにジグザグにプレイヤーへ寄っていく
        if (enemySide && moveSpeed > 0f)
        {
            PlayerController p = PlayerController.Current;   // ★ 2026-10-26 毎フレームタグで探さない
            if (p != null)
            {
                Vector2 fwd = (p.transform.position - transform.position).normalized;
                Vector2 side = new Vector2(-fwd.y, fwd.x) * Mathf.Sin((timer + sway) * 3f) * 0.6f;
                if (Vector2.Distance(p.transform.position, transform.position) > 0.6f)
                    transform.position += (Vector3)((fwd + side).normalized * moveSpeed * Time.deltaTime);
            }
        }

        // ゆらゆら（分身らしく）
        float a = 0.5f + 0.1f * Mathf.Sin(timer * 6f);
        float fade = Mathf.Clamp01((lifetime - timer) / 0.4f);
        SetAlpha(a * fade);

        if (timer >= lifetime) Pop();
    }

    void SetAlpha(float a)
    {
        if (renderers == null) return;
        foreach (SpriteRenderer r in renderers)
            if (r != null) { Color c = r.color; c.a = a; r.color = c; }
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        if (popped || timer < EmergeTime) return;
        WeaponProjectile proj = other.GetComponent<WeaponProjectile>();
        if (proj == null) return;
        if (enemySide && !proj.isEnemyProjectile) Pop();
        else if (!enemySide && proj.isEnemyProjectile) { Destroy(proj.gameObject); Pop(); }   // 敵の弾を代わりに受ける
    }

    // 消える（Lv5は小さく爆ぜる）
    void Pop()
    {
        if (popped) return;
        popped = true;
        SkillFx.Burst(transform.position, 0.3f, 1.6f, new Color(0.9f, 0.9f, 1f, 0.8f), 0.35f, SkillFx.Glow);
        if (popDamage > 0f)
        {
            SkillFx.Burst(transform.position, 0.3f, 2.4f, new Color(1f, 0.6f, 0.3f, 0.8f), 0.3f);
            foreach (Component t in SkillEffects.OpponentsIn(owner, transform.position, 1.2f))
                SkillEffects.Damage(owner, t, popDamage);
        }
        Destroy(gameObject);
    }
}
