using UnityEngine;

// ★ 本のように「立てて持つ」武器を、回したり相手へ向けたりせず、まっすぐ立てたままにする（2026-10-26）
//   軌道を回る間も、念じて撃つ間も、ゆっくり傾いて揺れるだけ。WeaponBase が念じる武器（RangedMotion.Cast）に付ける
public class KeepUpright : MonoBehaviour
{
    float phase;
    void Awake() => phase = Random.Range(0f, 10f);
    void LateUpdate() => transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Sin(Time.time * 1.6f + phase) * 6f);
}
