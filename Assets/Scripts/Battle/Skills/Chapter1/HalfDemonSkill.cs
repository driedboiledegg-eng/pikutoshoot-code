using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// ★ 魔物使い：半魔の目覚め（2026-10-22。2026-11-14 作り直し：docs/CHAPTER1_SKILL_REDESIGN.md §4-10）自動・1 ステージ 1 回・型C
//   見返り：目覚めた瞬間に最大 HP の 20% 回復＋攻撃 ×1.3〜1.4・速さ ×1.2〜1.25、10/10/12/12/14 秒。持続回復は無い
//   リスク：目覚めている間、受けるダメージ ×1.5（全レベル同じ）。発動は HP 40% 以下。コスト 12・MP 0
//   Lv3 目覚めの衝撃：周り（半径 2）の敵を押し返して 1 秒すくませる。Lv5 魔の渇き：目覚めている間、敵を倒すたびに最大 HP の 1% 回復
//   演出：画面の縁が赤く光る → 時間が 0.3 倍（約 0.6 秒）→ 結晶の回転が止まり、どくん・どくんと 2 回脈打ってそのたびに紫の光のひびが走る
//         → 足元に大きな紫の星の魔法陣、魂の火が黒紫の炎になって高く燃え上がり、先が 2 本の角の形に → 紫の衝撃の輪・大きな揺れ → 時間が戻る
//         → 目覚めている間：結晶は速く回り、角の形のまま黒紫の炎が揺れる。武器に紫の尾。HP のバーの縁がうっすら赤く脈打つ。Lv5 は倒した敵から紫の魂が結晶へ
//         → 終わる時：炎が静まり、ひびが光でふさがって水色に戻る
//   ★ 2026-12-14 演出の作り直し（開発者 案 b「封印が破れる」・「敵のためはもっと長く」）：
//     足元に白金の祈りの封印（村長に育てられた人の側）が描かれる → 鼓動のたびに紫の光のひびが走り、封印が明滅する
//     → 3 つ目の鼓動で封印が砕け散る → 下から黒紫の星の魔法陣が描かれ、炎の角。自分は約 1.6 秒（ゆっくりの中）
//     敵はためを 1.2→1.6 秒（×1.7 で約 2.7 秒）にのばし、ためじゅう封印がひび割れていく。すくませて止めると封印が持ちこたえる（ひびがふさがる）
//   敵（魔物使い・ボスの 2 段階目）：1.2 秒の構えと紫の星の魔法陣、倒れるまで続く、受けるダメージ ×1.5。同じ鼓動と炎の角を付ける
public class HalfDemonSkill : AutoSkillBase
{
    public override SkillChannel Channels => SkillChannel.Cast | SkillChannel.Heal | SkillChannel.Buff | SkillChannel.Auto | SkillChannel.Duration
        | (currentLevel >= 3 ? SkillChannel.Status : SkillChannel.None);
    protected override bool StunCancelsWindup => true;

    protected override SkillCastFx.Motif CastMotif => SkillCastFx.Motif.Dark;
    public override bool PlayerUsesDuration => false;
    protected override float PlayerChargeTime => 0f;   // ★ 2026-12-14 共通のため（魔法陣）は出さない。封印が破れる流れで見せる
    protected override EnemyPartsVisual.SkillPose EnemyPose => EnemyPartsVisual.SkillPose.Awaken;
    protected override float DefaultEnemyWindup => 1.6f;   // ★ 2026-12-14 1.2 → 1.6（開発者「敵のためはもっと長くていい」）
    protected override bool EnemyUsesCircle => false;       // ためは封印（SealBreakFx）で見せる
    protected override MagicCircleTextures.Style? CastCircle => null;   // ★ 2026-12-14 星の魔法陣は封印が砕けた後に自分で出す
    protected override Color SkillColor => color;

