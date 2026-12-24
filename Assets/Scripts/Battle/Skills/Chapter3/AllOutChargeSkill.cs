using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
// ★ 3章：総掛かりの号令（ドワーフの王）　2026-11-16 作り直し（docs/CHAPTER3_SKILL_REDESIGN.md §11）
//   プレイヤー（手動）：装備している武器が全部（守りの武器も）、射程・攻撃の間隔に関係なく 1 回ずつ攻撃する。分身の幻影も加わる
//     狙いを散らす：近い敵から順に外へ、1 体につき武器 2 本まで。余った武器は中ボス・ボスへ（居なければ HP がいちばん多い敵へ）
//     近接：金の写しが飛んでいって斬る（本物は軌道に残る）　遠距離：金の彗星を撃つ
//     Lv2 ×1.15・Lv4 ×1.3　Lv3 突き抜け（近接は斬り抜けた道の敵にも半分・遠距離は貫通 +1）　Lv5 もう 1 回（狙いは選び直す）
//     演出：構え（溜め 0.6 秒）→ 角笛 0.7 秒 → 布陣 0.6 秒 → 静寂 0.3 秒（ここだけ時間がゆっくり）→ 突撃 → 勝鬨 0.8 秒。CT は終わってから
//   王（敵）：角笛の溜め（約 1.8 秒）の間、半径 7 の仲間に印が付き、仲間の武器からプレイヤーへ金の線が伸びて太くなる。
//     印の付いた仲間を倒すと、その線は切れる。王がすくむと取りやめ（角笛が砕け、線が全部切れる）。
//     放つと、仲間の武器が 1 つずつ金の筋になって届き、最後に王の斧が大きな弧で叩く（距離に関係なく 1 回ずつ。武器では防げない）。
//     使った後、0.6 秒の勝鬨（反撃の隙）。王の番は 1 回だけ。玉座に座っている間は使わない
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
public class AllOutChargeSkill : SkillBase
{
    public override void CollectHighlights(List<Component> into)
    {
        AddPlayerWeapons(into);   // 全部の武器がいっせいに攻撃する
    }

    public override SkillChannel Channels => SkillChannel.Cast | SkillChannel.Damage;
    protected override MagicCircleTextures.Style? CastCircle => MagicCircleTextures.Style.Hex;
    protected override EnemyPartsVisual.SkillPose EnemyPose => EnemyPartsVisual.SkillPose.Command;   // ★ 2026-12-23 胸の前に立てて → 振り下ろして叫ぶ
    protected override float PlayerChargeTime => 0.6f;
    protected override float DefaultEnemyWindup => 1.3f;   // × EnemyWindupMul 1.7 ≒ 2.2 秒
    protected override bool StunCancelsWindup => true;
    protected override Color SkillColor => color;

    [Tooltip("王が使う時、号令が届く仲間の距離")]
    public float allyRadius = 7f;
    [Tooltip("1 つずつ攻撃する間（秒）")]
    public float stagger = 0.05f;
    public Color color = new Color(1f, 0.8f, 0.3f, 0.95f);

    // レベルごとの値（Lv1〜5）
    static readonly float[] Power = { 1f, 1.15f, 1.15f, 1.3f, 1.3f };
    static readonly int[] Rounds = { 1, 1, 1, 1, 2 };
    const int PerEnemy = 2;        // 1 体につき武器 2 本まで
    const int MaxWarriors = 6;
    const float HornTime = 0.7f, FormTime = 0.6f, SilenceTime = 0.3f, CheerTime = 0.8f, AgainTime = 0.6f;
    const float EnemyCheer = 0.6f;
    static int I(int level) => Mathf.Clamp(level, 1, 5) - 1;

    static readonly Color Dust = new Color(0.82f, 0.78f, 0.68f, 0.7f);
    static AllOutChargeSkill current;                                   // 今、号令をかけているプレイヤーのスキル（彗星の当たりを受ける）
    static readonly List<WeaponProjectile> comets = new List<WeaponProjectile>();

    Coroutine routine;
    readonly object moodKey = new object(), dimKey = new object(), slowKey = new object();
    MagicCircleFx circle;
    readonly List<SpriteRenderer> rings = new List<SpriteRenderer>();   // 3 重の文字の輪（互い違いに回る）
    Transform emblem, horn;
    readonly List<SpriteRenderer> ghosts = new List<SpriteRenderer>();
    readonly List<Transform> warriors = new List<Transform>();
    int flying;
    float lastStop = -1f;
    bool finished;

    Component Self => caster is EnemySkillCaster ec ? (Component)ec.Enemy : caster is PlayerSkillCaster pc ? pc.Player : null;

    protected override bool AIWantsToCast() =>
        routine == null && NearestOpponent(9f) != null && !(Self is EnemyController e && KingThroneSkill.IsSeated(e));

    // ─── 予告 ───
    protected override SkillCastFx.Charge BeginChargeFx(float duration)
    {
        if (routine != null) StopCoroutine(routine);
        routine = StartCoroutine(IsEnemyCast ? EnemyWindupRoutine(duration) : PlayerStance(duration));
        return base.BeginChargeFx(duration);
    }

    protected override void OnChargeCancelled()
    {
        if (routine != null) { StopCoroutine(routine); routine = null; }
        if (IsEnemyCast) EnemyBroken();
        else ClearPlayerLook(false);
    }

    protected override void OnActivate()
    {
        if (routine != null) StopCoroutine(routine);
        if (IsEnemyCast) routine = StartCoroutine(EnemyAssault());
        else
        {
            HoldCooldown(HornTime + FormTime + SilenceTime + CheerTime + 3f + (Rounds[I(currentLevel)] > 1 ? AgainTime + 2f : 0f));   // 終わった時に EndEffectNow で切り上げる（ここから CT）
            routine = StartCoroutine(PlayerCommand());
        }
    }

    // ━━━ プレイヤー ━━━
    // ① 構え（溜めの間）：画面が少し暗くなり、結晶が浮き、魂の火が金色に。足元に斧の紋章の魔法陣（半径 3）と 3 重の文字の輪。低い太鼓
    IEnumerator PlayerStance(float duration)
    {
        Vector3 p = CasterPosition;
        ScreenDim.Request(dimKey, Color.black, 0.35f);
        PlayerSlimeVisual crystal = PlayerSlimeVisual.Current;
        if (crystal != null) crystal.SetMood(moodKey, new PlayerSlimeVisual.Mood { spinMul = 0.4f, flame = color });
        circle = MagicCircleFx.Spawn(p, 6f, SkillFx.A(color, 0.85f), MagicCircleTextures.Style.Hex, 30f, CasterTransform, unfold: 0.35f);
        BuildRings(CasterTransform);
        BuildEmblem(CasterTransform);
        SkillParticles.Gather(p + Vector3.up * 0.3f, color, 2.6f, duration, CasterTransform);
        float t = 0f, nextDrum = 0f;
        while (t < duration)
        {
            t += Time.deltaTime;
            if (t >= nextDrum) { nextDrum += 0.3f; Drum(0.45f); }
            if (crystal != null) crystal.Lift = 0.12f * Mathf.Clamp01(t / duration);
            ShowRings(Mathf.Clamp01(t / (duration * 0.6f)));
            yield return null;
        }
    }

