using UnityEngine;

// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
// ★ 2026-12-26 1 章の「近づいて斬る」村人たちの動き（docs/CHAPTER1_REWORK.md §33-1）
//   見回り兵の槍（File）  ：足並みをそろえて縦一列。突くのは先頭だけ。先頭が倒れたら、次が 1 歩詰めて構える
//   農民（Row）           ：畝を耕すように横一列。1 歩ごとに沈む重い足。代わる代わる打ち下ろし、鍬が土に刺さってしばらく抜けない
//   草刈りの娘（Stalk）   ：草の束のふりで沈む → 低いまま弧を描いて横へ滑る、のくり返し。すっと立って刈り、下がってまた沈む
//   名もなき民（Huddle）  ：固まって来て、間合いの外で震える。1 人が踏み出すと続く。仲間が倒れると一瞬すくむ
//   前ぶれは姿の形だけ（地面の印・新しい色は足さない）。攻撃の間は歩かない
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
public partial class EnemyController
{
    public bool IsFolk => moveStyle >= EnemyMoveStyle.File;
    float FolkStop => moveStyle switch { EnemyMoveStyle.File => 1.55f, EnemyMoveStyle.Row => 1.2f, EnemyMoveStyle.Stalk => 1.05f, _ => 0.76f };

    // 見た目（CodeFigureView が読む）
    public float FolkLow { get; private set; }       // 沈んでいる深さ（0〜1。草刈りの娘）
    public float FolkStuck { get; private set; } = -1f;   // 鍬が刺さっている進み（0〜1。していない間は -1）
    public bool FolkShiver { get; private set; }     // 間合いの外で震えている（名もなき民）
    public bool FolkFlinch => Time.time < flinchUntil;    // 仲間が倒れて、すくんでいる
    public bool FolkStagger { get; private set; }    // 体当たりの後、よろけて戻っている

    CodeFigureView folkView; EnemyMeleeWeapon folkWeapon; EnemyNaturalAttack folkBite; EnemyVisualController folkVisual; bool folkReady;
    float folkTimer, flinchUntil; bool folkSwung, wasHead; int folkState, folkBites; float folkSide, folkAngle;

    void FolkSetup()
    {
        folkReady = true; folkWeapon = GetComponentInChildren<EnemyMeleeWeapon>(); folkBite = GetComponent<EnemyNaturalAttack>(); folkVisual = GetComponent<EnemyVisualController>();
        float dx = transform.position.x - MoveTargetPos.x;   // 出た側へ回り込む（交差しない）
        folkSide = Mathf.Abs(dx) > 0.35f ? -Mathf.Sign(dx) : (encircleSide++ & 1) == 0 ? 1f : -1f; folkAngle = folkSide * Random.Range(50f, 95f); folkTimer = 0f;
        if (moveStyle == EnemyMoveStyle.Row && folkWeapon != null) folkWeapon.damageScale *= 1.25f;   // 回数が減ったぶん、1 発が重い
        wasHead = formation == null || formation.IsHead(this);
    }

    // 攻撃を始めてよいか（EnemyMeleeWeapon が聞く）
    public bool FolkMayStrike()
    {
        if (!IsFolk) return true;
        if (FolkStuck >= 0f || FolkFlinch || Vector2.Distance(transform.position, MoveTargetPos) > FolkStop + 0.3f) return false;
        switch (moveStyle)
        {
            case EnemyMoveStyle.File: return (formation == null || formation.IsHead(this)) && folkTimer <= 0f;
            case EnemyMoveStyle.Row: return formation == null || Time.time - formation.lastStrike > RowBeat;
            case EnemyMoveStyle.Stalk: return folkState == 2 && folkTimer <= 0f;
        }
        return true;
    }
    public float FolkLungeGap => moveStyle == EnemyMoveStyle.File ? 1.3f : 0.9f;   // 踏み込んだ時に空ける間。槍は長いので遠くから突く
    public void FolkStruck() { folkSwung = true; if (formation != null) formation.lastStrike = Time.time; }
    const float RowBeat = 2.5f, StuckTime = 0.85f;   // 横一列は、この間をあけて 1 人ずつ打つ

    // 足の運びに合わせて進む：足が着いている間は遅く、踏み出す時に速い（0〜1 の heavy が大きいほど重い）
    float StepPace(float heavy)
    {
        if (folkView == null) folkView = CodeFigureView.For(this);
        return folkView == null ? 1f : Mathf.Lerp(1f, 0.32f + 1.35f * Mathf.Abs(Mathf.Sin(folkView.StepPhase * Mathf.PI)), heavy);
    }

