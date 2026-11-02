"""章の素材（5章〜）をまとめて取り込む（2026-11-02）。章ごとの設定は下の CONFIG に書く。

  python3 Tools/import_chapter.py 5            # 5章を全部（地面・地上物・武器・アイコン・置物・敵・立ち絵・ステージの絵・地図）
  python3 Tools/import_chapter.py 5 --only enemies   # 一部だけ（ground / objects / sheets / enemies / portraits / stages / map）
  python3 Tools/import_chapter.py 5 --check    # 切る数だけ確かめる

やること（4章で手で行った手順をそのまま自動にした）：
  1. ground/chN_<地面>_sheet.png を上・中・下の段に切って L2〜L4 に、_l1.png は make_l1.py で16枚に
  2. objects/chN_<地面>_objects.png を1つずつ切って objects_<地面>/cN_<地面>_<名前>_00.png に
  3. chN/weapons/sheet_a.png・skills/sheet_a.png・special_objects.png を1つずつ切って、weapons/cN_*・skills/icons_chN・effects/chN・accessories に
  4. enemy_parts/<名前>_sheet.png から Tools/enemy_parts/<名前>.json を作り、build_enemy_parts.py で部品に。組み上げた高さが目標になるよう倍率を合わせる
  5. story/<名前>_portrait.png → story/portraits、stages/chN_*.png → Resources/UI/Stages、ui/map_chN.png → Resources/UI/Maps（Continent_0N に付ける）
元の絵の名前が違う・数が合わない時は、ここの設定を直して、その部分だけ（--only）やり直す。
"""
import argparse
import json
import re
import shutil
import subprocess
import sys
import uuid
from pathlib import Path

ROOT = Path(__file__).resolve().parent.parent
TOOLS = ROOT / "Tools"
RAW = ROOT / "ArtSource" / "raw"
ASSETS = ROOT / "Assets" / "assets"
RES = ROOT / "Assets" / "Resources"
sys.path.insert(0, str(TOOLS))
import cut_chapter_art as cca   # noqa: E402
import build_assets as ba       # noqa: E402

