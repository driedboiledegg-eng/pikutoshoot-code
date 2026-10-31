using UnityEngine;

// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
// ★ 3章：地割れ（大地砕き。2026-10-30）
//   叩いた所の地面に割れ目が残り、上にいる相手に0.5秒ごとに当たり続ける。時間がたつと薄れて消える
//   プレイヤーの武器なら敵に当たる
//   ★ 2026-10-31 敵の地割れ：プレイヤーは動けず逃げられないので、プレイヤーには当たらない。
//     プレイヤーの手前（敵の側）にでき、上を通るプレイヤーの武器を鈍らせる（回る速さ・攻撃の間隔）
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
public class Fissure : MonoBehaviour
{
    float radius, until, tick, damage;
    const float HinderRate = 0.4f;   // 敵の地割れの上の武器は、速さが 40% になる
    bool hurtsPlayer;
    SpriteRenderer sr;
    float born;

    public static void Spawn(Vector3 pos, float radius, float seconds, float tickDamage, bool hurtsPlayer, Sprite sprite)
    {
        pos.z = 0f;
        GameObject go = new GameObject("Fissure");
        go.transform.position = pos;
        Fissure f = go.AddComponent<Fissure>();
        f.radius = radius; f.until = Time.time + seconds; f.damage = tickDamage; f.hurtsPlayer = hurtsPlayer;
        f.born = Time.time;
        f.sr = go.AddComponent<SpriteRenderer>();
        f.sr.sprite = sprite != null ? sprite : SkillFx.Glow;
        RenderLayers.Set(f.sr, "MidBackground");
        f.sr.sortingOrder = 22;
        float native = f.sr.sprite != null ? Mathf.Max(0.01f, f.sr.sprite.bounds.size.x) : 1f;
        go.transform.localScale = Vector3.one * (radius * 2.2f / native);
        go.transform.rotation = Quaternion.Euler(0f, 0f, Random.Range(-25f, 25f));
        f.sr.color = sprite != null ? Color.white : new Color(0.25f, 0.12f, 0.05f, 0.8f);
        SkillParticles.Burst(pos, new Color(0.65f, 0.5f, 0.38f, 0.9f), 14, 3f, 0.5f, 0.12f, 4f);
        f.tick = 0.25f;
    }

    void Update()
    {
        float left = until - Time.time;
        float appear = Mathf.Clamp01((Time.time - born) / 0.12f);
        if (sr != null)
        {
            Color c = sr.color;
            c.a = appear * Mathf.Clamp01(left / 0.5f);
            sr.color = c;
        }
        if ((tick -= Time.deltaTime) <= 0f)
        {
            tick = 0.5f;
            if (hurtsPlayer)
            {
                tick = 0.1f;
                WeaponSlotManager slots = WeaponSlotManager.Instance;
                if (slots != null)
                    foreach (WeaponBase w in slots.ActiveWeapons)
                    {
                        if (w == null || !w.gameObject.activeInHierarchy) continue;
                        if (Vector2.Distance(w.transform.position, transform.position) > radius) continue;
                        if (!w.Hindered)
                            SkillParticles.Burst(w.transform.position, new Color(0.65f, 0.5f, 0.38f, 0.9f), 4, 1.2f, 0.3f, 0.08f);
                        w.Hinder(HinderRate, 0.6f);
                    }
            }
            else
            {
                foreach (EnemyController e in new System.Collections.Generic.List<EnemyController>(EnemyController.Active))
                {
                    if (e == null || e.IsDeadNow || e.IsCharmed) continue;
                    if (Vector2.Distance(e.transform.position, transform.position) > radius) continue;
                    e.TakeDamage(damage);
                    SkillParticles.Burst(e.transform.position, new Color(1f, 0.55f, 0.25f, 0.8f), 4, 1.5f, 0.25f, 0.08f);
                }
            }
        }
        if (left <= 0f) Destroy(gameObject);
    }
}
