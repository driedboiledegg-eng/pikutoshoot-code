using UnityEngine;

// ★ 武器の、溜めと「溜められない時間（オーバーヒート）」の見た目（2026-10-23。2026-10-29 近接にも付けて、近接・遠距離を同じ見た目にした）
//   ・溜め：武器の後ろに光が集まり、溜まるほど大きく明るくなる。周りから光の粒が吸い込まれる。
//           光の輪が外から武器へ縮んでくる（まだ一撃にならない間は白っぽく、一撃になる所から金色）
//   ・満タン：輪が武器の周りで止まって強く脈打ち、武器そのものが金色に光り、きらめきが出続ける（「離すと強い一撃」）。
//           満タンになった瞬間に、輪が大きく弾ける
//   ・オーバーヒート（遠距離：溜め撃ちの後、近接：薙ぎ払いの後。溜められない間）：
//           武器が赤く熱を持ち、湯気が立ち、冷めるにつれ色が戻る。冷めると青白く光る（「また溜められる」）
//   以前、近接は溜めの見た目が無く、待ちは「12個の点が時計のように灯る」別の見た目（MeleeRecoverFx）だった
public class WeaponChargeFx : MonoBehaviour
{
    public WeaponBase weapon;
    SpriteRenderer weaponSr, glow, ring;
    Color baseColor = Color.white;
    float particleTimer, steamTimer, sparkleTimer;
    bool wasFull, wasHot;

    static readonly Color ChargeColor = new Color(1f, 0.85f, 0.4f, 1f);
    static readonly Color WeakColor = new Color(0.85f, 0.9f, 1f, 1f);   // まだ一撃にならない溜め
    static readonly Color FullTint = new Color(1f, 0.9f, 0.45f, 1f);
    static readonly Color HotColor = new Color(1f, 0.35f, 0.15f, 1f);
    static readonly Color ForgeRed = new Color(1f, 0.25f, 0.1f, 1f);
    static readonly Color ForgeOrange = new Color(1f, 0.6f, 0.15f, 1f);
    static readonly Color ForgeWhite = new Color(1f, 0.95f, 0.7f, 1f);
    static readonly Color ForgeDark = new Color(0.45f, 0.08f, 0.05f, 1f);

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
        bool melee = weapon.IsMeleeOrbit;
        float c = weapon.IsHoldingCharge ? weapon.Charge01 : 0f;
        bool full = c >= 1f && (melee || weapon.IsReleaseShotReady);
        bool strongEnough = melee ? weapon.ReleaseCharged : c >= 1f;
        bool swinging = weapon.IsReleaseSwinging;   // ★ 2026-12-26 薙ぎ払っている間は、まだ冷める赤にしない
        bool hot = !swinging && (weapon.IsOverheated || weapon.IsMeleeRecovering);
        float remaining = Mathf.Max(weapon.OverheatRemaining01, weapon.MeleeRecoverRemaining01);

        // 光：溜まるほど大きく明るく。満タンで強く脈打つ
        float pulse = 0.5f + 0.5f * Mathf.Sin(Time.time * (full ? 14f : 6f));
        float size = c <= 0f ? 0f : Mathf.Lerp(0.5f, 1.4f, c) * (full ? 1f + 0.18f * pulse : 1f);
        SkillFx.SetDiameter(glow, Mathf.Max(0.01f, size));
        glow.color = SkillFx.A(ChargeColor, c <= 0f ? 0f : Mathf.Lerp(0.15f, 0.75f, c) * (full ? 0.75f + 0.25f * pulse : 1f));

        // 輪：溜めている間は外から縮んでくる。満タンで止まって脈打つ
        bool showRing = c > 0f && !weapon.SweepsAround && !weapon.ChargePosed;   // ★ 2026-12-26 薙ぎ払う武器は、床の目盛りの輪が溜まり具合を見せる
        ring.gameObject.SetActive(showRing);
        if (full && showRing)
        {
            SkillFx.SetDiameter(ring, 1.1f + 0.35f * pulse);
            ring.color = SkillFx.A(ChargeColor, 0.6f + 0.4f * pulse);
        }
        else if (showRing)
        {
            SkillFx.SetDiameter(ring, Mathf.Lerp(2.4f, 1.15f, c));
            ring.color = SkillFx.A(strongEnough ? ChargeColor : WeakColor, Mathf.Lerp(0.2f, 0.55f, c));
        }
        if (full && !wasFull)
        {
            SkillParticles.Burst(transform.position, ChargeColor, 18, 3f, 0.4f, 0.09f);
            SkillFx.Burst(transform.position, 0.35f, 2.4f, SkillFx.A(ChargeColor, 0.9f), 0.3f, SkillFx.Ring);
            SkillFx.Burst(transform.position, 0.3f, 1.8f, SkillFx.A(ChargeColor, 0.8f), 0.25f, SkillFx.Glow);
        }
        wasFull = full;

