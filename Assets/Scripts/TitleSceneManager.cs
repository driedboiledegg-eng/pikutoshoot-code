using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using System.Collections;
using TMPro;

// タイトル画面の管理スクリプト
// Homeシーンに配置されているTitlePanelを制御する
public class TitleSceneManager : MonoBehaviour
{
    [Header("=== UI要素 ===")]
    [Tooltip("タイトルのテキスト（TextMeshPro）")]
    public TextMeshProUGUI titleText;

    [Tooltip("サブタイトルのテキスト（TextMeshPro）\n" +
             "省略可。設定しなくてもOK")]
    public TextMeshProUGUI subTitleText;

    [Tooltip("パーティクルを表示するCanvas\n" +
             "Hierarchyの Canvas をドラッグして設定してください")]
    public Canvas targetCanvas;

    [Tooltip("スタートボタン")]
    public Button startButton;

    [Tooltip("スタートボタンのテキスト（TextMeshPro）")]
    public TextMeshProUGUI startButtonText;

    [Header("=== 背景エフェクト設定 ===")]
    [Tooltip("背景パーティクルの色1（デフォルト：白）")]
    public Color particleColor1 = new Color(1f, 1f, 1f, 0.8f);

    [Tooltip("背景パーティクルの色2（デフォルト：薄い青紫）")]
    public Color particleColor2 = new Color(0.6f, 0.4f, 1f, 0.6f);

    [Header("=== 演出設定 ===")]
    [Tooltip("タイトルが出現するまでの時間（秒）")]
    public float titleFadeInTime = 1.5f;

    [Tooltip("スタートボタンが点滅する速さ")]
    public float buttonBlinkSpeed = 1.5f;

    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    // 内部変数
    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━

