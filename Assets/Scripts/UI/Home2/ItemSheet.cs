using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
// ★ 詳細の紙（武器・スキル・アクセサリで共通の型。2026-11-04。長押し・「くわしく」で開く）
//   上：絵・名前・レア度・Lv（●●○○○ と上限）・3つの印・装備中・説明
//   ふだん：大事な6つだけ（武器＝理論火力・攻撃力・間隔・会心・軌道・刻印）
//   くわしく：段で分ける（武器＝攻撃／軌道・動き／刻印／仕組み。スキル＝効き目／Lvで付く／仕組み。アクセサリ＝能力／Lvごと）
//   「次のLvで」の値は緑で右に
//   下の一段：お気に入り／ロック／強化へ（見るだけの時は閉じる）
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
public class ItemSheet : MonoBehaviour
{
    public static ItemSheet Current { get; private set; }
    object item;
    bool previewOnly, detailed;
    int detailTab;
    HomeKit.Frame frame;
    RectTransform content;
    ScrollRect scroll;
    Button favButton, lockButton;

    public object Item => item;

    public static void Open(object item, bool previewOnly = false)
    {
        if (item == null || HomeShell.Instance == null) return;
        HomeKit.Frame f = HomeKit.Sheet(HomeShell.Instance.ModalLayer, HomeKinds.NameOf(item), 0.94f, () => Current = null, true, "ItemSheet");
        ItemSheet s = f.root.gameObject.AddComponent<ItemSheet>();
        Current = s;
        s.item = item; s.previewOnly = previewOnly; s.frame = f;
        s.scroll = HomeKit.Scroll(f.body, out s.content, 6f, 4);
        HomeKit.Fill((RectTransform)s.scroll.transform);
        if (previewOnly)
            HomeKit.FooterButton(f.footer, "閉じる", true, () => HomeKit.CloseSheet(f));
        else
        {
            s.favButton = HomeKit.FooterButton(f.footer, "★", false, s.ToggleFavorite);
            s.lockButton = HomeKit.FooterButton(f.footer, "鍵", false, s.ToggleLock);
            HomeKit.FooterButton(f.footer, "強化へ", true, () => { object it = s.item; HomeKit.CloseSheet(f); HomeShell.Instance.OpenForgeWith(it); });
        }
        s.Refresh();
    }

    void OnDestroy() { if (Current == this) Current = null; }

    void ToggleFavorite()
    {
        InventoryManager inv = InventoryManager.Instance;
        if (item is InventoryItem w) inv.ToggleFavorite(w.uniqueId);
        else if (item is SkillInventoryItem s) inv.ToggleSkillFavorite(s.uniqueId);
        else if (item is AccessoryInventoryItem a) inv.ToggleAccessoryFavorite(a.uniqueId);
        Refresh();
        if (HomeShell.Instance != null && HomeShell.Instance.Equip.gameObject.activeInHierarchy) HomeShell.Instance.Equip.Refresh();
    }

    void ToggleLock()
    {
        InventoryManager inv = InventoryManager.Instance;
        if (item is InventoryItem w) inv.ToggleLock(w.uniqueId);
        else if (item is SkillInventoryItem s) inv.ToggleSkillLock(s.uniqueId);
        else if (item is AccessoryInventoryItem a) inv.ToggleAccessoryLock(a.uniqueId);
        Refresh();
        if (HomeShell.Instance != null && HomeShell.Instance.Equip.gameObject.activeInHierarchy) HomeShell.Instance.Equip.Refresh();
    }

