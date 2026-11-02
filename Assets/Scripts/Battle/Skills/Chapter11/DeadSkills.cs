using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// ★ 11章：死者のスキル（2026-11-02）
//   死者の兵（SoldiersOfTheDead）：seconds 秒の間に倒した敵が骸骨の兵として起き上がり、life 秒こちらの味方として戦う。敵（墓守）が使うと、倒れた英霊がすぐ骸骨（敵）になる
//   呪い（Curse）：狙った1体に seconds 秒、受けるダメージ +30%。呪われた敵が倒れると、近くの敵へ移る
//   衰弱（Weakness）：範囲の相手の攻撃 −30%
//   鎮魂の鐘（RequiemBell）：周りの相手の魂・分身・呼び出された物を消し、少し傷つける
//   英霊の加護（BlessingOfHeroicSpirits・自動、戦いで1回）：倒れた後に霊になり、10秒戦い続ける。その10秒で敵を5体倒せばHP30%で起き上がる。倒せなければ負け
//   死者の行軍（MarchOfTheDead）：この戦いで倒れた敵の数だけ骸骨を起こす（最大10体）
public class SoldiersOfTheDeadSkill : SkillBase
{
    protected override SkillCastFx.Motif CastMotif => SkillCastFx.Motif.Summon;
    public override bool PlayerUsesDuration => true;
    protected override EnemyPartsVisual.SkillPose EnemyPose => EnemyPartsVisual.SkillPose.Raise;
    protected override MagicCircleTextures.Style? CastCircle => MagicCircleTextures.Style.Rune;
    protected override Color SkillColor => new Color(0.6f, 0.4f, 0.9f, 0.9f);
    public GameObject skeletonPrefab;
    public float seconds = 10f, life = 5f;
    public int maxAlive = 6;
    float until; bool hooked; readonly List<GameObject> raised = new List<GameObject>();

    protected override void Start() { base.Start(); if (!hooked) { Chapter6Field.EnemyDied += OnDied; hooked = true; } }
    protected override void OnDestroy() { base.OnDestroy(); if (hooked) Chapter6Field.EnemyDied -= OnDied; }

    protected override void OnActivate()
    {
        until = Time.time + seconds * Dur(LevelData);
        SkillFx.Burst(CasterPosition, 0.4f, 3f, SkillColor, 0.5f, SkillFx.Glow);
    }

    void OnDied(EnemyController e)
    {
        if (e == null || Time.time >= until || skeletonPrefab == null || !CasterAlive) return;
        raised.RemoveAll(g => g == null);
        if (raised.Count >= maxAlive) return;
        Vector3 at = e.transform.position;
        float dur = life * (currentLevel >= 5 ? 1.5f : 1f);
        if (!IsEnemyCast) { AllyBeast b = AllyBeast.Spawn(caster, skeletonPrefab, at, CalculateDamage(LevelData), dur, SkillColor); if (b != null) raised.Add(b.gameObject); }
        else
        {
            GameObject g = Instantiate(skeletonPrefab, at, Quaternion.identity);
            EnemyController ec = g.GetComponent<EnemyController>();
            if (ec != null) ec.isSummoned = true;
            raised.Add(g);
            Destroy(g, dur * 2f);
        }
        SkillParticles.Burst(at, SkillColor, 10, 2f, 0.4f, 0.1f);
    }

    public override void Describe(List<(string label, string value)> o, SkillLevelData lv, int level) { o.Add(("倒した敵が", $"骸骨として{Sec(life * (level >= 5 ? 1.5f : 1f))}戦う")); o.Add(("使える間", Sec(seconds * Dur(lv)))); }
}

public class CurseSkill : DragSkillBase
{
    public override void CollectHighlights(List<Component> into) { Transform t = Target(); if (t != null) into.Add(t); }
    protected override SkillCastFx.Motif CastMotif => SkillCastFx.Motif.Arcane;
    public override bool PlayerUsesDuration => true;
    protected override EnemyPartsVisual.SkillPose EnemyPose => EnemyPartsVisual.SkillPose.Point;
    protected override MagicCircleTextures.Style? CastCircle => MagicCircleTextures.Style.Rune;
    protected override Color SkillColor => new Color(0.5f, 0.2f, 0.6f, 0.95f);
    public float seconds = 20f, taken = 1.3f, range = 7f;
    bool hooked; readonly HashSet<EnemyController> cursed = new HashSet<EnemyController>(); float cursedUntil;

