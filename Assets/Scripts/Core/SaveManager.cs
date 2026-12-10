using UnityEngine;
using System.IO;
using System.Collections.Generic;

public class SaveManager : MonoBehaviour
{
    public static SaveManager Instance;

    // セーブファイルのパス
    private string SavePath =>
        Path.Combine(Application.persistentDataPath,
                     "savedata.json");

    void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);
        }
        else
        {
            Destroy(gameObject);
        }
    }
    void LoadSkills(List<SkillSaveData> savedSkills)
{
    if (savedSkills == null || savedSkills.Count == 0)
    {
        // ★ セーブにスキルがない場合はdebugSkillsから追加
        LoadDebugSkills();
        return;
    }

    SkillData[] allSkills =
        Resources.LoadAll<SkillData>("");

    foreach (SkillSaveData sd in savedSkills)
    {
        SkillData found = null;
        foreach (SkillData s in allSkills)
        {
            if (s.skillName == RetiredContent.CurrentSkillName(sd.skillName))
            {
                found = s;
                break;
            }
        }

        if (found == null)
        {
            Debug.Log($"スキルデータが見つかりません：{sd.skillName}");
            continue;
        }
        if (RetiredContent.IsRetired(found))   // ★ 今は使わないスキルは手持ちから外す（2026-10-23）
        {
            // ★ 2026-11-01 まとめたスキルの代わりを渡す（1つだけ）
            string repName = RetiredContent.Replacement(found);
            SkillData rep = repName != null ? System.Array.Find(allSkills, x => x != null && x.name == repName) : null;
            if (rep != null && !InventoryManager.Instance.SkillInventory.Exists(i => i.skillData == rep))
                InventoryManager.Instance.AddSkill(rep);
            continue;
        }

        SkillInventoryItem item =
            InventoryManager.Instance.AddSkill(found);
        item.isEquipped = sd.isEquipped;
        item.isFavorite = sd.isFavorite;
        item.uniqueId   = sd.uniqueId;
        item.isNew      = sd.isNew;
        item.level      = sd.level; // ★ レベルを復元
        item.equipOrder = sd.equipOrder;
        // ★ 2026-11-13 紋
        if (sd.engraveInit && sd.engravings != null)
        {
            item.engravings = new int[SkillEngravings.Slots];
            for (int i = 0; i < sd.engravings.Count && i < SkillEngravings.Slots; i++) item.engravings[i] = sd.engravings[i];
            item.engraveInit = true;
            SkillEngravings.FillOpenSlots(item);   // 枠が増えた分（版の違い）を埋める
        }
        else SkillEngravings.FillOpenSlots(item);
    }

    Debug.Log($"スキルロード完了：{savedSkills.Count}個");
}

void LoadAccessories(List<AccessorySaveData> savedAccessories)
{
    if (savedAccessories == null ||
        savedAccessories.Count == 0)
    {
        // ★ セーブにアクセサリがない場合はdebugから追加
        LoadDebugAccessories();
        return;
    }

    AccessoryData[] allAccessories =
        Resources.LoadAll<AccessoryData>("");

    foreach (AccessorySaveData ad in savedAccessories)
    {
        AccessoryData found = null;
        foreach (AccessoryData a in allAccessories)
        {
            if (a.accessoryName == ad.accessoryName)
            {
                found = a;
                break;
            }
        }

        if (found == null)
        {
            Debug.Log($"アクセサリデータが見つかりません：{ad.accessoryName}");
            continue;
        }

        AccessoryInventoryItem item =
            InventoryManager.Instance.AddAccessory(found);
        item.isEquipped = ad.isEquipped;
        item.isFavorite = ad.isFavorite;
        item.uniqueId   = ad.uniqueId;
        item.isNew      = ad.isNew;
        item.level      = ad.level; // ★ レベルを復元
    }

    Debug.Log($"アクセサリロード完了：{savedAccessories.Count}個");
}

// デバッグスキルをInventoryManagerから読み込む
void LoadDebugSkills()
{
    foreach (SkillData data in
        InventoryManager.Instance.debugSkills)
    {
        if (data == null || RetiredContent.IsRetired(data)) continue;
        InventoryManager.Instance.AddSkill(data);
    }
}

