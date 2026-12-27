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
    float FolkStop => closing ? CloseStop : moveStyle switch { EnemyMoveStyle.File => 1.55f, EnemyMoveStyle.Row => 1.2f, EnemyMoveStyle.Stalk => 1.05f, EnemyMoveStyle.Huddle => 0.76f, EnemyMoveStyle.Sentry => 4f, EnemyMoveStyle.Hewer => 3f, EnemyMoveStyle.Snipe => 4.8f, EnemyMoveStyle.Harpoon => 3.3f, EnemyMoveStyle.Guard => 1.15f, EnemyMoveStyle.Lookout => 3f, EnemyMoveStyle.Tend => 0.85f, _ => 4.5f };

    // 見た目（CodeFigureView が読む）
    public float FolkLow { get; private set; }       // 沈んでいる深さ（0〜1。草刈りの娘）
    public float FolkStuck { get; private set; } = -1f;   // 鍬が刺さっている進み（0〜1。していない間は -1）
    public bool FolkShiver { get; private set; }     // 間合いの外で震えている（名もなき民）
    public bool FolkFlinch => Time.time < flinchUntil;    // 仲間が倒れて、すくんでいる
    public bool FolkStagger { get; private set; }    // 体当たりの後、よろけて戻っている

    // ★ 2026-12-27 近くで戦う仲間がいなくなって CloseAfter 秒たつと、離れて戦う敵も歩いて寄ってくる
    //   （自機は動けないので、近接の武器だけだと遠くに残った敵に届かず、先へ進めなかった。docs/CHAPTER1_REWORK.md §38-2）
    bool closing; float loneFor; const float CloseStop = 1.6f, CloseAfter = 3f;
    public bool FolkClosing => closing;
    bool KeepsFar => IsFolkGunner && moveStyle != EnemyMoveStyle.Hewer || moveStyle == EnemyMoveStyle.Tend;
    void WatchAlone()
    {
        if (closing || moveStyle == EnemyMoveStyle.Tend || !KeepsFar) return;   // 聖職者は、ひとりになるともとから寄る
        foreach (EnemyController e in Active)
            if (e != null && e != this && !e.isDead && !e.isObjective && !e.IsCharmed && !e.KeepsFar) { loneFor = 0f; return; }
        loneFor += Time.deltaTime;
        if (loneFor > CloseAfter && (folkVisual == null || folkVisual.GetHeldWindup(0) <= 0.01f)) { closing = true; if (folkState == 2) folkState = 1; }   // 撃つ構えの途中では歩き出さない
    }

    CodeFigureView folkView; EnemyMeleeWeapon folkWeapon; EnemyNaturalAttack folkBite; EnemyVisualController folkVisual; bool folkReady;
    float folkTimer, flinchUntil; bool folkSwung, wasHead; int folkState, folkBites; float folkSide, folkAngle;

    void FolkSetup()
    {
        folkReady = true; folkWeapon = GetComponentInChildren<EnemyMeleeWeapon>(); folkBite = GetComponent<EnemyNaturalAttack>(); folkVisual = GetComponent<EnemyVisualController>();
        float dx = transform.position.x - MoveTargetPos.x;   // 出た側へ回り込む（交差しない）
        folkSide = Mathf.Abs(dx) > 0.35f ? -Mathf.Sign(dx) : (encircleSide++ & 1) == 0 ? 1f : -1f; folkAngle = folkSide * Random.Range(50f, 95f); folkTimer = 0f;
        if (moveStyle == EnemyMoveStyle.Row && folkWeapon != null) folkWeapon.damageScale *= 1.25f;   // 回数が減ったぶん、1 発が重い
        if (moveStyle == EnemyMoveStyle.Guard && folkWeapon != null) folkWeapon.damageScale *= 2f;   // 壁なので、それでも弱い
        wasHead = formation == null || formation.IsHead(this);
        if (KeepsFar && IsFolkGunner) farPost = FreePost(dx);
    }

    // 離れて戦う敵の持ち場（自機から見た角度。左・真ん中・右）：先にいる仲間と、いちばん離れた所。同じなら出た側
    float farPost;
    float FreePost(float dx)
    {
        float best = 0f, most = -1f;
        foreach (float a in dx < 0f ? new[] { 23f, -23f, 0f } : new[] { -23f, 23f, 0f })   // 角度は左がプラス
        {
            float near = 90f;
            foreach (EnemyController e in Active) if (e != null && e != this && !e.isDead && e.folkReady && e.IsFolkGunner && e.KeepsFar) near = Mathf.Min(near, Mathf.Abs(e.farPost - a));
            if (near > most + 1f) { most = near; best = a; }
        }
        return best;
    }
    // 持ち場へ歩く先。上から来る時だけ（横や下にいる時は、まっすぐ自機へ）
    Vector2 FarGoal(Vector2 p) => transform.position.y > p.y + 1f ? p + (Vector2)(Quaternion.Euler(0f, 0f, moveStyle == EnemyMoveStyle.Snipe ? farPost * 0.7f : farPost) * Vector2.up) * (FolkStop - 0.1f) : p;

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

    // ★ 2026-12-27 ルチア：村長が立っている間は、夫の斜め後ろに付く（前へ出て、夫の構えを隠さない）
    EnemyController husband; float husbandCheck, mateSide;
    bool StandBehindMate()
    {
        if (profile == null || profile.entranceAct != BossEntranceActKind.Prayer || CodeFigureView.For(this) == null) return false;
        if ((husbandCheck -= Time.deltaTime) <= 0f)
        {
            husbandCheck = 0.5f; husband = null;
            foreach (EnemyController e in Active) if (e != null && !e.isDead && e.profile != null && e.profile.entranceAct == BossEntranceActKind.SwordDraw && CodeFigureView.For(e) != null) { husband = e; break; }
        }
        if (husband == null || husband.isDead) return false;
        Vector2 me = transform.position, he = husband.transform.position, p = MoveTargetPos; float side = me.x - he.x;
        if (mateSide == 0f || Mathf.Abs(side) > 0.9f) mateSide = side < 0f ? -1f : 1f;
        Vector2 spot = he + new Vector2(mateSide * 1.5f, 0.9f), away = spot - p; float far = Mathf.Max(1f, keepDistanceRange * 0.8f);
        if (away.magnitude < far) spot = p + (away.sqrMagnitude > 0.01f ? away.normalized : Vector2.up) * far;
        Vector2 to = (Vector2)InView(spot) - me; float d = to.magnitude;
        if (d > 0.12f) transform.position += (Vector3)(to / d) * Mathf.Min(d, CurrentSpeed * Mathf.Clamp(d * 0.8f, 0.25f, 1f) * Time.deltaTime);
        return true;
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
            else if (moveStyle == EnemyMoveStyle.Guard) shieldDown = true;
        }
        WatchAlone();
        // 離れて戦う敵どうしは、立っている間も重ならないように横へずれる（撃つ構えの間は動かない）
        if (KeepsFar && FolkReload < 0f && Time.time > prayUntil && (folkVisual == null || folkVisual.GetHeldWindup(0) <= 0.01f)) Separate();
        Vector2 p = MoveTargetPos; float r = Vector2.Distance(transform.position, p);
        switch (moveStyle)
        {
            case EnemyMoveStyle.File: MoveFile(p, r); break;
            case EnemyMoveStyle.Row: MoveRow(p, r); break;
            case EnemyMoveStyle.Stalk: MoveStalk(p, r); break;
            case EnemyMoveStyle.Sentry: MoveSentry(p, r); break;
            case EnemyMoveStyle.Hewer: MoveHewer(p, r); break;
            case EnemyMoveStyle.Whirler: MoveWhirler(p, r); break;
            case EnemyMoveStyle.Guard: MoveGuard(p, r); break;
            case EnemyMoveStyle.Tend: MoveTend(p, r); break;
            case EnemyMoveStyle.Lookout: MoveLookout(p, r); break;
            case EnemyMoveStyle.Snipe: case EnemyMoveStyle.Harpoon: MovePost(p, r); break;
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

    // ━━━ 離れて撃つ 3 体（docs/CHAPTER1_REWORK.md §33-3）━━━
    //   見回り兵の弓：2 本撃つごとに、同じ遠さのまま横へ移る（移っている間は撃たない）
    //   木こり      ：投げるたびに 2 歩近づく。3 本投げると、しゃがんで背の薪から斧を抜き直す（叩きどころ）
    //   羊飼い      ：いちばん後ろで紐を回す。前に仲間がいれば、その陰へ。回している間に当てられると石が軽くなる
    public bool IsFolkGunner => moveStyle >= EnemyMoveStyle.Sentry;
    public float FolkReload { get; private set; } = -1f;   // 木こりが抜き直している進み（0〜1。していない間は -1）
    public float FolkFumble => Mathf.Clamp01((fumbleUntil - Time.time) / 0.35f);   // 羊飼いが当てられて、紐が乱れている（1→0）
    EnemyWeapon folkGun; int folkShots; float hewR = 3f, fumbleUntil = -1f;
    const float ReloadTime = 1.6f;

    public bool FolkMayShoot()
    {
        if (!folkReady || FolkReload >= 0f || movementPauseTimer > 0f) return false;
        return folkState == 1 && folkTimer <= 0f;
    }
    public void FolkShot() => folkShots++;

    void GunSetup() { if (folkGun != null) return; folkGun = GetComponentInChildren<EnemyWeapon>(); if (folkGun != null) folkGun.cooldownScale = moveStyle == EnemyMoveStyle.Sentry ? 0.45f : moveStyle == EnemyMoveStyle.Hewer ? 1.08f : moveStyle == EnemyMoveStyle.Snipe ? 3f : moveStyle == EnemyMoveStyle.Harpoon ? 1.05f : IsLookout ? 1.25f : 1f; }

    // 0＝近づく 1＝立って撃つ 2＝横へ移る
    void MoveSentry(Vector2 p, float r)
    {
        GunSetup(); Vector2 v = (Vector2)transform.position - p; float now = Vector2.SignedAngle(Vector2.up, v);
        switch (folkState)
        {
            case 0:
                Separate(); RunTo(FarGoal(p), CurrentSpeed * StepPace(0.3f) * 1.1f, 0f);
                if (r <= FolkStop) { folkState = 1; folkTimer = 0.35f; }
                break;
            case 1:
                if (r > FolkStop + 0.8f) { folkState = 0; break; }
                if (folkShots >= 2) { folkShots = 0; folkState = 2; folkTimer = 1.15f; folkAngle = NextPost(p, now); }
                break;
            default:
                Separate(); Arc(p, folkAngle, FolkStop, CurrentSpeed * 1.9f * Mathf.Clamp01(0.35f + folkTimer * 2f));
                if (folkTimer <= 0f || Mathf.Abs(Mathf.DeltaAngle(now, folkAngle)) < 1.5f) { folkState = 1; folkTimer = Mathf.Max(0f, folkTimer) + 1.4f; }   // 立ち止まって、灯りが静まってから
                break;
        }
    }
    // 次に立つ所：近づいて斬る仲間がいればその真後ろ。いなければ左右を代わる代わる（画面の端へは行かない）
    float NextPost(Vector2 p, float now)
    {
        if (Mathf.Abs(now) > 60f) return Mathf.Sign(now) * 40f;
        EnemyController m = Shelter(p, 3f);
        if (m != null) { float a = Vector2.SignedAngle(Vector2.up, (Vector2)m.transform.position - p); if (Mathf.Abs(a) < 34f && Mathf.Abs(Mathf.DeltaAngle(now, a)) > 6f) return a; }
        folkSide = now > 14f ? -1f : now < -14f ? 1f : -folkSide;
        return Mathf.Clamp(now + folkSide * Random.Range(15f, 20f), -28f, 28f);
    }
    // 自機との間にいる、いちばん近い仲間（within より自機に近い敵だけ）
    EnemyController Shelter(Vector2 p, float within)
    {
        EnemyController best = null; float d = 99f;
        foreach (EnemyController e in Active)
        {
            if (e == null || e == this || e.isDead || e.isObjective || e.IsCharmed || e.KeepsFar || Vector2.Distance(e.transform.position, p) > within || e.transform.position.y < p.y + 0.5f) continue;
            float q = Vector2.Distance(e.transform.position, transform.position); if (q < d) { d = q; best = e; }
        }
        return best;
    }

    // ★ 2026-12-27 狩人・漁師：持ち場まで来たら、そこから動かない。漁師は、投げた銛を綱でたぐり戻すまで次を投げられない
    const float HaulTime = 1.5f;
    void MovePost(Vector2 p, float r)
    {
        GunSetup(); bool harpoon = moveStyle == EnemyMoveStyle.Harpoon;
        if (FolkReload >= 0f) { FolkReload += Time.deltaTime / HaulTime; if (FolkReload < 1f) return; FolkReload = -1f; folkTimer = 0.3f; }
        if (folkShots > 0) { folkShots = 0; if (harpoon) { FolkReload = 0f; return; } folkTimer = 0.6f; }
        if (r > FolkStop + (folkState == 1 ? 0.7f : 0f)) { folkState = 0; Separate(); RunTo(FarGoal(p), CurrentSpeed * StepPace(harpoon ? 0.7f : 0.3f) * 1.1f, 0f); return; }
        if (folkState == 0) { folkState = 1; folkTimer = harpoon ? 0.35f : 0.7f; }   // 着いてすぐは撃たない（狩人は伏せて、茂みになってから）
    }

    void MoveHewer(Vector2 p, float r)
    {
        GunSetup();
        if (FolkReload >= 0f) { FolkReload += Time.deltaTime / ReloadTime; if (FolkReload < 1f) return; FolkReload = -1f; folkTimer = 0.25f; }
        if (folkShots >= 3) { folkShots = 0; folkBites = 0; FolkReload = 0f; if (folkGun != null) folkGun.DelayAttack(ReloadTime); return; }
        if (folkShots != folkBites) { folkBites = folkShots; if (folkShots > 0) hewR = Mathf.Max(1.8f, hewR - 0.45f); }   // 投げたら、2 歩近づく
        if (r > hewR) { Separate(); RunTo(p, CurrentSpeed * StepPace(0.9f) * (folkState == 1 ? 1.35f : 1.1f), 0f); }
        if (r <= FolkStop + 0.1f && folkState == 0) { folkState = 1; folkTimer = 0.3f; }
        if (folkState == 1 && r > hewR + 0.1f) folkTimer = Mathf.Max(folkTimer, 0.2f);   // 歩いている間は投げない
    }

    void MoveWhirler(Vector2 p, float r)
    {
        GunSetup();
        if (r > FolkStop + (folkState == 1 ? 0.7f : 0f)) { folkState = 0; Separate(); RunTo(FarGoal(p), CurrentSpeed * StepPace(0.5f) * 1.1f, 0f); return; }
        if (folkState == 0) { folkState = 1; folkTimer = 0.3f; }
        if (folkShots > 0) { folkShots = 0; folkTimer = 1.1f; return; }   // かがんで石を拾う
        EnemyController m = Shelter(p, 3.4f); if (m == null) return;
        float now = Vector2.SignedAngle(Vector2.up, (Vector2)transform.position - p), a = Mathf.Clamp(Vector2.SignedAngle(Vector2.up, (Vector2)m.transform.position - p), -26f, 26f);
        if (Mathf.Abs(Mathf.DeltaAngle(now, a)) > 5f) Arc(p, a, Mathf.Min(r, FolkStop), CurrentSpeed * 0.7f);   // 回しながら、ゆっくり仲間の陰へ
    }

    // ━━━ 守る 2 体（docs/CHAPTER1_REWORK.md §33-5）━━━
    //   盾持ち  ：撃つ仲間・治す仲間と自機の間に立ち、横へ動けばついて行く。1 回受け止めると、次に防げるまで盾が下がる
    //   見張り番：いちばん後ろで、自分と近くの仲間へ来る弾を石で落とす。来ない時だけ撃つ。石は 2 個。使い切ると、かがんで拾う
    bool shieldDown; EnemyController folkMate; float mateCheck;
    public bool FolkOpen => shieldDown && folkWeapon != null && !folkWeapon.Ready;   // 盾が下がっている（この間は防げない）
    public void FolkBlocked() { if (moveStyle != EnemyMoveStyle.Guard) return; shieldDown = true; if (folkWeapon != null) folkWeapon.DelayAttack(1f); }   // 受け止めた後は、いつもより 1 秒長く下がる

    // 守る仲間：離れて戦う仲間のうち近い者。ほかの盾持ちが付いている仲間は後回し
    EnemyController PickMate()
    {
        EnemyController best = null; float d = 99f;
        foreach (EnemyController e in Active)
        {
            if (e == null || e == this || e.isDead || e.isObjective || e.IsCharmed || !(e.IsFolkGunner || e.movementType == EnemyMovementType.KeepDistance)) continue;
            float q = Vector2.Distance(e.transform.position, transform.position); if (q > 5f) continue;
            foreach (EnemyController o in Active) if (o != null && o != this && !o.isDead && o.moveStyle == EnemyMoveStyle.Guard && o.folkMate == e) { q += 4f; break; }
            if (q < d) { d = q; best = e; }
        }
        return best;
    }
    void MoveGuard(Vector2 p, float r)
    {
        if (shieldDown && folkWeapon != null && folkWeapon.Ready) shieldDown = false;
        if (folkSwung) return;
        mateCheck -= Time.deltaTime;
        if (mateCheck <= 0f || folkMate == null || folkMate.isDead) { folkMate = PickMate(); mateCheck = 1f; }
        Separate();
        float pace = CurrentSpeed * StepPace(0.8f) * (shieldDown ? 0.7f : 1.1f);
        if (folkMate == null) { if (r > FolkStop) RunTo(p, pace, 0f); return; }   // 守る相手がいない：盾を立てたまま詰める
        Vector2 v = (Vector2)folkMate.transform.position - p; float m = v.magnitude; if (m < 0.01f) return;
        Vector2 post = p + v / m * Mathf.Clamp(m - 0.9f, 1.2f, 1.6f);   // 近接の届く所に立つ（遠くで固まって、戦いが長引かないように）
        float gap = Vector2.Distance(post, transform.position); if (gap < 0.08f) return;
        RunTo(post, pace * Mathf.Lerp(1f, 2f, Mathf.Clamp01(gap - 0.2f)), 0f);
    }

    const int Stones = 2; const float PickUpTime = 3f; float bulletSeen = -9f, flicked = -9f;
    public float FolkThrewAt => flicked;   // 弾を落とす石を投げた時刻（見た目が読む）
    public bool IsLookout => moveStyle == EnemyMoveStyle.Lookout;
    // 来る弾がある（EnemyWeapon が毎コマ知らせる）。いま石で落とせるなら true
    public bool FolkMayFlick() { bulletSeen = Time.time; return folkReady && FolkReload < 0f && folkShots < Stones && movementPauseTimer <= 0f && Time.time - flicked > 0.45f; }
    public void FolkFlicked() { flicked = Time.time; folkShots++; }
    // この弾が、近く（2 以内）の仲間へ向かっているか
    public bool FolkCovers(WeaponProjectile b)
    {
        foreach (EnemyController e in Active)
            if (e != null && e != this && !e.isDead && !e.isObjective && !e.IsCharmed && Vector2.Distance(e.transform.position, transform.position) < 2f && DamageDistributionHelper.IsApproaching(e.transform.position, b, 14f)) return true;
        return false;
    }
    void MoveLookout(Vector2 p, float r)
    {
        GunSetup();
        if (FolkReload >= 0f) { FolkReload += Time.deltaTime / PickUpTime; if (FolkReload < 1f) return; FolkReload = -1f; folkShots = 0; folkTimer = 1.2f; }
        if (folkShots >= Stones && Time.time - flicked > 0.4f && (folkVisual == null || folkVisual.GetHeldWindup(0) <= 0.01f)) { FolkReload = 0f; if (folkGun != null) folkGun.DelayAttack(PickUpTime); return; }   // 石が切れた：かがんで網から拾う
        if (r > FolkStop + (folkState == 1 ? 0.7f : 0f)) { folkState = 0; Separate(); RunTo(FarGoal(p), CurrentSpeed * StepPace(0.4f) * 1.1f, 0f); return; }
        if (folkState == 0) { folkState = 1; folkTimer = 0.4f; }
        Separate();   // 仲間と重ならないように、間をあける
        if (Time.time - bulletSeen < 0.5f) folkTimer = Mathf.Max(folkTimer, 0.3f);   // 弾が来ている間は、撃たずに落とす
    }

    // ━━━ 支える 1 体（docs/CHAPTER1_REWORK.md §33-7）━━━
    //   聖職者：いちばん後ろの仲間の陰にいる → 傷ついた仲間（HP 7 割より下）の後ろへ急いで寄って祈る → 祈った後はうつむいて動かない
    public bool IsTender => moveStyle == EnemyMoveStyle.Tend;
    float prayUntil = -1f, weakUntil = -1f; const float HurtLine = 0.7f, WeakTime = 2f;
    public EnemyController FolkWard => folkMate;   // いま寄り添っている仲間（祈りの灯を置く相手）
    static bool Tendable(EnemyController e, EnemyController me) => e != null && e != me && !e.isDead && !e.isObjective && !e.IsCharmed && !e.healImmune;
    EnemyController PickWard(Vector2 p)
    {
        EnemyController hurt = null, back = null; float low = HurtLine, far = 0f;
        foreach (EnemyController e in Active)
        {
            if (!Tendable(e, this) || Vector2.Distance(e.transform.position, transform.position) > 6f) continue;
            if (e.HPRatio < low) { low = e.HPRatio; hurt = e; }
            float q = Vector2.Distance(e.transform.position, p); if (q > far) { far = q; back = e; }
        }
        return hurt != null ? hurt : back;
    }
    // 祈ってよいか：傷ついた仲間のそばに着いている
    public bool FolkMayPray() => folkReady && Tendable(folkMate, this) && folkMate.HPRatio < HurtLine && Time.time > weakUntil && Vector2.Distance(folkMate.transform.position, transform.position) < 1.7f;
    public void FolkPray(float seconds) => prayUntil = Time.time + seconds + 0.1f;
    public void FolkPrayed() { prayUntil = -1f; weakUntil = Time.time + 0.7f + WeakTime; }
    void MoveTend(Vector2 p, float r)
    {
        FolkStagger = Time.time < weakUntil && Time.time > weakUntil - WeakTime;   // 灯りが弱まって、うつむいている
        if (Time.time < prayUntil || Time.time < weakUntil) return;
        mateCheck -= Time.deltaTime;
        if (mateCheck <= 0f || !Tendable(folkMate, this)) { folkMate = PickWard(p); mateCheck = 0.4f; }
        Separate();
        if (folkMate == null) { if (r > FolkStop) RunTo(p, CurrentSpeed * StepPace(0.6f) * 0.9f, 0f); return; }   // ひとりになった：とぼとぼ寄る
        Vector2 v = (Vector2)folkMate.transform.position - p; float m = v.magnitude; if (m < 0.01f) return;
        bool hurt = folkMate.HPRatio < HurtLine;
        Vector2 post = p + v / m * Mathf.Min(m + (hurt ? 1f : 1.1f), 4.2f);
        float gap = Vector2.Distance(post, transform.position); if (gap < 0.12f) return;
        RunTo(post, CurrentSpeed * StepPace(0.5f) * (hurt ? 2.3f : 1.2f), 0f);
    }

    // 当てられた（TakeDamage）
    void FolkHurt()
    {
        if (moveStyle != EnemyMoveStyle.Whirler || folkGun == null || Time.time < fumbleUntil + 0.25f) return;
        if (folkGun.LoseCharge()) fumbleUntil = Time.time + 0.35f;
    }
}
