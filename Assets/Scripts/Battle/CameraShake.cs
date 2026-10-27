using UnityEngine;

// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
// ★ 画面の小さな揺れ（会心の一撃・叩きつけなど、ここぞという時だけ）
//
// CameraShake.Shake(大きさ, 時間) で呼ぶ。カメラに自分で付く。
// ほかの処理がカメラを動かしていても崩れないよう、前のフレームに足した揺れを引いてから、新しい揺れを足す。
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
public class CameraShake : MonoBehaviour
{
    float amount;
    float duration;
    float timer;
    Vector3 applied;

    public static void Shake(float amount, float duration)
    {
        if (!GameSettings.ScreenShake) return;   // 設定画面で「画面の揺れ：オフ」
        Camera cam = Camera.main;
        if (cam == null) return;
        CameraShake shake = cam.GetComponent<CameraShake>();
        if (shake == null) shake = cam.gameObject.AddComponent<CameraShake>();

        // 強い方を優先する（弱い揺れで上書きしない）
        if (amount >= shake.amount * (shake.timer / Mathf.Max(shake.duration, 0.0001f)))
        {
            shake.amount = amount;
            shake.duration = duration;
            shake.timer = duration;
        }
    }

    void LateUpdate()
    {
        transform.position -= applied;
        applied = Vector3.zero;
        if (timer <= 0f) return;

        timer -= Time.unscaledDeltaTime;
        float k = Mathf.Clamp01(timer / Mathf.Max(duration, 0.0001f));
        Vector2 r = Random.insideUnitCircle * amount * k;
        applied = new Vector3(r.x, r.y, 0f);
        transform.position += applied;
    }
}