    void Refresh()
    {
        HomeKit.Clear(content);
        int lv = HomeKinds.LevelOf(item), cap = Mathf.Min(5, HomeKinds.CapOf(item)), rarity = HomeKinds.RarityOf(item);
        frame.sub.text = $"{HomeKit.RarityLabel(rarity)}　{LevelCaps.BreakLabel(lv)}";
        if (favButton != null)
        {
            Image fi = favButton.GetComponent<Image>(); fi.color = HomeKinds.FavoriteOf(item) ? HomeKit.Gold : HomeKit.Paper2;
            Image li = lockButton.GetComponent<Image>(); li.color = HomeKinds.LockedOf(item) ? HomeKit.Gold : HomeKit.Paper2;
        }

        // ─── 上 ───
        RectTransform head = HomeKit.Rect(content, "Head");
        HomeKit.Size(head, -1f, 130f);
        RectTransform icon = HomeKit.IconFrame(head, HomeKinds.IconOf(item), rarity, 120f);
        HomeKit.TL(icon, 0f, 0f, 120f, 120f);
        RectTransform tags = HomeKit.HRow(head, 30f, 8f, TextAnchor.MiddleLeft, 0, 0, "Tags");
        HomeKit.TL(tags, 134f, 0f, 700f, 30f);
        Image rp = HomeKit.Box(tags, HomeKit.RarityColor(rarity), "Rarity"); HomeKit.Size(rp, 64f, 30f);
        TextMeshProUGUI rt = HomeKit.Text(rp.transform, HomeKit.RarityLabel(rarity), 20f, HomeKit.Light, TextAlignmentOptions.Center, "T", true); HomeKit.Fill(rt.rectTransform);
        foreach (HomeKinds.Badge b in HomeKinds.BadgesOf(item)) HomeKit.Badge(tags, b, 30f);
        if (HomeKinds.EquippedOf(item))
        {
            Image ep = HomeKit.Box(tags, HomeKit.Good, "Eq"); HomeKit.Size(ep, 84f, 30f); TextMeshProUGUI et = HomeKit.Text(ep.transform, "装備中", 20f, HomeKit.Light, TextAlignmentOptions.Center, "T", true); HomeKit.Fill(et.rectTransform);
            // ★ 2026-11-12 入っている枠とそのレベル（SlotLevels。ゴールドで育てる方）
            SlotLevels.Kind sk = item is InventoryItem ? SlotLevels.Kind.Weapon : item is SkillInventoryItem ? SlotLevels.Kind.Skill : SlotLevels.Kind.Accessory;
            int slotNo = item is InventoryItem wi ? SlotLevels.WeaponSlotOf(wi) : item is SkillInventoryItem si ? SlotLevels.SkillSlotOf(si) : SlotLevels.AccessorySlotOf(item as AccessoryInventoryItem);
            if (slotNo >= 0)
            {
                int slv = SlotLevels.Get(sk, slotNo);
                Image sp = HomeKit.Box(tags, HomeKit.Gold, "SlotLv"); HomeKit.Size(sp, 170f, 30f);
                TextMeshProUGUI st = HomeKit.Text(sp.transform, $"枠{slotNo + 1}　Lv{slv}　+{(SlotLevels.MulOf(sk, slv) - 1f) * 100f:0}%", 18f, HomeKit.Ink, TextAlignmentOptions.Center, "T", true); HomeKit.Fill(st.rectTransform);
            }
        }
        RectTransform lvRow = HomeKit.HRow(head, 30f, 10f, TextAnchor.MiddleLeft, 0, 0, "LvRow");
        HomeKit.TL(lvRow, 134f, 40f, 700f, 30f);
        TextMeshProUGUI lvt = HomeKit.Text(lvRow, LevelCaps.BreakLabel(lv), 24f, HomeKit.Ink, TextAlignmentOptions.MidlineLeft, "Lv", true); HomeKit.Size(lvt, 90f, 30f);
        HomeKit.Pips(lvRow, lv - 1, 4, 20f);
        TextMeshProUGUI capt = HomeKit.Text(lvRow, lv >= 5 ? "最大" : lv >= cap ? (cap <= 1 ? "限界突破は2章から" : $"上限 突破{cap - 1}（死神ショップで増える）") : $"上限 突破{cap - 1}", 18f, HomeKit.Sub, TextAlignmentOptions.MidlineLeft, "Cap"); HomeKit.Size(capt, 400f, 30f);
        TextMeshProUGUI desc = HomeKit.Text(head, Description(), 20f, HomeKit.Ink, TextAlignmentOptions.TopLeft, "Desc", false, true);
        HomeKit.TL(desc.rectTransform, 134f, 76f, 790f, 54f);

        // ─── ふだん ───
        bool isMax = lv >= cap;
        HomeKit.Section(content, "ふだん", isMax ? "" : "緑＝次の突破で");
        if (item is InventoryItem w) BasicWeapon(w, isMax);
        else if (item is SkillInventoryItem s) BasicSkill(s, isMax);
        else if (item is AccessoryInventoryItem a) BasicAccessory(a, isMax);

        // ─── くわしく ───
        Button toggle = HomeKit.Button(content, detailed ? "くわしく ▴" : "くわしく ▾", HomeKit.Btn.Normal, () => { detailed = !detailed; Refresh(); }, 24f, "Toggle");
        HomeKit.Size(toggle, -1f, 56f);
        if (detailed)
        {
            string[] segs = item is InventoryItem ? new[] { "攻撃", "軌道・動き", "刻印", "仕組み" }
                          : item is SkillInventoryItem ? new[] { "効き目", "突破で付く", "紋", "仕組み" }
                          : new[] { "能力", "突破ごと" };
            detailTab = Mathf.Clamp(detailTab, 0, segs.Length - 1);
            HomeKit.Segments(content, segs, detailTab, i => { detailTab = i; Refresh(); }, 56f, 24f);
            if (item is InventoryItem w2) DetailWeapon(w2, isMax);
            else if (item is SkillInventoryItem s2) DetailSkill(s2, isMax);
            else if (item is AccessoryInventoryItem a2) DetailAccessory(a2, isMax);
        }

        // ─── 次のLvへ（限界突破）───
        if (!previewOnly)
        {
            HomeKit.Section(content, "次の突破へ");
            Synthesis.Plan plan = item is InventoryItem w3 ? Synthesis.ForWeapon(w3) : item is SkillInventoryItem s3 ? Synthesis.ForSkill(s3) : Synthesis.ForAccessory((AccessoryInventoryItem)item);
            if (plan.isMax) HomeKit.Paragraph(content, plan.CopiesLine, 22f, HomeKit.Sub);
            else
            {
                HomeKit.KV(content, "限界突破：同じ物", $"{plan.have} / {plan.need} 個", plan.have >= plan.need ? HomeKit.Good : HomeKit.Ink, 40f, 22f);
                HomeKit.KV(content, "ゴールド", $"{plan.gold:N0} G", plan.enoughGold ? HomeKit.Ink : HomeKit.Bad, 40f, 22f);
                HomeKit.Paragraph(content, "レベルアップ（周回以外で強くする）は準備中。今は限界突破でLvが上がる", 20f, HomeKit.Sub);
            }
        }
        scroll.verticalNormalizedPosition = 1f;
    }

    string Description()
    {
        if (item is InventoryItem w) return w.weaponData.description;
        if (item is SkillInventoryItem s) return s.skillData.description;
        if (item is AccessoryInventoryItem a) return a.accessoryData.description;
        return "";
    }

    // 今の値（→次の値）
    static string V(string now, string next, bool better, bool isMax)
    {
        if (isMax || next == null || next == now) return now;
        return $"{now} <size=80%><color=#{HomeKit.Hex(better ? HomeKit.Good : HomeKit.Sub)}>→ {next}</color></size>";
    }

