using UnityEngine;

// ★ 2026-12-19 舞う葉（2 章の武器の動き：葉擦れの短剣・葉守りの短剣・世界樹の弓など）。
//   葉の絵（HareDodgeSkill.LeafSprite）を飛ばし、くるくる回りながら遅くなって、ひらひら落ちて消える。寿命で必ず消える
public class LeafDrift : MonoBehaviour
{
    Vector2 vel;
    float spin, life, age;
    SpriteRenderer sr;
    Color baseColor;

    public static void Spawn(Vector3 at, Vector2 dir, float speed, int count = 1, Color? tint = null, float life = 0.7f)
    {
        for (int i = 0; i < count; i++)
        {
            Vector2 d = dir.sqrMagnitude > 0.0001f ? dir.normalized : Random.insideUnitCircle.normalized;
            float a = Random.Range(-40f, 40f) * Mathf.Deg2Rad;
            d = new Vector2(d.x * Mathf.Cos(a) - d.y * Mathf.Sin(a), d.x * Mathf.Sin(a) + d.y * Mathf.Cos(a));
            SpriteRenderer s = SkillFx.Make("LeafDrift", HareDodgeSkill.LeafSprite, at, 1f, tint ?? Color.white, "Effect", 12);
            s.transform.localScale = Vector3.one * Random.Range(0.9f, 1.3f);   // ドットのままの大きさ
            s.transform.rotation = Quaternion.Euler(0f, 0f, Random.Range(0f, 360f));
            LeafDrift f = s.gameObject.AddComponent<LeafDrift>();
            f.sr = s; f.baseColor = s.color;
            f.vel = d * speed * Random.Range(0.7f, 1.2f);
            f.spin = Random.Range(-540f, 540f);
            f.life = life * Random.Range(0.8f, 1.2f);
            Destroy(s.gameObject, f.life + 0.1f);
        }
    }

    void Update()
    {
        float dt = Time.deltaTime;
        age += dt;
        vel *= Mathf.Exp(-4f * dt);
        vel.y -= 0.9f * dt;   // ひらひら落ちる
        Vector2 sway = new Vector2(Mathf.Sin(age * 9f + spin) * 0.25f, 0f);
        transform.position += (Vector3)((vel + sway) * dt);
        transform.Rotate(0f, 0f, spin * dt);
        spin *= Mathf.Exp(-1.5f * dt);
        if (sr != null) { Color c = baseColor; c.a *= Mathf.Clamp01((life - age) / (life * 0.4f)); sr.color = c; }
    }
}