# ─── 章ごとの設定 ───
# grounds  : 地面の名前 → 地上物の名前（プロンプトの 1〜7 の順）
# weapons  : 武器の名前（シートの上の段から左→右）。"<名前>*2" は離して描かれた2つを1つに
# skills   : スキルのアイコンのファイル名（SkillType と同じ）
# special  : 壊す置物・技の見た目・アクセサリ（最後の acc 個がアクセサリ）
# enemies  : (シートの名前, 組み上げた高さ, 腰の小物の名前) 人型。animals：(名前, 種類 bird/quad, 高さ)
# portraits: story/<名前>_portrait.png
# stages   : Resources/UI/Stages に入れるステージの絵（stages/chN_<名前>.png）
# map      : Resources/UI/Maps/<名前>.png（Continent_0N に付ける）
CONFIG = {
    5: dict(
        map="scholar_kingdom",
        grounds={
            "road": ["milestone", "wheat_stack", "signpost", "bridge_rail", "watchtower", "oak_tree", "broken_cart"],
            "town": ["tavern_sign", "hay_cart", "well", "barrels", "quest_board", "timber_house", "lantern_post"],
            "academy": ["bookshelf", "crystal_fountain", "podium", "telescope", "scholar_statue", "academy_tower", "rune_stone"],
            "capital": ["market_stall", "flower_cart", "lamp_post", "stone_fountain", "bench", "townhouse", "guard_post"],
            "castle": ["armor_stand", "candelabra", "portrait_frame", "throne_chair", "banner_pillar", "portcullis", "rose_vase"],
        },
        weapons=["fire_staff", "ice_staff", "beam_staff", "orbit_star_grimoire", "lance", "ringed_staff", "taunt_shield",
                 "barrier_grimoire", "gale_sword", "inferno_staff", "saint_staff", "immovable_shield", "commander_lance",
                 "star_reading_grimoire", "crimson_scythe"],
        skills=["Silence", "Dispel", "FreezingChant", "DoubleChant", "ChantChain", "ManaSpring", "ManaReflect",
                "SwordVolley", "GunVolley", "WaxingWaning"],
        special=["forbidden_shelf", "forbidden_shelf_broken", "winch", "winch_broken", "barrier_panel", "crescent_emblem",
                 "star_orbs", "sage_spectacles", "mana_crystal"], acc=2,
        enemies=[
            ("c5_soldier_sword", 30, "belt_pouch"), ("c5_soldier_spear", 30, "water_flask"), ("c5_soldier_shield", 30, "horn"),
            ("c5_soldier_bow", 30, "arrows"), ("c5_student_fire", 30, "chained_book"), ("c5_student_ice", 30, "frost_vial"),
            ("c5_researcher", 30, "compass"), ("c5_senior_student", 30, "orrery_charm"), ("c5_academy_guard", 28, "lantern"),
            ("c5_knight", 32, "shield_badge"), ("c5_adventurer_priest", 30, "prayer_book"), ("c5_adventurer_tank", 28, "bedroll"),
            ("c5_librarian", 30, "chained_tome"), ("c5_dispeller", 30, "salt_pouch"), ("c5_frost_mage", 30, "ice_pendant"),
            ("c5_chant_researcher", 30, "scroll_case"), ("c5_mana_researcher", 30, "mana_flask"), ("c5_reflect_researcher", 30, "hand_mirror"),
            ("c5_sword_pupil", 30, "practice_sword_charm"), ("c5_shooting_pupil", 30, "bolts"),
            ("c5_party_swordsman", 36, "guild_badge"), ("c5_party_mage", 36, "spectacles"), ("c5_party_priest", 36, "censer"),
            ("c5_party_tank", 34, "tankard"), ("c5_knight_commander", 38, "medal"),
            ("c5_moon_girl", 42, "moon_charm"), ("c5_moon_girl_broken", 42, "broken_moon_charm"),
        ],
        animals=[("c5_familiar_owl", "bird", 24)],
        portraits=["moon_girl", "knight_commander"],
        stages=["royal_road", "border_gate", "night_inn_town", "guild_arena", "capital_wall", "academy_gate", "library_tower",
                "training_ground", "capital_street", "castle_gate", "castle_corridor", "moon_tower"],
    ),
    6: dict(
        map="merchant_coast",
        grounds={
            "harbor": ["ship_bow", "crane", "crates", "lighthouse_lamp", "mooring_post", "barrels", "net_rack"],
            "market": ["fruit_stall", "fish_stall", "warehouse_door", "sacks", "scale", "tavern", "hand_cart"],
            "canal": ["stone_bridge", "gondola", "changer_booth", "street_lamp", "flower_box", "narrow_house", "mooring_post"],
            "backstreet": ["gallows", "shady_stall", "broken_cart", "trash_pile", "dim_lantern", "iron_door", "barrels"],
            "mansion": ["gold_fountain", "hedge", "treasure_chest", "gold_statue", "chandelier_base", "ledger_desk", "flower_vase"],
        },
        weapons=["twin_swords", "iaito", "magic_halberd", "parrying_buckler", "coin_bag", "hidden_dagger", "binding_chain", "long_spear",
                 "twin_conqueror_greatswords", "shadow_dagger", "chains_of_judgment", "spiral_spear"],
        skills=["HireMercenaries", "GoldenShield", "Jackpot", "ProofOfStrength", "ShadowStitch", "ExecutionOfJustice", "EliteFew", "LavishFeast"],
        special=["smuggling_crate", "smuggling_crate_broken", "vault_door", "vault_door_broken", "red_banner", "blue_banner", "black_banner", "white_banner",
                 "mercenary_medal", "hourglass", "key_ring", "mirror_pendant", "jeweled_necklace", "contract", "merchant_purse", "lucky_coin"], acc=8,
        fx_width={"vault_door": 64, "vault_door_broken": 64, "red_banner": 40, "blue_banner": 40, "black_banner": 40, "white_banner": 40},
        enemies=[
            ("c6_red_twinblade", 30, "coin_purse"), ("c6_red_gambler", 30, "dice"), ("c6_red_recruiter", 30, "contract_scroll"),
            ("c6_blue_iai", 30, "whetstone"), ("c6_blue_spellblade", 30, "rune_charm"), ("c6_black_pickpocket", 30, "coin_pouch"),
            ("c6_black_knifer", 30, "smoke_bomb"), ("c6_white_shield", 28, "prayer_bead"), ("c6_white_vaultkeeper", 28, "ledger"),
            ("c6_white_drummer", 30, "drumsticks"),
            ("c6_red_officer", 36, "trophy_belt"), ("c6_blue_officer", 36, "hourglass"), ("c6_black_officer", 36, "lock_picks"), ("c6_white_officer", 34, "mirror_pendant"),
            ("c6_red_leader", 40, "champion_belt"), ("c6_black_leader", 40, "smoke_vial"), ("c6_white_leader", 38, "gavel"), ("c6_blue_leader", 40, "star_medal"),
            ("c6_guild_master", 42, "necklace"),
        ],
        animals=[("c6_harbor_dog", "quad", 34), ("c6_seagull", "bird", 22)],
        portraits=["guild_master"],
        stages=["harbor_pier", "fish_market", "warehouses", "mercenary_tavern", "canal_city", "money_street", "vault_basement",
                "judgment_square", "black_market", "guild_garden", "treasure_corridor", "grand_hall"],
    ),
    7: dict(
        map="exile_island",
        grounds={
            "beach": ["wrecked_ship", "driftwood", "black_rock", "palm_tree", "iron_cage", "broken_anchor", "crate"],
            "jungle": ["giant_fern", "huge_tree", "vines", "mossy_rock", "carnivorous_plant", "fallen_log", "bush"],
            "swamp": ["dead_tree", "toxic_vent", "reeds", "sunken_totem", "giant_mushroom", "bones", "rotten_log"],
            "volcano": ["smoking_vent", "obsidian_spire", "lava_rock", "charred_tree", "beacon_tower", "boulder", "sulfur_rock"],
            "village": ["totem_pole", "straw_hut", "watchtower", "big_drum", "prison_wall", "quarry_block", "stone_table"],
        },
        weapons=["demon_thorn_club", "sling", "mighty_bow", "poison_blowgun", "obsidian_blood_sword", "beast_bone_hex_shield", "foresight_twin_blades"],
        skills=["PoisonMist", "Prison", "InkVeil", "LavaPool", "ExecutionGround", "Mimicry", "SwallowWhole", "DeadlySwamp", "TableOfEquals"],
        special=["toxic_vent", "toxic_vent_broken", "beacon_tower", "beacon_tower_broken", "prison_bars", "ink_cloud", "lava_ring", "executioner_axe",
                 "prisoner_shackle", "venom_fang"], acc=2,
        fx_width={"beacon_tower": 56, "beacon_tower_broken": 56, "prison_bars": 72, "ink_cloud": 72, "lava_ring": 72},
        enemies=[
            ("c7_club_warrior", 32, "bone_trophy"), ("c7_slinger", 30, "stone_pouch"), ("c7_mighty_archer", 30, "quiver"),
            ("c7_blowgun_hunter", 30, "dart_pouch"), ("c7_obsidian_swordsman", 32, "obsidian_pendant"), ("c7_hex_shaman", 28, "curse_charms"),
            ("c7_prison_warden", 30, "jail_keys"), ("c7_executioner", 30, "shackle"), ("c7_island_leader", 40, "coin_pouch"),
        ],
        animals=[("c7_poison_frog", "quad", 24), ("c7_ink_octopus", "quad", 30), ("c7_volcano_lizard", "quad", 30), ("c7_mimic_lizard", "quad", 28),
                 ("c7_great_jaw", "quad", 50), ("c7_swamp_queen", "quad", 52)],
        portraits=["island_leader"],
        stages=["exile_beach", "jungle_edge", "miasma_marsh", "great_jaw_river", "warrior_village", "obsidian_cliff", "volcano_foot",
                "deep_swamp", "prison_quarry", "prison_ruins", "chief_plaza", "table_of_equals"],
    ),
    8: dict(
        map="papal_rocks",
        grounds={
            "sand": ["border_gate", "sandstone_pillar", "camel_cart", "stone_sign", "desert_shrub", "boulder", "water_well"],
            "rocks": ["rock_spire", "cave_entrance", "boulder", "red_spring", "prayer_flag", "dead_tree", "stacked_stones"],
            "wasteland": ["rib_cage", "giant_skull", "pilgrim_marker", "bell_tower", "dead_shrub", "stone_altar", "broken_pillar"],
            "town": ["brick_house", "market_awning", "forge_anvil", "training_dummy", "water_jars", "palm_tree", "stone_bench"],
            "cathedral": ["war_god_statue", "candle_stand", "chalice_altar", "gold_pillar", "sun_banner", "prayer_bench", "brazier"],
        },
        weapons=["training_knuckles", "great_shield_of_salvation", "giant_beast_bone_hammer", "vigil_javelin", "sandstorm_chakram", "chain_of_oaths",
                 "true_bone_hammer", "true_great_shield", "fist_of_war_god"],
        skills=["BloodPact", "BloodBlade", "VampiricMist", "DescentOfWarGod", "SleeplessVigil", "Salvation", "TrialOfWarGod"],
        special=["warning_bell", "warning_bell_broken", "chalice_altar", "chalice_altar_broken", "effect_a", "effect_b", "effect_c",
                 "blood_chalice", "war_god_beads"], acc=2,
        fx_width={"warning_bell": 56, "warning_bell_broken": 56, "chalice_altar": 56, "chalice_altar_broken": 56, "effect_a": 72, "effect_b": 72, "effect_c": 72},
        enemies=[
            ("c8_monk", 30, "prayer_beads"), ("c8_guardian_monk", 28, "holy_relic"), ("c8_war_priest", 28, "bone_charm"), ("c8_temple_smith", 28, "small_hammer"),
            ("c8_patrol", 30, "small_bell"), ("c8_desert_hunter", 30, "water_skin"), ("c8_townsman", 30, "basket"), ("c8_town_dwarf", 28, "toolbag"),
            ("c8_blood_priest", 30, "chalice"), ("c8_blood_bishop", 32, "censer"), ("c8_blood_supplicant", 28, "knife_sheath"), ("c8_war_shrine_maiden", 30, "golden_bell"),
            ("c8_sleepless_ascetic", 30, "candle"), ("c8_salvation_nun", 28, "bandage"),
            ("c8_training_head", 36, "bone_relic"), ("c8_cardinal", 38, "blood_chalice"), ("c8_pope", 42, "gold_beads"),
        ],
        animals=[],
        portraits=["pope"],
        stages=["sand_gate", "dry_canyon", "pilgrim_road", "training_temple", "rock_town", "forge_grounds", "bone_valley", "cathedral_court",
                "blood_spring", "chalice_hall", "cathedral_corridor", "war_god_hall"],
    ),
    9: dict(
        map="giant_continent",
        grounds={
            "forest": ["giant_trunk", "huge_mushroom", "mossy_boulder", "dragon_statue", "fern", "fallen_log", "wooden_hut"],
            "grassland": ["lone_tree", "thunder_pillar", "big_rock", "giant_footprint", "bush", "grass_clump", "scorched_stump"],
            "rocky_mountain": ["rock_pillar", "giant_nest", "boulder", "cliff_edge", "mountain_shrub", "cave_entrance", "scarred_rock"],
            "lakeside": ["rib_cage", "huge_skull", "reeds", "smooth_rock", "driftwood_pile", "island_rock", "water_lilies"],
            "dragon_nest": ["dragon_statue", "horn_stand", "treasure_pile", "shed_scale", "gate_pillar", "burnt_tree", "bones"],
        },
        weapons=["great_horn_ram", "storm_eagle_feather", "ancient_turtle_shell", "thunder_stag_antler_sword"],
        skills=["Roar", "Molt", "GiantStomp", "DragonBreath", "GiantSlayerBlessing", "MarchOfGiants", "MountainCollapse", "Storm", "GreatDragonBreath", "DragonsWisdom"],
        special=["thunder_pillar", "thunder_pillar_broken", "horn_stand", "horn_stand_broken", "effect_a", "effect_b", "effect_c", "giants_fang", "dragon_scale"], acc=2,
        fx_width={"thunder_pillar": 48, "thunder_pillar_broken": 48, "horn_stand": 64, "horn_stand_broken": 64, "effect_a": 72, "effect_b": 72, "effect_c": 72},
        enemies=[("c9_dragon_warrior", 32, "dragon_tooth_charm"), ("c9_dragon_archer", 30, "arrows"), ("c9_dragon_guardian", 28, "dragon_idol"), ("c9_dragon_priestess", 30, "fire_charm")],
        animals=[("c9_tusk_boar", "quad", 30), ("c9_big_lizard", "quad", 30), ("c9_hunting_eagle", "bird", 26),
                 ("c9_rock_horn_beast", "quad", 52), ("c9_thunder_stag", "quad", 54), ("c9_great_ape", "ape", 56),
                 ("c9_mountain_turtle", "quad", 64), ("c9_storm_eagle", "bird", 60), ("c9_dragon", "dragon", 80)],
        portraits=["dragon"],
        stages=["giant_forest", "beast_grassland", "horn_valley", "turtle_lake", "ape_mountain", "thunder_plateau", "dragon_village", "storm_cliff",
                "giant_graveyard", "dragon_road", "dragon_gate", "dragon_nest"],
    ),
    # 10章：2026-11-02 に大陸と人工精霊を書き直した（朽ちた集落と魔力の森）。forest・village は前の章にあるので ground_c10_forest / objects_c10_forest になる
    10: dict(
        map="mana_continent",
        grounds={
            "forest": ["giant_glowing_tree", "mushroom_cluster", "root_arch", "crystal_bloom", "floating_rock", "glowing_fern", "old_signpost"],
            "village": ["collapsed_hut", "overgrown_well", "broken_fence", "mossy_cart", "lantern_post", "root_house", "stone_oven"],
            "roots": ["root_arch", "spirit_cocoon", "mana_root", "old_furnace", "broken_table", "crystal_crate", "blueprint_stand"],
            "marsh": ["dead_tree", "mana_pool", "reeds", "sunken_boat", "giant_lily", "mossy_rock", "bone_pile"],
            "shrine": ["sun_shrine", "old_gate", "stone_lantern", "offering_stone", "torn_banner", "moss_stairs", "broken_statue"],
        },
        weapons=["blood_mana_greatsword", "blood_chant_grimoire", "comet_tail_spear", "twin_satellite_orbs", "azure_sea_trident", "tilted_ice_ring", "gravity_ring", "solar_greatsword"],
        skills=["MagicSwordFlash", "MagicBulletDownpour", "MeteorDrop", "SatelliteBurst", "ManaOverload", "SpiritSummon", "BloodToMana", "EbbAndFlow", "GravityWell", "NoonSunlight"],
        special=["spirit_cocoon", "spirit_cocoon_broken", "mana_root", "mana_root_broken", "effect_a", "effect_b", "effect_c", "effect_d", "spirit_core"], acc=1,
        fx_width={"spirit_cocoon": 56, "spirit_cocoon_broken": 56, "mana_root": 64, "mana_root_broken": 64, "effect_a": 64, "effect_b": 64, "effect_c": 64, "effect_d": 64},
        enemies=[
            ("c10_sword_spirit", 32, "meteor_shard"), ("c10_chant_spirit", 30, "floating_rune"), ("c10_comet_spirit", 30, "comet_charm"), ("c10_satellite_spirit", 30, "orbiting_orb"),
            ("c10_blood_spirit", 30, "blood_crystal"), ("c10_healing_spirit", 30, "leaf_of_light"), ("c10_overload_researcher", 30, "cracked_crystal"), ("c10_spirit_caller", 30, "summoning_crystal"),
            ("c10_neptune_spirit", 38, "wave_charm"), ("c10_uranus_spirit", 38, "ice_ring_charm"), ("c10_saturn_spirit", 36, "crystal_sword"), ("c10_sun_spirit", 38, "sun_charm"),
        ],
        animals=[],
        portraits=["hakuyo", "katsuha"],
        stages=["mana_forest_edge", "ruined_hamlet", "cocoon_hollow", "twin_marsh", "hamlet_square", "falling_star_marsh", "root_furnace", "ring_glade",
                "star_path", "old_laboratory", "sun_shrine_path", "sun_shrine"],
    ),
    11: dict(
        map="war_ruins",
        grounds={
            "battlefield": ["rusted_greatsword", "empty_armor", "broken_banner", "crater_rock", "dead_tree", "shield_pile", "broken_catapult"],
            "fort": ["collapsed_tower", "command_tent", "wooden_stakes", "broken_wall", "rusted_cannon", "weapon_rack", "calling_lantern"],
            "graveyard": ["bell_tower", "tombstone", "angel_statue", "dead_tree", "iron_fence", "crypt_door", "candles"],
            "ruins": ["collapsed_house", "burnt_well", "broken_fence", "fallen_cart", "charred_tree", "tower_base", "barrier_pillar"],
            "altar": ["black_altar", "stone_coffin", "skull_pillar", "black_brazier", "broken_seal", "candles", "hero_statue"],
        },
        weapons=["unyielding_spirit_spear", "heroic_spirit_holy_shield", "chancellors_scepter", "heros_round_shield", "sealing_stone_pillar", "heroic_elf_leaf_bow"],
        skills=["SoldiersOfTheDead", "Curse", "Weakness", "RequiemBell", "BlessingOfHeroicSpirits", "MarchOfTheDead"],
        special=["calling_lantern", "calling_lantern_broken", "cursed_bell", "cursed_bell_broken", "barrier_pillar", "barrier_pillar_broken", "effect_a", "effect_b", "heroic_spirit_medal"], acc=1,
        fx_width={"calling_lantern": 48, "calling_lantern_broken": 48, "cursed_bell": 56, "cursed_bell_broken": 56, "barrier_pillar": 48, "barrier_pillar_broken": 48, "effect_a": 56, "effect_b": 56,
                  "soul_bright": 28, "soul_dim": 28, "soul_shatter": 32, "spark_a": 12, "spark_b": 12, "spark_c": 12, "spark_d": 12},
        extra=[("enemy_parts/c11_soul_sheet.png", "soul", ["soul_bright", "soul_dim", "soul_shatter"])],   # 小さな火花4つは小さすぎて切れないので使わない
        enemies=[
            ("c11_spirit_spearman", 30, "belt_buckle"), ("c11_spirit_paladin", 30, "holy_symbol"), ("c11_spirit_archer", 30, "leaf_clasp"), ("c11_spirit_heavy", 28, "key_ring"),
            ("c11_spirit_mage", 30, "cracked_crystal"), ("c11_spirit_gravekeeper", 28, "lantern"), ("c11_spirit_hexer", 30, "curse_doll"), ("c11_spirit_wraith", 30, "locket"),
            ("c11_spirit_bellringer", 28, "bell"), ("c11_spirit_prayer", 30, "prayer_beads"),
            ("c11_spirit_general", 36, "general_medal"), ("c11_spirit_bannerman", 34, "horn"), ("c11_spirit_archmage", 36, "spellbook_charm"),
            ("c11_spirit_hero", 40, "sun_charm"), ("c11_spirit_dwarf_hero", 36, "chain_link"), ("c11_spirit_elf_hero", 40, "leaf_brooch"), ("c11_chancellor", 44, "royal_seal"),
        ],
        animals=[("c11_skeleton_soldier", "ape", 28)],
        portraits=["chancellor", "ancient_hero"],
        stages=["rusted_field", "bone_plain", "ruined_fort", "general_camp", "old_trenches", "misty_graveyard", "ruined_village", "mage_tower_ruins",
                "sealing_battlefield", "cursed_belfry", "hero_mausoleum", "war_center_altar"],
    ),
    12: dict(
        map="sky_island",
        grounds={
            "sky_island": ["floating_rock", "stone_archway", "watch_post", "sky_tree", "stone_lantern", "broken_bridge", "clouds"],
            "temple": ["sealing_pillar", "broken_chain", "temple_pillar", "spirit_statue", "emblem_stone", "light_altar", "light_feather"],
        },
        weapons=["sealing_spirit_sword"],
        skills=["SealingFlash"],
        enemies=[("c12_watch_spear", 30, "horn"), ("c12_watch_bow", 30, "arrows"), ("c12_spirit_guardian", 36, "spirit_charm"),
                 ("c12_hero_descendant", 40, "village_charm"), ("c12_spirit", 40, "sealing_rune")],
        animals=[],
        portraits=["hero_descendant", "original_spirit"],
        stages=["cloud_road", "spirit_temple", "sealing_altar"],
    ),
}

