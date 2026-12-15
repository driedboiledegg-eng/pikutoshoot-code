using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// ★ 2026-12-15 払いの護衛（守り人。2 章 8 面。開発者「攻撃もするけど守り特化」「射程内に入った武器・弾を払う」）常時
//   敵（守り人）：大剣の届く所（1.7）に入った自機の弾を払って消し、回る武器ははじいて 0.8 秒遅くする。払った後 4 秒は払わない（大剣の光が消える）。
//     踏み込み・ふらつきの最中とすくんでいる間は払わない。攻撃は今の薙ぎ払いのまま（強くしない）
//   自分：敵が結晶のすぐ近く（武器の輪の内側・1.25）まで来ると、霊の大剣が結晶の周りを一薙ぎして押し返し、少しダメージ。8→6 秒に 1 回
public class GuardParrySkill : SkillBase
{
    public override SkillChannel Channels => SkillChannel.Damage | SkillChannel.Status;
    public override bool IsPassive => true;
    protected override MagicCircleTextures.Style? CastCircle => null;
    protected override Color SkillColor => color;

    [Header("=== 払いの護衛 ===")]
    [Tooltip("敵（守り人）：払いが届く距離・払った後に休む秒・はじいた武器が遅くなる秒")]
    public float enemyReach = 1.7f;
    public float enemyRest = 4f;
    public float hinderSec = 0.8f;
    [Tooltip("自分：敵がこの距離まで来ると薙ぐ")]
    public float innerRadius = 1.25f;
    public Color color = new Color(1f, 0.9f, 0.55f, 0.95f);

    static readonly float[] Rest = { 8f, 8f, 7f, 7f, 6f };
    static readonly float[] PushScale = { 8f, 8f, 9f, 9f, 10f };   // 1 回で約 1.1〜1.4 押す（0.14×倍率）
    static int I(int level) => Mathf.Clamp(level, 1, 5) - 1;

    float readyAt;
    bool sweeping;
    float glint;
    public override void CollectHighlights(List<Component> into) { }

    protected override void Update()
    {
        base.Update();
        if (!CasterAlive || sweeping) return;
        if (IsEnemyCast) EnemyTick(); else PlayerTick();
    }

    // ━━━ 敵（守り人）━━━
    EnemyController Self => caster is EnemySkillCaster ec ? ec.Enemy : null;
    readonly List<WeaponProjectile> projs = new List<WeaponProjectile>();
    readonly List<WeaponBase> weps = new List<WeaponBase>();

    void EnemyTick()
    {
        EnemyController self = Self;
        if (self == null || self.IsDeadNow) return;
        bool ready = Time.time >= readyAt;
        if (ready) ReadyGlint(self);
        if (!ready) return;
        if (self.Status != null && self.Status.Stunned) return;
        BossMovement bm = self.GetComponent<BossMovement>();
        if (bm != null && bm.Busy) return;
        Vector3 c = self.transform.position + Vector3.up * 0.3f;
        Gather(c, enemyReach);
        if (projs.Count == 0 && weps.Count == 0) return;
        readyAt = Time.time + enemyRest;
        Vector3 target = projs.Count > 0 ? projs[0].transform.position : weps[0].transform.position;
        StartCoroutine(EnemyParry(self, target));
    }

    void Gather(Vector3 c, float reach)
    {
        projs.Clear(); weps.Clear();
        foreach (WeaponProjectile p in WeaponProjectile.Active)
            if (p != null && !p.isEnemyProjectile && Vector2.Distance(c, p.transform.position) <= reach && DamageDistributionHelper.IsApproaching(c, p, 80f)) projs.Add(p);
        if (WeaponSlotManager.Instance != null)
            foreach (WeaponBase w in WeaponSlotManager.Instance.ActiveWeapons)
                if (w != null && w.gameObject.activeInHierarchy && Vector2.Distance(c, w.transform.position) <= reach) weps.Add(w);
    }

    // 払える時：大剣のあたりに金色のきらめき（払えない間は出ない）
    void ReadyGlint(EnemyController self)
    {
        glint -= Time.deltaTime;
        if (glint > 0f) return;
        glint = 0.35f;
        Vector3 p = self.transform.position + new Vector3(Random.Range(-0.35f, 0.35f), Random.Range(0.2f, 0.8f), 0f);
        SpriteRenderer s = SkillFx.Make("GuardGlint", PixelSpark.Star(3), p, 0.14f, SkillFx.A(color, 0.9f), "Effect", 15);
        Destroy(s.gameObject, 0.25f);
    }

