using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// ★ 利き手を選ぶ（2026-12-26。0 章②。docs/CHAPTER0_REWORK.md §3-7）
//   初めてスキルを奪った時、左と右に同じボタンの影が灯る。押した側がスキルのボタンの場所になる（設定「利き手」と同じ値）。
//   時間は止めない。しばらく押さなければ、今の設定のまま
public class HandPick : MonoBehaviour
{
    const float Wait = 5f, Size = 188f, Height = 470f, Side = 150f;   // Height は HP の札より上

    public bool Done { get; private set; }
    readonly CanvasGroup[] sides = new CanvasGroup[2];
    readonly Image[] rings = new Image[2];
    float time, gone;
    int picked = -1;

    public static HandPick Show(SkillData skill)
    {
        Transform layer = SkillHandLayout.Layer;
        if (layer == null) return null;
        RectTransform root = UITheme.NewRect("HandPick", layer);
        UITheme.Stretch(root);
        HandPick p = root.gameObject.AddComponent<HandPick>();
        for (int i = 0; i < 2; i++) p.Build(root, skill, i);
        return p;
    }

    void Build(RectTransform root, SkillData skill, int i)
    {
        RectTransform r = UITheme.NewRect(i == 0 ? "Left" : "Right", root);
        r.anchorMin = r.anchorMax = new Vector2(i, 0f);
        r.pivot = new Vector2(0.5f, 0.5f);
        r.anchoredPosition = new Vector2(i == 0 ? Side : -Side, Height);
        r.sizeDelta = new Vector2(Size, Size);
        sides[i] = r.gameObject.AddComponent<CanvasGroup>();
        Image hit = r.gameObject.AddComponent<Image>();   // 指を受ける所（見た目より広い）
        hit.color = Color.clear;
        hit.raycastPadding = Vector4.one * -70f;
        r.gameObject.AddComponent<Pad>().press = () => Pick(i);
        rings[i] = BattleSkin.Picture(r, Pix.OrbitRing(51, 0), "Ring");
        rings[i].rectTransform.anchorMin = rings[i].rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
        rings[i].rectTransform.sizeDelta = Vector2.one * 51f * BattleSkin.Dot;
        SkillButtonUI.Face(r, skill);
        sides[i].alpha = 0f;
    }

    void Pick(int side)
    {
        if (Done) return;
        picked = side;
        GameSettings.LeftHand = side == 0;
        Haptics.Light();
        Finish();
    }

    void Finish()
    {
        Done = true;
        HomeTutorial.LogStep("利き手・" + (picked < 0 ? "選ばず" : picked == 0 ? "左" : "右"), time, picked < 0);
        foreach (Graphic g in GetComponentsInChildren<Graphic>()) g.raycastTarget = false;
    }

    void Update()
    {
        if (Time.timeScale <= 0f) return;   // ポーズの間は数えない
        time += Time.unscaledDeltaTime;
        if (!Done && time > Wait) Finish();
        if (Done) gone += Time.unscaledDeltaTime / 0.25f;
        float beat = 0.5f + 0.5f * Mathf.Sin(time * 5f);
        for (int i = 0; i < 2; i++)
        {
            sides[i].alpha = Mathf.Clamp01(time / 0.3f) * (0.6f + 0.25f * beat) * (1f - Mathf.Clamp01(gone));
            rings[i].color = new Color(1f, 0.82f, 0.4f, 0.4f + 0.6f * beat);
            sides[i].transform.localScale = Vector3.one * (0.96f + 0.06f * beat + (i == picked ? 0.25f * gone : 0f));
        }
        if (gone >= 1f) Destroy(gameObject);
    }

    class Pad : MonoBehaviour, IPointerDownHandler
    {
        public System.Action press;
        public void OnPointerDown(PointerEventData e) => press?.Invoke();
    }
}
