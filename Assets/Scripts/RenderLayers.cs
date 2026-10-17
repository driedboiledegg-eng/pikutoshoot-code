using UnityEngine;

// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
// ★ コードで作ったレンダラーの描画の層（Sorting Layer）を決める
//
// iOS の実機のビルド（Unity 2023.2）では、renderer.sortingLayerName / sortingLayerID に何を入れても
// Default（0）になってしまう（エディタでは効く。プレハブで決めておいた層は実機でも効く）。
// その時は、同じ物に SortingGroup（SortingLayerFallback）を付けて、そちらで層と順番を決める。
// 実機で確かめた結果、SortingGroup の層は効く。
//
// コードで層を決める時は、renderer.sortingLayerID を直接書かずに、必ずこれを使う。
//   RenderLayers.Set(renderer, "Effect");
//   RenderLayers.Set(copy, RenderLayers.Get(source));   // 別のレンダラーと同じ層にする
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
public static class RenderLayers
{
    public static void Set(Renderer renderer, string layerName)
    {
        Set(renderer, SortingLayer.NameToID(layerName));
    }

    public static void Set(Renderer renderer, int layerId)
    {
        if (renderer == null) return;

        renderer.sortingLayerID = layerId;
        SortingLayerFallback fallback = renderer.GetComponent<SortingLayerFallback>();
        if (renderer.sortingLayerID == layerId)
        {
            // 普通に効いた（エディタ）。前に付けた代わりの部品があれば外す
            if (fallback != null) fallback.Remove();
            return;
        }

        if (fallback == null) fallback = renderer.gameObject.AddComponent<SortingLayerFallback>();
        fallback.Apply(renderer, layerId);
    }

    // 本当に描かれている層（代わりの部品で決めている時は、そちらの層）
    public static int Get(Renderer renderer)
    {
        if (renderer == null) return 0;
        SortingLayerFallback fallback = renderer.GetComponent<SortingLayerFallback>();
        return fallback != null && fallback.Active ? fallback.LayerId : renderer.sortingLayerID;
    }

    public static string GetName(Renderer renderer)
    {
        return SortingLayer.IDToName(Get(renderer));
    }
}
