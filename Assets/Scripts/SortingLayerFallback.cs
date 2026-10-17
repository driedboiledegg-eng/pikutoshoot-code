using UnityEngine;
using UnityEngine.Rendering;

// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
// ★ レンダラーの層が効かない時（iOS の実機）の代わり：SortingGroup で層と順番を決める
//
// RenderLayers.Set が必要な時だけ付ける。順番（sortingOrder）は、後からコードで変わることがあるので、
// 毎フレーム、レンダラーの順番を SortingGroup に写す。
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
[DisallowMultipleComponent]
public class SortingLayerFallback : MonoBehaviour
{
    Renderer target;
    SortingGroup group;

    public int LayerId { get; private set; }
    public bool Active => group != null && target != null;

    public void Apply(Renderer renderer, int layerId)
    {
        target = renderer;
        LayerId = layerId;
        if (group == null) group = GetComponent<SortingGroup>();
        if (group == null) group = gameObject.AddComponent<SortingGroup>();
        group.sortingLayerID = layerId;
        group.sortingOrder = renderer.sortingOrder;
    }

    public void Remove()
    {
        if (group != null) Destroy(group);
        group = null;
        target = null;
        Destroy(this);
    }

    void LateUpdate()
    {
        if (!Active) return;
        if (group.sortingOrder != target.sortingOrder)
            group.sortingOrder = target.sortingOrder;
    }
}
