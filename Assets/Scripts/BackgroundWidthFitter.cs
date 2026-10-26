using UnityEngine;
using System.Collections.Generic;

// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
// ★ カメラが引いた時に、地面の背景を左右へ自動で広げる
//
// 【問題】
//  武器の公転半径が大きいとCameraAutoZoomが画面を広げるが、
//  地面の背景は 971px × 0.7倍 = 約6.8ユニット幅しかない。
//  ズーム上限（Orthographic Size 10）では画面幅が約10.4ユニットに
//  なるため、背景の外側が映って地面が途切れてしまう。
//
// 【直し方】
//  背景の絵を左右に「鏡写し」で継ぎ足す。
//  ・新しい絵を描き起こさなくてよい
//  ・鏡写しなので継ぎ目が出ない
//  ・真ん中（戦う場所）は元の絵のまま
//  ・ステージごとに背景を差し替えても、そのまま追従する
//
// 必要な枚数だけ出すので、ズームしていない間は何も増えない。
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
public class BackgroundWidthFitter : MonoBehaviour
{
    const string CopyPrefix = "SideCopy_";

    [Tooltip("片側に継ぎ足す最大枚数")]
    public int maxCopiesPerSide = 3;   // 2026-10-26：2→3（カメラを横に動かせるようにした）

    class Entry
    {
        public SpriteRenderer source;
        public readonly List<SpriteRenderer> copies = new List<SpriteRenderer>();
    }

    readonly List<Entry> entries = new List<Entry>();
    Camera cam;
    int lastChildCount = -1;

    // 背景をスクロールさせているレイヤーすべてに付ける
    public static void Ensure()
    {
        foreach (ParallaxLayer layer in FindObjectsOfType<ParallaxLayer>())
        {
            if (layer == null) continue;
            if (layer.GetComponent<BackgroundWidthFitter>() == null)
                layer.gameObject.AddComponent<BackgroundWidthFitter>();
        }
    }

    void Start()
    {
        cam = Camera.main;
        Collect();
    }

    // 直下の背景スプライトを集める（継ぎ足した分は除く）
    void Collect()
    {
        entries.Clear();

        foreach (Transform child in transform)
        {
            if (child.name.StartsWith(CopyPrefix)) continue;

            SpriteRenderer sr = child.GetComponent<SpriteRenderer>();
            if (sr == null) continue;

            entries.Add(new Entry { source = sr });
        }
    }

    void LateUpdate()
    {
        if (cam == null)
        {
            cam = Camera.main;
            if (cam == null) return;
        }
        if (!cam.orthographic) return;

        // ★ ParallaxLayerがカメラに合わせて背景の枚数を増やすので、
        //   子が増えたら集め直す
        if (transform.childCount != lastChildCount)
        {
            lastChildCount = transform.childCount;
            Collect();
        }

        foreach (Entry entry in entries) Fit(entry);
    }

    void Fit(Entry entry)
    {
        SpriteRenderer source = entry.source;
        if (source == null || source.sprite == null) return;

        // スプライト1枚ぶんの幅（親の拡大を含まない、ローカルでの幅）
        float localWidth = source.sprite.bounds.size.x;
        if (localWidth <= 0.0001f) return;

        float worldWidth = localWidth * source.transform.lossyScale.x;
        if (worldWidth <= 0.0001f) return;

        // 画面の半分を覆うのに、片側へ何枚足りないか
        // ★ 2026-10-26：カメラを横に動かせるようにしたので、ずれた分も覆う
        float cameraHalf = cam.orthographicSize * cam.aspect
            + Mathf.Abs(cam.transform.position.x - source.transform.position.x);
        float covered = worldWidth * 0.5f;

        int need = Mathf.Clamp(
            Mathf.CeilToInt((cameraHalf - covered) / worldWidth),
            0, maxCopiesPerSide);

        EnsureCopies(entry, need);

        // 置き直しと見た目の同期（ステージで絵が変わっても追従する）
        int index = 0;
        for (int step = 1; step <= maxCopiesPerSide; step++)
        {
            for (int side = -1; side <= 1; side += 2)
            {
                if (index >= entry.copies.Count) return;

                SpriteRenderer copy = entry.copies[index++];
                if (copy == null) continue;

                bool show = step <= need;
                copy.gameObject.SetActive(show);
                if (!show) continue;

                copy.sprite = source.sprite;
                copy.color = source.color;
                RenderLayers.Set(copy, RenderLayers.Get(source));
                copy.sortingOrder = source.sortingOrder;

                // 奇数枚目は鏡写しにする。隣り合う端どうしが同じ絵になり、
                // 継ぎ目が目立たなくなる
                copy.flipX = (step % 2) == 1;
                copy.flipY = source.flipY;

                copy.transform.localPosition =
                    new Vector3(side * step * localWidth, 0f, 0f);
                copy.transform.localRotation = Quaternion.identity;
                copy.transform.localScale = Vector3.one;
            }
        }
    }

    void EnsureCopies(Entry entry, int need)
    {
        int wanted = maxCopiesPerSide * 2;
        while (entry.copies.Count < wanted)
        {
            GameObject obj = new GameObject(
                CopyPrefix + entry.copies.Count);
            obj.transform.SetParent(entry.source.transform, false);

            SpriteRenderer copy = obj.AddComponent<SpriteRenderer>();
            copy.sprite = entry.source.sprite;
            obj.SetActive(false);

            entry.copies.Add(copy);
        }
    }
}
