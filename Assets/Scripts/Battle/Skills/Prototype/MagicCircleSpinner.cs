using UnityEngine;

// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
// ★ 常設オブジェクト（indicatorObjectなど）に付けて、
//   その場でずっと回転させ続けるための部品
//
// MagicCircleEffect（生成→消滅する魔法陣）とは違い、
// こちらはPrefab内に既にあるオブジェクトに後付けする用途。
// 同じオブジェクトに二重に付かないよう、呼び出し側で
// GetComponent確認してから付けること。
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
public class MagicCircleSpinner : MonoBehaviour
{
    [Tooltip("回転速度（度/秒）。マイナスで逆回転")]
    public float rotateSpeed = 30f;

    void Update()
    {
        transform.Rotate(0f, 0f, rotateSpeed * Time.deltaTime);
    }
}
