using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// ★ 朝露の祈り（樹の巫女。2026-10-29 作り替え。2026-11-14 作り直し：docs/CHAPTER2_SKILL_REDESIGN.md §6）ドラッグ・型A「内と外を分ける結界」
//   役：場を分ける。ドラッグで半径を選ぶ（結晶から指まで。1.0〜2.3）。
//   内側の敵：縮む壁に押されて武器の輪（1.3）まで寄せられ、すくむ（0.95 より内には入れない）。外側の敵：広がる壁に押しのけられて半径＋1.5 まで遠ざかり（画面の端で止める）、遅くなる。
//   選んだ半径の所に壁がしばらく残り、内と外を行き来できない。ボス格はすくみ・遅さが半分。CT は壁が消えてから。シールド・軽減は外した
//   Lv：内側のすくみ 0.8/0.9/0.9/1.0/1.0、外側の遅さ 0.6 倍・3/3/4/4/4 秒、壁 3/3/4/4/5 秒、MP 40〜34、CT 24〜23。Lv5 動く壁に押された敵に小さなダメージ（狼の HP の 2 割）。コスト 14
//   演出：半径を選ぶ水色の円（内の敵は青く、外は白く光る）→ 頭上から朝露の光 → 選んだ円まで水色の祈りの魔法陣 → 露が立ちのぼって腰ほどの水の膜の壁 → 内へ 1 枚がはがれて縮み掃き寄せ、外へ 1 枚が広がって押しのける → 壁が残ってゆらぐ（触れると波紋）→ 霧になって晴れる
//   敵（樹の巫女・魔法陣あり）：両手を掲げて祈る（1.0 秒）。プレイヤーの周り（半径 1.8）の地面に水色の円 → 縮む壁が立ち、回っている武器が結晶のそばへ寄せられて 1.0 秒止まる（内側だけ）
public class DewSanctuarySkill : DragSkillBase
{
    public override SkillChannel Channels => SkillChannel.Cast | SkillChannel.Status | SkillChannel.Range | SkillChannel.Duration | (currentLevel >= 5 ? SkillChannel.Damage : SkillChannel.None);
    protected override bool StunCancelsWindup => true;

    protected override SkillCastFx.Motif CastMotif => SkillCastFx.Motif.Holy;
    protected override float PlayerChargeTime => 0.4f;
    protected override EnemyPartsVisual.SkillPose EnemyPose => EnemyPartsVisual.SkillPose.Raise;
    protected override float DefaultEnemyWindup => 1.0f;
    protected override MagicCircleTextures.Style? CastCircle => MagicCircleTextures.Style.Holy;
    protected override Color SkillColor => color;
    public override bool PlayerUsesRange => false;
    public override bool PlayerUsesDuration => false;

    [Header("=== 朝露の祈り ===")]
    [Tooltip("選べる半径の下限と上限")]
    public float minRadius = 1.0f;
    public float maxRadius = 2.3f;
    [Tooltip("内側の敵を寄せる先（武器の輪）と、それより内に入れない距離")]
    public float gatherTo = 1.3f;
    public float innerLimit = 0.95f;
    [Tooltip("外側の敵を遠ざける量（半径に足す）")]
    public float pushOut = 1.5f;
    [Tooltip("敵（巫女）：円の半径と武器が止まる秒")]
    public float enemyRadius = 1.8f;
    public float enemyWeaponStop = 1.0f;
    public Color color = new Color(0.55f, 0.9f, 1f, 0.85f);
    // 以前の値（Prefab に残っていても使わない）
    [HideInInspector] public float radius = 3.2f;
    [HideInInspector] public float duration = 5f;
    [HideInInspector] public float damageTaken = 0.7f;
    [HideInInspector] public float shieldRatio = 0.5f;
    [HideInInspector] public float enemyCastMargin = 1.5f;

