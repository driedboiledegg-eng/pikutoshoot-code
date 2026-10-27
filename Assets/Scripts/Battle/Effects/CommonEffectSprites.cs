using UnityEngine;
using System.Linq;

// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
// ★ どこからでも参照できる共通エフェクト用スプライト
//
// HitEffectManager・WeaponProjectile・WeaponBaseなど、
// シーン上のGameObjectを介さずに素材を使いたい「static」なクラスから
// 利用するためのヘルパー。
//
// Assets/Resources/Effects/Common/ に置いたテクスチャを
// Resources.Loadで読み込む（Inspectorでの参照設定が不要になる）。
// GlowSprite.pngなどは「Multiple」スライスのため複数のSpriteを
// 含んでいるので、一番面積の大きいもの（＝本体）を選んで使う。
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
public static class CommonEffectSprites
{
    private static Sprite glow;
    private static Sprite shockwaveRing;
    private static bool glowLoaded;
    private static bool shockwaveRingLoaded;

    public static Sprite Glow
    {
        get
        {
            if (!glowLoaded)
            {
                glow = LoadLargestSprite("Effects/Common/Glow");
                glowLoaded = true;
            }
            return glow;
        }
    }

    public static Sprite ShockwaveRing
    {
        get
        {
            if (!shockwaveRingLoaded)
            {
                shockwaveRing = LoadLargestSprite("Effects/Common/ShockwaveRing");
                shockwaveRingLoaded = true;
            }
            return shockwaveRing;
        }
    }

    private static Sprite LoadLargestSprite(string resourcePath)
    {
        Sprite[] sprites = Resources.LoadAll<Sprite>(resourcePath);
        if (sprites == null || sprites.Length == 0) return null;

        return sprites.OrderByDescending(
            s => s.rect.width * s.rect.height).First();
    }
}
