using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// ★ 2章：大樹の怒り（守り人。2026-11-14 作り直し：docs/CHAPTER2_SKILL_REDESIGN.md §8）常時・型C「節目で根が噴き出す」
//   役：止める（縛る）。HP が節目（50%・25%。Lv3 から 75% も）を越えて減った瞬間に、結晶の周りから根が噴き出して周りの敵を縛る＋少しダメージ。
//   回復して節目より上に戻ればまた効く（10 秒は間を空ける）。ボス格は縛る時間が半分。今の「HP が減るほど攻撃 up」はやめた
//   Lv：縛る 2/2.5/2.5/2.5/2.5 秒、半径 1.8/1.8/1.8/2.2/2.2、根のダメージ＝狼の HP の 2/2/2/3/3 割。Lv5 根が 4 秒残り、触れた敵も縛る。コスト 10
//   演出：画面の縁が赤く光る → 結晶の面が樹皮のような茶色に一瞬 → 年輪のような茶と緑の文字の輪 → 地面が割れて太い根がうねりながら外へ（土と葉・小さな揺れ）→ 届いた敵の足に巻き付く（根の輪） → 時間が来ると土に戻る
//   敵（守り人・魔法陣あり）：HP が節目を越えるとよろめいて杖を突き立てる（0.6 秒）。年輪の魔法陣と根の範囲の円 → 根が噴き出す（半径 1.8）。中のプレイヤーは武器の公転が 2 秒半分。突き立てている間にすくむと出ない
public class WardenWrathSkill : SkillBase
{
    public override SkillChannel Channels => SkillChannel.Status | SkillChannel.Damage | (currentLevel >= 5 ? SkillChannel.Duration : SkillChannel.None);
    public override bool IsPassive => true;
    protected override MagicCircleTextures.Style? CastCircle => MagicCircleTextures.Style.Rune;
    protected override Color SkillColor => color;

    [Header("=== 大樹の怒り ===")]
    [Tooltip("同じ節目がもう一度効くまでの間（秒）")]
    public float lineCooldown = 10f;
    [Tooltip("Lv5：根が残る秒数")]
    public float lingerRoots = 4f;
    [Tooltip("敵（守り人）：根の半径・プレイヤーの公転が半分になる秒・予告")]
    public float enemyRadius = 1.8f;
    public float enemyBind = 2f;
    public float enemyWindupSec = 0.6f;
    public Color color = new Color(0.55f, 0.4f, 0.2f, 0.95f);
    public Color leafColor = new Color(0.5f, 0.8f, 0.35f, 0.9f);

    static readonly float[] BindSec = { 2f, 2.5f, 2.5f, 2.5f, 2.5f };
    static readonly float[] Radius = { 1.8f, 1.8f, 1.8f, 2.2f, 2.2f };
    static int I(int level) => Mathf.Clamp(level, 1, 5) - 1;
    float[] Lines => currentLevel >= 3 ? new[] { 0.75f, 0.5f, 0.25f } : new[] { 0.5f, 0.25f };

    Component Self => caster is EnemySkillCaster ec ? (Component)ec.Enemy : caster is PlayerSkillCaster pc ? pc.Player : null;
    float lastRatio = 1f;
    readonly Dictionary<float, float> readyAt = new Dictionary<float, float>();
    bool busy;

    protected override void Update()
    {
        base.Update();
        if (!CasterAlive) return;
        Component self = Self;
        if (self == null) return;
        float ratio = self is EnemyController e ? e.HPRatio : self is PlayerController p ? p.HPRatio : 1f;
        if (!busy)
            foreach (float line in Lines)
            {
                if (!(lastRatio > line && ratio <= line)) continue;
                readyAt.TryGetValue(line, out float ready);
                if (Time.time < ready) continue;
                readyAt[line] = Time.time + lineCooldown;
                StartCoroutine(IsEnemyCast ? EnemyRoots(self as EnemyController) : PlayerRoots(self));
                break;
            }
        lastRatio = ratio;
    }

