using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// ★ 2章：急降下（鷹・エルフの鷹匠。2026-10-28。2026-11-14 作り直し：docs/CHAPTER2_SKILL_REDESIGN.md §2。2026-12-09 演出と中身を作り直し：docs/SKILL_FX_PLAN.md §急降下）
//   役：単体ダメージ＋ひるみ（自動）。武器の届かない遠くの敵を狙う。発動：画面の中に武器の輪（1.5）より遠い敵がいる時。狙う順：距離を取る敵（KeepDistance）→ 一番遠い敵
//   Lv：威力 23＋攻撃×0.85（前の 7 割）〜 30＋攻撃×1.1、爪で Lv1 からひるみ 0.25 秒（Lv5 0.5 秒）。Lv3 旋回してもう 1 体へ半分（Lv5 7 割）。MP 15〜11、CT 10〜7。コスト 6
//   演出（ため → 開始 → 効き目 → 終わり）：
//     ため：狙う敵に回る刻みの輪が大きく出て縮み、カチッと止まる（ロックオン）。肩の上に小さな文字の輪、光の羽が集まって鷹になる
//     開始：羽ばたいて上がる（上から見た画面なので、上がるほど大きく）。一番上で一瞬止まり、目がキラッ。狙う敵の足元で影が大きくなる
//     効き目：一直線に突っ込む（羽をたたみ、残像と風の筋）
//     当たる：止め（ヒットストップ）・爪の跡 3 本・羽が散る・小さな揺れ・ひるみ
//     終わり：跳ね上がって 1 回旋回し、光の羽にほどけて羽がひらひら落ちる。ロックオンの輪はドットになって砕ける。Lv3 は旋回の間に次の敵へロックオン
//   敵：エルフの鷹匠（人・魔法陣あり）は腕を掲げ、頭の上に光の羽が集まって鷹になり、プレイヤーの所に満ちる輪 → 輪が満ちたら鷹が降りる
//       鷹（動物・魔法陣なし）は自分が羽ばたいて浮き、満ちる輪 → 体ごと急降下して戻る
//       どちらも構えの間に倒すかひるませれば止まる（敵のスキルは防げない・止める決まり）
public class DiveStrikeSkill : AutoSkillBase
{
    public override SkillChannel Channels => SkillChannel.Cast | SkillChannel.Damage | SkillChannel.Auto | SkillChannel.Status;
    protected override bool StunCancelsWindup => true;

    protected override SkillCastFx.Motif CastMotif => SkillCastFx.Motif.Quiet;
    protected override float PlayerChargeTime => 1.86f;   // ★ 2026-12-10 ×1.3 ≒ 2.4 秒：魔法陣・召喚・浮上で約 2 秒＋上空で探す 0.4 秒（開発者「魔法陣があらわれる、召喚から浮上までに合計 2 秒くらい、突進は早く」）
    protected override EnemyPartsVisual.SkillPose EnemyPose => BirdCaster ? EnemyPartsVisual.SkillPose.Spread : EnemyPartsVisual.SkillPose.Raise;
    protected override float DefaultEnemyWindup => BirdCaster ? 0.5f : 0.65f;
    // 足元の大きな魔法陣は敵（鷹匠）だけ。自分は何度も出る自動のスキルなので、肩の上の小さな文字の輪（召喚）だけにする
    protected override MagicCircleTextures.Style? CastCircle => IsEnemyCast ? MagicCircleTextures.Style.Rune : (MagicCircleTextures.Style?)null;
    protected override bool ShowMimicGhost => false;   // 呼び出す光の鷹が持ち主（鷹）の姿なので、頭上の魂は出さない
    protected override Color SkillColor => color;

    [Header("=== 急降下 ===")]
    [Tooltip("武器の輪：これより遠い敵がいる時に出る")]
    public float weaponRing = 1.5f;
    [Tooltip("敵：届く距離と、体ごと降りる鷹の予告")]
    public float range = 6f;
    public float warn = 0.5f;
    [Tooltip("爪で当たった敵がひるむ秒（Lv1〜5）")]
    public float[] clawStunByLevel = { 0.25f, 0.25f, 0.25f, 0.25f, 0.5f };
    [Tooltip("Lv3〜：2 体目へのダメージの割合（Lv3・4 / Lv5）")]
    public float secondRatio = 0.5f, secondRatioLv5 = 0.7f;
    [Tooltip("敵（鷹・鷹匠）が使う時の威力の倍率。2026-12-09 プレイヤーの威力を 3 割下げた時、敵の急降下は前の強さのまま（÷0.7）")]
    public float enemyDamageScale = 1.43f;
    public Sprite hawkSprite;
    public HawkParts hawkParts = new HawkParts();
    public Color color = new Color(1f, 0.85f, 0.4f, 0.9f);

    static int I(int level) => Mathf.Clamp(level, 1, 5) - 1;
    float ClawStun(int level) => clawStunByLevel != null && clawStunByLevel.Length > 0 ? clawStunByLevel[Mathf.Min(I(level), clawStunByLevel.Length - 1)] : 0.4f;
    float SecondRatio(int level) => level >= 5 ? secondRatioLv5 : secondRatio;