    // ━━━ 武器 ━━━
    void BasicWeapon(InventoryItem w, bool isMax)
    {
        WeaponData d = w.weaponData;
        WeaponLevelData cur = d.GetLevelData(w.level), next = d.GetLevelData(Mathf.Min(5, w.level + 1));
        float fire = HomeKinds.WeaponFirePower(w), fireN = HomeKinds.WeaponFirePower(w, w.level + 1);
        float atk = AttackPowerCalc.Total(w), atkN = AttackPowerCalc.Total(w, w.level + 1);
        bool guard = HomeKinds.IsGuard(w);
        string when = w.isEquipped ? "" : "（装備した時）";
        if (guard) HomeKit.KV(content, "守り（基礎防御力）" + when, V($"{cur.defensePower:0.#}", $"{next.defensePower:0.#}", next.defensePower > cur.defensePower, isMax));
        HomeKit.KV(content, "理論火力" + when, V($"{fire:0}", $"{fireN:0}", fireN > fire + 0.01f, isMax));
        HomeKit.KV(content, "攻撃力（合計）" + when, V($"{atk:0}", $"{atkN:0}", atkN > atk + 0.01f, isMax));
        float cycle = d.firingDuration + d.postFireDuration;
        int hits = d.moveType == WeaponMoveType.Melee ? Mathf.Max(1, d.slashCount) : Mathf.Max(1, d.burstCount);
        HomeKit.KV(content, "攻撃の間隔", $"{cycle:0.0}秒　×{hits}回");
        HomeKit.KV(content, "会心", V($"{cur.criticalRate * 100f:0}%　×{cur.criticalMultiplier:0.#}", $"{next.criticalRate * 100f:0}%　×{next.criticalMultiplier:0.#}", next.criticalRate > cur.criticalRate || next.criticalMultiplier > cur.criticalMultiplier, isMax));
        HomeKit.KV(content, "軌道（通常 → 長押し）", $"{d.defaultRadius:0.0} → {d.altRadius:0.0}");
        UniqueEffect main = Engravings.EffectiveAt(w, Engravings.MainSlot);
        // ★ 2026-11-12 メインはまだ開いていなくても、何が付くかを薄く出す
        HomeKit.KV(content, "刻印（メイン）", main != null ? Engravings.Label(main, d)
            : Engravings.IsOpen(w, Engravings.MainSlot) ? "空いている"
            : $"<color=#{HomeKit.Hex(HomeKit.Sub)}><alpha=#99>{Engravings.Name(Engravings.PredictMain(w), d)}（突破{Engravings.OpenLevel(d.rarity, Engravings.MainSlot) - 1}で付く）</color>");
        UniqueEffect util = Engravings.EffectiveAt(w, Engravings.UtilSlot);
        if (util != null) HomeKit.KV(content, "刻印（便利）", Engravings.Label(util, d));
        WeaponRarity eff = Engravings.EffectiveRarity(w);
        if (eff != d.rarity) HomeKit.KV(content, "今のレアリティ", $"{HomeKit.RarityLabel((int)eff)}（突破で上がった。サブの枠 {Engravings.SubCount(eff)}）");
    }

    void DetailWeapon(InventoryItem w, bool isMax)
    {
        WeaponData d = w.weaponData;
        WeaponLevelData cur = d.GetLevelData(w.level), next = d.GetLevelData(Mathf.Min(5, w.level + 1));
        switch (detailTab)
        {
            case 0:
                HomeKit.KV(content, "基礎攻撃力", V($"{cur.attackPower:0.#}", $"{next.attackPower:0.#}", next.attackPower > cur.attackPower, isMax));
                HomeKit.KV(content, "攻撃参照率", V($"{cur.attackReferenceRate * 100f:0}%", $"{next.attackReferenceRate * 100f:0}%", next.attackReferenceRate > cur.attackReferenceRate, isMax));
                HomeKit.KV(content, "基礎防御力", V($"{cur.defensePower:0.#}", $"{next.defensePower:0.#}", next.defensePower > cur.defensePower, isMax));
                HomeKit.KV(content, "防御貫通", V($"{cur.defenseBreakRate * 100f:0}%", $"{next.defenseBreakRate * 100f:0}%", next.defenseBreakRate > cur.defenseBreakRate, isMax));
                HomeKit.KV(content, "会心率", V($"{cur.criticalRate * 100f:0}%", $"{next.criticalRate * 100f:0}%", next.criticalRate > cur.criticalRate, isMax));
                HomeKit.KV(content, "会心の倍率", V($"×{cur.criticalMultiplier:0.#}", $"×{next.criticalMultiplier:0.#}", next.criticalMultiplier > cur.criticalMultiplier, isMax));
                HomeKit.KV(content, d.moveType == WeaponMoveType.Melee ? "当たる数（斬撃）" : "弾の数（連射）", d.moveType == WeaponMoveType.Melee ? $"×{Mathf.Max(1, d.slashCount)}" : $"×{Mathf.Max(1, d.burstCount)}");
                if (d.moveType == WeaponMoveType.Melee) HomeKit.KV(content, "斬撃の半径", $"{d.slashRadius:0.0}");
                HomeKit.KV(content, "ノックバック", $"{d.hitKnockback:0.0}");
                if (d.twinStrike) HomeKit.KV(content, "二連撃", "あり");
                if (cur.maxTargetCount > 0) HomeKit.KV(content, "同時に狙う数", V($"{cur.maxTargetCount}", $"{next.maxTargetCount}", next.maxTargetCount > cur.maxTargetCount, isMax));
                if (cur.maxBulletIntercept > 0) HomeKit.KV(content, "防げる弾の数", V($"{cur.maxBulletIntercept}", $"{next.maxBulletIntercept}", next.maxBulletIntercept > cur.maxBulletIntercept, isMax));
                HomeKit.KV(content, "狙う敵", TargetName(d.targetPriority) + (d.blockOnly ? "（防ぐだけ）" : d.enemiesBeforeBullets ? "（敵を先に）" : ""));   // ★ 2026-11-04 武器で決まる
                HomeKit.KV(content, "ゴールドの値", $"{ShopManager.WeaponPrice(d):N0} G");
                break;
            case 1:
                HomeKit.KV(content, "軌道の半径（通常 → 長押し）", $"{d.defaultRadius:0.0} → {d.altRadius:0.0}");
                HomeKit.KV(content, "回る速さ（通常 → 長押し）", $"{d.orbitSpeed:0} → {d.orbitSpeedAtMax:0}");
                HomeKit.KV(content, "軌道の形", d.orbitShape == OrbitShape.Circle ? "円" : $"楕円（{d.orbitEllipseRatio:0.0}）");
                if (Mathf.Abs(d.orbitPrecessionSpeed) > 0.01f) HomeKit.KV(content, "軌道の回転（歳差）", $"{d.orbitPrecessionSpeed:0}");
                HomeKit.KV(content, "切り替えの時間", $"{d.radiusChangeTime:0.0}秒");
                HomeKit.KV(content, "射程", $"{d.attackRange:0.0}");
                if (d.moveType != WeaponMoveType.Melee) HomeKit.KV(content, "弾の速さ", $"{d.projectileSpeed:0}");
                if (d.burstCount > 1) HomeKit.KV(content, "連射の間", $"{d.burstInterval:0.00}秒 ×{d.burstCount}");
                HomeKit.KV(content, "撃つ／休み／溜め", $"{d.firingDuration:0.0} / {d.postFireDuration:0.0} / {d.chargingDuration:0.0}秒");
                if (d.moveType == WeaponMoveType.Melee) HomeKit.KV(content, "突進の速さ", $"{d.dashSpeed:0}");
                HomeKit.KV(content, d.moveType == WeaponMoveType.Melee ? "振り方" : "構え", d.moveType == WeaponMoveType.Melee ? d.meleeMotion.ToString() : d.rangedMotion.ToString());
                break;
            case 2:
                for (int i = 0; i < Engravings.Slots; i++)
                {
                    string where = Engravings.SlotCaption(i);
                    UniqueEffect e = Engravings.EffectiveAt(w, i);
                    string val;
                    if (!Engravings.IsOpen(w, i))
                    {
                        if (!Engravings.SlotExists(w, i)) val = $"<color=#{HomeKit.Hex(HomeKit.Sub)}>突破でレアリティが上がると増える</color>";
                        else if (i == Engravings.MainSlot) val = $"<color=#{HomeKit.Hex(HomeKit.Sub)}><alpha=#99>{Engravings.Name(Engravings.PredictMain(w), d)}（突破{Engravings.OpenLevel(d.rarity, i) - 1}で付く）</color>";   // ★ 2026-11-12 メインの予告
                        else val = $"<color=#{HomeKit.Hex(HomeKit.Sub)}>突破{Engravings.OpenLevel(d.rarity, i) - 1}で開く</color>";
                    }
                    else val = e == null ? "空いている" : Engravings.Label(e, d);
                    if (i == Engravings.MainSlot && e != null && Engravings.IsFavorite(d, e.effectType)) val += $" <color=#{HomeKit.Hex(HomeKit.Gold)}>得意×1.5</color>";
                    HomeKit.KV(content, where, val);
                }
                var res = Engravings.ActiveResonances(w);
                if (res.Count > 0) foreach (var (r, _) in res) HomeKit.Paragraph(content, $"共鳴「{r.name}」　{Engravings.Name(r.main, d)} × {Engravings.Name(r.sub, d)}：{r.desc}", 22f, HomeKit.Ink);
                else HomeKit.Paragraph(content, "共鳴：メインと便利・サブの組み合わせで効き目が増す", 20f, HomeKit.Sub);
                HomeKit.Paragraph(content, $"持っているカケラ {Engravings.TotalFragments}。付け替えは強化タブの「刻印」で", 20f, HomeKit.Sub);
                break;
            default:
                Mechanics(d);
                List<UniqueEffect> eff = Engravings.Effective(w);
                if (eff != null && eff.Count > 0) { HomeKit.Section(content, "今ついている効き目", "", 40f); foreach (UniqueEffect e in eff) if (e != null) HomeKit.Paragraph(content, $"・{Engravings.Label(e, d)}　{Engravings.Desc(e.effectType, d)}", 22f, HomeKit.Ink); }
                if (d.stealResult != null) HomeKit.KV(content, "敵から奪うと", d.stealResult.weaponName);
                break;
        }
    }

