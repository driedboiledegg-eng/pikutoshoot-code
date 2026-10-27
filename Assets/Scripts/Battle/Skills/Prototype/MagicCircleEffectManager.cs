using UnityEngine;

// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
// ★ 魔法陣エフェクトをコードで生成する共通クラス
//
// HitEffectManager.csと同じく、Prefabを使わずstaticメソッドで
// その場に魔法陣（SpriteRenderer + MagicCircleEffect）を生成する。
// どのスキルからでも呼べる汎用ヘルパー。
//
// 使い方の例（爆発の予兆で2枚重ねの魔法陣を出す）：
//   MagicCircleEffectManager.Spawn(
//       magicCircleSprite, pos, new Vector2(radius*2, radius*2),
//       rotateSpeed: 90f, color, growDuration: 0.3f,
//       holdDuration: 0.2f, fadeOutDuration: 0.2f);
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
public static class MagicCircleEffectManager
{
    // 魔法陣を1つ生成する
    // sprite         : 魔法陣のスプライト
    // pos            : 生成位置（ワールド座標）
    // finalScale     : 最終的なサイズ（x, y）。squishしたい場合はx/yを変える
    // rotateAngle    : 初期の向き（度）。ビームの方向などに合わせたい場合に使う
    // rotateSpeed    : 回転速度（度/秒）。マイナスで逆回転、0で回転なし
    // color          : 色・最大アルファ
    // growDuration   : 0→最終サイズまで拡大する時間
    // holdDuration   : 最大サイズを維持する時間
    // fadeOutDuration: 消えるまでのフェード時間
    // fadeOutExpandMultiplier: フェードアウト中にさらに何倍まで拡大するか
    //                          （1なら今まで通りサイズ固定でフェードするだけ）
    public static GameObject Spawn(
        Sprite sprite,
        Vector3 pos,
        Vector2 finalScale,
        float rotateAngle,
        float rotateSpeed,
        Color color,
        float growDuration,
        float holdDuration,
        float fadeOutDuration,
        string sortingLayer = "Effect",
        int sortingOrder = 8,
        float fadeOutExpandMultiplier = 1f)
    {
        if (sprite == null) return null;

        GameObject obj = new GameObject("MagicCircle_Auto");
        obj.transform.position = pos;
        obj.transform.rotation = Quaternion.Euler(0f, 0f, rotateAngle);

        MagicCircleEffect effect = obj.AddComponent<MagicCircleEffect>();
        effect.Init(
            sprite, color, finalScale, rotateSpeed,
            growDuration, holdDuration, fadeOutDuration,
            sortingLayer, sortingOrder, fadeOutExpandMultiplier);

        return obj;
    }
}
