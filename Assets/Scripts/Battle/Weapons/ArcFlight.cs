using System.Collections.Generic;
using UnityEngine;

// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
// ★ 2026-12-15 曲射（docs/WEAPON_ENEMY_TYPES_PLAN.md §5）
//   上から見るカメラで山なりを見せる：
//   ・地面の影が、撃った所から落ちる所へまっすぐ進む（当たりの位置は影）
//   ・弾の絵は影から画面の上へ高さの分だけ浮かせる。頂点で大きく、影は小さく薄く
//   ・落ちる所に予告の輪（WarnRing）。飛ぶ時間で中が満ちる
//   ・飛んでいる間は誰にも当たらない（前の敵を越える）。着いた所の小さな範囲に当たる（ふつうの当たりと同じ処理）
//   防ぐ決まり（高さで分ける）：
//   ・飛んでいる途中は、遠距離の守り（守りの弾）だけが落とせる
//   ・落ちる直前（最後の LowPart）は、近距離の守りも受け止められる
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
public class ArcFlight : MonoBehaviour
{
    // 飛んでいる曲射の名簿（自機の守りの武器が、敵の曲射を狙うため）
    public static readonly List<ArcFlight> Active = new List<ArcFlight>();
    void OnEnable() { if (!Active.Contains(this)) Active.Add(this); }
    void OnDisable() => Active.Remove(this);
    public bool ByEnemy => wp != null && wp.isEnemyProjectile;
    public WeaponElement Element => wp != null ? wp.element : WeaponElement.Physical;

    const float LowPart = 0.2f;      // 落ちる直前（近距離の守りが届く高さ）
    const float GuardReach = 0.6f;   // 守りの弾・武器が届いたとみなす距離（影から）

    WeaponProjectile wp;
    Vector3 from, to, baseScale, lift;
    float dotTimer;
    float flight, height, radius, spin, t;
    int cap;
    SpriteRenderer shadow;
    SkillRangeMark mark;
    float shadowW;
    System.Action<Vector3> onLand;
    int vortexHits;

    // cap：着いた所で当てる数（0 なら当てない＝咲き種の魔導書）。onLand：着いた時（薔薇を咲かせる等）。vortexHits：葉の渦の回数
    public static ArcFlight Begin(WeaponProjectile wp, Vector3 to, float radius, int cap, float spin,
        System.Action<Vector3> onLand = null, int vortexHits = 0)
    {
        if (wp == null) return null;
        ArcFlight a = wp.gameObject.AddComponent<ArcFlight>();
        a.wp = wp;
        a.from = wp.transform.position; a.from.z = 0f;
        to.z = 0f; a.to = to;
        a.plain = wp.GetComponent<CodeShot>() != null;
        a.radius = radius; a.cap = Mathf.Max(0, cap);
        a.onLand = onLand; a.vortexHits = vortexHits;
        float dist = Vector2.Distance(a.from, to);
        a.flight = Mathf.Lerp(0.75f, 1.0f, Mathf.Clamp01(dist / 7f));   // 距離に関わらずほぼ同じ時間
        a.height = Mathf.Clamp(0.9f + dist * 0.22f, 1.0f, 2.2f);
        a.spin = spin != 0f ? (to.x >= a.from.x ? -Mathf.Abs(spin) : Mathf.Abs(spin)) : 0f;
        a.baseScale = wp.transform.localScale;
        // 浮かせる向き：いつも画面の上。上下に投げた時は上と重なって山なりに見えないので、横へも少し倒す
        Vector2 dir = ((Vector2)(to - a.from)).sqrMagnitude > 0.0001f ? ((Vector2)(to - a.from)).normalized : Vector2.up;
        Vector2 side = new Vector2(dir.y, -dir.x); if (side.x < 0f) side = -side;
        a.lift = ((Vector2)Vector2.up + side * 0.7f * Mathf.Abs(dir.y)).normalized;

        // 自分では動かない・飛んでいる間は当たらない（当たりは着いた時に ArcFlight が出す）
        wp.enabled = false;
        foreach (Collider2D c in wp.GetComponentsInChildren<Collider2D>()) c.enabled = false;
        wp.transform.rotation = Quaternion.identity;

        // 地面の影
        GameObject sg = new GameObject("ArcShadow");
        sg.transform.position = a.from;
        a.shadow = sg.AddComponent<SpriteRenderer>();
        a.shadow.sprite = ShadowSpriteGenerator.GetShadowSprite();
        RenderLayers.Set(a.shadow, "Shadow");
        a.shadow.sortingOrder = 5;
        a.shadowW = 0.6f * Mathf.Max(0.6f, a.baseScale.x);

        // 落ちる所の印（自分の弾は淡い土色、敵の弾は予告の色）
        Color c0 = wp.isEnemyProjectile ? new Color(1f, 0.35f, 0.25f, 0.55f) : new Color(0.95f, 0.85f, 0.6f, 0.35f);
        a.mark = SkillFx.WarnRing(to, radius, c0, a.flight);
        return a;
    }