    // ★ 2026-12-10 鷹の色：自分の鷹はスキルを使った時の魂と同じ水色（開発者）。敵の鷹は金色のまま
    Color HawkTint => IsEnemyCast ? Color.Lerp(color, Color.white, 0.55f) : SkillFx.A(SkillMimicGhost.GhostColor, 1f);
    Color Spark => Color.Lerp(color, Color.white, 0.6f);

    // ★ 使い手が鳥（鷹）か：体ごと降りる。人（鷹匠）なら光の鷹を呼んで降ろす
    bool BirdCaster
    {
        get
        {
            if (!(caster is EnemySkillCaster ec) || ec.Enemy == null) return false;
            EnemyPartsVisual v = ec.Enemy.GetComponent<EnemyPartsVisual>();
            return v != null && v.IsBeast;
        }
    }

    public override void CollectHighlights(List<Component> into)
    {
        Component t = PickTarget(null);
        if (t != null) into.Add(t);
    }

    // 画面の中で武器の輪より遠い敵：距離を取る敵（弓・杖）→ 一番遠い敵
    Component PickTarget(Component except)
    {
        Vector3 from = CasterPosition;
        Component best = null; float bestD = -1f; bool bestKeep = false;
        foreach (Component c in SkillEffects.OpponentsIn(caster, from, 30f))
        {
            if (c == except || Dead(c)) continue;
            Vector3 p = SkillEffects.PosOf(c);
            if (!SkillEffects.OnScreen(p, 0.02f)) continue;
            float d = Vector2.Distance(from, p);
            if (d <= weaponRing) continue;
            bool keep = c is EnemyController ec && ec.movementType == EnemyMovementType.KeepDistance;
            if (keep != bestKeep ? keep : d > bestD) { best = c; bestD = d; bestKeep = keep; }
        }
        return best;
    }
    static bool Dead(Component c) => c == null || (c is EnemyController e && e.IsDeadNow);

    protected override bool CheckCondition() => IsEnemyCast ? AIWantsToCast() : PickTarget(null) != null;
    protected override bool AIWantsToCast() => NearestOpponent(range) != null;

    // ━━━ ため ━━━
    Component lockTarget;
    SpriteRenderer lockMark;
    LightHawk summoned;
    SkillRangeMark warnMark;

    protected override SkillCastFx.Charge BeginChargeFx(float duration)
    {
        SkillCastFx.Charge c = null;
        if (!IsEnemyCast)
        {
            lockTarget = null;   // 狙いは浮上し切ってから探す（PlayerSummon）
            StartCoroutine(PlayerSummon(duration));
        }
        else
        {
            c = base.BeginChargeFx(duration);
            Transform t = NearestOpponent(range);
            if (t != null) warnMark = SkillFx.WarnRing(t.position, 0.55f, SkillFx.WarnColor(color), duration, t);
            if (!BirdCaster) StartCoroutine(Summon(CasterPosition + new Vector3(0f, 1.05f, 0f), duration, CasterTransform, new Vector3(0f, 1.05f, 0f)));
        }
        return c;
    }

    // ★ 2026-12-10 自分の鷹：自機の後ろ（重ならない所）の魔法陣で生まれ、自機の上空へ上がって待つ
    //   （開発者「召喚の位置はプレイヤーの後ろでもう少し遠くに」「鷹の場所をプレイヤーの上空あたり」）
    static readonly Vector3 SummonOffset = new Vector3(0f, -1.0f, 0f);
    static readonly Vector3 HoverOffset = new Vector3(0f, 1.15f, 0f);

    // 回る刻みの輪：大きく出て、相手のまわりを探るように揺れながら縮み（揺れは小さくなっていく）、カチッと止まる。
    //   止まった後も相手に付いていく（放つまで）。2026-12-10 狙いを定める時間を長く（ためのほとんどを探る間に使う）
    IEnumerator LockOn(Component target, float duration)
    {
        if (lockMark != null) Destroy(lockMark.gameObject);
        SpriteRenderer mark = SkillFx.Make("DiveLock", SkillFx.TargetRing, SkillEffects.PosOf(target), 2.6f, SkillFx.A(color, 0.0f), "Effect", 20);
        lockMark = mark;
        float shrink = Mathf.Max(0.12f, duration * 0.8f);
        bool clicked = false;
        float seed = Random.value * 6f;
        for (float t = 0f; mark != null; t += Time.deltaTime)
        {
            float k = Mathf.Clamp01(t / shrink);
            Vector3 seek = Vector3.zero;
            if (k < 1f)
            {
                // 探る：相手のまわりを小さく回りながら寄っていく
                float r = 0.45f * (1f - UiFx.OutCubic(k));
                seek = new Vector3(Mathf.Cos(t * 9f + seed), Mathf.Sin(t * 7f + seed) * 0.8f, 0f) * r;
                mark.transform.rotation = Quaternion.Euler(0f, 0f, t * 140f * (1f - k));
            }
            if (!Dead(target)) mark.transform.position = SkillEffects.PosOf(target) + seek;
            SkillFx.SetDiameter(mark, Mathf.Lerp(2.6f, 0.95f, UiFx.OutCubic(k)));
            if (k < 1f) mark.color = SkillFx.A(color, 0.35f + 0.55f * k);
            else
            {
                if (!clicked)
                {
                    clicked = true;
                    Sound.Play(Sound.ChargeFull, 0.6f);
                    SkillFx.Burst(mark.transform.position, 0.7f, 1.4f, SkillFx.A(Color.white, 0.9f), 0.15f, SkillFx.Ring, "Effect", 21);
                }
                float since = t - shrink;
                mark.color = since < 0.06f ? Color.white : SkillFx.A(color, 0.85f + 0.15f * Mathf.Sin(t * 24f));
            }
            yield return null;
        }
    }