    Transform Target()
    {
        Vector2 d = fireDirection.sqrMagnitude > 0.0001f ? fireDirection.normalized : Vector2.up;
        Transform best = null; float bs = float.MaxValue;
        foreach (Component c in SkillEffects.OpponentsIn(caster, CasterPosition, range))
        {
            Vector2 rel = c.transform.position - CasterPosition;
            float score = Vector2.Angle(d, rel) + rel.magnitude * 5f;
            if (score < bs) { bs = score; best = c.transform; }
        }
        return best;
    }
    public override void ShowAimPreview(bool on)
    {
        if (!on || !CasterAlive) { base.ShowAimPreview(false); return; }
        Transform t = NearestOpponent();
        Vector2 d = t != null ? (Vector2)(t.position - CasterPosition) : Vector2.up;
        AimPreview.ShowLane(CasterTransform, d, range, 0.3f, endCircle: true, endRadius: 0.6f);
    }
    public override void UpdateAimPreview(Vector2 screenDirection) { if (screenDirection.sqrMagnitude > 4f) AimPreview.SetDirection(screenDirection); }
    protected override bool AIWantsToCast() => NearestOpponent(range) != null;
    protected override void Start() { base.Start(); if (!hooked) { Chapter6Field.EnemyDied += OnDied; hooked = true; } }
    protected override void OnDestroy() { base.OnDestroy(); if (hooked) Chapter6Field.EnemyDied -= OnDied; }

    protected override void OnActivate()
    {
        Transform t = Target();
        if (t == null) return;
        float dur = seconds * Dur(LevelData);
        cursedUntil = Time.time + dur;
        Apply(t, dur);
    }

    void Apply(Transform t, float dur)
    {
        Component c = (Component)t.GetComponent<EnemyController>() ?? t.GetComponent<PlayerController>();
        if (c == null) return;
        SkillStatus.Of(c).Add(dur, damageTaken: taken * (currentLevel >= 5 ? 1.15f : 1f));
        if (c is EnemyController e) cursed.Add(e);
        SkillFx.Burst(t.position, 0.3f, 1.4f, SkillColor, 0.5f, SkillFx.Glow);
        SkillParticles.Burst(t.position + Vector3.up * 0.5f, SkillColor, 8, 1.5f, 0.5f, 0.09f);
    }

    // 呪われた敵が倒れると近くの敵へ移る
    void OnDied(EnemyController e)
    {
        if (e == null || !cursed.Remove(e) || Time.time >= cursedUntil || IsEnemyCast) return;
        EnemyController next = null; float bd = 4f;
        foreach (EnemyController o in EnemyController.Active)
        {
            if (o == null || o == e || o.IsDeadNow || cursed.Contains(o)) continue;
            float d = Vector2.Distance(e.transform.position, o.transform.position);
            if (d < bd) { bd = d; next = o; }
        }
        if (next != null) { Chapter4Runner.Line(e.transform.position, next.transform.position, SkillColor, 0.05f, 0.3f); Apply(next.transform, cursedUntil - Time.time); }
    }

    public override void Describe(List<(string label, string value)> o, SkillLevelData lv, int level) { o.Add(("受けるダメージ", Mul(taken * (level >= 5 ? 1.15f : 1f)))); o.Add(("続く", Sec(seconds * Dur(lv)))); }
}

public class WeaknessSkill : DragSkillBase
{
    public override void CollectHighlights(List<Component> into) { foreach (Component c in SkillEffects.OpponentsIn(caster, AimPoint(), LeveledRadius(radius))) into.Add(c); }
    protected override SkillCastFx.Motif CastMotif => SkillCastFx.Motif.Arcane;
    public override bool PlayerUsesRange => true;
    public override bool PlayerUsesDuration => true;
    protected override EnemyPartsVisual.SkillPose EnemyPose => EnemyPartsVisual.SkillPose.Raise;
    protected override MagicCircleTextures.Style? CastCircle => MagicCircleTextures.Style.Rune;
    protected override Color SkillColor => new Color(0.4f, 0.45f, 0.55f, 0.95f);
    public float radius = 2.4f, distance = 4f, seconds = 8f, power = 0.7f;
    Vector3 aimWorld;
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
        AimPreview.ShowLane(CasterTransform, d, distance, 0.3f, endCircle: true, endRadius: LeveledRadius(radius));
    }
    public override void UpdateAimPreview(Vector2 screenDirection) { if (screenDirection.sqrMagnitude > 4f) AimPreview.SetDirection(screenDirection); }
    protected override void AimAtWorld(Vector3 worldPos, Vector2 direction) { aimWorld = worldPos; }
    protected override bool AIWantsToCast() => NearestOpponent(distance + radius) != null;

    protected override void OnActivate()
    {
        float dur = seconds * Dur(LevelData);
        Vector3 at = IsEnemyCast && aimWorld != Vector3.zero ? aimWorld : AimPoint();
        MagicCircleFx.Spawn(at, LeveledRadius(radius) * 2f, SkillFx.A(SkillColor, 0.7f), CastCircle.Value, 0.8f, unfold: 0.2f);
        foreach (Component c in SkillEffects.OpponentsIn(caster, at, LeveledRadius(radius))) { SkillStatus.Of(c).Add(dur, power: power); SkillParticles.Burst(c.transform.position + Vector3.up * 0.4f, SkillColor, 6, 1.2f, 0.5f, 0.08f, 1f); }
    }

    public override void Describe(List<(string label, string value)> o, SkillLevelData lv, int level) { o.Add(("攻撃", Mul(power))); o.Add(("続く", Sec(seconds * Dur(lv)))); }
}