    void BuildRings(Transform follow)
    {
        ClearRings();
        Sprite s = MagicCircleTextures.Get(MagicCircleTextures.Style.Rune, MagicCircleTextures.Layer.Outer);
        for (int i = 0; i < 3; i++)
        {
            SpriteRenderer r = SkillFx.Make("AllOutRing", s, follow.position, 3.2f + i * 1.5f, SkillFx.A(color, 0f), "Shadow", 3, follow);
            rings.Add(r);
        }
    }
    void ShowRings(float alpha)
    {
        for (int i = 0; i < rings.Count; i++)
        {
            if (rings[i] == null) continue;
            rings[i].color = SkillFx.A(color, alpha * (0.75f - i * 0.15f));
            rings[i].transform.Rotate(0f, 0f, (i % 2 == 0 ? 50f : -38f) * Time.deltaTime);
        }
    }
    void ClearRings()
    {
        foreach (SpriteRenderer r in rings) if (r != null) Destroy(r.gameObject);
        rings.Clear();
    }

    // 斧の紋章（柄と左右の刃。コードで組む）
    void BuildEmblem(Transform follow)
    {
        if (emblem != null) Destroy(emblem.gameObject);
        emblem = new GameObject("AllOutEmblem").transform;
        emblem.SetParent(follow, false);
        emblem.localPosition = Vector3.zero;
        Color c = SkillFx.A(color, 0.8f);
        Bar(emblem, new Vector3(0f, 0f, 0f), 0.12f, 1.5f, 0f, c);
        Bar(emblem, new Vector3(-0.3f, 0.42f, 0f), 0.5f, 0.5f, 45f, c);
        Bar(emblem, new Vector3(0.3f, 0.42f, 0f), 0.5f, 0.5f, 45f, c);
        Bar(emblem, new Vector3(0f, 0.42f, 0f), 0.75f, 0.16f, 0f, SkillFx.A(Color.white, 0.6f));
    }
    static SpriteRenderer Bar(Transform parent, Vector3 local, float w, float h, float angle, Color c, string layer = "Shadow", int order = 4)
    {
        SpriteRenderer sr = SkillFx.Make("Bar", SkillFx.Square, parent.position, 1f, c, layer, order, parent);
        Vector2 size = sr.sprite != null ? (Vector2)sr.sprite.bounds.size : Vector2.one;
        sr.transform.localPosition = local;
        sr.transform.localRotation = Quaternion.Euler(0f, 0f, angle);
        sr.transform.localScale = new Vector3(w / Mathf.Max(0.001f, size.x), h / Mathf.Max(0.001f, size.y), 1f);
        return sr;
    }

    // 光の角笛（金の光の玉を弧に並べる。口が大きい）
    Transform BuildHorn(Vector3 pos, Transform follow, float scale)
    {
        Transform h = new GameObject("AllOutHorn").transform;
        h.position = pos;
        if (follow != null) h.SetParent(follow, true);
        for (int i = 0; i < 6; i++)
        {
            float k = i / 5f;
            float ang = Mathf.Lerp(200f, 330f, k) * Mathf.Deg2Rad;
            Vector3 local = new Vector3(Mathf.Cos(ang) * 0.42f, Mathf.Sin(ang) * 0.42f + 0.42f, 0f) * scale;
            SpriteRenderer g = SkillFx.Make("HornPart", SkillFx.Glow, pos, (0.14f + 0.3f * k) * scale, SkillFx.A(Color.Lerp(Color.white, color, 0.6f), 0.9f), "Effect", 30, h);
            g.transform.localPosition = local;
        }
        SpriteRenderer mouth = SkillFx.Make("HornMouth", SkillFx.Ring, pos, 0.5f * scale, SkillFx.A(color, 0.9f), "Effect", 31, h);
        mouth.transform.localPosition = new Vector3(Mathf.Cos(330f * Mathf.Deg2Rad) * 0.42f + 0.08f, Mathf.Sin(330f * Mathf.Deg2Rad) * 0.42f + 0.42f, 0f) * scale;
        return h;
    }

    // 角笛が鳴る：金の波紋が画面いっぱいに広がり、土ぼこりが舞い、画面が細かく揺れる
    void Blow(Vector3 from, float volume, bool longHorn)
    {
        if (longHorn) Sound.PlayFirst("allout_horn", Sound.BossAppear, volume);
        else Sound.PlayFirst("allout_horn_short", Sound.Release, volume);
        StartCoroutine(Ripples(from, longHorn ? 3 : 2));
        CameraShake.Shake(0.04f, longHorn ? HornTime : 0.3f);
        for (int i = 0; i < 4; i++)
            SkillParticles.Burst(from + new Vector3(Random.Range(-3f, 3f), Random.Range(-0.6f, 0.2f), 0f), Dust, 5, 1.2f, 0.7f, 0.14f, -0.2f);
    }
    IEnumerator Ripples(Vector3 from, int count)
    {
        for (int i = 0; i < count; i++)
        {
            SkillFx.Burst(from, 0.6f, 16f, SkillFx.A(color, 0.55f), 0.7f, SkillFx.Ring, "Effect", 8);
            yield return new WaitForSeconds(0.18f);
        }
    }
    void Drum(float volume) => Sound.PlayFirst("allout_drum", Sound.Block, volume, null, 0.05f);

    // 攻撃に加わる武器：装備している全部（守りの武器も）＋ 分身の幻影（分身の剣・突進の途中の幻影は入れない）
    List<WeaponBase> Army()
    {
        List<WeaponBase> list = new List<WeaponBase>();
        WeaponSlotManager slots = WeaponSlotManager.Instance;
        if (slots != null) foreach (WeaponBase w in slots.ActiveWeapons) if (w != null) list.Add(w);
        PlayerController pc = PlayerController.Current;
        if (pc != null)
            foreach (PhantomWeapon ph in pc.GetComponentsInChildren<PhantomWeapon>())
                if (ph != null && ph.IsSplitImage && !ph.Dashing && ph.Weapon != null && !list.Contains(ph.Weapon)) list.Add(ph.Weapon);
        return list;
    }

