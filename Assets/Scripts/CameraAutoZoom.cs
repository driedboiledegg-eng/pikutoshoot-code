using UnityEngine;

// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
// ★ 武器の公転半径に応じて、カメラを自動でズームアウトする
//
// 武器は長押しや個性設定でプレイヤーから離れることがあり、
// カメラが固定サイズのままだと画面から見切れてしまうことがある。
// このスクリプトは、今アクティブな武器の中で一番遠いものに合わせて
// Orthographic Sizeを自動で広げ、武器が近づいたら元のサイズへ戻す。
//
// Main CameraにアタッチするMonoBehaviour。
// カメラの「位置」は変更しない（自動ズームのみ、パン等は行わない）。
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
[RequireComponent(typeof(Camera))]
public class CameraAutoZoom : MonoBehaviour
{
    [Tooltip("通常時のOrthographic Size（これより内側にはズームインしない）")]
    public float baseOrthographicSize = 5f;

    [Tooltip("際限なく広がらないためのズームアウト上限")]
    public float maxOrthographicSize = 10f;

    [Tooltip("武器のスプライト・エフェクト分の余白（半径に対する加算マージン）")]
    public float weaponMargin = 0.8f;

    [Tooltip("ズームが変化する速さ（大きいほど素早く追従する）")]
    public float zoomLerpSpeed = 3f;

    // ★ 画面の形の基準（1080×1920）。UI の Canvas Scaler と同じ
    public const float DesignAspect = 1080f / 1920f;

    private Camera cam;

    // ★ 演出（ボスの登場）の間だけ、引き具合を上書きする（0なら使わない。StageCinematics）
    public static float CinematicSize;

    // ★ 基準より縦長の画面（iPhone など）では、横幅が基準と同じになるよう引いて写す倍率。
    //   基準と同じか横に広い画面（iPad など）では 1（縦の範囲が基準と同じ）。
    //   UI の「Expand」と同じ考え方なので、画面中央を基準にした UI と、世界の物の位置関係が崩れない。
    public static float AspectScale(Camera camera)
    {
        if (camera == null || camera.aspect <= 0f) return 1f;
        return Mathf.Max(1f, DesignAspect / camera.aspect);
    }

    void Start()
    {
        cam = GetComponent<Camera>();
        if (cam.orthographic)
            cam.orthographicSize = baseOrthographicSize * AspectScale(cam);

        // ★ 引いた時に地面の外側が見えないよう、
        //   背景を左右へ継ぎ足せる仕組みを用意しておく
        BackgroundWidthFitter.Ensure();

        // ★ 2026-10-26：2本の指で、カメラを少しだけ動かせる
        if (GetComponent<CameraPan>() == null) gameObject.AddComponent<CameraPan>();
    }

    void LateUpdate()
    {
        if (cam == null || !cam.orthographic) return;

        float requiredRadius = GetMaxWeaponRadius() + weaponMargin;

        // ★ アスペクト比を考慮する：
        //   縦長画面（aspect<1）は横幅の方が先に見切れるため、
        //   横幅基準で必要なOrthographic Sizeを逆算する
        float requiredSize = requiredRadius / Mathf.Min(cam.aspect, 1f);

        float scale = AspectScale(cam);
        float baseSize = baseOrthographicSize * scale;
        float targetSize = Mathf.Clamp(
            Mathf.Max(baseSize, requiredSize),
            baseSize, maxOrthographicSize * scale);

        if (CinematicSize > 0f) { cam.orthographicSize = Mathf.Max(targetSize, CinematicSize); return; }

        cam.orthographicSize = Mathf.Lerp(
            cam.orthographicSize, targetSize, zoomLerpSpeed * Time.deltaTime);
    }

    // 現在アクティブな武器の中で、一番プレイヤーから離れている公転半径を返す
    float GetMaxWeaponRadius()
    {
        float maxRadius = 0f;

        if (WeaponSlotManager.Instance != null)
        {
            foreach (WeaponBase weapon in WeaponSlotManager.Instance.ActiveWeapons)
            {
                if (weapon == null) continue;
                if (weapon.CurrentRadius > maxRadius)
                    maxRadius = weapon.CurrentRadius;
            }
            return maxRadius;
        }

        // ★ フォールバック：WeaponSlotManagerが見つからない場合は
        //   シーン内の武器を直接探す
        WeaponBase[] weapons = FindObjectsOfType<WeaponBase>();
        foreach (WeaponBase weapon in weapons)
        {
            if (weapon.CurrentRadius > maxRadius)
                maxRadius = weapon.CurrentRadius;
        }
        return maxRadius;
    }
}
