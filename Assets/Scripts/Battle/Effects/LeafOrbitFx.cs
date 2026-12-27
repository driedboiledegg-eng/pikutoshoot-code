using UnityEngine;

// ★ 2026-12-27 獣使い：獣が身代わりになっている間、足元を葉が静かに回る（前の緑の魔法陣の代わり。docs/CHAPTER1_REWORK.md §37）
public class LeafOrbitFx : MonoBehaviour
{
    const int Count = 11; readonly SpriteRenderer[] leaves = new SpriteRenderer[Count]; readonly float[] turn = new float[Count];
    CodeFigureView who; float age, seconds;
    public static LeafOrbitFx Spawn(CodeFigureView who, float seconds)
    {
        LeafOrbitFx f = new GameObject("LeafOrbit").AddComponent<LeafOrbitFx>(); f.who = who; f.seconds = seconds;
        for (int i = 0; i < Count; i++) { f.leaves[i] = new GameObject("Leaf").AddComponent<SpriteRenderer>(); f.leaves[i].transform.SetParent(f.transform, false); f.turn[i] = Random.value * 6f; }
        f.LateUpdate(); return f;
    }
    void LateUpdate()
    {
        age += Time.deltaTime; if (who == null || age > seconds) { Destroy(gameObject); return; }
        float open = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(age / 0.5f)), left = seconds - age; Vector3 c = who.Feet;
        for (int i = 0; i < Count; i++)
        {
            float a = i * Mathf.PI * 2f / Count + age * 1.7f + 0.2f * Mathf.Sin(turn[i]), r = (0.95f + 0.09f * Mathf.Sin(turn[i] * 2f + age * 2f)) * open, s = Mathf.Sin(a);
            Vector3 p = c + new Vector3(Mathf.Cos(a) * r, s * r * 0.42f + 0.05f + 0.07f * Mathf.Sin(age * 3f + turn[i]), 0f);
            SpriteRenderer sr = leaves[i]; sr.sprite = WildDots.LeafFrame(i, (int)(age * 7f + turn[i])); sr.transform.position = new Vector3(Mathf.Round(p.x * 48f) / 48f, Mathf.Round(p.y * 48f) / 48f, 0f);
            RenderLayers.Set(sr, s > 0f ? "Shadow" : "Effect"); sr.sortingOrder = s > 0f ? 5 : 3;
            sr.enabled = left > 0.9f || ((int)(age * 14f + i) & 1) == 0;   // 終わる前は、ちらついて減る
        }
    }
}
