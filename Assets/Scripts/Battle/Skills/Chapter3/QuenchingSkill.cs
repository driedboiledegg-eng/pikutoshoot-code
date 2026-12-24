using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
// ★ 3章：焼き入れ（鍛冶の名工。2026-11-16 作り直し：docs/CHAPTER3_SKILL_REDESIGN.md §9）自動・型A「固い敵に当たると、刃が焼き入れされる」
//   発動：3 秒のうちに、武器の攻撃が 3 回、敵の防御に 4 割以上削られた時（2026-11-16 ゆるめた。前は 2 秒・半分）
//   効き目：焼き入れの間、武器の攻撃が敵の防御を無視（SkillStatus.PlayerPierce）。Lv3 からスキルも無視。CT は焼き入れが終わってから数える
//   Lv：5/5/6/6/8 秒、MP 35/32/32/29/29、CT 26/26/25/25/24
//   演出（鍛え直しの「炉と槌・赤〜白」と分けて「水と蒸気・青い鋼」）：
//     きっかけ：弾かれた武器からキンと火花・結晶の面が一瞬橙 → 魂の火が赤橙、武器の輪を炎の文字の輪が走って武器が 1 本ずつ赤く焼ける
//     → 結晶の真上に水の魔法陣、光の雨が武器へ降ってジュッと白い蒸気 → 蒸気が晴れると青い鋼・刃の縁にキラン
//     → 焼き入れの間：白い光の筋がときどき流れる。固い敵に当たるとザクッ、火花が背中側へ突き抜ける → 最後の 1 秒で青さが薄れて湯気
//   敵（鍛冶の名工・魔法陣あり）：真っ赤な刃を掲げ、足元に炎の魔法陣・頭上に水の魔法陣・仲間（半径 3.5）に赤い輪
//     → 輪の中の仲間の武器が青い鋼に（6 秒）。その間、仲間の攻撃はプレイヤーの守りを通す（SkillStatus.AddGuardPierce）・攻撃 ×1.15
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
public class QuenchingSkill : AutoSkillBase
{
    public override SkillChannel Channels => SkillChannel.Buff | SkillChannel.Auto;
    protected override MagicCircleTextures.Style? CastCircle => MagicCircleTextures.Style.Star;
    protected override Color SkillColor => fire;
    protected override SkillCastFx.Motif CastMotif => SkillCastFx.Motif.Quiet;
    protected override float PlayerChargeTime => 0.5f;
    protected override float DefaultEnemyWindup => 1.0f;
    protected override bool StunCancelsWindup => true;
    protected override EnemyPartsVisual.SkillPose EnemyPose => EnemyPartsVisual.SkillPose.Quench;   // ★ 2026-12-23 胸の前で赤く光る → 振り下ろす

    [Header("=== 焼き入れ ===")]
    [Tooltip("発動：この秒数のうちに、武器の攻撃がこの回数、防御にこの割合以上削られた時")]
    public float window = 3f;
    public int hitsNeeded = 3;
    public float cutRatio = 0.4f;
    [Header("=== 敵（鍛冶の名工）===")]
    [Tooltip("仲間に効く半径・秒数・攻撃の倍率")]
    public float enemyRadius = 3.5f;
    public float enemySeconds = 6f;
    public float enemyPower = 1.15f;
    public Color fire = new Color(1f, 0.55f, 0.25f, 0.9f);

    static readonly float[] Seconds = { 5f, 5f, 6f, 6f, 8f };
    static readonly Color RedHot = new Color(1f, 0.3f, 0.12f, 1f);
    static readonly Color Water = new Color(0.55f, 0.85f, 1f, 0.9f);
    static readonly Color Steel = new Color(0.62f, 0.78f, 1f, 1f);
    static readonly Color Steam = new Color(0.95f, 0.97f, 1f, 0.55f);
    const float RainTime = 0.5f, RevealTime = 0.2f;
    static int I(int level) => Mathf.Clamp(level, 1, 5) - 1;

    readonly List<float> hardHits = new List<float>();
    readonly List<SpriteRenderer> weaponGlow = new List<SpriteRenderer>();
    readonly object moodKey = new object();
    bool busy;
    float quenchUntil;
    bool Quenched => !IsEnemyCast && Time.time < quenchUntil;
    MagicCircleFx overhead;
    SkillRangeMark allyRing;
    Coroutine chargeRoutine;

