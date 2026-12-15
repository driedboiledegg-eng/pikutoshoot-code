using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// ★ 2章：森の恵み（鹿・エルフの癒し手。2026-11-14 作り直し：docs/CHAPTER2_SKILL_REDESIGN.md §4）手動・型C「種が咲くまで待つ回復」
//   押すと結晶の足元に種が植わり、4 秒後に花が咲いて回復する。待つ 4 秒は全レベル同じ（リスク）。ヒール（すぐ・少し）・祈りの灯（じわじわ・軽減）と分ける
//   Lv：咲いた時の回復 18/20/20/23/26%、MP 15〜11、CT 14〜13。Lv3 咲いた時に MP も 5 戻る、Lv5 残り香：咲いた後 4 秒、毎秒 1% 回復。コスト 8
//   演出（花は武器の輪の内側に収まる小ささ）：若葉色の文字の輪（縁から蔓）→ 頭の上から光る種が落ちて埋まる → 地面が盛り上がり双葉 → 茎が伸び葉が開く → つぼみがふくらんで光る → 震える → 花が開いて花びらが舞う → 金緑の光がらせんで結晶へ → 魂の火が緑に → 回復。花は閉じて光の粒になる
//   敵：癒し手（魔法陣あり）＝杖を掲げて祈る 0.8 秒 → 一番傷ついた仲間の足元に種 → 4 秒後に 20% 回復。鹿（魔法陣なし）＝頭を下げて前足で踏み鳴らす 0.8 秒 → 踏んだ所から草が芽吹き 4 秒で花に。咲く前にその仲間を倒せば無駄になる
//   ★ 2026-12-11 作り直し（開発者 案 a・回復系の魔法陣 BloomCircleFx）：頭の上に花の魔法陣が、葉の冠 → 蔓 → 芯と花びらの順に描かれる →
//     押すと足元へふわっと降りて広がる（＝種を植えた所。敵の癒し手は回復させる仲間の足元へ弧を描いて飛ぶ）→ 花びら 8 枚が 1 枚ずつ光って 4 秒を数える →
//     最後の花びらで大きく開いて白く光り、光の柱・上から花びらが舞い落ちる → 回復 → 葉になってほどける。鹿は文字の無い葉の冠が仲間の足元に芽吹く
public class ForestGraceSkill : SkillBase
{
    public override SkillChannel Channels => SkillChannel.Cast | SkillChannel.Heal;
    protected override bool StunCancelsWindup => true;

    protected override SkillCastFx.Motif CastMotif => SkillCastFx.Motif.Quiet;
    protected override float PlayerChargeTime => 0.8f;   // 2026-12-11 0.3 → 0.8（×1.3 ≒ 1 秒。頭の上に花の魔法陣が描かれる間）
    protected override EnemyPartsVisual.SkillPose EnemyPose => IsBeastCaster ? EnemyPartsVisual.SkillPose.Graze : EnemyPartsVisual.SkillPose.Cradle;
    protected override float DefaultEnemyWindup => 0.8f;
    protected override MagicCircleTextures.Style? CastCircle => null;   // 2026-12-11 自前の花の魔法陣（BloomCircleFx）
    protected override Color SkillColor => color;

    [Header("=== 森の恵み ===")]
    [Tooltip("種が咲くまで（秒。全レベル同じ）")]
    public float bloom = 4f;
    [Tooltip("Lv3：咲いた時に戻る MP")]
    public float bloomMP = 5f;
    [Tooltip("Lv5 残り香：秒数と毎秒の回復（最大HP比）")]
    public float lingerSeconds = 4f;
    public float lingerPerSecond = 0.01f;
    [Tooltip("敵：咲いた時の回復（最大HP比）と仲間を探す距離")]
    public float enemyHeal = 0.2f;
    public float allySearchRadius = 6f;
    public Color color = new Color(0.55f, 0.9f, 0.45f, 0.9f);
    public Color petal = new Color(1f, 0.85f, 0.95f, 1f);

    static readonly float[] Heal = { 0.18f, 0.20f, 0.20f, 0.23f, 0.26f };
    static int I(int level) => Mathf.Clamp(level, 1, 5) - 1;
    bool IsBeastCaster => caster is EnemySkillCaster ec && ec.Enemy != null && Beasts.IsBeast(ec.Enemy);

