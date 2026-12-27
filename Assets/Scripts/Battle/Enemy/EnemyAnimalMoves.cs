using UnityEngine;

// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
// ★ 2026-12-26 動物らしい動き（開発者「歩き方がのんびりしすぎ」「狼は噛んだあと距離を取ったり」）
//   狐（Skitter）：軽く駆ける → ぴたりと止まって首をかしげる、のくり返し。斜めに、左右へ代わる代わる走る
//   狼（Prowl）  ：駆け寄る → 頭を下げて、間合いの外を忍び歩きで回る → 一気に跳び込んでかむ → 跳びのく → 別の側へ駆けて回り込む
//                 一度に跳び込むのは 1 頭（群れの残りは、まわりを回って待つ）
//   猪           ：突進の前に、頭を下げて構える（MoveCharge。Brace）
//   近づく速さの平均・かむ間隔は、前とだいたい同じ。強さは変えない
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
public partial class EnemyController
{
    // ── 狐 ──
    float skitTimer, skitAngle; bool skitRunning; float skitSide;
    const float SkitSpeed = 2.1f;
    bool UpdateSkitter()
    {
        if (moveStyle != EnemyMoveStyle.Skitter) return false;
        float dist = Vector2.Distance(transform.position, MoveTargetPos);
        if (dist < StopDistance) { skitRunning = false; skitTimer = 0f; return true; }
        skitTimer -= Time.deltaTime;
        if (skitTimer <= 0f)
        {
            skitRunning = !skitRunning || dist < 1.6f;   // 近くでは止まらずに寄る
            if (skitSide == 0f) skitSide = Random.value < 0.5f ? 1f : -1f;
            if (skitRunning) { skitSide = -skitSide; skitAngle = Random.Range(24f, 46f) * skitSide; }
            skitTimer = skitRunning ? Random.Range(0.65f, 0.95f) : Random.Range(0.45f, 0.65f);
        }
        if (skitRunning) RunTo(MoveTargetPos, SkitSpeed * CurrentSpeed, skitAngle * Mathf.Clamp01((dist - 1f) / 1.5f));
        return true;
    }

