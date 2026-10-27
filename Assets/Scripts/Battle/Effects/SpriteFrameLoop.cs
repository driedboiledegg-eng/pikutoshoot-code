using UnityEngine;

// ★ 数コマの絵を順に切り替えて動かす（魔導書の葉の球が回って見える、など。2026-10-23）
//   飛ぶ弾にも付けられる。コマは BeastGrimoireMenu などが入れる。
public class SpriteFrameLoop : MonoBehaviour
{
    public Sprite[] frames;
    [Tooltip("1秒に何コマ進めるか")]
    public float framesPerSecond = 12f;
    [Tooltip("始めのコマをばらばらにする（同時に撃った弾がそろって見えないように）")]
    public bool randomStart = true;

    SpriteRenderer sr;
    float time;

    void Awake()
    {
        sr = GetComponent<SpriteRenderer>();
        if (sr == null) sr = GetComponentInChildren<SpriteRenderer>();
        if (randomStart && frames != null && frames.Length > 0) time = Random.Range(0f, frames.Length / Mathf.Max(0.01f, framesPerSecond));
    }

    void Update()
    {
        if (sr == null || frames == null || frames.Length == 0) return;
        time += Time.deltaTime;
        int i = (int)(time * framesPerSecond) % frames.Length;
        if (frames[i] != null && sr.sprite != frames[i]) sr.sprite = frames[i];
    }
}