    void Mechanics(WeaponData d)
    {
        List<string> lines = new List<string>();
        if (d.HasBloom) lines.Add($"花が咲く：{d.bloomDuration:0.#}秒・半径 {d.bloomRadius:0.#}・{d.bloomDamageRate * 100f:0}%");
        if (d.armorShred > 0f) lines.Add($"鎧を削る：{d.armorShred * 100f:0}%（砕くと ×{d.shatterBonus:0.#}）");
        if (d.stunOnHit > 0f) lines.Add($"当たると止める：{d.stunOnHit:0.#}秒");
        if (d.releaseShockwave > 0f) lines.Add($"離すと衝撃波：{d.releaseShockwave:0.#}");
        if (d.fissureSeconds > 0f) lines.Add($"地割れ：{d.fissureSeconds:0.#}秒・半径 {d.fissureRadius:0.#}・{d.fissureDamageRate * 100f:0}%");
        if (d.spinRounds > 0) lines.Add($"回転：{d.spinRounds}回" + (d.spinPull > 0f ? $"・引き寄せ {d.spinPull:0.#}" : ""));
        if (d.blockStackBonus > 0f) lines.Add($"防ぐたびに強くなる：+{d.blockStackBonus * 100f:0}%");
        if (d.spinGuardSeconds > 0f) lines.Add($"回転の守り：{d.spinGuardSeconds:0.#}秒");
        if (d.fuseSeconds > 0f) lines.Add($"導火線：{d.fuseSeconds:0.#}秒・半径 {d.fuseRadius:0.#}");
        if (d.releaseVolley > 0) lines.Add($"離すと一斉射：{d.releaseVolley}発");
        if (d.bannerSeconds > 0f) lines.Add($"旗：{d.bannerSeconds:0.#}秒・半径 {d.bannerRadius:0.#}・×{d.bannerPower:0.##}");
        if (d.pullDistance > 0f) lines.Add($"引き寄せ：{d.pullDistance:0.#}");
        if (d.bigShotEvery > 0) lines.Add($"{d.bigShotEvery}本に1本が大きな弾：×{d.bigShotPower:0.#}" + (d.bigShotPierce ? "・貫く" : ""));
        if (d.distancePowerMax > 1f) lines.Add($"遠い敵ほど強い：射程いっぱいで×{d.distancePowerMax:0.#}");
        if (d.smallTargetBonus > 1f) lines.Add($"小さい敵に×{d.smallTargetBonus:0.#}（最大HP {d.smallTargetHpMax:0}以下）");
        if (d.spreadCount > 1) lines.Add($"扇にばらまく：{d.spreadCount}発");
        if (d.hitboxGrowScale > 1f) lines.Add($"当てた敵の当たり判定が大きくなる：×{d.hitboxGrowScale:0.#}・{d.hitboxGrowSeconds:0.#}秒");
        if (d.allAroundStrike) lines.Add("一振りで周り全方位に当たる");
        if (d.backstabBonus > 1f) lines.Add($"背後（画面の上側）から当てると×{d.backstabBonus:0.#}");
        if (d.alwaysPierce) lines.Add("弾がいつも敵を貫く");
        if (d.mirrorTwin) lines.Add("公転の反対側に分身がもう1本");
        if (d.preferDamagedBullets) lines.Add("削り残した弾を先に狙う");
        if (d.boomerangFlight) lines.Add("手元へ戻る" + (d.returnPower != 1f ? $"（帰りは×{d.returnPower:0.#}）" : ""));
        if (d.placeGuardSeconds > 0f) lines.Add($"回る守りを置く：{d.placeGuardSeconds:0.#}秒" + (d.placeGuardReflect ? "・弾を敵へ返す" : ""));
        if (d.missPlaceSeconds > 0f) lines.Add($"外れた弾が結晶の柱に：{d.missPlaceSeconds:0.#}秒");
        if (d.impactShockRadius > 0f) lines.Add($"着弾で衝撃波：半径 {d.impactShockRadius:0.#}・{d.impactShockRate * 100f:0}%");
        if (d.lastBurstCrit) lines.Add("連射の最後は必ず会心");
        if (d.burstGuardRadius > 0f) lines.Add($"敵の弾に触れると破裂：半径 {d.burstGuardRadius:0.#}");
        if (d.armorPowerRate > 0f) lines.Add($"敵の防御力1につき+{d.armorPowerRate * 100f:0}%");
        if (d.floatingOrb) lines.Add("宝珠が漂って弾を消す（尽きると戻って満たす）");
        if (d.resonanceRate > 0f) lines.Add($"印の付いた敵（{d.resonanceMarks}体まで）へ共鳴：{d.resonanceRate * 100f:0}%");
        if (d.altProjectileSprite != null) lines.Add("赤と青を交互に（両方付くと弾ける）");
        if (d.stoppedTargetBonus > 1f) lines.Add($"動けない敵に×{d.stoppedTargetBonus:0.#}");
        if (d.countPowerPerHit > 0f) lines.Add($"当てた数だけ次が強い：+{d.countPowerPerHit * 100f:0}%/体（上限+{d.countPowerMax * 100f:0}%）");
        if (d.comboBonus > 0f) lines.Add($"他の近接が直前に当てた敵に+{d.comboBonus * 100f:0}%（連携）");
        if (d.growHits > 0) lines.Add($"他の武器が{d.growHits}回当てると大結晶弾（×{d.growPower:0.#}）");
        if (d.laneGuardSeconds > 0f) lines.Add($"光の帯を敷く：{d.laneGuardSeconds:0.#}秒・長さ {d.laneGuardLength:0.#}");
        if (d.splitGuardCount > 0) lines.Add($"敵の弾に当たると{d.splitGuardCount}つの片に砕けて散る");
        if (d.attackDelaySeconds > 0f) lines.Add($"当てた敵の次の攻撃を{d.attackDelaySeconds:0.#}秒遅らせる");
        if (d.loneTargetBonus > 1f) lines.Add($"周りに敵がいない1体に×{d.loneTargetBonus:0.#}（一騎打ち）");
        if (d.pincerShot) lines.Add("敵の背後からも刃が出る（挟撃。背後の刃は守りを無視）");
        if (d.stickySeconds > 0f) lines.Add($"札が貼り付き{d.stickySeconds:0.#}秒後に爆ぜる（倒れたら隣へ）");
        if (d.orbitBoostPerHit > 0f) lines.Add($"当てるたびに全武器の公転が速く：+{d.orbitBoostPerHit * 100f:0}%（上限+{d.orbitBoostMax * 100f:0}%）");
        if (d.chainWall) lines.Add("一番近い敵との間に鎖を張って弾を削る（切れると張り直し）");
        if (d.bleedPerHit > 0f) lines.Add($"出血を重ねる（3つまで。守り無視で毎秒{d.bleedPerHit * 100f:0}%）");
        if (d.ringGuardCount > 0) lines.Add($"{d.ringGuardCount}つの環が周りを回って弾を削る");
        if (d.spinGuardPooled) lines.Add("回る環は防ぐ力の総量が尽きるまで（尽きると叩きつけ）");
        if (d.hookPullRadius > 0f) lines.Add($"近くの弾を鉤へ引き寄せる：半径 {d.hookPullRadius:0.#}");
        if (d.miasmaSeconds > 0f) lines.Add($"瘴気の雲：{d.miasmaSeconds:0.#}秒・毎秒 最大HPの{d.miasmaRate * 100f:0.#}%");
        if (d.curseMoveRate > 0f) lines.Add($"呪いの棘：動いた分だけ削る（{d.curseSeconds:0.#}秒）");
        if (d.bloodCostPerBulletHp > 0f) lines.Add("消した弾のHPに比例してHPを払う（0.5〜3%）");
        if (d.finisherPower > 1f) lines.Add($"最後の1発が×{d.finisherPower:0.#}");
        if (d.attackDownRate > 0f) lines.Add($"当てた敵の攻撃力を{d.attackDownRate * 100f:0}%下げる（{d.attackDownSeconds:0.#}秒）");
        if (d.barrierPooled) lines.Add("壁はHPが尽きるまで残る（絵が3段階）");
        if (d.enemyAttackPowerRate > 0f) lines.Add($"敵の攻撃力1につき+{d.enemyAttackPowerRate * 100f:0}%");
        if (d.fullHpPower > 0f) lines.Add($"自分のHPが満タンで×{d.fullHpPower:0.#}、減るほど弱る（0で×{d.lowHpPower:0.#}）");
        if (d.bloodCostOnHit) lines.Add("HPの払いは当てた時だけ");
        if (d.oathShieldMax > 0f) lines.Add($"消した弾のHP分のシールド（上限 一撃×{d.oathShieldMax:0.#}）");
        // ★ 2026-11-09 9章
        if (d.strongHoming > 0f) lines.Add("しっかり曲がって敵を追い、追いながら速くなる");
        if (d.sizePowerRate > 0f) lines.Add($"大きい敵ほど威力が上がる（大きさ1段階ごとに+{d.sizePowerRate * 100f:0}%）");
        if (d.crackAnySize && d.crackHits > 0) lines.Add($"同じ敵に{d.crackHits}回で殻が割れ、全部の武器のダメージ×1.5（大きい敵ほど長く）");
        if (d.skyBoltRadius > 0f) lines.Add($"敵が一番固まっている所へ{d.skyBoltDelay:0.#}秒後に落雷（半径{d.skyBoltRadius:0.#}）");
        if (d.hpRatioHits > 0) lines.Add($"相手の残りHPが多いほど振る回数が多い（満タン{d.hpRatioHits}回・瀕死1回）");
        // ★ 2026-11-09 10章
        if (d.fragmentCount > 0) lines.Add($"当たると破片{d.fragmentCount}個に割れて周りに散る（破片 一撃×{d.fragmentRate:0.#}）");
        if (d.trailSeconds > 0f) lines.Add($"通った道に尾が{d.trailSeconds:0.#}秒残り、触れた敵を削る");
        if (d.fallFromAbove) lines.Add("狙った敵の頭上から落ちる（守りの弾に触れない）");
        if (d.moonCycleSeconds > 0f) lines.Add($"守りの倍率が{d.moonCycleSeconds:0}秒で満ち欠け（新月{d.moonMinMultiplier:0.#}〜満月{d.blockMultiplier:0.#}）");
        if (d.afterimageSeconds > 0f) lines.Add($"刃の残像が{d.afterimageSeconds:0.#}秒残り、触れた敵にもう一度当たる");
        if (d.twinOrbitGuard) lines.Add($"珠2つが内と外の軌道で回って弾を削る（各 一撃×{d.blockMultiplier:0.#}）");
        if (d.grindOrbitRadius > 0f) lines.Add($"敵の周りを{d.grindSeconds:0.#}秒回って当たり続け、倒れると近くの敵へ移る");
        if (d.placeGuardTrap) lines.Add("環の間に入った弾は進めず削られ続ける");
        if (d.laneFlow) lines.Add("流れの上の弾は環へ流されて削られ、敵は遅くなる");
        if (d.talismanReflect) lines.Add("削り切った弾を血の弾にして撃ち返す（敵の守りを抜ける）");
        if (d.percentMaxHpDamage > 0f) lines.Add($"当てた敵の最大HPの{d.percentMaxHpDamage * 100f:0.#}%も削る（大きい敵は1/3）");
        // ★ 2026-11-09 11章
        if (d.twinTargetShot) lines.Add($"近い敵2体を同時に狙って1本ずつ（各 一撃×{d.twinTargetRate:0.#}）");
        if (d.wideShotScale > 1f) lines.Add("横に広い弾（並んだ弾をまとめて消す）");
        if (d.unyielding) lines.Add("HPが0になった時、1ステージに1回だけHP3割で立ち上がる");
        if (d.killGrowthPer > 0) lines.Add($"ステージで倒れた敵{d.killGrowthPer}体ごとに威力+1割（上限+{d.killGrowthMax * 100f:0}%）");
        if (d.soulLinkSeconds > 0f) lines.Add($"斬った2体を鎖で繋ぎ、受けたダメージの{d.soulLinkRate * 100f:0}%を分け合う（{d.soulLinkSeconds:0.#}秒）");
        if (d.targetStrongest) lines.Add($"攻撃力が一番高い敵を優先して狙い、その敵に+{d.strongestBonus * 100f:0}%");
        if (d.orbitLapGuard) lines.Add($"輪が自分の周りを1周して戻り、円周上の弾を削る（一撃×{d.blockMultiplier:0.#}）");
        if (d.silenceSeconds > 0f) lines.Add($"消した弾を撃った敵は{d.silenceSeconds:0.#}秒、次を撃てない");
        if (d.executeByOwnHp) lines.Add("当てた敵の残りHPが自分の残りHPより少なければ倒す（大きい敵は残りHPの1割）");
        if (d.payShortfall) lines.Add("防ぐ力で足りない分をHPで払って必ず消す（弾HP100につき1%）");
        // ★ 2026-11-09 12章
        if (d.windJumps > 0) lines.Add($"貫いた敵から次の敵へ風に乗って跳ぶ（最大{d.windJumps}体・威力そのまま）");
        if (d.barrierBreakRate > 0f) lines.Add("壁が削り切られると砕けて周りの敵にダメージ");
        if (d.starfallAll) lines.Add("射程内の敵全員に一度に星の光が降る");
        if (d.shadowSinkSeconds > 0f) lines.Add($"触れた弾を影に沈めて{d.shadowSinkSeconds:0.#}秒削る（3発まで。削り切れなければ戻る）");
        if (d.bloodMarkSeconds > 0f) lines.Add($"当てた敵に血の印：血の武器からのダメージ+{d.bloodMarkRate * 100f:0}%（{d.bloodMarkSeconds:0.#}秒）");
        if (d.hpRatioTempo) lines.Add("自分のHPが多いほど速く軽く、減るほど遅く重い");
        if (d.blockToPower) lines.Add("払った弾のHPの分だけ次の一振りが重くなる");
        if (d.pierceBehind > 0f) lines.Add($"後ろまで貫く：{d.pierceBehind:0.#}");
        if (d.steamBurstRadius > 0f) lines.Add($"蒸気の爆発：半径 {d.steamBurstRadius:0.#}");
        if (d.rampPerHit > 0f) lines.Add($"当てるほど強く：+{d.rampPerHit * 100f:0}%");
        if (d.grindSeconds > 0f) lines.Add($"削り続ける：{d.grindSeconds:0.#}秒");
        if (lines.Count == 0) HomeKit.Paragraph(content, "この武器だけの仕組みは無い（説明の通り）", 22f, HomeKit.Sub);
        foreach (string l in lines) HomeKit.Paragraph(content, "・" + l, 22f, HomeKit.Ink);
    }