    static readonly float[] StunSec = { 0.8f, 0.9f, 0.9f, 1.0f, 1.0f };
    static readonly float[] SlowSec = { 3f, 3f, 4f, 4f, 4f };
    static readonly float[] Wall = { 3f, 3f, 4f, 4f, 5f };
    const float SlowMul = 0.6f;
    static int I(int level) => Mathf.Clamp(level, 1, 5) - 1;

    float chosen = 1.6f;
    bool dragging;
    readonly List<EnemyController> tinted = new List<EnemyController>();

    public override void CollectHighlights(List<Component> into) { }   // 内外の色分けで見せる

    protected override bool AIWantsToCast() => CasterAlive && NearestOpponent(enemyRadius + 2f) != null;

    // ━━━ ドラッグ：半径を選ぶ ━━━
    float RadiusFromScreen(Vector2 screenPos)
    {
        Camera cam = Camera.main;
        if (cam == null) return chosen;
        Vector3 w = cam.ScreenToWorldPoint(new Vector3(screenPos.x, screenPos.y, Mathf.Abs(cam.transform.position.z)));
        w.z = 0f;
        return Mathf.Clamp(Vector2.Distance(w, CasterPosition), minRadius, maxRadius);
    }
    protected override void OnDragStarted(Vector2 screenPos) { dragging = true; chosen = RadiusFromScreen(screenPos); ShowRing(); }
    protected override void OnDragging(Vector2 currentPos) { chosen = RadiusFromScreen(currentPos); ShowRing(); }
    protected override void OnDragEnded(Vector2 direction) { dragging = false; ClearTint(); AimPreview.Hide(); }
    protected override void OnDragCancelled() { dragging = false; ClearTint(); AimPreview.Hide(); }
    // ★ 2026-11-15 同じスキルを重ねて装備した時、待ち時間の間は重ねた方が動く。選んだ広さも写す（写さないと前の広さで出る）
    protected override void CopyAimFrom(SkillBase other)
    {
        base.CopyAimFrom(other);
        if (other is DewSanctuarySkill d) chosen = d.chosen;
    }
    public override void ShowAimPreview(bool on) { if (!on) { ClearTint(); base.ShowAimPreview(false); } }
    public override void UpdateAimPreview(Vector2 screenDirection) { }

    void ShowRing()
    {
        if (!CasterAlive) return;
        AimPreview.ShowCircle(CasterTransform, chosen);
        // 円の内側の敵はうっすら青く、外側はうっすら白く
        foreach (EnemyController e in tinted) if (e != null) { EnemyVisualController v = e.GetComponent<EnemyVisualController>(); if (v != null) v.SetSkillOutline(null); }
        tinted.Clear();
        foreach (EnemyController e in EnemyController.Active)
        {
            if (e == null || e.IsDeadNow || !SkillEffects.OnScreen(e.transform.position, 0.05f)) continue;
            EnemyVisualController v = e.GetComponent<EnemyVisualController>();
            if (v == null) continue;
            bool inside = Vector2.Distance(e.transform.position, CasterPosition) <= chosen;
            v.SetSkillOutline(inside ? new Color(0.45f, 0.7f, 1f, 1f) : new Color(1f, 1f, 1f, 0.9f), 0.25f);
            tinted.Add(e);
        }
    }
    void ClearTint()
    {
        foreach (EnemyController e in tinted) if (e != null) { EnemyVisualController v = e.GetComponent<EnemyVisualController>(); if (v != null) v.SetSkillOutline(null); }
        tinted.Clear();
    }

    // ─── ため：頭上から朝露の光が降りる（Motif.Holy の柱）。敵はプレイヤーの周りの地面に円 ───
    SkillRangeMark enemyMark;
    protected override SkillCastFx.Charge BeginChargeFx(float duration)
    {
        SkillCastFx.Charge c = base.BeginChargeFx(duration);
        if (IsEnemyCast)
        {
            Transform t = NearestOpponent();
            if (t != null) enemyMark = SkillFx.GroundRing(t.position, enemyRadius, SkillFx.A(color, 0.9f), duration + 0.4f, t);
        }
        return c;
    }
    protected override void OnChargeCancelled() { if (enemyMark != null) enemyMark.Close(); }

