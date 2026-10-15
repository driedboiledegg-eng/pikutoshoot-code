using UnityEngine;

// 落ちている武器から立ち上って消える光の粒
public class RisingSpark : MonoBehaviour
{
    const float Life = 0.9f;
    float time;
    SpriteRenderer r;
    float startAlpha;
    Vector3 velocity;

    void Start()
    {
        r = GetComponent<SpriteRenderer>();
        startAlpha = r != null ? r.color.a : 1f;
        velocity = new Vector3(Random.Range(-0.1f, 0.1f), Random.Range(0.5f, 0.8f), 0f);
    }

    void Update()
    {
        time += Time.deltaTime;
        transform.position += velocity * Time.deltaTime;
        if (r != null)
        {
            Color c = r.color;
            c.a = startAlpha * (1f - time / Life);
            r.color = c;
        }
        if (time >= Life) Destroy(gameObject);
    }
}