    void ShatterLock()
    {
        if (lockMark == null) return;
        Vector3 p = lockMark.transform.position;
        Destroy(lockMark.gameObject);
        lockMark = null;
        SkillParticles.Burst(p, SkillFx.A(color, 0.9f), 10, 2.2f, 0.3f, 0.07f);
    }

    // 召喚：小さな文字の輪、光の羽が集まり、終わりの 4 割で鷹が白から金色に現れる
    IEnumerator Summon(Vector3 pos, float duration, Transform follow, Vector3 offset)
    {
        if (summoned != null) summoned.Destroy();
        MagicCircleFx.Spawn(pos, 1.0f, SkillFx.A(color, 0.85f), MagicCircleTextures.Style.Rune, duration + 0.15f, null, "Effect", 18, unfold: Mathf.Min(0.2f, duration * 0.5f), shrinkFrom: 1.6f);
        SkillParticles.Gather(pos, color, 0.9f, duration);
        LightHawk h = LightHawk.Create(hawkParts, hawkSprite, pos, 0.4f, Color.white, color, "Effect", 60);
        h.SetAlpha(0f);
        summoned = h;
        for (float t = 0f; t < duration && h.Alive && summoned == h; t += Time.deltaTime)
        {
            float k = t / duration;
            if (follow != null) h.Position = follow.position + offset;
            float a = Mathf.Clamp01((k - 0.6f) / 0.4f);
            h.SetAlpha(a);
            h.SetTint(Color.Lerp(Color.white, HawkTint, a));
            h.Scale = Mathf.Lerp(0.3f, 0.45f, a);
            h.Flap(Mathf.Sin(t * 14f) * 30f);
            yield return null;
        }
    }

