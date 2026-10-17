using UnityEngine;
using System.Collections;

// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
// ★ 魔法陣1つ分の「出現→回転しながら拡大→維持→消える」を担当する部品
//
// MagicCircleEffectManager.Spawn()から生成・初期化される。
// 直接使うのではなく、MagicCircleEffectManager経由で使う想定。
//
// ★ サイズの扱いについて：
// finalScaleは「ワールド座標での直径（単位）」として渡される。
// transform.localScaleはスプライトの元画像サイズ（ピクセル数÷
// Pixels Per Unit）に対する倍率なので、そのままfinalScaleを
// localScaleに入れると画像が大きいほど意図よりずっと巨大に
// 表示されてしまう。そこでsprite.bounds.size（＝localScale=1の
// ときの実寸）で割って、正しい倍率に変換してから使う。
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
public class MagicCircleEffect : MonoBehaviour
{
    SpriteRenderer sr;
    float rotateSpeed;

    public void Init(
        Sprite sprite,
        Color color,
        Vector2 finalScale,
        float rotateSpeed,
        float growDuration,
        float holdDuration,
        float fadeOutDuration,
        string sortingLayer,
        int sortingOrder,
        float fadeOutExpandMultiplier = 1f)
    {
        sr = gameObject.AddComponent<SpriteRenderer>();
        sr.sprite = sprite;
        sr.color = new Color(color.r, color.g, color.b, 0f);

        Shader shader = Shader.Find("Particles/Additive");
        if (shader == null) shader = Shader.Find("Sprites/Default");
        Material mat = new Material(shader);
        mat.mainTexture = sprite.texture;
        sr.material = mat;

        RenderLayers.Set(sr, sortingLayer);
        sr.sortingOrder = sortingOrder;

        this.rotateSpeed = rotateSpeed;
        transform.localScale = Vector3.zero;

        // ★ finalScale（欲しい実寸）を、スプライトの元サイズで割って
        //   正しいlocalScaleの倍率に変換する
        Vector2 nativeSize = sprite.bounds.size;
        Vector2 targetLocalScale = new Vector2(
            finalScale.x / Mathf.Max(0.0001f, nativeSize.x),
            finalScale.y / Mathf.Max(0.0001f, nativeSize.y));

        StartCoroutine(Run(
            color, targetLocalScale, growDuration, holdDuration, fadeOutDuration,
            fadeOutExpandMultiplier));
    }

    void Update()
    {
        // ★ 常に回り続けることで「魔法陣が働いている」感を出す
        if (rotateSpeed != 0f)
            transform.Rotate(0f, 0f, rotateSpeed * Time.deltaTime);
    }

    IEnumerator Run(
        Color targetColor, Vector2 targetLocalScale,
        float growDuration, float holdDuration, float fadeOutDuration,
        float fadeOutExpandMultiplier)
    {
        // ─── 出現：勢いよく拡大しながらフェードイン ───
        float t = 0f;
        while (t < growDuration)
        {
            t += Time.deltaTime;
            float ratio = Mathf.Clamp01(t / Mathf.Max(0.001f, growDuration));
            float ease = 1f - (1f - ratio) * (1f - ratio); // ease-out：勢いよく出て最後は落ち着く

            transform.localScale = new Vector3(
                targetLocalScale.x * ease, targetLocalScale.y * ease, 1f);
            sr.color = new Color(
                targetColor.r, targetColor.g, targetColor.b, targetColor.a * ease);

            yield return null;
        }
        transform.localScale = new Vector3(targetLocalScale.x, targetLocalScale.y, 1f);
        sr.color = targetColor;

        // ─── 維持：回転しながらそのまま表示 ───
        yield return new WaitForSeconds(holdDuration);

        // ─── 消える：フェードアウト（fadeOutExpandMultiplier>1なら拡大しながら消える）───
        t = 0f;
        Color startColor = sr.color;
        Vector2 fadeOutEndScale = targetLocalScale * Mathf.Max(1f, fadeOutExpandMultiplier);

        while (t < fadeOutDuration)
        {
            t += Time.deltaTime;
            float ratio = Mathf.Clamp01(t / Mathf.Max(0.001f, fadeOutDuration));

            sr.color = new Color(
                startColor.r, startColor.g, startColor.b,
                Mathf.Lerp(startColor.a, 0f, ratio));

            if (fadeOutExpandMultiplier > 1f)
            {
                Vector2 scale = Vector2.Lerp(targetLocalScale, fadeOutEndScale, ratio);
                transform.localScale = new Vector3(scale.x, scale.y, 1f);
            }

            yield return null;
        }

        Destroy(gameObject);
    }
}
