using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// ★ 10章：精霊のスキル（2026-11-02）。魔弾の豪雨・重力井戸は7章の FieldSkill（Rain・Gravity）
//   魔剣の一閃（MagicSwordFlash）：光の剣が直線に斬り抜けて戻る（往復で2回当たる）。HPを払う
//   流星落とし（MeteorDrop）：なぞった向きの線に沿って、流れ星が端から順に5つ落ちる
//   衛星爆破（SatelliteBurst）：8秒、自分の周りに珠を3つ回し、触れた相手の所で爆発
//   魔力暴走（ManaOverload）：MPを全部使い、狙った所で爆発。使ったMPが多いほど範囲もダメージも大きい
//   精霊の呼び出し（SpiritSummon）：火の精霊を15秒呼ぶ。HPを10%払うと2体
//   血魔変換（BloodToMana・常時）：HPを払った時、その20%をMPとして得る
//   潮の満ち引き（EbbAndFlow）：HPとMPの割合を入れ替える（敵が使うと、HPを半分回復する）
//   正午の陽光（NoonSunlight）：8秒、画面の全部の相手が燃え続け、自分の攻撃×1.3
public class MagicSwordFlashSkill : DragSkillBase
{
    public override void CollectHighlights(List<Component> into)
    {
        Vector2 d;
        if (!AimPreviewDirection(out d)) { Transform t = NearestOpponent(); d = t != null ? (Vector2)(t.position - CasterPosition) : Vector2.up; }
        d.Normalize();
        Vector2 o = CasterPosition;
        foreach (Component c in SkillEffects.OpponentsIn(caster, CasterPosition, LeveledRadius(length) + 1f))
        {
            Vector2 p = (Vector2)c.transform.position - o;
            float along = Vector2.Dot(p, d);
            if (along > 0f && along <= LeveledRadius(length) && Mathf.Abs(d.x * p.y - d.y * p.x) <= 0.8f) into.Add(c);
        }
    }
    protected override SkillCastFx.Motif CastMotif => SkillCastFx.Motif.Rage;
    public override bool PlayerUsesRange => true;
    protected override EnemyPartsVisual.SkillPose EnemyPose => EnemyPartsVisual.SkillPose.Attack;
    protected override float DefaultEnemyWindup => 0.6f;
    protected override MagicCircleTextures.Style? CastCircle => MagicCircleTextures.Style.Star;
    protected override Color SkillColor => new Color(0.9f, 0.3f, 0.4f, 0.95f);
    public float length = 7f;

    public override void ShowAimPreview(bool on)
    {
        if (!on || !CasterAlive) { base.ShowAimPreview(false); return; }
        Transform t = NearestOpponent();
        Vector2 d = t != null ? (Vector2)(t.position - CasterPosition) : Vector2.up;
        AimPreview.ShowLane(CasterTransform, d, LeveledRadius(length), 1.2f);
    }
    public override void UpdateAimPreview(Vector2 screenDirection) { if (screenDirection.sqrMagnitude > 4f) AimPreview.SetDirection(screenDirection); }
    protected override bool AIWantsToCast() => NearestOpponent(length) != null;

    protected override void OnActivate()
    {
        Vector2 dir = fireDirection.sqrMagnitude > 0.0001f ? fireDirection.normalized : Vector2.up;
        StartCoroutine(Slash(dir, LeveledRadius(length), CalculateDamage(LevelData)));
    }

    IEnumerator Slash(Vector2 dir, float len, float damage)
    {
        Vector3 from = CasterPosition, to = from + (Vector3)(dir * len);
        for (int pass = 0; pass < 2; pass++)
        {
            Chapter4Runner.Line(from, to, SkillColor, 0.12f, 0.25f);
            foreach (Component c in SkillEffects.OpponentsIn(caster, from, len + 1f))
            {
                Vector2 rel = c.transform.position - from;
                float along = Vector2.Dot(rel, dir);
                if (along < 0f || along > len || Mathf.Abs(dir.x * rel.y - dir.y * rel.x) > 0.8f) continue;
                SkillEffects.Damage(c, damage);
                SkillEffects.Push(c, c.transform.position - from, 1f);
                MeleeImpactEffect.PlaySlash(c.transform.position + Vector3.up * 0.15f, dir, WeaponElement.Magic, pass == 1);
            }
            yield return new WaitForSeconds(0.3f);
        }
    }

