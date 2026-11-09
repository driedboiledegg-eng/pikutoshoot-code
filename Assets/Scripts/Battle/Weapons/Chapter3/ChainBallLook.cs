using UnityEngine;

// ★ 2026-11-08 鉄球鎖：持ち手の絵（weaponSprite）の先に、鎖（partSprites[1]）を並べて鉄球（partSprites[0]）を付ける見た目。
//   今は持ち手と一緒に振る（鉄球だけが別に弧を描く動きは後で）。WeaponBase.ApplyWeaponData から付ける
public class ChainBallLook : MonoBehaviour
{
    public static void Build(WeaponBase w, WeaponData data)
    {
        if (w == null || data == null || data.partSprites == null || data.partSprites.Length < 1) return;
        Transform old = w.transform.Find("ChainBall");
        if (old != null) Destroy(old.gameObject);
        SpriteRenderer body = w.GetComponent<SpriteRenderer>();
        if (body == null || body.sprite == null) return;
        GameObject root = new GameObject("ChainBall");
        root.transform.SetParent(w.transform, false);
        float top = body.sprite.bounds.extents.y;   // 持ち手の先（ローカル）
        Sprite ball = data.partSprites[0];
        Sprite chain = data.partSprites.Length > 1 ? data.partSprites[1] : null;
        float y = top;
        if (chain != null)
        {
            float link = chain.bounds.size.x * 0.9f;
            for (int i = 0; i < 3; i++)
            {
                GameObject c = new GameObject("Chain" + i);
                c.transform.SetParent(root.transform, false);
                c.transform.localPosition = new Vector3(0f, y + link * 0.5f, 0f);
                c.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
                SpriteRenderer sr = c.AddComponent<SpriteRenderer>();
                sr.sprite = chain; RenderLayers.Set(sr, RenderLayers.Get(body)); sr.sortingOrder = body.sortingOrder;
                y += link;
            }
        }
        GameObject b = new GameObject("Ball");
        b.transform.SetParent(root.transform, false);
        b.transform.localPosition = new Vector3(0f, y + ball.bounds.extents.y, 0f);
        SpriteRenderer bs = b.AddComponent<SpriteRenderer>();
        bs.sprite = ball; RenderLayers.Set(bs, RenderLayers.Get(body)); bs.sortingOrder = body.sortingOrder + 1;
    }
}