    protected override void OnActivate()
    {
        if (IsEnemyCast) { StartCoroutine(EnemyWall()); return; }
        int i = I(currentLevel);
        float wall = Wall[i] * Engrave.DurationMul;
        SkillLevelData lv = LevelData;
        float dmg = currentLevel >= 5 && lv != null ? CalculateDamage(lv) : 0f;
        HoldCooldown(1.1f + wall);
        StartCoroutine(Sanctuary(CasterPosition, chosen, StunSec[i], SlowSec[i], wall, dmg));
    }

    // 膜の壁：輪（縁）＋ 薄い中身。高さは腰ほど（縁の輪を少し上にも重ねる）
    class Membrane
    {
        public SpriteRenderer ring, top, fill;
        public void Set(Vector3 c, float r, float alpha, Color color)
        {
            if (ring == null) return;
            ring.transform.position = c; top.transform.position = c + Vector3.up * 0.45f; fill.transform.position = c + Vector3.up * 0.2f;
            SkillFx.SetDiameter(ring, r * 2f); SkillFx.SetDiameter(top, r * 2f); SkillFx.SetDiameter(fill, r * 2f);
            ring.color = SkillFx.A(color, 0.85f * alpha); top.color = SkillFx.A(Color.Lerp(color, Color.white, 0.4f), 0.5f * alpha); fill.color = SkillFx.A(color, 0.12f * alpha);
        }
        public void Destroy() { if (ring != null) Object.Destroy(ring.gameObject); if (top != null) Object.Destroy(top.gameObject); if (fill != null) Object.Destroy(fill.gameObject); }
    }
    Membrane MakeMembrane(Vector3 c, float r, Color color)
    {
        Membrane m = new Membrane
        {
            ring = SkillFx.Make("DewWall", SkillFx.Ring, c, r * 2f, SkillFx.A(color, 0f), "Effect", 6),
            top = SkillFx.Make("DewWallTop", SkillFx.Ring, c, r * 2f, SkillFx.A(color, 0f), "Effect", 7),
            fill = SkillFx.Make("DewWallFill", SkillFx.Glow, c, r * 2f, SkillFx.A(color, 0f), "Effect", 5),
        };
        return m;
    }

