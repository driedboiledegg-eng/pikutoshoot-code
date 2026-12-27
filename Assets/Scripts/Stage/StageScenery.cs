using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
// ★ 1 枚に描いた流れる背景（2026-12-25。2 章 4 面「浅瀬の渡し」から。docs/WORLD_DECISIONS.md）
//   Resources/Scenery/<面の名前>/ がある面だけ、地面のタイル・ばらまく地上物・決まった置き物の代わりに使う：
//     strip.png  … 上下がつながる 1 枚絵（木・石碑・杭・縄まで描いてある。透明度＝水の深さ）
//     first.png  … あれば、始まりの 1 枚だけこれを使う（0 章 1 面の封印の紋様のように、くり返すと困る物。上下は strip とつながる）
//     last.png   … あれば、最後の波で着く終わりの 1 枚（0 章 3 面の昔の岸）。StageScrollManager が、始まりの高さまで早送りして止める
//     strip_over.png・first_over.png・last_over.png … あれば、その絵の「頭の上に来る所」だけ（木の葉の屋根・門の横木と屋根）。同じ大きさで、ほかは透明。
//                  敵・自機・武器より手前に出す（2026-12-26。立っているだけの柱や船は入れない：手前を通る武器まで隠れる）
//     home の行  … ホームの背景にした時に、自機が立つ高さ（絵の下から。layout.txt の中）
//     gate の行  … 終わりの 1 枚の門：足元の高さ・軒の下の高さ（絵の上から。layout.txt の中）
//     layout.txt … strip の大きさと始まりの高さ、揺れる物（葦・舟）の場所、光と霧の色（light／fog 赤 緑 青 強さ）、流れない水（still）、波の寄せる海（sea）、
//                  どの面にも重ねている色の板（シーンの DepthOverlay：奥は暗い青・手前は茶）を使わない（nodepth）
//   絵は 2 枚を交互に送るだけ。水と光は StageScenery.shader が動かす
//   色と霧は絵の側で仕上げてあるので、背景の落ち着き（BackgroundCalm）は重ねない
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
public class StageScenery : MonoBehaviour
{
    const float Ppu = 32f;
    const string Layer = "MidBackground";
    // 頭の上に来る所：武器の層のいちばん手前（敵・自機・武器より上。技の光・予告・数字・体力の棒の Effect よりは下）
    public const string OverLayer = "Weapon";
    public const int OverOrder = 500;

    // デバッグの画面で前の背景と比べる（0＝新しい背景、1＝前の背景）
    const string PreviewKey = "SceneryPreview";
    static int preview = -1;
    public static int Preview
    {
        get { if (preview < 0) preview = DebugPanel.Enabled ? PlayerPrefs.GetInt(PreviewKey, 0) : 0; return preview; }
        set { preview = value; PlayerPrefs.SetInt(PreviewKey, value); PlayerPrefs.Save(); }
    }

    // 今の面で使うか（面ごとに 1 回だけ調べる）
    static StageData checkedStage;
    static bool has;
    static string Folder(StageData s) => "Scenery/" + s.name.Replace("(Clone)", "").Replace("_Data", "") + "/";
    public static bool Active
    {
        get
        {
            StageData s = GameManager.Instance != null ? GameManager.Instance.currentStageData : null;
            if (s == null || Preview == 1) return false;
            if (s != checkedStage) { checkedStage = s; has = Resources.Load<TextAsset>(Folder(s) + "layout") != null; }
            return has;
        }
    }

    class Prop { public Sprite sprite; public Vector2 pos; public bool flip, boat; }