    // 自分の召喚（2026-12-10 開発者「召喚される → 羽をばたつかせて浮上 → 浮上し切ったらターゲットを探す → 突進（羽をしまう）。直線移動 2 回」）
    //   ためを割合で使う（即応の紋で短くなっても同じ流れ）。出る物が重ならないよう順に出す：
    //   ① 9%：発動の知らせ（枠から自機へ光の筋）だけ　② 14%：自機の後ろに文字の輪が開き、光が集まる
    //   ③ 23%：輪の上で鷹が光から形になる　④ 37%：羽をばたつかせて真上へまっすぐ浮上（自機の上空へ。高いほど大きく）
    //   ⑤ 17%：上空で羽ばたきながら獲物を探す（狙いの輪が相手のまわりを探ってカチッ。頭を相手へ向ける）→ 放つ（HawkDive の突進）
    IEnumerator PlayerSummon(float duration)
    {
        if (summoned != null) summoned.Destroy();
        summoned = null;
        Transform follow = CasterTransform;
        Vector3 Home() => follow != null ? follow.position : CasterPosition;
        float lead = duration * 0.09f, open = duration * 0.14f, form = duration * 0.23f, rise = duration * 0.37f;
        for (float t = 0f; t < lead; t += Time.deltaTime) yield return null;

        // ② 文字の輪
        Vector3 circle = Home() + SummonOffset;
        MagicCircleFx.Spawn(circle, 1.0f, SkillFx.A(color, 0.85f), MagicCircleTextures.Style.Rune, open + form + rise * 0.4f, null, "Effect", 18,
            unfold: open * 0.8f, shrinkFrom: 1.5f);
        SkillParticles.Gather(circle, HawkTint, 0.9f, open + form);
        LightHawk h = LightHawk.Create(hawkParts, hawkSprite, circle, 0.3f, Color.white, HawkTint, "Effect", 60);
        h.SetAlpha(0f);
        summoned = h;
        for (float t = 0f; t < open && h.Alive && summoned == h; t += Time.deltaTime) { h.Position = Home() + SummonOffset; yield return null; }

        // ③ 組み立てる（2026-12-10 開発者「パーツがバラバラにできるから、組み立てられる感じに」）：
        //   周りから部品が回りながら飛んできて、体 → 尾 → 羽 → 頭 の順にはまる。はまるたびに小さく光る。最後に全体が光って羽を一度広げる
        h.SetAlpha(1f);
        for (float t = 0f; t < form && h.Alive && summoned == h; t += Time.deltaTime)
        {
            float k = Mathf.Clamp01(t / (form * 0.85f));
            h.Position = Home() + SummonOffset;
            h.Scale = 0.44f;
            h.Tilt(0f);
            h.Flap(0f);
            foreach (Vector3 at in h.Assemble(k))
            {
                SkillFx.Burst(at, 0.1f, 0.55f, SkillFx.A(Color.white, 0.9f), 0.14f);
                SkillParticles.Burst(at, SkillFx.A(HawkTint, 0.9f), 4, 1.4f, 0.25f, 0.05f);
            }
            yield return null;
        }
        if (h.Alive && summoned == h)
        {
            h.Assembled();
            SkillFx.Burst(h.Position, 0.4f, 1.6f, SkillFx.A(HawkTint, 0.85f), 0.25f);
            SkillFx.Burst(h.Position, 0.8f, 1.3f, SkillFx.A(Color.white, 0.5f), 0.2f, SkillFx.Glow);
        }

        // ④ 真上へまっすぐ浮上（羽を大きくばたつかせる）。2026-12-10 速さに曲線：羽ばたきで一度沈んでから、ぐんと加速し、上で減速して止まる
        for (float t = 0f; t < rise && h.Alive && summoned == h; t += Time.deltaTime)
        {
            float k = t / rise;
            float e = k < 0.5f ? 4f * k * k * k : 1f - Mathf.Pow(-2f * k + 2f, 3f) / 2f;   // 3 乗の加速・減速
            float dip = -0.12f * Mathf.Sin(Mathf.Clamp01(k / 0.25f) * Mathf.PI);           // 飛び立つ前に少し沈む
            h.SetAlpha(1f);
            h.Position = Vector3.Lerp(Home() + SummonOffset, Home() + HoverOffset, e) + new Vector3(0f, dip, 0f);
            h.Scale = Mathf.Lerp(0.44f, 0.62f, e);   // 高いほど大きく（2026-12-10 召喚中は少し大きく）
            h.Tilt(0f);
            h.Flap(Mathf.Sin(t * 24f) * 46f);
            if (Random.value < 0.18f) FallingFeather.Spawn(h.Position, SkillFx.A(HawkTint, 0.7f), new Vector2(Random.Range(-0.4f, 0.4f), -0.4f), 0.5f);
            yield return null;
        }

        // ⑤ 上空で獲物を探す
        float search = Mathf.Max(0.15f, duration - lead - open - form - rise);
        Component target = PickTarget(null);
        lockTarget = target;
        if (target != null) StartCoroutine(LockOn(target, search * 0.9f));
        for (float t = 0f; t < search + 0.5f && h.Alive && summoned == h; t += Time.deltaTime)
        {
            h.Position = Home() + HoverOffset + new Vector3(0f, 0.05f * Mathf.Sin(t * 9f), 0f);
            h.Scale = 0.62f;
            h.Flap(Mathf.Sin(t * 12f) * 34f);
            if (target != null && !Dead(target))
            {
                Vector3 d = SkillEffects.PosOf(target) - h.Position;
                h.Tilt(Mathf.LerpAngle(0f, Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg - 90f, UiFx.OutCubic(Mathf.Clamp01(t / (search * 0.6f)))));
            }
            yield return null;
        }
    }

    protected override void OnChargeCancelled()
    {
        // すくんで取りやめた：鷹は羽にほどけ、輪は消える
        if (summoned != null && summoned.Alive)
        {
            FallingFeather.Scatter(summoned.Position, HawkTint, 6, 1.4f, 0.7f);
            summoned.Destroy();
        }
        summoned = null;
        if (warnMark != null) { warnMark.Close(); warnMark = null; }
        ShatterLock();
    }

    // ━━━ 放つ ━━━
    protected override void OnActivate()
    {
        SkillLevelData lv = LevelData;
        float damage = lv != null ? CalculateDamage(lv) : 30f;
        LightHawk hawk = summoned; summoned = null;
        if (IsEnemyCast)
        {
            damage *= enemyDamageScale;
            Transform t = NearestOpponent(range);
            if (t == null) { Dismiss(hawk); if (warnMark != null) warnMark.Close(); return; }
            if (BirdCaster) StartCoroutine(EnemyBodyDive(t, damage));
            else
            {
                Component c = t.GetComponent<PlayerController>();
                if (c == null) c = t;
                StartCoroutine(HawkDive(hawk, c, damage, 0, true));
            }
            return;
        }
        Component target = !Dead(lockTarget) ? lockTarget : PickTarget(null);
        lockTarget = null;
        if (target == null) { Dismiss(hawk); ShatterLock(); return; }
        StartCoroutine(HawkDive(hawk, target, damage, currentLevel >= 3 ? 1 : 0, false));
    }

    void Dismiss(LightHawk h)
    {
        if (h == null || !h.Alive) return;
        FallingFeather.Scatter(h.Position, HawkTint, 6, 1.4f, 0.7f);
        h.Destroy();
    }

