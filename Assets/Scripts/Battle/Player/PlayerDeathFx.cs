using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
// ★ プレイヤー（魔王のコア）が倒れる演出（2026-10-25。以前はHPが0になった瞬間にゲームオーバーで、あっけなかった）
//   ① 時間がゆっくりになる（スロー）。画面が揺れ、赤く明滅する
//   ② 魂の火が落ちて消え、むき出しになった紫の結晶が速く脈打ちながら、ひびが走っていく
//   ③ 結晶が砕け、かけらが飛び散って地面で跳ねて消える。武器も力を失って落ちる
//   ④ 時間を戻して、ゲームオーバー（onDone）
// 時間は unscaled で数える（スローの間も同じ速さで進む）。
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
public class PlayerDeathFx : MonoBehaviour
{
    const float PixelsPerUnit = 32f;
    const int CoreSize = 21;          // 結晶の絵（ドット）
    const float CoreHalfWidth = 6f, CoreHalfHeight = 10f;
    const float SlowScale = 0.15f;    // スローの速さ

    static readonly Color32 Mid = new Color32(0x4a, 0x18, 0x90, 0xff);
    static readonly Color32 Bright = new Color32(0x7a, 0x3a, 0xd8, 0xff);
    static readonly Color32 Light = new Color32(0xa8, 0x78, 0xf0, 0xff);
    static readonly Color32 Shine = new Color32(0xdc, 0xc8, 0xfc, 0xff);
    static readonly Color32 Outline = new Color32(0x1a, 0x06, 0x38, 0xff);
    static readonly Color32 Crack = new Color32(0x0c, 0x02, 0x1a, 0xff);
    static readonly Color32 Clear = new Color32(0, 0, 0, 0);

    public static bool Playing { get; private set; }

    System.Action onDone;
    Texture2D texture;
    Color32[] pixels;
    SpriteRenderer core;
    readonly List<Vector2Int> crackPixels = new List<Vector2Int>();

    public static void Play(PlayerController player, System.Action onDone)
    {
        if (player == null) { onDone?.Invoke(); return; }
        Sound.Play(Sound.PlayerDeath);
        PlayerDeathFx fx = player.gameObject.AddComponent<PlayerDeathFx>();
        fx.onDone = onDone;
        fx.StartCoroutine(fx.Run());
    }

    IEnumerator Run()
    {
        Playing = true;
        Haptics.SetHold(false);
        Vector3 center = transform.position;
        CameraShake.Shake(0.12f, 0.35f);

        // 武器は力を失う（攻撃をやめ、落ちる）
        // ★ 2026-10-25：敵を倒した時の武器と同じく、地面に落ちて1回跳ね、横たわって止まる（以前は画面の外へ落ちていった）
        foreach (WeaponBase w in GetComponentsInChildren<WeaponBase>())
        {
            w.enabled = false;
            float side = w.transform.position.x >= center.x ? 1f : -1f;
            StartCoroutine(Drop(w.transform, side * Random.Range(0.3f, 0.7f), Random.Range(0.8f, 1.3f),
                center.y - 0.45f + Random.Range(-0.06f, 0.06f)));
        }
        foreach (ParticleSystem ps in GetComponentsInChildren<ParticleSystem>())
            ps.Stop(true, ParticleSystemStopBehavior.StopEmitting);

        // スライムの体：描き直しを止めて、はがれ落ちるように下へずれながら消える
        PlayerSlimeVisual slime = GetComponent<PlayerSlimeVisual>();
        if (slime != null) slime.enabled = false;
        Transform slimeRoot = transform.Find("SlimeVisual");
        SpriteRenderer[] slimeParts = slimeRoot != null ? slimeRoot.GetComponentsInChildren<SpriteRenderer>() : new SpriteRenderer[0];

        // むき出しのコア
        BuildCore();
        core = SkillFx.Make("DyingCore", null, center, 1f, Color.white, "Effect", 20, null);
        core.sprite = Sprite.Create(texture, new Rect(0, 0, CoreSize, CoreSize), new Vector2(0.5f, 0.5f), PixelsPerUnit);
        core.transform.localScale = Vector3.one;
        SpriteRenderer flash = SkillFx.Make("DeathFlash", SkillFx.Glow, center, 2.5f, new Color(0.6f, 0.3f, 1f, 0f), "Effect", 19, null);

        // ①② スロー：コアが速く脈打ち、ひびが広がる
        const float crackTime = 1.3f;
        float t = 0f;
        while (t < crackTime)
        {
            float dt = Time.unscaledDeltaTime;
            t += dt;
            float k = t / crackTime;
            Time.timeScale = Mathf.Lerp(1f, SlowScale, Mathf.Clamp01(t / 0.35f));

            // スライムがはがれ落ちる
            foreach (SpriteRenderer r in slimeParts)
            {
                if (r == null) continue;
                Color c = r.color; c.a = Mathf.Clamp01(1f - k * 2.2f); r.color = c;
            }
            if (slimeRoot != null) slimeRoot.localPosition = new Vector3(0f, -0.35f * Mathf.Clamp01(k * 2f), 0f);

            // 脈打ち（だんだん速く、弱く）・震え
            float beat = Mathf.Pow(Mathf.Abs(Mathf.Sin(t * Mathf.Lerp(7f, 22f, k))), 6f);
            float s = 1f + 0.12f * beat * (1f - k * 0.5f);
            core.transform.localScale = new Vector3(s, s, 1f);
            core.transform.position = center + (Vector3)(Random.insideUnitCircle * 0.03f * k);
            flash.color = new Color(0.6f, 0.3f, 1f, 0.35f * beat);

            // ひび：少しずつ伸ばす
            GrowCracks(Mathf.CeilToInt(k * 70f));
            yield return null;
        }

        // ③ 砕ける
        CameraShake.Shake(0.2f, 0.4f);
        SkillFx.Burst(center, 0.4f, 3.2f, new Color(0.6f, 0.4f, 1f, 0.9f), 0.45f, SkillFx.Ring);
        SkillFx.Burst(center, 0.6f, 2.4f, new Color(0.4f, 0.95f, 1f, 0.8f), 0.3f, SkillFx.Glow);
        SkillParticles.Burst(center, new Color(0.45f, 0.15f, 0.7f, 0.8f), 22, 2.2f, 1.0f, 0.18f);   // 紫の靄
        Shatter(center);
        Destroy(core.gameObject);
        foreach (SpriteRenderer r in slimeParts) if (r != null) r.enabled = false;

        // かけらが落ちる間、少しだけスローのまま見せて、時間を戻していく
        t = 0f;
        while (t < 1.1f)
        {
            t += Time.unscaledDeltaTime;
            Time.timeScale = Mathf.Lerp(SlowScale, 1f, Mathf.Clamp01((t - 0.5f) / 0.6f));
            flash.color = new Color(0.6f, 0.3f, 1f, Mathf.Max(0f, 0.6f - t));
            yield return null;
        }
        Destroy(flash.gameObject);
        Time.timeScale = 1f;

        // ④ ゲームオーバーへ
        Playing = false;
        onDone?.Invoke();
    }

