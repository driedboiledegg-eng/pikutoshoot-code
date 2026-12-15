using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// ★ 野うさぎ：脱兎（2026-10-22。2026-11-14 作り直し：docs/CHAPTER1_SKILL_REDESIGN.md §4-5。2026-11-18：プレイヤーは常時）型B「弱いけど軽い」
//   プレイヤー（常時・MP も CT も使わない）：受けた攻撃を 8% の確率でまるごとよける（どの Lv でも 8%。何個付けても 8% のまま）。
//     「よけた後、少しの間ダメージを受けない」時間：0.3/0.4/0.6/0.8/1.0 秒。（★ 2026-12-08 5% → 8%、Lv1 にも無敵を付けた。5% では気づけなかった）Lv5：よけた瞬間、周り（1.5）を 0.8 秒すくませる
//     演出：結晶の上にうさぎの耳の形の薄い光がいつも立つ（ときどきぴくっと動く）。
//       よけた：一瞬ゆっくり（0.05 秒）→ 結晶が緑の残像 2 つに分かれて左右へずれ、本体は半透明 → 魂の火が緑にゆらぐ → 耳の光が緑の葉になって散る → 戻る（耳はまた立つ）。文字は出さない
//   敵（野うさぎ・今のまま）：「よけ」が 1 回たまる（自動）。たまっている時に最大 HP の 4% 以上の攻撃を受けると反応し、最大 HP の「消せる量」（15〜25%）までのダメージを消す。CT はよけを使った時から。
//     魔法陣なし。よけを持っている間は耳がぴんと立ってときどき光る。よけた後は耳が寝る。横へ跳ぶ
// ★ 2026-12-15 見直し（1 章のスキルの見直しの最後）：耳の光・散る葉は細い光の絵（Glow）でほとんど見えなかったので、コードで描くドットの耳と葉に。
//   よけた瞬間、足元に小さい葉の魔法陣がさっと描かれて消える（よけはまれなので、ここだけは少し派手に）。Lv5 のすくみは輪で見せる。
//   敵（野うさぎ）：よけた時の白い光を、小さい葉の魔法陣と散る葉に
public class HareDodgeSkill : AutoSkillBase
{
    public override SkillChannel Channels => IsEnemyCast ? SkillChannel.Cast | SkillChannel.Buff | SkillChannel.Auto | SkillChannel.Status
                                           : SkillChannel.Buff | SkillChannel.Status;
    // ★ 2026-11-18 プレイヤーは常時、敵（野うさぎ）は今まで通り自動（Prefab は使い手がいない＝プレイヤー扱いなので、一覧では「常時」と出る）
    public override bool IsPassive => !IsEnemyCast;
    public override bool IsAuto => IsEnemyCast;
    protected override bool EnemyUsesCircle => false;

    protected override SkillCastFx.Motif CastMotif => SkillCastFx.Motif.Quiet;
    protected override float PlayerChargeTime => 0.3f;
    protected override float DefaultEnemyWindup => 0f;   // 自分で予告する／ためは無し
    protected override MagicCircleTextures.Style? CastCircle => MagicCircleTextures.Style.Rune;
    protected override Color SkillColor => color;

    [Header("=== 脱兎 ===")]
    [Tooltip("プレイヤー：攻撃をまるごとよける確率（どの Lv でも同じ。何個付けても足さない）")]
    public float dodgeChance = 0.08f;   // 2026-12-08 0.05 → 0.08
    [Tooltip("（敵）この割合（最大HP比）以上の攻撃に反応する")]
    public float threshold = 0.04f;
    [Tooltip("持てるよけの上限（何個付けても）")]
    public int maxCharges = 2;
    [Tooltip("Lv5：よけた時にすくませる半径と時間")]
    public float counterRadius = 1.5f;
    public float counterStun = 0.8f;
    public Color color = new Color(0.6f, 1f, 0.65f, 0.95f);

    static readonly float[] CapRatio = { 0.15f, 0.15f, 0.2f, 0.2f, 0.25f };   // 敵：消せる量
    static readonly float[] SafeTime = { 0.3f, 0.4f, 0.6f, 0.8f, 1.0f };   // 2026-12-08 なし/0.25/0.5/0.75/1.0 → 0.3/0.4/0.6/0.8/1.0       // プレイヤー：よけた後、ダメージを受けない秒数
    static int I(int level) => Mathf.Clamp(level, 1, 5) - 1;

    SkillStatus hooked;
    readonly List<SpriteRenderer> ears = new List<SpriteRenderer>();
    Coroutine earRoutine;