    IEnumerator Sanctuary(Vector3 center, float r, float stun, float slowSec, float wall, float dmg)
    {
        // 足元から選んだ円まで祈りの魔法陣が開く
        MagicCircleFx circle = MagicCircleFx.Spawn(center, r * 2f, SkillFx.A(color, 0.75f), MagicCircleTextures.Style.Holy, 1.1f + wall + 0.5f, null, "Shadow", 2, 0.4f);
        yield return new WaitForSeconds(0.1f);
        // 0.4〜0.6：円の所に露のしずくが立ちのぼって水の膜の壁
        Membrane standing = MakeMembrane(center, r, color);
        for (float t = 0f; t < 0.2f; t += Time.deltaTime)
        {
            float k = t / 0.2f;
            standing.Set(center, r, k, color);
            for (int i = 0; i < 3; i++)
            {
                float a = Random.Range(0f, Mathf.PI * 2f);
                SkillParticles.Burst(center + new Vector3(Mathf.Cos(a) * r, Mathf.Sin(a) * r, 0f), Color.Lerp(color, Color.white, 0.5f), 1, 0.4f, 0.4f, 0.07f, -1f);
            }
            yield return null;
        }
        // 0.6〜1.1：内へ 1 枚がはがれて縮み、外へ 1 枚が広がる
        Membrane inner = MakeMembrane(center, r, color), outer = MakeMembrane(center, r, color);
        HashSet<Component> pushed = new HashSet<Component>();
        float outerEnd = r + pushOut;
        for (float t = 0f; t < 0.5f; t += Time.deltaTime)
        {
            float k = t / 0.5f;
            float ri = Mathf.Lerp(r, gatherTo, k);
            float ro = Mathf.Lerp(r, outerEnd, k);
            inner.Set(center, ri, 1f - k * 0.5f, color);
            outer.Set(center, ro, 0.7f - k * 0.6f, color);
            standing.Set(center, r, 0.8f, color);
            foreach (Component c in SkillEffects.OpponentsIn(caster, center, outerEnd + 0.5f))
            {
                if (!(c is EnemyController e) || e.IsDeadNow) continue;
                Vector3 p = e.transform.position;
                float d = Vector2.Distance(center, p);
                Vector3 dir = d > 0.01f ? (p - center).normalized : Vector3.up;
                if (d <= r && !insideSet.Contains(c) && !outsideSet.Contains(c)) insideSet.Add(c);
                else if (d > r && !insideSet.Contains(c) && !outsideSet.Contains(c)) outsideSet.Add(c);
                if (insideSet.Contains(c) && d > ri) { e.transform.position = center + dir * Mathf.Max(ri, innerLimit); Touch(c, dmg, pushed); }
                else if (outsideSet.Contains(c) && d < ro)
                {
                    Vector3 np = center + dir * ro;
                    if (SkillEffects.OnScreen(np, -0.02f)) e.transform.position = np;
                    Touch(c, dmg, pushed);
                }
            }
            yield return null;
        }
        // 内の壁は武器の輪で止まって弾け、寄せられた敵の頭に星。外の壁は霧になって消える
        inner.Destroy(); outer.Destroy();
        SkillFx.Burst(center, gatherTo * 2f, gatherTo * 2.6f, SkillFx.A(Color.white, 0.7f), 0.3f, null, "Effect", 8);
        SkillParticles.Burst(center, color, 24, 3f, 0.5f, 0.1f);
        for (int i = 0; i < 8; i++)
        {
            float a = i * 45f * Mathf.Deg2Rad;
            SkillFx.Burst(center + new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f) * outerEnd, 0.3f, 1.2f, SkillFx.A(Color.Lerp(color, Color.white, 0.6f), 0.35f), 0.6f, SkillFx.Glow, "Effect", 5);
        }
        foreach (Component c in insideSet) if (c != null) { SkillEffects.Stun(caster, c, stun); }
        foreach (Component c in outsideSet) if (c != null) { SkillEffects.Slow(caster, c, SlowMul, slowSec); StartCoroutine(Drip(c, slowSec)); }
        insideSet.Clear(); outsideSet.Clear();

