using UnityEngine;

// 大落盤の岩：しばらく残って、近づいた弾を止める（敵の弾もプレイヤーの弾も）
public class RockWall : MonoBehaviour
{
    float radius, until;
    SpriteRenderer sr;

    public void Init(float r, float seconds)
    {
        radius = r;
        until = Time.time + seconds;
        sr = GetComponent<SpriteRenderer>();
    }

    void Update()
    {
        float left = until - Time.time;
        for (int i = WeaponProjectile.Active.Count - 1; i >= 0; i--)
        {
            WeaponProjectile p = WeaponProjectile.Active[i];
            if (p == null) continue;
            if (Vector2.Distance(p.transform.position, transform.position) > radius) continue;
            SkillParticles.Burst(p.transform.position, new Color(0.75f, 0.65f, 0.55f, 0.9f), 6, 2f, 0.25f, 0.08f);
            Destroy(p.gameObject);
        }
        if (sr != null && left < 0.6f) sr.color = new Color(1f, 1f, 1f, Mathf.Clamp01(left / 0.6f));
        if (left <= 0f)
        {
            SkillParticles.Burst(transform.position, new Color(0.7f, 0.58f, 0.45f, 0.9f), 16, 2.5f, 0.5f, 0.12f, 4f);
            Destroy(gameObject);
        }
    }
}
