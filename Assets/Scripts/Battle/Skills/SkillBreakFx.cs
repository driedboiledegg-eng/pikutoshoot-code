using UnityEngine;

// ★ 2026-11-16 3章 §0-6：敵の予告を取りやめた時の見せ方（魔法陣が割れる・狙いの線が切れる）。
//   止めたことが見て分かり、気持ちよく。文字は出さない。
public static class SkillBreakFx
{
    // 魔法陣が割れる：白い閃き → 色のかけらが外へ飛んで落ちる → 細い輪が広がって消える
    public static void Shatter(Vector3 pos, Color color, float diameter = 2.2f)
    {
        Color c = SkillFx.A(color, 0.95f);
        SkillFx.Burst(pos, diameter * 0.9f, diameter * 1.25f, new Color(1f, 1f, 1f, 0.7f), 0.14f, SkillFx.Ring, "Shadow", 3);
        SkillFx.Burst(pos, diameter * 0.6f, diameter * 1.6f, SkillFx.A(color, 0.5f), 0.35f, SkillFx.Ring, "Shadow", 3);
        // かけら（四角）：輪の上から外へ。重さで落ちる
        int n = 10;
        for (int i = 0; i < n; i++)
        {
            float a = (i + Random.value * 0.6f) / n * Mathf.PI * 2f;
            Vector3 at = pos + new Vector3(Mathf.Cos(a), Mathf.Sin(a) * 0.55f, 0f) * diameter * 0.45f;
            SkillParticles.Burst(at, c, 2, 2.6f, 0.45f, 0.11f, 3.5f);
        }
        SkillParticles.Burst(pos + Vector3.up * 0.3f, new Color(1f, 1f, 1f, 0.9f), 8, 3.2f, 0.25f, 0.07f);
        Sound.Play(Sound.Block, 0.55f, null, 0.08f);
        Sound.Play(Sound.BulletFall, 0.5f, null, 0.08f);
        CameraShake.Shake(0.05f, 0.1f);
    }

    // 狙いの線が切れる：真ん中で切れ、両側の半分が白く光って消える。切れ目に火花
    public static void SnapLine(Vector3 from, Vector3 to, Color color, float width = 0.12f)
    {
        Vector3 mid = Vector3.Lerp(from, to, 0.5f);
        Vector3 gap = (to - from).normalized * 0.12f;
        SkillFx.Beam(from, mid - gap, new Color(1f, 1f, 1f, 0.9f), 0.08f, width * 1.4f);
        SkillFx.Beam(mid + gap, to, new Color(1f, 1f, 1f, 0.9f), 0.08f, width * 1.4f);
        SkillFx.Beam(from, Vector3.Lerp(from, mid, 0.7f), SkillFx.A(color, 0.6f), 0.28f, width);
        SkillFx.Beam(Vector3.Lerp(mid, to, 0.3f), to, SkillFx.A(color, 0.6f), 0.28f, width);
        SkillParticles.Burst(mid, new Color(1f, 1f, 1f, 0.95f), 6, 2.4f, 0.22f, 0.07f);
        SkillParticles.Burst(mid, SkillFx.A(color, 0.9f), 5, 1.6f, 0.4f, 0.09f, 2.5f);
        Sound.Play(Sound.BulletFall, 0.5f, null, 0.06f);
    }
}