    // 敵が使う時：傷ついた仲間がいる時だけ
    protected override bool AIWantsToCast()
    {
        foreach (Component c in SkillEffects.AlliesIn(caster, CasterPosition, allySearchRadius))
            if (HPRatio(c) < 0.85f) return true;
        return false;
    }
    static float HPRatio(Component c) => c is EnemyController e ? e.HPRatio : c is PlayerController p ? p.HPRatio : 1f;
    static float MaxHP(Component c) => c is EnemyController e ? e.maxHP : c is PlayerController p ? p.MaxHP : 100f;

    // ─── ため：頭の上に花の魔法陣が描かれる（鹿は無し：踏み鳴らすだけ）───
    BloomCircleFx grace;
    protected override SkillCastFx.Charge BeginChargeFx(float duration)
    {
        SkillCastFx.Charge c = IsEnemyCast ? base.BeginChargeFx(duration) : null;
        if (grace != null) Destroy(grace.gameObject);
        grace = IsBeastCaster ? null : BloomCircleFx.Spawn(CasterPosition + Vector3.up * (IsEnemyCast ? 1.4f : 1.25f), 1.0f, SkillFx.A(color, 0.9f), petal, duration * 0.9f, false);
        return c;
    }
    protected override void OnChargeCancelled() { if (grace != null) { grace.Cancel(); grace = null; } }

    protected override void OnActivate()
    {
        if (IsEnemyCast)
        {
            Component best = null; float br = 1f;
            foreach (Component c in SkillEffects.AlliesIn(caster, CasterPosition, allySearchRadius))
            {
                if (c is EnemyController ec && ec.healImmune) continue;
                float r = HPRatio(c);
                if (r < br) { br = r; best = c; }
            }
            if (best == null) best = caster is EnemySkillCaster self ? self.Enemy : null;
            if (best == null) return;
            Vector3 at = SkillEffects.PosOf(best) + Vector3.down * 0.3f;
            Component who = best;
            float amount = MaxHP(best) * enemyHeal;
            if (IsBeastCaster)
            {
                // 鹿：踏み鳴らした所から土が跳ね、仲間の足元に文字の無い葉の冠が芽吹く
                SkillParticles.Burst(CasterPosition + Vector3.down * 0.3f, new Color(0.6f, 0.5f, 0.3f, 0.8f), 10, 1.5f, 0.4f, 0.14f, -0.2f);
                BloomCircleFx f = BloomCircleFx.Spawn(at, 1.5f, SkillFx.A(color, 0.9f), petal, 0.25f, true, "Shadow", 3);
                StartCoroutine(Grow(at, who, amount, 0f, 0f, 0f, true, f));
                return;
            }
            // 癒し手：頭の上の魔法陣が、回復させる仲間の足元へ弧を描いて飛んで降りる
            BloomCircleFx fx = grace != null ? grace : BloomCircleFx.Spawn(CasterPosition + Vector3.up * 1.4f, 1.0f, SkillFx.A(color, 0.9f), petal, 0.2f, false);
            grace = null;
            fx.Descend(at, 1.5f, 0.5f, true, () => StartCoroutine(Grow(at, who, amount, 0f, 0f, 0f, true, fx)));
            return;
        }
        PlayerController player = caster is PlayerSkillCaster pc ? pc.Player : null;
        if (player == null) return;
        int i = I(currentLevel);
        float heal = player.MaxHP * Heal[i] * Engrave.HealMul;   // 紋「癒し」
        HoldCooldown(bloom + 1f);
        // 頭の上の魔法陣が足元へふわっと降りて広がる＝種を植えた所
        Vector3 feet = CasterPosition + Vector3.down * 0.35f;
        BloomCircleFx pfx = grace != null ? grace : BloomCircleFx.Spawn(CasterPosition + Vector3.up * 1.25f, 1.0f, SkillFx.A(color, 0.9f), petal, 0.2f, false);
        grace = null;
        float mp = currentLevel >= 3 ? bloomMP : 0f, ls = currentLevel >= 5 ? lingerSeconds : 0f, lr = currentLevel >= 5 ? lingerPerSecond : 0f;
        pfx.Descend(feet, 1.9f, 0.45f, false, () => StartCoroutine(Grow(feet, player, heal, mp, ls, lr, false, pfx)));
    }