    readonly List<Prop> props = new List<Prop>();
    readonly List<Object> made = new List<Object>();   // 自分で作った物（終わったら捨てる）
    readonly SpriteRenderer[] strips = new SpriteRenderer[3];
    readonly SpriteRenderer[] overs = new SpriteRenderer[3];   // 頭の上に来る所（strips と同じ番号）
    readonly int[] tiles = { int.MinValue, int.MinValue, int.MinValue };
    readonly List<Transform>[] boats = { new List<Transform>(), new List<Transform>(), new List<Transform>() };
    static readonly int TileId = Shader.PropertyToID("_Tile"), ViewId = Shader.PropertyToID("_SceneryView"), HoleId = Shader.PropertyToID("_SceneryHole");
    Vector2 origin;   // 0 枚目の絵の、下の真ん中（Grid の中の位置）
    Sprite groundOver, firstOver, lastOver;
    Sprite ground, first, last;   // くり返す 1 枚・始まりの 1 枚・終わりの 1 枚（無ければ null）
    float start;      // 絵の下から、自機の始まりの高さまで（ドット）
    int lastTile = int.MaxValue;   // 終わりの 1 枚を何枚目に置くか（決めるまでは出ない）
    Transform player;
    static StageScenery current;
    float length;     // 絵 1 枚の長さ（ユニット）
    Camera cam;
    MaterialPropertyBlock block;

    // ★ 2026-12-26 終わりの 1 枚の門（layout.txt の gate 足元の y・軒の下の y。絵の上から）：通り抜けた背の高い敵は、屋根より手前に見せる（CodeFigureView）
    float gateFoot = -1f, gateEaves;
    //   くり返す 1 枚だけの面（1 章 8 面の村長の家）では、y から見て手前にある、いちばん近い 1 枚の家
    public static bool Gate(float at, out float foot, out float eaves)
    {
        foot = eaves = 0f;
        if (current == null || current.gateFoot < 0f || (HasLast && current.lastTile == int.MaxValue)) return false;
        float y = current.origin.y + (HasLast ? current.lastTile : Mathf.Ceil((current.transform.InverseTransformPoint(new Vector3(0f, at, 0f)).y - current.origin.y - current.gateFoot) / current.length)) * current.length;
        foot = current.transform.TransformPoint(new Vector3(0f, y + current.gateFoot, 0f)).y; eaves = current.transform.TransformPoint(new Vector3(0f, y + current.gateEaves, 0f)).y;
        return true;
    }

    // ★ 2026-12-26 終わりの 1 枚で、ボスが初めに立つ高さ（layout.txt の boss 足元の y。絵の上から）：ねぐらの屋根の上に浮かず、口の前に立つ（1 章 12 面）
    float bossFoot = -1f;
    public static bool BossSpot(out float y)
    {
        y = 0f;
        if (!HasLast || current.bossFoot < 0f || current.lastTile == int.MaxValue) return false;
        y = current.transform.TransformPoint(new Vector3(0f, current.origin.y + current.lastTile * current.length + current.bossFoot, 0f)).y;
        return true;
    }

    // GroundTileGenerator が Grid を作った直後に呼ぶ
    public static void Spawn(Transform grid)
    {
        if (!Active || grid == null) return;
        StageScenery s = new GameObject("StageScenery").AddComponent<StageScenery>();
        s.transform.SetParent(grid, false);
        if (!s.Build(Folder(GameManager.Instance.currentStageData))) Destroy(s.gameObject);
    }

    // ─── ホームの背景（2026-12-26。HomeMenuView → WeaponPreview）───
    // この面に、流れる背景の絵があるか
    public static bool Has(StageData s) => s != null && Resources.Load<TextAsset>(Folder(s) + "layout") != null;
    // 戦いが終わった所の景色を、止まったまま出す。自機の立つ高さは layout.txt の home（絵の下から。無ければ始まりの高さ）
    public static StageScenery SpawnHome(Transform world, StageData stage, Camera camera, Transform player)
    {
        StageScenery s = new GameObject("HomeScenery").AddComponent<StageScenery>();
        s.transform.SetParent(world, false);
        s.home = true; s.cam = camera; s.player = player;
        if (s.Build(Folder(stage))) return s;
        Destroy(s.gameObject);
        return null;
    }
    bool home; Texture2D joints;   // 石の目地だけの地図（strip_joint。無い面もある）

