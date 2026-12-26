using UnityEngine;

// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
// ★ 武器の公転半径に応じて、カメラを自動でズームアウトする
//
// 武器は長押しや個性設定でプレイヤーから離れることがあり、
// カメラが固定サイズのままだと画面から見切れてしまうことがある。
// このスクリプトは、今アクティブな武器の中で一番遠いものに合わせて
// Orthographic Sizeを自動で広げ、武器が近づいたら元のサイズへ戻す。
// ★ 2026-10-30：武器が狙っている敵（射程の長い武器は画面の外の敵も狙う）が写るところまでも引く。
//   狙いが近くなっても、すぐには寄らない（holdSeconds 待つ。寄ったり引いたりを繰り返さないように）
// ★ 2026-10-30：カメラをプレイヤーより少し上に置き、プレイヤーを画面の少し下に写す（敵の来る上を広く見せる）
//
// Main CameraにアタッチするMonoBehaviour。
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
[RequireComponent(typeof(Camera))]
public class CameraAutoZoom : MonoBehaviour
{
    [Tooltip("通常時のOrthographic Size（これより内側にはズームインしない）")]
    public float baseOrthographicSize = 6.2f;   // ★ 2026-10-30 5 → 5.6（画面の外で敵がスキルを使うことが多かったので、少し引く）。★ 2026-12-15 5.6 → 6.2（実機でまだ画面の外で使われていた）

    [Tooltip("際限なく広がらないためのズームアウト上限")]
    public float maxOrthographicSize = 10f;

    [Tooltip("武器のスプライト・エフェクト分の余白（半径に対する加算マージン）")]
    public float weaponMargin = 0.8f;

    [Tooltip("ズームが変化する速さ（大きいほど素早く追従する）")]
    public float zoomLerpSpeed = 3f;

    [Tooltip("狙っている敵の周りに残す余白（ユニット）")]
    public float targetMargin = 1.0f;
    [Tooltip("狙いが近くなってから、寄り始めるまで待つ秒数")]
    public float holdSeconds = 1.5f;
    [Tooltip("プレイヤーを画面の真ん中からどれだけ下に写すか（画面の高さの半分に対する割合。0.16 で画面の下から42%の高さ）")]
    [Range(0f, 0.4f)] public float playerLower = 0.10f;   // 2026-10-31 下に専用エリアができたので 0.16→0.10（キャラクターと武器をエリアの上に写す）
    // ★ 2026-12-07 プレイヤーの高さは、下の操作盤（HP のバーの上の辺）に合わせて決める（playerLower は前の値。今は playerScreenY を使う）。
    //   敵は上から来るので、上をなるべく広く見せる。ただし、ふだんの軌道（hudReach）は操作盤の上に必ず入れる
    [Tooltip("プレイヤーを画面の下から何割の高さに写すか（操作盤の上に軌道が入るなら、この高さ）")]
    [Range(0.3f, 0.5f)] public float playerScreenY = 0.335f;   // ★ 2026-12-26 0.40 → 0.335（下の板をやめたので、自機を下げて敵の来る上を広く見せる）
    [Tooltip("操作盤の上の辺からプレイヤーまで、ふだん空けておく距離（ユニット。軌道の半径＋武器の絵の分）")]
    public float hudReach = 2.6f;
    [Tooltip("自機から右下のスキルのボタンまで、武器の輪が重ならない距離（画面の高さに対する割合）")]
    public float buttonClear = 0.2f;
    float lowerNow = -1f;
    float Lower => lowerNow >= 0f ? lowerNow : playerLower;

    // 操作盤の上の辺（画面の下からの割合。無ければ 0）
    static float HudFraction()
    {
        if (HPBarUI.Instance == null) return 0f;
        return HPBarUI.BarTopFraction;
    }

    void UpdateLower(float baseSize)
    {
        float hud = HudFraction();
        float want = playerScreenY;
        if (hud > 0f && baseSize > 0f) want = Mathf.Max(want, hud + hudReach / (2f * baseSize));
        want = Mathf.Clamp(want, 0.3f, 0.5f);
        float target = (0.5f - want) * 2f;
        lowerNow = lowerNow < 0f ? target : Mathf.MoveTowards(lowerNow, target, Time.unscaledDeltaTime * 0.4f);
    }

    float homeX, playerY, targetHold, holdTimer;

    // ★ 画面の形の基準（1080×1920）。UI の Canvas Scaler と同じ
    public const float DesignAspect = 1080f / 1920f;

    private Camera cam;

    // ★ 演出（ボスの登場）の間だけ、引き具合を上書きする（0なら使わない。StageCinematics）
    public static float CinematicSize;
    // ★ 2026-12-26 自機からこの高さ（ユニット）まで、必ず画面に入れる（0 なら使わない。0 章 3 面：潮だまりの向こうの長）
    public static float ShowAbove;

    // ★ 2026-12-08 プレイヤーが選ぶ見え方（戦闘の「遠い／ふつう／近い」のボタン。BattleControls）。押すたびに切り替わり、次の戦闘も同じ
    //   指の操作（長押し・スキル）とぶつからないよう、つまむ操作ではなくボタンにした
    public static readonly float[] ZoomSteps = { 1.25f, 1f, 0.8f };
    public static readonly string[] ZoomNames = { "遠い", "ふつう", "近い" };
    const string ZoomKey = "BattleZoomStep";
    public static int ZoomStep
    {
        get => Mathf.Clamp(PlayerPrefs.GetInt(ZoomKey, 1), 0, ZoomSteps.Length - 1);
        set { PlayerPrefs.SetInt(ZoomKey, Mathf.Clamp(value, 0, ZoomSteps.Length - 1)); PlayerPrefs.Save(); }
    }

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
        UpdateLower(baseOrthographicSize * AspectScale(cam));
        PlayerController p = FindObjectOfType<PlayerController>();
        homeX = transform.position.x;
        playerY = p != null ? p.transform.position.y : transform.position.y;
        ApplyOffset();