    static bool Alive(EnemyController e) => e != null && !e.IsDeadNow && !e.IsCharmed;

    // 狙いを散らす：近い敵から順に外へ、1 体につき 2 本まで。余りは中ボス・ボスへ（居なければ HP がいちばん多い敵へ）
    List<EnemyController> Assign(int count)
    {
        Vector3 center = CasterPosition;
        List<EnemyController> near = new List<EnemyController>();
        foreach (EnemyController e in EnemyController.Active) if (Alive(e)) near.Add(e);
        List<EnemyController> result = new List<EnemyController>();
        if (near.Count == 0) return result;
        near.Sort((a, b) => ((Vector2)(a.transform.position - center)).sqrMagnitude.CompareTo(((Vector2)(b.transform.position - center)).sqrMagnitude));
        List<EnemyController> big = new List<EnemyController>();
        EnemyController most = near[0];
        foreach (EnemyController e in near)
        {
            if (SkillEffects.IsElite(e)) big.Add(e);
            if (e.GetCurrentHP() > most.GetCurrentHP()) most = e;
        }
        int extra = 0;
        for (int i = 0; i < count; i++)
        {
            int slot = i / PerEnemy;
            if (slot < near.Count) result.Add(near[slot]);
            else if (big.Count > 0) result.Add(big[extra++ % big.Count]);
            else result.Add(most);
        }
        return result;
    }

    IEnumerator PlayerCommand()
    {
        current = this;
        finished = false;
        float mul = Power[I(currentLevel)];
        int rounds = Rounds[I(currentLevel)];
        PlayerSlimeVisual crystal = PlayerSlimeVisual.Current;
        Transform me = CasterTransform;

        // ② 角笛（0.7 秒）：金の粒が集まって光の角笛になり、長く鳴る
        Vector3 hornAt = CasterPosition + new Vector3(0f, 1.15f, 0f);
        SkillParticles.Gather(hornAt, color, 1.4f, 0.3f, me);
        horn = BuildHorn(hornAt, me, 1f);
        horn.localScale = Vector3.zero;
        Blow(CasterPosition, 0.9f, true);
        float t = 0f, nextDrum = 0f;
        while (t < HornTime)
        {
            t += Time.deltaTime;
            if (horn != null) horn.localScale = Vector3.one * Mathf.Clamp01(t / 0.25f) * (1f + 0.06f * Mathf.Sin(t * 40f));
            if (t >= nextDrum) { nextDrum += 0.25f; Drum(0.5f); }
            ShowRings(1f);
            yield return null;
        }

        for (int round = 0; round < rounds; round++)
        {
            if (!CasterAlive) break;
            List<WeaponBase> army = Army();
            List<EnemyController> aims = Assign(army.Count);
            if (army.Count == 0 || aims.Count == 0) break;   // 敵が居ない：号令だけ響いて終わる

            // ③ 布陣（0.6 秒）：武器が止まり、金の写しが浮いて狙いの方へ向く。狙われた敵に金の光の柱。光の戦士が立ち上がる
            float form = round == 0 ? FormTime : AgainTime;
            if (round > 0) Blow(CasterPosition, 0.8f, true);   // Lv5：角笛がもう一度
            WeaponBase.FreezePlayerWeapons(form + (round == 0 ? SilenceTime * 0.25f : 0f) + 0.05f);
            ClearGhosts();
            for (int i = 0; i < army.Count; i++) ghosts.Add(MakeGhost(army[i]));
            if (round == 0) RaiseWarriors(army);
            List<EnemyController> marked = new List<EnemyController>();
            foreach (EnemyController e in aims) if (!marked.Contains(e)) marked.Add(e);
            float pillarStep = form * 0.8f / Mathf.Max(1, marked.Count);
            int shown = 0;
            t = 0f; nextDrum = 0f;
            while (t < form)
            {
                t += Time.deltaTime;
                float k = Mathf.Clamp01(t / form);
                while (shown < marked.Count && t >= shown * pillarStep) Pillar(marked[shown++]);
                for (int i = 0; i < ghosts.Count; i++)
                {
                    SpriteRenderer g = ghosts[i];
                    if (g == null || army[i] == null) continue;
                    Vector3 basePos = army[i].transform.position + Vector3.up * 0.18f * k;
                    g.transform.position = basePos;
                    if (Alive(aims[i]))
                    {
                        Vector2 d = aims[i].transform.position - basePos;
                        float want = Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg - 90f;
                        g.transform.rotation = Quaternion.Slerp(g.transform.rotation, Quaternion.Euler(0f, 0f, want), Time.deltaTime * 14f);
                        if (Random.value < 0.25f) SkillFx.Beam(basePos, aims[i].transform.position, SkillFx.A(color, 0.22f), 0.08f, 0.03f);
                    }
                    g.color = SkillFx.A(Color.Lerp(Color.white, color, 0.7f), 0.9f * k);
                }
                RiseWarriors(k);
                if (t >= nextDrum) { nextDrum += Mathf.Lerp(0.2f, 0.09f, k); Drum(0.5f); }   // 太鼓が速くなる
                ShowRings(1f);
                yield return null;
            }

            // ④ 静寂（0.3 秒）：ここだけ時間がゆっくり。心臓の音が 1 回。切っ先が白く光る
            if (round == 0)
            {
                Sound.PlayFirst("allout_heart", Sound.EnemyWindup, 0.8f);
                SlowMotion.Request(slowKey, 0.25f);
                foreach (SpriteRenderer g in ghosts)
                    if (g != null) { g.color = Color.white; SkillFx.Burst(g.transform.position + g.transform.up * 0.3f, 0.1f, 0.5f, SkillFx.A(Color.white, 0.9f), 0.25f, SkillFx.Glow, "Effect", 42); }
                yield return new WaitForSecondsRealtime(SilenceTime);
                SlowMotion.Release(slowKey);
            }

            // ⑤ 突撃：短い角笛と鬨の声。0.05 秒おきに次々飛ぶ。最後の 1 撃（ボスが居ればボスへ）は大きく決める
            Blow(CasterPosition, 0.8f, false);
            Sound.PlayFirst("allout_cry", Sound.EnemySkill, 0.7f);
            bool lastRound = round == rounds - 1;
            int final = lastRound ? FinalIndex(army, aims) : -1;
            List<int> order = new List<int>();
            for (int i = 0; i < army.Count; i++) if (i != final) order.Add(i);
            if (final >= 0) order.Add(final);
            RunWarriors(aims);
            foreach (int i in order)
            {
                WeaponBase w = army[i];
                EnemyController target = aims[i];
                SpriteRenderer g = ghosts[i];
                ghosts[i] = null;
                if (w == null) { if (g != null) Destroy(g.gameObject); continue; }
                if (!Alive(target)) target = Fallback(w.transform.position);
                if (target == null) { if (g != null) Destroy(g.gameObject); continue; }
                bool last = i == final;
                if (w.IsMeleeWeapon) StartCoroutine(FlyStrike(w, g, target, mul, last));
                else
                {
                    if (g != null) { SkillFx.Burst(g.transform.position, 0.2f, 1f, SkillFx.A(color, 0.8f), 0.25f, SkillFx.Glow); Destroy(g.gameObject); }
                    w.AllOutFire(target.gameObject, mul, true, currentLevel >= 3 ? 1 : 0, last);
                }
                yield return new WaitForSeconds(stagger);
            }
            float wait = 0f;
            while (flying > 0 && wait < 1.5f) { wait += Time.deltaTime; ShowRings(1f); yield return null; }
            if (!lastRound) yield return new WaitForSeconds(0.15f);
        }

        // ⑥ 勝鬨（約 0.8 秒）：光の戦士が武器を掲げて金の雨になり、角笛が砕け、魔法陣が閉じ、魂の火が水色に戻る
        yield return new WaitForSeconds(0.15f);
        Sound.PlayFirst("allout_bell", Sound.Pickup, 0.6f);
        Cheer();
        if (horn != null) { SkillBreakFx.Shatter(horn.position, color, 1.2f); Destroy(horn.gameObject); horn = null; }
        if (circle != null) { circle.Flash(); circle.Close(); circle = null; }
        t = 0f;
        while (t < CheerTime)
        {
            t += Time.deltaTime;
            float k = Mathf.Clamp01(t / CheerTime);
            ShowRings(1f - k);
            if (crystal != null) crystal.Lift = 0.12f * (1f - k);
            if (emblem != null) emblem.localScale = Vector3.one * (1f - k);
            yield return null;
        }
        ClearPlayerLook(true);
        routine = null;
    }