    [Header("=== 半魔の目覚め ===")]
    [Tooltip("このHPの割合以下で目覚める")]
    public float triggerHPRatio = 0.4f;
    [Tooltip("目覚めた瞬間に回復する（最大HPの割合）")]
    public float instantHealRatio = 0.2f;
    [Tooltip("目覚めている間の受けるダメージの倍率")]
    public float damageTakenMultiplier = 1.5f;
    [Tooltip("Lv3 目覚めの衝撃：半径・すくみ")]
    public float shockRadius = 2f;
    public float shockStun = 1f;
    [Tooltip("Lv5 魔の渇き：敵を倒すたびに回復（最大HPの割合）")]
    public float thirstHeal = 0.01f;
    [Tooltip("ゆっくりの長さ（実時間・秒）と倍率")]
    public float slowSeconds = 0.6f;
    public float slowScale = 0.3f;
    public Color color = new Color(0.7f, 0.25f, 1f, 0.95f);
    // 以前の値（Prefab に残っていても使わない）
    [HideInInspector] public float duration = 12f;
    [HideInInspector] public float powerMultiplier = 1.4f;
    [HideInInspector] public float speedMultiplier = 1.25f;
    [HideInInspector] public float regenPerSecond = 0.02f;
    [HideInInspector] public float regenCapRatio = 0.5f;

    static readonly float[] Power = { 1.3f, 1.35f, 1.35f, 1.35f, 1.4f };
    static readonly float[] Speed = { 1.2f, 1.2f, 1.2f, 1.25f, 1.25f };
    static readonly float[] Dur = { 10f, 10f, 12f, 12f, 14f };
    static int I(int level) => Mathf.Clamp(level, 1, 5) - 1;
    static readonly Color DarkFlame = new Color(0.32f, 0.08f, 0.45f);

    // ★ 2026-12-27 コードで描く獣使い（docs/CHAPTER1_REWORK.md §37）：封印・星の円・白い点滅は出さない。鼓動のたびに毛布の継ぎ目が光って糸が切れ、3 回目で面が割れる
    protected override bool BodyOnly => IsEnemyCast && DrawnCaster != null;
    public bool BodyBusy => BodyOnly && (DrawnCaster.TamerStill || DrawnCaster.grip >= 0f);   // 笛・手引書・傷みの途中では始めない
    bool throbbing;
    IEnumerator Throb()
    {
        throbbing = true; int beat = 0;
        while (IsWindingUp && DrawnCaster != null && CasterAlive)
        {
            float k = WindupTotal > 0f ? 1f - WindupLeft / WindupTotal : 1f;
            if (beat < 3 && k >= (float)TamerFigure.Pulse[beat]) TamerFx.Thread(DrawnCaster, beat++);
            yield return null;
        }
        throbbing = false;
    }

    bool used;
    SealBreakFx enemySeal;
    const float SealDiameter = 3.0f;
    // 自分の目覚めの段取り（実時間・秒。ゆっくりの中）
    const float SealIn = 0.15f, Beat1 = 0.65f, Beat2 = 1.1f, Break = 1.6f;

    protected override void Update()
    {
        base.Update();
        // ★ 敵：ためが始まったら、足元に封印を描いてひびを入れていく
        if (BodyOnly) { if (IsWindingUp && !throbbing && !used && CasterAlive) StartCoroutine(Throb()); return; }
        if (IsEnemyCast && IsWindingUp && enemySeal == null && !used && CasterAlive && caster is EnemySkillCaster ec && ec.Enemy != null)
            StartCoroutine(EnemySeal(ec.Enemy));
    }

    IEnumerator EnemySeal(EnemyController e)
    {
        enemySeal = SealBreakFx.Spawn(e.transform, SealDiameter, color, 0.5f);
        SealBreakFx seal = enemySeal;
        EnemyVisualController v = e.GetComponent<EnemyVisualController>();
        float[] at = { 0.3f, 0.58f, 0.82f };
        int[] n = { 2, 3, 4 };
        int beat = 0;
        while (IsWindingUp && seal != null && e != null && !e.IsDeadNow)
        {
            float k = WindupTotal > 0f ? 1f - WindupLeft / WindupTotal : 1f;
            if (beat < at.Length && k >= at[beat])
            {
                seal.AddCracks(n[beat], 0.75f + 0.12f * beat);
                seal.Weaken(0.35f * (beat + 1));
                if (v != null) v.Flash(0.12f);
                SkillFx.Burst(e.transform.position + Vector3.up * 0.4f, 0.5f, 1.8f, SkillFx.A(color, 0.7f), 0.25f, SkillFx.Glow, "Effect", 10);
                CameraShake.Shake(0.05f + 0.03f * beat, 0.12f);
                beat++;
            }
            yield return null;
        }
        // 倒れた時は封印も消す（砕くのは EnemyAwaken、持ちこたえるのは OnChargeCancelled）
        if ((e == null || e.IsDeadNow) && seal != null) { seal.Hold(); if (enemySeal == seal) enemySeal = null; }
    }

