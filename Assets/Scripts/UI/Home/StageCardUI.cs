using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections;

// ステージカード／マップ上のステージマーカー、どちらにも使う表示クラス
// ・ロック／クリア状態の表示
// ・解放・クリアの演出
// ・選択中かどうかの表示
public class StageCardUI : MonoBehaviour
{
    [Header("=== UI要素 ===")]
    public Image stageImage;
    public TextMeshProUGUI stageNameText;
    public GameObject clearedMark;

    [Header("=== ロック表示 ===")]
    [Tooltip("ロック中に表示するオブジェクト\n" +
             "（鍵のアイコンや暗いオーバーレイなど）")]
    public GameObject lockOverlay;

    [Tooltip("ロック中はカードをタップできなくする")]
    public Button cardButton;

    [Header("=== 演出：解放・クリア ===")]
    [Tooltip("解放された瞬間に光るフラッシュの色")]
    public Color unlockFlashColor = new Color(1f, 0.82f, 0.3f, 0.9f);   // 2026-10-26 青→金（演出は UnlockGold を使う）

    [Tooltip("クリアした瞬間に光るフラッシュの色")]
    public Color clearFlashColor = new Color(1f, 0.85f, 0.2f, 0.85f);

    [Tooltip("ロックが解けるまでの時間")]
    public float unlockRevealDuration = 0.45f;

    [Tooltip("フラッシュ・ポップ演出の長さ")]
    public float popDuration = 0.35f;

    [Tooltip("広がる衝撃波リングの大きさ（カードサイズに対する倍率）")]
    public float ringExpandScale = 1.8f;

    [Header("=== 選択中の表示 ===")]
    [Tooltip("選択中に周りへ出る枠の色")]
    public Color selectedFrameColor = new Color(1f, 0.85f, 0.2f, 1f);

    [Tooltip("選択中に少しだけ大きく表示する倍率")]
    public float selectedScale = 1.08f;

    [Tooltip("選択枠のスプライト（未設定なら四角。マーカーには丸を渡す）")]
    public Sprite selectionFrameSprite;

    [Tooltip("選択枠が本体からどれだけはみ出すか（ピクセル）")]
    public float selectionFramePadding = 10f;

    // ★ 選んだ時の光をゆっくり脈打たせる（依頼書のカード）
    [HideInInspector] public bool pulseSelection;

