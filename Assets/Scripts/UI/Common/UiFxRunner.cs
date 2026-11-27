using System;
using System.Collections.Generic;
using UnityEngine;

// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
// ★ UI の動き（UiFx）を毎フレーム進める係（2026-11-26。docs/UI_REBUILD.md §3）
//
//   ・シーンをまたいで 1 つだけ。最初に使った時に自分で出来る
//   ・時間は Time.unscaledDeltaTime（ポーズ中・倍速でも同じ速さ）
//   ・同じ物の同じ動き（key が同じ）は、新しい方が古い方を止めて始まる
//   ・持ち主（owner）が消えたら、その動きは黙って捨てる
//   ・「元の値」（rest）を覚えておく：動いている途中にもう一度呼ばれても、途中の値を元の値にしない
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
public class UiFxRunner : MonoBehaviour
{
    class Tween
    {
        public UnityEngine.Object owner;
        public bool hasOwner;
        public long key;
        public float delay, dur, elapsed;
        public Action<float> apply;
        public Action done;
        public bool dead;
    }

    static UiFxRunner instance;
    static bool quitting;

    readonly List<Tween> tweens = new List<Tween>();
    readonly Dictionary<long, Vector3> rests = new Dictionary<long, Vector3>();

    static UiFxRunner Instance
    {
        get
        {
            if (instance != null) return instance;
            if (quitting) return null;
            GameObject obj = new GameObject("UiFxRunner");
            DontDestroyOnLoad(obj);
            instance = obj.AddComponent<UiFxRunner>();
            return instance;
        }
    }

    void OnApplicationQuit() => quitting = true;

    // 物と動きの種類から key を作る（0 は「重なってよい」）
    public static long Key(UnityEngine.Object owner, int channel) =>
        owner == null ? 0L : ((long)owner.GetInstanceID() << 8) ^ (long)(channel & 0xFF);

    // 元の値を出す。今その key の動きが続いているなら覚えてある値、無ければ now を覚えて返す
    public static Vector3 Rest(long key, Vector3 now)
    {
        UiFxRunner r = Instance;
        if (r == null || key == 0L) return now;
        if (r.rests.TryGetValue(key, out Vector3 v)) return v;
        r.rests[key] = now;
        return now;
    }

    public static void Add(UnityEngine.Object owner, long key, float delay, float dur, Action<float> apply, Action done)
    {
        UiFxRunner r = Instance;
        if (r == null)
        {
            // 終わりかけ：動かさずに最後の形にする
            apply?.Invoke(1f);
            done?.Invoke();
            return;
        }
        if (key != 0L)
        {
            for (int i = 0; i < r.tweens.Count; i++)
                if (!r.tweens[i].dead && r.tweens[i].key == key) r.tweens[i].dead = true;   // 古い方を止める（元の値は残す）
        }
        r.tweens.Add(new Tween
        {
            owner = owner, hasOwner = owner != null, key = key,
            delay = Mathf.Max(0f, delay), dur = Mathf.Max(0.0001f, dur), apply = apply, done = done,
        });
    }

    // その物の動きを全部止める（channel < 0 で全部）
    public static void Kill(UnityEngine.Object owner, int channel = -1)
    {
        if (instance == null || owner == null) return;
        for (int i = 0; i < instance.tweens.Count; i++)
        {
            Tween t = instance.tweens[i];
            if (t.dead || !t.hasOwner || t.owner != owner) continue;
            if (channel >= 0 && t.key != Key(owner, channel)) continue;
            t.dead = true;
            if (t.key != 0L) instance.rests.Remove(t.key);
        }
    }

    void Update()
    {
        float dt = Mathf.Min(Time.unscaledDeltaTime, 0.1f);
        // 途中で足されてもよいように、番号で回す
        for (int i = 0; i < tweens.Count; i++)
        {
            Tween t = tweens[i];
            if (t.dead) continue;
            if (t.hasOwner && t.owner == null) { Finish(t, false); continue; }
            if (t.delay > 0f)
            {
                t.delay -= dt;
                if (t.delay > 0f) continue;
            }
            t.elapsed += dt;
            float p = Mathf.Clamp01(t.elapsed / t.dur);
            try { t.apply?.Invoke(p); }
            catch (Exception e) { Debug.LogException(e); Finish(t, false); continue; }
            if (p >= 1f) Finish(t, true);
        }
        for (int i = tweens.Count - 1; i >= 0; i--)
            if (tweens[i].dead) tweens.RemoveAt(i);
    }

    void Finish(Tween t, bool callDone)
    {
        t.dead = true;
        if (t.key != 0L)
        {
            // 同じ key の新しい動きが待っていなければ、元の値を忘れる
            bool another = false;
            for (int i = 0; i < tweens.Count; i++)
                if (!tweens[i].dead && tweens[i].key == t.key) { another = true; break; }
            if (!another) rests.Remove(t.key);
        }
        if (!callDone) return;
        try { t.done?.Invoke(); }
        catch (Exception e) { Debug.LogException(e); }
    }
}
