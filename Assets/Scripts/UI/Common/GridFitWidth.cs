using UnityEngine;
using UnityEngine.UI;

// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
// ★ 列の数が決まっているカードの並び（GridLayoutGroup）が横幅に収まらない時、並びごと縮めて収める
//
// 縦長の iPhone では UI の横幅が基準（1000）ちょうどになり、エディタ（1080×1920 で 1080）より狭い。
// 装備画面の4列（240×4＋すき間）などは、そのままだと一番右のカードが見切れる。
// カードの中の作りを崩さないよう、カードの大きさは変えずに並び全体を同じ割合で縮める。
// 収まっている時は何もしない（縮めない）。HomeUIStyler がホームの並びに付ける。
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
[RequireComponent(typeof(GridLayoutGroup))]
public class GridFitWidth : MonoBehaviour
{
    GridLayoutGroup grid;
    RectTransform rect;
    float lastWidth = -1f;

    void Awake()
    {
        grid = GetComponent<GridLayoutGroup>();
        rect = (RectTransform)transform;
    }

    void LateUpdate()
    {
        float width = rect.rect.width;
        if (Mathf.Approximately(width, lastWidth)) return;
        lastWidth = width;

        if (grid.constraint != GridLayoutGroup.Constraint.FixedColumnCount || width <= 0f) return;

        int columns = grid.constraintCount;
        float needed = grid.padding.left + grid.padding.right
                     + columns * grid.cellSize.x + (columns - 1) * grid.spacing.x;
        float scale = Mathf.Min(1f, width / needed);
        transform.localScale = new Vector3(scale, scale, 1f);
    }
}
