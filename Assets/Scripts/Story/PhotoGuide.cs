using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
// ★ 2026-12-27 実際のゲーム画面の絵と、短い文の説明（docs/CHAPTER0_REWORK.md §3-9-3）
//   横に「絵・文」を並べた段を上から順に。光っている段の絵が、場面 1 → 場面 2 と変わる。開いている間は時間がほぼ止まり、タップで閉じる
//   出る時：大きめ・明るめから、縮みながら濃くなる。消える時：広がりながら暗くなって薄れる。出きってから 1 秒はタップしても閉じない
//   絵は Resources/UI/Tutorial/<置き場所>/（ゲームを撮って切り抜いた物。敵や画面の見た目を変えたら撮り直す：Tools/cut_guide_photos.py）
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
public class PhotoGuide : MonoBehaviour
{
    public class Step
    {
        public string[] photos;     // 場面（2 枚まで）
        public bool[] press;        // その場面で指が押しているか。null＝指を出さない
        public string text;
    }

    public static PhotoGuide Current { get; private set; }

    const float PhotoW = 516f, PhotoH = 420f, Gap = 20f, Width = 1016f, Head = 124f, Foot = 92f;
    const float StepTime = 2.6f, Turn = 1.0f;   // 1 段を見せる秒・場面が変わる秒
    const float InTime = 0.45f, OutTime = 0.4f; // 出る・消える
    const float InScale = 1.22f, OutScale = 1.18f, InLight = 0.6f, OutDark = 0.92f;
    const float LockTime = InTime + 1f;         // 出きってから 1 秒は閉じない（戦いの連打で消えないように）

    Step[] steps;
    Texture[][] photos;
    RawImage[] pictures;
    Image[] rims, hands;
    TextMeshProUGUI next;
    RectTransform board;
    CanvasGroup boardGroup, dimGroup;
    Image veil;                 // 出る時の明るさ・消える時の暗さ
    Sprite handUp, handPress;
    Action closed;
    float time, outTime;
    bool pressed, closing, wasLocked;

    public static PhotoGuide Show(string title, string folder, Step[] steps, Action onClosed = null)
    {
        if (Current != null) return Current;
        RectTransform root = HomeKit.Rect(StoryUI.Ensure().Root, "PhotoGuide");
        HomeKit.Fill(root);
        root.SetAsLastSibling();
        PhotoGuide g = root.gameObject.AddComponent<PhotoGuide>();
        Current = g;
        g.steps = steps;
        g.closed = onClosed;
        g.Build(root, title, folder);
        g.wasLocked = EnemyTapDetail.Locked;
        EnemyTapDetail.Locked = true;
        SlowMotion.Request(g, 0.05f);
        g.Appear(0f);
        return g;
    }

    void Build(RectTransform root, string title, string folder)
    {
        handUp = UIArt.Get("Tutorial/hand_up");
        handPress = UIArt.Get("Tutorial/hand_press");
        Image dim = HomeKit.Flat(root, new Color(0.01f, 0.03f, 0.03f, 0.72f), "Dim", true);
        HomeKit.Fill(dim.rectTransform);
        dimGroup = dim.gameObject.AddComponent<CanvasGroup>();

        int n = steps.Length;
        float height = Head + n * PhotoH + (n - 1) * Gap + Foot;
        int w = Mathf.RoundToInt(Width / BattleSkin.Dot), h = Mathf.RoundToInt(height / BattleSkin.Dot);
        board = HomeKit.Picture(root, BattleSkin.Board(w, h), "Board").rectTransform;
        HomeKit.Center(board, w * BattleSkin.Dot, h * BattleSkin.Dot);
        boardGroup = board.gameObject.AddComponent<CanvasGroup>();
        boardGroup.blocksRaycasts = false;
        Transform b = board;

        TextMeshProUGUI head = Label(b, title, 58f, TextAlignmentOptions.Center);
        HomeKit.Top(head.rectTransform, 34f, 76f, 40f, 40f);

        photos = new Texture[n][];
        pictures = new RawImage[n];
        rims = new Image[n];
        hands = new Image[n];
        for (int i = 0; i < n; i++)
        {
            Step s = steps[i];
            float y = Head + i * (PhotoH + Gap);
            RectTransform frame = HomeKit.Rect(b, "Frame" + i);
            HomeKit.TL(frame, 32f, y, PhotoW, PhotoH);
            RectTransform pr = HomeKit.Rect(frame, "Photo");
            HomeKit.Fill(pr, 6f, 6f, 6f, 6f);
            pictures[i] = pr.gameObject.AddComponent<RawImage>();
            pictures[i].raycastTarget = false;
            photos[i] = Array.ConvertAll(s.photos, p => (Texture)Resources.Load<Texture2D>("UI/Tutorial/" + folder + "/" + p));

            // 中の抜けた枠（薄れる途中で、枠の色が絵に透けないように）
            rims[i] = HomeKit.Picture(frame, BattleSkin.Rim(Mathf.RoundToInt(PhotoW / BattleSkin.Dot), Mathf.RoundToInt(PhotoH / BattleSkin.Dot)), "Rim");
            HomeKit.Fill(rims[i].rectTransform);

            hands[i] = HomeKit.Picture(pr, handUp, "Hand");
            RectTransform hr = hands[i].rectTransform;
            hr.anchorMin = hr.anchorMax = hr.pivot = Vector2.zero;
            hr.sizeDelta = new Vector2(130f, 130f);
            hands[i].gameObject.SetActive(s.press != null);

            // 番号の札と文
            float x = 32f + PhotoW + 28f, tw = Width - x - 40f;
            TextMeshProUGUI no = Label(b, (i + 1).ToString(), 64f, TextAlignmentOptions.Left);
            no.color = HomeKit.Gold;
            HomeKit.TL(no.rectTransform, x, y + 14f, tw, 76f);
            TextMeshProUGUI t = Label(b, s.text, 46f, TextAlignmentOptions.TopLeft);
            t.lineSpacing = 14f;
            HomeKit.TL(t.rectTransform, x, y + 150f, tw, PhotoH - 150f);
        }

        next = Label(b, "タップで閉じる", 36f, TextAlignmentOptions.Center);
        HomeKit.Bottom(next.rectTransform, 24f, 52f, 40f, 40f);
        next.alpha = 0f;
        veil = HomeKit.Flat(b, Color.clear, "Veil");
        HomeKit.Fill(veil.rectTransform, 6f, 6f, 6f, 6f);
        Paint();
    }

