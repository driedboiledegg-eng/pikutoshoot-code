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
    [Tooltip("霊の大剣の絵（守り人の大樹薙ぎの大剣。メニューが入れる）。水色の半透明（魂と同じ色）にして大きく出す")]
    public Sprite swordSprite;
    protected override EnemyPartsVisual.SkillPose EnemyPose => EnemyPartsVisual.SkillPose.Rally;   // 頭上の魂：剣を掲げて振り下ろす

    static readonly float[] Rest = { 8f, 8f, 7f, 7f, 6f };
    static readonly float[] PushScale = { 13f, 13f, 14.5f, 14.5f, 16f };   // 1 回で約 1.8〜2.2 押す（0.14×倍率。2026-12-15 開発者「吹き飛ばしをもう少し強く」で 8〜10 → 13〜16）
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
        Vector3 nd = dir.sqrMagnitude > 0.001f ? dir.normalized : Vector3.down;
        self.PauseMovement(0.6f);
        StartCoroutine(Arc(c, nd, enemyReach * 0.8f, 150f, 0.4f));
        StartCoroutine(GhostSwing(c, nd, enemyReach * 0.55f, 150f, 0.4f, SwordFor(self)));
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
    IEnumerator Arc(Vector3 c, Vector3 dir, float r, float spanDeg, float time, Color? tint = null, bool clockwise = false)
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
                    float a = (baseDeg + (clockwise ? 1f : -1f) * (spanDeg * 0.5f - spanDeg * i / (N - 1))) * Mathf.Deg2Rad;   // 剣の振る向きに合わせて灯る
                    Vector3 p = c + new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f) * r;
                    seg[i] = SkillFx.Make("GuardArc", SkillFx.Square, p, 1f, Color.white, "Effect", 15);
                    seg[i].transform.rotation = Quaternion.Euler(0f, 0f, a * Mathf.Rad2Deg + 90f);
                    Vector2 n = seg[i].sprite.bounds.size;
                    float mid = 1f - Mathf.Abs(i - (N - 1) * 0.5f) / ((N - 1) * 0.5f);
                    seg[i].transform.localScale = new Vector3((r * spanDeg * Mathf.Deg2Rad / (N - 1) * 1.3f) / n.x, (0.05f + 0.1f * mid) / n.y, 1f);
                }
                if (seg[i] == null) continue;
                float k = (t - born[i]) / 0.5f;
                if (k >= 1f) { Destroy(seg[i].gameObject); seg[i] = null; continue; }
                alive = true;
                seg[i].color = SkillFx.A(Color.Lerp(Color.white, tint ?? color, k), 0.95f * (1f - k));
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
        // いちばん近い敵に狙いを定める
        EnemyController target = null; float best = r;
        foreach (EnemyController e in EnemyController.Active)
        {
            if (e == null || e.IsDeadNow || e.isObjective || e.IsCharmed) continue;
            float d = Vector2.Distance(e.transform.position, p.transform.position);
            if (d <= best) { best = d; target = e; }
        }
        if (target == null) return;
        readyAt = Time.time + Rest[I(currentLevel)];
        NotifyPlayerUse();   // 頭の上に守り人の魂（ほかのスキルと同じ）
        StartCoroutine(SpiritSweep(p, r, target));
    }

    static Sprite codeSword;
    static Sprite SwordSprite
    {
        get
        {
            if (codeSword != null) return codeSword;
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
            return codeSword = Sprite.Create(tex, new Rect(0, 0, W, H), new Vector2(0.5f, 0f), 32f);   // 柄の端が支点
        }
    }

    // ━━━ 霊の大剣：絵の形のまま水色に塗った影（GUI/Text Shader）に、元の絵をうっすら重ねる（魂と同じ色の半透明）━━━
    static Material solidMat;
    static Material SolidMat => solidMat != null ? solidMat : (solidMat = Shader.Find("GUI/Text Shader") != null ? new Material(Shader.Find("GUI/Text Shader")) : null);
    class GhostBlade
    {
        public SpriteRenderer fill, detail;
        public Transform T => fill.transform;
        public GhostBlade(Sprite sprite, Vector3 pos, float length, int order)
        {
            fill = SkillFx.Make("GhostSword", sprite, pos, 1f, Ghost(0f), "Effect", order);
            SkillFx.SetLongestSide(fill, length);
            if (SolidMat != null) fill.material = SolidMat;
            detail = SkillFx.Make("GhostSwordDetail", sprite, pos, 1f, Ghost(0f), "Effect", order + 1, fill.transform);
            detail.transform.localPosition = Vector3.zero; detail.transform.localScale = Vector3.one; detail.transform.localRotation = Quaternion.identity;
        }
        public void Alpha(float a)
        {
            if (fill == null) return;
            fill.color = Ghost(0.55f * a);
            detail.color = SkillFx.A(Color.Lerp(SkillMimicGhost.GhostColor, Color.white, 0.5f), 0.3f * a);
        }
        // 残像：水色の影だけ
        public void Trail(MonoBehaviour host, float alpha, float life)
        {
            if (fill == null) return;
            SpriteRenderer g = SkillFx.Make("GhostSwordTrail", fill.sprite, fill.transform.position, 1f, Ghost(alpha), "Effect", fill.sortingOrder - 1);
            g.transform.rotation = fill.transform.rotation; g.transform.localScale = fill.transform.lossyScale;
            if (SolidMat != null) g.material = SolidMat;
            host.StartCoroutine(Fade(g, alpha, life));
        }
        public void Destroy() { if (fill != null) Object.Destroy(fill.gameObject); }
        static IEnumerator Fade(SpriteRenderer g, float alpha, float life)
        {
            for (float t = 0f; t < 1f && g != null; t += Time.deltaTime / life) { g.color = Ghost(alpha * (1f - t)); yield return null; }
            if (g != null) Object.Destroy(g.gameObject);
        }
    }

    Sprite SwordFor(EnemyController self)
    {
        if (swordSprite != null) return swordSprite;
        EnemyMeleeWeapon m = self != null ? self.GetComponentInChildren<EnemyMeleeWeapon>() : null;
        if (m != null && m.weaponData != null && m.weaponData.weaponSprite != null) return m.weaponData.weaponSprite;
        return SwordSprite;
    }
    static Color Ghost(float a) => SkillFx.A(SkillMimicGhost.GhostColor, a);

    // 霊の大剣（水色の半透明）を、弧に沿って振る（敵の払い）。刃は外向き、残像を残す
    IEnumerator GhostSwing(Vector3 c, Vector3 dir, float r, float spanDeg, float time, Sprite sprite)
    {
        GhostBlade sw = new GhostBlade(sprite, c, 1.5f, 16);
        float baseDeg = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;
        float ghost = 0f;
        for (float t = 0f; t < 1f; t += Time.deltaTime / time)
        {
            float deg = baseDeg - spanDeg * 0.5f + spanDeg * UiFx.InOut(t);
            float a = deg * Mathf.Deg2Rad;
            sw.T.position = c + new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f) * r;
            sw.T.rotation = Quaternion.Euler(0f, 0f, deg - 90f);
            sw.Alpha(Mathf.Min(1f, t * 5f));
            ghost -= Time.deltaTime;
            if (ghost <= 0f) { ghost = 0.03f; sw.Trail(this, 0.3f, 0.3f); }
            yield return null;
        }
        for (float t = 0f; t < 1f; t += Time.deltaTime / 0.3f) { sw.Alpha(1f - t); yield return null; }
        sw.Destroy();
    }

    // ★ 2026-12-15 開発者「時計回り一周で等速だと時計みたい」「感知した物に狙いを定めて、振りかぶって、払う」
    //   狙った敵の向き θ に対して：剣が θ の片側（上になる側）に現れ → さらに引いて振りかぶる（ため・小さく震える）
    //   → 一気に θ を通って反対側まで払う（θ を過ぎた所で当たる）→ 振り抜いて少し流れ、消える。当たるのは θ の前の扇（±85°）
    IEnumerator SpiritSweep(PlayerController p, float r, EnemyController target)
    {
        sweeping = true;
        Vector3 c = p.transform.position;
        Vector3 aimPos = target != null ? target.transform.position : c + Vector3.up;
        float aim = Mathf.Atan2(aimPos.y - c.y, aimPos.x - c.x) * Mathf.Rad2Deg;
        // 振りかぶる側：剣が上（画面の上）になる側から振り下ろす
        float side = Mathf.Sin((aim + 90f) * Mathf.Deg2Rad) >= Mathf.Sin((aim - 90f) * Mathf.Deg2Rad) ? 1f : -1f;
        const float arm = 0.95f;   // 結晶から剣の真ん中まで
        float appear = aim + side * 95f, back = aim + side * 135f, end = aim - side * 95f, over = aim - side * 110f;
        GhostBlade sword = new GhostBlade(SwordFor(null), c, 1.7f, 14);
        void Place(float deg)
        {
            float a = deg * Mathf.Deg2Rad;
            sword.T.position = c + new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f) * arm;
            sword.T.rotation = Quaternion.Euler(0f, 0f, deg - 90f);
        }
        // 現れる（光が集まる）＋狙いの敵に小さな輪
        Vector3 ap = c + new Vector3(Mathf.Cos(appear * Mathf.Deg2Rad), Mathf.Sin(appear * Mathf.Deg2Rad), 0f) * arm;
        SkillParticles.Gather(ap, SkillMimicGhost.GhostColor, 0.6f, 0.2f);
        if (target != null) SkillFx.Burst(target.transform.position + Vector3.up * 0.3f, 0.7f, 0.25f, Ghost(0.8f), 0.3f, SkillFx.Ring, "Effect", 13);
        for (float t = 0f; t < 1f; t += Time.deltaTime / 0.2f)
        {
            if (p != null) c = p.transform.position;
            Place(appear);
            sword.Alpha(t);
            yield return null;
        }
        // 振りかぶる（ゆっくり引いて、最後に小さく震えてためる）
        for (float t = 0f; t < 1f; t += Time.deltaTime / 0.32f)
        {
            if (p != null) c = p.transform.position;
            if (target != null && !target.IsDeadNow)   // 狙いを追う
            {
                Vector3 tp = target.transform.position;
                float na = Mathf.Atan2(tp.y - c.y, tp.x - c.x) * Mathf.Rad2Deg;
                float dd = Mathf.DeltaAngle(aim, na);
                aim += dd; appear += dd; back += dd; end += dd; over += dd;
            }
            float shake = t > 0.7f ? Mathf.Sin(Time.time * 90f) * 2.5f : 0f;
            Place(appear + (back - appear) * UiFx.OutCubic(t) + shake);
            sword.Alpha(1f);
            yield return null;
        }
        yield return new WaitForSeconds(0.06f);
        Sound.Play(Sound.SkillAuto, 0.9f);
        // 払う：一気に振り抜く（残像）。狙いの向きを過ぎた所で当たる
        float ghost = 0f; bool struck = false;
        float sweep = -side * 230f;   // 135 → -95：狙いを通って反対側へ（近道の DeltaAngle だと後ろ回りになっていた）
        for (float t = 0f; t < 1f; t += Time.deltaTime / 0.16f)
        {
            if (p != null) c = p.transform.position;
            float k = t * t;   // 速くなっていく
            Place(back + sweep * k);
            ghost -= Time.deltaTime;
            if (ghost <= 0f) { ghost = 0.012f; sword.Trail(this, 0.4f, 0.28f); }
            if (!struck && k >= 135f / 230f) { struck = true; Strike(c, r, aim, side); }
            yield return null;
        }
        if (!struck) Strike(c, r, aim, side);
        // 振り抜いて少し流れ、消える
        for (float t = 0f; t < 1f; t += Time.deltaTime / 0.3f)
        {
            if (p != null) c = p.transform.position;
            Place(end + (over - end) * UiFx.OutCubic(t));
            sword.Alpha(1f - t);
            yield return null;
        }
        sword.Destroy();
        sweeping = false;
    }

    IEnumerator HitStop(float realSeconds)
    {
        object key = new object();
        SlowMotion.Request(key, 0.05f);
        yield return new WaitForSecondsRealtime(realSeconds);
        SlowMotion.Release(key);
    }

    // 狙いの向きの扇（±85°）の敵を押し返す
    void Strike(Vector3 c, float r, float aim, float side)
    {
        SkillLevelData lv = LevelData;
        float dmg = lv != null ? CalculateDamage(lv) : 8f;
        Vector3 dir = new Vector3(Mathf.Cos(aim * Mathf.Deg2Rad), Mathf.Sin(aim * Mathf.Deg2Rad), 0f);
        StartCoroutine(Arc(c, dir, r * 0.95f, 170f, 0.12f, Ghost(0.95f), side > 0f));
        SkillParticles.Burst(c + dir * r * 0.8f, new Color(0.55f, 0.85f, 0.4f, 0.9f), 8, 3f, 0.45f, 0.07f, -0.5f);
        CameraShake.Shake(0.05f, 0.1f);
        StartCoroutine(HitStop(0.04f));
        List<EnemyController> hit = new List<EnemyController>();
        foreach (EnemyController e in EnemyController.Active)
        {
            if (e == null || e.IsDeadNow || e.isObjective || e.IsCharmed) continue;
            Vector2 d = e.transform.position - c;
            if (d.magnitude > r + 0.45f || Vector2.Angle(d, dir) > 85f) continue;
            hit.Add(e);
        }
        foreach (EnemyController e in hit)
        {
            Vector2 d = e.transform.position - c;
            SkillEffects.Damage(caster, e, dmg);
            SkillEffects.Push(e, d.sqrMagnitude > 0.001f ? d.normalized : (Vector2)dir, PushScale[I(currentLevel)]);
            Spark(e.transform.position + Vector3.up * 0.3f);
        }
    }

    protected override void OnActivate() { }

    public override void Describe(List<(string label, string value)> o, SkillLevelData lv, int level)
    {
        int i = I(level);
        o.Add(("出る時", "敵が結晶のすぐ近く"));
        o.Add(("押し返す", "狙った敵の側"));
        o.Add(("間隔", Sec(Rest[i])));
    }
}