    protected override void OnChargeCancelled()
    {
        base.OnChargeCancelled();
        if (BodyOnly) TamerFx.Choke(DrawnCaster);
        if (enemySeal != null) { enemySeal.Hold(); enemySeal = null; }
    }

    protected override bool CheckCondition() => !used && CasterAlive && caster.HPRatio <= AutoHp(triggerHPRatio);

    protected override void OnActivate()
    {
        if (used || !CasterAlive) return;
        used = true;
        Component self = caster is EnemySkillCaster ec ? (Component)ec.Enemy
                       : caster is PlayerSkillCaster pc ? pc.Player : null;
        if (self == null) return;
        int i = I(currentLevel);
        if (IsEnemyCast) { StartCoroutine(EnemyAwaken(self as EnemyController)); return; }
        StartCoroutine(Awaken(self as PlayerController, Power[i], Speed[i], Dur[i]));
    }

    IEnumerator Awaken(PlayerController self, float power, float speed, float d)
    {
        if (self == null) yield break;
        PlayerSlimeVisual crystal = PlayerSlimeVisual.Current;
        object key = new object();
        // 画面の縁が赤く光る → 時間がゆっくり
        LowHPWarning.Threshold();
        SlowMotion.Request(key, slowScale);
        PlayerSlimeVisual.Mood mood = new PlayerSlimeVisual.Mood { spinMul = 0f, cracksColor = new Color(0.9f, 0.6f, 1f) };
        if (crystal != null) crystal.SetMood(key, mood);
        // ★ 2026-12-14 足元に白金の封印 → 鼓動のたびに紫のひび → 3 つ目の鼓動で砕ける → 黒紫の星
        SealBreakFx seal = SealBreakFx.Spawn(CasterTransform, SealDiameter, color, SealIn * slowScale * 3f);
        float real = 0f;
        int beats = 0;
        while (real < Break)
        {
            real += Time.unscaledDeltaTime;
            if (beats < 2 && real >= (beats == 0 ? Beat1 : Beat2))
            {
                beats++;
                if (crystal != null) { crystal.Swell(1f); crystal.FlashCrystal(0.6f); }
                mood.cracks = 0.45f * beats;
                seal.AddCracks(beats == 1 ? 3 : 4, beats == 1 ? 0.8f : 1f);
                seal.Weaken(beats == 1 ? 0.45f : 1f);
                SkillFx.Burst(CasterPosition + Vector3.up * 0.3f, 0.5f, 1.8f, SkillFx.A(color, 0.7f), 0.25f, SkillFx.Glow, "Effect", 10);
                CameraShake.Shake(0.07f * beats, 0.12f);
            }
            if (real > Beat2)
            {
                // 魂の火が黒紫になって高く燃え上がり、先が 2 本の角の形に
                float h = Mathf.Clamp01((real - Beat2) / (Break - Beat2));
                mood.flame = DarkFlame; mood.flameBlend = h; mood.horns = h; mood.flameHeightMul = 1f + 0.35f * h;
            }
            yield return null;
        }
        SlowMotion.Release(key);

        // 3 つ目の鼓動：封印が砕け散る → 下から黒紫の星の魔法陣が描かれる → 紫の衝撃の輪・大きな揺れ
        Vector3 pos = CasterPosition;
        if (crystal != null) { crystal.Swell(1.2f); crystal.FlashCrystal(1f); }
        seal.Shatter();
        StartCoroutine(HitStop(0.08f));
        MagicCircleFx.Spawn(pos, 3.2f, color, MagicCircleTextures.Style.Star, 2.4f, CasterTransform, buildTime: 0.55f);
        SkillFx.Burst(pos, 0.5f, 4.4f, color, 0.6f, null, "Effect", 11);
        SkillFx.Burst(pos + Vector3.up * 0.3f, 0.4f, 3f, new Color(0.25f, 0.05f, 0.3f, 0.7f), 0.4f, SkillFx.Glow, "Effect", 10);
        SkillParticles.Burst(pos + Vector3.up * 0.4f, color, 50, 6f, 1f, 0.2f, -0.4f);
        CameraShake.Shake(0.28f, 0.45f);
        if (currentLevel >= 3)
            foreach (Component t in SkillEffects.OpponentsIn(caster, pos, shockRadius))
            {
                SkillEffects.Push(t, SkillEffects.PosOf(t) - pos, 1.8f);
                SkillEffects.Stun(caster, t, shockStun);
            }

        // 効き目：20% 回復、攻撃・速さ、受けるダメージ ×1.5
        SkillEffects.Heal(caster, self, self.MaxHP * instantHealRatio);
        SkillStatus st = SkillStatus.Of(self);
        st.Keep(key, d, speed: speed, power: power, damageTaken: damageTakenMultiplier, color: color);
        mood.spinMul = 1.8f; mood.flame = DarkFlame; mood.flameBlend = 1f; mood.horns = 1f; mood.cracks = 1f; mood.flameHeightMul = 1.3f;
        HPBarUI.Pulse(key, new Color(1f, 0.25f, 0.2f));

        // Lv5 魔の渇き：倒した敵から紫の魂が結晶へ吸い込まれ、1% 回復
        System.Action<EnemyController> onKill = null;
        if (currentLevel >= 5)
        {
            onKill = e => { if (e != null && CasterAlive) StartCoroutine(SoulToCrystal(e.transform.position, self)); };
            EnemyController.AnyDied += onKill;
        }
        float until = Time.time + d;
        while (Time.time < until && CasterAlive)
        {
            float left = until - Time.time;
            if (left < 1f) { mood.flameBlend = left; mood.horns = left; mood.flameHeightMul = 1f + 0.3f * left; mood.cracks = left; }
            yield return null;
        }
        if (onKill != null) EnemyController.AnyDied -= onKill;
        HPBarUI.StopPulse(key);
        SkillStatus st2 = SkillStatus.Find(self);
        if (st2 != null) st2.Drop(key);
        // ひびが光でふさがる → 水色に戻る
        if (CasterAlive) { SkillFx.Burst(CasterPosition + Vector3.up * 0.3f, 0.8f, 1.4f, SkillFx.A(Color.Lerp(color, Color.white, 0.6f), 0.6f), 0.3f, SkillFx.Glow, "Effect", 10); if (crystal != null) crystal.FlashCrystal(0.5f); }
        if (crystal != null) crystal.ClearMood(key);
    }