    // 自分で動いたら true
    bool UpdateFolk()
    {
        if (!IsFolk) return false;
        if (!folkReady) FolkSetup();
        folkTimer -= Time.deltaTime;
        if (folkSwung && (folkVisual == null || !folkVisual.GetHeldSwing(0, out _)))   // 攻撃が終わった
        {
            folkSwung = false;
            if (moveStyle == EnemyMoveStyle.File && folkWeapon != null && formation != null) folkWeapon.HurryAttack(Mathf.Min(0.6f, 0.3f * formation.Behind(this)));   // 後ろに続くほど、休まず突く（突くのは先頭だけなので、その分の手数）
            if (moveStyle == EnemyMoveStyle.Row) { FolkStuck = 0f; if (folkWeapon != null) folkWeapon.DelayAttack(1f); }
            else if (moveStyle == EnemyMoveStyle.Stalk) { folkState = 3; folkTimer = 0.34f; }
        }
        Vector2 p = MoveTargetPos; float r = Vector2.Distance(transform.position, p);
        switch (moveStyle)
        {
            case EnemyMoveStyle.File: MoveFile(p, r); break;
            case EnemyMoveStyle.Row: MoveRow(p, r); break;
            case EnemyMoveStyle.Stalk: MoveStalk(p, r); break;
            default: MoveHuddle(p, r); break;
        }
        return true;
    }

    // ── 見回り兵の槍 ──
    const float FileGap = 0.75f;
    void MoveFile(Vector2 p, float r)
    {
        bool head = formation == null || formation.IsHead(this);
        if (head && !wasHead) { folkTimer = 0.45f; if (folkWeapon != null) folkWeapon.HurryAttack(0.6f); }   // 先頭が倒れた：1 歩詰めて、すぐ構える
        wasHead = head;
        // 後ろの兵：すぐ前の兵から、決まった間を保つ。前が突いている間は、つられて出ない
        EnemyController front = head ? null : formation.InFront(this);
        if (front != null)
        {
            if (front.folkSwung) return;
            float want = Vector2.Distance(front.transform.position, p) + FileGap;
            if (r < want - 0.08f) { if (r > 0.01f) transform.position = InView(transform.position + (Vector3)(((Vector2)transform.position - p) / r) * 0.5f * Time.deltaTime); return; }
            if (r < want) return;
        }
        if (r <= FolkStop) return;
        float dy = transform.position.y - p.y; Vector2 goal = dy > 3.2f ? new Vector2(transform.position.x, p.y) : p;
        RunTo(goal, CurrentSpeed * (folkTimer > 0f ? 2.6f : StepPace(0.55f) * 1.08f), 0f);
    }

    // ── 農民 ──
    void MoveRow(Vector2 p, float r)
    {
        if (FolkStuck >= 0f)
        {
            FolkStuck += Time.deltaTime / StuckTime;
            if (FolkStuck < 1f) return;
            FolkStuck = -1f;
        }
        Separate();
        float off = formation != null ? formationOffsetX : 0f, stop = FolkStop;
        Vector2 goal = p + new Vector2(off, Mathf.Sqrt(Mathf.Max(0.16f, stop * stop - off * off)));
        if (transform.position.y < p.y - 0.4f) goal = p;   // 横や下から来た時は、まっすぐ
        else if (transform.position.y - p.y > 3.2f) goal.x = transform.position.x;
        if (Vector2.Distance(transform.position, goal) < 0.06f || (goal == p && r <= stop)) return;
        RunTo(goal, CurrentSpeed * StepPace(1f) * 1.16f, 0f);
    }

    // ── 草刈りの娘 ── 0＝沈んで止まる 1＝低く滑る 2＝立ち上がって刈る 3＝半歩下がる
    void MoveStalk(Vector2 p, float r)
    {
        float low = 0f;
        Vector2 v = (Vector2)transform.position - p; float now = Vector2.SignedAngle(Vector2.up, v);
        bool there = r <= 1.75f && Mathf.Abs(Mathf.DeltaAngle(now, folkAngle)) < 24f;
        switch (folkState)
        {
            case 0:
                low = 1f;
                if (folkTimer > 0f) break;
                if (r <= FolkStop + 0.12f) { if (folkWeapon != null && folkWeapon.Ready && FolkStriking() < 2 && Mathf.Abs(Time.time - stalkRose) > 0.7f) { folkState = 2; folkTimer = 0.32f; stalkRose = Time.time; } }
                else { folkState = 1; folkTimer = there ? 0.45f : Random.Range(0.6f, 0.85f); }
                break;
            case 1:
                low = 0.72f;
                Separate();
                float ease = Mathf.Clamp01(folkTimer / 0.18f);
                if (there) { if (r > FolkStop) RunTo(p, CurrentSpeed * 2.4f * (0.3f + 0.7f * ease), 0f); else folkTimer = 0f; }
                else
                {
                    float next = Mathf.MoveTowardsAngle(now, folkAngle, 34f), want = Mathf.Max(1.5f, r - 1.3f);
                    RunTo(p + (Vector2)(Quaternion.Euler(0f, 0f, next) * Vector2.up) * want, CurrentSpeed * 2.4f * (0.3f + 0.7f * ease), 0f);
                }
                if (folkTimer <= 0f) { folkState = 0; folkTimer = r <= 2f ? 0.3f : Random.Range(0.5f, 0.8f); }
                break;
            case 2:   // すっと立つ。刈るのは EnemyMeleeWeapon（FolkMayStrike）
                if (folkTimer < -1.2f) { folkState = 0; folkTimer = 0.2f; }
                break;
            default:
                if (r < 1.7f && r > 0.01f) transform.position = InView(transform.position + (Vector3)(v / r) * 1.7f * Time.deltaTime);
                if (folkTimer <= 0f) { folkState = 0; folkTimer = 0.6f; }
                break;
        }
        FolkLow = Mathf.MoveTowards(FolkLow, low, Time.deltaTime * 6f);
    }
    static float stalkRose = -10f;   // 最後に誰かが立ち上がった時刻（2 人が同じ瞬間に刈らない）
    int FolkStriking()
    {
        int n = 0;
        foreach (EnemyController e in Active) if (e != null && e != this && !e.isDead && e.moveStyle == moveStyle && (e.folkState == 2 || e.folkSwung)) n++;
        return n;
    }

