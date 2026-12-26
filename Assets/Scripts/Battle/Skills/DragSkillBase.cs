using UnityEngine;

public abstract class DragSkillBase : SkillBase
{
    public override SkillChannel Channels => SkillChannel.Damage;   // ★ 2026-11-13 紋：向きを決めて放つ物はダメージの経路

    [Header("=== ドラッグ設定 ===")]
    [Tooltip("ドラッグの最小距離（これ以下はキャンセルになる）\n" +
             "数値を大きくするとキャンセルしやすくなる")]
    public float minDragDistance = 50f;

    // ドラッグの開始位置・終了位置
    protected Vector2 dragStartPos;
    protected Vector2 dragEndPos;

    // ドラッグ中かどうか
    protected bool isDragging = false;

    // 発射方向
    protected Vector2 fireDirection;

    // ★ 2026-11-14 ストック：重ねた方が使う時、向きを写す
    protected override void CopyAimFrom(SkillBase other)
    {
        if (!(other is DragSkillBase d)) return;
        fireDirection = d.fireDirection; dragStartPos = d.dragStartPos; dragEndPos = d.dragEndPos; aimPoint = d.aimPoint;
        // ★ 2026-11-15 狙った所（ワールド）も写す。写さないと、重ねた方が前に使った時の場所を狙ってしまう（幻猪の突進を 2 つ装備して続けて使うと、今の向きと前の場所の間へ飛んでいた）
        dragWorld = d.dragWorld; dragWorldSet = d.dragWorldSet;
        OnDragEnded(fireDirection);
    }

    // ━━━ ★ 2026-10-25 作り直し：指を置いた所を狙う ━━━
    //   ★ 2026-12-26 スキルのボタンを押した時から狙いを出し、すべらせた分×3×感度だけ動かし、離すと撃つ（×で離すとやめる）
    Vector2 aimPoint;
    // ★ 2026-11-14 狙った所（ワールド。幻猪が魔法陣からそこへ突っ込む）。なぞっていない時は使い手から向きへ 4 マス先
    //   ★ 名前が子クラスの aimWorld（光矢の雨など）とぶつかって Unity が「同じ名前の欄」と怒るので dragWorld にし、保存もしない
    [System.NonSerialized] protected Vector3 dragWorld;
    [System.NonSerialized] protected bool dragWorldSet;
    protected Vector3 AimWorld => dragWorldSet ? dragWorld : CasterPosition + (Vector3)(fireDirection.sqrMagnitude > 0.0001f ? fireDirection.normalized * 4f : Vector2.up * 4f);
    protected static Vector3 ScreenToWorld(Vector2 screenPos)
    {
        Camera cam = Camera.main;
        if (cam == null) return Vector3.zero;
        Vector3 w = cam.ScreenToWorldPoint(new Vector3(screenPos.x, screenPos.y, Mathf.Abs(cam.transform.position.z)));
        w.z = 0f;
        return w;
    }

    // 感度：設定の 0〜1 を、指の動きに掛ける倍率 0.4〜1.6 にする（0.5 で指と同じだけ動く）
    static float SensitivityScale => Mathf.Lerp(0.4f, 1.6f, GameSettings.DragSensitivity);

    // ★ 2026-12-26 狙いは SkillSelectionController が決める（ボタンの上で指を少しすべらせると、敵の方で大きく動く）。ここは決まった所を受け取るだけ
    //   画面の上の点。AimGain＝指の動きに掛ける倍率（設定の「ドラッグの感度」）
    public static float AimGain => 3f * SensitivityScale;

    public void AimStart(Vector2 point)
    {
        if (!IsReady) return;

        isDragging = true;
        dragStartPos = PlayerScreenPos();
        SetAim(point);
        OnDragStarted(point);
        ShowAimPreview(true);
        UpdateAimPreview(AimDirection());
    }

    public void AimMove(Vector2 point)
    {
        if (!isDragging) return;

        SetAim(point);
        OnDragging(point);
        UpdateAimPreview(AimDirection());
    }

    void SetAim(Vector2 point)
    {
        dragEndPos = aimPoint = point;
        dragWorld = ScreenToWorld(point); dragWorldSet = true;
    }

    // プレイヤーから狙う所への向き（画面の上で）
    Vector2 AimDirection()
    {
        Vector2 d = aimPoint - PlayerScreenPos();
        return d.sqrMagnitude < 1f ? Vector2.up * 100f : d;
    }

    // ドラッグ終了。releasedOnButton：やめる所（カードの並び・キャンセルの置き場）で離したか
    public void OnDragEnd(
        Vector2 screenPos,
        bool releasedOnButton = false)
    {
        if (!isDragging) return;

        isDragging = false;
        dragEndPos = screenPos;

        if (releasedOnButton)
        {
            Debug.Log(skillName + " キャンセル");
            OnDragCancelled();
            return;
        }

        fireDirection = AimDirection().normalized;
        OnDragEnded(fireDirection);
        TryActivate();
    }

    // ★ 選択をやめた時など、狙いの表示を消す
    public void CancelDrag()
    {
        if (!isDragging) return;

        isDragging = false;
        OnDragCancelled();
    }

    Vector2 PlayerScreenPos()
    {
        if (!CasterAlive || Camera.main == null)
            return new Vector2(Screen.width * 0.5f, Screen.height * 0.4f);

        return Camera.main.WorldToScreenPoint(CasterPosition);
    }

    // ★ 敵（AI）が使う時：いちばん近い相手（プレイヤー）へ向けて狙う
    protected override void AimForAI()
    {
        Transform target = NearestOpponent();
        Vector3 targetPos = target != null ? target.position : CasterPosition + Vector3.down;
        Vector2 dir = targetPos - CasterPosition;
        fireDirection = dir.sqrMagnitude > 0.0001f ? dir.normalized : Vector2.down;
        dragWorld = targetPos; dragWorldSet = true;
        AimAtWorld(targetPos, fireDirection);
    }

    // AIが狙った場所（ワールド座標）。場所を狙うスキル（爆発など）は上書きする
    protected virtual void AimAtWorld(Vector3 worldPos, Vector2 direction) { }

    // 子クラスで実装する関数（任意）
    protected virtual void OnDragStarted(Vector2 screenPos) { }
    protected virtual void OnDragging(Vector2 currentPos) { }
    protected virtual void OnDragEnded(Vector2 direction) { }
    protected virtual void OnDragCancelled() { }
}