    IEnumerator SoulToCrystal(Vector3 from, PlayerController self)
    {
        SpriteRenderer soul = SkillFx.Make("DemonSoul", SkillFx.Glow, from, 0.25f, color, "Effect", 14);
        for (float t = 0f; t < 0.4f && soul != null; t += Time.deltaTime)
        {
            float k = t / 0.4f;
            soul.transform.position = Vector3.Lerp(from, CasterPosition + Vector3.up * 0.3f, k * k) + Vector3.up * Mathf.Sin(k * Mathf.PI) * 0.4f;
            yield return null;
        }
        if (soul != null) Destroy(soul.gameObject);
        if (self != null && CasterAlive)
        {
            SkillEffects.Heal(caster, self, self.MaxHP * thirstHeal);
            if (PlayerSlimeVisual.Current != null) PlayerSlimeVisual.Current.Swell(0.5f);
        }
    }

    // ─── 敵（魔物使い）：倒れるまで続く。同じ鼓動と、頭の上に炎の角 ───
    IEnumerator EnemyAwaken(EnemyController self)
    {
        if (self == null) yield break;
        Vector3 pos = self.transform.position;
        // ★ 2026-12-14 ためじゅうひび割れた封印が砕け散る → 下から黒紫の星
        CodeFigureView body = BodyOnly ? DrawnCaster : null;
        if (enemySeal != null) { enemySeal.Shatter(); enemySeal = null; }
        else if (body == null) SkillBreakFx.Shatter(pos, SealBreakFx.SealGold, SealDiameter);
        StartCoroutine(HitStop(0.08f));
        SkillStatus.Of(self).Add(9999f, speed: Speed[I(currentLevel)], power: Power[I(currentLevel)], damageTaken: damageTakenMultiplier, color: color);
        self.HealHP(self.maxHP * instantHealRatio);
        if (body != null) { body.Waken(); TamerFx.Break(body); SkillStatus.Of(self).HoldAttacks(1.4f); yield break; }   // 決めの形を見せる間は撃たない
        MagicCircleFx.Spawn(pos, 3.2f, color, MagicCircleTextures.Style.Star, 2.4f, self.transform, buildTime: 0.55f);
        SkillFx.Burst(pos, 0.5f, 4f, color, 0.6f);
        SkillParticles.Burst(pos + Vector3.up * 0.4f, color, 50, 6f, 1f, 0.22f, -0.4f);
        CameraShake.Shake(0.2f, 0.4f);
        CodeFigureView drawn = CodeFigureView.For(self); if (drawn != null) drawn.Waken(); else StartCoroutine(EnemyHorns(self));   // コードで描く獣使いは、描いた 1 本の角が伸びる
    }

