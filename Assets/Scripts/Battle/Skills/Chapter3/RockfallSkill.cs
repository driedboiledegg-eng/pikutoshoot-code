using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
// ★ 3章：落盤・大落盤（2026-10-30）
//   落盤（発破頭・土竜）：相手の足元に印 → 岩の影が濃く大きくなり → 岩が落ちる。当たった相手はダメージと気絶
//   大落盤（鉱山の親方）：3か所に印 → 順に大きな岩が落ちる。岩はしばらく残り、弾を防ぐ壁になる（どちらの弾も止める）
//   プレイヤーが使う時：近い敵から順に印を付ける（足りない分は、いちばん近い敵の周り）
//   Lv3：岩の大きさ +25%　Lv5：落盤は岩が2つ（大落盤は壁が長く残る）
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
public class RockfallSkill : SkillBase
{
    // ★ 2026-10-31 選んでいる間に白く点滅させる相手（SkillTargetHighlight）
    public override void CollectHighlights(System.Collections.Generic.List<Component> into)
    {
        // 岩が落ちる所（近い敵から順に）と、その岩の範囲に入る敵
        float r = Radius(currentLevel);
        foreach (Component m in NearestOpponents(range, Count(currentLevel)))
            foreach (Component c in SkillEffects.OpponentsIn(caster, m.transform.position, r))
                if (!into.Contains(c)) into.Add(c);
    }

    protected override SkillCastFx.Motif CastMotif => SkillCastFx.Motif.Rage;
    protected override EnemyPartsVisual.SkillPose EnemyPose => EnemyPartsVisual.SkillPose.Raise;
    protected override float DefaultEnemyWindup => 0.6f;
    protected override Color SkillColor => color;

    [Header("=== 落盤 ===")]
    public int count = 1;
    public float range = 6f;
    public float radius = 1.0f;
    public float warn = 0.9f;
    public float interval = 0.35f;
    public float stun = 1.2f;
    [Tooltip("岩の印を置く間隔（何か所も落とす時、狙いの周りにずらす距離）")]
    public float spread = 1.6f;
    public Sprite rockSprite;

    [Header("=== 壁（大落盤）===")]
    [Tooltip("0より大きいと、落ちた岩がこの秒数残って、弾を防ぐ壁になる")]
    public float wallSeconds;
    public Sprite wallSprite;

    public Color color = new Color(0.85f, 0.6f, 0.4f, 0.85f);

    int Count(int level) => wallSeconds <= 0f && level >= 5 ? count + 1 : count;
    float Radius(int level) => LeveledRadius(radius) * (level >= 3 ? 1.25f : 1f);
    float Wall(int level) => wallSeconds * (level >= 5 ? 1.5f : 1f);

    protected override bool AIWantsToCast() => NearestOpponent(range * 1.3f) != null;
    public override float PreviewRadius => Radius(currentLevel);

    protected override void OnActivate()
    {
        SkillLevelData lv = LevelData;
        float damage = lv != null ? CalculateDamage(lv) : 20f;
        List<Vector3> marks = Marks(Count(currentLevel));
        if (marks.Count == 0) return;
        StartCoroutine(Fall(marks, damage));
    }