    // ── 狼 ──
    enum ProwlState { Close, Circle, Lunge, Bite, Back, Turn }
    ProwlState prowl; float prowlTimer, prowlSide, prowlAngle; int prowlBites;
    EnemyNaturalAttack prowlAttack;
    const float ProwlRadius = 1.8f, LungeSpeed = 4.8f, BackTime = 0.36f, BackSpeed = 3.8f;
    public bool Withdrawing => moveStyle == EnemyMoveStyle.Prowl && prowl == ProwlState.Back;   // かんだ後、こちらを見たまま跳びのいている
    public bool CalmProwl => moveStyle == EnemyMoveStyle.Prowl && (prowl == ProwlState.Close || prowl == ProwlState.Circle || prowl == ProwlState.Turn);   // 群猟の吠え返しをしてよい間
    static int Lunging()
    {
        int n = 0;
        foreach (EnemyController e in Active) if (e != null && !e.isDead && e.moveStyle == EnemyMoveStyle.Prowl && (e.prowl == ProwlState.Lunge || e.prowl == ProwlState.Bite)) n++;
        return n;
    }
    bool UpdateProwl()
    {
        if (moveStyle != EnemyMoveStyle.Prowl) return false;
        if (prowlAttack == null && !TryGetComponent(out prowlAttack)) return false;
        Vector2 p = MoveTargetPos, v = (Vector2)transform.position - p;
        float r = v.magnitude, now = Vector2.SignedAngle(Vector2.up, v);
        prowlTimer -= Time.deltaTime;
        if (prowlSide == 0f) prowlSide = (encircleSide++ & 1) == 0 ? 1f : -1f;   // 左右へ代わる代わる
        switch (prowl)
        {
            case ProwlState.Close:   // 遠くから、横へふくらみながら駆け寄る
                RunTo(p, CurrentSpeed * 1.9f, 30f * prowlSide * Mathf.Clamp01((r - ProwlRadius) / 2f));
                if (r <= ProwlRadius + 0.25f) Prowl(ProwlState.Circle, Random.Range(1.2f, 2.2f));
                return true;
            case ProwlState.Circle:  // 頭を下げて、回りながら待つ
                Arc(p, now + 25f * prowlSide, ProwlRadius, CurrentSpeed * 0.75f);
                if (r > ProwlRadius + 1.6f) Prowl(ProwlState.Close, 0f);
                else if (prowlTimer <= 0f && prowlAttack.Ready && Lunging() < 1) { prowlBites = prowlAttack.Done; Prowl(ProwlState.Lunge, 1f); }
                return true;
            case ProwlState.Lunge:
                if (r <= Mathf.Max(StopDistance, 0.7f)) Prowl(ProwlState.Bite, 1.4f);
                else if (prowlTimer <= 0f) Prowl(ProwlState.Circle, 0.4f);
                else RunTo(p, LungeSpeed * (CurrentSpeed / Mathf.Max(0.1f, moveSpeed)), 0f);
                return true;
            case ProwlState.Bite:    // かむのは EnemyNaturalAttack（その間は PauseMovement で止まる）
                if (prowlAttack.Done != prowlBites || prowlTimer <= 0f) Prowl(ProwlState.Back, BackTime);
                return true;
            case ProwlState.Back:
                transform.position = InView(transform.position + (Vector3)(r > 0.01f ? v / r : Vector2.up) * BackSpeed * (0.35f + prowlTimer / BackTime) * Time.deltaTime);
                if (prowlTimer <= 0f) { prowlSide = Random.value < 0.6f ? prowlSide : -prowlSide; prowlAngle = Mathf.Clamp(now + Random.Range(55f, 100f) * prowlSide, -135f, 135f); Prowl(ProwlState.Turn, 1.2f); }
                return true;
            default:                 // Turn：別の側へ駆けて回り込む
                Arc(p, prowlAngle, ProwlRadius, CurrentSpeed * 2f);
                if (prowlTimer <= 0f || Mathf.Abs(Mathf.DeltaAngle(now, prowlAngle)) < 14f) Prowl(ProwlState.Circle, Random.Range(1.2f, 2.2f));
                return true;
        }
    }
    void Prowl(ProwlState to, float seconds) { prowl = to; prowlTimer = seconds; }

    // 相手のまわりを、角度 angle（真上が 0）の所へ弧を描いて進む
    void Arc(Vector2 center, float angle, float radius, float speed)
    {
        Vector2 v = (Vector2)transform.position - center;
        float next = Mathf.MoveTowardsAngle(Vector2.SignedAngle(Vector2.up, v), Mathf.Clamp(Mathf.DeltaAngle(0f, angle), -135f, 135f), 28f);
        Vector3 before = transform.position;
        RunTo(center + (Vector2)(Quaternion.Euler(0f, 0f, next) * Vector2.up) * radius, speed, 0f);
        if ((transform.position - before).sqrMagnitude < 1e-7f) prowlSide = -prowlSide;   // 端まで来たら、反対へ回る
    }
    // goal へ、angle 度ふくらませて進む。画面の横からはみ出ない
    void RunTo(Vector2 goal, float speed, float angle)
    {
        Vector2 to = goal - (Vector2)transform.position;
        if (to.sqrMagnitude < 0.0004f) return;
        float step = Mathf.Min(speed * Time.deltaTime, to.magnitude);
        transform.position = InView(transform.position + Quaternion.Euler(0f, 0f, angle) * (Vector3)to.normalized * step);
    }
    Vector3 InView(Vector3 at)
    {
        Camera cam = Camera.main;
        if (cam == null || !cam.orthographic) return at;
        float half = cam.orthographicSize * cam.aspect - 0.6f, c = cam.transform.position.x, x = transform.position.x;
        if (x > c - half && x < c + half) at.x = Mathf.Clamp(at.x, c - half, c + half);   // 横の外から出てきた敵は、そのまま入ってこられる
        return at;
    }

    // ── 猪 ──
    const float BraceTime = 0.4f;
    float braceAt = -10f;
    public float BraceK => Time.time - braceAt < BraceTime ? Mathf.Max(0.01f, (Time.time - braceAt) / BraceTime) : 0f;   // 突進の前に頭を下げて構えている進み（していない間は 0）
    bool Braces => gameObject.name.StartsWith("猪");
}