    // タイトルのフェードイン用
    private CanvasGroup titleCanvasGroup;
    // 画面全体のフェード用
    private CanvasGroup screenFadeGroup;

    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    // 起動時の処理
    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    void Start()
{
    // FadePanelのCanvasGroupを自動で探して設定する
    GameObject fadePanel =
        GameObject.Find("FadePanel");
    if (fadePanel != null)
    {
        CanvasGroup cg =
            fadePanel.GetComponent<CanvasGroup>();
        if (cg != null)
            SetScreenFadeGroup(cg);
    }
        StyleAsPaper();

        // ① タイトルテキストを設定する
        if (titleText != null)
        {
            titleText.text = "ORBITAL\nREQUIEM";
            // 最初は透明にしておく（フェードインする）
            titleText.alpha = 0f;
        }

        // ② サブタイトルテキストを設定する
        if (subTitleText != null)
        {
            subTitleText.text = "装備を奪い、軌道を描け";
            subTitleText.alpha = 0f;
        }

        // ③ スタートボタンのテキストを設定する
        if (startButtonText != null)
            startButtonText.text = "旅立つ";   // ★ 2026-10-22

        // ④ スタートボタンにクリック処理を登録する
        if (startButton != null)
            startButton.onClick.AddListener(OnStartButtonPressed);

        // ⑤ 背景パーティクルを生成する
        CreateBackgroundParticle();

        // ⑥ フェードイン演出を開始する
        StartCoroutine(PlayOpeningAnimation());
    }

    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    // オープニング演出コルーチン
    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    IEnumerator PlayOpeningAnimation()
    {
        // 少し待ってからタイトルをフェードインさせる
        yield return new WaitForSeconds(0.3f);

        // タイトルテキストをフェードインさせる
        float elapsed = 0f;
        while (elapsed < titleFadeInTime)
        {
            elapsed += Time.deltaTime;
            float t = elapsed / titleFadeInTime;

            if (titleText != null)
                titleText.alpha = Mathf.Lerp(0f, 1f, t);

            yield return null;
        }

        if (titleText != null) titleText.alpha = 1f;

        // サブタイトルもフェードインさせる
        elapsed = 0f;
        float subFadeTime = titleFadeInTime * 0.7f;
        while (elapsed < subFadeTime)
        {
            elapsed += Time.deltaTime;
            float t = elapsed / subFadeTime;

            if (subTitleText != null)
                subTitleText.alpha = Mathf.Lerp(0f, 1f, t);

            yield return null;
        }

        if (subTitleText != null) subTitleText.alpha = 1f;

        // スタートボタンを点滅させる
        StartCoroutine(BlinkStartButton());

        Debug.Log("🎮 タイトル画面 演出完了！");
    }

    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    // スタートボタンを点滅させるコルーチン
    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    IEnumerator BlinkStartButton()
    {
        if (startButtonText == null) yield break;

        while (true)
        {
            // sin波を使って滑らかに点滅させる
            float alpha = (Mathf.Sin(
                Time.time * buttonBlinkSpeed * Mathf.PI) + 1f) / 2f;
            // 0.4f〜1.0fの範囲で点滅（完全に消えないようにする）
            alpha = Mathf.Lerp(0.4f, 1.0f, alpha);
            startButtonText.alpha = alpha;
            yield return null;
        }
    }

    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    // スタートボタンを押したとき
    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    void OnStartButtonPressed()
    {
        Debug.Log("🎮 スタートボタンが押された！ → Homeシーンへ");

        // ボタンを無効化して2度押しを防ぐ
        if (startButton != null)
            startButton.interactable = false;

        // フェードアウトしてからシーン遷移する
        StartCoroutine(FadeOutAndLoadHome());
    }

    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    // フェードアウトしてHomeシーンに遷移するコルーチン
    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    IEnumerator FadeOutAndLoadHome()
    {
        // 黒いパネルで画面をフェードアウトさせる
        if (screenFadeGroup != null)
        {
            float elapsed = 0f;
            float fadeTime = 0.8f;
            while (elapsed < fadeTime)
            {
                elapsed += Time.deltaTime;
                screenFadeGroup.alpha = Mathf.Lerp(0f, 1f,
                    elapsed / fadeTime);
                yield return null;
            }
            screenFadeGroup.alpha = 1f;
        }
        else
        {
            // FadeパネルがなくてもHomeシーンへ遷移する
            yield return new WaitForSeconds(0.3f);
        }

        // Homeシーンに遷移する（Build Settings の1番）
        SceneManager.LoadScene("Home");
    }

    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    // フェードパネルを外から設定するメソッド
    // （Inspectorから設定できないので外から渡す）
    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    public void SetScreenFadeGroup(CanvasGroup group)
    {
        screenFadeGroup = group;
    }

    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    // 背景パーティクルをコードで生成する
    // 星・光の粒が画面全体でゆっくり漂う演出
    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    void CreateBackgroundParticle()
    {
        // ★ パーティクルはCanvasの子にせず、独立して配置する
        // カメラの前に配置してワールド座標で動かす
        GameObject particleObj =
            new GameObject("TitleParticle");

        // カメラの前方に配置する
        Camera cam = Camera.main;
        Vector3 camPos = cam != null
            ? cam.transform.position
            : Vector3.zero;
        // カメラの少し前（Z=0付近）に置く
        particleObj.transform.position =
            new Vector3(camPos.x, camPos.y, 0f);

        ParticleSystem ps =
            particleObj.AddComponent<ParticleSystem>();

        var main = ps.main;
        main.loop = true;
        main.maxParticles = 100;
        main.startLifetime =
            new ParticleSystem.MinMaxCurve(3f, 6f);
        main.startSpeed =
            new ParticleSystem.MinMaxCurve(0.1f, 0.4f);
        // カメラのサイズに合わせた粒サイズ
        main.startSize =
            new ParticleSystem.MinMaxCurve(0.04f, 0.12f);
        main.startColor =
            new ParticleSystem.MinMaxGradient(
                particleColor1, particleColor2);
        main.simulationSpace =
            ParticleSystemSimulationSpace.World;
        main.emitterVelocityMode =
            ParticleSystemEmitterVelocityMode.Transform;
        main.gravityModifier = -0.02f;

        var emission = ps.emission;
        emission.rateOverTime = 10f;

        // カメラに映る範囲（縦画面）から出す
        var shape = ps.shape;
        shape.enabled   = true;
        shape.shapeType = ParticleSystemShapeType.Box;
        // カメラのサイズに合わせた範囲
        float camHeight = cam != null
            ? cam.orthographicSize * 2f : 10f;
        float camWidth = camHeight * 0.6f;
        shape.scale = new Vector3(camWidth, camHeight, 0.1f);

        var colorOverLifetime = ps.colorOverLifetime;
        colorOverLifetime.enabled = true;
        Gradient gradient = new Gradient();
        gradient.SetKeys(
            new GradientColorKey[]
            {
                new GradientColorKey(Color.white, 0f),
                new GradientColorKey(Color.white, 1f)
            },
            new GradientAlphaKey[]
            {
                new GradientAlphaKey(0f,   0f),
                new GradientAlphaKey(0.9f, 0.2f),
                new GradientAlphaKey(0.9f, 0.7f),
                new GradientAlphaKey(0f,   1f)
            }
        );
        colorOverLifetime.color =
            new ParticleSystem.MinMaxGradient(gradient);

        var noise = ps.noise;
        noise.enabled     = true;
        noise.strength    = 0.2f;
        noise.frequency   = 0.5f;
        noise.scrollSpeed = 0.2f;

        // ★ スプライトのマテリアルを使う（塗りつぶし防止）
        var pRenderer =
            ps.GetComponent<ParticleSystemRenderer>();
        pRenderer.material =
            new Material(Shader.Find("Sprites/Default"));
        pRenderer.sortingOrder = 1;

        ps.Play();
        Debug.Log("✨ タイトル背景パーティクル生成！");
    }

