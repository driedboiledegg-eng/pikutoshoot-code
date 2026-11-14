using UnityEngine;
using System.Collections.Generic;

// ★ 2026-11-14 敵の「飛ぶ呼び出し物」（鴉など）：プレイヤーの武器が 1 撃で叩き落とせる（docs/SKILL_ENGRAVING_PLAN.md §5）
//   近接武器の一振り（MeleeWeapon.Strike）・回る防御武器（DeflectNear）・プレイヤーの弾（WeaponProjectile）が触れると ShootDown。
//   落ちた時の見た目は呼び手（onShotDown）が決める（鴉：羽が散って消える）
public class EnemyFlyer : MonoBehaviour
{
    public static readonly List<EnemyFlyer> Active = new List<EnemyFlyer>();

    public float radius = 0.35f;
    public System.Action<Vector3> onShotDown;
    bool down;
    public bool IsDown => down;

    // g に付ける（当たりの輪と、弾が触れたことを知るための物理も足す）
    public static EnemyFlyer Attach(GameObject g, float radius, System.Action<Vector3> onShotDown)
    {
        EnemyFlyer f = g.GetComponent<EnemyFlyer>();
        if (f == null) f = g.AddComponent<EnemyFlyer>();
        f.radius = radius; f.onShotDown = onShotDown;
        Rigidbody2D rb = g.GetComponent<Rigidbody2D>();
        if (rb == null) { rb = g.AddComponent<Rigidbody2D>(); rb.bodyType = RigidbodyType2D.Kinematic; rb.gravityScale = 0f; }
        CircleCollider2D col = g.GetComponent<CircleCollider2D>();
        if (col == null) col = g.AddComponent<CircleCollider2D>();
        col.isTrigger = true; col.radius = radius;
        return f;
    }

    void OnEnable() { if (!Active.Contains(this)) Active.Add(this); }
    void OnDisable() { Active.Remove(this); }

    public void ShootDown(Vector3 from)
    {
        if (down) return;
        down = true;
        onShotDown?.Invoke(from);
    }

    // center から radius の中にいる物を落とす
    public static void ShootDownNear(Vector3 center, float radius)
    {
        for (int i = Active.Count - 1; i >= 0; i--)
        {
            EnemyFlyer f = Active[i];
            if (f == null || f.down) continue;
            if (Vector2.Distance(f.transform.position, center) <= radius + f.radius) f.ShootDown(center);
        }
    }
}