    // 光の鷹が上がって、キラッ、突っ込んで、爪。extra：まだ狙える敵の数（Lv3〜は 1）
    IEnumerator HawkDive(LightHawk hawk, Component target, float damage, int extra, bool enemySide)
    {
        Vector3 tp = SkillEffects.PosOf(target);
        if (hawk == null || !hawk.Alive)
        {
            hawk = LightHawk.Create(hawkParts, hawkSprite, CasterPosition + (enemySide ? new Vector3(0f, 1.05f, 0f) : HoverOffset), 0.45f, HawkTint, HawkTint);
        }
        hawk.SetAlpha(1f); hawk.SetTint(HawkTint);

        // 足元の影（狙う所）：上がる間から薄く出て、降りるほど濃く大きく
        SpriteRenderer shadow = SkillFx.Make("DiveShadow", hawkSprite != null ? hawkSprite : SkillFx.Glow, tp, 0.5f, new Color(0f, 0f, 0f, 0f), "Shadow", 4);

        // ★ 2026-12-10 自分の鷹は、ためで浮上して獲物を探し終えている：
        //   助走（相手と逆へ少し下がり、羽を大きく開いてためる）→ 羽をしまって、加速しながら一直線に突進
        if (!enemySide)
        {
            Vector3 start = hawk.Position;
            Vector3 aim = SkillEffects.PosOf(target) - start;
            Vector3 back = start - (aim.sqrMagnitude > 0.0001f ? aim.normalized : Vector3.up) * 0.42f;
            StartCoroutine(Glint(hawk));
            for (float t = 0f; t < 0.16f && hawk.Alive; t += Time.deltaTime)
            {
                float k = t / 0.16f;
                if (!Dead(target)) aim = SkillEffects.PosOf(target) - hawk.Position;
                hawk.Position = Vector3.Lerp(start, back, 1f - (1f - k) * (1f - k));   // 下がる（だんだんゆっくり）
                hawk.Scale = Mathf.Lerp(0.62f, 0.66f, k);
                hawk.Tilt(Mathf.Atan2(aim.y, aim.x) * Mathf.Rad2Deg - 90f);
                hawk.Flap(Mathf.Lerp(20f, 48f, k));   // 羽を大きく開いてためる
                yield return null;
            }
            yield return Swoop(hawk, target, shadow, 0.14f, 0.66f, 0.4f, 3f);
        }
        else
        {
        // ① 上がる（0.28 秒）：羽ばたきながら、相手の方へ少し寄って大きくなる
        Vector3 from = hawk.Position;
        Vector3 apex = Vector3.Lerp(from, tp, 0.25f) + new Vector3(0f, 0.8f, 0f);
        Sound.Play(Sound.MeleeSwing, 0.5f);
        for (float t = 0f; t < 0.28f && hawk.Alive; t += Time.deltaTime)
        {
            float k = t / 0.28f;
            if (!Dead(target)) tp = SkillEffects.PosOf(target);
            hawk.Position = Vector3.Lerp(from, apex, UiFx.OutCubic(k));
            hawk.Scale = Mathf.Lerp(0.45f, 0.95f, k);
            hawk.Tilt(0f);
            hawk.Flap(Mathf.Sin(t * 30f) * 42f);
            if (Random.value < 0.25f) FallingFeather.Spawn(hawk.Position, SkillFx.A(HawkTint, 0.8f), new Vector2(Random.Range(-0.6f, 0.6f), -0.3f), 0.6f);
            PlaceShadow(shadow, tp, 0.35f + 0.2f * k, 0.12f + 0.1f * k);
            yield return null;
        }
        // ② 一番上で一瞬止まって、目がキラッ（0.1 秒）
        StartCoroutine(Glint(hawk));
        for (float t = 0f; t < 0.1f && hawk.Alive; t += Time.deltaTime)
        {
            if (!Dead(target)) tp = SkillEffects.PosOf(target);
            hawk.Flap(Mathf.Lerp(30f, 38f, t / 0.1f));
            PlaceShadow(shadow, tp, 0.55f, 0.25f);
            yield return null;
        }
        // ③ 一直線に突っ込む（0.15 秒）：羽をたたみ、残像と風の筋
        yield return Swoop(hawk, target, shadow, 0.15f, 0.95f, 0.45f);
        }
        if (shadow != null) Destroy(shadow.gameObject);
        tp = !Dead(target) ? SkillEffects.PosOf(target) : hawk.Position;

        // ④ 当たる
        if (!Dead(target))
        {
            SkillEffects.Damage(caster, target, damage);
            if (!enemySide) SkillEffects.Stun(caster, target, ClawStun(currentLevel));
            Claw(tp, hawk.Position - tp);
            StartCoroutine(HitStop(0.05f));
            CameraShake.Shake(0.07f, 0.12f);
        }
        if (enemySide && warnMark != null) { warnMark.Close(); warnMark = null; }
        if (!enemySide) ShatterLock();

        // ⑤ 跳ね上がって 1 回旋回（0.4 秒）。Lv3〜はこの間に次の敵へロックオン
        Component next = extra > 0 ? PickTarget(target) : null;
        if (next != null) StartCoroutine(LockOn(next, 0.3f));
        Vector3 center = tp + new Vector3(0f, 0.7f, 0f);
        Vector3 at = hawk.Position;
        for (float t = 0f; t < 0.4f && hawk.Alive; t += Time.deltaTime)
        {
            float k = t / 0.4f;
            float ang = -Mathf.PI * 0.5f + k * Mathf.PI * 2f;
            Vector3 orbit = center + new Vector3(Mathf.Cos(ang) * 0.5f, Mathf.Sin(ang) * 0.32f, 0f);
            hawk.Position = Vector3.Lerp(at, orbit, Mathf.Clamp01(k * 4f));
            hawk.Scale = Mathf.Lerp(0.4f, 0.48f, Mathf.Clamp01(k * 3f));   // 2026-12-10 突進の後は小さく（0.6〜0.8 → 0.4〜0.48）
            Vector3 vel = new Vector3(-Mathf.Sin(ang), Mathf.Cos(ang) * 0.64f, 0f);
            hawk.Tilt(Mathf.Atan2(vel.y, vel.x) * Mathf.Rad2Deg - 90f);
            hawk.Flap(Mathf.Sin(t * 26f) * 40f);
            yield return null;
        }
        if (next != null && !Dead(next) && hawk.Alive)
        {
            yield return HawkDiveAgain(hawk, next, damage * SecondRatio(currentLevel));
            yield break;
        }
        yield return Unravel(hawk);
    }