    // 最後の 1 撃を任せる武器：中ボス・ボスを狙う近接 → 中ボス・ボスを狙う武器 → 最後の近接 → 最後の武器
    static int FinalIndex(List<WeaponBase> army, List<EnemyController> aims)
    {
        int eliteAny = -1, melee = -1, any = -1;
        for (int i = 0; i < army.Count; i++)
        {
            if (army[i] == null || !Alive(aims[i])) continue;
            bool elite = SkillEffects.IsElite(aims[i]);
            if (elite && army[i].IsMeleeWeapon) return i;
            if (elite && eliteAny < 0) eliteAny = i;
            if (army[i].IsMeleeWeapon) melee = i;
            any = i;
        }
        return eliteAny >= 0 ? eliteAny : melee >= 0 ? melee : any;
    }

    static EnemyController Fallback(Vector3 from)
    {
        EnemyController best = null;
        float bestD = float.MaxValue;
        foreach (EnemyController e in EnemyController.Active)
        {
            if (!Alive(e)) continue;
            float d = ((Vector2)(e.transform.position - from)).sqrMagnitude;
            if (d < bestD) { bestD = d; best = e; }
        }
        return best;
    }

    SpriteRenderer MakeGhost(WeaponBase w)
    {
        SpriteRenderer src = w != null ? w.GetComponent<SpriteRenderer>() : null;
        if (src == null && w != null) src = w.GetComponentInChildren<SpriteRenderer>();
        if (src == null || src.sprite == null) return null;
        SpriteRenderer g = new GameObject("AllOutGhost").AddComponent<SpriteRenderer>();
        g.sprite = src.sprite;
        g.flipX = src.flipX; g.flipY = src.flipY;
        RenderLayers.Set(g, "Effect");
        g.sortingOrder = 40;
        g.transform.position = src.transform.position;
        g.transform.rotation = src.transform.rotation;
        g.transform.localScale = src.transform.lossyScale;
        g.color = SkillFx.A(color, 0f);
        return g;
    }
    void ClearGhosts()
    {
        foreach (SpriteRenderer g in ghosts) if (g != null) Destroy(g.gameObject);
        ghosts.Clear();
    }

    // 狙われた敵に金の光の柱が「ピン」と立つ
    void Pillar(EnemyController e)
    {
        if (!Alive(e)) return;
        Vector3 p = e.transform.position;
        SkillFx.Beam(p + Vector3.down * 0.2f, p + Vector3.up * 3.2f, SkillFx.A(color, 0.75f), 0.45f, 0.22f);
        SkillFx.Beam(p + Vector3.down * 0.2f, p + Vector3.up * 3.2f, SkillFx.A(Color.white, 0.8f), 0.18f, 0.08f);
        SkillFx.Burst(p + Vector3.down * 0.2f, 0.2f, 1.1f, SkillFx.A(color, 0.8f), 0.3f, SkillFx.Ring, "Shadow", 5);
        Sound.PlayFirst("allout_mark", Sound.UiTap, 0.6f, null, 0.03f);
    }