    // ─── 結晶の絵（縦長のひし形。正面から見た8面体。左上の面が明るく、右下が暗い）───
    void BuildCore()
    {
        texture = new Texture2D(CoreSize, CoreSize, TextureFormat.RGBA32, false)
        {
            filterMode = FilterMode.Point,
            wrapMode = TextureWrapMode.Clamp,
            name = "DyingCore"
        };
        pixels = new Color32[CoreSize * CoreSize];
        float c = (CoreSize - 1) * 0.5f;
        for (int y = 0; y < CoreSize; y++)
            for (int x = 0; x < CoreSize; x++)
            {
                float dx = x - c, dy = y - c;
                float q = Mathf.Abs(dx) / CoreHalfWidth + Mathf.Abs(dy) / CoreHalfHeight;
                if (q > 1f) { pixels[y * CoreSize + x] = Clear; continue; }
                // 面：左上・右上・左下・右下の4枚（左上が明るい）
                Color32 col = dy >= 0f ? (dx < 0f ? Shine : Bright) : (dx < 0f ? Light : Mid);
                if (Mathf.Abs(dx) < 0.6f) col = Light;                          // 縦の稜線
                if (q > 1f - 1.3f / CoreHalfWidth) col = Outline;               // 輪郭
                pixels[y * CoreSize + x] = col;
            }
        texture.SetPixels32(pixels);
        texture.Apply();

        // ひびの道筋：中心近くから外へ、折れ曲がりながら伸びる5本
        crackPixels.Clear();
        for (int line = 0; line < 5; line++)
        {
            float ang = line * Mathf.PI * 2f / 5f + Random.Range(-0.4f, 0.4f);
            Vector2 p = new Vector2(c, c) + new Vector2(Mathf.Cos(ang), Mathf.Sin(ang)) * 1.5f;
            for (int step = 0; step < 14; step++)
            {
                ang += Random.Range(-0.6f, 0.6f);
                p += new Vector2(Mathf.Cos(ang), Mathf.Sin(ang));
                Vector2Int q = new Vector2Int(Mathf.RoundToInt(p.x), Mathf.RoundToInt(p.y));
                if (q.x < 0 || q.y < 0 || q.x >= CoreSize || q.y >= CoreSize) break;
                if (pixels[q.y * CoreSize + q.x].a == 0) break;
                crackPixels.Add(q);
            }
        }
        // 5本が同時に少しずつ伸びるよう、内側から順に並べ直す
        crackPixels.Sort((a, b) => (Vector2.Distance(a, new Vector2(c, c))).CompareTo(Vector2.Distance(b, new Vector2(c, c))));
    }

