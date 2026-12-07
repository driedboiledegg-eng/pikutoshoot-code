using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using System.Collections.Generic;

// ★ チュートリアルの案内の間、押してほしい所（穴）以外のタップを止める（2026-10-25）
//   ・Begin()：画面ぜんぶを止める（案内の印が出る前に、ほかのボタンを押して別の画面へ飛ばないように）
//   ・Allow(対象)：対象の四角だけ押せるようにする（4枚の見えない板で、対象の周りを囲む）
//   ・End()：止めるのをやめる
//   説明のカード・吹き出しより後ろに置くので、カードは今まで通りタップで閉じられる
//   ★ 2026-11-18：0章を終えていない間は、ホームの「設定」のボタンだけはいつでも押せる（チュートリアルのスキップのため）。
//     設定のボタンの上に見えない板を重ね、押されたら設定を開く。ほかの画面が設定のボタンを隠している時は開かない
public class TutorialInputBlock : MonoBehaviour
{
    static TutorialInputBlock instance;
    RectTransform target;
    readonly Image[] sides = new Image[4];
    const float Pad = 8f;
    const string SettingsButtonName = "SettingsButton";   // HomeUIStyler.AddSettingsButton
    Image settingsPass;
    RectTransform settingsButton;

    public static bool IsActive => instance != null;
    // ★ 2026-12-07 暗い所（止めている所）を押した時に呼ぶ（案内が指と枠を揺らして「ここ」を示す）
    public static event System.Action Blocked;
    bool passing;   // 一時的に全部通す（指す物が出てくるまで。固まって見えないように）

    public static void Begin() => Ensure().Set(null);
    public static void Allow(RectTransform target) => Ensure().Set(target);
    public static void PassThrough() { TutorialInputBlock b = Ensure(); b.passing = true; b.LateUpdate(); }
    public static void End()
    {
        if (instance != null) Destroy(instance.gameObject);
        instance = null;
    }

    static TutorialInputBlock Ensure()
    {
        if (instance != null) return instance;
        // ★ 2026-10-28：自分の Canvas（タップを受け止める GraphicRaycaster つき）に置く。
        //   以前は StoryUI の中に置いていたが、StoryUI には GraphicRaycaster が無く、タップを止められていなかった
        //   （クイック装備の説明中に「出撃」を押せて、開けないはずの地図が開いた）。
        //   順番は StoryUI（400）の一つ下：案内の文・指・カードより後ろ、ホームや装備の画面より前
        GameObject go = new GameObject("TutorialInputBlock", typeof(RectTransform));
        Canvas canvas = go.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 399;
        go.AddComponent<GraphicRaycaster>();
        RectTransform root = (RectTransform)go.transform;
        instance = go.AddComponent<TutorialInputBlock>();
        for (int i = 0; i < 4; i++)
        {
            Image img = UITheme.NewPanel(root, new Color(0f, 0f, 0f, 0f), "Block");
            img.sprite = null; img.type = Image.Type.Simple; img.raycastTarget = true;   // 見えないが、タップを受け止める
            img.gameObject.AddComponent<BlockTap>();
            instance.sides[i] = img;
        }
        // ★ 2026-11-18 設定のボタンの上の見えない板（板 4 枚より手前）
        Image pass = UITheme.NewPanel(root, new Color(0f, 0f, 0f, 0f), "SettingsPass");
        pass.sprite = null; pass.type = Image.Type.Simple; pass.raycastTarget = true;
        Button pb = pass.gameObject.AddComponent<Button>();
        pb.transition = Selectable.Transition.None;
        pb.onClick.AddListener(instance.OnSettingsPass);
        instance.settingsPass = pass;
        return instance;
    }

    void Set(RectTransform t)
    {
        target = t;
        passing = false;
        LateUpdate();
    }

    // 止めている板を押された
    class BlockTap : MonoBehaviour, IPointerDownHandler
    {
        public void OnPointerDown(PointerEventData e) => Blocked?.Invoke();
    }

