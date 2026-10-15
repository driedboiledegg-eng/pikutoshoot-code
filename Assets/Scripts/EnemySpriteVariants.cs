using UnityEngine;
using System.Collections.Generic;

// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
// ★ 出てくるたびに、体の見た目を候補の中からランダムに選ぶ（名もなき民など）
//
// 同じ種類の敵（図鑑では1項目）のまま、見た目だけ散らしたい時に敵のPrefabに付ける。
// HPバー（Canvasの中）以外で最初に見つかった SpriteRenderer の画像を差し替える。
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
public class EnemySpriteVariants : MonoBehaviour
{
    [Tooltip("見た目の候補。出てくるたびに1つ選ぶ")]
    public List<Sprite> variants = new List<Sprite>();

    void Awake()
    {
        if (variants == null || variants.Count == 0) return;
        Sprite chosen = variants[Random.Range(0, variants.Count)];
        if (chosen == null) return;

        foreach (SpriteRenderer sr in GetComponentsInChildren<SpriteRenderer>(true))
        {
            if (sr.GetComponentInParent<Canvas>() != null) continue;
            sr.sprite = chosen;
            return;
        }
    }
}