    void Update()
    {
        if (!pulseSelection || selectionFrameImage == null || !selectionFrameImage.gameObject.activeSelf) return;
        float k = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 3f);
        Color c = selectedFrameColor;
        c.a *= Mathf.Lerp(0.55f, 1f, k);
        selectionFrameImage.color = c;
        selectionFrameImage.transform.localScale = Vector3.one * Mathf.Lerp(0.98f, 1.03f, k);
    }

    // ★ 依頼書として置いた時の傾き（選ぶとまっすぐになる。StageDocument）
    [HideInInspector] public float restAngle;

    private MonoBehaviour manager;
    private StageData stageData;
    public StageData Stage => stageData;   // 初めてのホームの案内で、どのステージのカードかを調べる

    // 遅延生成して使い回す演出用のパーツ
    private Image flashOverlayImage;
    private Image selectionFrameImage;

    // 選択中は少し大きく表示するので、演出の戻り先サイズとして覚えておく
    private float baseScale = 1f;

    // ロックオーバーレイの元の色（演出でアルファを変えるので覚えておく）
    private Color lockOverlayBaseColor = Color.clear;

    private static readonly Color LockedTint = new Color(0.4f, 0.4f, 0.4f, 1f);

    public void Setup(StageData data, MonoBehaviour mgr)
    {
        stageData = data;
        manager = mgr;

        // ロックオーバーレイの元の色を一度だけ覚えておく
        if (lockOverlayBaseColor.a <= 0f && lockOverlay != null)
        {
            Image overlayImg = lockOverlay.GetComponent<Image>();
            if (overlayImg != null)
                lockOverlayBaseColor = overlayImg.color;
        }

        // ステージ名を表示
        if (stageNameText != null)
            stageNameText.text = data.stageName;

        // ステージ画像を表示
        if (stageImage != null && data.stageImage != null)
            stageImage.sprite = data.stageImage;

        holdLocked = GameManager.Instance != null && GameManager.Instance.HasPendingUnlockAnim(data.stageName);

        // ★ まず必ず「正しい最終的な見た目」を適用する
        //   （演出は後からStageSelectManagerが重ねて再生する。
        //     こうしておけば、演出が再生されなかった・途中で
        //     中断された場合でも、暗いまま固定されることがない）
        ApplyFinalVisual();
    }

    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    // ★ 今の進行状況に合わせた、正しい最終的な見た目を適用する
    //
    // 解放済みなら明るく・タップ可能に、ロック中なら暗く。
    // 演出の途中で画面が閉じられても破綻しないよう、
    // Setup時とOnDisable時に必ずこれを通す。
    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    // ★ 2026-10-26：これから解放の演出をするステージは、演出が始まるまで鍵の掛かった見た目のまま（地図を開いた時から）
    [System.NonSerialized] public bool holdLocked;

    void ApplyFinalVisual()
    {
        if (stageData == null) return;

        bool isLocked = !StageProgress.IsUnlocked(stageData) || holdLocked;
        bool isCleared = StageProgress.IsCleared(stageData);

        if (clearedMark != null)
        {
            clearedMark.SetActive(isCleared);
            clearedMark.transform.localScale = Vector3.one;
        }

        if (lockOverlay != null)
        {
            lockOverlay.SetActive(isLocked);

            // 演出でアルファを下げた状態のまま残らないよう元に戻す
            Image overlayImg = lockOverlay.GetComponent<Image>();
            if (overlayImg != null && lockOverlayBaseColor.a > 0f)
                overlayImg.color = lockOverlayBaseColor;
        }

        if (cardButton != null)
            cardButton.interactable = !isLocked;

        if (stageImage != null)
            stageImage.color = isLocked ? LockedTint : Color.white;
    }

    // 見た目を差し替えた後に、ロックの覆いの色を覚え直す（StageDocument）
    public void RememberLockColor()
    {
        Image overlayImg = lockOverlay != null ? lockOverlay.GetComponent<Image>() : null;
        if (overlayImg != null) lockOverlayBaseColor = overlayImg.color;
    }

    // ─── 選択中かどうかの表示 ───────────────────
    public void SetSelected(bool selected)
    {
        EnsureSelectionFrame();

        if (selectionFrameImage != null)
            selectionFrameImage.gameObject.SetActive(selected);

        baseScale = selected ? selectedScale : 1f;
        transform.localScale = Vector3.one * baseScale;
        transform.localRotation = Quaternion.Euler(0f, 0f, selected ? 0f : restAngle);
        // ★ 並び順は変えない（変えると横並びの中で右端へ動いてしまう）
    }

    public void OnCardTapped()
    {
        if (manager == null || stageData == null) return;

        // ★ ロック中はタップを無視する
        if (!StageProgress.IsUnlocked(stageData))
        {
            Debug.Log("このステージはまだ解放されていません！");
            return;
        }

        // StageSelectManagerとして呼び出す
        StageSelectManager ssm =
            manager as StageSelectManager;
        if (ssm != null)
        {
            // ★ 依頼書（ステージの絵がある方）は、押すとそのまま裏返って詳細を開く。地図の印は選ぶだけ
            if (stageImage != null) ssm.OpenStageFromCard(stageData, this);
            else ssm.OnMapMarkerTapped(stageData);   // ★ 2026-11-01 地図の印：下の依頼書をそこまで送って詳細を開く
        }
    }

    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    // ★ 解放演出を再生する（ステージ選択画面が開かれた時に
    //   StageSelectManagerから呼ばれる）
    //
    // 表示が非アクティブでコルーチンを開始できない場合は
    // 演出を諦めるだけで、見た目は正しい状態のままにしておく
    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    public void PlayUnlockEffect()
    {
        if (!isActiveAndEnabled)
        {
            ApplyFinalVisual();
            return;
        }
        StartCoroutine(UnlockEffectCoroutine());
    }

    public void PlayClearEffect()
    {
        if (!isActiveAndEnabled)
        {
            ApplyFinalVisual();
            return;
        }
        StartCoroutine(ClearEffectCoroutine());
    }

    // ─── 解放演出（2026-10-26）：鍵の掛かったカードが震え、くるりと裏返って、解放されたカードになる。光は金色 ───
    //   以前は、解放済みのカードが小さくなり、青く光って戻るだけだった
    static readonly Color UnlockGold = new Color(1f, 0.82f, 0.3f, 0.9f);

    IEnumerator UnlockEffectCoroutine()
    {
        // ① まずロック中の見た目（鍵の覆い・暗い絵）を見せる（地図を開いた時から、この見た目になっている）
        holdLocked = true;
        Image overlayImg = lockOverlay != null ? lockOverlay.GetComponent<Image>() : null;
        if (lockOverlay != null)
        {
            lockOverlay.SetActive(true);
            if (overlayImg != null && lockOverlayBaseColor.a > 0f) overlayImg.color = lockOverlayBaseColor;
        }
        if (stageImage != null) stageImage.color = LockedTint;
        if (cardButton != null) cardButton.interactable = false;
        Vector3 rest = Vector3.one * baseScale;
        transform.localScale = rest;
        yield return new WaitForSecondsRealtime(0.25f);

        // ② 鍵がガタガタ震え、金色の光がにじむ
        // ★ 2026-11-09：解放の音は、震える → 紙がめくれる → 表になって光る の流れに時間を合わせてあるので、ここ（震え始め）で鳴らす
        Sound.Play(Sound.UiUnlock, 1f, null, 0.05f, 0f);
        PlayFlash(new Color(UnlockGold.r, UnlockGold.g, UnlockGold.b, 0.35f));
        yield return StartCoroutine(ShakeCard(0.35f, 6f));

        // ③ くるりと裏返る（横に縮む → 解放の見た目に替える → 広がる）
        const float half = 0.16f;
        for (float t = 0f; t < half; t += Time.unscaledDeltaTime)
        {
            float k = t / half;
            transform.localScale = new Vector3(rest.x * Mathf.Cos(k * Mathf.PI * 0.5f), rest.y * (1f + 0.08f * k), 1f);
            yield return null;
        }
        if (lockOverlay != null) lockOverlay.SetActive(false);
        holdLocked = false;
        ApplyFinalVisual();
        for (float t = 0f; t < half; t += Time.unscaledDeltaTime)
        {
            float k = t / half;
            transform.localScale = new Vector3(rest.x * Mathf.Sin(k * Mathf.PI * 0.5f), rest.y * (1.08f - 0.08f * k), 1f);
            yield return null;
        }
        transform.localScale = rest;

        // ④ 表になった瞬間に金色の光と輪、少し弾む
        PlayFlash(UnlockGold);
        PlayRing(UnlockGold);
        Haptics.Light();
        for (float t = 0f; t < 0.3f; t += Time.unscaledDeltaTime)
        {
            transform.localScale = rest * (1f + 0.08f * Mathf.Sin(t / 0.3f * Mathf.PI));
            yield return null;
        }

        // ★ 最後に必ず正しい見た目へ揃えて終わる
        transform.localScale = rest;
        ApplyFinalVisual();
    }

    // ─── クリア演出：金色に光ってクリアマークがポップインする ───
    // ─── クリア演出：「討伐済」の判子が上から押される（2026-10-25。以前は光るだけだった）───
    //   判子が大きく・薄く浮かんだ所から、勢いよく紙に押し付けられ（少しつぶれて戻る）、紙が揺れ、朱肉の粒が散る
    IEnumerator ClearEffectCoroutine()
    {
        if (clearedMark == null) { ApplyFinalVisual(); yield break; }
        clearedMark.SetActive(true);
        Transform mark = clearedMark.transform;
        CanvasGroup cg = clearedMark.GetComponent<CanvasGroup>();
        if (cg == null) cg = clearedMark.AddComponent<CanvasGroup>();
        Quaternion rest = mark.localRotation;

        // ① 浮かんで構える（大きく・薄く、少し傾いて）
        for (float t = 0f; t < 0.22f; t += Time.unscaledDeltaTime)
        {
            float k = t / 0.22f;
            mark.localScale = Vector3.one * Mathf.Lerp(3.2f, 2.6f, k);
            mark.localRotation = rest * Quaternion.Euler(0f, 0f, Mathf.Lerp(-14f, -8f, k));
            cg.alpha = Mathf.Lerp(0f, 0.55f, k);
            yield return null;
        }
        // ② 勢いよく押し付ける
        for (float t = 0f; t < 0.12f; t += Time.unscaledDeltaTime)
        {
            float k = t / 0.12f;
            k = k * k;
            mark.localScale = Vector3.one * Mathf.Lerp(2.6f, 0.88f, k);
            mark.localRotation = rest * Quaternion.Euler(0f, 0f, Mathf.Lerp(-8f, 0f, k));
            cg.alpha = Mathf.Lerp(0.55f, 1f, k);
            yield return null;
        }
        // ③ 押した瞬間：紙が揺れ、朱肉の粒が散る
        Sound.Play(Sound.UiStamp);   // ★ 2026-10-26 判子が押された
        StartCoroutine(ShakeCard(0.18f, 7f));
        PlayRing(new Color(0.72f, 0.12f, 0.08f, 0.55f));
        Haptics.Light();
        // ④ 少しつぶれた判子が戻る
        for (float t = 0f; t < 0.16f; t += Time.unscaledDeltaTime)
        {
            mark.localScale = Vector3.one * Mathf.Lerp(0.88f, 1f, t / 0.16f);
            yield return null;
        }
        mark.localScale = Vector3.one;
        mark.localRotation = rest;
        cg.alpha = 1f;
        ApplyFinalVisual();
    }

    IEnumerator ShakeCard(float duration, float amount)
    {
        RectTransform rt = (RectTransform)transform;
        Vector2 basePos = rt.anchoredPosition;
        for (float t = 0f; t < duration; t += Time.unscaledDeltaTime)
        {
            float a = amount * (1f - t / duration);
            rt.anchoredPosition = basePos + new Vector2(Random.Range(-a, a), Random.Range(-a, a));
            yield return null;
        }
        rt.anchoredPosition = basePos;
    }

    // ★ 演出の途中で画面が閉じられてもおかしな見た目で固まらないよう、
    //   非表示になるタイミングで必ず正しい状態へ戻す
    void OnDisable()
    {
        StopAllCoroutines();
        holdLocked = false;   // 演出の途中で閉じた：次に開いた時は解放済みの見た目で
        transform.localScale = Vector3.one * baseScale;   // 裏返る途中で止まっても、細いまま残らないように
        ApplyFinalVisual();
    }

    // ─── カード全体を覆う光のフラッシュ（遅延生成して使い回す） ───
    void EnsureFlashOverlay()
    {
        if (flashOverlayImage != null) return;

        flashOverlayImage = CreateOverlayImage(
            "CardFlash_Auto", CommonEffectSprites.Glow, 0f);
    }

    // ─── 選択中に表示する枠（遅延生成して使い回す） ───
    void EnsureSelectionFrame()
    {
        if (selectionFrameImage != null) return;

        selectionFrameImage = CreateOverlayImage(
            "SelectionFrame_Auto", selectionFrameSprite, selectionFramePadding);

        if (selectionFrameImage == null) return;

        selectionFrameImage.color = selectedFrameColor;
        // ★ 枠は本体の後ろに敷いて、周りがフチ取られたように見せる
        selectionFrameImage.transform.SetAsFirstSibling();
        selectionFrameImage.gameObject.SetActive(false);
    }

    // 本体と同じ大きさ（padding分だけ外側）に広がるImageを作る共通処理
    Image CreateOverlayImage(string name, Sprite sprite, float padding)
    {
        GameObject obj = new GameObject(name, typeof(RectTransform));
        obj.transform.SetParent(transform, false);

        RectTransform rt = obj.GetComponent<RectTransform>();
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = new Vector2(-padding, -padding);
        rt.offsetMax = new Vector2(padding, padding);

        Image img = obj.AddComponent<Image>();
        img.sprite = sprite;
        img.raycastTarget = false;
        img.color = new Color(1f, 1f, 1f, 0f);

        return img;
    }

    void PlayFlash(Color color)
    {
        EnsureFlashOverlay();
        if (flashOverlayImage == null) return;

        flashOverlayImage.transform.SetAsLastSibling();
        StartCoroutine(FlashCoroutine(color));
    }

    IEnumerator FlashCoroutine(Color color)
    {
        flashOverlayImage.gameObject.SetActive(true);

        float t = 0f;
        while (t < popDuration)
        {
            t += Time.deltaTime;
            float ratio = t / popDuration;

            // 前半で一気に明るく、後半でスッと消える
            float alpha = ratio < 0.3f
                ? Mathf.Lerp(0f, color.a, ratio / 0.3f)
                : Mathf.Lerp(color.a, 0f, (ratio - 0.3f) / 0.7f);

            flashOverlayImage.color = new Color(color.r, color.g, color.b, alpha);
            yield return null;
        }

        flashOverlayImage.color = new Color(color.r, color.g, color.b, 0f);
        flashOverlayImage.gameObject.SetActive(false);
    }

    // ─── 外側へ広がって消える衝撃波リング（使い捨て） ───
    void PlayRing(Color color)
    {
        if (CommonEffectSprites.ShockwaveRing == null) return;

        Image ring = CreateOverlayImage(
            "CardRing_Auto", CommonEffectSprites.ShockwaveRing, 0f);
        if (ring == null) return;

        ring.transform.SetAsLastSibling();
        StartCoroutine(RingCoroutine(ring, color));
    }

    IEnumerator RingCoroutine(Image ring, Color color)
    {
        float duration = popDuration * 1.6f;
        float t = 0f;

        while (t < duration)
        {
            t += Time.deltaTime;
            float ratio = Mathf.Clamp01(t / duration);

            float scale = Mathf.Lerp(0.4f, ringExpandScale, ratio);
            ring.transform.localScale = Vector3.one * scale;

            float alpha = Mathf.Lerp(color.a, 0f, ratio);
            ring.color = new Color(color.r, color.g, color.b, alpha);

            yield return null;
        }

        Destroy(ring.gameObject);
    }

    // ─── 一気に拡大してから収まる、ポップな演出 ───
    // endScale：演出が終わった時に戻るサイズ（選択中は少し大きいまま戻す）
    IEnumerator PopScale(Transform target, float endScale)
    {
        if (target == null) yield break;
        target.gameObject.SetActive(true);

        float t = 0f;
        while (t < popDuration)
        {
            t += Time.deltaTime;
            float ratio = Mathf.Clamp01(t / popDuration);

            float scale = ratio < 0.6f
                ? Mathf.Lerp(0f, 1.2f * endScale, ratio / 0.6f)
                : Mathf.Lerp(1.2f * endScale, endScale, (ratio - 0.6f) / 0.4f);

            target.localScale = Vector3.one * scale;
            yield return null;
        }

        target.localScale = Vector3.one * endScale;
    }

    // ─── ロックオーバーレイをフェードアウトさせながら消す ───
    IEnumerator FadeOutOverlay(Image overlayImg, GameObject overlayObj, float duration)
    {
        Color start = overlayImg.color;
        float t = 0f;

        while (t < duration)
        {
            t += Time.deltaTime;
            float alpha = Mathf.Lerp(start.a, 0f, t / duration);
            overlayImg.color = new Color(start.r, start.g, start.b, alpha);
            yield return null;
        }

        overlayObj.SetActive(false);
        overlayImg.color = start; // 次回また使う時のために元のアルファへ戻しておく
    }

    IEnumerator ColorLerp(Image img, Color from, Color to, float duration)
    {
        float t = 0f;
        while (t < duration)
        {
            t += Time.deltaTime;
            img.color = Color.Lerp(from, to, t / duration);
            yield return null;
        }
        img.color = to;
    }
}
