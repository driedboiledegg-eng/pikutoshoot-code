using UnityEngine;
using System.Collections.Generic;

public class WeaponSlotManager : MonoBehaviour
{
    // シングルトン
    public static WeaponSlotManager Instance;

    [Header("=== 汎用武器Prefab ===")]
    [Tooltip("遠距離武器の汎用Prefab")]
    public GameObject rangedWeaponPrefab;

    [Tooltip("近接武器の汎用Prefab")]
    public GameObject meleeWeaponPrefab;

    [Tooltip("近接武器の汎用Prefab")]
    public GameObject instantLaserWeaponPrefab;

    [Header("=== スロット設定 ===")]
    [Tooltip("最大スロット数（育成で増やせる）")]
    public int maxSlots = 12;

    [Tooltip("最初から使えるスロット数")]
    public int unlockedSlots = 2;

    // WeaponSlotManager.csに追加する変数
    [Header("=== 武器データ（ScriptableObject）===")]

    public List<WeaponData> equippedWeaponData =
        new List<WeaponData>();

    [Tooltip("各武器の現在レベル")]
    public List<int> equippedWeaponLevels =
        new List<int>();

    // ★ 2026-11-01 装備した武器ごとの刻印（equippedWeaponData と同じ順。拾った武器などは無い＝元のデータの刻印）
    [HideInInspector] public List<List<UniqueEffect>> equippedEngravings = new List<List<UniqueEffect>>();

    // 実際に生成された武器オブジェクト
    private List<WeaponBase> activeWeapons =
        new List<WeaponBase>();

    // ★ カメラの自動ズームなど、外部から現在の武器一覧を
    //   読み取りたい場合に使う（読み取り専用）
    public IReadOnlyList<WeaponBase> ActiveWeapons => activeWeapons;

    // プレイヤーのTransform
    private Transform playerTransform;

    void Awake()
    {
        if (Instance == null)
            Instance = this;
        else
            Destroy(gameObject);
    }

    void Start()
{
    GameObject player =
        GameObject.FindGameObjectWithTag("Player");
    if (player != null)
        playerTransform = player.transform;

    // ★ 装備枠の大元はGameManager（セーブされる方）に合わせる
    if (GameManager.Instance != null)
        unlockedSlots = Mathf.Min(
            GameManager.Instance.maxWeaponEquipSlots, maxSlots);

    // ★ InventoryManagerから装備中武器を取得して反映
    if (InventoryManager.Instance != null)
    {
        List<InventoryItem> equipped =
            InventoryManager.Instance.GetEquippedWeapons();

        equippedWeaponData.Clear();
        equippedWeaponLevels.Clear();
        equippedEngravings.Clear();

        foreach (InventoryItem item in equipped)
        {
            Engravings.EnsureRolled(item);
            equippedWeaponData.Add(item.weaponData);
            equippedWeaponLevels.Add(item.level);
            equippedEngravings.Add(Engravings.Effective(item));   // ★ 2026-11-01 刻印
        }

        EngraveRuntime.RecomputeCastSpeed(equippedEngravings);   // ★ 2026-11-12 詠唱の加速
        EngraveRuntime.ResetBattle();                              // 返礼・連防・血の昂りの重ねを消す
        Debug.Log($"装備反映：{equipped.Count}本");
    }

    // ★ 0章の1ステージ目など：武器を持たずに始め、落ちている武器を拾って手に入れる
    StageData stage = GameManager.Instance != null ? GameManager.Instance.currentStageData : null;
    if (stage != null && stage.startWithoutWeapons)
    {
        equippedWeaponData.Clear();
        equippedWeaponLevels.Clear();
        Debug.Log("このステージは武器なしで始まります");
    }

    SpawnEquippedWeapons();
}

    [Header("=== その場で軌道に加える武器（0章）===")]
    [Tooltip("拾った武器・0章で奪った武器を、戦闘中に軌道へ加えられる上限（最初の木の枝・石を含む）\n" +
             "超えた分は軌道には加わらない（持ち物には入る）")]
    public int maxWeaponsInBattle = 3;