    void OnEnable() { EnemyController.WeaponHitTaken += OnWeaponHit; }
    void OnDisable() { EnemyController.WeaponHitTaken -= OnWeaponHit; }

    // ─── 武器の当たり（プレイヤーの武器 → 敵）───
    void OnWeaponHit(EnemyController enemy, float damage, float finalDamage)
    {
        if (IsEnemyCast || caster == null || enemy == null) return;
        Vector3 at = enemy.transform.position;
        WeaponBase w = HitContext.weapon;
        if (Quenched)
        {
            // 固い敵に当たるとザクッ、火花が敵を突き抜けて背中側へ細い光の線
            if (enemy.defensePower <= 0f) return;
            Vector3 dir = w != null ? at - w.transform.position : at - CasterPosition;
            dir.z = 0f;
            dir = dir.sqrMagnitude > 0.0001f ? dir.normalized : Vector3.up;
            Sound.PlayFirst("quench_slash", Sound.EnemyHitCrit, 0.6f, null, 0.08f);
            SkillFx.Beam(at - dir * 0.15f, at + dir * 0.9f, SkillFx.A(Color.white, 0.9f), 0.14f, 0.05f);
            SkillParticles.Burst(at + dir * 0.3f, Steel, 5, 3.2f, 0.25f, 0.06f);
            return;
        }
        if (busy || damage <= 0f || finalDamage > damage * (1f - cutRatio)) return;
        hardHits.Add(Time.time);
        // 弾かれた武器からキンと火花
        Vector3 spark = w != null ? Vector3.Lerp(w.transform.position, at, 0.7f) : at;
        Sound.PlayFirst("quench_clink", Sound.Block, 0.35f, null, 0.12f);
        SkillParticles.Burst(spark, fire, 4, 2.6f, 0.22f, 0.06f, 3f);
    }

    protected override void Update()
    {
        base.Update();
        while (hardHits.Count > 0 && Time.time - hardHits[0] > window) hardHits.RemoveAt(0);
    }

    protected override bool CheckCondition() => !busy && !Quenched && hardHits.Count >= hitsNeeded;

    static Transform WeaponOf(EnemyController e)
    {
        EnemyWeapon w = e.GetComponentInChildren<EnemyWeapon>();
        if (w != null) return w.transform;
        EnemyMeleeWeapon m = e.GetComponentInChildren<EnemyMeleeWeapon>();
        return m != null ? m.transform : null;
    }

    protected override bool AIWantsToCast()
    {
        foreach (Component c in SkillEffects.AlliesIn(caster, CasterPosition, enemyRadius))
            if (c is EnemyController e && !e.IsDeadNow && WeaponOf(e) != null) return true;
        return false;
    }

    static List<WeaponBase> Weapons()
    {
        List<WeaponBase> list = new List<WeaponBase>();
        if (WeaponSlotManager.Instance != null)
            foreach (WeaponBase w in WeaponSlotManager.Instance.ActiveWeapons)
                if (w != null && w.gameObject.activeInHierarchy) list.Add(w);
        return list;
    }

    // ─── ため ───
    protected override SkillCastFx.Charge BeginChargeFx(float duration)
    {
        SkillCastFx.Charge c = base.BeginChargeFx(duration);
        if (IsEnemyCast)
        {
            // 予告：頭上に水の魔法陣・周りの仲間に赤い輪（足元の炎の魔法陣は共通の予告）
            overhead = MagicCircleFx.Spawn(CasterPosition + Vector3.up * 1.5f, 1.3f, SkillFx.A(Water, 0.9f), MagicCircleTextures.Style.Hex,
                duration + 0.4f, CasterTransform, "Shadow", 30, unfold: 0.3f);   // ★ 2026-12-11 体の後ろ（魔法陣で体が隠れないように）
            allyRing = SkillFx.GroundRing(CasterPosition, enemyRadius, SkillFx.A(RedHot, 0.6f), duration + 0.3f, CasterTransform);
        }
        else
        {
            busy = true;
            hardHits.Clear();
            chargeRoutine = StartCoroutine(Heat(duration));
        }
        return c;
    }