BIG = ("house", "tower", "gate", "tree", "bridge", "statue", "fountain", "ship", "boat", "wagon", "tent", "shrine", "portcullis",
       "ruin", "pillar", "arch", "crane", "boiler", "furnace", "altar", "throne", "temple", "pavilion", "windmill", "mill", "tank")
MID = ("cart", "stall", "shelf", "bookshelf", "podium", "well", "post", "sign", "barrels", "rack", "stack", "bench", "board", "chair",
       "candelabra", "frame", "telescope", "stone", "rock", "boulder", "stand", "table", "desk", "cage", "coffin", "grave")


def folder_for(kind, ch, ground):
    """ground_<地面> / objects_<地面>。前の章の同じ名前のフォルダ（0章の浜・1章の村など）が既にあれば ground_cN_<地面> にする。"""
    plain = ASSETS / f"{kind}_{ground}"
    if plain.exists():
        for f in plain.rglob("*.png"):
            if not (f.name.startswith(f"c{ch}_") or f.name.startswith(f"{ground}_ground")):
                return f"{kind}_c{ch}_{ground}"
    return f"{kind}_{ground}"


def object_width(name):
    n = name.lower()
    if any(k in n for k in BIG): return 128
    if any(k in n for k in MID): return 72
    return 56


def weapon_size(name):
    n = name.lower()
    if "shield" in n: return dict(width=70)
    if "grimoire" in n or "book" in n or "tome" in n: return dict(height=72)
    if "orb" in n or "ring" in n and "staff" not in n: return dict(width=60)
    return dict(height=90)