    static string TargetName(TargetPriority p)
    {
        switch (p)
        {
            case TargetPriority.Farthest: return "射程でいちばん遠い敵";
            case TargetPriority.MostHP: return "HPがいちばん多い敵";
            case TargetPriority.LeastHP: return "HPが少ない敵にとどめ";
            case TargetPriority.HighestThreat: return "脅威がいちばん高い敵";
            case TargetPriority.NearPlayer: return "自分に近い敵";
            case TargetPriority.RangedFirst: return "弓・投げる敵を先に";
            default: return "武器にいちばん近い敵";
        }
    }

    // ━━━ スキル ━━━
    void BasicSkill(SkillInventoryItem s, bool isMax)
    {
        SkillData d = s.skillData;
        SkillLevelData cur = d.GetLevelData(s.level), next = d.GetLevelData(Mathf.Min(5, s.level + 1));
        float p = HomeKinds.SkillPower(d, s.level), pN = HomeKinds.SkillPower(d, s.level + 1);
        if (p > 0f) HomeKit.KV(content, "理論火力（今の攻撃力で）", V($"{p:0}", $"{pN:0}", pN > p + 0.01f, isMax));
        string heal = HomeKinds.SkillHealText(cur), healN = HomeKinds.SkillHealText(next);
        if (heal != "") HomeKit.KV(content, "回復", V(heal, healN, next.baseHeal > cur.baseHeal || next.hpReferenceRate > cur.hpReferenceRate, isMax));
        int cost = SkillEngravings.CostOf(s);
        HomeKit.KV(content, "コスト（装備の枠）", cost < d.skillCost ? $"{cost}　<size=75%><color=#{HomeKit.Hex(HomeKit.Good)}>（元 {d.skillCost}。突破で下がった）</color></size>" : $"{d.skillCost}");
        // ★ 2026-11-13 紋（型）
        SkillEngraveType main = SkillEngravings.At(s, SkillEngravings.MainSlot);
        HomeKit.KV(content, "紋（型）", main != SkillEngraveType.None ? SkillEngravings.Label(main)
            : SkillEngravings.IsOpen(s, SkillEngravings.MainSlot) ? "空いている"
            : $"<color=#{HomeKit.Hex(HomeKit.Sub)}><alpha=#99>{SkillEngravings.Name(SkillEngravings.PredictMain(s))}（突破{SkillEngravings.OpenLevel(SkillEngravings.MainSlot) - 1}で付く）</color>");
        SkillEngraveType util = SkillEngravings.At(s, SkillEngravings.UtilSlot);
        if (util != SkillEngraveType.None) HomeKit.KV(content, "紋（便利）", SkillEngravings.Label(util));
        string use = HomeKinds.SkillUse(d);
        if (use != "常時")
        {
            HomeKit.KV(content, "MP", V($"{cur.mpCost}", $"{next.mpCost}", next.mpCost < cur.mpCost, isMax));
            HomeKit.KV(content, "CT（間隔）", V($"{cur.cooldown:0.#}秒", $"{next.cooldown:0.#}秒", next.cooldown < cur.cooldown, isMax));
        }
        HomeKit.KV(content, "使い方", use);
        HomeKit.KV(content, "範囲 ／ 持続", V($"×{cur.rangeMultiplier:0.##} ／ ×{cur.durationMultiplier:0.##}", $"×{next.rangeMultiplier:0.##} ／ ×{next.durationMultiplier:0.##}", next.rangeMultiplier > cur.rangeMultiplier || next.durationMultiplier > cur.durationMultiplier, isMax));
    }