    // ★ 戦闘中に、武器をその場で公転軌道に加える（拾った武器・0章で奪った武器）
    //   このステージの間だけ。装備枠が足りなければ、この戦闘の間だけ枠を広げる（maxWeaponsInBattle まで）
    //   戻り値：軌道に加えたか
    public bool AddWeaponNow(WeaponData data, int level = 1)
    {
        if (data == null) return false;
        if (equippedWeaponData.Count >= maxWeaponsInBattle)
        {
            Debug.Log($"軌道の武器は{maxWeaponsInBattle}本まで：{data.weaponName}は加えない");
            return false;
        }
        equippedWeaponData.Add(data);
        equippedWeaponLevels.Add(level);
        unlockedSlots = Mathf.Clamp(Mathf.Max(unlockedSlots, equippedWeaponData.Count), 0, maxSlots);
        SpawnEquippedWeapons();
        Debug.Log($"軌道に追加：{data.weaponName}（{equippedWeaponData.Count}本）");
        return true;
    }

    // ★ 2026-12-07 0章：奪った武器がその場で輪に加わる。枠が埋まっていたら preferOff（無ければ最初の物）と入れ替える
    public bool JoinOrbit(WeaponData data, WeaponData preferOff)
    {
        if (data == null || equippedWeaponData.Contains(data)) return false;
        if (AddWeaponNow(data)) return true;
        int i = preferOff != null ? equippedWeaponData.IndexOf(preferOff) : -1;
        if (i < 0) i = 0;
        if (i >= equippedWeaponData.Count) return false;
        equippedWeaponData[i] = data;
        if (i < equippedWeaponLevels.Count) equippedWeaponLevels[i] = 1;
        SpawnEquippedWeapons();
        Debug.Log($"軌道の入れ替え：{data.weaponName}");
        return true;
    }

    // ★ 2026-10-26：武器の最初の角度。同じ武器どうしで等間隔にする（弓2・剣1なら、弓は180度ずつ）。
    //   ちがう武器のグループは、そのグループの最初の武器が以前並んでいた位置（全体を等分した位置）からずらす
    //   ホームの軌道のプレビュー（WeaponPreview）も同じ並べ方
    public static float StartAngle(System.Func<int, WeaponData> dataAt, int count, int i)
    {
        WeaponData data = dataAt(i);
        int groupFirst = -1, groupIndex = 0, groupCount = 0;
        for (int j = 0; j < count; j++)
        {
            if (dataAt(j) != data) continue;
            if (groupFirst < 0) groupFirst = j;
            if (j < i) groupIndex++;
            groupCount++;
        }
        if (groupFirst < 0) { groupFirst = i; groupCount = 1; }
        return 90f + (360f / count) * groupFirst + (360f / groupCount) * groupIndex;
    }

    // 装備中の武器を全て生成する
    public void SpawnEquippedWeapons()
{
    foreach (WeaponBase weapon in activeWeapons)
    {
        if (weapon != null)
            Destroy(weapon.gameObject);
    }
    activeWeapons.Clear();
    foreach (WeaponBase twin in twinWeapons) if (twin != null) Destroy(twin.gameObject);   // ★ 2026-11-08 分身の剣
    twinWeapons.Clear();

    if (playerTransform == null) return;

    int weaponCount = Mathf.Min(
        equippedWeaponData.Count, unlockedSlots);

    for (int i = 0; i < weaponCount; i++)
    {
        WeaponData data = equippedWeaponData[i];
        if (data == null) continue;

        // WeaponDataからPrefabを選ぶ
        GameObject prefab;

        if (data.moveType == WeaponMoveType.Ranged)
            prefab = rangedWeaponPrefab;
        else if (data.moveType == WeaponMoveType.InstantLaser)
            prefab = instantLaserWeaponPrefab; // ★追加
        else
            prefab = meleeWeaponPrefab;

        if (prefab == null) continue;

        float startAngle = StartAngle(k => equippedWeaponData[k], weaponCount, i);

        GameObject weaponObj = Instantiate(
            prefab,
            playerTransform.position,
            Quaternion.identity,
            playerTransform);

        WeaponBase weapon =
            weaponObj.GetComponent<WeaponBase>();

        if (weapon != null)
        {
            weapon.startAngle = startAngle;

            // レベルデータを取得
            int level = (i < equippedWeaponLevels.Count)
                ? equippedWeaponLevels[i] : 1;

            // WeaponDataを適用
            weapon.ApplyWeaponData(data, level);
            weapon.attackPower *= SlotLevels.Mul(SlotLevels.Kind.Weapon, i);   // ★ 2026-11-09 枠のレベル
            // ★ 2026-11-01 この1本の刻印（無ければ元のデータの刻印を使う：拾った武器・敵の武器）
            weapon.ApplyEngravings(i < equippedEngravings.Count ? equippedEngravings[i] : null);   // ★ 2026-11-12 便利枠などを武器に掛ける
            // 狙う敵は武器のデータで決まる（ApplyWeaponData。2026-11-04）
            activeWeapons.Add(weapon);
            if (data.mirrorTwin) SpawnMirrorTwin(weapon, data, level);   // ★ 2026-11-08 白枝の近衛剣：反対側に分身の剣
        }
    }
}

