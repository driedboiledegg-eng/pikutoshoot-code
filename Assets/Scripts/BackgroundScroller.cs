using UnityEngine;

public class BackgroundScroller : MonoBehaviour
{
    [Header("スクロールマネージャー")]
    public StageScrollManager stageScrollManager;

    [Header("背景の縦の長さ（Scaleに合わせて調整）")]
    public float backgroundHeight = 20f;

    // 背景を2枚使ってループさせる
    private Transform bg1;
    private Transform bg2;

    void Start()
    {
        // 自分自身の子オブジェクトを取得
        bg1 = transform.GetChild(0);
        bg2 = transform.GetChild(1);

        // 2枚目を1枚目の真上に配置
        //bg2.position = new Vector3(0, backgroundHeight, 0);
        bg2.position = new Vector3(0, backgroundHeight, bg2.position.z);
    }

    void Update()
    {
        if (stageScrollManager == null) return;

        float speed = stageScrollManager.CurrentScrollSpeed;
        float move = speed * Time.deltaTime;

        bg1.position += Vector3.down * move;
        bg2.position += Vector3.down * move;

        // ループ時もZ座標を保持する
        if (bg1.position.y < -backgroundHeight)
        {
            bg1.position = new Vector3(0,
                bg2.position.y + backgroundHeight,
                bg1.position.z);
        }

        if (bg2.position.y < -backgroundHeight)
        {
            bg2.position = new Vector3(0,
                bg1.position.y + backgroundHeight,
                bg2.position.z);
        }
    }
}