public class RequiemBellSkill : SkillBase
{
    public override void CollectHighlights(List<Component> into) { foreach (Component c in SkillEffects.OpponentsIn(caster, CasterPosition, LeveledRadius(radius))) into.Add(c); }
    protected override SkillCastFx.Motif CastMotif => SkillCastFx.Motif.Holy;
    public override bool PlayerUsesRange => true;
    protected override EnemyPartsVisual.SkillPose EnemyPose => EnemyPartsVisual.SkillPose.Raise;
    protected override MagicCircleTextures.Style? CastCircle => MagicCircleTextures.Style.Holy;
    protected override Color SkillColor => new Color(0.85f, 0.9f, 1f, 0.95f);
    public float radius = 5f;
    public Sprite bellSprite;

    protected override void OnActivate()
    {
        float r = LeveledRadius(radius);
        Vector3 p = CasterPosition;
        float damage = CalculateDamage(LevelData);
        SkillFx.Burst(p, 0.5f, r * 2.2f, SkillColor, 0.6f, bellSprite != null ? bellSprite : SkillFx.Glow);
        Sound.PlayFirst("bell", Sound.SkillCast, 1f);
        if (!IsEnemyCast)
        {
            for (int i = Soul.all.Count - 1; i >= 0; i--) if (Soul.all[i] != null && Vector2.Distance(Soul.all[i].transform.position, p) <= r) Soul.all[i].Shatter(true);
            foreach (EnemyController e in new List<EnemyController>(EnemyController.Active))
            {
                if (e == null || e.IsDeadNow || Vector2.Distance(e.transform.position, p) > r) continue;
                if (e.isSummoned && !SkillEffects.IsBoss(e)) e.TakeDamage(e.maxHP * 2f, 1f, false, WeaponElement.Magic);   // 呼び出された物・骸骨は消える
                else e.TakeDamage(damage, 0f, false, WeaponElement.Magic);
            }
            foreach (GameObject d in GameObject.FindGameObjectsWithTag("Enemy"))
                if (d != null && d.GetComponent<SkillDecoy>() != null && Vector2.Distance(d.transform.position, p) <= r) d.GetComponent<SkillDecoy>().Absorb();
            return;
        }
        // 敵が使う：こちらの呼び出し・おとりが消え、少し傷つく
        foreach (GameObject a in GameObject.FindGameObjectsWithTag("AllyUnit")) if (a != null && Vector2.Distance(a.transform.position, p) <= r) Destroy(a);
        foreach (Component c in SkillEffects.OpponentsIn(caster, p, r)) SkillEffects.Damage(c, damage);
    }

    public override void Describe(List<(string label, string value)> o, SkillLevelData lv, int level) { o.Add(("範囲", $"{radius * Rng(lv):0.#}")); o.Add(("消す", "魂・分身・呼び出し")); }
}

public class BlessingOfHeroicSpiritsSkill : AutoSkillBase
{
    protected override Color SkillColor => new Color(0.6f, 0.95f, 1f, 0.95f);
    protected override MagicCircleTextures.Style? CastCircle => MagicCircleTextures.Style.Holy;
    protected override float PlayerChargeTime => 0f;
    protected override float DefaultEnemyWindup => 0f;
    public float ghostSeconds = 10f;
    public int killsToRevive = 5;
    public float reviveRatio = 0.3f;
    bool armed, inGhost, usedThisBattle; int kills; bool hooked;

    protected override void Start() { base.Start(); if (!hooked) { Chapter6Field.EnemyDied += OnDied; hooked = true; } }
    protected override void OnDestroy() { base.OnDestroy(); if (hooked) Chapter6Field.EnemyDied -= OnDied; }

    // 戦いの始めに1回だけ「構える」（倒れるダメージでHPが1残る）
    protected override bool CheckCondition() => !armed && !usedThisBattle && CasterAlive && !IsEnemyCast;
    protected override bool AIWantsToCast() => !armed && !usedThisBattle && CasterAlive;

    protected override void OnActivate()
    {
        if (armed || usedThisBattle) return;
        armed = true;
        SkillStatus st = SkillStatus.Of(caster.Transform);
        st.ArmLastStand(ghostSeconds * Dur(LevelData));
        st.OnLastStand += OnGhost;
        SkillFx.Burst(CasterPosition, 0.3f, 1.6f, SkillColor, 0.5f, SkillFx.Glow);
    }

