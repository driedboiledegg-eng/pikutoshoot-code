using UnityEngine;
using TMPro;

public class DamageText : MonoBehaviour
{
    [Header("=== 設定 ===")]
    public float floatSpeed   = 1.5f;  // 浮き上がる速さ
    public float fadeSpeed    = 1.5f;  // 消える速さ
    public float lifetime     = 0.8f;  // 表示時間（秒）

    [Header("=== 色設定 ===")]
    public Color normalColor   = Color.white;           // 通常ダメージ
    public Color criticalColor = new Color(1f, 0.8f, 0f); // クリティカル（金色）

    private TextMeshPro tmp;
    private float timer = 0f;

    void Awake()
    {
        tmp = GetComponent<TextMeshPro>();
    }

    // 外から呼ぶ：ダメージ数値をセット
    public void Setup(float damage, bool isCritical)
    {
        if (tmp == null) return;

        // クリティカルは大きく金色で表示
        if (isCritical)
        {
            tmp.text     = $"<b>{Mathf.RoundToInt(damage)}</b>";
            tmp.color    = criticalColor;
            tmp.fontSize = 5f;
        }
        else
        {
            tmp.text     = Mathf.RoundToInt(damage).ToString();
            tmp.color    = normalColor;
            tmp.fontSize = 3.5f;
        }
    }

    void Update()
    {
        timer += Time.deltaTime;

        // 上に浮かせる
        transform.position +=
            Vector3.up * floatSpeed * Time.deltaTime;

        // フェードアウト
        if (tmp != null)
        {
            float alpha = Mathf.Lerp(1f, 0f, timer / lifetime);
            Color c = tmp.color;
            c.a = alpha;
            tmp.color = c;
        }

        // 時間が来たら自動削除
        if (timer >= lifetime)
            Destroy(gameObject);
    }
}