    // ★ クールタイムは「よけを使った時」から数える（ためた時ではなく）
    protected override void Start()
    {
        base.Start();
        manualCooldown = true;
    }

    void Hook(SkillStatus s)
    {
        if (s == null || hooked == s) return;
        if (hooked != null) { hooked.OnDodged -= OnDodged; hooked.OnChanceDodged -= OnChanceDodged; }
        hooked = s;
        hooked.OnDodged += OnDodged;
        hooked.OnChanceDodged += OnChanceDodged;
    }

    // ★ 何個付けても働くのは 1 つだけ（Lv がいちばん高い物）
    bool IsPrimary
    {
        get
        {
            HareDodgeSkill best = null;
            foreach (SkillBase b in PlayerSkills)
                if (b is HareDodgeSkill h && h != null && (best == null || h.currentLevel > best.currentLevel)) best = h;
            return best == this;
        }
    }
    bool dodging;

    protected override void Update()
    {
        if (hooked == null && caster != null)
        {
            Component self = Self;
            if (self != null) Hook(SkillStatus.Of(self));
        }
        // 敵（野うさぎ）：よけを持っている間は耳がぴんと立つ
        if (IsEnemyCast && caster is EnemySkillCaster ec && ec.Enemy != null)
        {
            EnemyPartsVisual parts = ec.Enemy.GetComponent<EnemyPartsVisual>();
            if (parts != null)
            {
                float want = charged ? 1f : (Time.time < earsDownUntil ? -1f : 0f);
                parts.earPerk = Mathf.MoveTowards(parts.earPerk, want, Time.deltaTime * 4f);
                if (charged && Random.value < 0.02f)
                    foreach (SpriteRenderer ear in parts.PartsOf(EnemyPartsVisual.Role.Ear))
                        SkillFx.Burst(ear.bounds.center, 0.15f, 0.45f, SkillFx.A(color, 0.7f), 0.25f, SkillFx.Ring);
            }
        }
        // プレイヤー（常時）：確率のよけを保つ（★ 2026-12-15 いつも立つ耳はやめた。開発者「うさ耳の表示はやめて」）
        if (!IsEnemyCast && hooked != null && CasterAlive && IsPrimary)
            hooked.KeepDodgeChance(dodgeChance, 0.5f);
        base.Update();
    }
    float earsDownUntil;

    // ★ プレイヤー：確率でよけた
    void OnChanceDodged()
    {
        if (IsEnemyCast || !CasterAlive || !IsPrimary) return;
        int i = I(currentLevel);
        if (SafeTime[i] > 0f && hooked != null) hooked.AddInvincible(SafeTime[i]);
        Vector3 pos = CasterPosition;
        NotifyPlayerUse();

        if (earRoutine != null) { StopCoroutine(earRoutine); earRoutine = null; }
        StartCoroutine(FullDodge());
        if (currentLevel >= 5)
        {
            SkillFx.Burst(pos, 0.4f, counterRadius * 2f, SkillFx.A(color, 0.8f), 0.35f, SkillFx.Ring);
            foreach (Component t in SkillEffects.OpponentsIn(caster, pos, counterRadius))
                SkillEffects.Stun(caster, t, counterStun);
        }
    }

    Component Self => caster is EnemySkillCaster ec ? (Component)ec.Enemy
                    : caster is PlayerSkillCaster pc ? pc.Player : null;

    // ★ 脱兎は1つずつ独立して動く。この脱兎が「よけ」を持っていない時だけためる（持てるよけは全部で maxCharges まで）
    bool charged;
    int handledSerial;
    static readonly Dictionary<SkillStatus, int> claimedSerial = new Dictionary<SkillStatus, int>();

    protected override bool CheckCondition()
    {
        if (!IsEnemyCast || charged) return false;
        Component self = Self;
        if (self == null) return false;
        SkillStatus s = SkillStatus.Of(self);
        return s.DodgeCharges < maxCharges;
    }

    protected override void NotifyActivation() { }   // たまるたびに魂は出さない（よけた時に出す）

    protected override void OnActivate()
    {
        Component self = Self;
        if (self == null) return;
        SkillStatus s = SkillStatus.Of(self);
        charged = true;
        s.AddDodge(maxCharges, CapRatio[I(currentLevel)], threshold);
        Hook(s);
    }

    Vector3 EarPos(int i, float lift) => CasterPosition + new Vector3(i == 0 ? -0.11f : 0.11f, 0.72f + lift, 0f);   // 根元の位置