    // ─── 光のドワーフの戦士（最大 6 体。コードで組んだ幻）───
    void RaiseWarriors(List<WeaponBase> army)
    {
        ClearWarriors();
        int n = Mathf.Min(MaxWarriors, army.Count);
        for (int i = 0; i < n; i++)
        {
            if (army[i] == null) continue;
            Transform w = new GameObject("AllOutWarrior").transform;
            Vector3 side = (army[i].transform.position - CasterPosition);
            side.z = 0f; side = side.sqrMagnitude > 0.0001f ? side.normalized : Vector3.right;
            w.position = army[i].transform.position + side * 0.35f + Vector3.down * 0.15f;
            Color body = SkillFx.A(color, 0.55f);
            Bar(w, new Vector3(0f, 0.16f, 0f), 0.3f, 0.3f, 0f, body, "Effect", 20);                                  // 胴（ずんぐり）
            SpriteRenderer head = SkillFx.Make("Head", SkillFx.Glow, w.position, 0.3f, SkillFx.A(Color.white, 0.7f), "Effect", 21, w);
            head.transform.localPosition = new Vector3(0f, 0.42f, 0f);
            Bar(w, new Vector3(0f, 0.5f, 0f), 0.3f, 0.07f, 0f, body, "Effect", 22);                                  // 兜
            Bar(w, new Vector3(0f, 0.27f, 0f), 0.16f, 0.16f, 45f, SkillFx.A(Color.white, 0.5f), "Effect", 22);       // ひげ
            Bar(w, new Vector3(0.2f, 0.36f, 0f), 0.05f, 0.5f, -20f, SkillFx.A(Color.white, 0.7f), "Effect", 23);     // 掲げた斧の柄
            Bar(w, new Vector3(0.3f, 0.56f, 0f), 0.16f, 0.14f, -20f, body, "Effect", 23);                            // 斧の刃
            w.localScale = new Vector3(1f, 0.01f, 1f);
            warriors.Add(w);
            SkillParticles.Burst(w.position, color, 5, 1.2f, 0.35f, 0.08f, -0.4f);
        }
    }
    void RiseWarriors(float k)
    {
        foreach (Transform w in warriors) if (w != null) w.localScale = new Vector3(1f, Mathf.Max(0.01f, 1f - (1f - k) * (1f - k)), 1f);
    }
    void RunWarriors(List<EnemyController> aims)
    {
        for (int i = 0; i < warriors.Count; i++)
            if (warriors[i] != null && i < aims.Count && Alive(aims[i])) StartCoroutine(WarriorRun(warriors[i], aims[i]));
    }
    IEnumerator WarriorRun(Transform w, EnemyController target)
    {
        Vector3 from = w.position;
        Vector3 to = target.transform.position;
        Vector3 dir = to - from; dir.z = 0f;
        to -= dir.normalized * 0.5f;
        float t = 0f;
        while (t < 0.28f && w != null)
        {
            t += Time.deltaTime;
            float k = Mathf.Clamp01(t / 0.28f);
            w.position = Vector3.Lerp(from, to, k * k) + Vector3.up * 0.06f * Mathf.Abs(Mathf.Sin(k * 14f));
            if (Random.value < 0.6f) SkillParticles.Burst(w.position, SkillFx.A(color, 0.6f), 1, 0.4f, 0.25f, 0.07f);
            yield return null;
        }
    }
    // 勝鬨：戦士が武器を掲げ、金の光の雨になって消える
    void Cheer()
    {
        foreach (Transform w in warriors)
        {
            if (w == null) continue;
            SkillFx.Beam(w.position + Vector3.up * 0.3f, w.position + Vector3.up * 1.3f, SkillFx.A(color, 0.7f), 0.4f, 0.1f);
            SkillParticles.Burst(w.position + Vector3.up * 1.1f, color, 14, 1.6f, 0.8f, 0.09f, 1.2f);
        }
        StartCoroutine(FadeWarriors(new List<Transform>(warriors)));
        warriors.Clear();
    }
    IEnumerator FadeWarriors(List<Transform> list)
    {
        float t = 0f;
        while (t < 0.45f)
        {
            t += Time.deltaTime;
            foreach (Transform w in list) if (w != null) w.localScale = new Vector3(1f - t / 0.45f, 1f + t, 1f);
            yield return null;
        }
        foreach (Transform w in list) if (w != null) Destroy(w.gameObject);
    }
    void ClearWarriors()
    {
        foreach (Transform w in warriors) if (w != null) Destroy(w.gameObject);
        warriors.Clear();
    }

    // 近接の武器：金の写しが尾を引いて飛んでいって斬り、鈴の音と共に戻る（本物の武器は軌道に残る）
    IEnumerator FlyStrike(WeaponBase w, SpriteRenderer ghost, EnemyController target, float mul, bool last)
    {
        flying++;
        Vector3 from = ghost != null ? ghost.transform.position : w.transform.position;
        HashSet<EnemyController> passed = currentLevel >= 3 ? new HashSet<EnemyController>() : null;
        float t = 0f;
        const float go = 0.14f;
        Vector3 at = from;
        while (t < go && target != null)
        {
            t += Time.deltaTime;
            at = Vector3.Lerp(from, target.transform.position, Mathf.Clamp01(t / go));
            if (ghost != null)
            {
                ghost.transform.position = at;
                ghost.color = SkillFx.A(Color.Lerp(Color.white, color, 0.5f), 0.95f);
                SkillFx.Afterimage(ghost, 0.45f, 0.18f, color);
                if (Random.value < 0.8f) SkillParticles.Burst(at, SkillFx.A(color, 0.7f), 1, 0.5f, 0.25f, 0.08f);
            }
            // Lv3 突き抜け：斬り抜けた道の敵にも半分
            if (passed != null && w != null)
                foreach (EnemyController e in EnemyController.Active)
                {
                    if (e == target || !Alive(e) || passed.Contains(e)) continue;
                    if (((Vector2)(e.transform.position - at)).sqrMagnitude > 0.45f * 0.45f) continue;
                    passed.Add(e);
                    Slash(w, e, mul * 0.5f, from, false, false);
                    break;   // Active を回している途中で倒れると並びが変わるので、1 フレームに 1 体
                }
            yield return null;
        }
        if (Alive(target) && w != null) Slash(w, target, mul, from, true, last);
        else if (last) Finish(at);
        if (w != null) w.AllOutRest();
        flying--;
        if (ghost != null)
        {
            Vector3 hit = ghost.transform.position;
            t = 0f;
            while (t < 0.22f && ghost != null)
            {
                t += Time.deltaTime;
                float k = Mathf.Clamp01(t / 0.22f);
                if (w != null) ghost.transform.position = Vector3.Lerp(hit, w.transform.position, k);
                ghost.color = SkillFx.A(color, 0.9f * (1f - k));
                yield return null;
            }
            if (ghost != null) Destroy(ghost.gameObject);
        }
    }

    // 1 撃：武器の 1 回の攻撃（分身の幻影は 4 割）× 倍率。紋はここで効く（§5）
    void Slash(WeaponBase w, EnemyController e, float mul, Vector3 from, bool main, bool last)
    {
        float damage = w.AllOutDamage(out bool crit) * mul;
        if (Engrave.Any) damage = Engrave.OnDamage(caster, e, damage);
        Vector3 pos = e.transform.position;
        Vector2 dir = pos - from;
        HitContext.Saved hc = HitContext.Push(HitContext.Kind.Melee, PlayerController.Current, w);
        e.TakeDamage(damage, w.defenseBreakRate, crit, w.element);
        HitContext.Pop(hc);
        if (e != null) e.OnMeleeHit(dir, crit, main ? 1.5f : 0.6f);
        MeleeImpactEffect.PlaySlash(pos + new Vector3(0f, 0.15f, 0f), dir, w.element, crit);
        HitFx(pos, dir, main);
        if (last) Finish(pos);
    }