    public float Lift01 => Mathf.Sin(K * Mathf.PI);   // 今の高さ（0〜1）
    bool plain;   // コードで描く弾：点の線は残さない
    float K => Mathf.Clamp01(t / flight);
    Vector3 Ground => Vector3.Lerp(from, to, K);
    public bool Low => K >= 1f - LowPart;

    void Update()
    {
        if (wp == null) { Cleanup(); Destroy(this); return; }
        t += Time.deltaTime;
        float k = K;
        float arc = Mathf.Sin(k * Mathf.PI);
        Vector3 g = Ground;
        transform.position = g + lift * (4f * height * k * (1f - k));
        // 通った所に点を残して、山なりの線を見せる
        dotTimer -= Time.deltaTime;
        if (dotTimer <= 0f && !plain)
        {
            dotTimer = 0.04f;
            SkillParticles.Burst(transform.position, wp.isEnemyProjectile ? new Color(1f, 0.5f, 0.4f, 0.7f) : new Color(1f, 0.95f, 0.8f, 0.7f), 1, 0f, 0.3f, 0.06f);
        }
        transform.localScale = baseScale * (1f + 0.35f * arc);
        if (spin != 0f) transform.Rotate(0f, 0f, spin * Time.deltaTime);
        if (shadow != null)
        {
            shadow.transform.position = g;
            float s = Mathf.Lerp(1f, 0.6f, arc);
            float w = shadowW * s / shadow.sprite.bounds.size.x;
            shadow.transform.localScale = new Vector3(w, w, 1f);
            shadow.color = new Color(1f, 1f, 1f, Mathf.Lerp(0.85f, 0.4f, arc));
        }
        if (k >= 1f) { Land(); return; }
        if (TryIntercept(g)) return;
    }

