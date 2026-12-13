using System.Collections.Generic;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;
using UnityEngine.Rendering;

// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
// ★ コードで Shader.Find する描き方（シェーダー）を、ビルドに必ず入れる
//
// Shader.Find はエディタでは何でも見つかるが、ビルドでは
// 「マテリアルから使われているシェーダー」と「Always Included Shaders」しか入らない。
// コードでその場で作るエフェクト（武器の縁取り・光の粒・魔物化フィルターなど）が
// 実機で消えるので、ビルドの前に Project Settings → Graphics の Always Included Shaders へ足す。
// 新しく Shader.Find を書いたら、ここの一覧にも名前を足す。
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
public class AlwaysIncludedShaders : IPreprocessBuildWithReport
{
    static readonly string[] ShaderNames =
    {
        "Custom/CircleDraw",
        "Custom/MagicCircleDissolve",
        "Custom/RuneLine",
        "Custom/SpriteColorAdjust",
        "Custom/UIMonsterTone",
        "GUI/Text Shader",
        "Hidden/Internal-Colored",
        "Particles/Additive",
        "Particles/Alpha Blended",
        "Particles/Standard Unlit",
        "Sprites/Default",
    };

    public int callbackOrder => 0;

    public void OnPreprocessBuild(BuildReport report)
    {
        Apply();
    }

    [MenuItem("Tools/ビルド/コードで使うシェーダーを Always Included に追加")]
    public static void Apply()
    {
        Object graphicsSettings = GraphicsSettings.GetGraphicsSettings();
        if (graphicsSettings == null)
        {
            Debug.LogError("GraphicsSettings.asset が読み込めませんでした");
            return;
        }

        SerializedObject so = new SerializedObject(graphicsSettings);
        SerializedProperty list = so.FindProperty("m_AlwaysIncludedShaders");

        // 以前に入れてしまった「最初からアプリに入っている」シェーダーを外す（入れるとビルドが失敗する）
        bool removed = false;
        HashSet<Shader> included = new HashSet<Shader>();
        for (int i = list.arraySize - 1; i >= 0; i--)
        {
            Shader s = list.GetArrayElementAtIndex(i).objectReferenceValue as Shader;
            if (s != null && IsBuiltInRuntimeResource(s))
            {
                list.DeleteArrayElementAtIndex(i);
                removed = true;
                continue;
            }
            if (s != null) included.Add(s);
        }

        List<string> added = new List<string>();
        foreach (string name in ShaderNames)
        {
            Shader shader = Shader.Find(name);
            if (shader == null)
            {
                Debug.LogWarning($"シェーダーが見つかりません：{name}（コード側は代わりの描き方を使う）");
                continue;
            }
            // GUI/Text Shader・Hidden/Internal-Colored などは、最初からアプリに入っている
            if (IsBuiltInRuntimeResource(shader)) continue;
            if (included.Contains(shader)) continue;

            list.arraySize++;
            list.GetArrayElementAtIndex(list.arraySize - 1).objectReferenceValue = shader;
            included.Add(shader);
            added.Add(name);
        }

        if (added.Count == 0 && !removed) return;
        so.ApplyModifiedPropertiesWithoutUndo();
        AssetDatabase.SaveAssets();
        if (added.Count > 0)
            Debug.Log($"Always Included Shaders に追加しました：{string.Join("、", added)}");
        if (removed)
            Debug.Log("Always Included Shaders から、最初からアプリに入っているシェーダーを外しました");
    }

    static bool IsBuiltInRuntimeResource(Shader shader)
    {
        return AssetDatabase.GetAssetPath(shader) == "Library/unity default resources";
    }
}
