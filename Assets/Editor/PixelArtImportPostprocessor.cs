using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
// ★ Assets/assets/ 以下の画像に、ドット絵用の取り込み設定を自動で適用する
//
// ・Sprite / PPU 32（32pxタイル＝1ユニット）
// ・Filter Mode = Point（ドットをぼかさない）
// ・圧縮なし・MipMapなし（色の劣化とにじみを防ぐ）
// ・ピボット：地面タイル(ground/, ground_*/)・武器(weapons/)は中央、それ以外は足元（下端中央）
//   → Yソートで「足元の高さ」を基準に前後関係が決まる
// ・メッシュ：地面タイルと敵(enemies/)は四角（Full Rect）、それ以外は形に沿う（Tight）
//
// 適用は「初めて取り込んだ時」だけ。あとからInspectorで変えた設定は上書きしない。
// 同じファイル名で本番素材に差し替えた場合も、元の設定とGUIDがそのまま使われる。
// 設定をやり直したい場合は、画像を選んで
// メニュー「Tools/ドット絵の取り込み設定を再適用」を実行する。
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
public class PixelArtImportPostprocessor : AssetPostprocessor
{
    const string RootPath = "Assets/assets/";
    const string GroundPath = "Assets/assets/ground/";
    const string EnemyPath = "Assets/assets/enemies/";
    const float PixelsPerUnit = 32f;

    // メニューから再適用を指示されたパス
    static readonly HashSet<string> forcedPaths = new HashSet<string>();

    // ★ UIの素材（2026-10-22、スキルカードの枠など）。コードから Resources.Load で読む
    const string UIPath = "Assets/Resources/UI/";

    // ★ 敵の詳細の奥に出す専用のイラスト（2026-12-25、EnemyTapDetail）。ドット絵ではないので、なめらかに出す
    const string BossArtPath = "Assets/Resources/BossArt/";

    void OnPreprocessTexture()
    {
        if (assetPath.StartsWith(BossArtPath))
        {
            TextureImporter art = (TextureImporter)assetImporter;
            art.textureType = TextureImporterType.Default;
            art.npotScale = TextureImporterNPOTScale.None;   // 縦横の比を変えない
            art.filterMode = FilterMode.Bilinear;
            art.textureCompression = TextureImporterCompression.CompressedHQ;
            art.mipmapEnabled = false;
            art.alphaIsTransparency = true;
            art.wrapMode = TextureWrapMode.Clamp;
            art.maxTextureSize = 2048;
            return;
        }
        if (assetPath.StartsWith(UIPath))
        {
            TextureImporter ui = (TextureImporter)assetImporter;
            forcedPaths.Remove(assetPath);
            // ★ 2026-10-23：UIの絵は、取り込むたびに必ず「1枚の絵」にそろえる（複数の絵に分けるモードになっていると、
            //   一部だけが引き伸ばされたり、読み込めなかったりする）。9スライスの境目（spriteBorder）は .meta のまま残る
            ui.textureType = TextureImporterType.Sprite;
            ui.spriteImportMode = SpriteImportMode.Single;
            ui.spritePixelsPerUnit = 100f;
            ui.filterMode = FilterMode.Point;
            ui.textureCompression = TextureImporterCompression.Uncompressed;
            ui.mipmapEnabled = false;
            ui.alphaIsTransparency = true;
            ui.wrapMode = TextureWrapMode.Clamp;
            TextureImporterSettings us = new TextureImporterSettings();
            ui.ReadTextureSettings(us);
            us.spriteAlignment = (int)SpriteAlignment.Center;
            us.spriteMeshType = SpriteMeshType.FullRect;
            ui.SetTextureSettings(us);
            return;
        }
        if (!assetPath.StartsWith(RootPath)) return;

        TextureImporter importer = (TextureImporter)assetImporter;

        // ★ 本当の色で残す部分の印（名前_keep.png）：スプライトではなく、ただのテクスチャとして取り込む
        if (IsKeepMask(assetPath))
        {
            if (!importer.importSettingsMissing && !forcedPaths.Remove(assetPath)) return;
            importer.textureType = TextureImporterType.Default;
            importer.filterMode = FilterMode.Point;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.mipmapEnabled = false;
            importer.sRGBTexture = false;
            importer.alphaIsTransparency = false;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.npotScale = TextureImporterNPOTScale.None;
            return;
        }

        bool forced = forcedPaths.Remove(assetPath);
        if (!importer.importSettingsMissing && !forced) return;

        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Single;
        importer.spritePixelsPerUnit = PixelsPerUnit;
        importer.filterMode = FilterMode.Point;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.mipmapEnabled = false;
        importer.alphaIsTransparency = true;
        importer.wrapMode = TextureWrapMode.Clamp;

        // ★ ground_seal/・ground_shore/ など ground_ で始まる地面と、床に置く魔法陣 story/seal_circle も中央にする
        bool isGround = assetPath.StartsWith(GroundPath) || assetPath.StartsWith(RootPath + "ground_") ||
                        assetPath.StartsWith(RootPath + "story/seal_circle") ||
                        assetPath.StartsWith(RootPath + "weapons/");   // 武器も中央（回転の中心）
        // ★ 敵は外側に輪郭を描く（シェーダー）ので、透明な余白まで描画できる四角いメッシュにする
        bool isEnemy = assetPath.StartsWith(EnemyPath);

        TextureImporterSettings settings = new TextureImporterSettings();
        importer.ReadTextureSettings(settings);
        settings.spriteAlignment = (int)(isGround
            ? SpriteAlignment.Center
            : SpriteAlignment.BottomCenter);
        // ★ タイルは四角いメッシュにしないと、透過の多いタイルで隙間が出ることがある
        settings.spriteMeshType = isGround || isEnemy ? SpriteMeshType.FullRect : SpriteMeshType.Tight;
        settings.spriteExtrude = 0;
        importer.SetTextureSettings(settings);
    }

