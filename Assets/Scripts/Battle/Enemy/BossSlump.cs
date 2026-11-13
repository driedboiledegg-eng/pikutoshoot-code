using UnityEngine;

// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
// ★ ボス・中ボス（登場の演出がある敵）の倒れ方（2026-11-13）
//   ほかの敵のようにバラバラにせず：
//     1) 足からガクンと崩れる（体が沈んで少しつぶれる。足元に土ぼこり）
//     2) 目の光が消える
//     3) ぐったりと横へ倒れる（足を軸に回って地面へ）。しばらく残って、薄れて消える
//   亡骸（EnemyRemains）に付ける。figure は体の部品と目をまとめた入れ物（足元が原点）
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
public class BossSlump : MonoBehaviour
{
    const float KneelEnd = 0.3f, EyesEnd = 0.95f, FallEnd = 1.55f, LieEnd = 2.7f, FadeEnd = 3.4f;
    public float Duration => FadeEnd;

    Transform figure;
    EnemyDeathEffect effect;
    SpriteRenderer[] renderers;
    Color[] baseColors;
    float side;
    float time;
    bool dusted, thudded;

    public void Init(Transform figureRoot, EnemyDeathEffect deathEffect)
    {
        figure = figureRoot;
        effect = deathEffect;
        renderers = figure.GetComponentsInChildren<SpriteRenderer>(true);
        baseColors = new Color[renderers.Length];
        for (int i = 0; i < renderers.Length; i++) baseColors[i] = renderers[i] != null ? renderers[i].color : Color.white;
        side = Random.value < 0.5f ? -1f : 1f;
        if (effect != null) effect.holdEyes = true;   // 目は自分で消す
    }

    void Update()
    {
        if (figure == null) return;
        time += Time.deltaTime;
        float sink, squash, angle;

        if (time < KneelEnd)
        {
            // 1) ガクン：速く沈んで、少しつぶれる
            float k = 1f - Mathf.Pow(1f - Mathf.Clamp01(time / KneelEnd), 3f);
            sink = -0.22f * k; squash = k; angle = side * 6f * k;
            if (!dusted && k > 0.5f)
            {
                dusted = true;
                MistParticles.PlayBurst(figure.position + Vector3.up * 0.1f, new Vector2(1.2f, 0.3f), new Color(0.45f, 0.4f, 0.34f, 0.5f), 14);
            }
        }
        else if (time < EyesEnd)
        {
            // 2) 目の光が消える。体はわずかに震える
            float k = Mathf.Clamp01((time - KneelEnd) / (EyesEnd - KneelEnd));
            sink = -0.22f; squash = 1f; angle = side * 6f + Mathf.Sin(time * 50f) * 0.6f * (1f - k);
            effect?.SetEyeAlpha(1f - k);
        }
        else if (time < FallEnd)
        {
            // 3) ぐったり倒れる：足を軸に横へ（加速しながら）、地面で小さくはずむ
            float k = Mathf.Clamp01((time - EyesEnd) / (FallEnd - EyesEnd));
            float e = k * k;
            angle = side * Mathf.Lerp(6f, 84f, e);
            sink = Mathf.Lerp(-0.22f, -0.3f, e); squash = 1f;
            effect?.SetEyeAlpha(0f);
            if (!thudded && k >= 1f)
            {
                thudded = true;
                CameraShake.Shake(0.12f, 0.2f);
                MistParticles.PlayBurst(figure.position + new Vector3(side * 0.5f, 0.1f, 0f), new Vector2(1.4f, 0.3f), new Color(0.45f, 0.4f, 0.34f, 0.5f), 16);
            }
        }
        else
        {
            angle = side * 84f; sink = -0.3f; squash = 1f;
            effect?.SetEyeAlpha(0f);
            // 4) しばらく残って薄れる
            float fade = Mathf.Clamp01((time - LieEnd) / (FadeEnd - LieEnd));
            for (int i = 0; i < renderers.Length; i++)
            {
                if (renderers[i] == null) continue;
                Color c = baseColors[i]; c.a *= 1f - fade;
                renderers[i].color = c;
            }
        }

        figure.localPosition = new Vector3(0f, sink, 0f);
        figure.localRotation = Quaternion.Euler(0f, 0f, -angle);
        figure.localScale = new Vector3(1f + 0.06f * squash, 1f - 0.08f * squash, 1f);
    }
}
