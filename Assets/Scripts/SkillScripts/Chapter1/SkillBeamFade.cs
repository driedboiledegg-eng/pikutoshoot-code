using UnityEngine;

// ★ 光の筋（SkillFx.Beam）：細くなりながら消える
public class SkillBeamFade : MonoBehaviour
{
    public float duration = 0.3f;
    SpriteRenderer sr;
    Vector3 scale;
    Color start;
    float t;

    void Start() { sr = GetComponent<SpriteRenderer>(); scale = transform.localScale; start = sr.color; }

    void Update()
    {
        t += Time.deltaTime / Mathf.Max(0.01f, duration);
        transform.localScale = new Vector3(scale.x, scale.y * (1f - t), 1f);
        Color c = start; c.a = start.a * (1f - t); sr.color = c;
        if (t >= 1f) Destroy(gameObject);
    }
}