    void DetailSkill(SkillInventoryItem s, bool isMax)
    {
        SkillData d = s.skillData;
        SkillLevelData cur = d.GetLevelData(s.level), next = d.GetLevelData(Mathf.Min(5, s.level + 1));
        switch (detailTab)
        {
            case 0:
                HomeKit.KV(content, "ダメージ", V(DamageText(cur), DamageText(next), next.baseDamage > cur.baseDamage || next.attackReferenceRate > cur.attackReferenceRate, isMax));
                HomeKit.KV(content, "回復", V(HomeKinds.SkillHealText(cur) == "" ? "―" : HomeKinds.SkillHealText(cur), HomeKinds.SkillHealText(next) == "" ? "―" : HomeKinds.SkillHealText(next), next.baseHeal > cur.baseHeal, isMax));
                HomeKit.KV(content, "範囲", V($"×{cur.rangeMultiplier:0.##}", $"×{next.rangeMultiplier:0.##}", next.rangeMultiplier > cur.rangeMultiplier, isMax));
                HomeKit.KV(content, "持続", V($"×{cur.durationMultiplier:0.##}", $"×{next.durationMultiplier:0.##}", next.durationMultiplier > cur.durationMultiplier, isMax));
                HomeKit.KV(content, "MP", V($"{cur.mpCost}", $"{next.mpCost}", next.mpCost < cur.mpCost, isMax));
                HomeKit.KV(content, "CT", V($"{cur.cooldown:0.#}秒", $"{next.cooldown:0.#}秒", next.cooldown < cur.cooldown, isMax));
                HomeKit.KV(content, "効果の量（基準）", $"{d.effectValue:0.#}");
                HomeKit.KV(content, "かけらの値", $"{d.shopPrice}");
                break;
            case 1:
                {
                    int shown = 0;
                    for (int l = 1; l <= 5; l++)
                    {
                        SkillLevelData ld = d.GetLevelData(l);
                        if (ld == null || ld.unlockedEffects == null) continue;
                        foreach (SkillUniqueEffect e in ld.unlockedEffects)
                        {
                            if (e == null) continue;
                            bool have = l <= s.level;
                            string tag = have ? "" : l == s.level + 1 ? "（次の突破で）" : $"（{LevelCaps.BreakLabel(l)}で）";
                            HomeKit.KV(content, LevelCaps.BreakLabel(l), $"<color=#{HomeKit.Hex(have ? HomeKit.Ink : HomeKit.Sub)}>{SkillEffectLabel(e.effectType, e.effectValue)}{tag}</color>");
                            shown++;
                        }
                    }
                    if (shown == 0) HomeKit.Paragraph(content, "突破で付く効果は無い", 22f, HomeKit.Sub);
                }
                break;
            case 2:
                // ★ 2026-11-13 紋（限界突破で枠が開く）
                for (int i = 0; i < SkillEngravings.Slots; i++)
                {
                    SkillEngraveType e = SkillEngravings.At(s, i);
                    string val;
                    if (!SkillEngravings.IsOpen(s, i))
                        val = i == SkillEngravings.MainSlot ? $"<color=#{HomeKit.Hex(HomeKit.Sub)}><alpha=#99>{SkillEngravings.Name(SkillEngravings.PredictMain(s))}（突破{SkillEngravings.OpenLevel(i) - 1}で付く）</color>"
                                                            : $"<color=#{HomeKit.Hex(HomeKit.Sub)}>突破{SkillEngravings.OpenLevel(i) - 1}で開く</color>";
                    else val = e == SkillEngraveType.None ? "空いている" : SkillEngravings.Label(e);
                    HomeKit.KV(content, SkillEngravings.SlotCaption(i), val);
                }
                foreach (SkillEngravings.Resonance r in SkillEngravings.ActiveResonances(s)) HomeKit.KV(content, "共鳴", $"「{r.name}」{r.desc}");
                HomeKit.KV(content, "コスト", $"{SkillEngravings.CostOf(s)}（元 {d.skillCost}。突破 1 回ごとに −1、下限 6 割）");
                HomeKit.Paragraph(content, $"持っているカケラ {SkillEngravings.TotalFragments}。付け替えは強化タブの「紋」で", 20f, HomeKit.Sub);
                break;
            default:
                HomeKit.Paragraph(content, d.description, 22f, HomeKit.Ink);
                foreach (SkillUniqueEffect e in d.GetAllEffects(s.level)) if (e != null) HomeKit.Paragraph(content, "・" + SkillEffectLabel(e.effectType, e.effectValue), 22f, HomeKit.Ink);
                break;
        }
    }

