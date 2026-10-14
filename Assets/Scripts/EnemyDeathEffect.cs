using UnityEngine;
using System.Collections.Generic;

// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
// ★ 倒された敵の「亡骸」の演出（依頼書 3-1・3-2）
//
// 敵本体はすぐ破棄されるので、体の絵・目・持っていた武器をこのオブジェクトへ移し、
// 演出が終わったら自分ごと消える。EnemyVisualController.PlayDeathEffect から作られる。
//
// ・Mist（序盤）：体が下からドット単位で崩れ、黒い霧が立ちのぼって散る。
//                 赤い目は最後に一瞬残ってから消える
// ・Collapse（後半用・簡易版）：膝をつくように沈み、少し待ってから薄れて消える
// どちらも、持っていた武器はその場に落ち、少しして消える。
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
public class EnemyDeathEffect : MonoBehaviour
{
    static readonly int DissolveId = Shader.PropertyToID("_Dissolve");
    static readonly int DissolveEdgeId = Shader.PropertyToID("_DissolveEdgeColor");

    class DroppedWeapon
    {
        public SpriteRenderer renderer;
        public Vector3 velocity;
        public float groundY;
        public float spin;
        public bool landed;
        public float targetAngle;
    }

    EnemyVisualSettings settings;
    EnemyDeathStyle style;
    SpriteRenderer body;
    readonly List<SpriteRenderer> eyes = new List<SpriteRenderer>();
    readonly List<DroppedWeapon> weapons = new List<DroppedWeapon>();
    MaterialPropertyBlock block;

    Vector3 bodyBaseScale;
    Quaternion bodyBaseRotation;
    Color[] eyeBaseColors;
    float time;
    float endTime;

    public void Init(EnemyVisualSettings s, EnemyDeathStyle deathStyle, SpriteRenderer bodyRenderer,
                     List<SpriteRenderer> eyeRenderers, List<SpriteRenderer> weaponRenderers)
    {
        settings = s;
        style = deathStyle;
        body = bodyRenderer;
        block = new MaterialPropertyBlock();

        if (body != null)
        {
            bodyBaseScale = body.transform.localScale;
            bodyBaseRotation = body.transform.localRotation;
        }

        foreach (SpriteRenderer eye in eyeRenderers)
            if (eye != null) eyes.Add(eye);
        eyeBaseColors = new Color[eyes.Count];
        for (int i = 0; i < eyes.Count; i++) eyeBaseColors[i] = eyes[i].color;

        // 足元（体のピボット）を地面とみなして、武器をそこへ落とす
        float groundY = body != null ? body.transform.position.y : transform.position.y;
        foreach (SpriteRenderer w in weaponRenderers)
        {
            if (w == null) continue;
            float side = w.transform.position.x >= transform.position.x ? 1f : -1f;
            weapons.Add(new DroppedWeapon
            {
                renderer = w,
                velocity = new Vector3(side * Random.Range(0.3f, 0.7f), Random.Range(0.8f, 1.3f), 0f),
                groundY = groundY + Random.Range(-0.05f, 0.05f),
                spin = side * Random.Range(-360f, -180f),
                // 地面に横たわる向き
                targetAngle = Random.Range(80f, 100f) * (Random.value < 0.5f ? 1f : -1f)
            });
        }

        if (style == EnemyDeathStyle.Mist)
        {
            if (body != null)
            {
                Bounds b = body.bounds;
                int count = Mathf.RoundToInt(settings.mistParticlesPerUnit * Mathf.Max(b.size.x * b.size.y, 0.3f));
                MistParticles.PlayBurst(b.center, b.size, settings.mistColor, count);
            }
            endTime = settings.dissolveDuration + settings.eyeLinger + 0.2f;
        }
        else
        {
            endTime = settings.collapseHold + settings.dissolveDuration + 0.2f;
        }
        endTime = Mathf.Max(endTime, settings.droppedWeaponLifetime);
    }

    void Update()
    {
        time += Time.deltaTime;

        if (style == EnemyDeathStyle.Mist) UpdateMist();
        else UpdateCollapse();

        UpdateWeapons();

        if (time >= endTime) Destroy(gameObject);
    }

    // ─── 霧散：下からドット単位で崩れる。目は最後に一瞬残る ───
    void UpdateMist()
    {
        float progress = Mathf.Clamp01(time / settings.dissolveDuration);
        SetDissolve(progress);

        float eyeFadeStart = settings.dissolveDuration * 0.7f + settings.eyeLinger;
        float eyeAlpha = 1f - Mathf.Clamp01((time - eyeFadeStart) / 0.15f);
        SetEyeAlpha(eyeAlpha);
    }

    // ─── 倒れる：膝をつくように沈んで傾き、少し待ってから崩れて消える ───
    void UpdateCollapse()
    {
        if (body != null)
        {
            float kneel = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(time / 0.25f));
            body.transform.localScale = new Vector3(
                bodyBaseScale.x * Mathf.Lerp(1f, 1.06f, kneel),
                bodyBaseScale.y * Mathf.Lerp(1f, 0.72f, kneel),
                bodyBaseScale.z);
            body.transform.localRotation = bodyBaseRotation * Quaternion.Euler(0f, 0f, Mathf.Lerp(0f, -8f, kneel));
        }

        float progress = Mathf.Clamp01((time - settings.collapseHold) / settings.dissolveDuration);
        SetDissolve(progress);
        SetEyeAlpha(1f - Mathf.Clamp01(time / 0.4f));   // 倒れたら目の光はすぐ消える
    }

    void SetDissolve(float value)
    {
        if (body == null) return;
        body.GetPropertyBlock(block);
        block.SetFloat(DissolveId, value);
        block.SetColor(DissolveEdgeId, settings.dissolveEdgeColor);
        body.SetPropertyBlock(block);
    }

    void SetEyeAlpha(float alpha)
    {
        for (int i = 0; i < eyes.Count; i++)
        {
            if (eyes[i] == null) continue;
            Color c = eyeBaseColors[i];
            c.a *= alpha;
            eyes[i].color = c;
        }
    }

    // ─── 落ちた武器：はね上がってから地面に落ち、横たわって薄れる ───
    void UpdateWeapons()
    {
        float dt = Time.deltaTime;
        float fadeStart = settings.droppedWeaponLifetime - 0.4f;

        foreach (DroppedWeapon w in weapons)
        {
            if (w.renderer == null) continue;
            Transform t = w.renderer.transform;

            if (!w.landed)
            {
                w.velocity.y -= 7f * dt;
                t.position += w.velocity * dt;
                t.Rotate(0f, 0f, w.spin * dt);

                if (t.position.y <= w.groundY && w.velocity.y < 0f)
                {
                    t.position = new Vector3(t.position.x, w.groundY, t.position.z);
                    w.landed = true;
                }
            }
            else
            {
                // 着地したら、横たわる向きへ落ち着く
                float angle = Mathf.MoveTowardsAngle(t.eulerAngles.z, w.targetAngle, 540f * dt);
                t.rotation = Quaternion.Euler(0f, 0f, angle);
            }

            Color c = w.renderer.color;
            c.a = 1f - Mathf.Clamp01((time - fadeStart) / 0.4f);
            w.renderer.color = c;
        }
    }
}
