using UnityEngine;

// ★ 光の筋（SkillFx.Beam）：細くなりながら消える
//   2026-11-14 プールの物（SkillFxPool）なら、終わったら消さずに戻す。Begin で始める（以前は Start）
public class SkillBeamFade : MonoBehaviour
{
    public float duration = 0.3f;
    SpriteRenderer sr;
    Vector3 scale;
    Color start;
    float t;
    bool pooled;

    public void Begin(float seconds)
    {
        duration = seconds;
        sr = GetComponent<SpriteRenderer>(); scale = transform.localScale; start = sr.color; t = 0f;
        pooled = GetComponent<PooledFx>() != null;
        enabled = true;
    }

    void Start() { if (sr == null) Begin(duration); }

    void Update()
    {
        if (sr == null) return;
        t += Time.deltaTime / Mathf.Max(0.01f, duration);
        transform.localScale = new Vector3(scale.x, scale.y * (1f - t), 1f);
        Color c = start; c.a = start.a * (1f - t); sr.color = c;
        if (t >= 1f)
        {
            if (pooled) SkillFxPool.ReturnSprite(gameObject);
            else Destroy(gameObject);
        }
    }
}