    // ── 名もなき民 ── 0＝固まって来る 1＝震えて待つ 2＝踏み出す 3＝体当たり 4＝よろけて戻る
    const float HuddleRing = 1.75f; float steppedAt = -10f; static float huddleStep = -10f;   // 最後に誰かが踏み出した時刻
    void MoveHuddle(Vector2 p, float r)
    {
        FolkShiver = folkState == 1 && !FolkFlinch; FolkStagger = folkState == 4;
        if (FolkFlinch)   // すくんで、半歩下がる
        {
            if (r > 0.01f && r < HuddleRing + 0.5f) transform.position = InView(transform.position + (Vector3)(((Vector2)transform.position - p) / r) * 0.75f * Time.deltaTime);
            if (folkState == 2) { folkState = 1; folkTimer = 0.5f; }
            return;
        }
        switch (folkState)
        {
            case 0:
                Separate(); Cohere();
                RunTo(p, CurrentSpeed * 1.12f, 0f);
                if (r <= HuddleRing) { folkState = 1; folkTimer = Random.Range(0.45f, 1f); }
                break;
            case 1:
                Separate();
                if (r > HuddleRing + 0.7f) { folkState = 0; break; }
                if (folkBite == null || !folkBite.Ready) break;
                bool lead = false; int going = 0;
                foreach (EnemyController e in Active)
                {
                    if (e == null || e == this || e.isDead || e.moveStyle != EnemyMoveStyle.Huddle) continue;
                    if (e.folkState == 2 || e.folkState == 3) going++;
                    float since = Time.time - e.steppedAt; if (since > 0.22f && since < 1.2f && Vector2.Distance(transform.position, e.transform.position) < 2.8f) lead = true;
                }
                if (going < 2 && (lead || folkTimer <= 0f && Mathf.Abs(Time.time - huddleStep) > 3.2f)) { folkState = 2; folkTimer = 1.2f; steppedAt = huddleStep = Time.time; folkBites = folkBite.Done; }
                break;
            case 2:
                RunTo(p, 2.3f * (CurrentSpeed / Mathf.Max(0.1f, moveSpeed)), 0f);
                if (r <= FolkStop) { folkState = 3; folkTimer = 1.5f; }
                else if (folkTimer <= 0f) folkState = 0;
                break;
            case 3:
                if (folkBite.Done != folkBites || folkTimer <= 0f) { folkState = 4; folkTimer = 0.6f; }
                break;
            default:
                if (r > 0.01f && r < HuddleRing) transform.position = InView(transform.position + (Vector3)(((Vector2)transform.position - p) / r) * (0.5f + 2.4f * Mathf.Clamp01(folkTimer / 0.6f)) * Time.deltaTime);
                if (folkTimer <= 0f) { folkState = 1; folkTimer = Random.Range(0.3f, 0.9f); }
                break;
        }
    }

    // 仲間が倒れた：近くの名もなき民は、一瞬すくむ（体当たりの途中は止まらない）
    void FolkMateDied()
    {
        if (moveStyle != EnemyMoveStyle.Huddle) return;
        foreach (EnemyController e in Active)
            if (e != null && e != this && !e.isDead && e.moveStyle == EnemyMoveStyle.Huddle && e.folkState != 3 && Vector2.Distance(e.transform.position, transform.position) < 2.4f) e.flinchUntil = Time.time + Random.Range(0.45f, 0.65f);
    }
}
