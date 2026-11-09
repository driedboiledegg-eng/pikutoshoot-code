using UnityEngine;

// ★ 2026-11-09 月輪の魔盾（10章・魔法・遠・守り）：守りの倍率が moonCycleSeconds の周期で満ち欠けする（新月＝moonMinMultiplier、満月＝blockMultiplier）。
//   満ち欠けは全部の月輪で共通（戦いの時間で決まる）。待機の絵は partSprites[0..2]（新月・半月・満月）、弾の絵は [3..5]
public class MoonPhase : MonoBehaviour
{
    WeaponData data;
    SpriteRenderer sr;

    public static void Attach(WeaponBase weapon, WeaponData data)
    {
        MoonPhase m = weapon.GetComponent<MoonPhase>();
        if (data == null || data.moonCycleSeconds <= 0f) { if (m != null) Destroy(m); return; }
        if (m == null) m = weapon.gameObject.AddComponent<MoonPhase>();
        m.data = data; m.sr = weapon.GetComponent<SpriteRenderer>();
    }

    // 0（新月）〜1（満月）
    public static float Phase(WeaponData d) => d == null || d.moonCycleSeconds <= 0f ? 1f : (1f - Mathf.Cos(Time.time / d.moonCycleSeconds * Mathf.PI * 2f)) * 0.5f;
    public static int Stage(WeaponData d) { float p = Phase(d); return p < 0.33f ? 0 : (p < 0.66f ? 1 : 2); }
    public static float Multiplier(WeaponData d) => Mathf.Lerp(Mathf.Max(1f, d.moonMinMultiplier), Mathf.Max(d.moonMinMultiplier, d.blockMultiplier), Phase(d));
    public static Sprite BulletSprite(WeaponData d) => d.partSprites != null && d.partSprites.Length > 3 + Stage(d) ? d.partSprites[3 + Stage(d)] : null;

    void Update()
    {
        if (data == null || sr == null || data.partSprites == null || data.partSprites.Length < 3) return;
        Sprite want = data.partSprites[Stage(data)];
        if (want != null && sr.sprite != want) sr.sprite = want;
    }
}
