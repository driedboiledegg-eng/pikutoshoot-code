using UnityEngine;

// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
// ★ 飛翔物にTrailRenderer（軌跡）を簡単に付けるための共通ヘルパー
//
// Unity標準のTrailRendererを使うので、専用テクスチャは不要。
// GigantSwordProjectile・SpiralLanceProjectileなど、
// 「飛ぶ・公転する」武器系オブジェクトのStart()から呼ぶ想定。
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
public static class ProjectileTrailHelper
{
    public static TrailRenderer AddTrail(
        GameObject obj,
        Color startColor,
        Color endColor,
        float time,
        float startWidth,
        float endWidth,
        string sortingLayer = "Effect",
        int sortingOrder = 3)
    {
        TrailRenderer tr = obj.AddComponent<TrailRenderer>();
        tr.time = time;
        tr.startWidth = startWidth;
        tr.endWidth = endWidth;
        tr.minVertexDistance = 0.05f;
        tr.numCapVertices = 4;

        Gradient gradient = new Gradient();
        gradient.SetKeys(
            new GradientColorKey[]
            {
                new GradientColorKey(startColor, 0f),
                new GradientColorKey(endColor, 1f)
            },
            new GradientAlphaKey[]
            {
                new GradientAlphaKey(startColor.a, 0f),
                new GradientAlphaKey(0f, 1f)
            });
        tr.colorGradient = gradient;

        Shader shader = Shader.Find("Particles/Additive");
        if (shader == null) shader = Shader.Find("Sprites/Default");
        tr.material = new Material(shader);

        tr.sortingLayerName = sortingLayer;
        tr.sortingOrder = sortingOrder;

        return tr;
    }
}