def try_merges(func, merges):
    """数が合うまで merge を変えて試す。"""
    last = None
    for m in merges:
        try:
            func(m)
            return m
        except SystemExit as e:
            last = e
    raise last


# ─── 1・2. 地面と地上物 ───
def do_ground(ch, cfg, check):
    out = RAW / f"ch{ch}"
    out.mkdir(exist_ok=True)
    for ground, names in cfg["grounds"].items():
        print(f"[ground {ground}]")
        l1 = RAW / "ground" / f"ch{ch}_{ground}_l1.png"
        if not check:
            shutil.copy(l1, out / f"{ground}_l1.png")
            subprocess.run([sys.executable, str(TOOLS / "make_l1.py"), str(l1),
                            str(ASSETS / folder_for("ground", ch, ground) / "L1_base"), f"{ground}_ground"], check=True)
        cca.cut_bands(RAW / "ground" / f"ch{ch}_{ground}_sheet.png", out, ground, check)
        try_merges(lambda m: cca.cut_objects(RAW / "objects" / f"ch{ch}_{ground}_objects.png", names, out, ground, m, check), [20, 14, 10, 7, 5, 3])
        if check: continue
        for layer, merge, extra in [("l2", 6, {}), ("l3", 6, {}), ("l4", 8, dict(keep_specks=True))]:
            folder = {"l2": "L2_moss", "l3": "L3_undergrowth", "l4": "L4_decor"}[layer]
            ba.build(dict(raw=f"ch{ch}/{ground}_{layer}.png", out=f"{folder_for('ground', ch, ground)}/{folder}", name=f"c{ch}_{ground}_{layer}",
                          sheet=True, merge=merge, cell=4, colors=32, **extra))
        for n in names:
            ba.build(dict(raw=f"ch{ch}/{ground}_{n}.png", out=folder_for("objects", ch, ground), name=f"c{ch}_{ground}_{n}", width=object_width(n), merge=40))