    static string DamageText(SkillLevelData lv)
    {
        if (lv == null || (lv.baseDamage <= 0f && lv.attackReferenceRate <= 0f)) return "―";
        if (lv.attackReferenceRate <= 0f) return $"{lv.baseDamage:0.#}";
        if (lv.baseDamage <= 0f) return $"攻×{lv.attackReferenceRate * 100f:0}%";
        return $"{lv.baseDamage:0.#}+攻×{lv.attackReferenceRate * 100f:0}%";
    }

    public static string SkillEffectLabel(SkillEffectType type, float value)
    {
        switch (type)
        {
            case SkillEffectType.DurationUp: return $"持続+{value:0.#}秒";
            case SkillEffectType.DebuffDurationUp: return $"デバフ+{value:0.#}秒";
            case SkillEffectType.AreaDurationUp: return $"エリア+{value:0.#}秒";
            case SkillEffectType.ExtraProjectile: return $"発射+{(int)value}";
            case SkillEffectType.SplashRadius: return $"範囲+{value:0.#}";
            case SkillEffectType.ChainCount: return $"連鎖+{(int)value}";
            case SkillEffectType.SlowOnHit: return $"スロウ{value * 100f:0}%";
            case SkillEffectType.DefDownOnHit: return $"防御down{value * 100f:0}%";
            case SkillEffectType.HealBonus: return $"回復+{value:0}";
            case SkillEffectType.MPCostDown: return $"MP-{value * 100f:0}%";
            case SkillEffectType.CooldownDown: return $"CT-{value * 100f:0}%";
            case SkillEffectType.DoubleCast: return $"2回発動{value * 100f:0}%";
            case SkillEffectType.Piercing: return "貫通";
            default: return $"+{value:0.#}";
        }
    }

