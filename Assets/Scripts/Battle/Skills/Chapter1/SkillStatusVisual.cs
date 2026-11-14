using UnityEngine;
using System.Collections.Generic;

// ★ スキルの効果がかかっている間の見た目（2026-10-22）。SkillStatus が自動で付ける
//   強化（攻撃・速さ↑）：足元の魔法陣と立ちのぼる橙の光（強い時は赤）
//   守り（受けるダメージ↓）：金色の光に包まれる
//   弱り（受けるダメージ↑）：紫のしずくが落ちる
//   遅い（速さ↓）：青い粒が落ちる　すくみ：頭の上を星が回る　よけ：足元に白い光の輪
//   ★ 2026-10-29 シールド（泡の守り）：水色の泡の膜　無敵（不倒の角）：強く光る金色の輪
public class SkillStatusVisual : MonoBehaviour
{
    SkillStatus status;
    MagicCircleFx buffCircle;
    ParticleSystem buffAura, slowDrip, weakDrip, charmAura;
    MagicCircleFx charmCircle;
    SpriteRenderer guardGlow, dodgeRing, shieldBubble, invincibleGlow;
    SpriteRenderer[] stars;
    SpriteRenderer slowRune, hinderFeather;   // ★ 2026-11-14 遅い敵：紫の文字の輪／武器が鈍ったプレイヤー：黒い羽
    SpriteRenderer[] bindRoots;               // ★ 2026-11-14 縛られている：足元に巻き付く根の輪（大樹の怒り）
    bool strongBuff;
    // ★ 2026-11-14 §1-10 強化の見せ方：プレイヤーは武器に縁取り＋火の尾（WeaponBuffFx）と魂の火の色。敵は縁取り（EnemyVisualController）＋昇る粒
    readonly List<WeaponBuffFx> weaponFx = new List<WeaponBuffFx>();
    Color? shownBuffColor;
    bool isPlayer, isEnemy;
    EnemyVisualController enemyVisual;
    PlayerSlimeVisual crystal;
    static readonly Color RuneColor = new Color(0.65f, 0.4f, 1f, 0.85f);

    static readonly Color BuffColor = new Color(1f, 0.6f, 0.2f, 0.9f);
    static readonly Color StrongColor = new Color(1f, 0.2f, 0.12f, 0.95f);
    static readonly Color GuardColor = new Color(1f, 0.9f, 0.45f, 0.5f);
    static readonly Color SlowColor = new Color(0.45f, 0.65f, 1f, 0.8f);
    static readonly Color WeakColor = new Color(0.75f, 0.3f, 1f, 0.8f);
    static readonly Color StarColor = new Color(1f, 0.95f, 0.4f, 1f);

    void Awake()
    {
        status = GetComponent<SkillStatus>();
        isPlayer = GetComponent<PlayerController>() != null;
        isEnemy = GetComponent<EnemyController>() != null;
        enemyVisual = GetComponent<EnemyVisualController>();
    }

    float HeadY
    {
        get
        {
            Collider2D col = GetComponent<Collider2D>();
            return col != null ? col.bounds.max.y - transform.position.y + 0.35f : 0.9f;
        }
    }