# ─── 3. 武器・アイコン・置物 ───
def do_sheets(ch, cfg, check):
    out = RAW / f"ch{ch}"
    jobs = [("weapons/sheet_a.png", "weapons", cfg["weapons"]), ("skills/sheet_a.png", "skills", cfg["skills"])]
    if cfg.get("special"): jobs.append(("special_objects.png", "special", cfg["special"]))
    # ほかのシート（魂の絵など）：(raw からの相対パス, 出力の名前, 名前の並び) → effects/chN に
    for src, sub, names in cfg.get("extra", []):
        print(f"[{sub}]")
        dst = out / sub / "cut"
        dst.mkdir(parents=True, exist_ok=True)
        try:
            try_merges(lambda m: cca.cut_objects(RAW / src, names, dst, "", m, check), [6, 4, 10, 3, 14])
        except SystemExit as e:
            print(f"  ✗ {src}：{e}（飛ばす）"); continue
        if check: continue
        for n in names:
            ba.build(dict(raw=f"ch{ch}/{sub}/cut/{n}.png", out=f"effects/ch{ch}", name=f"c{ch}_fx_{n}", file=n, plain=True, width=cfg.get("fx_width", {}).get(n, 40), merge=40))
    for src, sub, names in jobs:
        if not (out / src).exists(): print(f"  無い：{src}"); continue
        print(f"[{sub}]")
        dst = out / sub / "cut"
        dst.mkdir(parents=True, exist_ok=True)
        try_merges(lambda m: cca.cut_objects(out / src, names, dst, "", m, check), [10, 6, 4, 3, 14, 20])
    if check: return
    for n in cfg["weapons"]:
        n = n.split("*")[0]
        ba.build(dict(raw=f"ch{ch}/weapons/cut/{n}.png", out="weapons", name=f"c{ch}_{n}", merge=40, **weapon_size(n)))
    for n in cfg["skills"]:
        ba.build(dict(raw=f"ch{ch}/skills/cut/{n}.png", out=f"skills/icons_ch{ch}", name=f"c{ch}_icon_{n}", file=n, plain=True, width=70, merge=40))
    special = cfg.get("special", [])
    acc = cfg.get("acc", 0)
    for i, n in enumerate(special):
        if i >= len(special) - acc:
            ba.build(dict(raw=f"ch{ch}/special/cut/{n}.png", out="accessories", name=f"c{ch}_acc_{n}", file=n, plain=True, width=48, merge=40))
        else:
            ba.build(dict(raw=f"ch{ch}/special/cut/{n}.png", out=f"effects/ch{ch}", name=f"c{ch}_fx_{n}", file=n, plain=True, width=cfg.get("fx_width", {}).get(n, 48), merge=40))


