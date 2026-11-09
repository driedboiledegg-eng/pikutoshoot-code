using UnityEngine;

// ★ 2026-11-09 衛星の魔珠（10章・魔法・近・守り）：珠が2つ、外側（半径1.3）と内側（半径0.75）の軌道でプレイヤーの周りを回り、触れた弾を削る。
//   珠はそれぞれ防ぐ力（一撃×守りの倍率）を持ち、尽きると薄くなって1.5秒で満ちる。外側が先に削り、内側が残りを削る。本体（台座）は撃たない。絵は partSprites[0]＝外、[1]＝内
public class TwinOrbitGuard : MonoBehaviour
{
    WeaponBase weapon;
    WeaponData data;
    readonly Transform[] orbs = new Transform[2];
    readonly SpriteRenderer[] srs = new SpriteRenderer[2];
    readonly float[] pool = new float[2], refill = new float[2];
    static readonly float[] Radius = { 1.3f, 0.75f }, Speed = { 120f, -170f }, Hit = { 0.3f, 0.25f };
    float angle;

    public static void Attach(WeaponBase weapon, WeaponData data)
    {
        TwinOrbitGuard g = weapon.GetComponent<TwinOrbitGuard>();
        if (data == null || !data.twinOrbitGuard) { if (g != null) Destroy(g); return; }
        if (g == null) g = weapon.gameObject.AddComponent<TwinOrbitGuard>();
        g.weapon = weapon; g.data = data;
        g.Build();
    }

    void Build()
    {
        SpriteRenderer mine = GetComponent<SpriteRenderer>();
        for (int i = 0; i < 2; i++)
        {
            if (orbs[i] != null) Destroy(orbs[i].gameObject);
            GameObject o = new GameObject(i == 0 ? "OuterOrb" : "InnerOrb");
            o.transform.position = transform.position;
            o.transform.localScale = transform.lossyScale;
            orbs[i] = o.transform;
            srs[i] = o.AddComponent<SpriteRenderer>();
            srs[i].sprite = data.partSprites != null && data.partSprites.Length > i ? data.partSprites[i] : data.weaponSprite;
            if (mine != null) { RenderLayers.Set(srs[i], RenderLayers.Get(mine)); srs[i].sortingOrder = mine.sortingOrder + 1; }
            pool[i] = Pool();
        }
    }

    float Pool() => Mathf.Max(1f, weapon.AllOutDamage(out _) * Mathf.Max(1f, data.blockMultiplier));

    void Update()
    {
        if (data == null || orbs[0] == null) return;
        Vector3 center = PlayerController.Current != null ? PlayerController.Current.transform.position : transform.position;
        angle += Time.deltaTime;
        for (int i = 0; i < 2; i++)
        {
            float a = angle * Speed[i] + (i == 0 ? 0f : 90f);
            orbs[i].position = center + (Vector3)(Vector2)(Quaternion.Euler(0f, 0f, a) * (Vector2.right * Radius[i]));
            if (pool[i] <= 0f)
            {
                srs[i].color = new Color(1f, 1f, 1f, 0.3f);
                if ((refill[i] += Time.deltaTime) >= 1.5f) { refill[i] = 0f; pool[i] = Pool(); SkillFx.Burst(orbs[i].position, 0.1f, 0.6f, new Color(0.8f, 0.7f, 1f, 0.6f), 0.2f); }
                continue;
            }
            srs[i].color = Color.white;
            for (int j = WeaponProjectile.Active.Count - 1; j >= 0; j--)
            {
                WeaponProjectile p = WeaponProjectile.Active[j];
                if (p == null || !p.isEnemyProjectile) continue;
                if (Vector2.Distance(p.transform.position, orbs[i].position) > Hit[i]) continue;
                if (WeaponAttributeSystem.GetResult(p.element, weapon.element, WeaponType.Defense) != CollisionResult.Cancel) continue;
                HitEffectManager.PlayClashEffect(p.transform.position);
                BattleEvents.RaisePlayerBlocked(p.transform.position);
                if (pool[i] < p.projectileHP) { p.projectileHP -= pool[i]; pool[i] = 0f; }
                else { pool[i] -= p.projectileHP; ProjectileFall.Drop(p, orbs[i].position); }
                if (pool[i] <= 0f) break;
            }
        }
    }

    void OnDestroy() { foreach (Transform t in orbs) if (t != null) Destroy(t.gameObject); }
}