    // Lv3〜：旋回からそのまま次の敵へ（上がり直さず、短いキラッ）
    IEnumerator HawkDiveAgain(LightHawk hawk, Component target, float damage)
    {
        SpriteRenderer shadow = SkillFx.Make("DiveShadow", hawkSprite != null ? hawkSprite : SkillFx.Glow, SkillEffects.PosOf(target), 0.5f, new Color(0f, 0f, 0f, 0f), "Shadow", 4);
        Vector3 from = hawk.Position;
        Vector3 apex = from + new Vector3(0f, 0.4f, 0f);
        for (float t = 0f; t < 0.12f && hawk.Alive; t += Time.deltaTime)
        {
            float k = t / 0.12f;
            hawk.Position = Vector3.Lerp(from, apex, k);
            hawk.Scale = Mathf.Lerp(0.48f, 0.55f, k);
            hawk.Tilt(Mathf.LerpAngle(hawk.root.eulerAngles.z, 0f, k));
            hawk.Flap(Mathf.Sin(t * 30f) * 40f);
            if (!Dead(target)) PlaceShadow(shadow, SkillEffects.PosOf(target), 0.45f, 0.2f);
            yield return null;
        }
        StartCoroutine(Glint(hawk));
        yield return Swoop(hawk, target, shadow, 0.14f, 0.55f, 0.4f, 3f);
        if (shadow != null) Destroy(shadow.gameObject);
        if (!Dead(target))
        {
            Vector3 tp = SkillEffects.PosOf(target);
            SkillEffects.Damage(caster, target, damage);
            SkillEffects.Stun(caster, target, ClawStun(currentLevel));
            Claw(tp, hawk.Position - tp);
            StartCoroutine(HitStop(0.04f));
            CameraShake.Shake(0.05f, 0.1f);
        }
        ShatterLock();
        // 少し跳ね上がってからほどける
        Vector3 at = hawk.Position;
        for (float t = 0f; t < 0.18f && hawk.Alive; t += Time.deltaTime)
        {
            float k = t / 0.18f;
            hawk.Position = at + new Vector3(0f, 0.5f * UiFx.OutCubic(k), 0f);
            hawk.Scale = Mathf.Lerp(0.4f, 0.46f, k);
            hawk.Tilt(Mathf.LerpAngle(hawk.root.eulerAngles.z, 0f, k));
            hawk.Flap(Mathf.Sin(t * 26f) * 40f);
            yield return null;
        }
        yield return Unravel(hawk);
    }

    // 突っ込む：たたんだ羽・頭を相手へ・小さくなる（降りる）・残像と風の筋
    //   accel：速さの曲線（2＝今まで、3＝ゆっくり出て一気に加速）
    IEnumerator Swoop(LightHawk hawk, Component target, SpriteRenderer shadow, float dur, float scaleFrom, float scaleTo, float accel = 2f)
    {
        Vector3 from = hawk.Position;
        Vector3 tp = SkillEffects.PosOf(target);
        for (float t = 0f; t < dur && hawk.Alive; t += Time.deltaTime)
        {
            float k = t / dur;
            if (!Dead(target)) tp = SkillEffects.PosOf(target);
            Vector3 goal = tp + new Vector3(0f, 0.15f, 0f);
            Vector3 p = Vector3.Lerp(from, goal, Mathf.Pow(k, accel));
            Vector3 d = goal - from;
            hawk.Position = p;
            hawk.Scale = Mathf.Lerp(scaleFrom, scaleTo, k);
            hawk.Tilt(Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg - 90f);
            hawk.Fold(Mathf.Clamp01(k * 4f));   // ★ 2026-12-10 羽をしまって空気を切る形（体に沿わせて細く）
            if ((Time.frameCount & 1) == 0) hawk.Afterimage(HawkTint, 0.3f, 0.14f);
            Vector3 dn = d.sqrMagnitude > 0.0001f ? d.normalized : Vector3.down;
            Vector3 side = new Vector3(-dn.y, dn.x, 0f);
            for (int i = 0; i < 2; i++)
            {
                Vector3 s = p - dn * Random.Range(0.2f, 0.5f) + side * Random.Range(-0.3f, 0.3f);
                SkillFx.Beam(s, s - dn * 0.6f, SkillFx.A(Color.white, 0.7f), 0.12f, 0.04f);
            }
            PlaceShadow(shadow, tp, 0.55f + 0.35f * k, 0.25f + 0.35f * k);
            yield return null;
        }
        hawk.Position = tp + new Vector3(0f, 0.15f, 0f);
    }