    void Update()
    {
        if (status == null) { status = GetComponent<SkillStatus>(); if (status == null) return; }

        // 強化
        bool buff = status.PowerMul > 1.01f || status.SpeedMul > 1.01f;
        bool strong = status.PowerMul >= 1.45f;
        Color buffColor = status.BuffColor ?? (strong ? StrongColor : BuffColor);
        if (isPlayer)
        {
            // ★ 2026-11-14 プレイヤー：武器にその色の縁取りと火の尾、魂の火がその色を帯びる（足元の魔法陣・昇る粒はやめた）
            if (buff)
            {
                if (shownBuffColor != buffColor) { shownBuffColor = buffColor; foreach (WeaponBuffFx f in weaponFx) if (f != null) f.SetColor(buffColor); }
                if (WeaponSlotManager.Instance != null)
                    foreach (WeaponBase w in WeaponSlotManager.Instance.ActiveWeapons)
                        if (w != null && w.gameObject.activeInHierarchy && w.GetComponent<WeaponBuffFx>() == null) weaponFx.Add(WeaponBuffFx.Attach(w, buffColor));
                weaponFx.RemoveAll(f => f == null);
                if (crystal == null) crystal = GetComponent<PlayerSlimeVisual>();
                if (crystal != null) crystal.SetMood(this, new PlayerSlimeVisual.Mood { flame = buffColor, flameBlend = 0.55f, spinMul = status.SpeedMul > 1.01f ? 1.6f : 1f });
            }
            else if (shownBuffColor.HasValue)
            {
                shownBuffColor = null;
                foreach (WeaponBuffFx f in weaponFx) if (f != null) f.End();
                weaponFx.Clear();
                if (crystal != null) crystal.ClearMood(this);
            }
        }
        else if (buff && (buffAura == null || strong != strongBuff || shownBuffColor != buffColor))
        {
            ClearBuff();
            strongBuff = strong; shownBuffColor = buffColor;
            Color c = buffColor;
            buffAura = SkillParticles.Rising(transform, c, 0.35f, strong ? 26f : 16f, 1f, strong ? 0.16f : 0.12f);
            if (enemyVisual != null) enemyVisual.SetSkillOutline(c);   // ★ 2026-11-14 その色の縁取り（§1-10）
            else buffCircle = MagicCircleFx.Spawn(transform.position, 1.3f, SkillFx.A(c, 0.7f),
                strong ? MagicCircleTextures.Style.Beast : MagicCircleTextures.Style.Hex, 9999f, transform);
        }
        else if (!buff && buffAura != null) { ClearBuff(); shownBuffColor = null; }

        // 守り（プレイヤーで色つきの守り＝祈りの灯のベールなど、スキル側が描く物は出さない）
        bool guard = status.DamageTakenMul < 0.99f && !(isPlayer && status.GuardColor.HasValue);
        if (guard && guardGlow == null)
            guardGlow = SkillFx.Make("GuardGlow", SkillFx.Glow, transform.position + Vector3.up * 0.3f, 1.4f, GuardColor, "Effect", 2, transform);
        if (guardGlow != null)
        {
            if (!guard) { Destroy(guardGlow.gameObject); guardGlow = null; }
            else guardGlow.color = SkillFx.A(GuardColor, GuardColor.a * (0.7f + 0.3f * Mathf.Sin(Time.time * 6f)));
        }

        // 遅い・弱り（落ちる粒）
        slowDrip = Toggle(slowDrip, status.SpeedMul < 0.99f || status.Stunned, SlowColor);

        // ★ 2026-11-14 遅くなった敵：頭の上に小さな紫の文字の輪が回り続ける（遅い間ずっと）
        bool slowRuneOn = status.SpeedMul < 0.99f && !status.Stunned && GetComponent<EnemyController>() != null;
        if (slowRuneOn && slowRune == null)
            slowRune = SkillFx.Make("SlowRune", MagicCircleTextures.Get(MagicCircleTextures.Style.Rune, MagicCircleTextures.Layer.Outer),
                transform.position, 0.55f, RuneColor, "Effect", 12, transform);
        if (slowRune != null)
        {
            if (!slowRuneOn) { Destroy(slowRune.gameObject); slowRune = null; }
            else
            {
                slowRune.transform.position = transform.position + new Vector3(0f, HeadY + 0.05f * Mathf.Sin(Time.time * 3f), 0f);
                slowRune.transform.localRotation = Quaternion.Euler(0f, 0f, Time.time * 90f);
                slowRune.color = SkillFx.A(RuneColor, 0.65f + 0.2f * Mathf.Sin(Time.time * 6f));
            }
        }
        // ★ 2026-11-14 武器が鈍ったプレイヤー：頭の上に黒い羽の印
        bool feather = status.SpeedMul < 0.99f && status.SpeedMul >= 0.5f && GetComponent<PlayerController>() != null;
        if (feather && hinderFeather == null)
            hinderFeather = SkillFx.Make("HinderFeather", SkillFx.Glow, transform.position, 0.3f, new Color(0.12f, 0.08f, 0.18f, 0.95f), "Effect", 12, transform);
        if (hinderFeather != null)
        {
            if (!feather) { Destroy(hinderFeather.gameObject); hinderFeather = null; }
            else
            {
                hinderFeather.transform.position = transform.position + new Vector3(0.15f * Mathf.Sin(Time.time * 2f), HeadY + 0.1f + 0.06f * Mathf.Sin(Time.time * 4f), 0f);
                hinderFeather.transform.localRotation = Quaternion.Euler(0f, 0f, 35f + 10f * Mathf.Sin(Time.time * 2f));
                float native = hinderFeather.sprite != null ? hinderFeather.sprite.bounds.size.x : 1f;
                hinderFeather.transform.localScale = new Vector3(0.42f / native, 0.16f / native, 1f);
            }
        }
        weakDrip = Toggle(weakDrip, status.DamageTakenMul > 1.01f, WeakColor);

        // ★ 2026-11-14 縛られている：足元に茶色の根の輪（細い根が 4 本巻き付く）。もがくように小さく揺れる
        bool bound = status.Bound;
        if (bound && bindRoots == null)
        {
            bindRoots = new SpriteRenderer[5];
            bindRoots[0] = SkillFx.Make("BindRing", SkillFx.Ring, transform.position, 0.9f, new Color(0.45f, 0.3f, 0.12f, 0.9f), "Shadow", 4, transform);
            for (int i = 1; i < 5; i++) bindRoots[i] = SkillFx.Make("BindRoot", SkillFx.Glow, transform.position, 0.1f, new Color(0.5f, 0.35f, 0.15f, 0.95f), "Effect", 3, transform);
        }
        if (bindRoots != null)
        {
            if (!bound) { foreach (var r in bindRoots) if (r != null) Destroy(r.gameObject); bindRoots = null; }
            else
            {
                float t = Time.time;
                bindRoots[0].transform.position = transform.position + Vector3.down * 0.2f;
                for (int i = 1; i < 5; i++)
                {
                    SpriteRenderer r = bindRoots[i];
                    if (r == null) continue;
                    float a = (i * 90f + 20f * Mathf.Sin(t * 3f + i)) * Mathf.Deg2Rad;
                    r.transform.position = transform.position + new Vector3(Mathf.Cos(a) * 0.3f, -0.1f + Mathf.Sin(a) * 0.12f + 0.12f, 0f);
                    r.transform.rotation = Quaternion.Euler(0f, 0f, a * Mathf.Rad2Deg + 90f + 25f * Mathf.Sin(t * 5f + i));
                    float native = r.sprite.bounds.size.x;
                    r.transform.localScale = new Vector3(0.07f / native, 0.42f / native, 1f);
                }
            }
        }

        // すくみ：頭の上を星が回る
        bool stunned = status.Stunned || status.SpeedMul < 0.5f;
        if (stunned && stars == null)
        {
            stars = new SpriteRenderer[3];
            for (int i = 0; i < 3; i++)
                stars[i] = SkillFx.Make("StunStar", SkillFx.Glow, transform.position, 0.28f, StarColor, "Effect", 12, transform);
        }
        if (stars != null)
        {
            if (!stunned) { foreach (var s in stars) if (s != null) Destroy(s.gameObject); stars = null; }
            else
                for (int i = 0; i < 3; i++)
                {
                    float a = Time.time * 6f + i * Mathf.PI * 2f / 3f;
                    if (stars[i] != null)
                        stars[i].transform.position = transform.position + new Vector3(Mathf.Cos(a) * 0.35f, HeadY + Mathf.Sin(a) * 0.1f, 0f);
                }
        }

        // 味方になっている（獣語り）：足元の緑の魔法陣と、立ちのぼる緑の光
        bool charmed = status.Charmed;
        if (charmed && charmAura == null)
        {
            Color g = new Color(0.45f, 1f, 0.6f, 0.9f);
            charmAura = SkillParticles.Rising(transform, g, 0.3f, 14f, 0.8f, 0.12f);
            // ★ 2026-11-14 味方になった獣は緑の縁取り（文字の「♪」はやめた。§4-8）。魔法陣は出さない
            if (enemyVisual != null) enemyVisual.SetSkillOutline(g);
            else charmCircle = MagicCircleFx.Spawn(transform.position, 1.2f, SkillFx.A(g, 0.7f), MagicCircleTextures.Style.Rune, 9999f, transform);
        }
        else if (!charmed && charmAura != null)
        {
            var em = charmAura.emission; em.enabled = false;
            Destroy(charmAura.gameObject, 1f); charmAura = null;
            if (charmCircle != null) { charmCircle.Close(); charmCircle = null; }
            if (enemyVisual != null && buffAura == null) enemyVisual.SetSkillOutline(null);
        }

        // よけ：足元の白い光の輪
        bool dodge = status.DodgeCharges > 0;
        if (dodge && dodgeRing == null)
            dodgeRing = SkillFx.Make("DodgeRing", SkillFx.Ring, transform.position, 1.1f, new Color(0.85f, 1f, 0.85f, 0.5f), "Shadow", 3, transform);
        if (dodgeRing != null)
        {
            if (!dodge) { Destroy(dodgeRing.gameObject); dodgeRing = null; }
            else dodgeRing.color = new Color(0.85f, 1f, 0.85f, 0.35f + 0.2f * Mathf.Sin(Time.time * 4f));
        }
    }

