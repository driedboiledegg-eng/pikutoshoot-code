using System.Collections.Generic;
using System.IO;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TextCore.LowLevel;

// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
// ★ ゲームの文字を DotGothic16（ドット絵のゴシック体）に差し替えるメニュー
//
// 「Tools/フォント/DotGothic16 に差し替え」
//   ① Assets/Fonts/DotGothic16-Regular.ttf から、TextMeshPro のフォントデータを作る
//      （Resources/Fonts/DotGothic16-Regular SDF。使った文字をその場で追加する方式なので、記号や漢字が欠けない）
//   ② Prefab とシーンの文字のうち、以前のフォント（Dela Gothic One・New Tegomin・Yuji Syuku）を使っている物を差し替える
//   ③ TextMeshPro の既定のフォントも差し替える
// コードで作る文字は GameFonts.Japanese（このフォントデータ）を使う。
// ★ 開いているシーンに保存していない変更がある時は実行しない（差し替えでシーンを保存するため）。
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
public static class FontSetupMenu
{
    const string SourceFontPath = "Assets/Fonts/DotGothic16-Regular.ttf";
    const string FontAssetPath = "Assets/Resources/Fonts/DotGothic16-Regular SDF.asset";

    static readonly string[] OldFontAssetPaths =
    {
        "Assets/Resources/Fonts/DelaGothicOne-Regular SDF.asset",
        "Assets/Fonts/NewTegomin-Regular SDF.asset",
        "Assets/Fonts/YujiSyuku-Regular SDF.asset",
    };

    // 最初から入れておく文字（よく使う物。ほかは使った時に自動で追加される）
    const string Preload =
        " !\"#$%&'()*+,-./0123456789:;<=>?@ABCDEFGHIJKLMNOPQRSTUVWXYZ[\\]^_`abcdefghijklmnopqrstuvwxyz{|}~" +
        "、。，．・：；？！ー～「」『』（）［］【】＜＞％＋－×÷＝…―→←↑↓▼▲◀▶■□●○★☆" +
        "ぁあぃいぅうぇえぉおかがきぎくぐけげこごさざしじすずせぜそぞただちぢっつづてでとどなにぬねのはばぱひびぴふぶぷへべぺほぼぽまみむめもゃやゅゆょよらりるれろゎわをん" +
        "ァアィイゥウェエォオカガキギクグケゲコゴサザシジスズセゼソゾタダチヂッツヅテデトドナニヌネノハバパヒビピフブプヘベペホボポマミムメモャヤュユョヨラリルレロヮワヲンヴ" +
        "０１２３４５６７８９";

    [MenuItem("Tools/フォント/DotGothic16 に差し替え")]
    static void Replace()
    {
        // 保存していないシーンがあれば止める
        for (int i = 0; i < SceneManager.sceneCount; i++)
        {
            Scene s = SceneManager.GetSceneAt(i);
            if (s.isDirty)
            {
                EditorUtility.DisplayDialog("フォントの差し替え",
                    $"シーン「{s.name}」に保存していない変更があります。保存してから実行してください。", "OK");
                return;
            }
        }

        TMP_FontAsset font = CreateOrLoadFontAsset();
        if (font == null) return;

        HashSet<TMP_FontAsset> oldFonts = new HashSet<TMP_FontAsset>();
        HashSet<string> oldGuids = new HashSet<string>();
        foreach (string path in OldFontAssetPaths)
        {
            TMP_FontAsset old = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(path);
            if (old == null) continue;
            oldFonts.Add(old);
            oldGuids.Add(AssetDatabase.AssetPathToGUID(path));
        }

        int prefabCount = 0, sceneCount = 0, textCount = 0;

        // ─── Prefab ───
        foreach (string guid in AssetDatabase.FindAssets("t:Prefab", new[] { "Assets" }))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            if (!UsesAny(path, oldGuids)) continue;

            GameObject root = PrefabUtility.LoadPrefabContents(path);
            int n = ReplaceIn(root.GetComponentsInChildren<TMP_Text>(true), oldFonts, font);
            if (n > 0)
            {
                PrefabUtility.SaveAsPrefabAsset(root, path);
                prefabCount++;
                textCount += n;
            }
            PrefabUtility.UnloadPrefabContents(root);
        }