    static TextMeshProUGUI Label(Transform parent, string text, float size, TextAlignmentOptions align)
    {
        TextMeshProUGUI t = HomeKit.Text(parent, text, size, BattleSkin.Text, align, "Label", true);
        t.richText = true;
        t.raycastTarget = false;
        return t;
    }

    void Update()
    {
        float step = Mathf.Min(0.05f, Time.captureDeltaTime > 0f ? Time.captureDeltaTime : Time.unscaledDeltaTime);
        if (closing)
        {
            outTime += step;
            Vanish(Mathf.Clamp01(outTime / OutTime));
            if (outTime >= OutTime) Destroy(gameObject);
            return;
        }
        time += step;
        Appear(Mathf.Clamp01(time / InTime));
        Paint();
        if (time < LockTime) return;
        next.alpha = 0.65f + 0.35f * Mathf.Sin((time - LockTime) * 4f);
        // 押し始めも、この後の物だけ数える（前から押していた指を離しただけでは閉じない）
        if (Input.GetMouseButtonDown(0)) pressed = true;
        else if (Input.GetMouseButtonUp(0) && pressed) Close();
    }

    void Appear(float k)
    {
        float q = UiFx.OutCubic(k);
        dimGroup.alpha = q;
        boardGroup.alpha = Mathf.Clamp01(k * 1.6f);
        board.localScale = Vector3.one * Mathf.Lerp(InScale, 1f, q);
        veil.color = new Color(1f, 0.97f, 0.88f, InLight * (1f - k) * (1f - k * 0.4f));
    }

    void Vanish(float k)
    {
        float fade = Mathf.Clamp01((k - 0.35f) / 0.65f);   // 先に暗くなってから、薄れる
        dimGroup.alpha = 1f - fade * fade;
        boardGroup.alpha = 1f - fade;
        board.localScale = Vector3.one * Mathf.Lerp(1f, OutScale, UiFx.InCubic(k) * 0.4f + k * 0.6f);
        veil.color = new Color(0f, 0f, 0f, OutDark * UiFx.OutCubic(k));
    }

    void Paint()
    {
        float loop = Mathf.Max(0f, time - InTime) % (StepTime * steps.Length);
        int now = Mathf.Min(steps.Length - 1, (int)(loop / StepTime));
        float t = loop - now * StepTime;
        for (int i = 0; i < steps.Length; i++)
        {
            bool on = i == now;
            int shot = on && t < Turn ? 0 : photos[i].Length - 1;   // 光っていない段は、その段の大事な場面で止まる
            pictures[i].texture = photos[i][shot];
            rims[i].color = on ? HomeKit.Gold : (Color)BattleSkin.Ink;
            if (steps[i].press == null) continue;
            bool down = steps[i].press[Mathf.Min(shot, steps[i].press.Length - 1)];
            hands[i].sprite = down && handPress != null ? handPress : handUp;
            hands[i].rectTransform.anchoredPosition = new Vector2(12f, down ? 4f : 62f);
        }
    }

    public void Close()
    {
        if (closing) return;
        closing = true;
        Finish();
    }

    void Finish()
    {
        if (Current != this) return;
        Current = null;
        EnemyTapDetail.Locked = wasLocked;
        SlowMotion.Release(this);
        closed?.Invoke();
        closed = null;
    }

    void OnDestroy() => Finish();
}
