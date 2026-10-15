using UnityEngine;
using UnityEngine.UI;
using System.Collections.Generic;

// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
// ★ 図鑑・ステージ詳細の敵のアイコンに、魔物化フィルター（紫の濃淡）を掛ける
//
// 戦闘中の敵と同じ見た目にそろえる：濃淡の色は EnemyVisualSettings から取る。
// 強さ（0＝元の色〜1＝紫の濃淡）は StoryText.GetMonsterTone で決める。
// マテリアルは強さごとに使い回す（段階は数種類しかないので増えすぎない）。
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
public static class StoryIcon
{
    static readonly Dictionary<int, Material> materials = new Dictionary<int, Material>();
    static int settingsVersion = -1;

    // tone が負なら、何もしない（普通の画像のまま）
    public static void Apply(Image image, float tone)
    {
        if (image == null || tone < 0f) return;

        Material mat = GetMaterial(tone);
        if (mat != null) image.material = mat;
    }

    static Material GetMaterial(float tone)
    {
        Shader shader = StorySettings.Instance.uiToneShader;
        if (shader == null) shader = Shader.Find("Custom/UIMonsterTone");
        if (shader == null) return null;

        // 敵の見た目の設定（濃淡の色）を変えたら、作り直す
        EnemyVisualSettings v = EnemyVisualSettings.Instance;
        if (settingsVersion != v.EditVersion)
        {
            foreach (Material m in materials.Values)
                if (m != null) Object.Destroy(m);
            materials.Clear();
            settingsVersion = v.EditVersion;
        }

        int key = Mathf.RoundToInt(Mathf.Clamp01(tone) * 20f);
        if (materials.TryGetValue(key, out Material cached) && cached != null) return cached;

        Material mat = new Material(shader) { name = $"UIMonsterTone {key * 5}%" };
        mat.SetFloat("_Silhouette", key / 20f);
        mat.SetColor("_ShadowColor", v.shadowColor);
        mat.SetColor("_LightColor", v.lightColor);
        mat.SetFloat("_ToneGain", v.toneGain);
        materials[key] = mat;
        return mat;
    }
}