    bool Build(string folder)
    {
        Texture2D strip = Resources.Load<Texture2D>(folder + "strip");
        joints = Resources.Load<Texture2D>(folder + "strip_joint");
        Texture2D noise = Resources.Load<Texture2D>("Scenery/noise");
        Shader shader = Resources.Load<Shader>("Scenery/StageScenery");
        if (strip == null || noise == null || shader == null)
        {
            Debug.LogWarning($"StageScenery：{folder} の絵かシェーダーが読めません");
            return false;
        }
        if (!home) cam = Camera.main;
        block = new MaterialPropertyBlock();
        Texture2D once = Resources.Load<Texture2D>(folder + "first");
        Material water = Mat(shader, noise, 1f), prop = Mat(shader, noise, 0f), over = Mat(shader, noise, 0f);
        over.SetFloat("_Over", 1f);   // ★ 2026-12-26 頭の上に来る物は、自機の周りだけ透ける
        length = strip.height / Ppu;

        start = 0f;
        Dictionary<string, Sprite> sprites = new Dictionary<string, Sprite>();
        foreach (string line in Resources.Load<TextAsset>(folder + "layout").text.Split('\n'))
        {
            string[] w = line.Trim().Split(' ');
            if (w[0] == "strip") { start = Num(w[3]); continue; }
            if (w[0] == "home") { if (home) start = Num(w[1]); continue; }
            if (w[0] == "boss") { bossFoot = (strip.height - Num(w[1])) / Ppu; continue; }
            if (w[0] == "gate") { gateFoot = (strip.height - Num(w[1])) / Ppu; gateEaves = (strip.height - Num(w[2])) / Ppu; continue; }
            if (w[0] == "nodepth")
            {
                GameObject depth = GameObject.Find("DepthOverlay");   // シーンの物なので、次の戦闘ではまた出る
                if (depth != null) depth.SetActive(false);
                continue;
            }
            if (w[0] == "sea") { water.SetFloat("_Still", 2f); continue; }   // 海：波が岸へ寄せる
            if (w[0] == "still") { water.SetFloat("_Still", 1f); continue; }
            if ((w[0] == "light" || w[0] == "fog") && w.Length >= 5)
            {
                Vector4 c = new Vector4(Num(w[1]) / 255f, Num(w[2]) / 255f, Num(w[3]) / 255f, Num(w[4]));
                foreach (Material m in new[] { water, prop, over }) m.SetVector(w[0] == "light" ? "_RayColor" : "_FogColor", c);
                continue;
            }
            if (w.Length < 5) continue;
            if (!sprites.TryGetValue(w[1], out Sprite sp)) sprites[w[1]] = sp = Make(Resources.Load<Texture2D>(folder + w[1]));
            if (sp == null) continue;
            props.Add(new Prop { sprite = sp, pos = new Vector2(Num(w[2]) - strip.width * 0.5f, strip.height - Num(w[3])) / Ppu, flip = w[4] == "1", boat = w[0] == "boat" });
        }

        // 自機の始まりの高さを、絵の「始まり」に合わせる。左右の真ん中はカメラの真ん中
        GameObject found = home ? null : GameObject.FindGameObjectWithTag("Player");
        if (!home) player = found != null ? found.transform : null;
        Vector3 p = transform.InverseTransformPoint(player != null ? player.position : Vector3.zero);
        float cx = cam != null ? transform.InverseTransformPoint(cam.transform.position).x : 0f;
        origin = new Vector2(cx, p.y - start / Ppu);

        ground = Make(strip);
        first = Make(once);
        last = Make(Resources.Load<Texture2D>(folder + "last"));
        groundOver = Make(Resources.Load<Texture2D>(folder + "strip_over"));
        firstOver = Make(Resources.Load<Texture2D>(folder + "first_over"));
        lastOver = Make(Resources.Load<Texture2D>(folder + "last_over"));
        if (home) { first = null; if (last != null) lastTile = 0; }   // 始まりの 1 枚は出さず、終わりの 1 枚があればそこに立つ
        else current = this;
        for (int i = 0; i < strips.Length; i++)
        {
            strips[i] = Add("Strip" + i, transform, ground, water, 0);
            if (groundOver != null || firstOver != null || lastOver != null)
            {
                // strips の子にしない（iOS では層を SortingGroup で決めるので、子だと背景の層に入ってしまう）
                overs[i] = Add("Over" + i, transform, null, over, OverOrder);
                RenderLayers.Set(overs[i], OverLayer);
                overs[i].color = new Color(0f, 0f, 0f, 1f);   // 揺らさない
            }
            foreach (Prop o in props)
            {
                SpriteRenderer sr = Add(o.sprite.name, strips[i].transform, o.sprite, prop, 1);
                sr.transform.localPosition = o.pos;
                sr.flipX = o.flip;
                sr.color = new Color(Mathf.Repeat(o.pos.x * 0.37f + o.pos.y * 0.13f, 1f), o.boat ? 0f : 1f, 0f, 1f);
                if (o.boat) boats[i].Add(sr.transform);
            }
        }
        LateUpdate();
        return true;
    }

