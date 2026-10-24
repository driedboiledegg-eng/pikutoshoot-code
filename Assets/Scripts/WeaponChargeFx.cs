using UnityEngine;

// ★ 遠距離武器の、溜めとオーバーヒートの見た目（2026-10-23）
//   ・溜め：武器の後ろに光が集まり、溜まるほど大きく明るくなる。周りから光の粒が吸い込まれる
//   ・満タン：光の輪が脈打ち、きらめく（「離すと強い一撃」）
//   ・オーバーヒート（溜め撃ちの後、撃てない間）：武器が赤く熱を持ち、湯気が立ち、冷めるにつれ色が戻る
public class WeaponChargeFx : MonoBehaviour
{
    public WeaponBase weapon;
    SpriteRenderer weaponSr, glow, ring;
    Color baseColor = Color.white;
    float particleTimer, steamTimer;
    bool wasFull, wasHot;

    static readonly Color ChargeColor = new Color(1f, 0.85f, 0.4f, 1f);
    static readonly Color HotColor = new Color(1f, 0.35f, 0.15f, 1f);

    void Start()
    {
        weaponSr = GetComponent<SpriteRenderer>();
        if (weaponSr != null) baseColor = weaponSr.color;
        glow = SkillFx.Make("ChargeGlow", SkillFx.Glow, transform.position, 0.5f, new Color(1f, 1f, 1f, 0f), "Effect", 1, transform);
        ring = SkillFx.Make("ChargeRing", SkillFx.Ring, transform.position, 0.5f, new Color(1f, 1f, 1f, 0f), "Effect", 2, transform);
        glow.transform.localPosition = Vector3.zero;
        ring.transform.localPosition = Vector3.zero;
    }

    void LateUpdate()
    {
        if (weapon == null || glow == null) return;
        float dt = Time.deltaTime;
        float c = weapon.IsHoldingCharge ? weapon.Charge01 : 0f;
        bool full = c >= 1f && weapon.IsReleaseShotReady;
        bool hot = weapon.IsOverheated;

        // 光：溜まるほど大きく明るく。満タンで強く脈打つ
        float pulse = 0.5f + 0.5f * Mathf.Sin(Time.time * (full ? 14f : 6f));
        float size = c <= 0f ? 0f : Mathf.Lerp(0.5f, 1.4f, c) * (full ? 1f + 0.18f * pulse : 1f);
        SkillFx.SetDiameter(glow, Mathf.Max(0.01f, size));
        glow.color = SkillFx.A(ChargeColor, c <= 0f ? 0f : Mathf.Lerp(0.15f, 0.75f, c) * (full ? 0.75f + 0.25f * pulse : 1f));

        ring.gameObject.SetActive(full);
        if (full)
        {
            SkillFx.SetDiameter(ring, 1.1f + 0.35f * pulse);
            ring.color = SkillFx.A(ChargeColor, 0.5f + 0.4f * pulse);
        }
        if (full && !wasFull)
        {
            SkillParticles.Burst(transform.position, ChargeColor, 14, 2.5f, 0.35f, 0.08f);
            SkillFx.Burst(transform.position, 0.3f, 1.8f, SkillFx.A(ChargeColor, 0.8f), 0.25f, SkillFx.Glow);
        }
        wasFull = full;

        // 溜めている間：周りから光の粒が集まる
        if (c > 0f && !full)
        {
            particleTimer -= dt;
            if (particleTimer <= 0f)
            {
                particleTimer = Mathf.Lerp(0.12f, 0.04f, c);
                SkillParticles.Gather(transform.position, ChargeColor, 0.9f, 0.25f, transform);
            }
        }

        // オーバーヒート：赤く熱を持ち、湯気。冷めるにつれ戻る
        if (weaponSr != null)
        {
            float heat = hot ? Mathf.Clamp01(weapon.OverheatRemaining01 * 1.4f) : 0f;
            float flicker = hot ? 0.85f + 0.15f * Mathf.Sin(Time.time * 20f) : 1f;
            weaponSr.color = Color.Lerp(baseColor, HotColor * flicker, heat * 0.8f);
            if (hot)
            {
                steamTimer -= dt;
                if (steamTimer <= 0f)
                {
                    steamTimer = 0.09f;
                    SkillParticles.Burst(transform.position + Vector3.up * 0.1f, new Color(0.9f, 0.9f, 0.9f, 0.45f * heat + 0.15f), 2, 0.6f, 0.6f, 0.12f, 0.6f);
                }
            }
            if (hot && !wasHot)
                SkillParticles.Burst(transform.position, HotColor, 16, 3f, 0.4f, 0.1f);
            if (!hot && wasHot)
                SkillFx.Burst(transform.position, 0.2f, 0.9f, new Color(0.85f, 0.95f, 1f, 0.6f), 0.25f, SkillFx.Glow);   // 冷めた
        }
        wasHot = hot;
    }
}