    // ━━━ 防がれる（高さで分ける）━━━
    bool TryIntercept(Vector3 g)
    {
        // 遠距離の守り：相手の守りの弾は、途中でも落とせる
        for (int i = WeaponProjectile.Active.Count - 1; i >= 0; i--)
        {
            WeaponProjectile d = WeaponProjectile.Active[i];
            if (d == null || d == wp || d.isEnemyProjectile == wp.isEnemyProjectile || d.weaponType != WeaponType.Defense) continue;
            if (!CanCancel(d.element)) continue;
            if (Vector2.Distance(d.transform.position, transform.position) > GuardReach) continue;   // 空の石に当てる（影ではなく）
            Vector3 at = d.transform.position;
            ProjectileFall.Drop(d, transform.position);
            Knocked(at);
            return true;
        }
        if (!Low) return false;
        // 近距離の守り：落ちる直前だけ受け止められる
        if (wp.isEnemyProjectile)
        {
            WeaponSlotManager slots = WeaponSlotManager.Instance;
            if (slots == null) return false;
            foreach (WeaponBase w in slots.ActiveWeapons)
            {
                if (w == null || !w.gameObject.activeInHierarchy || !(w is MeleeWeapon)) continue;
                if (w.weaponType != WeaponType.Defense || !CanCancel(w.element)) continue;
                if (Vector2.Distance(w.transform.position, g) > GuardReach + 0.2f) continue;
                Knocked(w.transform.position);
                return true;
            }
            return false;
        }
        foreach (EnemyController e in EnemyController.Active)
        {
            if (e == null || e.IsDeadNow || e.IsCharmed) continue;
            if (Vector2.Distance(e.transform.position, g) > 1.0f) continue;
            foreach (EnemyMeleeWeapon m in e.GetComponentsInChildren<EnemyMeleeWeapon>())
            {
                if (m == null || !m.TryParryBomb(g, wp.element)) continue;
                Knocked(m.transform.position);
                return true;
            }
        }
        return false;
    }

    bool CanCancel(WeaponElement guard) =>
        WeaponAttributeSystem.GetResult(wp.element, guard, WeaponType.Defense) == CollisionResult.Cancel;

    void Knocked(Vector3 by)
    {
        if (wp.isEnemyProjectile) BattleEvents.RaisePlayerBlocked(transform.position);
        else BattleEvents.RaiseEnemyBlocked(transform.position);
        Cleanup();
        ProjectileFall.Drop(wp, by);
        Destroy(this);
    }

    // ━━━ 着弾 ━━━
    void Land()
    {
        transform.position = to;
        transform.localScale = baseScale;
        Cleanup();
        // 土ぼこり・衝撃の輪・小さな揺れ
        SkillParticles.Burst(to, new Color(0.62f, 0.52f, 0.4f, 0.85f), 10, 1.8f, 0.4f, 0.09f, 2.5f);
        SkillFx.Burst(to, radius * 0.6f, radius * 2.2f, new Color(1f, 0.92f, 0.75f, 0.7f), 0.25f);
        CameraShake.Shake(0.04f, 0.08f);
        onLand?.Invoke(to);
        if (!wp.isEnemyProjectile && vortexHits > 0)
        {
            LeafVortex.Begin(wp, to, radius, vortexHits);   // 弾は渦が終わるまで隠して残す（当たりはふつうの処理）
            Destroy(this);
            return;
        }

        // 範囲の相手に、近い順に cap 体まで
        if (wp.isEnemyProjectile)
        {
            PlayerController pc = PlayerController.Current;
            Collider2D pcol = pc != null ? pc.GetComponent<Collider2D>() : null;
            if (pcol != null && Vector2.Distance(pc.transform.position, to) <= radius + 0.25f) wp.HitCollider(pcol);
            if (wp != null) Destroy(wp.gameObject);
            Destroy(this);
            return;
        }
        var hits = new List<Collider2D>();
        foreach (Collider2D c in Physics2D.OverlapCircleAll(to, radius))
        {
            if (c == null) continue;
            bool target = c.CompareTag("Enemy") || c.CompareTag("EnemyUnit");
            if (target) hits.Add(c);
        }
        hits.Sort((a, b) => ((Vector2)a.transform.position - (Vector2)to).sqrMagnitude.CompareTo(((Vector2)b.transform.position - (Vector2)to).sqrMagnitude));
        int n = 0;
        if (cap <= 0) hits.Clear();
        foreach (Collider2D c in hits)
        {
            if (n >= cap || wp == null) break;
            wp.HitCollider(c);
            n++;
        }
        if (wp != null) Destroy(wp.gameObject);
        Destroy(this);
    }

    void Cleanup()
    {
        if (shadow != null) Destroy(shadow.gameObject);
        shadow = null;
        if (mark != null) mark.Close();
        mark = null;
    }

    void OnDestroy() => Cleanup();
}