    protected override void OnChargeCancelled()
    {
        if (chargeRoutine != null) { StopCoroutine(chargeRoutine); chargeRoutine = null; }
        ClearWarn();
        ClearGlow();
        ClearMood();
        busy = false;
    }

    void ClearWarn()
    {
        if (overhead != null) { overhead.Close(); overhead = null; }
        if (allyRing != null) { allyRing.Close(); allyRing = null; }
    }
    void ClearMood()
    {
        PlayerSlimeVisual v = PlayerSlimeVisual.Current;
        if (v != null) v.ClearMood(moodKey);
    }
    void ClearGlow()
    {
        foreach (SpriteRenderer sr in weaponGlow) if (sr != null) Destroy(sr.gameObject);
        weaponGlow.Clear();
    }
    protected override void OnDestroy()
    {
        ClearWarn();
        ClearGlow();
        ClearMood();
        base.OnDestroy();
    }

    // 0〜0.5 秒：魂の火が赤橙に燃え上がる。武器の輪に沿って炎の文字の輪が走り、通った順に武器が 1 本ずつ赤く焼ける
    IEnumerator Heat(float d)
    {
        PlayerSlimeVisual v = PlayerSlimeVisual.Current;
        if (v != null)
        {
            v.FlashCrystal(0.7f);
            v.SetMood(moodKey, new PlayerSlimeVisual.Mood { flame = RedHot, flameBlend = 0.9f, flameHeightMul = 1.5f, facet = fire, facetBlend = 0.35f });
        }
        Sound.PlayFirst("quench_heat", Sound.SkillAuto, 0.8f);
        ClearGlow();
        List<WeaponBase> weapons = Weapons();
        Sprite glyph = MagicCircleTextures.Get(MagicCircleTextures.Style.Star, MagicCircleTextures.Layer.Core);
        int lit = 0;
        float glyphAt = 0f;
        for (float t = 0f; t < d; t += Time.deltaTime)
        {
            // 炎の文字が武器の輪を 1 周する
            while (glyphAt <= t / d && glyphAt <= 1f)
            {
                float a = (90f - glyphAt * 360f) * Mathf.Deg2Rad;
                Vector3 p = CasterPosition + new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f) * RingRadius(weapons);
                SkillFx.Burst(p, 0.34f, 0.2f, SkillFx.A(fire, 0.85f), 0.35f, glyph, "Effect", 6);
                SkillParticles.Burst(p, RedHot, 1, 0.8f, 0.3f, 0.06f, -1f);
                glyphAt += 1f / 18f;
            }
            while (lit < weapons.Count && t >= 0.1f * lit)
            {
                WeaponBase w = weapons[lit++];
                if (w == null) continue;
                SpriteRenderer g = SkillFx.Make("QuenchGlow", SkillFx.Glow, w.transform.position, 0.75f, SkillFx.A(RedHot, 0.7f), "Effect", 3, w.transform);
                g.transform.localPosition = Vector3.zero;
                weaponGlow.Add(g);
                SkillParticles.Burst(w.transform.position, fire, 6, 2f, 0.3f, 0.07f, -0.5f);
            }
            yield return null;
        }
        chargeRoutine = null;
    }
    float RingRadius(List<WeaponBase> weapons)
    {
        float r = 0f;
        foreach (WeaponBase w in weapons) if (w != null) r = Mathf.Max(r, Vector2.Distance(w.transform.position, CasterPosition));
        return r > 0.3f ? r : 1.3f;
    }

    protected override void OnActivate()
    {
        if (chargeRoutine != null) { StopCoroutine(chargeRoutine); chargeRoutine = null; }
        if (IsEnemyCast) { EnemyQuench(); return; }
        float seconds = Seconds[I(currentLevel)];
        busy = true;
        HoldCooldown(RainTime + seconds + 0.1f);
        StartCoroutine(Quench(seconds, currentLevel >= 3));
    }

    // 0.5〜1.0 秒：結晶の真上に水の魔法陣。水が光の雨になって武器の輪へ降り注ぎ、ジュッと白い蒸気 → 青い鋼
    IEnumerator Quench(float seconds, bool skillsToo)
    {
        Vector3 top = CasterPosition + Vector3.up * 1.7f;
        MagicCircleFx circle = MagicCircleFx.Spawn(top, 1.9f, SkillFx.A(Water, 0.95f), MagicCircleTextures.Style.Hex, RainTime + 0.3f, CasterTransform, "Effect", 30, unfold: 0.2f);
        Sound.PlayFirst("quench_water", Sound.SkillCast, 0.6f);
        // まだ赤くなっていない武器（ための途中で増えた・ためが短かった）も焼く
        List<WeaponBase> weapons = Weapons();
        while (weaponGlow.Count < weapons.Count)
        {
            WeaponBase w = weapons[weaponGlow.Count];
            SpriteRenderer g = SkillFx.Make("QuenchGlow", SkillFx.Glow, w.transform.position, 0.75f, SkillFx.A(RedHot, 0.7f), "Effect", 3, w.transform);
            g.transform.localPosition = Vector3.zero;
            weaponGlow.Add(g);
        }
        float drop = 0f;
        for (float t = 0f; t < RainTime && CasterAlive; t += Time.deltaTime)
        {
            top = CasterPosition + Vector3.up * 1.7f;
            drop -= Time.deltaTime;
            if (t > 0.12f && drop <= 0f)
            {
                drop = 0.03f;
                // 光の雨：魔法陣から武器へ
                foreach (SpriteRenderer g in weaponGlow)
                {
                    if (g == null || Random.value < 0.45f) continue;
                    Vector3 from = top + new Vector3(Random.Range(-0.7f, 0.7f), 0f, 0f);
                    Vector3 to = g.transform.position + (Vector3)(Random.insideUnitCircle * 0.12f);
                    SkillFx.Beam(Vector3.Lerp(from, to, 0.55f), to, SkillFx.A(Water, 0.8f), 0.09f, 0.04f);
                }
            }
            yield return null;
        }
        if (circle != null) circle.Close();
        if (!CasterAlive) { ClearGlow(); ClearMood(); busy = false; EndEffectNow(); yield break; }

        // ジュッ：大きな音と白い蒸気。ここから焼き入れ
        Sound.PlayFirst("quench_hiss", Sound.SkillAuto, 1f);
        CameraShake.Shake(0.06f, 0.15f);
        SkillStatus.PlayerPierce(seconds, skillsToo);
        quenchUntil = Time.time + seconds;
        PlayerSlimeVisual v = PlayerSlimeVisual.Current;
        if (v != null) { v.Swell(0.4f); v.FlashCrystal(0.6f); }
        foreach (SpriteRenderer g in weaponGlow)
        {
            if (g == null) continue;
            Vector3 p = g.transform.position;
            SkillParticles.Burst(p, Steam, 12, 1.4f, 0.8f, 0.2f, -1.2f);
            SkillParticles.Burst(p + Vector3.up * 0.1f, Color.white, 6, 2.2f, 0.4f, 0.1f, -0.6f);
            SkillFx.Burst(p, 0.2f, 0.9f, SkillFx.A(Color.white, 0.6f), 0.25f);
        }
        // 1.0〜1.2 秒：蒸気が晴れると武器は青みがかった鋼の色。刃の縁に白い光の筋がキラン。魂の火は水色へ
        for (float t = 0f; t < RevealTime; t += Time.deltaTime)
        {
            float k = t / RevealTime;
            foreach (SpriteRenderer g in weaponGlow) if (g != null) g.color = SkillFx.A(Color.Lerp(Color.white, Steel, k), 0.75f - 0.25f * k);
            yield return null;
        }
        ClearMood();
        Sound.PlayFirst("quench_gleam", Sound.ChargeFull, 0.6f);
        foreach (SpriteRenderer g in weaponGlow) if (g != null) Gleam(g.transform.position, 0.2f);

        // 焼き入れの間：刃の縁を白い光の筋がときどき流れる。最後の 1 秒で青さが薄れる
        float next = 0.5f;
        while (Time.time < quenchUntil && CasterAlive)
        {
            float left = quenchUntil - Time.time;
            float fade = Mathf.Clamp01(left);
            float pulse = 0.42f + 0.08f * Mathf.Sin(Time.time * 5f);
            foreach (SpriteRenderer g in weaponGlow) if (g != null) g.color = SkillFx.A(Steel, pulse * fade);
            next -= Time.deltaTime;
            if (next <= 0f && left > 1f)
            {
                next = Random.Range(0.35f, 0.7f);
                SpriteRenderer g = weaponGlow.Count > 0 ? weaponGlow[Random.Range(0, weaponGlow.Count)] : null;
                if (g != null && g.gameObject.activeInHierarchy) Gleam(g.transform.position, 0.14f);
            }
            yield return null;
        }
        // 終わり：小さく湯気が上がって元の色へ
        foreach (SpriteRenderer g in weaponGlow)
            if (g != null && g.gameObject.activeInHierarchy) SkillParticles.Burst(g.transform.position, Steam, 4, 0.7f, 0.6f, 0.12f, -0.9f);
        ClearGlow();
        quenchUntil = 0f;
        busy = false;
        hardHits.Clear();
        EndEffectNow();
    }

    // 刃の縁を走る白い光の筋
    static void Gleam(Vector3 at, float seconds)
    {
        Vector3 d = new Vector3(0.22f, 0.22f, 0f);
        SkillFx.Beam(at - d, at + d, SkillFx.A(Color.white, 0.95f), seconds, 0.05f);
        SkillFx.Burst(at + d, 0.05f, 0.3f, SkillFx.A(Color.white, 0.9f), seconds, SkillFx.Glow, "Effect", 8);
    }

    // ─── 敵（鍛冶の名工）───
    void EnemyQuench()
    {
        ClearWarn();
        Vector3 pos = CasterPosition;
        Sound.PlayFirst("quench_hiss", Sound.EnemySkill, 0.9f);
        SkillParticles.Burst(pos + Vector3.up * 0.6f, Steam, 16, 1.6f, 0.8f, 0.2f, -1.1f);
        SkillFx.Burst(pos, 0.5f, enemyRadius * 2f, SkillFx.A(Steel, 0.7f), 0.5f, SkillFx.Ring, "Shadow", 6);
        foreach (Component c in SkillEffects.AlliesIn(caster, pos, enemyRadius))
        {
            EnemyController e = c as EnemyController;
            if (e == null || e.IsDeadNow) continue;
            Transform wt = WeaponOf(e);
            if (wt == null) continue;
            SkillStatus st = SkillStatus.Of(e);
            st.AddGuardPierce(enemySeconds);
            st.Add(enemySeconds, power: enemyPower, color: Steel);
            SkillFx.Beam(pos + Vector3.up * 1.5f, wt.position, SkillFx.A(Water, 0.8f), 0.25f, 0.08f);
            SkillParticles.Burst(wt.position, Steam, 8, 1.2f, 0.7f, 0.16f, -1f);
            StartCoroutine(EnemySteel(st, wt));
        }
    }

    // 青い鋼になった仲間の武器（守りを通す間）
    IEnumerator EnemySteel(SkillStatus st, Transform weapon)
    {
        SpriteRenderer glow = SkillFx.Make("QuenchGlow_Enemy", SkillFx.Glow, weapon.position, 0.75f, SkillFx.A(Steel, 0.6f), "Effect", 4, weapon);
        glow.transform.localPosition = Vector3.zero;
        float next = 0.4f;
        while (st != null && weapon != null && st.GuardPierce)
        {
            float fade = Mathf.Clamp01(st.GuardPierceLeft);
            if (glow != null) glow.color = SkillFx.A(Steel, (0.5f + 0.12f * Mathf.Sin(Time.time * 6f)) * fade);
            next -= Time.deltaTime;
            if (next <= 0f) { next = Random.Range(0.5f, 0.9f); Gleam(weapon.position, 0.12f); }
            yield return null;
        }
        if (weapon != null) SkillParticles.Burst(weapon.position, Steam, 4, 0.7f, 0.5f, 0.12f, -0.8f);
        if (glow != null) Destroy(glow.gameObject);
    }

    public override void Describe(List<(string label, string value)> o, SkillLevelData lv, int level)
    {
        o.Add(("発動", $"{Sec(window)}のうちに、武器の攻撃が{hitsNeeded}回、敵の防御に{Mathf.RoundToInt(cutRatio * 10f)}割以上削られた時"));
        o.Add(("焼き入れ", $"{Sec(Seconds[I(level)])}の間、{(level >= 3 ? "武器とスキル" : "武器の攻撃")}が敵の防御を無視する"));
        o.Add(("CT", "焼き入れが終わってから"));
    }
}