    // 種 → 双葉 → 茎と葉 → つぼみ → 震え → 開花 → 回復 → 閉じて消える
    // fx：花の魔法陣（花びらで咲くまでを数え、咲くと大きく開く）
    IEnumerator Grow(Vector3 at, Component target, float heal, float mp, float lingerSec, float lingerRate, bool enemy, BloomCircleFx fx = null)
    {
        Color leaf = color, stem = new Color(0.4f, 0.7f, 0.3f, 1f);
        if (fx != null) fx.Count(bloom);
        // 盛り上がり（小さな土の丘）と双葉
        SpriteRenderer mound = SkillFx.Make("Mound", SkillFx.Glow, at, 0.3f, new Color(0.5f, 0.38f, 0.22f, 0.9f), "Shadow", 5);
        mound.transform.localScale = new Vector3(mound.transform.localScale.x, mound.transform.localScale.x * 0.45f, 1f);
        SpriteRenderer stemSr = SkillFx.Make("Stem", SkillFx.Glow, at, 0.06f, stem, "Effect", 4);
        List<SpriteRenderer> leaves = new List<SpriteRenderer>();
        for (int i = 0; i < 4; i++) leaves.Add(SkillFx.Make("Leaf", SkillFx.Glow, at, 0.1f, SkillFx.A(leaf, 0f), "Effect", 5));
        SpriteRenderer bud = SkillFx.Make("Bud", SkillFx.Glow, at, 0.1f, SkillFx.A(petal, 0f), "Effect", 6);
        SpriteRenderer budGlow = SkillFx.Make("BudGlow", SkillFx.Glow, at, 0.1f, SkillFx.A(Color.Lerp(color, Color.white, 0.6f), 0f), "Effect", 5);
        float stemMax = 0.55f;
        float t0 = Time.time;
        bool cancelled = false;
        while (Time.time - t0 < bloom)
        {
            float age = Time.time - t0;
            if (target == null || (target is EnemyController te && te.IsDeadNow)) { cancelled = true; break; }   // 咲く前に相手が倒れた：無駄になる
            // 0.3〜0.8：双葉。0.8〜2.8：茎が伸び葉が 1 枚ずつ。2.8〜3.8：つぼみが光る。3.8〜：震える
            float stemK = Mathf.Clamp01((age - 0.5f) / 2.3f);
            float h = stemMax * stemK;
            float native = stemSr.sprite.bounds.size.x;
            stemSr.transform.position = at + Vector3.up * (h * 0.5f);
            stemSr.transform.localScale = new Vector3(0.06f / native, Mathf.Max(0.01f, h) / native, 1f);
            for (int i = 0; i < leaves.Count; i++)
            {
                float open = Mathf.Clamp01((age - 0.3f - i * 0.55f) / 0.4f);
                float side = i % 2 == 0 ? -1f : 1f;
                float ly = Mathf.Min(h, 0.12f + i * 0.13f);
                leaves[i].transform.position = at + new Vector3(side * (0.08f + 0.1f * open), ly, 0f);
                leaves[i].transform.rotation = Quaternion.Euler(0f, 0f, side * (40f - 15f * open) + 3f * Mathf.Sin(age * 3f + i));
                leaves[i].transform.localScale = new Vector3(0.2f * open / native + 0.001f, 0.1f * open / native + 0.001f, 1f);
                leaves[i].color = SkillFx.A(leaf, open);
            }
            float budK = Mathf.Clamp01((age - 2.8f) / 1.0f);
            float shake = age > 3.8f ? Mathf.Sin(age * 50f) * 0.02f : 0f;
            bud.transform.position = at + new Vector3(shake, h + 0.08f, 0f);
            SkillFx.SetDiameter(bud, 0.08f + 0.14f * budK);
            bud.color = SkillFx.A(petal, Mathf.Clamp01(stemK * 2f) * 0.95f);
            budGlow.transform.position = bud.transform.position;
            SkillFx.SetDiameter(budGlow, 0.2f + 0.5f * budK);
            budGlow.color = SkillFx.A(Color.Lerp(color, Color.white, 0.6f), 0.5f * budK * (0.7f + 0.3f * Mathf.Sin(age * 10f)));
            mound.color = new Color(0.5f, 0.38f, 0.22f, 0.9f * Mathf.Clamp01(age / 0.4f));
            yield return null;
        }
        Vector3 top = bud != null ? bud.transform.position : at;
        if (fx != null) { if (cancelled) fx.Cancel(); else fx.Bloom(); }
        if (!cancelled)
        {
            // 開花：花びらが舞う → 金緑の光がらせんで相手へ → 回復
            Destroy(bud.gameObject); Destroy(budGlow.gameObject);
            SkillFx.Burst(top, 0.2f, 1.2f, SkillFx.A(petal, 0.9f), 0.35f, SkillFx.Glow, "Effect", 8);
            for (int i = 0; i < 6; i++)
            {
                float a = i * 60f * Mathf.Deg2Rad;
                SpriteRenderer p = SkillFx.Make("Petal", SkillFx.Glow, top, 0.1f, petal, "Effect", 7);
                StartCoroutine(PetalFall(p, top, new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f)));
            }
            SkillParticles.Burst(top, petal, 12, 1.5f, 0.8f, 0.08f, -0.2f);
            yield return StartCoroutine(Spiral(top, target, mp > 0f));
            if (target != null && !(target is EnemyController te2 && te2.IsDeadNow))
            {
                SkillEffects.Heal(caster, target, heal);
                if (mp > 0f && target is PlayerController pc) pc.RecoverMPInstant(mp);
                if (target is PlayerController && PlayerSlimeVisual.Current != null)
                {
                    object key = new object();
                    PlayerSlimeVisual.Current.SetMood(key, new PlayerSlimeVisual.Mood { flame = color, flameBlend = 0.8f });
                    PlayerSlimeVisual.Current.Swell(0.6f);
                    StartCoroutine(ClearMood(key, 0.5f));
                }
                if (lingerSec > 0f && target is PlayerController lp) StartCoroutine(Linger(lp, lingerSec, lingerRate));
            }
        }
        // 花はゆっくり閉じて光の粒になって消える
        for (float t = 0f; t < 0.6f; t += Time.deltaTime)
        {
            float k = 1f - t / 0.6f;
            foreach (SpriteRenderer l in leaves) if (l != null) l.color = SkillFx.A(leaf, k);
            if (stemSr != null) stemSr.color = SkillFx.A(stem, k);
            if (mound != null) mound.color = SkillFx.A(new Color(0.5f, 0.38f, 0.22f), 0.9f * k);
            if (cancelled && bud != null) { bud.color = SkillFx.A(petal, k); budGlow.color = SkillFx.A(budGlow.color, 0.3f * k); }
            yield return null;
        }
        SkillParticles.Burst(at + Vector3.up * 0.3f, color, 10, 1.2f, 0.5f, 0.08f, -0.3f);
        foreach (SpriteRenderer l in leaves) if (l != null) Destroy(l.gameObject);
        if (stemSr != null) Destroy(stemSr.gameObject);
        if (mound != null) Destroy(mound.gameObject);
        if (bud != null) Destroy(bud.gameObject);
        if (budGlow != null) Destroy(budGlow.gameObject);
    }

    IEnumerator PetalFall(SpriteRenderer p, Vector3 from, Vector3 dir)
    {
        float native = p.sprite.bounds.size.x;
        for (float t = 0f; t < 0.9f && p != null; t += Time.deltaTime)
        {
            float k = t / 0.9f;
            p.transform.position = from + dir * (0.5f * k) + Vector3.up * (0.3f * Mathf.Sin(k * Mathf.PI) - 0.5f * k * k) + new Vector3(Mathf.Sin(k * 12f) * 0.05f, 0f, 0f);
            p.transform.rotation = Quaternion.Euler(0f, 0f, k * 240f);
            p.transform.localScale = new Vector3(0.12f / native, 0.07f / native, 1f);
            p.color = SkillFx.A(petal, 1f - k * k);
            yield return null;
        }
        if (p != null) Destroy(p.gameObject);
    }

    // 金緑の光がらせんで相手（結晶）へ。Lv3 は青い粒も
    IEnumerator Spiral(Vector3 from, Component target, bool blue)
    {
        List<SpriteRenderer> motes = new List<SpriteRenderer>();
        for (int i = 0; i < 6; i++) motes.Add(SkillFx.Make("GraceMote", SkillFx.Glow, from, 0.12f, i < 4 || !blue ? Color.Lerp(color, new Color(1f, 0.95f, 0.5f), 0.5f) : new Color(0.45f, 0.75f, 1f), "Effect", 13));
        for (float t = 0f; t < 0.5f; t += Time.deltaTime)
        {
            float k = t / 0.5f;
            Vector3 to = target != null ? SkillEffects.PosOf(target) + Vector3.up * 0.3f : from;
            for (int i = 0; i < motes.Count; i++)
            {
                if (motes[i] == null) continue;
                float a = k * 12f + i * 1.05f;
                float r = 0.35f * (1f - k);
                motes[i].transform.position = Vector3.Lerp(from, to, k) + new Vector3(Mathf.Cos(a) * r, Mathf.Sin(a) * r * 0.6f, 0f);
            }
            yield return null;
        }
        foreach (SpriteRenderer m in motes) if (m != null) Destroy(m.gameObject);
    }

    IEnumerator ClearMood(object key, float d) { yield return new WaitForSeconds(d); if (PlayerSlimeVisual.Current != null) PlayerSlimeVisual.Current.ClearMood(key); }

    // Lv5 残り香：花びらが結晶の周りを漂い、毎秒回復
    IEnumerator Linger(PlayerController p, float d, float rate)
    {
        List<SpriteRenderer> petals = new List<SpriteRenderer>();
        for (int i = 0; i < 5; i++) petals.Add(SkillFx.Make("LingerPetal", SkillFx.Glow, CasterPosition, 0.1f, petal, "Effect", 12));
        float tick = 0f;
        for (float t = 0f; t < d && p != null; t += Time.deltaTime)
        {
            tick += Time.deltaTime;
            if (tick >= 0.5f) { tick -= 0.5f; SkillEffects.Heal(caster, p, p.MaxHP * rate * 0.5f); }
            for (int i = 0; i < petals.Count; i++)
            {
                SpriteRenderer s = petals[i];
                if (s == null) continue;
                float a = t * 1.5f + i * 1.26f;
                s.transform.position = CasterPosition + new Vector3(Mathf.Cos(a) * 0.7f, 0.3f + Mathf.Sin(a * 1.3f) * 0.35f, 0f);
                s.transform.rotation = Quaternion.Euler(0f, 0f, t * 90f + i * 40f);
                float native = s.sprite.bounds.size.x;
                s.transform.localScale = new Vector3(0.12f / native, 0.07f / native, 1f);
                s.color = SkillFx.A(petal, t > d - 0.5f ? (d - t) / 0.5f : 1f);
            }
            yield return null;
        }
        foreach (SpriteRenderer s in petals) if (s != null) Destroy(s.gameObject);
    }

    protected override void OnDestroy()
    {
        if (grace != null) Destroy(grace.gameObject);
        base.OnDestroy();
    }

    public override void Describe(List<(string label, string value)> o, SkillLevelData lv, int level)
    {
        int i = I(level);
        o.Add(("咲くまで", Sec(bloom)));
        o.Add(("咲いた時の回復", "最大HPの" + Pct(Heal[i])));
        if (level >= 3) o.Add(("Lv3", $"咲いた時に MP も {bloomMP:0} 戻る"));
        if (level >= 5) o.Add(("残り香", $"咲いた後{Sec(lingerSeconds)}、毎秒{Pct(lingerPerSecond)}回復"));
    }

    public override bool Preview(SkillLevelData lv, int level, float maxHP, out Outcome o)
    {
        o = Neutral;
        int i = I(level);
        o.heal = maxHP * (Heal[i] + (level >= 5 ? lingerPerSecond * lingerSeconds : 0f));
        o.mp = level >= 3 ? bloomMP / Mathf.Max(1f, 100f) : 0f;
        o.duration = bloom;
        return true;
    }
}