        // 壁が残る：行き来できない。触れると波紋。最後の 1 秒は薄くゆらぐ
        float end = Time.time + wall;
        while (Time.time < end)
        {
            float left = end - Time.time;
            float a = left < 1f ? Mathf.Lerp(0.3f, 0.8f, left) * (0.8f + 0.2f * Mathf.Sin(Time.time * 12f)) : 0.75f + 0.1f * Mathf.Sin(Time.time * 4f);
            standing.Set(center, r * (1f + 0.01f * Mathf.Sin(Time.time * 5f)), a, color);
            foreach (Component c in SkillEffects.OpponentsIn(caster, center, r + 1.2f))
            {
                if (!(c is EnemyController e) || e.IsDeadNow) continue;
                Vector3 p = e.transform.position;
                float d = Vector2.Distance(center, p);
                Vector3 dir = d > 0.01f ? (p - center).normalized : Vector3.up;
                // 内側の敵が壁に触れる → 内に戻す／外側の敵が壁に触れる → 外に戻す
                if (d > r - 0.15f && d < r) { e.transform.position = center + dir * (r - 0.18f); Ripple(center + dir * r); }
                else if (d >= r && d < r + 0.15f) { e.transform.position = center + dir * (r + 0.18f); Ripple(center + dir * r); }
            }
            yield return null;
        }
        // 霧になって晴れる
        for (int i = 0; i < 10; i++)
        {
            float ang = i * 36f * Mathf.Deg2Rad;
            SkillFx.Burst(center + new Vector3(Mathf.Cos(ang), Mathf.Sin(ang), 0f) * r, 0.4f, 1.4f, SkillFx.A(Color.Lerp(color, Color.white, 0.6f), 0.3f), 0.6f, SkillFx.Glow, "Effect", 5);
        }
        standing.Destroy();
        if (circle != null) circle.Close();
    }
    readonly HashSet<Component> insideSet = new HashSet<Component>(), outsideSet = new HashSet<Component>();
    float lastRipple;

    void Touch(Component c, float dmg, HashSet<Component> pushed)
    {
        if (!pushed.Add(c)) return;
        if (dmg > 0f) SkillEffects.Damage(caster, c, dmg);
        SkillParticles.Burst(SkillEffects.PosOf(c) + Vector3.up * 0.3f, color, 6, 1.5f, 0.4f, 0.08f, -0.3f);
    }
    void Ripple(Vector3 at)
    {
        if (Time.time - lastRipple < 0.08f) return;
        lastRipple = Time.time;
        SkillFx.Burst(at, 0.2f, 0.9f, SkillFx.A(Color.white, 0.6f), 0.3f, null, "Effect", 8);
    }
    // 押された敵の体から青いしずくがしたたる（遅い間）
    IEnumerator Drip(Component c, float d)
    {
        for (float t = 0f; t < d && c != null; t += 0.25f)
        {
            SkillParticles.Burst(SkillEffects.PosOf(c) + new Vector3(Random.Range(-0.2f, 0.2f), 0.4f, 0f), color, 1, 0.2f, 0.5f, 0.07f, 0.8f);
            yield return new WaitForSeconds(0.25f);
        }
    }

    // ─── 敵（樹の巫女）：縮む壁が立ち、回っている武器が結晶のそばへ寄せられて止まる ───
    IEnumerator EnemyWall()
    {
        if (enemyMark != null) { enemyMark.Close(); enemyMark = null; }
        Transform t = NearestOpponent();
        if (t == null) yield break;
        Vector3 center = t.position;
        MagicCircleFx circle = MagicCircleFx.Spawn(center, enemyRadius * 2f, SkillFx.A(color, 0.75f), MagicCircleTextures.Style.Holy, 1.6f, null, "Shadow", 2, 0.3f);
        Membrane m = MakeMembrane(center, enemyRadius, color);
        for (float k = 0f; k < 1f; k += Time.deltaTime / 0.5f)
        {
            float r = Mathf.Lerp(enemyRadius, 0.5f, k);
            m.Set(center, r, 1f - k * 0.4f, color);
            yield return null;
        }
        m.Destroy();
        SkillFx.Burst(center, 0.8f, 1.6f, SkillFx.A(Color.white, 0.7f), 0.3f, null, "Effect", 8);
        if (WeaponSlotManager.Instance != null)
            foreach (WeaponBase w in WeaponSlotManager.Instance.ActiveWeapons)
                if (w != null && w.gameObject.activeInHierarchy) { w.Hinder(0.05f, enemyWeaponStop); SkillFx.Beam(w.transform.position, center + Vector3.up * 0.2f, SkillFx.A(color, 0.6f), 0.3f, 0.12f); }
        yield return new WaitForSeconds(enemyWeaponStop);
        if (circle != null) circle.Close();
    }

    public override void Describe(List<(string label, string value)> o, SkillLevelData lv, int level)
    {
        int i = I(level);
        o.Add(("半径", $"ドラッグで選ぶ（{minRadius:0.#}〜{maxRadius:0.#}）"));
        o.Add(("内側の敵", $"武器の輪（{gatherTo:0.#}）まで寄せて{Sec(StunSec[i])}すくむ"));
        o.Add(("外側の敵", $"半径＋{pushOut:0.#}まで遠ざけて速さ{Mul(SlowMul)}・{Sec(SlowSec[i])}"));
        o.Add(("壁が残る", $"{Sec(Wall[i])}（行き来できない。ボス格はすくみ・遅さ半分）"));
        if (level >= 5) o.Add(("Lv5", "動く壁に押された敵に小さなダメージ"));
        o.Add(("CT", "壁が消えてから"));
    }
}