    IEnumerator EnemyParry(EnemyController self, Vector3 target)
    {
        sweeping = true;
        bool done = false;
        EnemyMeleeWeapon melee = self.GetComponentInChildren<EnemyMeleeWeapon>();
        EnemyVisualController v = self.GetComponent<EnemyVisualController>();
        bool moved = melee != null && v != null && melee.weaponData != null &&
                     v.PlayHeldWeaponMotion(melee.weaponData, () => target, () => { if (!done) { done = true; DoParry(self, target); } return true; }, true);
        if (moved) { for (float t = 0f; t < 0.5f && !done; t += Time.deltaTime) yield return null; }
        if (!done) { done = true; DoParry(self, target); }
        sweeping = false;
    }

    void DoParry(EnemyController self, Vector3 target)
    {
        if (self == null) return;
        Vector3 c = self.transform.position + Vector3.up * 0.3f;
        Gather(c, enemyReach + 0.2f);
        Vector3 dir = target - c; dir.z = 0f;
        StartCoroutine(Arc(c, dir.sqrMagnitude > 0.001f ? dir.normalized : Vector3.down, enemyReach * 0.8f, 150f, 0.16f));
        Sound.Play(Sound.SkillAuto, 0.8f);
        foreach (WeaponProjectile p in projs)
        {
            if (p == null) continue;
            Spark(p.transform.position);
            Destroy(p.gameObject);
        }
        foreach (WeaponBase w in weps)
        {
            if (w == null) continue;
            w.Hinder(0.15f, hinderSec);
            Spark(w.transform.position);
        }
        CameraShake.Shake(0.03f, 0.07f);
    }

    void Spark(Vector3 p)
    {
        SkillFx.Burst(p, 0.15f, 0.6f, SkillFx.A(Color.white, 0.95f), 0.14f, null, "Effect", 16);
        SkillParticles.Burst(p, color, 5, 2.2f, 0.25f, 0.05f, 0f);
        SkillParticles.Burst(p, new Color(0.55f, 0.85f, 0.4f, 0.9f), 2, 1.2f, 0.45f, 0.06f, -0.6f);   // 葉
    }