    // 当たり：金の斬り跡と火花、0.03 秒のヒットストップ
    void HitFx(Vector3 pos, Vector2 dir, bool main)
    {
        Vector3 d = dir.sqrMagnitude > 0.0001f ? (Vector3)dir.normalized : Vector3.right;
        Vector3 across = new Vector3(-d.y, d.x, 0f);
        SkillFx.Beam(pos - across * 0.55f - d * 0.1f, pos + across * 0.55f + d * 0.1f, SkillFx.A(color, 0.9f), 0.16f, main ? 0.14f : 0.08f);
        SkillParticles.Burst(pos, color, main ? 7 : 3, 3f, 0.3f, 0.08f, 0f);
        if (main) { Sound.Play(Sound.EnemyHit, 0.5f, null, 0.03f); Stop(0.03f); }
    }
    void Stop(float seconds)
    {
        if (!isActiveAndEnabled || Time.unscaledTime - lastStop < seconds + 0.04f) return;
        lastStop = Time.unscaledTime;
        StartCoroutine(HitStop(seconds));
    }
    IEnumerator HitStop(float seconds)
    {
        object stop = new object();
        SlowMotion.Request(stop, 0.05f);
        yield return new WaitForSecondsRealtime(seconds);
        SlowMotion.Release(stop);
    }

    // 最後の 1 撃：ヒットストップ 0.1 秒、画面が白く光り、大きく揺れ、金の衝撃の輪が広がる
    void Finish(Vector3 pos)
    {
        if (finished) return;
        finished = true;
        lastStop = -1f;
        Stop(0.1f);
        StartCoroutine(WhiteFlash());
        CameraShake.Shake(0.28f, 0.4f);
        SkillFx.Burst(pos, 0.5f, 7f, SkillFx.A(color, 0.9f), 0.5f, SkillFx.Ring, "Effect", 44);
        SkillFx.Burst(pos, 0.3f, 3f, SkillFx.A(Color.white, 0.9f), 0.25f, SkillFx.Glow, "Effect", 45);
        SkillParticles.Burst(pos, color, 36, 5.5f, 0.7f, 0.12f, 0.6f);
        Sound.PlayFirst("allout_final", Sound.EnemyHitCrit, 1f);
        Sound.Play(Sound.BulletFall, 0.6f);
    }
    IEnumerator WhiteFlash()
    {
        Camera cam = Camera.main;
        if (cam == null) yield break;
        Vector3 c = cam.transform.position; c.z = 0f;
        SpriteRenderer f = SkillFx.Make("AllOutFlash", SkillFx.Square, c, 1f, new Color(1f, 1f, 1f, 0.55f), "Effect", 90);
        Vector2 size = f.sprite != null ? (Vector2)f.sprite.bounds.size : Vector2.one;
        f.transform.localScale = new Vector3(40f / Mathf.Max(0.001f, size.x), 40f / Mathf.Max(0.001f, size.y), 1f);
        float t = 0f;
        while (t < 0.22f && f != null)
        {
            t += Time.unscaledDeltaTime;
            f.color = new Color(1f, 1f, 1f, 0.55f * (1f - t / 0.22f));
            yield return null;
        }
        if (f != null) Destroy(f.gameObject);
    }

    // ─── 遠距離の弾：金の彗星（RangedWeapon・WeaponProjectile から呼ばれる）───
    public static void Comet(WeaponProjectile wp)
    {
        if (wp == null) return;
        Color gold = new Color(1f, 0.85f, 0.4f, 1f);
        foreach (SpriteRenderer sr in wp.GetComponentsInChildren<SpriteRenderer>()) sr.color = gold;
        SpriteRenderer glow = SkillFx.Make("CometGlow", SkillFx.Glow, wp.transform.position, 0.55f, SkillFx.A(gold, 0.6f), "Effect", 4, wp.transform);
        glow.transform.localPosition = Vector3.zero;
        comets.Add(wp);
    }
    public static void OnCometHit(EnemyController enemy, Vector3 pos, bool critical, bool last)
    {
        Color gold = new Color(1f, 0.8f, 0.3f, 0.95f);
        SkillFx.Burst(pos, 0.2f, 1.1f, SkillFx.A(gold, 0.85f), 0.2f, SkillFx.Glow, "Effect", 12);
        SkillParticles.Burst(pos, gold, 6, 3f, 0.3f, 0.08f, 0f);
        if (current == null) return;
        current.Stop(0.03f);
        if (last) current.Finish(enemy != null ? enemy.transform.position : pos);
    }

    void ClearPlayerLook(bool ended)
    {
        SlowMotion.Release(slowKey);
        ScreenDim.Release(dimKey);
        PlayerSlimeVisual crystal = PlayerSlimeVisual.Current;
        if (crystal != null) { crystal.ClearMood(moodKey); crystal.Lift = 0f; }
        if (circle != null) { circle.Close(); circle = null; }
        ClearRings();
        ClearGhosts();
        ClearWarriors();
        if (emblem != null) { Destroy(emblem.gameObject); emblem = null; }
        if (horn != null) { Destroy(horn.gameObject); horn = null; }
        flying = 0;
        if (current == this) current = null;
        if (ended) EndEffectNow();   // ここから CT を数える
    }

    // ━━━ 王（敵）━━━
    class Mark
    {
        public EnemyController ally;
        public MagicCircleFx circle;
        public SpriteRenderer line, sign;
    }
    readonly List<Mark> marks = new List<Mark>();

