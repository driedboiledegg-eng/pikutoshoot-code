using System.Collections.Generic;
using UnityEngine;

// ★ 2026-11-09 連環投刃（7章・守り・包囲）：複数の環がプレイヤーの周りを回り続け、触れた敵の弾から一撃×守りの倍率を引く。
//   環は消えず、同じ弾には少し間を置いてまた当たる。本体は撃たない。環の絵は WeaponData.partSprites[0]
public class RingOrbitGuard : MonoBehaviour
{
    WeaponBase weapon;
    WeaponData data;
    readonly List<Transform> rings = new List<Transform>();
    readonly Dictionary<WeaponProjectile, float> lastHit = new Dictionary<WeaponProjectile, float>();
    float angle;

    public static void Attach(WeaponBase weapon, WeaponData data)
    {
        RingOrbitGuard g = weapon.GetComponent<RingOrbitGuard>();
        if (data == null || data.ringGuardCount <= 0) { if (g != null) Destroy(g); return; }
        if (g == null) g = weapon.gameObject.AddComponent<RingOrbitGuard>();
        g.weapon = weapon; g.data = data; g.Build();
    }

    void Build()
    {
        foreach (Transform t in rings) if (t != null) Destroy(t.gameObject);
        rings.Clear();
        Sprite s = data.partSprites != null && data.partSprites.Length > 0 ? data.partSprites[0] : data.weaponSprite;
        SpriteRenderer mine = GetComponent<SpriteRenderer>();
        for (int i = 0; i < data.ringGuardCount; i++)
        {
            GameObject o = new GameObject("Ring" + i);
            o.transform.localScale = transform.lossyScale;
            SpriteRenderer sr = o.AddComponent<SpriteRenderer>();
            sr.sprite = s;
            if (mine != null) { RenderLayers.Set(sr, RenderLayers.Get(mine)); sr.sortingOrder = mine.sortingOrder; }
            rings.Add(o.transform);
        }
    }

    void Update()
    {
        Transform player = PlayerController.Current != null ? PlayerController.Current.transform : null;
        if (player == null || rings.Count == 0) return;
        angle += 140f * (1f + WeaponBase.OrbitBoost) * Time.deltaTime;
        float hit = weapon.AllOutDamage(out _) * Mathf.Max(1f, data.blockMultiplier);
        for (int i = 0; i < rings.Count; i++)
        {
            Transform r = rings[i];
            if (r == null) continue;
            float a = (angle + 360f / rings.Count * i) * Mathf.Deg2Rad;
            r.position = player.position + new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f) * data.ringGuardRadius;
            r.Rotate(0f, 0f, 540f * Time.deltaTime);
            for (int j = WeaponProjectile.Active.Count - 1; j >= 0; j--)
            {
                WeaponProjectile p = WeaponProjectile.Active[j];
                if (p == null || !p.isEnemyProjectile) continue;
                if (Vector2.Distance(p.transform.position, r.position) > 0.3f) continue;
                if (WeaponAttributeSystem.GetResult(p.element, weapon.element, WeaponType.Defense) != CollisionResult.Cancel) continue;
                if (lastHit.TryGetValue(p, out float t) && Time.time - t < 0.4f) continue;
                lastHit[p] = Time.time;
                HitEffectManager.PlayClashEffect(p.transform.position);
                BattleEvents.RaisePlayerBlocked(p.transform.position);
                if (p.projectileHP <= hit) ProjectileFall.Drop(p, r.position);
                else p.projectileHP -= hit;
            }
        }
        if (lastHit.Count > 64)
        {
            List<WeaponProjectile> gone = new List<WeaponProjectile>();
            foreach (var kv in lastHit) if (kv.Key == null) gone.Add(kv.Key);
            foreach (WeaponProjectile p in gone) lastHit.Remove(p);
        }
    }

    void OnDestroy() { foreach (Transform t in rings) if (t != null) Destroy(t.gameObject); }
}
