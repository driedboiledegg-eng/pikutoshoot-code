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

    // ★ 2026-12-10 自分の鷹：自機の左後ろの二重の魔法陣で生まれ、自機の上空へ上がって獲物を探す
    //   （開発者「召喚の位置はプレイヤーの後ろで被さらない位置」「鷹の場所をプレイヤーの上空」「魔法陣と鷹はもう少し大きく」）
    //   輪が大きくなったので、真後ろだと自機に重なるか下の操作盤に隠れる。左後ろ（左下の表示にかからない高さ）にずらした
    static readonly Vector3 SummonOffset = new Vector3(-1.25f, -0.6f, 0f);
    static readonly Vector3 HoverOffset = new Vector3(0f, 1.25f, 0f);
    const float OuterDia = 2.0f, InnerDia = 1.0f, BuildScale = 0.6f, HoverScale = 0.8f;
    static readonly int[] BuildOrder = { 1, 0, 2, 3, 4 };              // 組み上がる順：体・尾・右の羽・左の羽・頭（部品の番号）
    static readonly float[] MarkAngles = { 0f, 72f, 144f, 216f, 288f };  // 外の輪の上で部品が生まれる所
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
            h.Flap(Mathf.Sin(t * 14f) * 30f);
            yield return null;
        }
    }

    // 自分の召喚（2026-12-10 開発者「パーツがバラバラで生成、カタカタと揺れて一人でに動き出す。くっついていって形ができる」
    //   「魔法陣を二重にして、外側がパーツの生成、内側が組み立てを担当しているように」）。ためを割合で使う：
    //   ① 4.5%：発動の知らせ（枠から自機へ光の筋）だけ
    //   ② 11%：外の輪（文字）を光のペンがなぞって描く → 輪の上の 5 つの印が灯る　③ 8%：内の輪（獣の模様）が描かれる
    //   ④ 10%：外の印から部品が 1 つずつ、ちらつきながら生まれる（生成）
    //   ⑤ 10%：部品がカタカタ揺れる（止まったり動いたり。だんだん強く）
    //   ⑥ 31%：内の輪から光の糸が伸びて、部品がひとりでにぎくしゃく這い寄る（進んで止まって、回りながら）→ 体 → 尾 → 羽 → 頭 の順にくっつく。
    //          くっつくたびに震えて、内の輪がカチッと回って光る
    //   ⑦ 4.5%：全体がぶるっと震え、羽を大きく広げて光る。外の輪から閉じる
    //   ⑧ 12.5%：羽をばたつかせて、加速しながら自機の上空へまっすぐ浮上（内の輪もふっと消える）
    //   ⑨ 残り：上空で獲物を探す（狙いの輪がカチッ・頭を相手へ）→ 放つ（HawkDive：下がってから突進）
    IEnumerator PlayerSummon(float D)
    {
        if (summoned != null) summoned.Destroy();
        summoned = null;
        Transform follow = CasterTransform;
        Vector3 Home() => follow != null ? follow.position : CasterPosition;
        float lead = D * 0.045f, outerT = D * 0.11f, innerT = D * 0.08f, gen = D * 0.10f, rattle = D * 0.10f, build = D * 0.31f, done = D * 0.045f, rise = D * 0.125f;
        for (float t = 0f; t < lead; t += Time.deltaTime) yield return null;

        // ② ③ 二重の輪を描く
        Vector3 c = Snap(Home() + SummonOffset);
        SummonCircleFx outer = SummonCircleFx.Spawn(c, OuterDia, SkillFx.A(color, 0.9f), MagicCircleTextures.Style.Rune, outerT, MarkAngles);
        outerFx = outer;
        for (float t = 0f; t < outerT * 0.7f && outer != null; t += Time.deltaTime) yield return null;
        SummonCircleFx inner = SummonCircleFx.Spawn(c, InnerDia, SkillFx.A(HawkTint, 0.9f), MagicCircleTextures.Style.Beast, innerT, null, 0f, "Shadow", 9);
        inner.SetSpin(-26f);
        innerFx = inner;
        for (float t = 0f; t < outerT * 0.3f + innerT; t += Time.deltaTime) yield return null;

        // ④〜⑥ 生成・カタカタ・ひとりでに動いてくっつく
        LightHawk h = LightHawk.Create(hawkParts, hawkSprite, c, BuildScale, Color.white, HawkTint, "Effect", 60);
        summoned = h;
        h.SetAlpha(1f);
        int n = h.PartCount;
        Vector3[] born = new Vector3[n];
        Vector2[] jit = new Vector2[n];
        float[] rot0 = new float[n], rotJ = new float[n], shake = new float[n];
        bool[] alive = new bool[n], stuck = new bool[n];
        for (int j = 0; j < n; j++) rot0[j] = Random.Range(45f, 110f) * (Random.value < 0.5f ? -1f : 1f);
        float total = gen + rattle + build;
        for (float t = 0f; t < total && h.Alive && summoned == h; t += Time.deltaTime)
        {
            h.Position = c; h.Scale = BuildScale; h.Tilt(0f); h.Flap(-12f);
            for (int j = 0; j < n; j++)
            {
                int i = n == BuildOrder.Length ? BuildOrder[j] : j;
                Vector3 home = h.PartHome(i);
                float birth = gen * j / Mathf.Max(1, n);
                if (t < birth) { h.PlacePart(i, home, 0f, 0f); continue; }
                if (!alive[j])
                {
                    alive[j] = true;
                    born[j] = outer != null && outer.MarkCount > 0 ? outer.MarkPos(j % outer.MarkCount) : c + (Vector3)(Random.insideUnitCircle.normalized * OuterDia * 0.45f);
                    if (outer != null) outer.LightMark(j % Mathf.Max(1, outer.MarkCount));
                    SkillFx.Burst(born[j], 0.1f, 0.7f, SkillFx.A(Color.white, 0.9f), 0.18f);
                    SkillParticles.Burst(born[j], SkillFx.A(HawkTint, 0.9f), 6, 1.2f, 0.3f, 0.05f);
                }
                float age = t - birth;
                // 生まれたては、ちらついて実体が定まらない
                float a = age < 0.28f ? (Random.value < 0.5f ? 0.15f : 0.95f) : (Random.value < 0.03f ? 0.45f : 1f);
                float s0 = gen + rattle + build * (0.13f * j);
                float s1 = s0 + build * 0.42f;
                Vector3 pos; float rot;
                if (t < s0)
                {
                    // カタカタ：止まったり動いたり（揺れを毎フレームは変えない）。だんだん強く
                    float amp = 0.02f + 0.035f * Mathf.Clamp01((t - gen) / Mathf.Max(0.01f, rattle));
                    if (Random.value < 0.5f) { jit[j] = Random.insideUnitCircle * amp; rotJ[j] = Random.Range(-14f, 14f); }
                    pos = born[j] + (Vector3)jit[j];
                    rot = rot0[j] + rotJ[j];
                }
                else if (t < s1)
                {
                    // ひとりでにぎくしゃく這い寄る：4 回に分けて、進んで（速く）止まって（震える）
                    float k = (t - s0) / (s1 - s0);
                    float f = k * 4f; int st = Mathf.Min(3, Mathf.FloorToInt(f)); float fr = f - st;
                    float hop = UiFx.InOut(Mathf.Clamp01(fr / 0.45f));
                    float p = Mathf.Clamp01((st + hop) / 4f);
                    Vector3 dir = home - born[j];
                    Vector3 side = new Vector3(-dir.y, dir.x, 0f).normalized;
                    bool pausing = fr > 0.45f;
                    if (pausing && Random.value < 0.6f) { jit[j] = Random.insideUnitCircle * 0.02f; rotJ[j] = Random.Range(-8f, 8f); }
                    else if (!pausing) { jit[j] = Vector2.zero; rotJ[j] = Mathf.Sin(t * 40f + j) * 6f; }
                    pos = Vector3.Lerp(born[j], home, p) + side * Mathf.Sin(p * Mathf.PI) * 0.18f * (j % 2 == 0 ? 1f : -1f) + (Vector3)jit[j];
                    rot = Mathf.Lerp(rot0[j], 0f, p * p) + rotJ[j];
                    // 内の輪から伸びる光の糸（引き寄せている）
                    if ((Time.frameCount & 1) == j % 2 && Random.value < 0.85f)
                        SkillFx.Beam(c, pos, SkillFx.A(Color.Lerp(HawkTint, Color.white, 0.4f), Random.Range(0.25f, 0.6f)), 0.07f, 0.025f);
                }
                else
                {
                    if (!stuck[j])
                    {
                        stuck[j] = true; shake[j] = 0.2f;
                        if (inner != null) inner.Ratchet(36f);
                        SkillFx.Burst(home, 0.1f, 0.55f, SkillFx.A(Color.white, 0.85f), 0.14f);
                        SkillParticles.Burst(home, SkillFx.A(HawkTint, 0.9f), 5, 1.2f, 0.25f, 0.05f);
                        CameraShake.Shake(0.015f, 0.06f);
                    }
                    shake[j] = Mathf.Max(0f, shake[j] - Time.deltaTime);
                    float sk = shake[j] / 0.2f;
                    pos = home + (Vector3)(Random.insideUnitCircle * 0.05f * sk);
                    rot = Random.Range(-10f, 10f) * sk;
                }
                h.PlacePart(i, Snap(pos), rot, a);
            }
            yield return null;
        }
        if (!h.Alive || summoned != h) yield break;

        // ⑦ 組み上がった：ぶるっと震えて、羽を大きく広げて光る。外の輪から閉じる
        h.ResetParts();
        StartCoroutine(Glint(h));
        if (outer != null) { outer.Flash(); outer.Close(0.55f); }
        if (inner != null) inner.Flash();
        SkillFx.Burst(c, 0.5f, 2.0f, SkillFx.A(HawkTint, 0.9f), 0.3f);
        SkillFx.Burst(c, 1.0f, 1.6f, SkillFx.A(Color.white, 0.5f), 0.25f, SkillFx.Glow);
        for (float t = 0f; t < done && h.Alive && summoned == h; t += Time.deltaTime)
        {
            float k = t / done;
            h.Position = c + (Vector3)(Random.insideUnitCircle * 0.04f * (1f - k));
            h.Scale = BuildScale;
            h.Flap(Mathf.LerpUnclamped(-30f, 48f, UiFx.OutBack(k)));
            yield return null;
        }

        // ⑧ 浮上：羽ばたきで一度沈んでから、3 乗で加速・減速してまっすぐ自機の上空へ
        bool innerClosed = false;
        for (float t = 0f; t < rise && h.Alive && summoned == h; t += Time.deltaTime)
        {
            float k = t / rise;
            float e = k < 0.5f ? 4f * k * k * k : 1f - Mathf.Pow(-2f * k + 2f, 3f) / 2f;
            Vector3 up = (Home() + HoverOffset) - c;
            Vector3 dip = -up.normalized * 0.14f * Mathf.Sin(Mathf.Clamp01(k / 0.25f) * Mathf.PI);
            h.Position = Vector3.Lerp(c, Home() + HoverOffset, e) + dip;
            h.Scale = Mathf.Lerp(BuildScale, HoverScale, e);
            h.Tilt(Mathf.Atan2(up.y, up.x) * Mathf.Rad2Deg - 90f);
            h.Flap(Mathf.Sin(t * 24f) * 46f);
            if (!innerClosed && k > 0.35f && inner != null) { innerClosed = true; inner.Close(0.4f); }
            if (Random.value < 0.18f) FallingFeather.Spawn(h.Position, SkillFx.A(HawkTint, 0.7f), new Vector2(Random.Range(-0.4f, 0.4f), -0.4f), 0.5f);
            yield return null;
        }
        if (!innerClosed && inner != null) inner.Close(0.3f);

        // ⑨ 上空で獲物を探す
        float search = Mathf.Max(0.15f, D - lead - outerT - innerT - total - done - rise);
        Component target = PickTarget(null);
        lockTarget = target;
        if (target != null) StartCoroutine(LockOn(target, search * 0.9f));
        float tilt0 = h.Alive ? h.root.eulerAngles.z : 0f;
        for (float t = 0f; t < search + 0.5f && h.Alive && summoned == h; t += Time.deltaTime)
        {
            h.Position = Home() + HoverOffset + new Vector3(0f, 0.05f * Mathf.Sin(t * 9f), 0f);
            h.Scale = HoverScale;
            h.Flap(Mathf.Sin(t * 12f) * 34f);
            float goal = 0f;
            if (target != null && !Dead(target)) { Vector3 d = SkillEffects.PosOf(target) - h.Position; goal = Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg - 90f; }
            h.Tilt(Mathf.LerpAngle(tilt0, goal, UiFx.OutCubic(Mathf.Clamp01(t / (search * 0.6f)))));
            yield return null;
        }
    }

    static Vector3 Snap(Vector3 p) => new Vector3(Mathf.Round(p.x * 32f) / 32f, Mathf.Round(p.y * 32f) / 32f, 0f);

    protected override void OnChargeCancelled()
    {
        if (outerFx != null) { outerFx.Close(0.25f); outerFx = null; }
        if (innerFx != null) { innerFx.Close(0.25f); innerFx = null; }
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
                hawk.Scale = Mathf.Lerp(HoverScale, HoverScale * 1.06f, k);
                hawk.Tilt(Mathf.Atan2(aim.y, aim.x) * Mathf.Rad2Deg - 90f);
                hawk.Flap(Mathf.Lerp(20f, 48f, k));   // 羽を大きく開いてためる
                yield return null;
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