# ─── 4. 敵 ───
HUMAN_PARTS = [("head", "head"), ("torso", "body"), ("arm_r", "arm"), ("arm_l", "arm"), ("hand_r", "hand"), ("hand_l", "hand")]


def enemy_recipe(name, height, hang, kind="human"):
    if kind == "bird":
        parts = [dict(name="head", role="head"), dict(name="body", role="body"),
                 dict(name="wing_r", role="wing", dx=13, dy=-5), dict(name="wing_l", role="wing", dx=-13, dy=-5),
                 dict(name="foot_r", role="hang", skip=True), dict(name="foot_l", role="hang", skip=True),
                 dict(name="tail", role="tail", flip_v=True)]
        return dict(name=name, raw=f"enemy_parts/{name}_sheet.png", _note=f"{name}（鳥。import_chapter.py が作った）",
                    height=height, part_scale=0.9, merge=8, colors=16, eye_in_head=[0.5, 0.45], role_scale={"head": 1.2}, parts=parts)
    if kind == "ape":
        parts = [dict(name="head", role="head"), dict(name="torso", role="body"), dict(name="arm_r", role="arm"), dict(name="arm_l", role="arm"),
                 dict(name="leg_r", role="hang", skip=True), dict(name="leg_l", role="hang", skip=True), dict(name="hand_r", role="hand")]
        return dict(name=name, raw=f"enemy_parts/{name}_sheet.png", _note=f"{name}（大猿。頭・胴・腕2・脚2（使わない）・拳。import_chapter.py が作った）",
                    height=height, part_scale=0.9, merge=4, colors=24, parts=parts, role_scale={"arm": 0.9, "hand": 1.0}, arm_overlap=0.5, hand_overlap=4)
    if kind == "dragon":
        parts = [dict(name="head", role="head"), dict(name="neck", role="hang", skip=True), dict(name="body", role="body"),
                 dict(name="wing_l", role="wing", dx=-16, dy=-6), dict(name="wing_r", role="wing", dx=16, dy=-6),
                 dict(name="claws", role="hang", skip=True), dict(name="tail", role="tail", flip_v=True)]
        return dict(name=name, raw=f"enemy_parts/{name}_sheet.png", _note=f"{name}（ドラゴン。頭・首（使わない）・胴・翼2・爪（使わない）・尾。import_chapter.py が作った）",
                    height=height, part_scale=0.9, merge=6, colors=24, eye_in_head=[0.5, 0.45], role_scale={"head": 1.1}, parts=parts)
    if kind == "quad":
        parts = [dict(name="head", role="head"), dict(name="body", role="body"), dict(name="leg_f_r", role="leg_f"), dict(name="leg_f_l", role="leg_f"),
                 dict(name="leg_h_r", role="leg_h"), dict(name="leg_h_l", role="leg_h"), dict(name="tail", role="tail")]
        return dict(name=name, raw=f"enemy_parts/{name}_sheet.png", _note=f"{name}（四つ足。import_chapter.py が作った）",
                    height=height, part_scale=0.9, merge=8, colors=16, eye_in_head=[0.5, 0.45], role_scale={"head": 1.3}, parts=parts)
    parts = [dict(name=n, role=r) for n, r in HUMAN_PARTS] + [dict(name=hang, role="hang")]
    d = dict(name=name, raw=f"enemy_parts/{name}_sheet.png",
             _note=f"{name}（import_chapter.py が作った）。parts はシートの左からの順：頭・胴・腕2つ・手2つ・腰の小物",
             height=height, part_scale=0.95 if height >= 40 else 0.9, merge=2, colors=32, parts=parts,
             role_scale={"arm": 0.8, "hand": 0.85}, arm_overlap=0.55, hand_overlap=4)
    if "dwarf" in name or "guard" in name or "tank" in name: d["head_overlap"] = 0.62
    return d