    // 画面の縁が赤く → 結晶が樹皮色に → 年輪の輪 → 根が噴き出す → 縛る
    IEnumerator PlayerRoots(Component self)
    {
        busy = true;
        int i = I(currentLevel);
        LowHPWarning.Threshold();
        PlayerSlimeVisual crystal = PlayerSlimeVisual.Current;
        object key = new object();
        if (crystal != null) crystal.SetMood(key, new PlayerSlimeVisual.Mood { facet = new Color(0.55f, 0.38f, 0.2f), facetBlend = 1f, edge = new Color(0.7f, 0.5f, 0.3f) });
        Vector3 pos = CasterPosition;
        MagicCircleFx.Spawn(pos, 2.2f, SkillFx.A(color, 0.9f), MagicCircleTextures.Style.Rune, currentLevel >= 5 ? lingerRoots + 0.8f : 1.2f, CasterTransform, unfold: 0.2f);
        MagicCircleFx.Spawn(pos, 1.5f, SkillFx.A(leafColor, 0.7f), MagicCircleTextures.Style.Rune, currentLevel >= 5 ? lingerRoots + 0.8f : 1.2f, CasterTransform, unfold: 0.2f);
        yield return new WaitForSeconds(0.2f);
        if (crystal != null) crystal.ClearMood(key);
        float r = Radius[i] * Engrave.RangeMul;
        float bind = BindSec[i];
        SkillLevelData lv = LevelData;
        float dmg = lv != null ? CalculateDamage(lv) : 14f;
        yield return Roots(pos, r, 0.4f, true);
        HashSet<Component> bound = new HashSet<Component>();
        foreach (Component c in SkillEffects.OpponentsIn(caster, pos, r))
        {
            bound.Add(c);
            SkillEffects.Bind(caster, c, bind);
            SkillEffects.Damage(caster, c, dmg);
            SkillParticles.Burst(SkillEffects.PosOf(c) + Vector3.down * 0.2f, color, 8, 1.5f, 0.4f, 0.12f);
        }
        // Lv5：根が残り、触れた敵も縛る
        if (currentLevel >= 5)
        {
            float end = Time.time + lingerRoots;
            List<SpriteRenderer> ground = new List<SpriteRenderer>();
            for (int k = 0; k < 8; k++)
            {
                float a = k * 45f * Mathf.Deg2Rad;
                SpriteRenderer g = SkillFx.Make("RootGround", SkillFx.Glow, pos + new Vector3(Mathf.Cos(a), Mathf.Sin(a) * 0.6f, 0f) * r * 0.7f, 0.1f, SkillFx.A(color, 0.8f), "Shadow", 4);
                g.transform.rotation = Quaternion.Euler(0f, 0f, a * Mathf.Rad2Deg);
                float native = g.sprite.bounds.size.x;
                g.transform.localScale = new Vector3(r * 0.5f / native, 0.08f / native, 1f);
                ground.Add(g);
            }
            while (Time.time < end && CasterAlive)
            {
                foreach (Component c in SkillEffects.OpponentsIn(caster, pos, r))
                    if (bound.Add(c)) { SkillEffects.Bind(caster, c, bind); SkillParticles.Burst(SkillEffects.PosOf(c) + Vector3.down * 0.2f, color, 6, 1.2f, 0.4f, 0.1f); }
                float left = end - Time.time;
                foreach (SpriteRenderer g in ground) if (g != null) g.color = SkillFx.A(color, (0.6f + 0.2f * Mathf.Sin(Time.time * 4f)) * (left < 0.6f ? left / 0.6f : 1f));
                yield return null;
            }
            foreach (SpriteRenderer g in ground) if (g != null) Destroy(g.gameObject);
            SkillParticles.Burst(pos, new Color(0.45f, 0.32f, 0.18f, 0.8f), 14, 1.5f, 0.5f, 0.14f, -0.2f);
        }
        busy = false;
    }

