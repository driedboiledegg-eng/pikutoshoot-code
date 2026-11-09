using UnityEngine;

// ★ 2026-11-09 霊槍（11章・物理・近）：持っていると、HPが0になった時に1回だけHP3割で立ち上がる（1ステージに1回）。
//   場面が読み直されると（timeSinceLevelLoad が戻る）もう一度使える
public static class Unyielding
{
    static bool used;
    static float usedAt;

    public static bool TryRevive(PlayerController pc)
    {
        if (pc == null) return false;
        if (used && Time.timeSinceLevelLoad >= usedAt) return false;
        WeaponSlotManager slots = WeaponSlotManager.Instance;
        if (slots == null) return false;
        bool has = false;
        foreach (WeaponBase w in slots.ActiveWeapons)
            if (w != null && w.gameObject.activeInHierarchy && w.weaponData != null && w.weaponData.unyielding) { has = true; break; }
        if (!has) return false;
        used = true; usedAt = Time.timeSinceLevelLoad;
        Vector3 p = pc.transform.position;
        SkillFx.Burst(p, 0.3f, 2.4f, new Color(0.7f, 0.9f, 1f, 0.9f), 0.5f, SkillFx.Glow);
        SkillParticles.Burst(p, new Color(0.8f, 0.95f, 1f, 1f), 16, 3f, 0.6f, 0.1f, -2f);
        CameraShake.Shake(0.1f, 0.2f);
        Sound.PlayFirst("revive", Sound.SkillCast, 1f);
        return true;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Reset() { used = false; usedAt = 0f; }
}