def build_enemy(recipe):
    path = TOOLS / "enemy_parts" / f"{recipe['name']}.json"
    path.write_text(json.dumps(recipe, ensure_ascii=False, indent=2), encoding="utf-8")
    target = recipe["height"]

    def run_once():
        r = subprocess.run([sys.executable, str(TOOLS / "build_enemy_parts.py"), str(path)], capture_output=True, text=True)
        m = re.search(r"組み上げた姿 (\d+)x(\d+)", r.stdout)
        return (int(m.group(1)), int(m.group(2))) if m else None, r.stdout + r.stderr

    # 部品の数が合うまで merge を変える
    size, log = None, ""
    for merge in [recipe.get("merge", 2), 4, 6, 8, 12, 1]:
        recipe["merge"] = merge
        path.write_text(json.dumps(recipe, ensure_ascii=False, indent=2), encoding="utf-8")
        size, log = run_once()
        if size: break
    if not size:
        print(f"  ✗ {recipe['name']}：{log.strip().splitlines()[-1] if log.strip() else '失敗'}")
        return False
    # 組み上げた高さが目標になるよう、部品の倍率を合わせる
    for _ in range(4):
        if abs(size[1] - target) <= 1: break
        recipe["part_scale"] = round(recipe["part_scale"] * target / size[1], 2)
        path.write_text(json.dumps(recipe, ensure_ascii=False, indent=2), encoding="utf-8")
        size, log = run_once()
        if not size: break
    print(f"  ✓ {recipe['name']} {size} part_scale={recipe['part_scale']} merge={recipe['merge']}")
    return True