// デバッグアクセサリをInventoryManagerから読み込む
void LoadDebugAccessories()
{
    foreach (AccessoryData data in
        InventoryManager.Instance.debugAccessories)
    {
        if (data == null) continue;
        InventoryManager.Instance.AddAccessory(data);
    }
}

    // ★ 2026-12-01 終わる途中（アプリを閉じる・エディタで再生を止める）は書かない。
    //   図鑑などは OnDisable で保存するが、終わる時は GameManager が先に消えていることがあり、
    //   お金・クリアしたステージが 0 のセーブで上書きされた（撮影の道具で起きた。図鑑を開いたまま終えると起きる）
    static bool quitting;
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void HookQuit()
    {
        quitting = false;
        Application.quitting -= OnQuitting;
        Application.quitting += OnQuitting;
    }
    static void OnQuitting() => quitting = true;

    // ===== セーブ =====
    public void Save()
    {
        // 係が欠けている時（終わる途中など）に書くと、欠けた分が空のセーブになるので書かない
        if (quitting || GameManager.Instance == null || InventoryManager.Instance == null)
        {
            Debug.LogWarning($"セーブしない（終わる途中か、係が欠けている：quitting={quitting} GameManager={GameManager.Instance != null} InventoryManager={InventoryManager.Instance != null}）");
            return;
        }
        SaveData data = new SaveData();

        // 通貨をセーブ
        if (GameManager.Instance != null)
        {
            data.gold        = GameManager.Instance.gold;
            data.skillPoints = GameManager.Instance.skillPoints;
            data.deathCoins  = GameManager.Instance.deathCoins;

            // ★ 解放済み・クリア済みステージを保存する
            //   進行状況はStageProgressが持っているのでそれをそのまま書き出す
            //   （StageDataアセットの値は初期設定用なので参照しない）
            data.clearedStageNames = StageProgress.GetClearedNames();
            data.unlockedStageNames = StageProgress.GetUnlockedNames();

            // ★ 前回挑戦したステージ
            if (GameManager.Instance.currentStageData != null)
                data.lastStageName = GameManager.Instance.currentStageData.stageName;
        }

        // ★ 図鑑の進行状況をセーブ
        data.encounteredEnemies = EncyclopediaProgress.GetEncounteredList();
        EncyclopediaProgress.GetKillLists(
            out data.enemyKillNames, out data.enemyKillCounts);
        EncyclopediaProgress.GetReadStoryLists(
            out data.storyReadNames, out data.storyReadCounts);

        // ★ チュートリアルの進行状況をセーブ
        data.completedTutorials = TutorialProgress.GetCompletedList();
        SkillAnnounce.GetLists(out data.announceSeenNames, out data.announceSeenCounts);   // ★ 2026-12-10 見たボスの大技

        // ★ ストーリーの進行状況をセーブ
        data.storyBroken = StoryProgress.IsBrokenSaved;
        data.storyTutorialDone = StoryProgress.TutorialDone;
        data.storySeenBossDialogues = StoryProgress.GetSeenBossDialogues();
        data.storyFlags = StoryProgress.GetFlags();
        Engravings.WriteSave(data);   // ★ 2026-11-01 刻印のカケラ
        SkillEngravings.WriteSave(data);   // ★ 2026-11-13 紋のカケラ
        SlotLevels.GetLists(out data.slotLevelsWeapon, out data.slotLevelsSkill, out data.slotLevelsAccessory);   // ★ 2026-11-09 枠のレベル

        // スキルをセーブ
foreach (SkillInventoryItem item in
    InventoryManager.Instance.SkillInventory)
{
    if (item.skillData == null) continue;
    SkillSaveData sd = new SkillSaveData();
    sd.skillName  = item.skillData.skillName;
    sd.isEquipped = item.isEquipped;
    sd.isFavorite = item.isFavorite;
    sd.uniqueId   = item.uniqueId;
    sd.isNew      = item.isNew;
    sd.level      = item.level;
    sd.equipOrder = item.equipOrder;
    sd.engraveInit = item.engraveInit;   // ★ 2026-11-13 紋
    sd.engravings = item.engravings != null ? new List<int>(item.engravings) : new List<int>();
    data.skills.Add(sd);
}

// アクセサリをセーブ
foreach (AccessoryInventoryItem item in
    InventoryManager.Instance.AccessoryInventory)
{
    if (item.accessoryData == null) continue;
    AccessorySaveData ad = new AccessorySaveData();
    ad.accessoryName = item.accessoryData.accessoryName;
    ad.isEquipped    = item.isEquipped;
    ad.isFavorite    = item.isFavorite;
    ad.uniqueId      = item.uniqueId;
    ad.isNew         = item.isNew;
    ad.level         = item.level;
    data.accessories.Add(ad);
}

        // インベントリをセーブ
        if (InventoryManager.Instance != null)
        {
            foreach (InventoryItem item in
                InventoryManager.Instance.WeaponInventory)
            {
                if (item.weaponData == null) continue;

                WeaponSaveData wd = new WeaponSaveData();
                wd.weaponName = item.weaponData.weaponName;
                wd.level      = item.level;
                wd.isEquipped = item.isEquipped;
                wd.isFavorite = item.isFavorite;
                wd.uniqueId   = item.uniqueId;
                wd.isNew      = item.isNew;
                // ★ 2026-11-01 刻印
                Engravings.EnsureRolled(item);
                wd.engraveInit = item.engraveInit;
                wd.engraveVer = item.engraveVer;
                for (int si = 0; si < Engravings.Slots && si < item.engravings.Length; si++)
                {
                    UniqueEffect e = item.engravings[si];
                    if (e == null || e.effectType == UniqueEffectType.None) continue;
                    wd.engravings.Add(new EngraveSaveData { slot = si, type = (int)e.effectType, value = e.effectValue, duration = e.duration });
                }

                data.weapons.Add(wd);
            }
        }

        // ★ ショップをセーブ
        if (ShopManager.Instance != null)
        {
            ShopManager shop = ShopManager.Instance;
            data.shop.unlockedWeaponSlots =
                shop.unlockedWeaponSlots;
            data.shop.unlockedAccessorySlots =
                shop.unlockedAccessorySlots;
            data.shop.unlockedSkillSlots =
                shop.unlockedSkillSlots;
            data.shop.unlockedReserveSlots =
                shop.unlockedReserveSlots;

            data.shop.weaponStock =
                ConvertStock(shop.WeaponStock);
            data.shop.accessoryStock =
                ConvertStock(shop.AccessoryStock);
            data.shop.skillStock =
                ConvertStock(shop.SkillStock);
        }

        // ★ 死神ショップをセーブ
        if (DeathShopManager.Instance != null)
        {
            data.deathShop.itemNames.Clear();
            data.deathShop.itemCounts.Clear();

            // 購入回数の記録を2つのリストに分けて保存する
            foreach (var pair in
                     DeathShopManager.Instance.GetPurchaseCounts())
            {
                data.deathShop.itemNames.Add(pair.Key);
                data.deathShop.itemCounts.Add(pair.Value);
            }
        }

        // ★ 死神ショップで強化された数値をセーブ
        if (GameManager.Instance != null)
        {
            data.deathShop.skillCostBonus = GameManager.Instance.skillCostBonus;
            data.deathShop.maxSkillCost = 40 + GameManager.Instance.skillCostBonus;   // 前の形でも書いておく
            data.deathShop.goldMultiplier =
                GameManager.Instance.goldMultiplier;
            data.deathShop.maxAccessorySlots =
                GameManager.Instance.maxAccessorySlots;
            data.deathShop.maxWeaponEquipSlots =
                GameManager.Instance.maxWeaponEquipSlots;
        }

        // JSONに変換してファイルに書き込む

        // JSONに変換してファイルに書き込む
        string json = JsonUtility.ToJson(data, true);
        File.WriteAllText(SavePath, json);

        Debug.Log($"セーブ完了！({SavePath})");
    }

    // ★ ショップ在庫をセーブ用データに変換する
    List<ShopEntrySaveData> ConvertStock(
        List<ShopItemEntry> stock)
    {
        List<ShopEntrySaveData> result =
            new List<ShopEntrySaveData>();
        if (stock == null) return result;

        foreach (ShopItemEntry entry in stock)
        {
            ShopEntrySaveData saved = new ShopEntrySaveData();
            saved.itemName   = entry.GetItemName();
            saved.price      = entry.price;
            saved.isSoldOut  = entry.isSoldOut;
            saved.isReserved = entry.isReserved;
            result.Add(saved);
        }
        return result;
    }

    // ===== ロード =====
    public void Load()
{
    if (!File.Exists(SavePath))
    {
        Debug.Log("セーブデータなし → 初期状態で開始");
        Achievements.AfterLoad();   // ★ 2026-11-30 実績：読む物が無いので、ここで始めてよい
        return;
    }

    string json = File.ReadAllText(SavePath);
    SaveData data = JsonUtility.FromJson<SaveData>(json);

    if (data == null)
    {
        Debug.Log("セーブデータ読み込み失敗");
        Achievements.AfterLoad();
        return;
    }

    // ★ データを一時保存しておく
    loadedData = data;

    Engravings.ReadSave(data);   // ★ 2026-11-01 刻印のカケラ
    SkillEngravings.ReadSave(data);   // ★ 2026-11-13 紋のカケラ
    SlotLevels.Restore(data.slotLevelsWeapon, data.slotLevelsSkill, data.slotLevelsAccessory);   // ★ 2026-11-09 枠のレベル

    // インベントリをロード
    if (InventoryManager.Instance != null)
        LoadInventory(data.weapons);

        // スキルをロード
LoadSkills(data.skills);

// アクセサリをロード
LoadAccessories(data.accessories);

// ★ ショップをロード
        if (ShopManager.Instance != null && data.shop != null)
            ShopManager.Instance.LoadFromSaveData(data.shop);

        // ★ 死神ショップの購入記録をロード
        if (DeathShopManager.Instance != null &&
            data.deathShop != null)
        {
            DeathShopManager.Instance.LoadPurchaseCounts(
                data.deathShop.itemNames,
                data.deathShop.itemCounts);
        }

        // ★ 死神ショップで強化された数値を復元する
        if (GameManager.Instance != null &&
            data.deathShop != null)
        {
            // ★ 2026-12-08 前のセーブ（maxSkillCost＝40＋市の分）は、市の分だけを取り出す
            GameManager.Instance.skillCostBonus = data.deathShop.skillCostBonus >= 0
                ? data.deathShop.skillCostBonus
                : Mathf.Max(0, data.deathShop.maxSkillCost - 40);
            GameManager.Instance.goldMultiplier =
                data.deathShop.goldMultiplier;
            // ★ 2026-12-08 アクセサリの装備枠は 1＋亡者の市で買った分（前の始め 3 から 1 に減らした）。セーブの値は使わず、買った回数から計算し直す
            GameManager.Instance.maxAccessorySlots = GameManager.BaseAccessorySlots + BoughtAccessorySlots(data.deathShop);
            TrimEquippedAccessories(GameManager.Instance.maxAccessorySlots);
            GameManager.Instance.maxWeaponEquipSlots =
                Mathf.Max(1, data.deathShop.maxWeaponEquipSlots);

            Debug.Log($"💀 死神強化を復元：" +
                      $"スキルコストの市の分{GameManager.Instance.skillCostBonus} " +
                      $"金倍率{data.deathShop.goldMultiplier}");
        }

    Debug.Log("ロード完了！");
}

