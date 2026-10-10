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

    void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);
        }
        else
        {
            Destroy(gameObject);
        }
    }

    void Start()
    {
        PlayBGM(homeBGM);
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
        bgmSource.Play();
    }

    // BGMを止める
    public void StopBGM()
    {
        if (bgmSource == null) return;
        bgmSource.Stop();
    }

    // BGMの音量を変える（0〜1）
    public void SetBGMVolume(float volume)
    {
        if (bgmSource == null) return;
        bgmSource.volume =
            Mathf.Clamp01(volume);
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

    // SEの音量を変える（0〜1）
    public void SetSEVolume(float volume)
    {
        if (seSource == null) return;
        seSource.volume =
            Mathf.Clamp01(volume);
    }
}