    // ★ 2026-10-22：木の机に置いた古い紙（冒険の始まりの書状）の見た目にする
    void StyleAsPaper()
    {
        Canvas canvas = targetCanvas != null ? targetCanvas : FindObjectOfType<Canvas>();
        if (canvas == null) return;

        Transform bg = canvas.transform.Find("Background");
        if (bg != null)
        {
            Image img = bg.GetComponent<Image>();
            if (img != null) { img.sprite = PaperSprites.Wood; img.type = Image.Type.Tiled; img.color = UITheme.Background; }
            RectTransform br = (RectTransform)bg;
            br.anchorMin = Vector2.zero; br.anchorMax = Vector2.one; br.offsetMin = br.offsetMax = Vector2.zero;
        }

        // 書状（古い紙）を、タイトルとボタンの後ろに
        if (titleText != null && canvas.transform.Find("TitleSheet") == null)
        {
            Image sheet = UITheme.NewPanel(canvas.transform, UITheme.Panel, "TitleSheet");
            sheet.pixelsPerUnitMultiplier = 0.8f;
            RectTransform sr = sheet.rectTransform;
            sr.anchorMin = sr.anchorMax = new Vector2(0.5f, 0.5f);
            sr.anchoredPosition = new Vector2(0f, -40f);
            sr.sizeDelta = new Vector2(860f, 760f);
            sr.localRotation = Quaternion.Euler(0f, 0f, -1.5f);
            sheet.transform.SetSiblingIndex(titleText.transform.GetSiblingIndex());
        }

        if (titleText != null)
        {
            titleText.color = UITheme.Text;
            if (GameFonts.Japanese != null) titleText.font = GameFonts.Japanese;
        }
        if (subTitleText != null) subTitleText.color = UITheme.SubText;

        if (startButton != null)
        {
            UITheme.StyleButton(startButton, UITheme.Accent, UITheme.LightText, 40f, "旅立つ");
            startButton.transform.SetAsLastSibling();
        }

        // 舞う粒を、紙の上のほこり・灯りのような暖かい色に
        particleColor1 = new Color(1f, 0.92f, 0.7f, 0.7f);
        particleColor2 = new Color(1f, 0.7f, 0.35f, 0.5f);

        Transform fade = canvas.transform.Find("FadePanel");
        if (fade != null) fade.SetAsLastSibling();
    }
}