        // ─── シーン ───
        foreach (string guid in AssetDatabase.FindAssets("t:Scene", new[] { "Assets" }))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            if (!UsesAny(path, oldGuids)) continue;

            Scene scene = SceneManager.GetSceneByPath(path);
            bool openedHere = !scene.isLoaded;
            if (openedHere) scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);

            int n = 0;
            foreach (GameObject go in scene.GetRootGameObjects())
                n += ReplaceIn(go.GetComponentsInChildren<TMP_Text>(true), oldFonts, font);
            if (n > 0)
            {
                EditorSceneManager.MarkSceneDirty(scene);
                EditorSceneManager.SaveScene(scene);
                sceneCount++;
                textCount += n;
            }
            if (openedHere) EditorSceneManager.CloseScene(scene, true);
        }

        // ─── TextMeshPro の既定のフォント ───
        TMP_Settings settings = Resources.Load<TMP_Settings>("TMP Settings");
        if (settings != null)
        {
            SerializedObject so = new SerializedObject(settings);
            SerializedProperty def = so.FindProperty("m_defaultFontAsset");
            if (def != null)
            {
                def.objectReferenceValue = font;
                so.ApplyModifiedProperties();
            }
        }

        AssetDatabase.SaveAssets();
        Debug.Log($"フォントを DotGothic16 に差し替えました：Prefab {prefabCount}個、シーン {sceneCount}個、文字 {textCount}か所");
        EditorUtility.DisplayDialog("フォントの差し替え",
            $"DotGothic16 に差し替えました。\nPrefab {prefabCount}個、シーン {sceneCount}個、文字 {textCount}か所", "OK");
    }

    static TMP_FontAsset CreateOrLoadFontAsset()
    {
        TMP_FontAsset existing = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontAssetPath);
        if (existing != null) return existing;

        Font source = AssetDatabase.LoadAssetAtPath<Font>(SourceFontPath);
        if (source == null)
        {
            EditorUtility.DisplayDialog("フォントの差し替え", $"{SourceFontPath} が見つかりません。", "OK");
            return null;
        }

        // 使った文字をその場で追加する方式（Dynamic）。ドットの形が崩れないよう、大きめの解像度で作る
        TMP_FontAsset font = TMP_FontAsset.CreateFontAsset(source, 64, 8, GlyphRenderMode.SDFAA, 2048, 2048,
            AtlasPopulationMode.Dynamic, true);
        font.name = Path.GetFileNameWithoutExtension(FontAssetPath);

        Directory.CreateDirectory(Path.GetDirectoryName(FontAssetPath));
        AssetDatabase.CreateAsset(font, FontAssetPath);
        font.material.name = font.name + " Material";
        AssetDatabase.AddObjectToAsset(font.material, font);
        foreach (Texture2D atlas in font.atlasTextures)
        {
            atlas.name = font.name + " Atlas";
            AssetDatabase.AddObjectToAsset(atlas, font);
        }

        font.TryAddCharacters(Preload, out string missing);
        if (!string.IsNullOrEmpty(missing)) Debug.Log($"DotGothic16 に無い文字：{missing}");

        EditorUtility.SetDirty(font);
        AssetDatabase.SaveAssets();
        AssetDatabase.ImportAsset(FontAssetPath);
        return AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontAssetPath);
    }

    static bool UsesAny(string assetPath, HashSet<string> guids)
    {
        string full = Path.Combine(Directory.GetCurrentDirectory(), assetPath);
        if (!File.Exists(full)) return false;
        string text = File.ReadAllText(full);
        foreach (string g in guids)
            if (text.Contains(g)) return true;
        return false;
    }

    static int ReplaceIn(TMP_Text[] texts, HashSet<TMP_FontAsset> oldFonts, TMP_FontAsset font)
    {
        int n = 0;
        foreach (TMP_Text t in texts)
        {
            if (t.font == null || !oldFonts.Contains(t.font)) continue;
            t.font = font;
            t.fontSharedMaterial = font.material;
            EditorUtility.SetDirty(t);
            n++;
        }
        return n;
    }
}
