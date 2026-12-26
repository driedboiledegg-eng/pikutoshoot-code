using UnityEngine;
using UnityEngine.UI;
using TMPro;

// ★ 一時停止のボタンを右上の角へ置く（絵は PauseManager がコードで描く）。HPBarUI が始まる時に呼ぶ
public static class BattleHUDArt
{
    public static void Apply(HPBarUI hud)
    {
        PauseManager pause = Object.FindObjectOfType<PauseManager>();
        if (hud == null || pause == null || pause.pauseButton == null) return;
        Button button = pause.pauseButton;
        RectTransform r = (RectTransform)button.transform;
        r.anchorMin = r.anchorMax = r.pivot = new Vector2(1f, 1f);
        r.sizeDelta = new Vector2(BattleHUDLayout.PauseSize, BattleHUDLayout.PauseSize);
        r.anchoredPosition = new Vector2(-14f, -BattleHUDLayout.SafeTop(button.GetComponentInParent<Canvas>()) - BattleHUDLayout.Row2Top);
        foreach (TextMeshProUGUI t in button.GetComponentsInChildren<TextMeshProUGUI>(true)) t.gameObject.SetActive(false);
        foreach (Text t in button.GetComponentsInChildren<Text>(true)) t.gameObject.SetActive(false);
        BattleControls.Create(r);   // ★ 2026-10-26：スキル自動モードを動かす入れ物（ボタンはポーズ画面）
    }
}