    // 印を置く所
    List<Vector3> Marks(int n)
    {
        List<Vector3> list = new List<Vector3>();
        Transform first = NearestOpponent(IsEnemyCast ? float.MaxValue : range);
        if (first == null) return list;
        if (!IsEnemyCast)
        {
            // 近い敵から順に
            List<Component> near = SkillEffects.OpponentsIn(caster, CasterPosition, range);
            near.Sort((a, b) => Vector2.Distance(CasterPosition, a.transform.position).CompareTo(Vector2.Distance(CasterPosition, b.transform.position)));
            foreach (Component c in near) { if (list.Count >= n) break; list.Add(c.transform.position); }
        }
        // 足りない分は、狙いの周りに三角に並べる（敵が使う時はプレイヤーの足元と周り）
        Vector3 center = first.position;
        if (list.Count == 0) list.Add(center);
        for (int i = list.Count; i < n; i++)
        {
            float a = (i * 120f + 90f) * Mathf.Deg2Rad;
            list.Add(center + new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f) * spread);
        }
        return list;
    }

    IEnumerator Fall(List<Vector3> marks, float damage)
    {
        float r = Radius(currentLevel);
        foreach (Vector3 m in marks)
        {
            StartCoroutine(OneRock(m, r, damage));
            yield return new WaitForSeconds(interval);
        }
    }

    IEnumerator OneRock(Vector3 at, float r, float damage)
    {
        at.z = 0f;
        // 印：赤い輪と、だんだん濃く大きくなる岩の影
        SkillFx.Burst(at, r * 2f, r * 2f, SkillFx.A(color, 0.45f), warn);
        MagicCircleFx.Spawn(at, r * 2.1f, SkillFx.A(new Color(1f, 0.35f, 0.2f), 0.55f), MagicCircleTextures.Style.Hex, warn, unfold: 0.15f);
        SpriteRenderer shadow = Make("RockShadow", at, "Shadow", 4);
        SpriteRenderer rock = Make("Rock", at + Vector3.up * 6f, "Effect", 50);
        float size = r * 2f * (wallSeconds > 0f ? 1.15f : 1f);
        Fit(rock, size);
        Fit(shadow, size);
        rock.enabled = false;
        float t = 0f;
        while (t < warn)
        {
            t += Time.deltaTime;
            float k = t / warn;
            if (shadow != null)
            {
                shadow.color = new Color(0f, 0f, 0f, 0.15f + 0.35f * k);
                shadow.transform.localScale = BaseScale(shadow, size) * (0.4f + 0.6f * k);
                shadow.transform.localScale = new Vector3(shadow.transform.localScale.x, shadow.transform.localScale.y * 0.5f, 1f);
            }
            yield return null;
        }
        // 落ちる
        if (rock != null) rock.enabled = true;
        t = 0f;
        const float drop = 0.18f;
        Vector3 top = at + Vector3.up * 6f;
        while (t < drop && rock != null)
        {
            t += Time.deltaTime;
            float k = Mathf.Clamp01(t / drop);
            rock.transform.position = Vector3.Lerp(top, at, k * k);
            yield return null;
        }
        if (shadow != null) Destroy(shadow.gameObject);

        // 当たる
        CameraShake.Shake(wallSeconds > 0f ? 0.2f : 0.12f, 0.2f);
        Sound.PlayFirst("rockfall", Sound.EnemyHit, 0.9f);
        SkillParticles.Burst(at, new Color(0.7f, 0.58f, 0.45f, 0.9f), 22, 3.5f, 0.6f, 0.14f, 5f);
        SkillFx.Burst(at, r * 0.6f, r * 2.6f, SkillFx.A(color, 0.6f), 0.35f);
        foreach (Component c in SkillEffects.OpponentsIn(caster, at, r))
        {
            SkillEffects.Damage(c, damage);
            SkillEffects.Stun(c, stun);
        }

        if (wallSeconds > 0f && rock != null)
        {
            if (wallSprite != null) { rock.sprite = wallSprite; Fit(rock, size); }
            RenderLayers.Set(rock, "Enemy");
            rock.sortingOrder = 0;
            RockWall w = rock.gameObject.AddComponent<RockWall>();
            w.Init(r * 0.95f, Wall(currentLevel));
        }
        else if (rock != null)
        {
            // 砕けて消える
            t = 0f;
            while (t < 0.3f && rock != null)
            {
                t += Time.deltaTime;
                rock.color = new Color(1f, 1f, 1f, 1f - t / 0.3f);
                yield return null;
            }
            if (rock != null) Destroy(rock.gameObject);
        }
    }

    SpriteRenderer Make(string name, Vector3 pos, string layer, int order)
    {
        SpriteRenderer sr = new GameObject(name).AddComponent<SpriteRenderer>();
        sr.sprite = rockSprite != null ? rockSprite : SkillFx.Glow;
        RenderLayers.Set(sr, layer);
        sr.sortingOrder = order;
        sr.transform.position = pos;
        if (name == "RockShadow") sr.color = new Color(0f, 0f, 0f, 0f);
        return sr;
    }

    static Vector3 BaseScale(SpriteRenderer sr, float size)
    {
        float native = sr.sprite != null ? Mathf.Max(sr.sprite.bounds.size.x, sr.sprite.bounds.size.y) : 1f;
        return Vector3.one * (size / Mathf.Max(0.01f, native));
    }

    static void Fit(SpriteRenderer sr, float size)
    {
        if (sr != null) sr.transform.localScale = BaseScale(sr, size);
    }

    public override void Describe(List<(string label, string value)> o, SkillLevelData lv, int level)
    {
        int n = Count(level);
        o.Add(("岩", n > 1 ? $"{n}か所に、順に落ちる" : "相手の足元に1つ落ちる"));
        o.Add(("範囲", $"半径{radius * Rng(lv) * (level >= 3 ? 1.25f : 1f):0.#}"));
        o.Add(("気絶", Sec(stun)));
        if (wallSeconds > 0f) o.Add(("壁", $"岩が{Sec(Wall(level))}残り、どちらの弾も止める"));
    }
}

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