        // ★ 引いた時に地面の外側が見えないよう、
        //   背景を左右へ継ぎ足せる仕組みを用意しておく
        BackgroundWidthFitter.Ensure();
        BossOffscreenMarker.Ensure(cam);   // ★ 2026-12-20 ボスが画面の外の時の縁の印
    }

    void LateUpdate()
    {
        if (cam == null || !cam.orthographic) return;

        float requiredRadius = GetMaxWeaponRadius() + weaponMargin;

        // ★ アスペクト比を考慮する：
        //   縦長画面（aspect<1）は横幅の方が先に見切れるため、
        //   横幅基準で必要なOrthographic Sizeを逆算する
        float requiredSize = requiredRadius / Mathf.Min(cam.aspect, 1f);

        // ★ 狙っている敵が写るところまで（近くなっても holdSeconds の間はそのまま）
        float need = TargetsSize();
        if (need >= targetHold) { targetHold = need; holdTimer = holdSeconds; }
        else if ((holdTimer -= Time.deltaTime) <= 0f) targetHold = need;
        requiredSize = Mathf.Max(requiredSize, targetHold);

        if (ShowAbove > 0f) requiredSize = Mathf.Max(requiredSize, ShowAbove / (1f + Lower));

        float scale = AspectScale(cam);
        float baseSize = baseOrthographicSize * scale;
        UpdateLower(baseSize);
        // ★ 2026-12-07 軌道を広げた時も、武器が操作盤の下に隠れないところまで引く
        float hudFrac = HudFraction();
        if (hudFrac > 0f)
        {
            float above = Mathf.Clamp(0.5f - Lower * 0.5f - hudFrac, 0.08f, buttonClear);   // プレイヤーから操作盤の上の辺まで（画面の高さに対する割合）
            requiredSize = Mathf.Max(requiredSize, (GetMaxWeaponRadius() + weaponMargin) / (2f * above));
        }
        float targetSize = Mathf.Clamp(
            Mathf.Max(baseSize, requiredSize),
            baseSize, maxOrthographicSize * scale);
        targetSize *= ZoomSteps[ZoomStep];   // ★ 2026-12-08 プレイヤーが選んだ見え方（遠い＝広く・近い＝寄る）

        if (CinematicSize > 0f) { cam.orthographicSize = CinematicSize; return; }   // ★ 2026-11-13 演出中はその広さに（寄る演出も効くように。前は元の広さより寄れなかった）

        cam.orthographicSize = Mathf.Lerp(
            cam.orthographicSize, targetSize, zoomLerpSpeed * Time.deltaTime);
        ApplyOffset();
    }

    // プレイヤーが画面の少し下に来るよう、カメラを上へずらす（引くほど、ずらす量も大きくなる）
    void ApplyOffset()
    {
        if (cam == null || !cam.orthographic) return;
        Vector3 p = transform.position;
        transform.position = new Vector3(homeX, playerY + cam.orthographicSize * Lower, p.z);
    }

    // 引いていない時の、画面の上の辺の高さ（敵を出す所の目安。EnemySpawner）
    public float BaseViewTop(Camera camera)
    {
        float size = baseOrthographicSize * AspectScale(camera);
        return playerY + size * (1f + Lower);
    }

    const float BossMargin = 1.5f;   // ボスの体の分（ひと回り大きい）

    // 武器が狙っている敵（弾は除く）が、余白つきで全部写る大きさ
    float TargetsSize()
    {
        if (WeaponSlotManager.Instance == null) return 0f;
        float aspect = Mathf.Max(0.1f, cam.aspect);
        float up = 1f + Lower, down = 1f - Lower;
        float size = 0f;
        foreach (WeaponBase w in WeaponSlotManager.Instance.ActiveWeapons)
        {
            if (w == null || w.CurrentTarget == null) continue;
            GameObject t = w.CurrentTarget;
            if (t.GetComponent<WeaponProjectile>() != null) continue;
            Vector3 d = t.transform.position - new Vector3(homeX, playerY, 0f);
            float m = targetMargin;
            if (d.y >= 0f) size = Mathf.Max(size, (d.y + m) / up);
            else size = Mathf.Max(size, (-d.y + m) / down);
            size = Mathf.Max(size, (Mathf.Abs(d.x) + m) / aspect);
        }
        // ★ 2026-12-20 ボス・中ボス（登場の演出がある敵）も写るまで引く（開発者「ボスの攻撃がわかりにくい」。王子の分身が画面の端で切れていた。
        //   docs/BOSS_READABILITY_PLAN.md 案 A）。上限（maxOrthographicSize）を越える所は BossOffscreenMarker が縁に印を出す
        foreach (EnemyController e in EnemyController.Active)
        {
            if (e == null || !e.hasEntrance || e.IsDeadNow) continue;
            Vector3 d = e.transform.position - new Vector3(homeX, playerY, 0f);
            float m = BossMargin;
            if (d.y >= 0f) size = Mathf.Max(size, (d.y + m) / up);
            else size = Mathf.Max(size, (-d.y + m) / down);
            size = Mathf.Max(size, (Mathf.Abs(d.x) + m) / aspect);
        }
        return size;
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