    void OnGhost()
    {
        if (inGhost) return;
        inGhost = true; usedThisBattle = true; kills = 0;
        float dur = ghostSeconds * Dur(LevelData);
        SkillFx.Burst(CasterPosition, 0.5f, 3f, SkillColor, 0.8f, SkillFx.Glow);
        StartCoroutine(Ghost(dur));
    }

    IEnumerator Ghost(float dur)
    {
        float t = 0f;
        SpriteRenderer[] rs = CasterTransform != null ? CasterTransform.GetComponentsInChildren<SpriteRenderer>() : null;
        if (rs != null) foreach (SpriteRenderer r in rs) if (r != null) r.color = new Color(0.6f, 0.95f, 1f, 0.6f);
        int need = killsToRevive - (currentLevel >= 5 ? 2 : 0);
        while (t < dur && CasterAlive)
        {
            t += Time.deltaTime;
            if (Random.value < 0.4f) SkillParticles.Burst(CasterPosition + (Vector3)(Random.insideUnitCircle * 0.5f), SkillColor, 1, 1f, 0.5f, 0.07f, -0.5f);
            if (kills >= need)
            {
                if (rs != null) foreach (SpriteRenderer r in rs) if (r != null) r.color = Color.white;
                caster.Heal(caster.MaxHP * reviveRatio);
                SkillFx.Burst(CasterPosition, 0.4f, 2.6f, SkillColor, 0.6f, SkillFx.Glow);
                inGhost = false;
                yield break;
            }
            yield return null;
        }
        if (rs != null) foreach (SpriteRenderer r in rs) if (r != null) r.color = Color.white;
        inGhost = false;
        if (!CasterAlive) yield break;
        if (IsEnemyCast) { if (caster is EnemySkillCaster ec && ec.Enemy != null) ec.Enemy.TakeDamage(ec.Enemy.maxHP * 3f, 1f, false, WeaponElement.Magic); }
        else if (player != null) player.ForceDown();
    }

    void OnDied(EnemyController e) { if (inGhost) kills++; }

    public override void Describe(List<(string label, string value)> o, SkillLevelData lv, int level)
    {
        o.Add(("倒れた後", $"霊として{Sec(ghostSeconds * Dur(lv))}")); o.Add(("起き上がる", $"敵を{killsToRevive - (level >= 5 ? 2 : 0)}体倒すとHP{Pct(reviveRatio)}"));
    }
}

public class MarchOfTheDeadSkill : SkillBase
{
    protected override SkillCastFx.Motif CastMotif => SkillCastFx.Motif.Summon;
    public override bool PlayerUsesDuration => true;
    protected override EnemyPartsVisual.SkillPose EnemyPose => EnemyPartsVisual.SkillPose.Raise;
    protected override float DefaultEnemyWindup => 1.5f;
    protected override MagicCircleTextures.Style? CastCircle => MagicCircleTextures.Style.Rune;
    protected override Color SkillColor => new Color(0.55f, 0.3f, 0.8f, 0.95f);
    public GameObject skeletonPrefab;
    public float life = 12f;
    public int max = 10;
    readonly List<GameObject> raised = new List<GameObject>();

    protected override bool AIWantsToCast() { raised.RemoveAll(g => g == null); return raised.Count == 0 && NearestOpponent(10f) != null; }

    protected override void OnActivate()
    {
        if (skeletonPrefab == null) return;
        int n = Mathf.Clamp(Chapter11Field.EnemiesDiedThisBattle, 2, max);
        float dur = life * Dur(LevelData);
        for (int i = 0; i < n; i++)
        {
            Vector3 at = CasterPosition + new Vector3((i - (n - 1) * 0.5f) * 0.7f, IsEnemyCast ? -0.5f - (i % 2) * 0.6f : 0.6f + (i % 2) * 0.6f, 0f);
            if (!IsEnemyCast) { AllyBeast b = AllyBeast.Spawn(caster, skeletonPrefab, at, CalculateDamage(LevelData), dur, SkillColor); if (b != null) raised.Add(b.gameObject); }
            else
            {
                GameObject g = Instantiate(skeletonPrefab, at, Quaternion.identity);
                EnemyController ec = g.GetComponent<EnemyController>();
                if (ec != null) ec.isSummoned = true;
                raised.Add(g);
            }
            SkillParticles.Burst(at, SkillColor, 8, 2f, 0.4f, 0.1f);
        }
        CameraShake.Shake(0.1f, 0.3f);
    }

    public override void Describe(List<(string label, string value)> o, SkillLevelData lv, int level) { o.Add(("骸骨", $"倒れた敵の数（最大{max}）")); o.Add(("続く", Sec(life * Dur(lv)))); }
}