    // ─── 終わりの 1 枚 ───
    public static bool HasLast => current != null && current.last != null && current.player != null;
    // 終わりの 1 枚を、今の画面のすぐ上から始まる所に置く（まだ見えていない所だけを替える）
    public static void PlaceLast()
    {
        if (!HasLast || current.lastTile != int.MaxValue || current.cam == null) return;
        Vector3 c = current.cam.transform.position;
        float top = current.transform.InverseTransformPoint(new Vector3(0f, c.y + current.cam.orthographicSize, 0f)).y + 1f - current.origin.y;
        current.lastTile = Mathf.CeilToInt(top / current.length);
    }
    // 終わりの 1 枚の始まりの高さに、自機が着くまでの長さ（ユニット）。置いていなければ 0
    public static float ToLast => !HasLast || current.lastTile == int.MaxValue ? 0f
        : current.origin.y + current.lastTile * current.length + current.start / Ppu - current.transform.InverseTransformPoint(current.player.position).y;
    public static bool AtLast => HasLast && current.lastTile != int.MaxValue && ToLast <= 0.06f;

    static float Num(string s) => float.Parse(s, CultureInfo.InvariantCulture);

    Material Mat(Shader shader, Texture2D noise, float water)
    {
        Material m = new Material(shader);
        m.SetTexture("_NoiseTex", noise);
        m.SetFloat("_Water", water);
        made.Add(m);
        return m;
    }

    Sprite Make(Texture2D t)
    {
        if (t == null) return null;
        Sprite s = Sprite.Create(t, new Rect(0, 0, t.width, t.height), new Vector2(0.5f, 0f), Ppu, 0, SpriteMeshType.FullRect);
        s.name = t.name;
        made.Add(s);
        return s;
    }

    static SpriteRenderer Add(string name, Transform parent, Sprite sprite, Material m, int order)
    {
        SpriteRenderer sr = new GameObject(name).AddComponent<SpriteRenderer>();
        sr.transform.SetParent(parent, false);
        sr.sprite = sprite;
        sr.sharedMaterial = m;
        RenderLayers.Set(sr, Layer);
        sr.sortingOrder = order;
        return sr;
    }