    void PlaceShadow(SpriteRenderer shadow, Vector3 tp, float size, float alpha)
    {
        if (shadow == null) return;
        shadow.transform.position = tp + new Vector3(0f, -0.15f, 0f);
        float native = shadow.sprite != null ? Mathf.Max(0.0001f, shadow.sprite.bounds.size.x) : 1f;
        float s = size / native;
        shadow.transform.localScale = new Vector3(s, s * 0.5f, 1f);
        shadow.color = new Color(0f, 0f, 0f, alpha);
    }

    // 目がキラッ：十字のきらめきの腕を伸ばして縮める（回さない）
    IEnumerator Glint(LightHawk hawk)
    {
        SpriteRenderer s = SkillFx.Make("DiveGlint", PixelSpark.Star(2), hawk.HeadPos, 0.2f, Color.white, "Effect", 70);
        s.transform.localScale = Vector3.one;
        int[] arms = { 2, 4, 6, 7, 6, 4, 2 };
        for (float t = 0f; t < 0.14f && s != null; t += Time.deltaTime)
        {
            int i = Mathf.Clamp((int)(t / 0.14f * arms.Length), 0, arms.Length - 1);
            s.sprite = PixelSpark.Star(arms[i]);
            if (hawk.Alive) s.transform.position = hawk.HeadPos + new Vector3(0.06f, 0.02f, 0f);
            yield return null;
        }
        if (s != null) Destroy(s.gameObject);
    }

    // 爪の跡 3 本：少しずつずらして走る白い弧（ドットの弧の絵）・はじける輪・羽が散る
    void Claw(Vector3 at, Vector3 fromDir)
    {
        Sound.Play(Sound.EnemyHitCrit, 0.8f);
        float dirDeg = fromDir.sqrMagnitude > 0.0001f ? Mathf.Atan2(fromDir.y, fromDir.x) * Mathf.Rad2Deg : 90f;
        StartCoroutine(ClawMarks(at, dirDeg));
        SkillFx.Burst(at + new Vector3(0f, 0.2f, 0f), 0.3f, 1.5f, SkillFx.A(Color.white, 0.9f), 0.22f, SkillFx.Ring, "Effect", 61);
        SkillParticles.Burst(at + new Vector3(0f, 0.3f, 0f), color, 12, 2.5f, 0.45f, 0.09f, 0.2f);
        FallingFeather.Scatter(at + new Vector3(0f, 0.2f, 0f), SkillFx.A(HawkTint, 0.95f), 5, 1.8f, 0.8f);
    }

    IEnumerator ClawMarks(Vector3 at, float fromDeg)
    {
        // 来た向きと直角に 3 本並べ、来た向きへ引っかく
        float slash = fromDeg + 180f;
        Vector3 along = new Vector3(Mathf.Cos(slash * Mathf.Deg2Rad), Mathf.Sin(slash * Mathf.Deg2Rad), 0f);
        Vector3 side = new Vector3(-along.y, along.x, 0f);
        List<SpriteRenderer> marks = new List<SpriteRenderer>();
        List<float> born = new List<float>();
        float t = 0f;
        for (int i = 0; i < 3; i++)
        {
            Sprite sp = PixelArc.Get(18, 3, PixelArc.LengthStep(70f), PixelArc.HeadIndex(slash - 60f), 1);
            Vector3 p = at + side * ((i - 1) * 0.16f) + new Vector3(0f, 0.25f, 0f) - along * 0.1f;
            SpriteRenderer m = SkillFx.Make("DiveClaw", sp, p, 1f, Color.white, "Effect", 62);
            m.transform.localScale = Vector3.one;
            m.transform.position = new Vector3(Mathf.Round(p.x * 32f) / 32f, Mathf.Round(p.y * 32f) / 32f, 0f);
            m.enabled = false;
            marks.Add(m); born.Add(i * 0.03f);
        }
        while (t < 0.36f)
        {
            for (int i = 0; i < marks.Count; i++)
            {
                SpriteRenderer m = marks[i];
                if (m == null) continue;
                float a = t - born[i];
                m.enabled = a >= 0f;
                if (a < 0f) continue;
                float k = a / 0.3f;
                m.color = k < 0.15f ? Color.white : SkillFx.A(Color.Lerp(Color.white, color, Mathf.Clamp01((k - 0.15f) * 2f)), Mathf.Clamp01(1f - (k - 0.3f) / 0.7f));
            }
            t += Time.deltaTime;
            yield return null;
        }
        foreach (SpriteRenderer m in marks) if (m != null) Destroy(m.gameObject);
    }