    IEnumerator RaiseEars()
    {
        ClearEars();
        for (int i = 0; i < 2; i++)
        {
            SpriteRenderer e = SkillFx.Make("EarLight", EarSprite, CasterPosition, 1f, new Color(1f, 1f, 1f, 0f), "Effect", 13);
            ears.Add(e);
        }
        float t = 0f;
        while (true)
        {
            t += Time.deltaTime;
            float k = Mathf.Clamp01(t / 0.3f);
            for (int i = 0; i < ears.Count; i++)
            {
                SpriteRenderer e = ears[i];
                if (e == null) continue;
                // 立ち上がる間は粒が筋になって昇る
                if (k < 1f && Random.value < 0.6f) SkillParticles.Burst(CasterPosition + new Vector3(i == 0 ? -0.2f : 0.2f, 0.3f + 0.6f * k, 0f), color, 1, 0.5f, 0.3f, 0.07f, -0.5f);
                float twitch = Mathf.PerlinNoise(t * 1.5f + i * 7f, 0f) > 0.75f ? Mathf.Sin(t * 30f) * 8f : 0f;
                e.transform.position = EarPos(i, 0.02f * Mathf.Sin(t * 3f + i));
                e.transform.rotation = Quaternion.Euler(0f, 0f, (i == 0 ? 12f : -12f) + twitch);
                e.transform.localScale = new Vector3(0.8f, 0.8f * k + 0.001f, 1f);   // 根元から伸びる
                e.color = new Color(1f, 1f, 1f, (0.45f + 0.08f * Mathf.Sin(t * 5f + i)) * k);   // 常時の印なので透かす
            }
            yield return null;
        }
    }

    void ClearEars()
    {
        foreach (SpriteRenderer e in ears) if (e != null) Destroy(e.gameObject);
        ears.Clear();
    }

    static int lastDodgeFrame = -1;
    static Component lastDodgeOwner;

    void OnDodged()
    {
        if (!CasterAlive || hooked == null) return;
        int serial = hooked.DodgeSerial;
        if (serial == handledSerial) return;
        handledSerial = serial;
        if (!charged) return;
        if (claimedSerial.TryGetValue(hooked, out int c) && c == serial) return;   // ほかの脱兎が使った
        claimedSerial[hooked] = serial;
        charged = false;
        StartCooldown();
        Component self = Self;
        if (Time.frameCount == lastDodgeFrame && self == lastDodgeOwner) return;
        lastDodgeFrame = Time.frameCount;
        lastDodgeOwner = self;
        Vector3 pos = CasterPosition;
        if (IsEnemyCast)
        {
            if (caster is EnemySkillCaster ec && ec.Enemy != null)
            {
                earsDownUntil = Time.time + 2f;
                MagicCircleFx.Spawn(pos, 1.1f, SkillFx.A(color, 0.85f), MagicCircleTextures.Style.Leaf, 0.5f, null, buildTime: 0.12f);
                for (int i = 0; i < 5; i++) Leaf(pos + Vector3.up * 0.3f, i);
                SkillParticles.Burst(pos + Vector3.up * 0.3f, color, 8, 2f, 0.4f, 0.08f);
                BattleEvents.RaiseEnemyDodged(ec.Enemy);   // ★ 0章の説明（敵もスキルを使う）
                EnemyPartsVisual parts = ec.Enemy.GetComponent<EnemyPartsVisual>();
                if (parts != null) parts.PlaySkillPose(EnemyPartsVisual.SkillPose.Hop, 0.4f, pos);
                StartCoroutine(SideHop(ec.Enemy));
            }
        }
    }