    // 大剣の軌跡：葉の形の光が弧に沿って順に灯り、薄れる
    IEnumerator Arc(Vector3 c, Vector3 dir, float r, float spanDeg, float time)
    {
        const int N = 11;
        float baseDeg = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;
        SpriteRenderer[] seg = new SpriteRenderer[N];
        float[] born = new float[N];
        for (int i = 0; i < N; i++) born[i] = -1f;
        float t = 0f;
        while (true)
        {
            t += Time.deltaTime;
            int lit = Mathf.Min(N, Mathf.FloorToInt(t / time * N) + 1);
            bool alive = false;
            for (int i = 0; i < N; i++)
            {
                if (i < lit && born[i] < 0f)
                {
                    born[i] = t;
                    float a = (baseDeg - spanDeg * 0.5f + spanDeg * i / (N - 1)) * Mathf.Deg2Rad;
                    Vector3 p = c + new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f) * r;
                    seg[i] = SkillFx.Make("GuardArc", SkillFx.Square, p, 1f, Color.white, "Effect", 15);
                    seg[i].transform.rotation = Quaternion.Euler(0f, 0f, a * Mathf.Rad2Deg + 90f);
                    Vector2 n = seg[i].sprite.bounds.size;
                    float mid = 1f - Mathf.Abs(i - (N - 1) * 0.5f) / ((N - 1) * 0.5f);
                    seg[i].transform.localScale = new Vector3((r * spanDeg * Mathf.Deg2Rad / (N - 1) * 1.3f) / n.x, (0.05f + 0.1f * mid) / n.y, 1f);
                }
                if (seg[i] == null) continue;
                float k = (t - born[i]) / 0.25f;
                if (k >= 1f) { Destroy(seg[i].gameObject); seg[i] = null; continue; }
                alive = true;
                seg[i].color = SkillFx.A(Color.Lerp(Color.white, color, k), 0.95f * (1f - k));
            }
            if (!alive && lit >= N) break;
            yield return null;
        }
    }

    // ━━━ 自分：霊の大剣が結晶の周りを一薙ぎ ━━━
    void PlayerTick()
    {
        if (Time.time < readyAt) return;
        PlayerController p = caster is PlayerSkillCaster pc ? pc.Player : null;
        if (p == null) return;
        float r = innerRadius * Engrave.RangeMul;
        bool any = false;
        foreach (EnemyController e in EnemyController.Active)
            if (e != null && !e.IsDeadNow && !e.isObjective && !e.IsCharmed && Vector2.Distance(e.transform.position, p.transform.position) <= r) { any = true; break; }
        if (!any) return;
        readyAt = Time.time + Rest[I(currentLevel)];
        StartCoroutine(SpiritSweep(p, r));
    }

    static Sprite swordSprite;
    static Sprite SwordSprite
    {
        get
        {
            if (swordSprite != null) return swordSprite;
            List<string> rows = new List<string> { "..w..", ".wBw." };
            for (int i = 0; i < 13; i++) rows.Add(i % 4 == 2 ? ".wRw." : ".wBw.");
            rows.AddRange(new[] { "ggggg", ".ghg.", "..h..", "..h..", "..p.." });
            int H = rows.Count, W = 5;
            Color32 w = new Color32(255, 250, 220, 255), B = new Color32(190, 235, 220, 255), R = new Color32(140, 230, 160, 255),
                    g = new Color32(230, 190, 90, 255), h = new Color32(120, 85, 50, 255), pm = new Color32(250, 215, 110, 255);
            Color32[] px = new Color32[W * H];
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    char ch = rows[H - 1 - y][x];
                    px[y * W + x] = ch == 'w' ? w : ch == 'B' ? B : ch == 'R' ? R : ch == 'g' ? g : ch == 'h' ? h : ch == 'p' ? pm : new Color32(0, 0, 0, 0);
                }
            Texture2D tex = new Texture2D(W, H, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            tex.SetPixels32(px); tex.Apply();
            return swordSprite = Sprite.Create(tex, new Rect(0, 0, W, H), new Vector2(0.5f, 0f), 32f);   // 柄の端が支点
        }
    }

    IEnumerator SpiritSweep(PlayerController p, float r)
    {
        sweeping = true;
        Vector3 c = p.transform.position;
        // 大剣が結晶の前に現れる（光が集まる）
        SpriteRenderer sword = SkillFx.Make("SpiritSword", SwordSprite, c, 1f, SkillFx.A(Color.white, 0f), "Effect", 14);
        SkillFx.SetLongestSide(sword, 1.15f);
        float startDeg = 90f;
        for (float t = 0f; t < 1f; t += Time.deltaTime / 0.12f)
        {
            sword.transform.position = p != null ? p.transform.position : c;
            sword.transform.rotation = Quaternion.Euler(0f, 0f, startDeg - 90f);
            sword.color = SkillFx.A(Color.white, 0.85f * t);
            yield return null;
        }
        Sound.Play(Sound.SkillAuto, 0.9f);
        // 一周薙ぐ（残像）
        float ghost = 0f;
        for (float t = 0f; t < 1f; t += Time.deltaTime / 0.26f)
        {
            if (p != null) c = p.transform.position;
            float deg = startDeg - 360f * UiFx.OutCubic(t);
            sword.transform.position = c;
            sword.transform.rotation = Quaternion.Euler(0f, 0f, deg - 90f);
            ghost -= Time.deltaTime;
            if (ghost <= 0f) { ghost = 0.02f; SkillFx.Afterimage(sword, 0.5f, 0.18f, color); }
            yield return null;
        }
        // 押し返す
        SkillLevelData lv = LevelData;
        float dmg = lv != null ? CalculateDamage(lv) : 8f;
        SkillFx.Burst(c, r * 1.2f, r * 2.6f, SkillFx.A(color, 0.85f), 0.25f, null, "Effect", 6);
        SkillParticles.Burst(c, new Color(0.55f, 0.85f, 0.4f, 0.9f), 10, 3f, 0.5f, 0.07f, -0.5f);
        CameraShake.Shake(0.05f, 0.1f);
        List<EnemyController> hit = new List<EnemyController>();
        foreach (EnemyController e in EnemyController.Active)
            if (e != null && !e.IsDeadNow && !e.isObjective && !e.IsCharmed && Vector2.Distance(e.transform.position, c) <= r + 0.45f) hit.Add(e);
        foreach (EnemyController e in hit)
        {
            Vector2 d = e.transform.position - c;
            SkillEffects.Damage(caster, e, dmg);
            SkillEffects.Push(e, d.sqrMagnitude > 0.001f ? d.normalized : Vector2.up, PushScale[I(currentLevel)]);
            Spark(e.transform.position + Vector3.up * 0.3f);
        }
        for (float t = 0f; t < 1f && sword != null; t += Time.deltaTime / 0.2f)
        {
            sword.color = SkillFx.A(Color.white, 0.85f * (1f - t));
            yield return null;
        }
        if (sword != null) Destroy(sword.gameObject);
        sweeping = false;
    }

    protected override void OnActivate() { }

    public override void Describe(List<(string label, string value)> o, SkillLevelData lv, int level)
    {
        int i = I(level);
        o.Add(("出る時", "敵が結晶のすぐ近く"));
        o.Add(("押し返す", "周りの敵"));
        o.Add(("間隔", Sec(Rest[i])));
    }
}
