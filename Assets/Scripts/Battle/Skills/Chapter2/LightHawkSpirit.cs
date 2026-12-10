using UnityEngine;

// ★ 2026-12-10 光の鷹（LightHawk）を魂のように揺らめかせる（毎フレーム Pulse を呼ぶだけ。LightHawk は MonoBehaviour ではないので）
public class LightHawkSpirit : MonoBehaviour
{
    public LightHawk hawk;
    void LateUpdate() { if (hawk != null) hawk.Pulse(Time.time); }
}