    void LateUpdate()
    {
        if (cam == null && !home) cam = Camera.main;
        if (cam == null || block == null) return;
        float half = cam.orthographicSize;
        Vector3 c = cam.transform.position;
        // 光と霧は画面に合わせる（見本の画面は 7×15.1 ユニット）
        Shader.SetGlobalVector(ViewId, new Vector4(c.x - 3.5f, c.y + half, 15.125f / (half * 2f), 0f));

        // 自機の周りだけ、手前の絵を透かす（x・y、薄い所の半径、元に戻る半径。自機がいなければ 0）
        Vector3 me = player != null ? player.position : Vector3.zero;
        Shader.SetGlobalVector(HoleId, player != null ? new Vector4(me.x, me.y, 0.8f, 1.35f) : Vector4.zero);

        // 映っている所の絵を置く（k 枚目は strips[k を 3 で割った余り] を使う）
        float bottom = transform.InverseTransformPoint(new Vector3(0f, c.y - half, 0f)).y - 1f - origin.y;
        float top = bottom + half * 2f + 2f;
        int from = Mathf.FloorToInt(bottom / length), until = Mathf.Min(Mathf.FloorToInt(top / length), from + strips.Length - 1);
        float bob = Mathf.Round(Mathf.Sin(Time.time * 0.7f) * 0.8f) / Ppu;
        for (int i = 0; i < strips.Length; i++)
        {
            int k = from + (((i - from) % strips.Length) + strips.Length) % strips.Length;
            bool show = k <= until;
            if (strips[i].gameObject.activeSelf != show) strips[i].gameObject.SetActive(show);
            if (overs[i] != null && overs[i].gameObject.activeSelf != show) overs[i].gameObject.SetActive(show);
            if (!show) continue;
            Sprite picture = k == 0 && first != null ? first : k == lastTile ? last : ground;
            if (tiles[i] != k || strips[i].sprite != picture)
            {
                tiles[i] = k;
                strips[i].sprite = picture;
                strips[i].transform.localPosition = new Vector3(origin.x, origin.y + k * length, 0f);
                if (overs[i] != null)
                {
                    overs[i].sprite = picture == ground ? groundOver : picture == first ? firstOver : lastOver;
                    overs[i].transform.localPosition = strips[i].transform.localPosition;
                }
                strips[i].GetPropertyBlock(block);
                block.SetFloat(TileId, k);
                strips[i].SetPropertyBlock(block);
            }
            int n = 0;
            foreach (Prop o in props)
                if (o.boat) boats[i][n++].localPosition = new Vector3(o.pos.x, o.pos.y - bob, 0f);
        }
    }

    // ★ 2026-12-27 今出ている地面の絵を読む（村長の号令：石畳の目地を光らせる）。centre から上下左右 radius の四角を、背景と同じ細かさで into（下の行から）へ
    public static bool HasJoints => current != null && current.joints != null;   // あれば、ReadGround は目地の地図（白＝目地）を読む
    public static bool ReadGround(Vector3 centre, float radius, Color32[] into, int n)
    {
        if (current == null) return false;
        RenderTexture was = RenderTexture.active; bool any = false; Texture2D t = null;
        foreach (SpriteRenderer s in current.strips)
        {
            if (s == null || !s.gameObject.activeInHierarchy || s.sprite == null) continue;
            Texture2D from = current.joints != null ? current.joints : s.sprite.texture; Bounds b = s.bounds; int ox = Mathf.RoundToInt((centre.x - radius - b.min.x) * Ppu), oy = Mathf.RoundToInt((centre.y - radius - b.min.y) * Ppu), tall = Mathf.RoundToInt(b.size.y * Ppu), y0 = Mathf.Max(0, -oy), y1 = Mathf.Min(n, tall - oy);
            if (y1 <= y0) continue;
            RenderTexture rt = RenderTexture.GetTemporary(n, n, 0, RenderTextureFormat.ARGB32); if (t == null) t = new Texture2D(n, n, TextureFormat.RGBA32, false);
            Graphics.Blit(from, rt, new Vector2(n / (b.size.x * Ppu), n / (float)tall), new Vector2(ox / (b.size.x * Ppu), oy / (float)tall));
            RenderTexture.active = rt; t.ReadPixels(new Rect(0, 0, n, n), 0, 0, false); RenderTexture.active = was; RenderTexture.ReleaseTemporary(rt);
            System.Array.Copy(t.GetPixels32(), y0 * n, into, y0 * n, (y1 - y0) * n); any = true;
        }
        if (t != null) Destroy(t); return any;
    }
    // 背景の升目にそろえた位置
    public static Vector3 SnapToGround(Vector3 p)
    {
        Vector3 o = current != null && current.strips[0] != null ? current.strips[0].bounds.min : Vector3.zero;
        return new Vector3(o.x + Mathf.Round((p.x - o.x) * Ppu) / Ppu, o.y + Mathf.Round((p.y - o.y) * Ppu) / Ppu, 0f);
    }

    void OnDestroy()
    {
        foreach (Object o in made) if (o != null) Destroy(o);
    }
}
