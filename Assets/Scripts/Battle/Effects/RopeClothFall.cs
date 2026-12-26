using UnityEngine;

// ★ 2026-12-25 渡らずの縄の結び布が、ほどけて左右に揺れながら舞い落ちて消える（RopeLineFx が付ける）
public class RopeClothFall : MonoBehaviour
{
    SpriteRenderer sr; Vector3 pos; Vector2 v; float t, life, phase, spin;
    public void Init(SpriteRenderer s)
    {
        sr = s; pos = transform.position; life = Random.Range(0.9f, 1.3f); phase = Random.value * 6.28f; spin = Random.Range(-1f, 1f);
        v = new Vector2(Random.Range(-1.4f, 1.4f), Random.Range(1.6f, 2.8f));
    }
    void Update()
    {
        float dt = Time.deltaTime; t += dt;
        v.y = Mathf.Max(-0.9f, v.y - 6f * dt); v.x *= 1f - 1.5f * dt;
        pos += (Vector3)v * dt;
        transform.position = pos + Vector3.right * (Mathf.Sin(t * 6f + phase) * 0.12f * Mathf.Clamp01(t * 3f));
        transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Sin(t * 6f + phase) * 35f + spin * t * 140f);
        if (sr != null) { Color c = sr.color; c.a = Mathf.Clamp01((life - t) / 0.35f); sr.color = c; }
        if (t >= life) Destroy(gameObject);
    }
}
