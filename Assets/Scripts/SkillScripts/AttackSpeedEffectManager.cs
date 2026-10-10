using UnityEngine;
using System.Collections;

// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
// ★ 攻撃速度上昇スキルの演出をまとめて再生するクラス
//
// AttackSpeedSkillと同じGameObjectに付けて使う。
// このスキルは今まで視覚エフェクトが一切なかったので、
// 発動フラッシュ＋持続中のオーラを新規に追加する。
//
// 演出の流れ：
//   ① 発動フラッシュ（PlayBuffの冒頭）
//   ② 持続中：プレイヤーに纏う回転オーラ（PlayBuff）
//   ③ 終了：オーラがフェードアウトして消える
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
public class AttackSpeedEffectManager : MonoBehaviour
{
    [Header("=== 使用テクスチャ ===")]
    [Tooltip("プレイヤーに纏わせるオーラのスプライト（円形推奨）")]
    public Sprite auraSprite;

    [Tooltip("発動フラッシュのスプライト（爆発のグロー流用可）")]
    public Sprite flashSprite;

    [Header("=== 色設定（速さらしい黄色系）===")]
    public Color auraColor = new Color(1f, 0.85f, 0.3f, 0.5f);
    public Color flashColor = new Color(1f, 0.95f, 0.6f, 1f);

    [Header("=== サイズ設定（ワールド単位）===")]
    [Tooltip("プレイヤーに纏うオーラの直径")]
    public float auraSize = 2.2f;

    [Tooltip("発動フラッシュが最大まで広がったときの直径")]
    public float flashMaxSize = 1.4f;

    [Header("=== タイミング設定 ===")]
    public float flashDuration = 0.15f;

    [Tooltip("オーラの回転速度（1秒あたり何度回るか）")]
    public float auraRotateSpeed = 200f;

    [Tooltip("オーラの明滅の速さ")]
    public float auraPulseSpeed = 2f;
    public float auraMinAlpha = 0.35f;
    public float auraMaxAlpha = 0.6f;

    [Tooltip("終了時、オーラがフェードアウトする長さ")]
    public float fadeOutDuration = 0.5f;

    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    // ★ 発動フラッシュ＋持続中のオーラをまとめて再生する
    // AttackSpeedSkill.csのApplySpeedBoost()から、
    // 効果時間（duration）を渡してStartCoroutineで呼ぶ想定
    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    public Coroutine PlayBuff(Transform target, float duration)
    {
        return StartCoroutine(BuffRoutine(target, duration));
    }

    IEnumerator BuffRoutine(Transform target, float duration)
    {
        if (target == null) yield break;

        // ① 発動フラッシュ
        PlayFlash(target.position);

        // ② 持続中のオーラ
        GameObject auraObj = null;
        SpriteRenderer auraRenderer = null;

        if (auraSprite != null)
        {
            auraObj = new GameObject("AttackSpeedAura_Auto");
            auraObj.transform.SetParent(target);
            auraObj.transform.localPosition = Vector3.zero;

            auraRenderer = auraObj.AddComponent<SpriteRenderer>();
            auraRenderer.sprite = auraSprite;
            auraRenderer.color = new Color(auraColor.r, auraColor.g, auraColor.b, 0f);
            auraRenderer.material = CreateAdditiveMaterial(auraSprite);
            auraRenderer.sortingLayerName = "Effect";
            auraRenderer.sortingOrder = 5;

            // ★ localScaleは元画像サイズに対する倍率なので、
            //   auraSize（実際に欲しい直径）をスプライトの実寸で割って
            //   正しい倍率に変換してから設定する
            Vector2 nativeSize = auraSprite.bounds.size;
            auraObj.transform.localScale = new Vector3(
                auraSize / Mathf.Max(0.0001f, nativeSize.x),
                auraSize / Mathf.Max(0.0001f, nativeSize.y),
                1f);
        }

        float t = 0f;
        float mainDuration = Mathf.Max(0f, duration - fadeOutDuration);

        while (t < mainDuration)
        {
            t += Time.deltaTime;

            if (auraObj != null)
            {
                auraObj.transform.Rotate(0f, 0f, auraRotateSpeed * Time.deltaTime);

                float wave = (Mathf.Sin(t * auraPulseSpeed * Mathf.PI * 2f) + 1f) * 0.5f;
                float alpha = Mathf.Lerp(auraMinAlpha, auraMaxAlpha, wave);
                auraRenderer.color = new Color(auraColor.r, auraColor.g, auraColor.b, alpha);
            }

            yield return null;
        }

        // ③ フェードアウトして消える
        if (auraObj != null)
        {
            float fadeElapsed = 0f;
            Color startColor = auraRenderer.color;

            while (fadeElapsed < fadeOutDuration)
            {
                fadeElapsed += Time.deltaTime;
                auraObj.transform.Rotate(0f, 0f, auraRotateSpeed * Time.deltaTime);

                float alpha = Mathf.Lerp(startColor.a, 0f, fadeElapsed / fadeOutDuration);
                auraRenderer.color = new Color(auraColor.r, auraColor.g, auraColor.b, alpha);
                yield return null;
            }

            Destroy(auraObj);
        }
    }

    void PlayFlash(Vector3 pos)
    {
        if (flashSprite == null) return;

        GameObject obj = new GameObject("AttackSpeedFlash_Auto");
        obj.transform.position = pos;

        SpriteRenderer sr = obj.AddComponent<SpriteRenderer>();
        sr.sprite = flashSprite;
        sr.color = flashColor;
        sr.material = CreateAdditiveMaterial(flashSprite);
        sr.sortingLayerName = "Effect";
        sr.sortingOrder = 12;

        // ★ localScaleは元画像サイズに対する倍率なので、
        //   flashMaxSize（実際に欲しい直径）をスプライトの実寸で割って
        //   正しい倍率に変換してから使う
        Vector2 nativeSize = flashSprite.bounds.size;
        float endScale = flashMaxSize / Mathf.Max(0.0001f, Mathf.Max(nativeSize.x, nativeSize.y));
        float startScale = endScale * 0.15f;

        StartCoroutine(AnimateScaleAndFade(obj.transform, sr, startScale, endScale, flashDuration));
        Destroy(obj, flashDuration + 0.3f);
    }

    IEnumerator AnimateScaleAndFade(
        Transform t, SpriteRenderer sr, float startScale, float endScale, float duration)
    {
        float elapsed = 0f;
        Color startColor = sr.color;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float ratio = Mathf.Clamp01(elapsed / duration);

            float scale = Mathf.Lerp(startScale, endScale, ratio);
            t.localScale = new Vector3(scale, scale, 1f);

            float alpha = Mathf.Lerp(startColor.a, 0f, ratio);
            sr.color = new Color(startColor.r, startColor.g, startColor.b, alpha);

            yield return null;
        }
    }

    Material CreateAdditiveMaterial(Sprite sprite)
    {
        Shader shader = Shader.Find("Particles/Additive");
        if (shader == null) shader = Shader.Find("Sprites/Default");

        Material mat = new Material(shader);
        if (sprite != null)
            mat.mainTexture = sprite.texture;
        return mat;
    }
}
