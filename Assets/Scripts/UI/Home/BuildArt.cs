using UnityEngine;
using UnityEngine.UI;

// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
// ★ ビルド画面の絵の入口（2026-11-26 作り直し。docs/UI_REBUILD.md §2）
//   絵のファイルはもう使わない。古い呼び方だけ残してあり、どれも「絵は無い」と答える
//   （呼ぶ側はコードで描いた面のまま進む）
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
public static class BuildArt
{
    public static Sprite Get(string name) => null;
    public static bool Apply(Image img, string name, float ppuMul = 1f, Vector4? border = null, bool sliced = true) => false;
    public static bool SwapButton(Button b, string normal, string pressed) => false;
    // 刻印の玉：空の枠だけコードの絵を返す（中身のある玉は HomeKinds.Badge.icon で渡す）
    public static Sprite Gem(Color c, bool empty) => empty ? PixIcons.GemEmpty : null;
}