    IEnumerator HitStop(float realSeconds)
    {
        object key = new object();
        SlowMotion.Request(key, 0.05f);
        yield return new WaitForSecondsRealtime(realSeconds);
        SlowMotion.Release(key);
    }

    // 頭の上に 2 本の黒紫の炎の角（倒れるまで）
    IEnumerator EnemyHorns(EnemyController self)
    {
        SpriteRenderer[] horns = new SpriteRenderer[2];
        for (int i = 0; i < 2; i++)
        {
            horns[i] = SkillFx.Make("DemonHorn", SkillFx.Glow, self.transform.position, 0.1f, SkillFx.A(DarkFlame, 0.9f), "Effect", 9);
        }
        Collider2D col = self.GetComponent<Collider2D>();
        float head = col != null ? col.bounds.max.y - self.transform.position.y : 0.8f;
        float t = 0f;
        while (self != null && !self.IsDeadNow)
        {
            t += Time.deltaTime;
            for (int i = 0; i < 2; i++)
            {
                SpriteRenderer h = horns[i];
                if (h == null) continue;
                float side = i == 0 ? -1f : 1f;
                h.transform.position = self.transform.position + new Vector3(side * 0.18f, head + 0.15f, 0f);
                h.transform.rotation = Quaternion.Euler(0f, 0f, side * (-22f + 4f * Mathf.Sin(t * 7f + i)));
                float native = h.sprite.bounds.size.x;
                float len = 0.32f + 0.05f * Mathf.Sin(t * 9f + i * 2f);
                h.transform.localScale = new Vector3(0.1f / native, len / native, 1f);
                h.color = SkillFx.A(Color.Lerp(DarkFlame, color, 0.4f + 0.3f * Mathf.Sin(t * 11f)), 0.9f);
            }
            yield return null;
        }
        foreach (SpriteRenderer h in horns) if (h != null) Destroy(h.gameObject);
    }

    public override void Describe(List<(string label, string value)> o, SkillLevelData lv, int level)
    {
        int i = I(level);
        o.Add(("目覚める", "HPが" + Pct(triggerHPRatio) + "以下（1ステージ1回）"));
        o.Add(("すぐ回復", "最大HPの" + Pct(instantHealRatio)));
        o.Add(("攻撃・速さ", $"{Mul(Power[i])}・{Mul(Speed[i])}"));
        o.Add(("受けるダメージ", Mul(damageTakenMultiplier)));
        o.Add(("時間", Sec(Dur[i])));
        if (level >= 3) o.Add(("目覚めの衝撃", $"半径{shockRadius:0.#}を押し返して{Sec(shockStun)}すくませる"));
        if (level >= 5) o.Add(("魔の渇き", "敵を倒すたびに最大HPの" + Pct(thirstHeal) + "回復"));
    }

    public override bool Preview(SkillLevelData lv, int level, float maxHP, out Outcome o)
    {
        o = Neutral;
        int i = I(level);
        o.power = Power[i]; o.speed = Speed[i]; o.taken = damageTakenMultiplier; o.duration = Dur[i];
        o.heal = instantHealRatio * maxHP;
        return true;
    }
}
