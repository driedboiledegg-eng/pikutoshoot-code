using UnityEngine;

// ★ SkillFx.Burst の動き：大きさを変えながら、だんだん消える
//   2026-11-14 プールの物（SkillFxPool）なら、終わったら消さずに戻す
public class SkillFxAnim : MonoBehaviour
{
    SpriteRenderer sr;
    float from, to, duration, t;
    Color start;
    bool pooled, fadeOnly;

    public void Play(float fromDiameter, float toDiameter, float seconds)
    {
        sr = GetComponent<SpriteRenderer>();
        from = fromDiameter; to = toDiameter; duration = Mathf.Max(0.01f, seconds);
        start = sr != null ? sr.color : Color.white;
        t = 0f; fadeOnly = false;
        pooled = GetComponent<PooledFx>() != null;
        enabled = true;
    }

    // ★ 2026-11-14 大きさは変えず、薄くなって消えるだけ（絵の写しの残像。SetDiameter は回転した絵の幅で縦横を同じに伸ばすので、長い武器が巨大になっていた）
    public void PlayFade(float seconds)
    {
        sr = GetComponent<SpriteRenderer>();
        duration = Mathf.Max(0.01f, seconds);
        start = sr != null ? sr.color : Color.white;
        t = 0f; fadeOnly = true;
        pooled = GetComponent<PooledFx>() != null;
        enabled = true;
    }

    void Update()
    {
        t += Time.deltaTime / duration;
        if (sr != null && fadeOnly)
        {
            Color c0 = start; c0.a = start.a * (1f - Mathf.Clamp01(t)); sr.color = c0;
        }
        else if (sr != null)
        {
            float e = 1f - (1f - Mathf.Clamp01(t)) * (1f - Mathf.Clamp01(t)); // はじめ速く、だんだんゆっくり
            SkillFx.SetDiameter(sr, Mathf.Lerp(from, to, e));
            // 縮む（集まる）時は、ふわっと現れてから消える。広がる時はだんだん消える
            float k = Mathf.Clamp01(t);
            float alpha = to < from ? Mathf.Sin(k * Mathf.PI) : 1f - k;
            Color c = start; c.a = start.a * alpha;
            sr.color = c;
        }
        if (t >= 1f)
        {
            if (pooled) SkillFxPool.ReturnSprite(gameObject);
            else Destroy(gameObject);
        }
    }
}
