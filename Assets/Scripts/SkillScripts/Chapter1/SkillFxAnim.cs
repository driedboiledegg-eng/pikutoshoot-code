using UnityEngine;

// ★ SkillFx.Burst の動き：大きさを変えながら、だんだん消える
public class SkillFxAnim : MonoBehaviour
{
    SpriteRenderer sr;
    float from, to, duration, t;
    Color start;

    public void Play(float fromDiameter, float toDiameter, float seconds)
    {
        sr = GetComponent<SpriteRenderer>();
        from = fromDiameter; to = toDiameter; duration = Mathf.Max(0.01f, seconds);
        start = sr != null ? sr.color : Color.white;
    }

    void Update()
    {
        t += Time.deltaTime / duration;
        if (sr != null)
        {
            float e = 1f - (1f - Mathf.Clamp01(t)) * (1f - Mathf.Clamp01(t)); // はじめ速く、だんだんゆっくり
            SkillFx.SetDiameter(sr, Mathf.Lerp(from, to, e));
            // 縮む（集まる）時は、ふわっと現れてから消える。広がる時はだんだん消える
            float k = Mathf.Clamp01(t);
            float alpha = to < from ? Mathf.Sin(k * Mathf.PI) : 1f - k;
            Color c = start; c.a = start.a * alpha;
            sr.color = c;
        }
        if (t >= 1f) Destroy(gameObject);
    }
}