    public override void Describe(List<(string label, string value)> o, SkillLevelData lv, int level) { o.Add(("届く", $"{length * Rng(lv):0.#}")); o.Add(("往復", "2回")); }
}

public class MeteorDropSkill : DragSkillBase
{
    public override void CollectHighlights(List<Component> into) { foreach (Component c in SkillEffects.OpponentsIn(caster, CasterPosition, length)) into.Add(c); }
    protected override SkillCastFx.Motif CastMotif => SkillCastFx.Motif.Arcane;
    public override bool PlayerUsesRange => true;
    protected override EnemyPartsVisual.SkillPose EnemyPose => EnemyPartsVisual.SkillPose.Raise;
    protected override float DefaultEnemyWindup => 1.0f;
    protected override MagicCircleTextures.Style? CastCircle => MagicCircleTextures.Style.Star;
    protected override Color SkillColor => new Color(0.6f, 0.75f, 1f, 0.95f);
    public int count = 5;
    public float length = 7f, radius = 1.0f, warn = 0.6f;

    public override void ShowAimPreview(bool on)
    {
        if (!on || !CasterAlive) { base.ShowAimPreview(false); return; }
        Transform t = NearestOpponent();
        Vector2 d = t != null ? (Vector2)(t.position - CasterPosition) : Vector2.up;
        AimPreview.ShowLane(CasterTransform, d, LeveledRadius(length), radius * 2f);
    }
    public override void UpdateAimPreview(Vector2 screenDirection) { if (screenDirection.sqrMagnitude > 4f) AimPreview.SetDirection(screenDirection); }
    protected override bool AIWantsToCast() => NearestOpponent(length) != null;

    protected override void OnActivate()
    {
        Vector2 dir = fireDirection.sqrMagnitude > 0.0001f ? fireDirection.normalized : Vector2.up;
        StartCoroutine(Drop(dir, LeveledRadius(length), CalculateDamage(LevelData), count + (currentLevel >= 5 ? 2 : 0)));
    }

    IEnumerator Drop(Vector2 dir, float len, float damage, int n)
    {
        Vector3 from = CasterPosition + (Vector3)(dir * 1.2f);
        for (int i = 0; i < n; i++)
        {
            Vector3 at = from + (Vector3)(dir * (len - 1.2f) * i / Mathf.Max(1, n - 1));
            SkillFx.Burst(at, radius * 2f, radius * 2f, SkillFx.A(SkillColor, 0.4f), warn);
            StartCoroutine(Fall(at, damage));
            yield return new WaitForSeconds(0.25f);
        }
    }

    IEnumerator Fall(Vector3 at, float damage)
    {
        yield return new WaitForSeconds(warn);
        Chapter4Runner.Line(at + Vector3.up * 4f, at, SkillColor, 0.1f, 0.2f);
        SkillFx.Burst(at, 0.3f, radius * 2.4f, SkillColor, 0.35f, SkillFx.Glow);
        SkillParticles.Burst(at, SkillColor, 12, 3f, 0.4f, 0.1f);
        CameraShake.Shake(0.04f, 0.1f);
        foreach (Component c in SkillEffects.OpponentsIn(caster, at, radius)) { SkillEffects.Damage(c, damage); SkillEffects.Push(c, c.transform.position - at, 1.5f); }
    }

    public override void Describe(List<(string label, string value)> o, SkillLevelData lv, int level) { o.Add(("流れ星", $"{count + (level >= 5 ? 2 : 0)}つ")); o.Add(("線の長さ", $"{length * Rng(lv):0.#}")); }
}

public class SatelliteBurstSkill : SkillBase
{
    protected override SkillCastFx.Motif CastMotif => SkillCastFx.Motif.Arcane;
    public override bool PlayerUsesDuration => true;
    protected override EnemyPartsVisual.SkillPose EnemyPose => EnemyPartsVisual.SkillPose.Raise;
    protected override MagicCircleTextures.Style? CastCircle => MagicCircleTextures.Style.Hex;
    protected override Color SkillColor => new Color(0.7f, 0.85f, 1f, 0.95f);
    public float seconds = 8f, orbit = 1.4f, blast = 1.1f;
    public int orbs = 3;
    public Sprite orbSprite;

