using UnityEngine;
using UnityEngine.UI;
using TMPro;

// 刻印スロット1つ分
public class InscriptionSlotUI : MonoBehaviour
{
    [Header("=== UI ===")]
    public Image slotBackground;          // スロット背景
    public Image lockIcon;                // 鍵アイコン（ロック時）
    public TextMeshProUGUI effectNameText; // 効果名テキスト

    [Header("=== 色 ===")]
    public Color lockedColor  = new Color(0.2f, 0.2f, 0.2f, 1f); // 黒：ロック
    public Color normalColor  = new Color(0.3f, 0.3f, 0.3f, 1f); // 暗い：通常
    public Color newColor     = new Color(0f, 0.7f, 0f, 1f);      // 緑：新解放

    // ロック状態にする
    public void SetLocked()
    {
        if (slotBackground != null)
            slotBackground.color = lockedColor;
        if (lockIcon != null)
            lockIcon.gameObject.SetActive(true);
        if (effectNameText != null)
            effectNameText.text = "";
    }

    // 効果をセットする
    // isNew=true のとき新解放（緑色）
    public void SetEffect(UniqueEffect effect, bool isNew)
    {
        if (slotBackground != null)
            slotBackground.color = isNew ? newColor : normalColor;
        if (lockIcon != null)
            lockIcon.gameObject.SetActive(false);
        if (effectNameText != null)
            effectNameText.text = GetEffectName(effect);
    }

    // effectTypeを日本語名に変換
    string GetEffectName(UniqueEffect effect) => effect != null ? Engravings.Name(effect.effectType) : "なし";   // ★ 2026-11-12 名前は Engravings に一本化
}