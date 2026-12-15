using UnityEngine;

// ★ 2026-12-15 星穿ちの長弓の光の矢：飛ぶ後ろに星屑の尾（小さなきらめきが残って薄れる）
public class StarTrail : MonoBehaviour
{
    float next;

    public static void AttachIf(GameObject proj, WeaponData d)
    {
        if (proj == null || d == null || d.motionStyle != WeaponMotionStyle.StarBow) return;
        if (proj.GetComponent<StarTrail>() == null) proj.AddComponent<StarTrail>();
    }

    void Update()
    {
        next -= Time.deltaTime;
        if (next > 0f) return;
        next = 0.035f;
        Vector3 p = transform.position + (Vector3)(Random.insideUnitCircle * 0.06f);
        SkillFx.Burst(p, 0.16f, 0.04f, SkillFx.A(RangedPose.StarColor, 0.85f), 0.35f, SkillFx.Glow, "Effect", 7);
        if (Random.value < 0.3f) StarGlint.Spawn(p, 0.22f, RangedPose.StarColor, 0.3f);
    }
}