    // ━━━ 2026-11-08 分身の剣（白枝の近衛剣・魔導短剣）：公転の反対側に、同じ向きで回る半透明の剣をずっと出す ━━━
    readonly List<WeaponBase> twinWeapons = new List<WeaponBase>();
    void SpawnMirrorTwin(WeaponBase src, WeaponData data, int level)
    {
        GameObject prefab = data.moveType == WeaponMoveType.Ranged ? rangedWeaponPrefab
                          : data.moveType == WeaponMoveType.InstantLaser ? instantLaserWeaponPrefab : meleeWeaponPrefab;
        if (prefab == null || playerTransform == null) return;
        GameObject obj = Instantiate(prefab, playerTransform.position, Quaternion.identity, playerTransform);
        obj.name = data.weaponName + "（分身）";
        WeaponBase w = obj.GetComponent<WeaponBase>();
        if (w == null) { Destroy(obj); return; }
        w.holdSource = () => false;
        w.isPhantom = true;
        w.powerScale = 1f;
        w.orbitDirection = src.orbitDirection;
        w.startAngle = src.startAngle + 180f;
        w.ApplyWeaponData(data, level);
        w.engravings = src.engravings;
        PhantomWeapon.Attach(w, 1e8f, new Color(0.9f, 1f, 0.95f, 1f));
        twinWeapons.Add(w);
    }

    // ━━━ 2026-10-29 分身の幻影（SplitImageSkill）━━━
    //   元の武器と同じ武器を、今の位置から逆回りで回す。強さは scale 倍。長押し（溜め）はしない。duration 秒で消える
    public WeaponBase SpawnPhantom(WeaponBase src, float scale, float duration, Color tint)
    {
        if (src == null || src.weaponData == null || playerTransform == null) return null;
        WeaponData data = src.weaponData;
        GameObject prefab = data.moveType == WeaponMoveType.Ranged ? rangedWeaponPrefab
                          : data.moveType == WeaponMoveType.InstantLaser ? instantLaserWeaponPrefab : meleeWeaponPrefab;
        if (prefab == null) return null;
        GameObject obj = Instantiate(prefab, src.transform.position, Quaternion.identity, playerTransform);
        obj.name = data.weaponName + "（幻影）";
        WeaponBase w = obj.GetComponent<WeaponBase>();
        if (w == null) { Destroy(obj); return null; }
        w.holdSource = () => false;   // 長押しで溜めない（溜めの見た目・震えも出ない）
        w.isPhantom = true;
        w.powerScale = scale;
        w.orbitDirection = -src.orbitDirection;
        w.startAngle = src.CurrentAngle;
        w.ApplyWeaponData(data, src.currentLevel);
        w.engravings = src.engravings;   // ★ 2026-11-01 元の武器と同じ刻印
        PhantomWeapon.Attach(w, duration, tint, src);
        return w;
    }

    // スロットを追加で解放する（育成・実績で使う）
    public void UnlockSlot()
    {
        if (unlockedSlots >= maxSlots)
        {
            Debug.Log("スロットは最大数に達しています");
            return;
        }

        unlockedSlots++;
        Debug.Log($"スロット解放！ 現在：{unlockedSlots}/{maxSlots}");
    }

    // 武器を装備する（ホーム画面から呼ぶ）
public void EquipWeapon(int slotIndex, WeaponData data)
{
    if (slotIndex >= unlockedSlots)
    {
        Debug.Log($"スロット{slotIndex}はまだ解放されていません");
        return;
    }

    while (equippedWeaponData.Count <= slotIndex)
        equippedWeaponData.Add(null);

    equippedWeaponData[slotIndex] = data;
    SpawnEquippedWeapons();
}

    // 現在の装備状況をデバッグ表示
    [ContextMenu("装備状況を表示")]
    public void DebugShowEquipment()
    {
        Debug.Log($"=== 武器装備状況 ===");
        Debug.Log($"スロット：{unlockedSlots}/{maxSlots}");
        for (int i = 0; i < activeWeapons.Count; i++)
        {
            if (activeWeapons[i] != null)
                Debug.Log($"スロット{i + 1}：" +
                          $"{activeWeapons[i].gameObject.name}");
        }
    }
}