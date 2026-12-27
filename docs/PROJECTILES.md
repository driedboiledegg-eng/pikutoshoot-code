# 遠距離武器の弾の絵

**2026-12-26 島の村人（0・1 章のコードで描く敵）の矢・手斧・石は、弾の絵を使わずコードで描く（`CodeShot.cs`）。** 敵の体と同じ細かさのドット・暗い 1 ドットの縁・赤は 1 か所だけ・光の粒なし。ほかの敵の弾と自機の弾は、下の絵のまま。

**2026-11-13 確認：12章までの作り直し（`docs/WEAPON_ART_PLAN.md`）で、弾を撃つ全部の武器に弾の絵が付いた。** 下の「弾が合っていない武器」の表は作り直し前（2026-11-02）の記録で、今は当てはまらない（残しておく）。

## 今の仕組み（2026-11-13）
- 弾の絵は `WeaponData.projectileSprite`（大きさは `projectileSpriteScale`）。`RangedWeapon` が撃つ時にプレハブ（ほとんどは練習の弓の矢 `test_Bullet/Arrow.prefab`）の絵を差し替え、**当たり判定（BoxCollider2D）も絵の大きさ×0.9 に合わせる**（2026-11-13。それまでは矢の 0.3×1 のままで、石は見た目より長く、大きな玉は細く当たっていた）
- 絵の置き場：`Assets/assets/weapons/v2/<シート名>_bullet_<名前>.png`（59枚。大きさは `Tools/cut_weapon_sheets.py` の bS/bM/bL/bT）。一覧は `Tools/cut_weapon_sheets.py --contact`
- 1〜4章：アセット（`Assets/Resources/WeaponData/Chapter1〜4`）に直接付いている。5〜12章：`Assets/Editor/ChapterNSetupMenu.cs` の `Art(w, bullet: ...)` で付く（アセットは git に入れない）
- 投げる武器（手斧・投げ槍・投げ槌など）は待機の絵そのものが弾（`projectileSprite` に idle の絵）。大槍（潮見の槍）・重い矢（血盟の聖弓）は `bigShotSprite`。錬金投射器の赤青は `altProjectileSprite`
- 弾を撃たない遠距離（帯・壁・岩・環・衛星の珠・星降らし）は `placedSprites` / `partSprites` を使い、弾の絵は無い
- 矢のままの武器（粗末な弓・見習いの杖・星穿ちの長弓・梢の短弓・鉤縄銃・長銃・雷撃コイル・大放電）は粗末な弓を除いて全部やめた武器（`RetiredContent`）。粗末な弓は矢でよい
- 新しい遠距離武器を作ったら：シートに弾の升を入れ、`Art(w, bullet:)` で付け、この一覧（下の「弾の絵の一覧」）に足す

## 弾の絵の一覧（2026-11-13。シート名_bullet_名前）
1章：beast_tamer_book·leaf_orb、hunting_bow·arrow、sling·stone（投石紐・投石器で共用）、tide_spear·great
2章：branch_staff·heavy_orb、flower_warden_grimoire·seed、forest_grimoire·orb、jade_ring·bolt（浮遊宝珠も使う）、leaf_bow·light_arrow、sapling_staff·seed
3章：intercept_crossbow·bolt、iron_crossbow·bolt、ore_staff·shard
4章：alchemy_launcher·red/blue、frost_crystal_machinegun·ice、gem_gun·gem、intercept_cannon·shell、mechanical_crossbow·bolt、steam_harpoon_gun·harpoon
5章：academy_fire_staff·fire、academy_grimoire·star、crystal_staff·crystal、guardian_crystal·crystal/splinter
6章：guard_crossbow·bolt、mercenary_crossbow·bolt、shadow_talismans·talisman、shadow_twin_blades·blade、thousand_spears·javelin
7章：beast_bone_bow·arrow、blood_sand_prayer_beads·bead（8章の血脈の数珠も使う）、miasma_cursed_orb·orb、poison_blowgun·dart、sand_splitter_greatbow·arrow、barbed_hook_rope·hook
8章：gravel_bow·pebble、prayer_stone_staff·light、rock_breaker_sling_staff·boulder、blood_prayer_holy_spear·attack
9章：great_eagle_feather_arrow_bow·arrow、thunder_stag_antler_staff·orb/bolt
10章：blood_star_talisman·talisman/reflected、comet_staff·comet、meteor_grimoire·meteor、moon_ring_shield·full/half/new、satellite_orbs·orb_inner/outer（部品）、stardust_pebble·pebble/fragment、saturn_blood_ring·attack
11章：rotten_hero_bow·arrow、sage_blood_codex·page、soul_fire_grimoire·fire、war_soul_banner·wave
12章：blood_pact_holy_bow·arrow/heavy、blood_pact_scripture·orb、sky_wind_spear·idle（投げる）

