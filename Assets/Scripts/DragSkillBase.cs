using UnityEngine;

public abstract class DragSkillBase : SkillBase
{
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

    // ドラッグ開始（SkillButtonUIから呼ばれる）
    public void OnDragStart(Vector2 screenPos)
    {
        if (!IsReady) return;

        isDragging = true;
        dragStartPos = screenPos;
        OnDragStarted(screenPos);
    }

    // ドラッグ中（SkillButtonUIから毎フレーム呼ばれる）
    public void OnDragUpdate(Vector2 screenPos)
    {
        if (!isDragging) return;

        dragEndPos = screenPos;
        OnDragging(screenPos);
    }

    // ドラッグ終了（SkillButtonUIから呼ばれる）
    // releasedOnButton：スキルボタンの上で離したか
    public void OnDragEnd(
        Vector2 screenPos,
        bool releasedOnButton = false)
    {
        if (!isDragging) return;

        isDragging = false;
        dragEndPos = screenPos;

        // ★ スキルボタンの上で離した → キャンセル！
        if (releasedOnButton)
        {
            Debug.Log(skillName
                + " キャンセル（ボタンの上で離した）");
            OnDragCancelled();
            return;
        }

        // ドラッグ距離が短すぎる場合もキャンセル
        float distance =
            Vector2.Distance(dragStartPos, dragEndPos);

        if (distance < minDragDistance)
        {
            Debug.Log(skillName
                + " キャンセル（ドラッグ距離が短すぎる）");
            OnDragCancelled();
            return;
        }

        Vector2 screenDir =
            (dragEndPos - dragStartPos).normalized;
        fireDirection =
            new Vector2(screenDir.x, screenDir.y);

        // OnDragEndedを先に呼ぶ（位置を記録してからスキル発動）
        OnDragEnded(fireDirection);

        // その後にスキルを発動する
        TryActivate();
    }

    // ★ 画面をタップして使う時：
    //   プレイヤーからタップ地点への向きで発動する
    public void FireTowards(Vector2 screenPos)
    {
        if (!IsReady) return;

        Vector2 origin = PlayerScreenPos();
        Vector2 direction = screenPos - origin;
        if (direction.sqrMagnitude < 1f) direction = Vector2.up;

        isDragging = false;
        dragStartPos = origin;
        dragEndPos = screenPos;
        fireDirection = direction.normalized;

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
        if (player == null || Camera.main == null)
            return new Vector2(Screen.width * 0.5f, Screen.height * 0.4f);

        return Camera.main.WorldToScreenPoint(player.transform.position);
    }

    // 子クラスで実装する関数（任意）
    protected virtual void OnDragStarted(Vector2 screenPos) { }
    protected virtual void OnDragging(Vector2 currentPos) { }
    protected virtual void OnDragEnded(Vector2 direction) { }
    protected virtual void OnDragCancelled() { }
}