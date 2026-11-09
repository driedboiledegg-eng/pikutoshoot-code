using UnityEngine;

public class AudioManager : MonoBehaviour
{
    public static AudioManager Instance;

    [Header("=== BGM用のAudioSource ===")]
    public AudioSource bgmSource;

    [Header("=== SE用のAudioSource ===")]
    public AudioSource seSource;

    [Header("=== 共通BGM ===")]
    [Tooltip("ホーム画面のBGM")]
    public AudioClip homeBGM;

    [Header("=== 共通SE ===")]
    [Tooltip("近接武器の攻撃音")]
    public AudioClip meleeAttackSE;
    [Tooltip("遠距離武器の攻撃音")]
    public AudioClip rangedAttackSE;
    [Tooltip("敵にヒットした時の音")]
    public AudioClip hitSE;
    [Tooltip("スキル発動音")]
    public AudioClip skillSE;
    [Tooltip("ステージクリア音")]
    public AudioClip clearSE;
    [Tooltip("ゲームオーバー音")]
    public AudioClip gameOverSE;

    // ★ Inspector で決めた元の音量。設定画面の音量（GameSettings）をこれに掛ける
    float baseBgmVolume = 1f;
    float baseSeVolume = 1f;

    void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);
            if (bgmSource != null) baseBgmVolume = bgmSource.volume;
            if (seSource != null) baseSeVolume = seSource.volume;
            ApplyVolumeSettings();
        }
        else
        {
            Destroy(gameObject);
        }
    }

    void Start()
    {
        Sound.PlayBgm(homeBGM, Sound.BgmHome);
    }

    // ===== BGM =====

    // BGMを再生する
    public void PlayBGM(AudioClip clip)
    {
        if (clip == null) return;
        if (bgmSource == null) return;

        // 同じBGMが再生中なら何もしない
        if (bgmSource.clip == clip &&
            bgmSource.isPlaying) return;

        bgmSource.clip = clip;
        bgmSource.loop = true;   // ★ 2026-11-09：BGM は切れ目なくくり返すように作ってある（Inspector の設定に頼らない）
        bgmSource.Play();
    }

    // BGMを止める
    public void StopBGM()
    {
        if (bgmSource == null) return;
        bgmSource.Stop();
    }

    // BGMの元の音量を変える（0〜1）。実際の音量は、これに設定画面の音量を掛けたもの
    public void SetBGMVolume(float volume)
    {
        baseBgmVolume = Mathf.Clamp01(volume);
        ApplyVolumeSettings();
    }

    // 設定画面の音量（GameSettings）を反映する
    public void ApplyVolumeSettings()
    {
        if (bgmSource != null) bgmSource.volume = baseBgmVolume * GameSettings.BgmVolume;
        if (seSource != null) seSource.volume = baseSeVolume * GameSettings.SeVolume;
    }

    // ===== SE =====

    // 効果音を再生する（汎用）
    public void PlaySE(AudioClip clip)
    {
        if (clip == null) return;
        if (seSource == null) return;
        seSource.PlayOneShot(clip);
    }

    // 近接武器の攻撃音
    public void PlayMeleeAttackSE()
        => PlaySE(meleeAttackSE);

    // 遠距離武器の攻撃音
    public void PlayRangedAttackSE()
        => PlaySE(rangedAttackSE);

    // ヒット音
    public void PlayHitSE()
        => PlaySE(hitSE);

    // スキル発動音
    public void PlaySkillSE()
        => PlaySE(skillSE);

    // クリア音
    public void PlayClearSE()
        => PlaySE(clearSE);

    // ゲームオーバー音
    public void PlayGameOverSE()
        => PlaySE(gameOverSE);

    // SEの元の音量を変える（0〜1）。実際の音量は、これに設定画面の音量を掛けたもの
    public void SetSEVolume(float volume)
    {
        baseSeVolume = Mathf.Clamp01(volume);
        ApplyVolumeSettings();
    }
}