    [MenuItem("Tools/ドット絵の取り込み設定を再適用")]
    static void ReapplySelected()
    {
        int count = 0;
        foreach (Object obj in Selection.GetFiltered<Texture2D>(SelectionMode.Assets | SelectionMode.DeepAssets))
        {
            string path = AssetDatabase.GetAssetPath(obj);
            if (!path.StartsWith(RootPath) && !path.StartsWith(UIPath)) continue;

            forcedPaths.Add(path);
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
            count++;
        }
        Debug.Log($"ドット絵の取り込み設定を再適用しました：{count}件（対象は {RootPath} 以下のみ）");
    }

    // ━━━ 本当の色で残す部分の印 ━━━
    const string KeepSuffix = "_keep.png";
    const string KeepMaskProperty = "_KeepMask";

    static bool IsKeepMask(string path) =>
        path.StartsWith(RootPath) && path.EndsWith(KeepSuffix, System.StringComparison.OrdinalIgnoreCase);

    // 印が取り込まれたら、同じフォルダの「名前.png」のセカンダリテクスチャ（_KeepMask）に結びつける
    static void OnPostprocessAllAssets(string[] imported, string[] deleted, string[] moved, string[] movedFrom)
    {
        foreach (string path in imported)
        {
            if (!IsKeepMask(path)) continue;
            string spritePath = path.Substring(0, path.Length - KeepSuffix.Length) + ".png";
            LinkKeepMask(spritePath, path);
        }
    }

    static void LinkKeepMask(string spritePath, string maskPath)
    {
        TextureImporter spriteImporter = AssetImporter.GetAtPath(spritePath) as TextureImporter;
        Texture2D mask = AssetDatabase.LoadAssetAtPath<Texture2D>(maskPath);
        if (spriteImporter == null || mask == null) return;

        SecondarySpriteTexture[] current = spriteImporter.secondarySpriteTextures ?? new SecondarySpriteTexture[0];
        foreach (SecondarySpriteTexture t in current)
            if (t.name == KeepMaskProperty && t.texture == mask) return;   // 結びつけ済み

        List<SecondarySpriteTexture> list = new List<SecondarySpriteTexture>();
        foreach (SecondarySpriteTexture t in current)
            if (t.name != KeepMaskProperty) list.Add(t);
        list.Add(new SecondarySpriteTexture { name = KeepMaskProperty, texture = mask });
        spriteImporter.secondarySpriteTextures = list.ToArray();
        spriteImporter.SaveAndReimport();
        Debug.Log($"本当の色で残す部分を結びつけました：{spritePath} ← {maskPath}");
    }
}