def do_enemies(ch, cfg, check):
    failed = []
    for name, height, hang in cfg.get("enemies", []):
        if not (RAW / "enemy_parts" / f"{name}_sheet.png").exists(): print(f"  無い：{name}"); failed.append(name); continue
        if check: continue
        r = enemy_recipe(name, height, hang)
        ok = build_enemy(r)
        if not ok and name.endswith("broken"):
            # 片腕を失った姿：腕と手が1つずつ
            r["parts"] = [p for p in r["parts"] if p["name"] not in ("arm_l", "hand_l")]
            ok = build_enemy(r)
        if not ok: failed.append(name)
    for name, kind, height in cfg.get("animals", []):
        if check: continue
        if not build_enemy(enemy_recipe(name, height, None, kind)): failed.append(name)
    if failed: print("敵：失敗", failed)


# ─── 5. 立ち絵・ステージの絵・地図 ───
def do_portraits(ch, cfg, check):
    for n in cfg.get("portraits", []):
        if check: continue
        ba.build(dict(raw=f"story/{n}_portrait.png", out="story/portraits", name=f"{n}_portrait", file=f"{n}_portrait", plain=True,
                      bg=["--key", "magenta", "--tolerance", "60"], width=200, keep_specks=True, merge=200))


def meta_with_new_guid(template):
    return re.sub(r"guid: [0-9a-f]{32}", "guid: " + uuid.uuid4().hex, template, count=1)


def do_stages(ch, cfg, check):
    tmpl = (RES / "UI/Stages/ch3_smelter.png.meta").read_text()
    for n in cfg.get("stages", []):
        if check: continue
        ba.build(dict(raw=f"stages/ch{ch}_{n}.png", out="../Resources/UI/Stages", name=f"ch{ch}_{n}", file=f"ch{ch}_{n}", plain=True, width=100, merge=200))
        meta = RES / "UI/Stages" / f"ch{ch}_{n}.png.meta"
        if not meta.exists(): meta.write_text(meta_with_new_guid(tmpl))


def do_map(ch, cfg, check):
    if check: return
    name = cfg["map"]
    dst = RES / "UI/Maps" / f"{name}.png"
    shutil.copy(RAW / "ui" / f"map_ch{ch}.png", dst)
    meta = dst.with_suffix(".png.meta")
    if not meta.exists(): meta.write_text(meta_with_new_guid((RES / "UI/Maps/dwarf_mines.png.meta").read_text()))
    guid = re.search(r"guid: ([0-9a-f]{32})", meta.read_text()).group(1)
    cont = RES / "StageData" / f"Continent_{ch:02d}_Data.asset"
    s = cont.read_text()
    s2 = re.sub(r"continentMapImage: \{fileID: \d+(?:, guid: [0-9a-f]+, type: \d+)?\}",
                f"continentMapImage: {{fileID: 21300000, guid: {guid}, type: 3}}", s)
    if s2 != s: cont.write_text(s2)
    print(f"[map] {dst.relative_to(ROOT)} → {cont.name}")


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("chapter", type=int)
    ap.add_argument("--only", nargs="*", default=None)
    ap.add_argument("--check", action="store_true")
    a = ap.parse_args()
    cfg = CONFIG[a.chapter]
    steps = dict(ground=do_ground, sheets=do_sheets, enemies=do_enemies, portraits=do_portraits, stages=do_stages, map=do_map)
    for k, f in steps.items():
        if a.only and k not in a.only: continue
        print(f"━━━ {k} ━━━")
        f(a.chapter, cfg, a.check)


if __name__ == "__main__":
    main()