    // 地面が割れて太い根が何本もうねりながら外へ（土と葉が舞う。小さな揺れ）
    IEnumerator Roots(Vector3 pos, float r, float d, bool shake)
    {
        SkillParticles.Burst(pos + Vector3.down * 0.1f, new Color(0.45f, 0.32f, 0.18f, 0.9f), 20, 3f, 0.6f, 0.16f, -0.3f);
        SkillParticles.Burst(pos, leafColor, 12, 2.5f, 0.8f, 0.1f, -0.2f);
        if (shake) CameraShake.Shake(0.08f, 0.2f);
        int n = 7;
        float start = Random.Range(0f, 360f);
        for (float t = 0f; t < d; t += Time.deltaTime)
        {
            float k = t / d;
            float e = 1f - (1f - k) * (1f - k);
            for (int i = 0; i < n; i++)
            {
                float a = (start + i * 360f / n) * Mathf.Deg2Rad;
                float len = r * e;
                // うねる根：短い太い光の筋を 3 節つなぐ
                Vector3 prev = pos;
                for (int seg = 1; seg <= 3; seg++)
                {
                    float sl = len * seg / 3f;
                    float wob = Mathf.Sin(t * 14f + i * 1.3f + seg) * 0.12f * seg / 3f;
                    Vector3 pt = pos + new Vector3(Mathf.Cos(a) * sl - Mathf.Sin(a) * wob, (Mathf.Sin(a) * sl + Mathf.Cos(a) * wob) * 0.75f, 0f);
                    if (seg * len / 3f <= len) SkillFx.Beam(prev, pt, SkillFx.A(color, 0.9f), 0.08f, 0.14f - 0.03f * seg);
                    prev = pt;
                }
                if (Random.value < 0.2f) SkillParticles.Burst(prev, new Color(0.45f, 0.32f, 0.18f, 0.8f), 1, 1f, 0.4f, 0.12f, -0.3f);
            }
            yield return null;
        }
    }

    // 敵（守り人）：よろめいて杖を突き立てる（0.6 秒）→ 年輪の魔法陣と範囲の円 → 根 → プレイヤーの公転が半分
    IEnumerator EnemyRoots(EnemyController self)
    {
        if (self == null) yield break;
        busy = true;
        Vector3 pos = self.transform.position;
        self.PauseMovement(enemyWindupSec + 0.6f);
        EnemyPartsVisual parts = self.GetComponent<EnemyPartsVisual>();
        if (parts != null) parts.PlaySkillPose(EnemyPartsVisual.SkillPose.Point, enemyWindupSec + 0.3f, pos + Vector3.down * 2f);
        MagicCircleFx circle = MagicCircleFx.Spawn(pos, 2.0f, SkillFx.A(color, 0.9f), MagicCircleTextures.Style.Rune, enemyWindupSec + 1.2f, self.transform, unfold: 0.25f);
        SkillRangeMark mark = SkillFx.GroundRing(pos, enemyRadius, SkillFx.A(leafColor, 0.9f), enemyWindupSec + 0.4f, self.transform);
        float t0 = Time.time;
        while (Time.time - t0 < enemyWindupSec)
        {
            if (self == null || self.IsDeadNow || (self.Status != null && self.Status.Stunned)) { if (circle != null) circle.Close(); if (mark != null) mark.Close(); busy = false; yield break; }
            yield return null;
        }
        pos = self.transform.position;
        yield return Roots(pos, enemyRadius, 0.4f, false);
        foreach (Component c in SkillEffects.OpponentsIn(caster, pos, enemyRadius))
        {
            SkillEffects.Bind(caster, c, enemyBind);   // プレイヤー：武器の公転が半分
            SkillEffects.Damage(caster, c, LevelData != null ? CalculateDamage(LevelData) * 0.5f : 5f);
        }
        busy = false;
    }

    protected override void OnActivate() { }

    public override void Describe(List<(string label, string value)> o, SkillLevelData lv, int level)
    {
        int i = I(level);
        o.Add(("発動", "常に：HPが節目（" + (level >= 3 ? "75%・50%・25%" : "50%・25%") + "）を越えて減った時"));
        o.Add(("縛る", $"半径{Radius[i]:0.#}の敵を{Sec(BindSec[i])}（ボス格は半分。縛られた敵は動けないが攻撃はする）"));
        o.Add(("根のダメージ", lv != null ? $"{lv.baseDamage:0}＋攻撃×{lv.attackReferenceRate:0.##}" : "—"));
        if (level >= 5) o.Add(("Lv5", $"根が{Sec(lingerRoots)}残り、触れた敵も縛る"));
    }
}
