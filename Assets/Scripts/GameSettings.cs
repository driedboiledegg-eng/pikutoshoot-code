using UnityEngine;

// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
// ★ プレイヤーが設定画面（SettingsPanel）で変えられる項目
//
// ・BGM の音量／効果音の音量（0〜1。AudioManager の元の音量に掛ける）
// ・フレームレート（30 / 60）。スマホは指定しないと 30fps になるので、既定は 60
// ・画面の揺れ（会心の一撃などで画面を揺らすか）
// ・振動（溜め・解放の手応えを、iPhone の振動で伝えるか）
//
// 端末に保存する（PlayerPrefs）。セーブデータ（savedata.json）とは別なので、
// データを削除しても設定は残る。
// 起動時に、どのシーンから始めても自動で反映する（シーンに置く必要はない）。
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
public static class GameSettings
{
    public static readonly int[] FrameRateChoices = { 30, 60 };

    const string BgmVolumeKey = "settings.bgmVolume";
    const string SeVolumeKey = "settings.seVolume";
    const string FrameRateKey = "settings.frameRate";
    const string ScreenShakeKey = "settings.screenShake";
    const string VibrationKey = "settings.vibration";
    const string ReleaseGuideKey = "settings.releaseGuide";

    const int DefaultFrameRate = 60;

    public static float BgmVolume
    {
        get => PlayerPrefs.GetFloat(BgmVolumeKey, 1f);
        set
        {
            PlayerPrefs.SetFloat(BgmVolumeKey, Mathf.Clamp01(value));
            PlayerPrefs.Save();
            ApplyVolume();
        }
    }

    public static float SeVolume
    {
        get => PlayerPrefs.GetFloat(SeVolumeKey, 1f);
        set
        {
            PlayerPrefs.SetFloat(SeVolumeKey, Mathf.Clamp01(value));
            PlayerPrefs.Save();
            ApplyVolume();
        }
    }

    public static int FrameRate
    {
        get => PlayerPrefs.GetInt(FrameRateKey, DefaultFrameRate);
        set
        {
            PlayerPrefs.SetInt(FrameRateKey, value);
            PlayerPrefs.Save();
            ApplyFrameRate();
        }
    }

    public static bool ScreenShake
    {
        get => PlayerPrefs.GetInt(ScreenShakeKey, 1) == 1;
        set
        {
            PlayerPrefs.SetInt(ScreenShakeKey, value ? 1 : 0);
            PlayerPrefs.Save();
        }
    }

    // ★ 2026-10-25：ドラッグで狙うスキルの感度（0＝鈍い〜1＝敏感）。指を動かした分に掛ける倍率（0.4〜1.6倍）
    const string DragSensitivityKey = "settings.dragSensitivity";
    public static float DragSensitivity
    {
        get => PlayerPrefs.GetFloat(DragSensitivityKey, 0.5f);   // 0.5＝指と同じだけ動く
        set { PlayerPrefs.SetFloat(DragSensitivityKey, Mathf.Clamp01(value)); PlayerPrefs.Save(); }
    }

    // ★ 2026-10-25：ステージ中のスキル一覧を、端に重ねずに画面の外まで送る（最初と最後のカードは画面の外へ出ない）
    const string HandFreeScrollKey = "settings.handFreeScroll";
    public static bool HandFreeScroll
    {
        get => PlayerPrefs.GetInt(HandFreeScrollKey, 0) == 1;
        set { PlayerPrefs.SetInt(HandFreeScrollKey, value ? 1 : 0); PlayerPrefs.Save(); }
    }

    // ★ 2026-10-25：使ったスキル（クールタイム中）の置き場所。0＝右端に小さく重ねる／1＝その場に同じ大きさで残す／2＝一覧の上の右に小さく並べる
    public static readonly string[] CooldownPlacementNames = { "右に重ねる", "そのまま", "右上に並べる" };
    const string CooldownPlacementKey = "settings.cooldownPlacement";
    public static int CooldownPlacement
    {
        get => Mathf.Clamp(PlayerPrefs.GetInt(CooldownPlacementKey, 0), 0, 2);
        set { PlayerPrefs.SetInt(CooldownPlacementKey, Mathf.Clamp(value, 0, 2)); PlayerPrefs.Save(); }
    }

    // ★ 長押しを離した時に当たる所の表示（近接の台形・遠距離の光の筋。ReleaseRangePreview）。2026-10-23
    public static bool ReleaseGuide
    {
        get => PlayerPrefs.GetInt(ReleaseGuideKey, 1) == 1;
        set
        {
            PlayerPrefs.SetInt(ReleaseGuideKey, value ? 1 : 0);
            PlayerPrefs.Save();
        }
    }

    public static bool Vibration
    {
        get => PlayerPrefs.GetInt(VibrationKey, 1) == 1;
        set
        {
            PlayerPrefs.SetInt(VibrationKey, value ? 1 : 0);
            PlayerPrefs.Save();
        }
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void ApplyOnStartup()
    {
        ApplyFrameRate();
    }

    static void ApplyFrameRate()
    {
        // vSyncCount が 0 でないと、targetFrameRate が無視される環境がある
        QualitySettings.vSyncCount = 0;
        Application.targetFrameRate = FrameRate;
    }

    static void ApplyVolume()
    {
        if (AudioManager.Instance != null)
            AudioManager.Instance.ApplyVolumeSettings();
    }
}