    protected override void OnActivate() => StartCoroutine(Orbit(seconds * Dur(LevelData), CalculateDamage(LevelData)));

    IEnumerator Orbit(float dur, float damage)
    {
        int n = orbs + (currentLevel >= 5 ? 1 : 0);
        List<GameObject> gos = new List<GameObject>();
        List<float> angles = new List<float>();
        for (int i = 0; i < n; i++)
        {
            GameObject g = new GameObject("Satellite");
            SpriteRenderer sr = g.AddComponent<SpriteRenderer>();
            sr.sprite = orbSprite != null ? orbSprite : SkillFx.Glow; sr.color = SkillColor;
            RenderLayers.Set(sr, "Effect"); sr.sortingOrder = 45;
            g.transform.localScale = Vector3.one * 0.35f;
            gos.Add(g); angles.Add(360f / n * i);
        }
        float t = 0f;
        while (t < dur && CasterAlive)
        {
            t += Time.deltaTime;
            for (int i = 0; i < gos.Count; i++)
            {
                if (gos[i] == null) continue;
                angles[i] += 150f * Time.deltaTime;
                Vector3 p = CasterPosition + new Vector3(Mathf.Cos(angles[i] * Mathf.Deg2Rad), Mathf.Sin(angles[i] * Mathf.Deg2Rad), 0f) * orbit;
                gos[i].transform.position = p;
                foreach (Component c in SkillEffects.OpponentsIn(caster, p, 0.45f))
                {
                    SkillFx.Burst(p, 0.3f, blast * 2.2f, SkillColor, 0.35f, SkillFx.Glow);
                    foreach (Component o in SkillEffects.OpponentsIn(caster, p, blast)) { SkillEffects.Damage(o, damage); SkillEffects.Push(o, o.transform.position - p, 1.5f); }
                    Destroy(gos[i]); gos[i] = null;
                    break;
                }
            }
            yield return null;
        }
        foreach (GameObject g in gos) if (g != null) Destroy(g);
    }

    public override void Describe(List<(string label, string value)> o, SkillLevelData lv, int level) { o.Add(("珠", $"{orbs + (level >= 5 ? 1 : 0)}つ")); o.Add(("回る", Sec(seconds * Dur(lv)))); }
}

public class ManaOverloadSkill : DragSkillBase
{
    public override void CollectHighlights(List<Component> into) { foreach (Component c in SkillEffects.OpponentsIn(caster, AimPoint(), Radius())) into.Add(c); }
    protected override SkillCastFx.Motif CastMotif => SkillCastFx.Motif.Arcane;
    public override bool PlayerUsesRange => true;
    protected override EnemyPartsVisual.SkillPose EnemyPose => EnemyPartsVisual.SkillPose.Raise;
    protected override float DefaultEnemyWindup => 1.5f;
    protected override MagicCircleTextures.Style? CastCircle => MagicCircleTextures.Style.Hex;
    protected override Color SkillColor => new Color(0.4f, 0.6f, 1f, 0.95f);
    public float distance = 4f;
    [Tooltip("MP 100 で半径がこの値（画面の半分）。MP が少ないと小さい")]
    public float radiusAt100 = 4.5f;
    public float enemyMp = 60f;
    Vector3 aimWorld;

    float Mp => IsEnemyCast ? enemyMp : (player != null ? player.CurrentMP : 0f);
    float Radius() => Mathf.Lerp(0.8f, radiusAt100, Mathf.Clamp01(Mp / 100f)) * Rng(LevelData);
    Vector3 AimPoint()
    {
        if (fireDirection.sqrMagnitude > 0.0001f) return CasterPosition + (Vector3)(fireDirection.normalized * distance);
        Transform t = NearestOpponent();
        return t != null ? t.position : CasterPosition + Vector3.up * distance;
    }
    public override void ShowAimPreview(bool on)
    {
        if (!on || !CasterAlive) { base.ShowAimPreview(false); return; }
        Transform t = NearestOpponent();
        Vector2 d = t != null ? (Vector2)(t.position - CasterPosition) : Vector2.up;
        AimPreview.ShowLane(CasterTransform, d, distance, 0.3f, endCircle: true, endRadius: Radius());
    }
    public override void UpdateAimPreview(Vector2 screenDirection) { if (screenDirection.sqrMagnitude > 4f) AimPreview.SetDirection(screenDirection); }
    protected override void AimAtWorld(Vector3 worldPos, Vector2 direction) { aimWorld = worldPos; }
    protected override bool AIWantsToCast() => NearestOpponent(distance + 3f) != null;

