using UnityEngine;
using UnityEngine.UI;

// ★ 地図の印（2026-10-23）：未解放・クリア済みの絵が出ている時は、「挑戦できる」の旗を隠す
//   （未解放・クリア済みの出し入れは StageCardUI がする。演出の途中でも正しくなるよう毎フレーム見る）
public class MapPinState : MonoBehaviour
{
    Image open;
    GameObject cleared, locked;

    public void Init(Image open, GameObject cleared, GameObject locked)
    {
        this.open = open; this.cleared = cleared; this.locked = locked;
    }

    void LateUpdate()
    {
        if (open == null) return;
        bool show = (locked == null || !locked.activeSelf) && (cleared == null || !cleared.activeSelf);
        if (open.enabled != show) open.enabled = show;
    }
}