// ★ 読み込んだデータを一時保存
private SaveData loadedData = null;

// ★ GameManager が起動した後に呼ぶ
public void ApplyLoadedCurrency()
{
    if (loadedData == null) return;
    if (GameManager.Instance == null) return;

    GameManager.Instance.gold        = loadedData.gold;
    GameManager.Instance.skillPoints = loadedData.skillPoints;
    GameManager.Instance.deathCoins  = loadedData.deathCoins;

    Debug.Log($"通貨ロード完了！Gold={loadedData.gold}");

    // ★ ステージの進行状況を復元する
    //   StageDataアセットには書き込まず、StageProgressへ取り込む
    StageProgress.Restore(
        loadedData.clearedStageNames,
        loadedData.unlockedStageNames);

    // ★ 前回挑戦したステージを復元する（ゲームを起動し直しても、そのステージから選べるように）
    //   既にこのプレイ中に選んだステージがあれば、そちらを優先する
    if (GameManager.Instance.currentStageData == null &&
        !string.IsNullOrEmpty(loadedData.lastStageName))
    {
        foreach (StageData stage in Resources.LoadAll<StageData>("StageData"))
        {
            if (stage != null && stage.stageName == loadedData.lastStageName)
            {
                GameManager.Instance.currentStageData = stage;
                break;
            }
        }
    }

    // ★ 図鑑の進行状況を復元する
    EncyclopediaProgress.Restore(
        loadedData.encounteredEnemies,
        loadedData.enemyKillNames, loadedData.enemyKillCounts,
        loadedData.storyReadNames, loadedData.storyReadCounts);

    // ★ チュートリアルの進行状況を復元する
    TutorialProgress.Restore(loadedData.completedTutorials);
    SkillAnnounce.Restore(loadedData.announceSeenNames, loadedData.announceSeenCounts);   // ★ 2026-12-10 見たボスの大技

    // ★ ストーリーの進行状況を復元する
    StoryProgress.Restore(loadedData.storyBroken, loadedData.storyTutorialDone,
        loadedData.storySeenBossDialogues, loadedData.storyFlags);
    Achievements.AfterLoad();   // ★ 2026-11-30 実績（前のセーブは、満たしている物を受け取り済みにする）
    // ★ 2026-12-08 スキルコストの上限を下げたので、前のセーブで上限を超えて付けている分を、最後に付けた物から外す
    if (InventoryManager.Instance != null)
    {
        int off = InventoryManager.Instance.TrimSkillsToCostLimit();
        if (off > 0) Debug.Log($"スキルコストの上限を超えていたので {off} 個外した");
    }

    Debug.Log("ステージ進行状況を復元しました！ " +
              $"クリア{StageProgress.GetClearedNames().Count}件 / " +
              $"解放{StageProgress.GetUnlockedNames().Count}件");

    loadedData = null; // ← これより前に処理する
}

    // インベントリをロードする
    void LoadInventory(List<WeaponSaveData> savedWeapons)
{
    WeaponData[] allWeapons =
        Resources.LoadAll<WeaponData>("");

    // ★ 武器だけでなく全部クリア
    InventoryManager.Instance.ClearAllInventory();

    foreach (WeaponSaveData wd in savedWeapons)
    {
        WeaponData found = null;
        foreach (WeaponData w in allWeapons)
        {
            if (w.weaponName == wd.weaponName)
            {
                found = w;
                break;
            }
        }

        if (found == null)
        {
            Debug.Log($"武器データが見つかりません：{wd.weaponName}");
            continue;
        }
        if (RetiredContent.IsRetired(found)) continue;   // ★ 今は使わない武器は手持ちから外す（2026-10-23）

        InventoryItem item =
            InventoryManager.Instance.AddWeapon(
                found, wd.level);

        item.isEquipped = wd.isEquipped;
        item.isFavorite = wd.isFavorite;
        item.uniqueId   = wd.uniqueId;
        item.isNew      = wd.isNew;
        // ★ 2026-11-01 刻印：保存してあればそれを、古いデータなら元の刻印を引き継ぐ
        if (wd.engraveInit)
        {
            item.engravings = new UniqueEffect[Engravings.Slots];
            if (wd.engravings != null)
                foreach (EngraveSaveData es in wd.engravings)
                    if (es != null && es.slot >= 0 && es.slot < Engravings.Slots)
                        item.engravings[es.slot] = new UniqueEffect { effectType = (UniqueEffectType)es.type, effectValue = es.value, duration = es.duration };
            item.engraveInit = true;
            item.engraveVer = wd.engraveVer;
            // ★ 2026-11-12 古い並び（メイン1＋サブ3）は新しい並びに移す。新しい並びは、強化で開いたのに空の枠があれば埋める
            if (item.engraveVer < Engravings.SaveVersion) Engravings.Migrate(item);
            else Engravings.FillOpenSlots(item);
        }
        else Engravings.Inherit(item);
    }

    Debug.Log($"インベントリロード完了：{savedWeapons.Count}個");
}

    // ★ 2026-12-08 亡者の市で買ったアクセサリの装備枠の数（セーブの購入記録から数える。市がまだ無いシーンでも数えられるように）
    static int BoughtAccessorySlots(DeathShopSaveData shop)
    {
        if (shop == null || shop.itemNames == null || shop.itemCounts == null) return 0;
        int sum = 0;
        foreach (DeathShopItemData item in Resources.LoadAll<DeathShopItemData>("DeathShopData"))
        {
            if (item == null || item.effectType != DeathShopItemData.EffectType.IncreaseAccessorySlot) continue;
            int i = shop.itemNames.IndexOf(item.itemName);
            if (i >= 0 && i < shop.itemCounts.Count) sum += shop.itemCounts[i] * Mathf.RoundToInt(item.effectValue);
        }
        return sum;
    }

    // ★ 2026-12-08 装備枠より多く付けているアクセサリを外す（前のセーブは始めから 3 つ付けられた）
    static void TrimEquippedAccessories(int max)
    {
        if (InventoryManager.Instance == null) return;
        int n = 0;
        foreach (AccessoryInventoryItem a in InventoryManager.Instance.AccessoryInventory)
        {
            if (a == null || !a.isEquipped) continue;
            if (++n > max) a.isEquipped = false;
        }
    }

    // セーブデータを削除する（リセット用）
    public void DeleteSave()
    {
        if (File.Exists(SavePath))
        {
            File.Delete(SavePath);
            Debug.Log("セーブデータ削除完了");
        }

        // ★ メモリ上の進行状況も一緒に消して、本当に最初の状態へ戻す
        StageProgress.ResetAll();
        EncyclopediaProgress.ResetAll();
        TutorialProgress.ResetAll();
        SkillAnnounce.ResetAll();
        StoryProgress.ResetAll();
    }

    // セーブデータが存在するか確認
    public bool HasSaveData()
    {
        return File.Exists(SavePath);
    }
}