    int crackShown;
    void GrowCracks(int count)
    {
        count = Mathf.Min(count, crackPixels.Count);
        if (count <= crackShown) return;
        for (int i = crackShown; i < count; i++)
        {
            Vector2Int q = crackPixels[i];
            pixels[q.y * CoreSize + q.x] = Crack;
        }
        crackShown = count;
        texture.SetPixels32(pixels);
        texture.Apply();
    }

    // ─── 砕ける：コアの色の小さなかけらが飛び散り、地面で跳ねて消える ───
    void Shatter(Vector3 center)
    {
        float c = (CoreSize - 1) * 0.5f;
        for (int y = 0; y < CoreSize; y += 3)
            for (int x = 0; x < CoreSize; x += 3)
            {
                Color32 col = pixels[y * CoreSize + x];
                if (col.a == 0) continue;
                Vector3 local = new Vector3((x - c) / PixelsPerUnit, (y - c) / PixelsPerUnit, 0f);
                SpriteRenderer piece = SkillFx.Make("CoreShard", PieceSprite(), center + local, 3f / PixelsPerUnit, col, "Effect", 21, null);
                Vector2 v = ((Vector2)local.normalized + Random.insideUnitCircle * 0.4f) * Random.Range(1.2f, 2.6f) + Vector2.up * 1.6f;
                StartCoroutine(Fall(piece, v, center.y - 0.45f));
            }
    }

    static Sprite pieceSprite;
    static Sprite PieceSprite()
    {
        if (pieceSprite != null) return pieceSprite;
        Texture2D t = new Texture2D(1, 1, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };
        t.SetPixel(0, 0, Color.white);
        t.Apply();
        pieceSprite = Sprite.Create(t, new Rect(0, 0, 1, 1), new Vector2(0.5f, 0.5f), 1f);
        return pieceSprite;
    }

    // かけら：重力で落ち、地面で2回跳ねて、消える（unscaled：スローでも見える速さで）
    IEnumerator Fall(SpriteRenderer piece, Vector2 velocity, float groundY)
    {
        float life = Random.Range(1.4f, 2.0f), t = 0f;
        int bounces = 0;
        float spin = Random.Range(-720f, 720f);
        while (t < life && piece != null)
        {
            float dt = Time.unscaledDeltaTime;
            t += dt;
            velocity.y -= 9f * dt;
            Vector3 p = piece.transform.position + (Vector3)(velocity * dt);
            if (p.y < groundY && velocity.y < 0f && bounces < 2)
            {
                p.y = groundY;
                velocity.y = -velocity.y * 0.4f;
                velocity.x *= 0.6f;
                bounces++;
            }
            piece.transform.position = p;
            piece.transform.Rotate(0f, 0f, spin * dt);
            Color col = piece.color;
            col.a = Mathf.Clamp01((life - t) / 0.4f);
            piece.color = col;
            yield return null;
        }
        if (piece != null) Destroy(piece.gameObject);
    }

    // 武器：力を失って跳ね上がり、回りながら地面に落ち、1回小さく跳ねて、横たわって止まる（敵を倒した時の武器と同じ）
    IEnumerator Drop(Transform weapon, float vx, float vy, float groundY)
    {
        if (weapon == null) yield break;
        weapon.SetParent(null, true);   // プレイヤーと一緒に動かないように
        Vector2 v = new Vector2(vx, vy);
        float spin = (vx >= 0f ? -1f : 1f) * Random.Range(180f, 360f);
        float lieAngle = Random.Range(80f, 100f) * (Random.value < 0.5f ? 1f : -1f);
        int bounces = 0;
        bool landed = false;
        float t = 0f;
        while (weapon != null && t < 4f)
        {
            float dt = Time.unscaledDeltaTime;
            t += dt;
            if (!landed)
            {
                v.y -= 7f * dt;
                Vector3 p = weapon.position + (Vector3)(v * dt);
                if (p.y <= groundY && v.y < 0f)
                {
                    p.y = groundY;
                    if (bounces == 0) { v = new Vector2(v.x * 0.4f, -v.y * 0.3f); spin *= 0.4f; bounces++; }
                    else landed = true;
                }
                weapon.position = p;
                weapon.Rotate(0f, 0f, spin * dt);
            }
            else
            {
                // 地面に横たわる向きへ
                float a = Mathf.MoveTowardsAngle(weapon.eulerAngles.z, lieAngle, 540f * dt);
                weapon.rotation = Quaternion.Euler(0f, 0f, a);
            }
            yield return null;
        }
    }

    void OnDestroy()
    {
        if (Playing) { Playing = false; Time.timeScale = 1f; }
    }
}
