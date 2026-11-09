using UnityEngine;

// ★ 2026-11-09 英霊の血輪（11章・血・遠・守り）：投げた輪が自分の周りを大きく1周（半径2.2・約2秒）して手元へ戻る。円周上の弾を削り続ける（輪全体で一撃×守りの倍率）。
//   防ぐ力が尽きたら途中で戻る。戻るまで次を投げない。輪の絵は WeaponData.projectileSprite（無ければ attackSprite）。投げている間、武器本体は隠せる
public class OrbitLapGuard : MonoBehaviour
{
    const float Radius = 2.2f, LapSeconds = 2.0f;
    WeaponBase weapon;
    float pool, t, startAngle;
    WeaponElement element;
    SpriteRenderer sr, hidden;
    System.Action onEnd;
    bool returning;

    public static void Throw(WeaponBase weapon, WeaponData data, float damage, WeaponElement element, Vector3 scale, SpriteRenderer hide, System.Action onEnd)
    {
        GameObject g = new GameObject("OrbitLapGuard");
        g.transform.position = weapon.transform.position;
        g.transform.localScale = scale * Mathf.Max(0.1f, data.projectileSpriteScale);
        OrbitLapGuard o = g.AddComponent<OrbitLapGuard>();
        o.weapon = weapon; o.element = element; o.onEnd = onEnd; o.hidden = hide;
        o.pool = damage * Mathf.Max(1f, data.blockMultiplier);
        o.sr = g.AddComponent<SpriteRenderer>();
        o.sr.sprite = data.projectileSprite != null ? data.projectileSprite : (data.attackSprite != null ? data.attackSprite : data.weaponSprite);
        o.sr.sortingLayerName = "Effect"; o.sr.sortingOrder = 3;
        Vector3 c = o.Center();
        o.startAngle = Mathf.Atan2(weapon.transform.position.y - c.y, weapon.transform.position.x - c.x) * Mathf.Rad2Deg;
        if (hide != null) hide.enabled = false;
    }

    Vector3 Center() => PlayerController.Current != null ? PlayerController.Current.transform.position : (weapon != null ? weapon.transform.position : transform.position);

    void Update()
    {
        if (weapon == null) { End(); return; }
        Vector3 c = Center();
        if (returning)
        {
            transform.position = Vector3.MoveTowards(transform.position, weapon.transform.position, 12f * Time.deltaTime);
            if (Vector2.Distance(transform.position, weapon.transform.position) < 0.15f) End();
            return;
        }
        t += Time.deltaTime / LapSeconds;
        float ang = startAngle + t * 360f;
        transform.position = c + (Vector3)(Vector2)(Quaternion.Euler(0f, 0f, ang) * (Vector2.right * Radius));
        transform.Rotate(0f, 0f, 540f * Time.deltaTime);
        for (int i = WeaponProjectile.Active.Count - 1; i >= 0; i--)
        {
            WeaponProjectile p = WeaponProjectile.Active[i];
            if (p == null || !p.isEnemyProjectile) continue;
            if (Vector2.Distance(p.transform.position, transform.position) > 0.45f) continue;
            if (WeaponAttributeSystem.GetResult(p.element, element, WeaponType.Defense) != CollisionResult.Cancel) continue;
            HitEffectManager.PlayClashEffect(p.transform.position);
            BattleEvents.RaisePlayerBlocked(p.transform.position);
            if (pool < p.projectileHP) { p.projectileHP -= pool; pool = 0f; }
            else { pool -= p.projectileHP; ProjectileFall.Drop(p, transform.position); }
            if (pool <= 0f) { returning = true; break; }
        }
        if (t >= 1f) returning = true;
    }

    void End()
    {
        if (hidden != null) hidden.enabled = true;
        onEnd?.Invoke();
        Destroy(gameObject);
    }

    void OnDestroy() { if (hidden != null) hidden.enabled = true; }
}