    // まるごとよけた：一瞬ゆっくり → 結晶が緑の残像 2 つに分かれて左右へ、本体は半透明 → 魂の火が緑にゆらぐ → 耳が葉になって散る → 戻る（0.4 秒）
    IEnumerator FullDodge()
    {
        dodging = true;
        PlayerController p = caster is PlayerSkillCaster pc ? pc.Player : null;
        PlayerSlimeVisual crystal = PlayerSlimeVisual.Current;
        object key = new object();
        // ★ 2026-12-15 よけた瞬間をはっきり（開発者「発動した瞬間をもっとわかりやすく」）：
        //   結晶が白く光る → 白緑の輪が 2 重に弾け、風切りの線が四方へ走り、葉が輪になって散る → 少しゆっくりの間に足元の葉の魔法陣が描かれる
        Vector3 at = CasterPosition;
        if (crystal != null) crystal.FlashCrystal(1f);
        Sound.Play(Sound.SkillAuto, 1f);
        CameraShake.Shake(0.05f, 0.1f);
        SkillFx.Burst(at, 0.4f, 2.2f, SkillFx.A(Color.Lerp(color, Color.white, 0.5f), 0.95f), 0.3f, SkillFx.Ring);
        SkillFx.Burst(at, 0.2f, 1.4f, SkillFx.A(color, 0.9f), 0.22f, SkillFx.Ring);
        for (int i = 0; i < 8; i++) StartCoroutine(WindStreak(at, i * 45f + Random.Range(-10f, 10f)));
        for (int i = 0; i < 10; i++) Leaf(at + Vector3.up * 0.2f, i);
        SkillParticles.Burst(at + Vector3.up * 0.2f, color, 10, 2.2f, 0.4f, 0.08f);
        MagicCircleFx.Spawn(at, 1.8f, SkillFx.A(color, 0.9f), MagicCircleTextures.Style.Leaf, 0.7f, CasterTransform, buildTime: 0.12f);
        SlowMotion.Request(key, 0.15f);
        float real = 0f;
        while (real < 0.12f) { real += Time.unscaledDeltaTime; yield return null; }
        SlowMotion.Release(key);
        if (crystal != null) crystal.SetMood(key, new PlayerSlimeVisual.Mood { flame = color, flameBlend = 0.8f });
        SpriteRenderer body = crystal != null ? crystal.BodyRenderer : null;
        SpriteRenderer orig = p != null ? p.GetComponent<SpriteRenderer>() : null;
        List<SpriteRenderer> images = new List<SpriteRenderer>();
        for (int i = 0; i < 2; i++)
        {
            SpriteRenderer a = body != null ? SkillFx.Afterimage(body, 0.7f, 0.4f, Color.Lerp(color, Color.white, 0.2f), 1) : null;
            if (a != null) images.Add(a);
        }
        for (float t = 0f; t < 0.4f; t += Time.deltaTime)
        {
            float k = t / 0.4f;
            float off = Mathf.Sin(k * Mathf.PI) * 0.6f;   // 離れて戻る
            for (int i = 0; i < images.Count; i++)
                if (images[i] != null) images[i].transform.position = CasterPosition + new Vector3(i == 0 ? -off : off, 0.05f, 0f);
            if (orig != null) { Color c = orig.color; c.a = Mathf.Lerp(0.35f, 1f, k); orig.color = c; }
            yield return null;
        }
        if (orig != null) { Color c = orig.color; c.a = 1f; orig.color = c; }
        if (crystal != null) crystal.ClearMood(key);
        dodging = false;
    }

    // 風切り：ドットの細い線が外へ走って消える
    IEnumerator WindStreak(Vector3 at, float deg)
    {
        Vector3 d = Quaternion.Euler(0f, 0f, deg) * Vector3.right;
        SpriteRenderer l = SkillFx.Make("HareWind", SkillFx.Square, at, 1f, Color.white, "Effect", 14);
        l.transform.rotation = Quaternion.Euler(0f, 0f, deg);
        const float life = 0.28f;
        for (float t = 0f; t < life && l != null; t += Time.unscaledDeltaTime)
        {
            float k = t / life;
            l.transform.position = at + d * Mathf.Lerp(0.35f, 1.3f, 1f - (1f - k) * (1f - k));
            float len = Mathf.Lerp(0.5f, 0.15f, k);
            SkillFx.SetLongestSide(l, 1f);
            l.transform.localScale = new Vector3(len / l.sprite.bounds.size.x, 0.05f / l.sprite.bounds.size.y, 1f);
            l.color = SkillFx.A(Color.Lerp(Color.white, color, k), 1f - k);
            yield return null;
        }
        if (l != null) Destroy(l.gameObject);
    }

    // ドットの葉がひらひら飛んで消える
    void Leaf(Vector3 p, int i)
    {
        SpriteRenderer l = SkillFx.Make("HareLeaf", LeafSprite, p, 1f, Color.white, "Effect", 14);
        l.transform.localScale = Vector3.one;
        Vector3 v = new Vector3(Random.Range(-1.6f, 1.6f), Random.Range(0.6f, 1.8f), 0f);
        StartCoroutine(FlyLeaf(l, v, Random.Range(-540f, 540f), 0.55f + 0.1f * (i % 3)));
    }