        // 溜めている間：周りから光の粒が集まる。満タンの間：きらめきが出続ける
        if (c > 0f && !full)
        {
            particleTimer -= dt;
            if (particleTimer <= 0f)
            {
                particleTimer = Mathf.Lerp(0.12f, 0.04f, c);
                SkillParticles.Gather(transform.position, strongEnough ? ChargeColor : WeakColor, 0.9f, 0.25f, transform);
            }
        }
        else if (full)
        {
            sparkleTimer -= dt;
            if (sparkleTimer <= 0f)
            {
                sparkleTimer = 0.12f;
                SkillParticles.Burst(transform.position + (Vector3)(Random.insideUnitCircle * 0.25f), ChargeColor, 2, 1.2f, 0.3f, 0.07f);
            }
        }

        // 武器の色：オーバーヒート＝赤く熱を持つ（冷めるにつれ戻る）、満タン＝金色に光る、ほかは元の色
        if (weaponSr != null)
        {
            Color col = baseColor;
            // ★ 2026-11-16 3章 §1 鍛え直し：焼けた武器（赤 → 橙 → 黄白）と、冷える 4 秒（黄白 → 赤 → 暗い赤、白い湯気）
            bool battle = weapon.IsPlayerBattle;
            float cool = battle ? ForgeHeat.Cooling01 : 0f;
            float forge = battle ? ForgeHeat.Glow : 0f;
            if (cool > 0f)
            {
                Color cc = cool > 0.5f ? Color.Lerp(ForgeRed, ForgeWhite, (cool - 0.5f) * 2f) : Color.Lerp(ForgeDark, ForgeRed, cool * 2f);
                col = Color.Lerp(baseColor, cc, 0.85f * Mathf.Clamp01(cool * 5f));
                col.a = baseColor.a;
                steamTimer -= dt;
                if (steamTimer <= 0f)
                {
                    steamTimer = 0.09f;
                    SkillParticles.Burst(transform.position + Vector3.up * 0.1f, new Color(0.95f, 0.95f, 0.95f, 0.25f + 0.35f * cool), 2, 0.6f, 0.6f, 0.12f, 0.6f);
                }
            }
            else if (forge > 0f)
            {
                Color fc = forge < 0.5f ? Color.Lerp(ForgeRed, ForgeOrange, forge * 2f) : Color.Lerp(ForgeOrange, ForgeWhite, (forge - 0.5f) * 2f);
                float flicker = 0.9f + 0.1f * Mathf.Sin(Time.time * 17f + transform.position.x * 3f);
                col = Color.Lerp(baseColor, fc * flicker, 0.55f + 0.25f * forge);
                if (full) col = Color.Lerp(col, FullTint * 1.3f, 0.3f + 0.3f * pulse);
                col.a = baseColor.a;
                sparkleTimer -= dt;
                if (sparkleTimer <= 0f && !full)
                {
                    sparkleTimer = 0.2f;
                    SkillParticles.Burst(transform.position + (Vector3)(Random.insideUnitCircle * 0.2f), fc, 1, 0.9f, 0.35f, 0.06f);
                }
            }
            else if (hot)
            {
                float heat = Mathf.Clamp01(remaining * 1.4f);
                float flicker = 0.85f + 0.15f * Mathf.Sin(Time.time * 20f);
                col = Color.Lerp(baseColor, HotColor * flicker, heat * 0.8f);
                steamTimer -= dt;
                if (steamTimer <= 0f)
                {
                    steamTimer = 0.09f;
                    SkillParticles.Burst(transform.position + Vector3.up * 0.1f, new Color(0.9f, 0.9f, 0.9f, 0.45f * heat + 0.15f), 2, 0.6f, 0.6f, 0.12f, 0.6f);
                }
            }
            else if (full || (swinging && weapon.ReleasePower >= 1f))
            {
                col = Color.Lerp(baseColor, FullTint * 1.3f, 0.45f + 0.35f * pulse);
                col.a = baseColor.a;
            }
            weaponSr.color = col;
            if (hot && !wasHot)
                SkillParticles.Burst(transform.position, HotColor, 16, 3f, 0.4f, 0.1f);
            if (!hot && wasHot)
                SkillFx.Burst(transform.position, 0.2f, 0.9f, new Color(0.85f, 0.95f, 1f, 0.6f), 0.25f, SkillFx.Glow);   // 冷めた
        }
        wasHot = hot;
    }
}