    static Vector3 WeaponPos(EnemyController e)
    {
        EnemyMeleeWeapon mw = e.GetComponentInChildren<EnemyMeleeWeapon>();
        if (mw != null) return mw.WeaponPosition;
        EnemyWeapon rw = e.GetComponentInChildren<EnemyWeapon>();
        return rw != null ? rw.transform.position : e.transform.position;
    }
    static bool Armed(EnemyController e) =>
        e.GetComponentInChildren<EnemyMeleeWeapon>() != null || e.GetComponentInChildren<EnemyWeapon>() != null;
    static float WeaponDamage(EnemyController e)
    {
        float d = 0f;
        foreach (EnemyMeleeWeapon mw in e.GetComponentsInChildren<EnemyMeleeWeapon>()) d += mw.AllOutDamage();
        foreach (EnemyWeapon rw in e.GetComponentsInChildren<EnemyWeapon>()) d += rw.AllOutDamage();
        return d;
    }
    static void SetLine(SpriteRenderer sr, Vector3 a, Vector3 b, float width)
    {
        Vector3 d = b - a; d.z = 0f;
        Vector2 size = sr.sprite != null ? (Vector2)sr.sprite.bounds.size : Vector2.one;
        sr.transform.position = (a + b) * 0.5f;
        sr.transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg);
        sr.transform.localScale = new Vector3(d.magnitude / Mathf.Max(0.001f, size.x), width / Mathf.Max(0.001f, size.y), 1f);
    }

    // 予告（約 1.8 秒）：王の頭上に光の角笛。半径 7 の仲間に小さな金の魔法陣と印。仲間の武器からプレイヤーへ金の線が伸び、太くなっていく
    IEnumerator EnemyWindupRoutine(float duration)
    {
        EnemyController king = Self as EnemyController;
        if (king == null) yield break;
        ClearMarks();
        if (horn != null) Destroy(horn.gameObject);
        horn = BuildHorn(king.transform.position + new Vector3(0f, 1.3f, 0f), king.transform, 1.2f);
        Sound.PlayFirst("allout_horn", Sound.BossAppear, 0.8f);
        CameraShake.Shake(0.03f, duration);
        PlayerController pc = PlayerController.Current;
        Vector3 aim = pc != null ? pc.transform.position : king.transform.position;
        foreach (EnemyController e in EnemyController.Active)
        {
            if (e == king || !Alive(e) || e.isObjective || !Armed(e)) continue;
            if (Vector2.Distance(king.transform.position, e.transform.position) > allyRadius) continue;
            Mark m = new Mark { ally = e };
            m.circle = MagicCircleFx.Spawn(e.transform.position, 1.3f, SkillFx.A(color, 0.8f), MagicCircleTextures.Style.Hex, duration + 3f, e.transform, unfold: 0.25f);
            m.sign = SkillFx.Make("AllOutSign", SkillFx.Glow, e.transform.position, 0.26f, SkillFx.A(color, 0.95f), "Effect", 30, e.transform);
            m.sign.transform.localPosition = new Vector3(0f, 0.95f, 0f);
            m.line = SkillFx.Make("AllOutLine", SkillFx.Square, e.transform.position, 1f, SkillFx.A(color, 0f), "Effect", 9);
            marks.Add(m);
            EnemyPartsVisual parts = e.GetComponentInChildren<EnemyPartsVisual>();
            if (parts != null) parts.PlaySkillPose(EnemyPartsVisual.SkillPose.Raise, duration, aim);   // 武器を掲げる
        }
        float t = 0f, nextDrum = 0f;
        while (t < duration)
        {
            if (king == null || king.IsDeadNow) { EnemyBroken(); yield break; }
            t += Time.deltaTime;
            float k = Mathf.Clamp01(t / duration);
            pc = PlayerController.Current;
            if (pc != null) aim = pc.transform.position;
            UpdateMarks(aim, k);
            if (horn != null) horn.localScale = Vector3.one * Mathf.Clamp01(t / 0.3f) * (1f + 0.05f * Mathf.Sin(t * 36f));
            if (t >= nextDrum) { nextDrum += Mathf.Lerp(0.34f, 0.14f, k); Drum(0.45f); }
            yield return null;
        }
    }

    // 線を引き直す。印の付いた仲間が倒れたら、その線は「プツン」と切れる
    void UpdateMarks(Vector3 aim, float k)
    {
        for (int i = marks.Count - 1; i >= 0; i--)
        {
            Mark m = marks[i];
            if (!Alive(m.ally))
            {
                if (m.line != null) SkillBreakFx.SnapLine(m.line.transform.position - m.line.transform.right * m.line.transform.lossyScale.x * 0.5f * (m.line.sprite != null ? m.line.sprite.bounds.size.x : 1f), aim, color, 0.1f);
                Sound.PlayFirst("allout_snap", Sound.BulletFall, 0.5f, null, 0.05f);
                DropMark(m);
                marks.RemoveAt(i);
                continue;
            }
            if (m.line == null) continue;
            SetLine(m.line, WeaponPos(m.ally), aim, Mathf.Lerp(0.03f, 0.14f, k));
            m.line.color = SkillFx.A(color, Mathf.Lerp(0.25f, 0.8f, k) * (0.85f + 0.15f * Mathf.Sin(Time.time * 18f + i)));
        }
    }
    static void DropMark(Mark m)
    {
        if (m.circle != null) m.circle.Close();
        if (m.sign != null) Destroy(m.sign.gameObject);
        if (m.line != null) Destroy(m.line.gameObject);
    }
    void ClearMarks()
    {
        foreach (Mark m in marks) DropMark(m);
        marks.Clear();
    }

    // 取りやめ（王がすくんだ・倒れた）：角笛が割れて砕け、線が全部切れ、仲間がたじろぐ
    void EnemyBroken()
    {
        PlayerController pc = PlayerController.Current;
        if (horn != null)
        {
            SkillBreakFx.Shatter(horn.position, color, 1.4f);
            Destroy(horn.gameObject); horn = null;
            Sound.PlayFirst("allout_horn_break", Sound.BulletFall, 0.8f);
        }
        foreach (Mark m in marks)
        {
            if (Alive(m.ally))
            {
                if (pc != null) SkillBreakFx.SnapLine(WeaponPos(m.ally), pc.transform.position, color, 0.1f);
                m.ally.PauseMovement(0.5f);
                SkillParticles.Burst(m.ally.transform.position + Vector3.up * 0.3f, Dust, 5, 1.4f, 0.35f, 0.1f, 0.3f);
            }
            DropMark(m);
        }
        marks.Clear();
        routine = null;
    }

    // 放つ：角笛が鳴り、金の波紋が四方からプレイヤーへ縮む。仲間の武器が 1 つずつ金の筋になって届き、最後に王の斧が大きな弧で叩く
    IEnumerator EnemyAssault()
    {
        EnemyController king = Self as EnemyController;
        PlayerController pc = PlayerController.Current;
        if (king == null || pc == null) { EnemyBroken(); yield break; }
        Sound.PlayFirst("allout_horn_short", Sound.Release, 0.9f);
        Sound.PlayFirst("allout_cry", Sound.EnemySkill, 0.7f);
        CameraShake.Shake(0.05f, 0.4f);
        Vector3 aim = pc.transform.position;
        for (int i = 0; i < 3; i++) SkillFx.Burst(aim, 11f - i * 2.5f, 1f, SkillFx.A(color, 0.5f), 0.35f + i * 0.08f, SkillFx.Ring, "Effect", 8);
        for (int i = 0; i < 5; i++)   // 天井から砂が落ちる
            SkillParticles.Burst(aim + new Vector3(Random.Range(-3.5f, 3.5f), Random.Range(3f, 4.5f), 0f), Dust, 6, 0.6f, 0.9f, 0.1f, 2.5f);
        yield return new WaitForSeconds(0.3f);

        List<Mark> troop = new List<Mark>(marks);
        foreach (Mark m in troop)
        {
            if (king == null || king.IsDeadNow) break;   // 王が倒れたら、そこで止める
            pc = PlayerController.Current;
            if (pc == null) break;
            if (!Alive(m.ally)) { DropMark(m); marks.Remove(m); continue; }
            aim = pc.transform.position;
            Vector3 from = WeaponPos(m.ally);
            float dmg = WeaponDamage(m.ally);
            DropMark(m); marks.Remove(m);
            SkillFx.Beam(from, aim + Vector3.up * 0.2f, SkillFx.A(color, 0.95f), 0.2f, 0.26f);
            SkillFx.Beam(from, aim + Vector3.up * 0.2f, SkillFx.A(Color.white, 0.9f), 0.1f, 0.1f);
            SkillFx.Burst(m.ally.transform.position, 0.2f, 1.2f, SkillFx.A(color, 0.6f), 0.3f);
            if (dmg > 0f) SkillEffects.Damage(caster, pc, dmg);
            SkillParticles.Burst(aim + Vector3.up * 0.2f, color, 6, 3f, 0.3f, 0.08f, 0f);
            CameraShake.Shake(0.07f, 0.12f);
            Sound.Play(Sound.PlayerHurt, 0.4f, null, 0.08f);
            yield return new WaitForSeconds(0.12f);
        }
        ClearMarks();

        // 最後：王の斧が大きな金の弧を描いて叩きつける
        pc = PlayerController.Current;
        if (king != null && !king.IsDeadNow && pc != null)
        {
            aim = pc.transform.position;
            Vector3 from = WeaponPos(king);
            Vector3 d = aim - from; d.z = 0f;
            Vector3 across = d.sqrMagnitude > 0.0001f ? new Vector3(-d.normalized.y, d.normalized.x, 0f) : Vector3.right;
            Vector3 prev = from;
            for (int i = 1; i <= 6; i++)   // 弧（山なりの 6 本の線）
            {
                float k = i / 6f;
                Vector3 p = Vector3.Lerp(from, aim, k) + across * Mathf.Sin(k * Mathf.PI) * 1.2f;
                SkillFx.Beam(prev, p, SkillFx.A(color, 0.95f), 0.3f, 0.4f);
                SkillFx.Beam(prev, p, SkillFx.A(Color.white, 0.9f), 0.14f, 0.16f);
                prev = p;
            }
            float dmg = WeaponDamage(king);
            if (dmg > 0f) SkillEffects.Damage(caster, pc, dmg);
            SkillFx.Burst(aim, 0.4f, 4.5f, SkillFx.A(color, 0.9f), 0.4f, SkillFx.Ring, "Effect", 44);
            SkillFx.Burst(aim, 0.3f, 2f, SkillFx.A(Color.white, 0.8f), 0.2f, SkillFx.Glow, "Effect", 45);
            SkillParticles.Burst(aim, color, 24, 4.5f, 0.6f, 0.11f, 0.5f);
            CameraShake.Shake(0.26f, 0.35f);
            Sound.PlayFirst("allout_final", Sound.EnemyHitCrit, 1f);
        }

        // 余韻：王と仲間が武器を掲げて勝鬨を上げる（約 0.6 秒。反撃の隙）
        if (horn != null) { SkillBreakFx.Shatter(horn.position, color, 1.2f); Destroy(horn.gameObject); horn = null; }
        if (king != null && !king.IsDeadNow)
        {
            Sound.PlayFirst("allout_cry", Sound.EnemySkill, 0.6f);
            foreach (EnemyController e in EnemyController.Active)
            {
                if (!Alive(e) || e.isObjective) continue;
                if (e != king && (!Armed(e) || Vector2.Distance(king.transform.position, e.transform.position) > allyRadius)) continue;
                e.PauseMovement(EnemyCheer);
                EnemyPartsVisual parts = e.GetComponentInChildren<EnemyPartsVisual>();
                if (parts != null) parts.PlaySkillPose(EnemyPartsVisual.SkillPose.Raise, EnemyCheer, e.transform.position + Vector3.up);
                SkillParticles.Burst(e.transform.position + Vector3.up * 0.9f, color, 5, 1.2f, 0.5f, 0.08f, 0.8f);
            }
            yield return new WaitForSeconds(EnemyCheer);
        }
        routine = null;
    }

    protected override void Update()
    {
        base.Update();
        // 金の彗星の尾
        for (int i = comets.Count - 1; i >= 0; i--)
        {
            if (comets[i] == null) { comets.RemoveAt(i); continue; }
            if (Random.value < 0.7f) SkillParticles.Burst(comets[i].transform.position, new Color(1f, 0.8f, 0.3f, 0.7f), 1, 0.4f, 0.25f, 0.09f);
        }
        if (routine != null && !CasterAlive)
        {
            StopCoroutine(routine); routine = null;
            if (IsEnemyCast) EnemyBroken(); else ClearPlayerLook(true);
        }
    }

    protected override void OnDestroy()
    {
        base.OnDestroy();
        ClearMarks();
        if (horn != null) Destroy(horn.gameObject);
        if (current == this || rings.Count > 0 || ghosts.Count > 0 || warriors.Count > 0 || emblem != null) ClearPlayerLook(false);
        else { SlowMotion.Release(slowKey); ScreenDim.Release(dimKey); }
    }

    public override void Describe(List<(string label, string value)> o, SkillLevelData lv, int level)
    {
        int i = I(level);
        o.Add(("攻撃", "装備している武器が全部（守りの武器も）、射程・攻撃の間隔に関係なく 1 回ずつ攻撃。分身の幻影も加わる"));
        o.Add(("狙い", $"近い敵から順に、1 体につき武器 {PerEnemy} 本まで。余った武器は中ボス・ボスへ（居なければ HP がいちばん多い敵へ）"));
        o.Add(("ダメージ", $"武器の 1 回の攻撃 {Mul(Power[i])}"));
        if (level >= 3) o.Add(("突き抜け", "近接は斬り抜けた道の敵にも半分のダメージ。遠距離はもう 1 体貫く"));
        if (Rounds[i] > 1) o.Add(("もう 1 回", "狙いを選び直して、もう一度いっせいに攻撃"));
    }
}