---
以下は 2026-11-02 の記録（作り直し前）。


**12章までの武器を作り終えてから、まとめて作る**（2026-11-02 決定）。それまでは今の弾のまま。
作る時は、この一覧に各章の武器を足し、弾の絵を1枚のシートにまとめて生成（`Tools/generate_art.py`）→ 切り出し → 弾の Prefab（`Assets/Prefab/Projectile/Projectile_<名前>.prefab`）を作って、武器の `projectilePrefab` に付ける。

## 今の仕組み
- 遠距離武器は `WeaponData.projectilePrefab` の弾を撃つ。空だと弾が見えず、その場で当たる（`RangedWeapon.DirectHit`）
- ほとんどの武器は、ひな形（練習の弓）から写したので **矢（`test_Bullet/Arrow.prefab`）** を撃っている
- 投げる武器（鍬・門番の槍・熊手）は、武器の絵そのものを弾にしている（`WeaponPersonalityMenu.MakeThrown`）。石も専用の弾
- 時限で爆発する武器（発破筒・霜の機雷）は、`fuseSprite` の絵が飛ぶので弾の Prefab は使わない

## 弾が合っていない武器（1〜4章。5章からは作った時に足す）
| 章 | 武器 | 今の弾 | 合う弾（案） |
|---|---|---|---|
| 2 | 見習いの杖・若木の杖・宿木の杖 | 矢 | 魔法の光の玉（杖ごとに色を変える：白・若葉・やどりぎの緑） |
| 2 | 咲き種の魔導書 | 矢 | 光る種 |
| 2 | 翠の魔導書 | 矢 | 翠の魔法の玉 |
| 3 | 石弓 | 矢 | 太く短い石弓の矢（ボルト） |
| 4 | 鉤縄銃 | 矢 | 縄の付いた三つ又の鉤 |
| 4 | 長銃 | 矢 | 細長い弾丸（光の筋） |
| 4 | 衝角砲 | 矢 | 先が平らな衝角の砲弾 |
| 4 | 雷撃コイル | 矢 | 青い雷の玉 |
| 4 | 大放電 | 矢 | 大きな青い雷の玉 |
| 4 | 歯車弾 | なし（見えない） | 回る歯車 |
| 4 | ゼンマイ兵 | なし（見えない） | 武器の絵そのもの（投げる。絵は今あるので、すぐできる） |
| 5 | 炎の杖・氷の杖・業火の杖 | 矢 | 炎の玉・氷の玉 |
| 5 | 巡星・星詠みの魔導書 | 矢 | 星の玉 |
| 5 | 聖者の錫杖 | 矢 | 鈴の音の波 |
| 5 | 光線の杖（敵） | 光の弾（LaserBolt） | そのままでよい |
| 6 | 金貨袋・隠し短剣・捕縛の鎖・影の短剣・断罪の鎖枷 | 武器の絵そのもの（投げる） | そのままでよい |
| 7 | 剛弓 | 矢 | 太い矢（そのままでもよい） |
| 7 | 毒の吹き矢 | 矢 | 小さな緑の矢 |
| 7 | 投石紐 | 武器の絵（紐ごと） | 石だけ |
| 8 | 不寝番の投槍・砂嵐の戦輪 | 武器の絵そのもの（投げる） | そのままでよい |
| 9 | 嵐鷲の風切り羽 | 矢 | 羽の矢 |
| 10 | 血唱の魔導書・蒼海の三叉槍 | 矢 | 血の玉・血の波 |
| 10 | 彗星の尾槍・横倒しの氷環・衛星の双珠 | 武器の絵そのもの（投げる） | そのままでよい |
| 11 | 宰相の王笏 | 矢 | 紫の魔力の玉（魂を吸う） |
| 11 | 英傑の葉弓 | 矢 | 葉の矢（光る） |
| 12 | （封印の精霊剣は近接なので弾は無い） | — | — |

- ★ 2026-12-08 1章：粗末な弓の矢（石の矢じりの手作り）・狩猟弓の矢（太め・赤い糸）・獣使いの手引書の弾（鴉の黒い羽根）を作り直した
- 弓（粗末な弓・葉の弓・梢の短弓・星穿ちの長弓・曙光の王弓・世界樹の弓）は矢のままでよい。弓ごとに矢の色を変えるかは、まとめて作る時に決める
- テスト用・Prototype の武器、敵専用の古い武器（EnemyStaff・EnemyTalisman）は対象外