    protected override void OnActivate()
    {
        float mp = Mp;
        float r = Radius();
        float damage = CalculateDamage(LevelData) * (0.5f + mp / 100f);
        if (!IsEnemyCast && player != null) player.ConsumeMP(Mathf.FloorToInt(player.CurrentMP));
        Vector3 at = IsEnemyCast && aimWorld != Vector3.zero ? aimWorld : AimPoint();
        SkillFx.Burst(at, 0.5f, r * 2.2f, SkillColor, 0.5f, SkillFx.Glow);
        SkillFx.Burst(at, 0.4f, r * 2.5f, new Color(1f, 1f, 1f, 0.6f), 0.4f);
        SkillParticles.Burst(at, SkillColor, 30, 5f, 0.6f, 0.14f);
        CameraShake.Shake(0.12f + r * 0.02f, 0.3f);
        Sound.PlayFirst("explosion", Sound.EnemyHit, 1f);
        foreach (Component c in SkillEffects.OpponentsIn(caster, at, r)) { SkillEffects.Damage(c, damage); SkillEffects.Push(c, c.transform.position - at, 2.5f); }
    }

    public override void Describe(List<(string label, string value)> o, SkillLevelData lv, int level) { o.Add(("MP", "全部使う")); o.Add(("MP100で半径", $"{radiusAt100 * Rng(lv):0.#}")); }
}

public class SpiritSummonSkill : SkillBase
{
    protected override SkillCastFx.Motif CastMotif => SkillCastFx.Motif.Summon;
    public override bool PlayerUsesDuration => true;
    protected override EnemyPartsVisual.SkillPose EnemyPose => EnemyPartsVisual.SkillPose.Raise;
    protected override MagicCircleTextures.Style? CastCircle => MagicCircleTextures.Style.Rune;
    protected override Color SkillColor => new Color(1f, 0.6f, 0.3f, 0.95f);
    public GameObject spiritPrefab;
    public float life = 15f;
    public int maxAlive = 3;
    readonly List<GameObject> summoned = new List<GameObject>();

    protected override bool AIWantsToCast() { summoned.RemoveAll(g => g == null); return summoned.Count < maxAlive && NearestOpponent(9f) != null; }

    protected override void OnActivate()
    {
        if (spiritPrefab == null) return;
        float dur = life * Dur(LevelData);
        int n = 1;
        if (!IsEnemyCast && player != null && player.HPRatio > 0.3f) { player.PayHP(player.MaxHP * 0.1f); n = 2; }
        if (currentLevel >= 5) n++;
        for (int i = 0; i < n; i++)
        {
            Vector3 p = CasterPosition + new Vector3((i - (n - 1) * 0.5f) * 0.9f, IsEnemyCast ? -0.4f : 0.6f, 0f);
            if (!IsEnemyCast) AllyBeast.Spawn(caster, spiritPrefab, p, CalculateDamage(LevelData), dur, SkillColor);
            else
            {
                GameObject g = Object.Instantiate(spiritPrefab, p, Quaternion.identity);
                EnemyController ec = g.GetComponent<EnemyController>();
                if (ec != null) ec.isSummoned = true;
                summoned.Add(g);
            }
            SkillParticles.Burst(p, SkillColor, 10, 2f, 0.4f, 0.1f);
        }
    }

    public override void Describe(List<(string label, string value)> o, SkillLevelData lv, int level) { o.Add(("精霊", $"1体（HP10%を払うと2体）・{Sec(life * Dur(lv))}")); }
}