    // 止め：当たった瞬間だけ時間をほぼ止める（ふつうの時間で数える）
    IEnumerator HitStop(float realSeconds)
    {
        object key = new object();
        SlowMotion.Request(key, 0.08f);
        yield return new WaitForSecondsRealtime(realSeconds);
        SlowMotion.Release(key);
    }

    // 終わり：光の羽にほどけて、羽がひらひら落ちる
    IEnumerator Unravel(LightHawk hawk)
    {
        if (hawk == null || !hawk.Alive) yield break;
        for (float t = 0f; t < 0.2f && hawk.Alive; t += Time.deltaTime)
        {
            float k = t / 0.2f;
            hawk.SetAlpha(1f - k);
            hawk.SetTint(Color.Lerp(HawkTint, Color.white, k));
            hawk.Flap(Mathf.Sin(t * 26f) * 40f);
            if (Random.value < 0.6f) FallingFeather.Spawn(hawk.Position + new Vector3(Random.Range(-0.3f, 0.3f), Random.Range(-0.1f, 0.2f), 0f),
                SkillFx.A(HawkTint, 0.95f), new Vector2(Random.Range(-0.8f, 0.8f), Random.Range(0f, 0.6f)), 1.0f);
            yield return null;
        }
        if (hawk.Alive) FallingFeather.Scatter(hawk.Position, SkillFx.A(Spark, 0.9f), 5, 1.2f, 1.1f);
        hawk.Destroy();
    }

    // 敵の鷹（動物）：自分が羽ばたいて浮き、満ちる輪のあとで体ごと急降下して戻る
    IEnumerator EnemyBodyDive(Transform target, float damage)
    {
        EnemyController self = caster is EnemySkillCaster ec ? ec.Enemy : null;
        if (self == null) yield break;
        SpriteRenderer shadow = SkillFx.Make("DiveHawkShadow", hawkSprite != null ? hawkSprite : SkillFx.Glow, target.position, 0.6f, new Color(0f, 0f, 0f, 0f), "Shadow", 4);
        Transform body = self.transform;
        Vector3 home = body.position;
        self.PauseMovement(0.1f + 0.2f + 0.45f + 0.2f);
        // 一瞬止まって（キラッの代わりに体が白く光る）
        for (float t = 0f; t < 0.1f && self != null && !self.IsDeadNow; t += Time.deltaTime)
        {
            if (target != null) PlaceShadow(shadow, target.position, 0.8f, 0.4f);
            yield return null;
        }
        if (shadow != null) Destroy(shadow.gameObject);
        if (self == null || self.IsDeadNow) { if (warnMark != null) warnMark.Close(); yield break; }
        Vector3 from = body.position;
        Vector3 to = target != null ? target.position : from;
        Vector3 dir = (to - from).normalized;
        Vector3 stop = to - dir * 0.35f;
        Sound.Play(Sound.MeleeSwing, 0.6f);
        for (float t = 0f; t < 0.2f && self != null && !self.IsDeadNow; t += Time.deltaTime)
        {
            float k = t / 0.2f;
            body.position = Vector3.Lerp(from, stop, k * k);
            Vector3 side = new Vector3(-dir.y, dir.x, 0f);
            Vector3 s = body.position - dir * 0.3f + side * Random.Range(-0.25f, 0.25f);
            SkillFx.Beam(s, s - dir * 0.6f, SkillFx.A(Color.white, 0.6f), 0.12f, 0.04f);
            yield return null;
        }
        if (warnMark != null) { warnMark.Close(); warnMark = null; }
        if (self == null || self.IsDeadNow) yield break;
        if (target != null && Vector2.Distance(body.position, target.position) < 1.2f)
        {
            Component c = target.GetComponent<PlayerController>();
            if (c != null) SkillEffects.Damage(caster, c, damage);
            Claw(target.position, body.position - target.position);
            CameraShake.Shake(0.08f, 0.12f);
        }
        Vector3 back = body.position;
        for (float t = 0f; t < 0.45f && self != null && !self.IsDeadNow; t += Time.deltaTime)
        {
            float k = t / 0.45f;
            body.position = Vector3.Lerp(back, home, 1f - (1f - k) * (1f - k));
            yield return null;
        }
    }

    protected override void OnDestroy()
    {
        if (summoned != null) summoned.Destroy();
        if (lockMark != null) Destroy(lockMark.gameObject);
        base.OnDestroy();
    }

    public override void Describe(List<(string label, string value)> o, SkillLevelData lv, int level)
    {
        o.Add(("出る時", $"画面の中に武器の輪（{weaponRing:0.#}）より遠い敵がいる時"));
        o.Add(("狙う", "距離を取る敵（弓・杖）→ 一番遠い敵"));
        o.Add(("ひるみ", Sec(ClawStun(level))));
        if (level >= 3) o.Add(("2 体目", $"旋回して次に遠い敵へ（{SecondRatio(level) * 100f:0}%）"));
    }
}
