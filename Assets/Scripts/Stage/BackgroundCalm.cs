using UnityEngine;

// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
// ★ 背景の落ち着き（2026-12-01。開発者「背景の情報量が多い。一色にはしたくない」→ 試し撮りの 2 番「色＋幕」に決定）
//   背景の絵と配置はそのままで、敵・武器が前に出るようにする：
//     地面のタイル：彩度 0.7・明るさ 0.9（SpriteColorAdjust）
//     地面の飾り（草むら・花・石・木）：GroundObjectSet の彩度 ×0.73・明るさ ×0.87
//     幕：地面の上（床の置物 20 の上、地割れ 22・目印 25 の下）に、暗い青の幕を 25%（BackgroundVeil）
//   強さはステージごとに StageData.backgroundCalm（-1＝既定 1、0＝かけない、1 より大きいと強め）
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
public static class BackgroundCalm
{
    public const float GroundSaturation = 0.7f;
    public const float GroundBrightness = 0.9f;
    public const float ObjectSaturationMul = 0.73f;
    public const float ObjectBrightnessMul = 0.87f;
    public static readonly Color VeilColor = new Color(0.08f, 0.10f, 0.14f, 0.25f);
    public const string VeilLayer = "MidBackground";
    public const int VeilOrder = 21;

    // 今のステージの強さ
    public static float Strength
    {
        get
        {
            StageData s = GameManager.Instance != null ? GameManager.Instance.currentStageData : null;
            if (s == null) return 1f;
            if (s.backgroundCalm >= 0f) return s.backgroundCalm;
            return s.name.StartsWith("C2_") ? Chapter2Default : 1f;
        }
    }

    // ★ 2026-12-20 2 章の森は細かく明暗の差が大きく、敵の影・弾・武器が沈んだ（開発者「2 章は背景と攻撃、武器が同化」）→ 既定を強めに
    public const float Chapter2Default = 1.4f;
    // ★ 2026-12-20 ボス・中ボスの板が出ている間は、幕をもう一段濃くする（ゆっくり。docs/BOSS_READABILITY_PLAN.md 案 C）
    public const float BossVeilAdd = 0.15f;

    // ★ 2026-12-21 背景と遊びに要る物を分ける（docs/BACKGROUND_READABILITY_PLAN.md 案 A）。試し撮りで 3 通りを比べる。0＝今のまま
    //   1：背景の明暗の差を縮める　2：1＋細かさを減らす＋武器に暗い外の縁　3：2 を強め＋敵の体を明るく・縁を強く
    public static int Preview = 0;
    public static float Contrast => Preview == 1 ? 0.6f : Preview == 2 ? 0.6f : Preview == 3 ? 0.45f : 1f;
    public static float Pivot => 0.28f;
    public static float Soften => Preview >= 2 ? 0.7f : 0f;
    public static float ExtraSaturation => Preview >= 1 ? 0.8f : 1f;
    public static bool WeaponDarkEdge => Preview >= 2;
    public static bool EnemyLift => Preview >= 3;

    // 背景の材質に、明暗の差・細かさを入れる
    public static void ApplyReadability(Material m)
    {
        if (m == null) return;
        m.SetFloat("_Contrast", Contrast);
        m.SetFloat("_Pivot", Pivot);
        m.SetFloat("_Soften", Soften);
        if (ExtraSaturation < 1f) m.SetFloat("_Saturation", m.GetFloat("_Saturation") * ExtraSaturation);
    }

    // 面ごとの置き物（家・門・道しるべ）の材質。試し撮りの時だけ（0 は今のまま＝元の色）
    static Material setPieceMaterial;
    public static Material SetPieceMaterial()
    {
        if (Preview <= 0) return null;
        if (setPieceMaterial == null)
        {
            Shader sh = Shader.Find("Custom/SpriteColorAdjust");
            if (sh == null) return null;
            setPieceMaterial = new Material(sh);
        }
        float k = Strength;
        setPieceMaterial.SetFloat("_Saturation", ObjectSat(1f, k));
        setPieceMaterial.SetFloat("_Brightness", ObjectBright(1f, k));
        ApplyReadability(setPieceMaterial);
        return setPieceMaterial;
    }

    // 1 を「元のまま」として、強さで近づける（強さ 1 で value、2 で value をさらに同じだけ）
    static float Toward(float value, float k) => Mathf.Max(0f, 1f + (value - 1f) * k);

    public static float GroundSat(float k) => Toward(GroundSaturation, k);
    public static float GroundBright(float k) => Toward(GroundBrightness, k);
    public static float ObjectSat(float baseSat, float k) => baseSat * Toward(ObjectSaturationMul, k);
    public static float ObjectBright(float baseBright, float k) => baseBright * Toward(ObjectBrightnessMul, k);

    // 地面のタイル用の材質（強さ 0 なら null＝元のまま）
    public static Material GroundMaterial(Shader shader, float k)
    {
        if (k <= 0f) return null;
        if (shader == null) shader = Shader.Find("Custom/SpriteColorAdjust");
        if (shader == null) return null;
        Material m = new Material(shader);
        m.SetFloat("_Saturation", GroundSat(k));
        m.SetFloat("_Brightness", GroundBright(k));
        ApplyReadability(m);
        return m;
    }

    // 幕を付ける（強さ 0 なら付けない）
    public static void AddVeil(Transform parent, float k)
    {
        if (k <= 0f) return;
        GameObject obj = new GameObject("BackgroundVeil");
        obj.transform.SetParent(parent, false);
        BackgroundVeil v = obj.AddComponent<BackgroundVeil>();
        Color c = VeilColor;
        c.a = Mathf.Clamp01(c.a * k);
        v.Init(c);
    }
}
