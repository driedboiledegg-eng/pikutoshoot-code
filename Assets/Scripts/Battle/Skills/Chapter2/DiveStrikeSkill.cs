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
    protected override float PlayerChargeTime => 3.4f;   // ★ 2026-12-10 ×1.3 ≒ 4.4 秒：二重の魔法陣を描く・部品が生まれてカタカタ揺れ、ひとりでに動いてくっつく・浮上・探す（開発者「召喚系は時間をかけていい。かっこよさを追求」）
    protected override EnemyPartsVisual.SkillPose EnemyPose => BirdCaster ? EnemyPartsVisual.SkillPose.Soar : EnemyPartsVisual.SkillPose.Beckon;
    protected override float DefaultEnemyWindup => BirdCaster ? 0.75f : 0.65f;   // 2026-12-10 鷹 0.5 → 0.75（×1.7 ≒ 1.3 秒。長い助走で下がるため）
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
    Transform enemyTarget;   // 敵：ためを始めた時に狙った相手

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
            enemyTarget = t;   // ★ 2026-12-16 放つ時に探し直さない（鷹はためで 2 下がるので、6 の中から外れて不発になっていた）
            if (t != null) warnMark = SkillFx.WarnRing(t.position, 0.55f, SkillFx.WarnColor(color), duration, t);
            if (!BirdCaster) StartCoroutine(Summon(CasterPosition + new Vector3(0f, 1.05f, 0f), duration, CasterTransform, new Vector3(0f, 1.05f, 0f)));
            else birdRetreat = StartCoroutine(BirdRetreat(duration));
        }
        return c;
    }

    // ★ 2026-12-10 自分の鷹：自機の左後ろの二重の魔法陣で生まれ、自機の上空へ上がって獲物を探す
    //   （開発者「召喚の位置はプレイヤーの後ろで被さらない位置」「鷹の場所をプレイヤーの上空」「魔法陣と鷹はもう少し大きく」）
    //   輪が大きくなったので、真後ろだと自機に重なるか下の操作盤に隠れる。左後ろ（左下の表示にかからない高さ）にずらした
    static readonly Vector3 SummonOffset = new Vector3(-1.25f, -0.6f, 0f);
    static readonly Vector3 HoverOffset = new Vector3(0f, 1.25f, 0f);
    const float OuterDia = 2.0f, InnerDia = 1.0f, BuildScale = 0.6f, HoverScale = 0.8f;
    // 組み上がる順（部品の番号）。関節のある鷹：体・尾・右の内・左の内・右の外・左の外・頭／前の鷹：体・尾・右の羽・左の羽・頭
    static readonly int[] BuildOrder7 = { 1, 0, 2, 3, 4, 5, 6 };
    static readonly int[] BuildOrder5 = { 1, 0, 2, 3, 4 };
    // 外の輪の上で部品が生まれる所（ペン先が通った順に生まれる）
    static float[] MarkAnglesFor(int n) { float[] a = new float[n]; for (int i = 0; i < n; i++) a[i] = (i + 0.5f) * 360f / n; return a; }
    SummonCircleFx outerFx, innerFx;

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
            h.Beat(t * 14f, 30f);
            yield return null;
        }
    }

    // 自分の召喚（2026-12-10 開発者）。魔法陣は黄色だけ（スキルの色）。ためを割合で使う：
    //   ① 4.5%：発動の知らせ（枠から自機へ光の筋）だけ
    //   ② 22%：外の輪（文字・時計回り）を光のペンがなぞって描く。ペン先が印を通るたびに、そこから部品が 1 つずつちらつきながら生まれる（生成）
    //   ③ 8%：生まれた部品がカタカタ揺れる（止まったり動いたり、だんだん強く）
    //   ④ 34%：内の輪（獣・反時計回り）が描かれ始める。描き上がるまでに、部品が磁石に引かれるように内へ吸い寄せられ
    //          （揺れが止まって少し下がる → だんだん速く → くっつく瞬間に跳ね返って止まる）、体 → 尾 → 内の羽 → 外の羽 → 頭 の順にくっつく
    //   ⑤ 5%：組み上がる：ぶるっと震えて羽を広げて光る。2 つの輪の回りが速まっていく
    //   ⑥ 14%：羽ばたいて、加速しながら自機の上空へまっすぐ浮上　⑦ 残り：上空で獲物を探す
    //   放つと（HawkDive）：下がってから突進。突進と同時に内の輪が弾け、外の輪は鷹の部品が消えるのと一緒に縮んで消える
    IEnumerator PlayerSummon(float D)
    {
        if (summoned != null) summoned.Destroy();
        summoned = null;
        Transform follow = CasterTransform;
        Vector3 Home() => follow != null ? follow.position : CasterPosition;
        float lead = D * 0.045f, outerT = D * 0.22f, rattle = D * 0.08f, build = D * 0.34f, done = D * 0.05f, rise = D * 0.14f;
        for (float t = 0f; t < lead; t += Time.deltaTime) yield return null;

        Vector3 c = Snap(Home() + SummonOffset);
        LightHawk h = LightHawk.Create(hawkParts, hawkSprite, c, BuildScale, Color.white, HawkTint, "Effect", 60);
        summoned = h;
        h.SetAlpha(1f);
        int n = h.PartCount;
        int[] order = n == 7 ? BuildOrder7 : n == 5 ? BuildOrder5 : null;
        SummonCircleFx outer = SummonCircleFx.Spawn(c, OuterDia, SkillFx.A(color, 0.9f), MagicCircleTextures.Style.Rune, outerT, MarkAnglesFor(n));
        outerFx = outer;
        SummonCircleFx inner = null;

        Vector3[] born = new Vector3[n];
        Vector2[] jit = new Vector2[n];
        float[] bornAt = new float[n], rot0 = new float[n], rotJ = new float[n], shake = new float[n];
        bool[] alive = new bool[n], stuck = new bool[n];
        for (int j = 0; j < n; j++) rot0[j] = Random.Range(45f, 120f) * (Random.value < 0.5f ? -1f : 1f);
        float total = outerT + rattle + build;
        for (float t = 0f; t < total && h.Alive && summoned == h; t += Time.deltaTime)
        {
            h.Position = c; h.Scale = BuildScale; h.Tilt(0f); h.Flap(-12f);
            // ④ 内の輪（反時計回り）：描き上がるまでの間に組み上がる
            if (inner == null && t >= outerT + rattle)
            {
                inner = SummonCircleFx.Spawn(c, InnerDia, SkillFx.A(color, 0.9f), MagicCircleTextures.Style.Beast, build, null, 0f, "Shadow", 9, ccw: true);
                inner.SetSpin(26f);
                innerFx = inner;
            }
            for (int j = 0; j < n; j++)
            {
                int i = order != null ? order[j] : j;
                Vector3 home = h.PartHome(i);
                if (!alive[j])
                {
                    // ② ペン先が印を通ったら、そこから生まれる
                    if (outer == null || !outer.PenPassed(j)) { h.PlacePart(i, home, 0f, 0f); continue; }
                    alive[j] = true; bornAt[j] = t;
                    born[j] = outer.MarkPos(j);
                    outer.LightMark(j);
                    SkillFx.Burst(born[j], 0.1f, 0.7f, SkillFx.A(Color.white, 0.9f), 0.18f);
                    SkillParticles.Burst(born[j], SkillFx.A(color, 0.9f), 6, 1.2f, 0.3f, 0.05f);
                }
                float age = t - bornAt[j];
                // 生まれたては、ちらついて実体が定まらない
                float a = age < 0.28f ? (Random.value < 0.5f ? 0.15f : 0.95f) : (Random.value < 0.025f ? 0.5f : 1f);
                float m0 = outerT + rattle + build * 0.62f * j / Mathf.Max(1, n);   // 引かれ始める時
                float m1 = m0 + build * 0.36f;                                    // くっつく時
                Vector3 pull = home - born[j];
                Vector3 pullN = pull.sqrMagnitude > 0.0001f ? pull.normalized : Vector3.up;
                Vector3 pos; float rot;
                if (t < m0)
                {
                    // ③ カタカタ：止まったり動いたり（毎フレームは変えない）。生まれてからだんだん強く
                    float amp = 0.015f + 0.035f * Mathf.Clamp01(age / 0.7f);
                    if (Random.value < 0.5f) { jit[j] = Random.insideUnitCircle * amp; rotJ[j] = Random.Range(-14f, 14f); }
                    pos = born[j] + (Vector3)jit[j];
                    rot = rot0[j] + rotJ[j];
                }
                else if (t < m1)
                {
                    // ④ 磁石に引かれる：揺れが止まって少し下がり（ためる）→ だんだん速く吸い寄せられる。向きは早めにそろっていく
                    float k = (t - m0) / (m1 - m0);
                    float back = k < 0.16f ? Mathf.Sin(k / 0.16f * Mathf.PI) * 0.06f : 0f;
                    float k2 = Mathf.Clamp01((k - 0.16f) / 0.84f);
                    float p = Mathf.Pow(k2, 2.6f);
                    Vector3 side = new Vector3(-pullN.y, pullN.x, 0f) * ((j % 2 == 0) ? 1f : -1f);
                    pos = Vector3.Lerp(born[j], home, p) - pullN * back + side * Mathf.Sin(p * Mathf.PI) * 0.08f;
                    if (k < 0.16f) pos += (Vector3)(Random.insideUnitCircle * 0.008f);   // 引かれ始めの小さな震え
                    rot = rot0[j] * (1f - UiFx.OutCubic(Mathf.Clamp01(k * 1.25f)));
                    // 引いている光の線（磁力の線）：内の輪の真ん中から、薄くちらつく
                    if (Time.frameCount % 3 == j % 3)
                        SkillFx.Beam(c, pos, SkillFx.A(Color.Lerp(color, Color.white, 0.4f), Random.Range(0.15f, 0.4f)), 0.07f, 0.02f);
                }
                else
                {
                    if (!stuck[j])
                    {
                        stuck[j] = true; shake[j] = 0.16f;
                        if (inner != null) inner.Ratchet(360f / Mathf.Max(1, n));
                        SkillFx.Burst(home, 0.1f, 0.55f, SkillFx.A(Color.white, 0.85f), 0.14f);
                        SkillParticles.Burst(home, SkillFx.A(color, 0.9f), 5, 1.2f, 0.25f, 0.05f);
                        CameraShake.Shake(0.012f, 0.05f);
                    }
                    // くっついた瞬間：引かれた勢いで少し行き過ぎて、ばねのように戻る
                    shake[j] = Mathf.Max(0f, shake[j] - Time.deltaTime);
                    float sk = shake[j] / 0.16f;
                    pos = home + pullN * 0.05f * Mathf.Sin((1f - sk) * Mathf.PI * 2f) * sk;
                    rot = 0f;
                }
                h.PlacePart(i, Snap(pos), rot, a);
            }
            yield return null;
        }
        if (!h.Alive || summoned != h) yield break;

        // ⑤ 組み上がった：ぶるっと震えて、羽を大きく広げて光る。2 つの輪の回りが速まっていく
        h.ResetParts();
        StartCoroutine(Glint(h));
        if (outer != null) { outer.Flash(); outer.SpinTo(170f, 160f); }
        if (inner != null) { inner.Flash(); inner.SpinTo(300f, 260f); }
        SkillFx.Burst(c, 0.5f, 2.0f, SkillFx.A(HawkTint, 0.9f), 0.3f);
        SkillFx.Burst(c, 1.0f, 1.6f, SkillFx.A(Color.white, 0.5f), 0.25f, SkillFx.Glow);
        for (float t = 0f; t < done && h.Alive && summoned == h; t += Time.deltaTime)
        {
            float k = t / done;
            h.Position = c + (Vector3)(Random.insideUnitCircle * 0.04f * (1f - k));
            h.Scale = BuildScale;
            h.Flap(Mathf.LerpUnclamped(-30f, 40f, UiFx.OutBack(k)));
            yield return null;
        }

        // ⑥ 浮上：羽ばたきで一度沈んでから、3 乗で加速・減速してまっすぐ自機の上空へ
        for (float t = 0f; t < rise && h.Alive && summoned == h; t += Time.deltaTime)
        {
            float k = t / rise;
            float e = k < 0.5f ? 4f * k * k * k : 1f - Mathf.Pow(-2f * k + 2f, 3f) / 2f;
            Vector3 up = (Home() + HoverOffset) - c;
            Vector3 dip = -up.normalized * 0.14f * Mathf.Sin(Mathf.Clamp01(k / 0.25f) * Mathf.PI);
            h.Position = Vector3.Lerp(c, Home() + HoverOffset, e) + dip;
            h.Scale = Mathf.Lerp(BuildScale, HoverScale, e);
            h.Tilt(Mathf.Atan2(up.y, up.x) * Mathf.Rad2Deg - 90f);
            h.Beat(t * 17f, 46f);
            if (Random.value < 0.18f) FallingFeather.Spawn(h.Position, SkillFx.A(HawkTint, 0.7f), new Vector2(Random.Range(-0.4f, 0.4f), -0.4f), 0.5f);
            yield return null;
        }

        // ⑦ 上空で獲物を探す
        float search = Mathf.Max(0.15f, D - lead - total - done - rise);
        Component target = PickTarget(null);
        lockTarget = target;
        if (target != null) StartCoroutine(LockOn(target, search * 0.9f));
        float tilt0 = h.Alive ? h.root.eulerAngles.z : 0f;
        for (float t = 0f; t < search + 0.5f && h.Alive && summoned == h; t += Time.deltaTime)
        {
            h.Position = Home() + HoverOffset + new Vector3(0f, 0.05f * Mathf.Sin(t * 9f), 0f);
            h.Scale = HoverScale;
            h.Beat(t * 11f, 34f);
            float goal = 0f;
            if (target != null && !Dead(target)) { Vector3 d = SkillEffects.PosOf(target) - h.Position; goal = Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg - 90f; }
            h.Tilt(Mathf.LerpAngle(tilt0, goal, UiFx.OutCubic(Mathf.Clamp01(t / (search * 0.6f)))));
            yield return null;
        }
    }

    // 魔法陣を閉じる（取りやめ・相手がいない時）
    void CloseCircles(float seconds)
    {
        if (innerFx != null) { innerFx.Close(seconds); innerFx = null; }
        if (outerFx != null) { outerFx.Close(seconds); outerFx = null; }
    }

    static Vector3 Snap(Vector3 p) => new Vector3(Mathf.Round(p.x * 32f) / 32f, Mathf.Round(p.y * 32f) / 32f, 0f);

    protected override void OnChargeCancelled()
    {
        if (birdRetreat != null) { StopCoroutine(birdRetreat); birdRetreat = null; }
        CloseCircles(0.25f);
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
            Transform t = enemyTarget != null && enemyTarget.gameObject.activeInHierarchy ? enemyTarget : NearestOpponent(range + 3f);
            enemyTarget = null;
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
        if (!IsEnemyCast) CloseCircles(0.4f);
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
                hawk.Scale = Mathf.Lerp(HoverScale, HoverScale * 1.06f, k);
                hawk.Tilt(Mathf.Atan2(aim.y, aim.x) * Mathf.Rad2Deg - 90f);
                hawk.Flap(Mathf.Lerp(20f, 48f, k));   // 羽を大きく開いてためる
                yield return null;
            }
            // 突進と同時に内の輪が弾ける
            if (innerFx != null)
            {
                SkillParticles.Burst(innerFx.transform.position, SkillFx.A(color, 0.95f), 14, 2.6f, 0.35f, 0.06f);
                innerFx.Burst(); innerFx = null;
            }
            yield return Swoop(hawk, target, shadow, 0.14f, HoverScale * 1.06f, 0.42f, 3f);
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
            hawk.Beat(t * 30f, 42f);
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
            hawk.Beat(t * 26f, 40f);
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
            hawk.Beat(t * 30f, 40f);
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
            hawk.Beat(t * 26f, 40f);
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
        // ★ 2026-12-10 自分の鷹：部品がばらばらにほどけて消え、外の輪も一緒に縮んで消える
        if (!IsEnemyCast && hawk.PartCount > 1)
        {
            const float Dur = 0.5f;
            if (outerFx != null) { outerFx.Close(Dur); outerFx = null; }
            int n = hawk.PartCount;
            Vector3[] dir = new Vector3[n]; float[] spin = new float[n];
            for (int i = 0; i < n; i++) { dir[i] = (Vector3)Random.insideUnitCircle.normalized * Random.Range(0.3f, 0.6f); spin[i] = Random.Range(-200f, 200f); }
            for (float t = 0f; t < Dur && hawk.Alive; t += Time.deltaTime)
            {
                float k = t / Dur;
                hawk.Flap(10f);
                for (int i = 0; i < n; i++)
                {
                    Vector3 home = hawk.PartHome(i);
                    float e = UiFx.OutCubic(k);
                    hawk.PlacePart(i, home + dir[i] * e + new Vector3(0f, -0.15f * k * k, 0f), spin[i] * e, (1f - k) * (Random.value < 0.15f ? 0.4f : 1f));
                }
                if (Random.value < 0.4f) SkillParticles.Burst(hawk.Position, SkillFx.A(HawkTint, 0.8f), 2, 1.0f, 0.3f, 0.05f);
                yield return null;
            }
            hawk.Destroy();
            yield break;
        }
        for (float t = 0f; t < 0.2f && hawk.Alive; t += Time.deltaTime)
        {
            float k = t / 0.2f;
            hawk.SetAlpha(1f - k);
            hawk.SetTint(Color.Lerp(HawkTint, Color.white, k));
            hawk.Beat(t * 26f, 40f);
            if (Random.value < 0.6f) FallingFeather.Spawn(hawk.Position + new Vector3(Random.Range(-0.3f, 0.3f), Random.Range(-0.1f, 0.2f), 0f),
                SkillFx.A(HawkTint, 0.95f), new Vector2(Random.Range(-0.8f, 0.8f), Random.Range(0f, 0.6f)), 1.0f);
            yield return null;
        }
        if (hawk.Alive) FallingFeather.Scatter(hawk.Position, SkillFx.A(Spark, 0.9f), 5, 1.2f, 1.1f);
        hawk.Destroy();
    }

    // ★ 2026-12-10 敵の鷹（動物）の急降下（開発者「羽ばたいて後ろに下がる → 狙いを定めて羽をたたんで突進 → 大きく羽を羽ばたいて離脱」）
    //   ため：素早く羽ばたきながら（構え Spread）、相手と逆へ大きく下がる（2 マス・ための 65%）→ 残りは止まって狙う（満ちる輪）
    //   放つ：羽をたたんで一瞬ためる（0.14 秒）→ 加速しながら一直線に突進（0.22 秒・残像と風の筋）→ 爪
    //        → 大きくゆっくり羽ばたいて、来た方へ弧を描いて大きく離れて上がる（1.5 秒・約 3 マス）
    //   2026-12-10 開発者「急降下の距離が短いと迫力がない。助走の距離を長く、離脱もかなり長めに」
    Coroutine birdRetreat;
    IEnumerator BirdRetreat(float duration)
    {
        EnemyController self = caster is EnemySkillCaster ec ? ec.Enemy : null;
        if (self == null) yield break;
        Transform body = self.transform;
        Transform target = NearestOpponent(range);
        Vector3 from = body.position;
        Vector3 away = target != null ? (from - target.position) : Vector3.up;
        away = away.sqrMagnitude > 0.0001f ? away.normalized : Vector3.up;
        Vector3 to = from + away * 2.0f;
        float back = duration * 0.65f;
        for (float t = 0f; t < back && self != null && !self.IsDeadNow; t += Time.deltaTime)
        {
            body.position = Vector3.Lerp(from, to, UiFx.OutCubic(t / back));
            yield return null;
        }
        birdRetreat = null;
    }

    IEnumerator EnemyBodyDive(Transform target, float damage)
    {
        EnemyController self = caster is EnemySkillCaster ec ? ec.Enemy : null;
        if (self == null) yield break;
        if (birdRetreat != null) { StopCoroutine(birdRetreat); birdRetreat = null; }
        EnemyPartsVisual parts = self.GetComponent<EnemyPartsVisual>();
        SpriteRenderer shadow = SkillFx.Make("DiveHawkShadow", hawkSprite != null ? hawkSprite : SkillFx.Glow, target.position, 0.6f, new Color(0f, 0f, 0f, 0f), "Shadow", 4);
        Transform body = self.transform;
        Vector3 home = body.position;
        const float Aim = 0.14f, Dash = 0.22f, Leave = 1.5f;
        self.PauseMovement(Aim + Dash + Leave + 0.1f);
        // 狙いを定めて、羽をたたむ（体を少し引いてためる）
        if (parts != null) parts.SetBirdFold(1f, Aim + Dash + 0.04f);
        Vector3 dir0 = target != null ? (target.position - home).normalized : Vector3.down;
        for (float t = 0f; t < Aim && self != null && !self.IsDeadNow; t += Time.deltaTime)
        {
            float k = t / Aim;
            body.position = home - dir0 * 0.12f * Mathf.Sin(k * Mathf.PI * 0.5f);
            if (target != null) PlaceShadow(shadow, target.position, 0.6f + 0.2f * k, 0.25f + 0.15f * k);
            yield return null;
        }
        if (self == null || self.IsDeadNow) { if (shadow != null) Destroy(shadow.gameObject); if (warnMark != null) warnMark.Close(); yield break; }
        // 突進：加速しながら一直線（残像と風の筋）
        Vector3 from = body.position;
        Vector3 to = target != null ? target.position : from;
        Vector3 dir = (to - from).sqrMagnitude > 0.0001f ? (to - from).normalized : Vector3.down;
        Vector3 stop = to - dir * 0.35f;
        Sound.Play(Sound.MeleeSwing, 0.6f);
        SpriteRenderer[] srs = self.GetComponentsInChildren<SpriteRenderer>();
        for (float t = 0f; t < Dash && self != null && !self.IsDeadNow; t += Time.deltaTime)
        {
            float k = t / Dash;
            body.position = Vector3.Lerp(from, stop, Mathf.Pow(k, 2.4f));
            Vector3 side = new Vector3(-dir.y, dir.x, 0f);
            Vector3 sp = body.position - dir * 0.3f + side * Random.Range(-0.25f, 0.25f);
            SkillFx.Beam(sp, sp - dir * 0.6f, SkillFx.A(Color.white, 0.6f), 0.12f, 0.04f);
            if ((Time.frameCount & 1) == 0)
                foreach (SpriteRenderer sr in srs) if (sr != null && sr.enabled && sr.sprite != null && sr.color.a > 0.1f && sr.transform.parent != body) SkillFx.Afterimage(sr, 0.3f, 0.14f, new Color(1f, 0.85f, 0.95f), -2);
            if (target != null) PlaceShadow(shadow, target.position, 0.8f + 0.3f * k, 0.4f + 0.2f * k);
            yield return null;
        }
        if (shadow != null) Destroy(shadow.gameObject);
        if (warnMark != null) { warnMark.Close(); warnMark = null; }
        if (self == null || self.IsDeadNow) yield break;
        if (target != null && Vector2.Distance(body.position, target.position) < 1.2f)
        {
            Component c = target.GetComponent<PlayerController>();
            if (c != null) SkillEffects.Damage(caster, c, damage);
            Claw(target.position, body.position - target.position);
            CameraShake.Shake(0.08f, 0.12f);
        }
        // 離脱：羽を大きくゆっくり羽ばたいて、来た方へ離れて上がる（羽ばたくたびにぐっと進む）
        if (parts != null) { parts.SetBirdFold(0f, 0.01f); parts.SetBirdFlap(1.5f, 64f, Leave); }
        Vector3 hit = body.position;
        Vector3 sideL = new Vector3(-dir.y, dir.x, 0f) * (Random.value < 0.5f ? -1f : 1f);
        Vector3 exit = hit - dir * 3.0f + sideL * 0.6f;
        for (float t = 0f; t < Leave && self != null && !self.IsDeadNow; t += Time.deltaTime)
        {
            float k = t / Leave;
            float surge = Mathf.Clamp01(k + 0.05f * Mathf.Sin(k * Mathf.PI * 2f * 2.4f));   // 打ち下ろしのたびにぐっと進む
            float e = UiFx.OutCubic(surge);
            body.position = Vector3.Lerp(hit, exit, e) + sideL * 0.5f * Mathf.Sin(e * Mathf.PI);   // 弧を描いて離れる
            if (Random.value < 0.12f) FallingFeather.Spawn(body.position, new Color(0.55f, 0.4f, 0.6f, 0.8f), new Vector2(Random.Range(-0.4f, 0.4f), -0.3f), 0.5f);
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