    static IEnumerator FlyLeaf(SpriteRenderer l, Vector3 v, float spin, float life)
    {
        for (float t = 0f; t < life && l != null; t += Time.deltaTime)
        {
            v.y -= 3.5f * Time.deltaTime; v.x *= 1f - 2f * Time.deltaTime;
            l.transform.position += v * Time.deltaTime;
            l.transform.Rotate(0f, 0f, spin * Time.deltaTime);
            l.color = new Color(1f, 1f, 1f, Mathf.Clamp01((life - t) / 0.2f));
            yield return null;
        }
        if (l != null) Destroy(l.gameObject);
    }

    // ─── ドットの絵（コードで描く）───
    static Sprite earSprite, leafSprite;
    // 耳：7×20（下が根元）。緑の縁・薄い緑の中・桃色の内側
    static Sprite EarSprite
    {
        get
        {
            if (earSprite != null) return earSprite;
            const int W = 7, H = 20;
            Color32[] px = new Color32[W * H];
            Color32 edge = new Color32(40, 120, 70, 255), body = new Color32(175, 245, 185, 255), inner = new Color32(245, 175, 195, 255);
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    float v = (y + 0.5f) / H, u = (x + 0.5f) / W * 2f - 1f;
                    float half = v < 0.8f ? 1f : Mathf.Sqrt(Mathf.Max(0f, 1f - ((v - 0.8f) / 0.2f) * ((v - 0.8f) / 0.2f)));   // 先が丸い
                    if (Mathf.Abs(u) > half * 0.98f) continue;
                    bool rim = Mathf.Abs(u) > half - 0.3f || y == 0 || v > 0.93f;
                    bool pink = !rim && Mathf.Abs(u) < 0.35f && v > 0.15f && v < 0.82f;
                    px[y * W + x] = rim ? edge : pink ? inner : body;
                }
            Texture2D tex = new Texture2D(W, H, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            tex.SetPixels32(px); tex.Apply();
            return earSprite = Sprite.Create(tex, new Rect(0, 0, W, H), new Vector2(0.5f, 0f), 32f);
        }
    }
    // 葉：7×5。濃い緑の縁・明るい緑・葉脈
    internal static Sprite LeafSprite   // ★ 2026-12-15 弓長の登場の葉にも使う
    {
        get
        {
            if (leafSprite != null) return leafSprite;
            string[] rows = { "..aab..", ".abbcb.", "abccccb", ".bcbcb.", "..bb..." };
            Color32 a = new Color32(30, 100, 55, 255), b = new Color32(90, 200, 110, 255), c = new Color32(185, 250, 190, 255);
            const int W = 7, H = 5;
            Color32[] px = new Color32[W * H];
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    char ch = rows[H - 1 - y][x];
                    px[y * W + x] = ch == 'a' ? a : ch == 'b' ? b : ch == 'c' ? c : new Color32(0, 0, 0, 0);
                }
            Texture2D tex = new Texture2D(W, H, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            tex.SetPixels32(px); tex.Apply();
            return leafSprite = Sprite.Create(tex, new Rect(0, 0, W, H), new Vector2(0.5f, 0.5f), 32f);
        }
    }

    // 横へ0.8ほど跳ぶ（0.3秒）
    IEnumerator SideHop(EnemyController enemy)
    {
        enemy.PauseMovement(0.35f);
        Vector2 side = Random.value < 0.5f ? Vector2.left : Vector2.right;
        float t = 0f;
        while (t < 0.3f && enemy != null)
        {
            enemy.transform.position += (Vector3)(side * (0.8f / 0.3f) * Time.deltaTime);
            t += Time.deltaTime;
            yield return null;
        }
    }

    protected override void OnDestroy()
    {
        base.OnDestroy();
        if (hooked != null) { hooked.OnDodged -= OnDodged; hooked.OnChanceDodged -= OnChanceDodged; }
        ClearEars();
    }

    public override void Describe(List<(string label, string value)> o, SkillLevelData lv, int level)
    {
        int i = I(level);
        o.Add(("よける確率", Pct(dodgeChance) + "（どの攻撃でも・まるごと）"));
        o.Add(("よけた後", SafeTime[i] > 0f ? $"{SafeTime[i]:0.##}秒 ダメージを受けない" : "なし"));
        o.Add(("2つ付けた時", "確率は" + Pct(dodgeChance) + "のまま"));
        if (level >= 5) o.Add(("Lv5", $"よけた時、半径{counterRadius:0.#}を{Sec(counterStun)}すくませる"));
    }

    public override bool Preview(SkillLevelData lv, int level, float maxHP, out Outcome o)
    {
        o = Neutral; o.guard = 1; return true;
    }
}
