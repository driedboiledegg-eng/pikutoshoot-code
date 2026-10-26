using UnityEngine;

// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
// ★ 戦闘中に、カメラを少しだけ動かして周りを見られる（2026-10-26）
//   スマホ：2本の指でなぞる。エディタ：右ボタンか真ん中のボタンでドラッグ。
//   動かせるのは、始めの位置から横 ±MaxX・縦 ±MaxY まで。指を離しても、その位置のまま。
//   2本の指を置いている間は、武器の長押しにならない（HoldInputManager）。
//   ボスの登場などの演出（CameraAutoZoom.CinematicSize）の間は触らない（演出は動かす前の位置へ戻す）。
//   CameraAutoZoom がカメラに付ける。
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
[DefaultExecutionOrder(-50)]   // 画面の揺れ（CameraShake）より先に位置を決める
public class CameraPan : MonoBehaviour
{
    const float MaxX = 2.5f, MaxY = 2f;

    // 2本の指で動かしている（または動かした直後で、指がまだ残っている）
    public static bool Panning { get; private set; }

    Camera cam;
    Vector3 home;
    Vector2 offset;
    Vector2 lastPointer;
    bool dragging;

    void Start()
    {
        cam = GetComponent<Camera>();
        home = transform.position;
    }

    void OnDisable() => Panning = false;

    void LateUpdate()
    {
        if (cam == null) return;
        if (CameraAutoZoom.CinematicSize > 0f) { dragging = false; return; }   // 演出が動かす（終わると、動かす前の位置へ戻る）

        ReadInput();
        offset.x = Mathf.Clamp(offset.x, -MaxX, MaxX);
        offset.y = Mathf.Clamp(offset.y, -MaxY, MaxY);
        transform.position = new Vector3(home.x + offset.x, home.y + offset.y, home.z);
    }

    void ReadInput()
    {
        // スマホ：2本の指の真ん中の動きで動かす
        if (Input.touchCount >= 2)
        {
            Panning = true;
            Vector2 mid = (Input.GetTouch(0).position + Input.GetTouch(1).position) * 0.5f;
            if (dragging) offset -= ScreenToWorld(mid - lastPointer);
            lastPointer = mid;
            dragging = true;
            return;
        }
        if (Input.touchCount == 0) Panning = false;   // 全部の指が離れるまでは、長押しに戻さない
        if (Input.touchCount > 0) { dragging = false; return; }

        // エディタ：右ボタン・真ん中のボタンでドラッグ
        bool held = Input.GetMouseButton(1) || Input.GetMouseButton(2);
        if (held)
        {
            Vector2 p = Input.mousePosition;
            if (dragging) offset -= ScreenToWorld(p - lastPointer);
            lastPointer = p;
            dragging = true;
        }
        else dragging = false;
    }

    Vector2 ScreenToWorld(Vector2 screenDelta)
    {
        float unitsPerPixel = cam.orthographicSize * 2f / Mathf.Max(1, Screen.height);
        return screenDelta * unitsPerPixel;
    }
}