    // ━━━ アクセサリ ━━━
    void BasicAccessory(AccessoryInventoryItem a, bool isMax)
    {
        AccessoryData d = a.accessoryData;
        AccessoryLevelData cur = d.GetLevelData(a.level), next = d.GetLevelData(Mathf.Min(5, a.level + 1));
        if (cur.hpBonus > 0f || next.hpBonus > 0f) HomeKit.KV(content, "最大HP", V($"+{cur.hpBonus:0}", $"+{next.hpBonus:0}", next.hpBonus > cur.hpBonus, isMax));
        if (cur.attackBonus > 0f || next.attackBonus > 0f) HomeKit.KV(content, "攻撃力", V($"+{cur.attackBonus:0}", $"+{next.attackBonus:0}", next.attackBonus > cur.attackBonus, isMax));
        if (cur.defenseBonus > 0f || next.defenseBonus > 0f) HomeKit.KV(content, "防御力", V($"+{cur.defenseBonus:0}", $"+{next.defenseBonus:0}", next.defenseBonus > cur.defenseBonus, isMax));
        Dictionary<AccessoryEffectType, float> now = Sum(d, a.level), nxt = Sum(d, Mathf.Min(5, a.level + 1));
        int n = 0;
        foreach (var kv in now)
        {
            if (n++ >= 4) break;
            float nv = nxt.TryGetValue(kv.Key, out float x) ? x : kv.Value;
            HomeKit.KV(content, HomeKinds.AccessoryEffectName(kv.Key), V(HomeKinds.AccessoryEffectValue(kv.Key, kv.Value), HomeKinds.AccessoryEffectValue(kv.Key, nv), nv > kv.Value, isMax));
        }
        HomeKit.KV(content, "突破で開く効果", $"{HomeKinds.AccessoryOpenStages(d, a.level)} / {HomeKinds.AccessoryTotalStages(d)}");
    }

    static Dictionary<AccessoryEffectType, float> Sum(AccessoryData d, int level)
    {
        Dictionary<AccessoryEffectType, float> r = new Dictionary<AccessoryEffectType, float>();
        foreach (AccessoryUniqueEffect e in d.GetAllEffects(level))
            if (e != null) r[e.effectType] = (r.TryGetValue(e.effectType, out float v) ? v : 0f) + e.effectValue;
        return r;
    }

    void DetailAccessory(AccessoryInventoryItem a, bool isMax)
    {
        AccessoryData d = a.accessoryData;
        if (detailTab == 0)
        {
            Dictionary<AccessoryEffectType, float> now = Sum(d, a.level), nxt = Sum(d, Mathf.Min(5, a.level + 1));
            HashSet<AccessoryEffectType> keys = new HashSet<AccessoryEffectType>(now.Keys); foreach (var k in nxt.Keys) keys.Add(k);
            if (keys.Count == 0) HomeKit.Paragraph(content, "特別な効き目は無い", 22f, HomeKit.Sub);
            foreach (AccessoryEffectType t in keys)
            {
                float v = now.TryGetValue(t, out float x) ? x : 0f, nv = nxt.TryGetValue(t, out float y) ? y : v;
                HomeKit.KV(content, HomeKinds.AccessoryEffectName(t), V(v > 0f ? HomeKinds.AccessoryEffectValue(t, v) : "―", HomeKinds.AccessoryEffectValue(t, nv), nv > v, isMax));
            }
        }
        else
        {
            for (int l = 1; l <= 5; l++)
            {
                AccessoryLevelData ld = d.GetLevelData(l);
                if (ld == null) continue;
                List<string> parts = new List<string>();
                if (ld.hpBonus > 0f) parts.Add($"HP+{ld.hpBonus:0}");
                if (ld.attackBonus > 0f) parts.Add($"攻撃+{ld.attackBonus:0}");
                if (ld.defenseBonus > 0f) parts.Add($"防御+{ld.defenseBonus:0}");
                if (ld.unlockedEffects != null) foreach (AccessoryUniqueEffect e in ld.unlockedEffects) if (e != null) parts.Add($"{HomeKinds.AccessoryEffectName(e.effectType)} {HomeKinds.AccessoryEffectValue(e.effectType, e.effectValue)}");
                bool have = l <= a.level;
                string text = parts.Count > 0 ? string.Join("　", parts) : "―";
                if (!string.IsNullOrEmpty(ld.levelDescription)) text += $"　{ld.levelDescription}";
                HomeKit.KV(content, LevelCaps.BreakLabel(l) + (l == a.level + 1 ? "（次）" : ""), $"<color=#{HomeKit.Hex(have ? HomeKit.Ink : HomeKit.Sub)}>{text}</color>");
            }
        }
    }
}
