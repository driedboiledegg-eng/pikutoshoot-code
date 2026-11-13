using UnityEngine;
using UnityEngine.SceneManagement;
using System.Collections;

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
        // ★ 2026-11-13 タイトルのシーン（最初のシーン）ではタイトルの曲（bgm_title。無ければホームの曲）
        if (SceneManager.GetActiveScene().name == "Title") Sound.PlayBgm(homeBGM, Sound.BgmTitle, Sound.BgmHome);
        else Sound.PlayBgm(homeBGM, Sound.BgmHome);
    }

    // ★ 2026-11-13 ストーリーの画面（プロローグなど）の間だけ別の曲を流し、終わったら元の曲（と重ねる音）に戻す
    AudioClip storyReturnClip, storyReturnLayer;

    public void PlayStoryBGM(AudioClip story)
    {
        if (story == null || bgmSource == null) return;
        if (bgmSource.clip == story && bgmSource.isPlaying) return;
        storyReturnClip = bgmSource.clip;
        storyReturnLayer = layerSource != null && layerSource.clip != null ? layerSource.clip : null;
        PlayBGM(story);
    }

    public void EndStoryBGM()
    {
        if (storyReturnClip == null) return;
        AudioClip c = storyReturnClip, l = storyReturnLayer;
        storyReturnClip = null; storyReturnLayer = null;
        if (l != null) PlayBGMWithLayer(c, l); else PlayBGM(c);
    }

    // ===== BGM =====

    // ★ 2026-11-09：重ねる音（ボスの時に「目覚め」へ重ねる重い音など）。元の曲と同じ瞬間に音量0で流しておき、ボスの時に上げる
    AudioSource layerSource;
    float layerLevel;
    Coroutine layerFade;

    // BGMを再生する
    public void PlayBGM(AudioClip clip)
    {
        if (clip == null) return;
        if (bgmSource == null) return;

        // 同じBGMが再生中なら何もしない
        if (bgmSource.clip == clip &&
            bgmSource.isPlaying) return;

        StopLayer();

        bgmSource.clip = clip;
        bgmSource.loop = true;   // ★ 2026-11-09：BGM は切れ目なくくり返すように作ってある（Inspector の設定に頼らない）
        bgmSource.Play();
    }

    // BGMを止める
    public void StopBGM()
    {
        if (bgmSource == null) return;
        bgmSource.Stop();
        StopLayer();
    }

    // 曲と、それに重ねる音（同じ長さ）を、同じ瞬間から流す。重ねる音は音量0から（RaiseLayer で上げる）
    public void PlayBGMWithLayer(AudioClip clip, AudioClip layer)
    {
        if (clip == null || bgmSource == null) return;
        if (layer == null) { PlayBGM(clip); return; }
        if (layerSource == null)
        {
            layerSource = gameObject.AddComponent<AudioSource>();
            layerSource.playOnAwake = false;
            layerSource.outputAudioMixerGroup = bgmSource.outputAudioMixerGroup;
            layerSource.spatialBlend = bgmSource.spatialBlend;
            layerSource.priority = bgmSource.priority;
        }
        if (layerFade != null) { StopCoroutine(layerFade); layerFade = null; }
        bgmSource.Stop(); layerSource.Stop();
        bgmSource.clip = clip; bgmSource.loop = true;
        layerSource.clip = layer; layerSource.loop = true;
        layerLevel = 0f;
        ApplyVolumeSettings();
        double at = AudioSettings.dspTime + 0.1;   // 2つを同じ瞬間に始める（少しでもずれると、同じ所が二重に聞こえる）
        bgmSource.PlayScheduled(at);
        layerSource.PlayScheduled(at);
    }

    // ★ 2026-11-09：今の曲（と重ねる音）を下げながら、新しい曲を fade 秒で上げる（ボスの登場で曲を変える時。急に変わらないように）
    public void CrossfadeBGM(AudioClip clip, float fade = 2f)
    {
        if (clip == null || bgmSource == null) return;
        if (bgmSource.clip == clip && bgmSource.isPlaying) return;
        if (!bgmSource.isPlaying || fade <= 0f) { PlayBGM(clip); return; }
        AudioSource next = gameObject.AddComponent<AudioSource>();
        next.playOnAwake = false;
        next.outputAudioMixerGroup = bgmSource.outputAudioMixerGroup;
        next.spatialBlend = bgmSource.spatialBlend;
        next.priority = bgmSource.priority;
        next.clip = clip; next.loop = true; next.volume = 0f;
        next.Play();
        AudioSource old = bgmSource, oldLayer = layerSource != null && layerSource.isPlaying ? layerSource : null;
        if (layerFade != null) { StopCoroutine(layerFade); layerFade = null; }
        bgmSource = next;
        if (oldLayer != null) layerSource = null;   // 重ねる音も一緒に下げて消す
        layerLevel = 0f;
        StartCoroutine(Crossfade(old, oldLayer, next, fade));
    }

    IEnumerator Crossfade(AudioSource old, AudioSource oldLayer, AudioSource next, float fade)
    {
        float a = old != null ? old.volume : 0f, b = oldLayer != null ? oldLayer.volume : 0f;
        for (float t = 0f; t < fade; t += Time.unscaledDeltaTime)
        {
            float k = t / fade;
            if (next != null && next == bgmSource) next.volume = baseBgmVolume * GameSettings.BgmVolume * Mathf.Sin(k * Mathf.PI * 0.5f);
            if (old != null) old.volume = a * Mathf.Cos(k * Mathf.PI * 0.5f);
            if (oldLayer != null) oldLayer.volume = b * Mathf.Cos(k * Mathf.PI * 0.5f);
            yield return null;
        }
        if (old != null && old != bgmSource) Destroy(old);
        if (oldLayer != null) Destroy(oldLayer);
        ApplyVolumeSettings();
    }

    // 重ねる音を fade 秒で上げる。重ねる音が流れていなければ false
    public bool RaiseLayer(float fade = 2f)
    {
        if (layerSource == null || layerSource.clip == null || !layerSource.isPlaying) return false;
        if (layerFade != null) StopCoroutine(layerFade);
        layerFade = StartCoroutine(FadeLayer(1f, fade));
        return true;
    }

    IEnumerator FadeLayer(float to, float fade)
    {
        float from = layerLevel;
        for (float t = 0f; t < fade; t += Time.unscaledDeltaTime)
        {
            layerLevel = Mathf.Lerp(from, to, t / fade);
            ApplyVolumeSettings();
            yield return null;
        }
        layerLevel = to;
        ApplyVolumeSettings();
        layerFade = null;
    }

    void StopLayer()
    {
        if (layerFade != null) { StopCoroutine(layerFade); layerFade = null; }
        if (layerSource != null) layerSource.Stop();
        layerLevel = 0f;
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
        if (layerSource != null) layerSource.volume = baseBgmVolume * GameSettings.BgmVolume * layerLevel;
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