    // 設定のボタンが見えていて（ほかの画面に隠れていなくて）、0章の途中なら設定を開く
    void OnSettingsPass()
    {
        if (settingsButton == null || !TutorialSkip.Available) return;
        EventSystem es = EventSystem.current;
        if (es == null) return;
        Vector3[] c = new Vector3[4];
        settingsButton.GetWorldCorners(c);
        Canvas canvas = settingsButton.GetComponentInParent<Canvas>();
        Camera cam = canvas != null && canvas.renderMode != RenderMode.ScreenSpaceOverlay ? canvas.worldCamera : null;
        PointerEventData data = new PointerEventData(es) { position = RectTransformUtility.WorldToScreenPoint(cam, (c[0] + c[2]) * 0.5f) };
        List<RaycastResult> hits = new List<RaycastResult>();
        es.RaycastAll(data, hits);
        foreach (RaycastResult hit in hits)
        {
            if (hit.gameObject == null || hit.gameObject.transform.IsChildOf(transform)) continue;   // 自分の板は数えない
            if (hit.gameObject.transform.IsChildOf(settingsButton)) SettingsPanel.Open();
            return;   // いちばん手前が設定のボタンでなければ、隠れている
        }
    }

    void PlaceSettingsPass(RectTransform root)
    {
        if (settingsPass == null) return;
        bool on = TutorialSkip.Available;
        if (on && settingsButton == null)
        {
            GameObject go = GameObject.Find(SettingsButtonName);
            if (go != null) settingsButton = go.transform as RectTransform;
        }
        on &= settingsButton != null && settingsButton.gameObject.activeInHierarchy;
        if (!on) { Place(settingsPass, Vector2.zero, Vector2.zero); return; }
        Canvas canvas = settingsButton.GetComponentInParent<Canvas>();
        Camera cam = canvas != null && canvas.renderMode != RenderMode.ScreenSpaceOverlay ? canvas.worldCamera : null;
        Vector3[] c = new Vector3[4];
        settingsButton.GetWorldCorners(c);
        RectTransformUtility.ScreenPointToLocalPointInRectangle(root, RectTransformUtility.WorldToScreenPoint(cam, c[0]), StoryUI.CamOf(root), out Vector2 min);
        RectTransformUtility.ScreenPointToLocalPointInRectangle(root, RectTransformUtility.WorldToScreenPoint(cam, c[2]), StoryUI.CamOf(root), out Vector2 max);
        Place(settingsPass, min, max);
    }

    void LateUpdate()
    {
        RectTransform root = (RectTransform)transform;
        Rect r = root.rect;
        PlaceSettingsPass(root);
        if (passing)
        {
            for (int i = 0; i < 4; i++) Place(sides[i], Vector2.zero, Vector2.zero);
            return;
        }
        if (target == null || !target.gameObject.activeInHierarchy)
        {
            // 穴なし：1枚で画面ぜんぶ
            Place(sides[0], r.min, r.max);
            for (int i = 1; i < 4; i++) Place(sides[i], Vector2.zero, Vector2.zero);
            return;
        }
        Canvas canvas = target.GetComponentInParent<Canvas>();
        Camera cam = canvas != null && canvas.renderMode != RenderMode.ScreenSpaceOverlay ? canvas.worldCamera : null;
        Vector3[] c = new Vector3[4];
        target.GetWorldCorners(c);
        RectTransformUtility.ScreenPointToLocalPointInRectangle(root, RectTransformUtility.WorldToScreenPoint(cam, c[0]), StoryUI.CamOf(root), out Vector2 min);
        RectTransformUtility.ScreenPointToLocalPointInRectangle(root, RectTransformUtility.WorldToScreenPoint(cam, c[2]), StoryUI.CamOf(root), out Vector2 max);
        min -= Vector2.one * Pad; max += Vector2.one * Pad;
        Place(sides[0], new Vector2(r.xMin, max.y), new Vector2(r.xMax, r.yMax));
        Place(sides[1], new Vector2(r.xMin, r.yMin), new Vector2(r.xMax, min.y));
        Place(sides[2], new Vector2(r.xMin, min.y), new Vector2(min.x, max.y));
        Place(sides[3], new Vector2(max.x, min.y), new Vector2(r.xMax, max.y));
    }

    static void Place(Image img, Vector2 from, Vector2 to)
    {
        RectTransform rt = img.rectTransform;
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot = Vector2.zero;
        rt.anchoredPosition = from;
        rt.sizeDelta = new Vector2(Mathf.Max(0f, to.x - from.x), Mathf.Max(0f, to.y - from.y));
    }

    void OnDestroy()
    {
        if (instance == this) instance = null;
    }
}