    // ★ 2026-10-29 シールドと無敵
    void LateUpdate()
    {
        if (status == null) return;
        bool shield = status.Shield > 0f;
        if (shield && shieldBubble == null)
            shieldBubble = SkillFx.Make("ShieldBubble", SkillFx.Glow, transform.position + Vector3.up * 0.3f, 1.7f, new Color(0.55f, 0.9f, 1f, 0.45f), "Effect", 3, transform);
        if (shieldBubble != null)
        {
            if (!shield) { SkillFx.Burst(transform.position + Vector3.up * 0.3f, 0.3f, 1.8f, new Color(0.6f, 0.9f, 1f, 0.6f), 0.35f); Destroy(shieldBubble.gameObject); shieldBubble = null; }
            else shieldBubble.color = new Color(0.55f, 0.9f, 1f, 0.35f + 0.12f * Mathf.Sin(Time.time * 5f));
        }
        bool inv = status.Invincible;
        if (inv && invincibleGlow == null)
            invincibleGlow = SkillFx.Make("InvincibleGlow", SkillFx.Ring, transform.position + Vector3.up * 0.3f, 1.9f, new Color(1f, 0.85f, 0.3f, 0.8f), "Effect", 4, transform);
        if (invincibleGlow != null)
        {
            if (!inv) { Destroy(invincibleGlow.gameObject); invincibleGlow = null; }
            else
            {
                // 終わりが近いと速く点滅する
                float f = status.InvincibleLeft < 1.5f ? 18f : 6f;
                invincibleGlow.color = new Color(1f, 0.85f, 0.3f, 0.45f + 0.35f * Mathf.Sin(Time.time * f));
            }
        }
    }

    ParticleSystem Toggle(ParticleSystem ps, bool on, Color color)
    {
        if (on && ps == null)
        {
            ps = SkillParticles.Rising(transform, color, 0.3f, 10f, -0.6f, 0.1f);
            ps.transform.localPosition = new Vector3(0f, HeadY - 0.2f, 0f);
        }
        else if (!on && ps != null)
        {
            var em = ps.emission; em.enabled = false;
            Destroy(ps.gameObject, 1f);
            ps = null;
        }
        return ps;
    }

    void ClearBuff()
    {
        if (buffAura != null) { var em = buffAura.emission; em.enabled = false; Destroy(buffAura.gameObject, 1f); buffAura = null; }
        if (buffCircle != null) { buffCircle.Close(); buffCircle = null; }
        if (enemyVisual != null && !(status != null && status.Charmed)) enemyVisual.SetSkillOutline(null);
    }

    void OnDestroy()
    {
        if (buffCircle != null) buffCircle.Close();
        if (charmCircle != null) charmCircle.Close();
        foreach (WeaponBuffFx f in weaponFx) if (f != null) f.End();
        if (crystal != null) crystal.ClearMood(this);
    }
}
