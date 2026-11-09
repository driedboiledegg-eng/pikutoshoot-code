using UnityEngine;

// ★ 2026-11-09 天翔の風槍（12章・物理・遠）：敵から次の敵へ跳ぶ時に出す風の渦（WeaponData.placedSprites[0]。0.3秒で回って消える）
public class WindGust : MonoBehaviour
{
    float t;
    SpriteRenderer sr;

    public static void Show(Vector3 pos, WeaponData d, Vector3 scale)
    {
        Sprite s = d.placedSprites != null && d.placedSprites.Length > 0 ? d.placedSprites[0] : null;
        if (s == null) { SkillFx.Burst(pos, 0.2f, 1.2f, new Color(0.8f, 1f, 0.9f, 0.7f), 0.25f); return; }
        GameObject g = new GameObject("WindGust");
        g.transform.position = pos; g.transform.localScale = scale;
        WindGust w = g.AddComponent<WindGust>();
        w.sr = g.AddComponent<SpriteRenderer>(); w.sr.sprite = s; w.sr.sortingLayerName = "Effect"; w.sr.sortingOrder = 4;
    }

    void Update()
    {
        t += Time.deltaTime;
        transform.Rotate(0f, 0f, 720f * Time.deltaTime);
        transform.localScale *= 1f + 2f * Time.deltaTime;
        sr.color = new Color(1f, 1f, 1f, 1f - t / 0.3f);
        if (t >= 0.3f) Destroy(gameObject);
    }
}
