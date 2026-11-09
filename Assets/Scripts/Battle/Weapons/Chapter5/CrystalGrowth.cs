using UnityEngine;

// ★ 2026-11-08 結晶の杖（5章）：他の武器が敵に当てるたびに結晶が育ち、N回で大結晶弾（威力×growPower）を放つ。自分では撃たない。
//   育ち切ると WeaponData.attackSprite（大きな結晶の杖）に変わり、撃つと戻る。RangedWeapon が付ける
public class CrystalGrowth : MonoBehaviour
{
    WeaponBase weapon;
    WeaponData data;
    int hits;
    SpriteRenderer sr;

    public bool Ready => data != null && hits >= Mathf.Max(1, data.growHits);

    public static void Attach(WeaponBase weapon, WeaponData data)
    {
        CrystalGrowth g = weapon.GetComponent<CrystalGrowth>();
        if (data == null || data.growHits <= 0) { if (g != null) Destroy(g); return; }
        if (g == null) g = weapon.gameObject.AddComponent<CrystalGrowth>();
        g.weapon = weapon; g.data = data; g.sr = weapon.GetComponent<SpriteRenderer>();
    }

    void OnEnable() => BattleEvents.EnemyHitByPlayer += OnHit;
    void OnDisable() => BattleEvents.EnemyHitByPlayer -= OnHit;

    void OnHit(WeaponData source, EnemyController enemy)
    {
        if (data == null || source == data || Ready) return;
        hits++;
        if (sr != null) sr.color = Color.Lerp(Color.white, new Color(0.8f, 0.95f, 1f, 1f), (float)hits / data.growHits);
        if (Ready && data.attackSprite != null && sr != null) sr.sprite = data.attackSprite;
        if (Ready) SkillFx.Burst(transform.position, 0.25f, 1.3f, new Color(0.8f, 0.95f, 1f, 0.8f), 0.3f);
    }

    // 撃った：元に戻す
    public void Consume()
    {
        hits = 0;
        if (sr != null) { sr.color = Color.white; if (data.weaponSprite != null) sr.sprite = data.weaponSprite; }
    }
}