public class BloodToManaSkill : SkillBase
{
    public override bool IsPassive => true;
    protected override Color SkillColor => new Color(0.6f, 0.4f, 1f, 0.9f);
    float tick;
    protected override void Update()
    {
        base.Update();
        if (!CasterAlive || IsEnemyCast) return;
        tick += Time.deltaTime;
        if (tick < 0.3f) return;
        tick = 0f;
        Chapter10Field.KeepBloodToMana(0.5f);
    }
    protected override void OnActivate() { }
    public override void Describe(List<(string label, string value)> o, SkillLevelData lv, int level) { o.Add(("払ったHPの", "20%がMPに")); }
}

public class EbbAndFlowSkill : SkillBase
{
    protected override SkillCastFx.Motif CastMotif => SkillCastFx.Motif.Holy;
    protected override EnemyPartsVisual.SkillPose EnemyPose => EnemyPartsVisual.SkillPose.Raise;
    protected override MagicCircleTextures.Style? CastCircle => MagicCircleTextures.Style.Hex;
    protected override Color SkillColor => new Color(0.4f, 0.7f, 1f, 0.95f);

    protected override bool AIWantsToCast() => caster != null && caster.HPRatio < 0.45f;

    protected override void OnActivate()
    {
        Vector3 p = CasterPosition;
        SkillFx.Burst(p, 0.4f, 2.4f, new Color(0.9f, 0.3f, 0.4f, 0.8f), 0.5f, SkillFx.Glow);
        SkillFx.Burst(p, 0.4f, 2.4f, SkillColor, 0.7f, SkillFx.Glow);
        if (IsEnemyCast)
        {
            if (caster is EnemySkillCaster ec && ec.Enemy != null) ec.Enemy.HealHP(ec.Enemy.maxHP * 0.5f);
            return;
        }
        if (player == null) return;
        float hp = player.HPRatio, mp = player.MPRatio;
        // HPの割合とMPの割合を入れ替える
        float newHp = Mathf.Max(0.05f, mp), newMp = hp;
        float dh = newHp * player.MaxHP - player.MaxHP * hp;
        if (dh >= 0f) player.Heal(dh); else player.PayHP(-dh);
        player.ConsumeMP(Mathf.FloorToInt(player.CurrentMP));
        player.RecoverMPInstant(player.MaxMP * newMp);
    }

    public override void Describe(List<(string label, string value)> o, SkillLevelData lv, int level) { o.Add(("HPとMP", "割合を入れ替える")); }
}

public class NoonSunlightSkill : SkillBase
{
    public override void CollectHighlights(List<Component> into) { foreach (Component c in SkillEffects.OpponentsIn(caster, CasterPosition, 20f)) into.Add(c); }
    protected override SkillCastFx.Motif CastMotif => SkillCastFx.Motif.Holy;
    public override bool PlayerUsesDuration => true;
    protected override EnemyPartsVisual.SkillPose EnemyPose => EnemyPartsVisual.SkillPose.Raise;
    protected override float DefaultEnemyWindup => 1.5f;
    protected override MagicCircleTextures.Style? CastCircle => MagicCircleTextures.Style.Holy;
    protected override Color SkillColor => new Color(1f, 0.85f, 0.3f, 0.95f);
    public float seconds = 8f, power = 1.3f;

    protected override void OnActivate()
    {
        float dur = seconds * Dur(LevelData);
        Component self = caster != null ? caster.Transform : null;
        if (self != null) SkillStatus.Of(self).Add(dur, power: power);
        StartCoroutine(Burn(dur, CalculateDamage(LevelData)));
    }

    IEnumerator Burn(float dur, float damage)
    {
        float t = 0f;
        Vector3 c = CasterPosition;
        SkillFx.Burst(c + Vector3.up * 3f, 1f, 6f, SkillColor, 0.8f, SkillFx.Glow);
        while (t < dur)
        {
            t += 0.5f;
            foreach (Component o in SkillEffects.OpponentsIn(caster, c, 20f))
            {
                SkillEffects.Damage(o, damage * 0.12f);
                SkillParticles.Burst(o.transform.position + Vector3.up * 0.3f, SkillColor, 2, 1.2f, 0.35f, 0.08f, -1f);
            }
            yield return new WaitForSeconds(0.5f);
        }
    }

    public override void Describe(List<(string label, string value)> o, SkillLevelData lv, int level) { o.Add(("全部の敵が燃える", Sec(seconds * Dur(lv)))); o.Add(("自分の攻撃", Mul(power))); }
}
