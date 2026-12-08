# -*- coding: utf-8 -*-
"""武器のシート（1武器1枚。ArtSource/raw/weapons/v2/chN_<名前>.png）を升ごとに切り出し、
決まりの大きさ（docs/WEAPON_ART_PLAN.md）に縮めて Assets/assets/weapons/v2/ に置く（2026-11-08）。

  流れ：升を見つける（マゼンタの切れ目）→ 升ごとに切る → remove_bg（マゼンタ抜き）→ pixel_snap（決まりの大きさに縮める）
  升の名前と大きさは下の CELLS（docs/WEAPON_PROMPTS.md の升の順と同じ）。数が合わない時は止まる。

使い方（Windows は python3 の代わりに py -3）：
    python3 Tools/cut_weapon_sheets.py --check            # 全部のシートで升の数だけ確かめる
    python3 Tools/cut_weapon_sheets.py ch1_               # 名前に ch1_ を含むシートだけ切る
    python3 Tools/cut_weapon_sheets.py                    # 全部
    python3 Tools/cut_weapon_sheets.py ch1_ --contact     # 切った結果を4倍に拡大して1枚の一覧にする（ArtSource/work/weapons_v2/contact_*.png）

出力名：<シート名>_<升の名前>.png（例 ch1_sling_idle.png / ch1_sling_bullet_stone.png）
大きさの記号（枠に収まる大きさ。縦横比は保つ）：
  L=32x96 長物  M=48x64 中物  S=64x64 小物・盾  P=96x96 設置（大）  W=32x96 壁・縦の効果
  bT=16x48 細長い弾（矢・ボルト。細いので大きめに取り、要るならプレハブ側で0.5倍にする）  bS=12x12 小弾  bM=20x20 中弾  bL=32x32 大弾  wb=48x16 横長の弾
  band=64x16 帯・線の一片  seg=16x16 縄の一片  chain=24x8 鎖の一片  r24=24x24 珠・環・印  r16=16x16 小さな珠
  ov32=32x32 敵に重ねる印  fis=96x32 地割れ  G=80x48 横向きの銃・砲
  記号の前に ~ を付けると「1つ目の升（待機）と同じ縮尺」で縮める（血の武器の攻撃の絵、大槍、育った杖、開いた本、分身の剣など。待機との大きさの差を残す）
  細い物（bT・鎖・縄・帯）と小さな弾は、縮める前に輪郭を太らせる。bS/bM の弾でも縦横比が 2.5 以上の細い物は bT の枠で縮める
  記号の後ろに ! を付けると半透明を残す（光・雲・炎。pixel_snap --keep-alpha）
"""
import argparse
import subprocess
import sys
from pathlib import Path

import numpy as np
from PIL import Image

sys.path.insert(0, str(Path(__file__).resolve().parent))
from cut_chapter_art import blobs, reading_order, MAGENTA  # noqa: E402

ROOT = Path(__file__).resolve().parent.parent
TOOLS = ROOT / "Tools"
RAW = ROOT / "ArtSource" / "raw" / "weapons" / "v2"
WORK = ROOT / "ArtSource" / "work" / "weapons_v2"
OUT = ROOT / "Assets" / "assets" / "weapons" / "v2"

BOX = {
    "L": (32, 96), "M": (48, 64), "S": (64, 64), "P": (96, 96), "W": (32, 96),
    "bT": (16, 48), "bS": (12, 12), "bM": (20, 20), "bL": (32, 32), "wb": (48, 16),
    "band": (64, 16), "seg": (16, 16), "chain": (24, 8), "r24": (24, 24), "r16": (16, 16),
    "ov32": (32, 32), "fis": (96, 32), "G": (80, 48), "st26": (26, 26),
}

# シート名 → [(升の名前, 大きさ), ...]（docs/WEAPON_PROMPTS.md の升の順）。merge はシートごとの破片のつなぎ幅（省くと 40）
CELLS = {
    # 1章
    "ch1_hand_axe": [("idle", "M")],
    "ch1_sling": [("idle", "M"), ("bullet_stone", "bS")],
    "ch1_fisher_harpoon": [("idle", "L"), ("rope", "seg")],
    "ch1_tide_spear": [("idle", "L"), ("bullet_great", "~L")],
    "ch1_hunting_bow": [("idle", "L"), ("bullet_arrow", "bT")],
    "ch1_beast_tamer_book": [("idle", "M"), ("open", "~M"), ("bullet_leaf_orb", "bS!")],
    # ★ 2026-12-08 1章の絵の直し・武器の動きで足す絵（docs/CHAPTER1_ART_FIX.md・docs/WEAPON_MOTION_PROMPTS.md。開発者が手で生成）
    "ch0_stick_v2": [("idle", "L")],
    "ch0_stone_v2": [("idle", "st26")],
    "ch0_crude_spear_v2": [("idle", "L")],
    "ch1_pitchfork_v2": [("idle", "L")],
    "ch0_crude_bow_v2": [("idle", "L"), ("arrow", "bT")],
    "ch1_hunting_arrow_v3": [("arrow", "bT")],
    "ch1_beast_feather": [("f1", "wb"), ("f2", "wb")],      # 横向き（右が先）。切った後に 90° 回して先を上に
    "ch1_beast_book_pages": [("page1", "M"), ("page2", "~M")],   # 閉じた本のページが舞う・開いた本の真ん中のページがめくれる
    "ch1_sling_staff": [("idle", "L")],
    "ch1_grass_sickle": [("idle", "M")],
    "ch1_hoe": [("idle", "L")],
    "ch1_old_wooden_sword": [("idle", "M")],
    "ch1_plank_shield": [("idle", "S")],
    # 2章
    "ch2_forest_javelin": [("idle", "L")],
    "ch2_leaf_dagger": [("idle", "S")],
    "ch2_leaf_bow": [("idle", "L"), ("bullet_light_arrow", "bT!")],
    "ch2_forest_grimoire": [("idle", "M"), ("open", "~M"), ("bullet_orb", "bS!")],
    "ch2_branch_staff": [("idle", "L"), ("bullet_heavy_orb", "bL!"), ("overlay_branches", "S")],
    "ch2_sacred_tree_piercer": [("idle", "L"), ("drawn", "~L"), ("beam", "band!")],
    "ch2_jade_ring": [("idle", "S"), ("bullet_bolt", "bM!")],
    "ch2_flower_warden_grimoire": [("idle", "M"), ("open", "~M"), ("bullet_seed", "bS"),
                                   ("rose_1", "S"), ("rose_2", "S"), ("rose_3", "S"), ("rose_wither", "S")],
    "ch2_sapling_staff": [("idle", "L"), ("bullet_seed", "bS")],
    "ch2_millennium_tree_greatsword": [("idle", "L"), ("ring_1", "P!"), ("ring_2", "P!"), ("ring_3", "P!")],
    "ch2_branch_leaf_spear": [("idle", "L")],
    "ch2_forest_leaf_sword": [("idle", "M")],
    "ch2_white_branch_guard_sword": [("idle", "M")],
    # 3章
    "ch3_double_bit_throwing_axe": [("idle", "M")],
    "ch3_throwing_hammer": [("idle", "M")],
    "ch3_iron_crossbow": [("idle", "M"), ("bullet_bolt", "bT")],
    "ch3_deep_iron_twin_axe": [("idle", "M"), ("spin_1", "~S"), ("spin_2", "~S")],
    "ch3_intercept_crossbow": [("idle", "M"), ("bullet_bolt", "bS")],
    "ch3_iron_breaker_maul": [("idle", "L")],
    "ch3_iron_hammer": [("idle", "M")],
    "ch3_mining_pickaxe": [("idle", "L")],
    "ch3_iron_tower_shield": [("idle", "S")],
    "ch3_ball_and_chain": [("idle", "L"), ("ball", "r24"), ("chain", "chain")],
    "ch3_ore_staff": [("idle", "L"), ("bullet_shard", "bM!"), ("pillar", "S")],
    # 4章
    "ch4_throwing_hammer_heavy": [("idle", "M"), ("shock_1", "S!"), ("shock_2", "S!")],
    "ch4_mechanical_crossbow": [("idle", "M"), ("bullet_bolt", "bT")],
    "ch4_frost_crystal_machinegun": [("idle", "G"), ("bullet_ice", "bS!")],
    "ch4_steam_harpoon_gun": [("idle", "M"), ("bullet_harpoon", "bT")],
    "ch4_intercept_cannon": [("idle", "G"), ("bullet_shell", "bL"), ("burst_1", "S!"), ("burst_2", "S!")],
    "ch4_rotary_drill": [("idle", "M"), ("spinning", "~M")],
    "ch4_gem_gun": [("idle", "G"), ("bullet_gem", "bM")],
    "ch4_alchemy_launcher": [("idle", "M"), ("bullet_red", "bM"), ("bullet_blue", "bM"), ("reaction", "S!")],
    "ch4_floating_orb": [("idle", "S"), ("orb", "r24!")],
    "ch4_resonance_sword": [("idle", "M"), ("mark", "ov32!")],
    # 5章
    "ch5_adventurer_longsword": [("idle", "M")],
    "ch5_royal_knight_greatsword": [("idle", "L")],
    "ch5_knight_longsword": [("idle", "M")],
    "ch5_guardian_tower_shield": [("idle", "S")],
    "ch5_crystal_staff": [("idle", "L"), ("grown", "~L"), ("bullet_crystal", "bL!")],
    "ch5_academy_grimoire": [("idle", "M"), ("open", "~M"), ("bullet_star", "bM!")],
    "ch5_academy_fire_staff": [("idle", "L"), ("bullet_fire", "bM!")],
    "ch5_guardian_magic_staff": [("idle", "L"), ("band", "band!")],
    "ch5_guardian_crystal": [("idle", "S"), ("bullet_crystal", "bM!"), ("bullet_splinter", "bS!")],
    "ch5_magic_lance": [("idle", "L"), ("beam", "band!")],
    "ch5_magic_sword": [("idle", "M")],
    "ch5_magic_shield": [("idle", "S")],
    "ch5_blood_blade": [("idle", "S"), ("attack", "~M")],
    # 6章
    "ch6_mercenary_crossbow": [("idle", "M"), ("bullet_bolt", "bT")],
    "ch6_thousand_spears": [("idle", "L"), ("bullet_javelin", "bT")],
    "ch6_guard_crossbow": [("idle", "M"), ("bullet_bolt", "bM")],
    "ch6_mercenary_saber": [("idle", "M")],
    "ch6_twin_conqueror_greatswords": [("idle", "L"), ("left", "~L")],
    "ch6_war_axe": [("idle", "L")],
    "ch6_mercenary_buckler": [("idle", "S")],
    "ch6_shadow_twin_blades": [("idle", "M"), ("bullet_blade", "bM!"), ("portal", "ov32!")],
    "ch6_shadow_talismans": [("idle", "S"), ("bullet_talisman", "bS!"), ("stuck_1", "r24!"), ("stuck_2", "r24!"), ("burst", "S!")],
    "ch6_magic_gauntlet": [("idle", "S")],
    "ch6_magic_shortsword": [("idle", "S")],
    "ch6_chains_of_judgment": [("idle", "S"), ("chain", "chain!")],
    "ch6_talisman_ring": [("idle", "S")],
    # 7章
    "ch7_poison_blowgun": [("idle", "L"), ("bullet_dart", "bS")],
    "ch7_beast_bone_bow": [("idle", "L"), ("bullet_arrow", "bT")],
    "ch7_sand_splitter_greatbow": [("idle", "L"), ("bullet_arrow", "bT")],
    "ch7_barbed_hook_rope": [("idle", "M"), ("hook", "r24")],
    "ch7_chain_rings": [("idle", "S"), ("ring", "r24")],
    "ch7_thorn_bone_club": [("idle", "L")],
    "ch7_siege_club": [("idle", "L"), ("fissure", "fis!")],
    "ch7_obsidian_machete": [("idle", "M")],
    "ch7_iron_ring_blade": [("idle", "S"), ("ring_1", "P"), ("ring_2", "P")],
    "ch7_miasma_cursed_orb": [("idle", "S"), ("bullet_orb", "bM!"), ("cloud_1", "P!"), ("cloud_2", "P!")],
    "ch7_cursed_thorn_bracelet": [("idle", "S"), ("thorns", "r24")],
    "ch7_blood_sand_prayer_beads": [("idle", "S"), ("attack", "~S"), ("bullet_bead", "bM")],
    # 8章
    "ch8_rock_piercer_javelin": [("idle", "L")],
    "ch8_gravel_bow": [("idle", "L"), ("bullet_pebble", "bS")],
    "ch8_rock_breaker_sling_staff": [("idle", "L"), ("bullet_boulder", "bL")],
    "ch8_pugilist_wraps": [("idle", "S")],
    "ch8_prayer_stone_staff": [("idle", "L"), ("bullet_light", "bM!")],
    "ch8_rock_wall_talisman": [("idle", "S"), ("wall_1", "W"), ("wall_2", "W"), ("wall_3", "W")],
    "ch8_fighting_spirit_gauntlet": [("idle", "S")],
    "ch8_blood_prayer_holy_spear": [("idle", "L"), ("attack", "~L")],
    "ch8_bloodline_prayer_beads": [("idle", "S"), ("attack", "~S")],
    "ch8_war_god_blood_fist": [("idle", "S"), ("attack", "~M")],
    "ch8_blood_oath_bracelet": [("idle", "S"), ("shield", "~S")],
    # 9章
    "ch9_great_eagle_feather_arrow_bow": [("idle", "L"), ("bullet_arrow", "bT")],
    "ch9_giant_beast_horn": [("idle", "M")],
    "ch9_great_turtle_shell_piece": [("idle", "M"), ("mark", "ov32")],
    "ch9_thunder_stag_antler_staff": [("idle", "L"), ("bullet_orb", "bM!"), ("bolt", "W!"), ("warning", "S!")],
    "ch9_storm_feather_claws": [("idle", "S")],
    # 10章
    "ch10_stardust_pebble": [("idle", "S"), ("bullet_pebble", "bM"), ("bullet_fragment", "bS!")],
    "ch10_comet_staff": [("idle", "L"), ("bullet_comet", "bL!"), ("tail", "seg!")],
    "ch10_meteor_grimoire": [("idle", "M"), ("open", "~M"), ("bullet_meteor", "bM!")],
    "ch10_moon_ring_shield": [("idle_new", "S"), ("idle_half", "~S"), ("idle_full", "~S"),
                              ("bullet_new", "bM"), ("bullet_half", "bM"), ("bullet_full", "bM")],
    "ch10_star_sword": [("idle", "M")],
    "ch10_satellite_orbs": [("idle", "S"), ("orb_outer", "r24"), ("orb_inner", "r16")],
    "ch10_saturn_blood_ring": [("idle", "S"), ("attack", "~S")],
    "ch10_uranus_twin_rings": [("idle", "S"), ("placed_1", "P"), ("placed_2", "P")],
    "ch10_neptune_ring": [("idle", "S"), ("attack", "~S"), ("flow_1", "band"), ("flow_2", "band")],
    "ch10_blood_star_talisman": [("idle", "S"), ("bullet_talisman", "bM!"), ("bullet_reflected", "bM")],
    "ch10_sun_blood_claws": [("idle", "S"), ("attack", "~M"), ("sun_1", "P!"), ("sun_2", "P!")],
    "ch10_eclipse_dagger": [("idle", "S"), ("attack", "~M")],
    # 11章
    "ch11_rotten_hero_bow": [("idle", "L"), ("bullet_arrow", "bT!")],
    "ch11_war_soul_banner": [("idle", "L"), ("bullet_wave", "wb!")],
    "ch11_spirit_spear": [("idle", "L")],
    "ch11_soul_fire_grimoire": [("idle", "M"), ("open", "~M"), ("bullet_fire", "bM!")],
    "ch11_soul_binding_chains": [("idle", "S"), ("chain", "chain!")],
    "ch11_hero_blood_spear": [("idle", "L"), ("attack", "~L")],
    "ch11_heroic_spirit_blood_ring": [("idle", "S"), ("attack", "~S")],
    "ch11_sage_blood_codex": [("idle", "M"), ("open", "~M"), ("bullet_page", "bS")],
    "ch11_savior_blood_sword": [("idle", "M"), ("attack", "~L")],
    "ch11_immortal_blood_shield": [("idle", "S"), ("attack", "~S")],
    # 12章
    "ch12_sky_wind_spear": [("idle", "L"), ("gust", "ov32!")],
    "ch12_earth_guardian_shield": [("idle", "S"), ("rock_1", "S"), ("rock_2", "S"), ("rock_3", "S"), ("rock_break", "S!")],
    "ch12_starlight_magic_staff": [("idle", "L"), ("lit", "~L"), ("starfall", "W!")],
    "ch12_moon_shadow_shield": [("idle", "S"), ("pool", "S!")],
    "ch12_blood_pact_scripture": [("idle", "M"), ("open", "~M"), ("bullet_orb", "bM!"), ("mark", "ov32!")],
    "ch12_blood_pact_holy_bow": [("idle", "L"), ("attack", "~L"), ("bullet_arrow", "bT!"), ("bullet_heavy", "bM")],
    "ch12_holy_tree_wooden_sword": [("idle", "M"), ("attack", "~L")],
}
MERGE = {"ch2_flower_warden_grimoire": 8, "ch10_moon_ring_shield": 8}   # シート名 → 切れ目の最小の幅（px）。書かなければ 24。升の間が狭いシートは小さくする
MIN_AREA = 600    # これより小さい塊は捨てる（小さな弾でも 600px は超える）


def run(*args):
    subprocess.run([sys.executable, *map(str, args)], check=True, stdout=subprocess.DEVNULL)


THICKEN = {"bT": 8, "chain": 6, "seg": 4, "band": 4, "bS": 4, "bM": 3, "r16": 2}   # 細い物は縮める前に輪郭を太らせる（px）。細い矢の軸や鎖が多数決で消えないように


def thicken(path, px):
    """透過済みの絵の不透明部分を px だけ太らせる（増えた画素の色は一番近い元の画素から取る）。"""
    from scipy import ndimage
    im = Image.open(path).convert("RGBA")
    a = np.asarray(im).copy()
    solid = a[..., 3] >= 128
    grown = ndimage.binary_dilation(solid, iterations=px)
    idx = ndimage.distance_transform_edt(~solid, return_distances=False, return_indices=True)
    new = grown & ~solid
    a[new, :3] = a[idx[0][new], idx[1][new], :3]
    a[new, 3] = 255
    Image.fromarray(a).save(path)


def find_cells(img, need, merge):
    """升を見つける。シートは横1列なので、マゼンタだけの縦の列を切れ目にして分ける
    （破片つなぎだと升の間が狭いシートで一体化するため）。gap px 未満の切れ目は同じ升とみなす。"""
    from cut_chapter_art import bg_mask
    from scipy import ndimage
    fg = ~bg_mask(img)
    fg = ndimage.binary_opening(fg, iterations=1)
    cols = fg.any(axis=0)
    spans, start = [], None
    for x, on in enumerate(cols):
        if on and start is None:
            start = x
        elif not on and start is not None:
            spans.append([start, x]); start = None
    if start is not None:
        spans.append([start, len(cols)])
    gap = merge  # 切れ目の最小の幅（px）
    merged = []
    for sp in spans:
        if merged and sp[0] - merged[-1][1] < gap:
            merged[-1][1] = sp[1]
        else:
            merged.append(sp)
    found = []
    for x0, x1 in merged:
        mask = np.zeros_like(fg)
        mask[:, x0:x1] = fg[:, x0:x1]
        area = int(mask.sum())
        if area < MIN_AREA:
            continue
        ys, xs = np.nonzero(mask)
        found.append(dict(box=(xs.min(), ys.min(), xs.max() + 1, ys.max() + 1), mask=mask, area=area))
    if len(found) < need:
        return None, found
    # 多すぎる時は面積の小さい物から捨てる（ゴミ）。順番は左から。捨てた物は知らせる（絵の中の切れ目で割れた可能性）
    dropped = []
    while len(found) > need:
        small = min(found, key=lambda b: b["area"])
        found.remove(small); dropped.append(small)
    return found, dropped


def cut_sheet(name, cells, check):
    src = RAW / f"{name}.png"
    if not src.exists():
        print(f"  {name}：シートが無い（飛ばす）")
        return False
    img = Image.open(src).convert("RGB")
    merge = MERGE.get(name, 24)
    keep, extra = find_cells(img, len(cells), merge)
    if keep is None:
        print(f"  !! {name}：{len(cells)}升のはずが {len(extra)}個しか見つからない")
        return False
    note = "".join(f"（捨てた塊 {b['box'][2]-b['box'][0]}x{b['box'][3]-b['box'][1]} ）" for b in extra)
    print(f"  {name}：{len(cells)}升 {note}")
    if check:
        return True
    a = np.asarray(img)
    work = WORK / name
    (work / "cut").mkdir(parents=True, exist_ok=True)
    (work / "alpha").mkdir(parents=True, exist_ok=True)
    OUT.mkdir(parents=True, exist_ok=True)
    base_scale = None   # 1つ目の升の「出力px / 元px」
    for it, (cell, code) in zip(keep, cells):
        relative = code.startswith("~")
        code = code.lstrip("~")
        keep_alpha = code.endswith("!")
        key = code.rstrip("!")
        bw, bh = it["box"][2] - it["box"][0], it["box"][3] - it["box"][1]
        if key in ("bS", "bM") and bh / max(bw, 1) >= 2.5:
            key = "bT"   # 細い弾（針・ボルト・種）は細長い弾の枠で
        box_w, box_h = BOX[key]
        x0, y0, x1, y1 = it["box"]
        pad = 12
        x0, y0 = max(0, x0 - pad), max(0, y0 - pad)
        x1, y1 = min(img.width, x1 + pad), min(img.height, y1 + pad)
        piece = a[y0:y1, x0:x1].copy()
        piece[~it["mask"][y0:y1, x0:x1]] = MAGENTA
        fname = f"{name}_{cell}.png"
        Image.fromarray(piece).save(work / "cut" / fname)
        run(TOOLS / "remove_bg.py", work / "cut" / fname, "-o", work / "alpha", "--key", "magenta", "--tolerance", "60")
        if key in THICKEN:
            thicken(work / "alpha" / fname, THICKEN[key])
        # 枠に収まるように、縦横比から高さか横幅のどちらで合わせるかを決める
        if bh / bw >= box_h / box_w:
            scale = box_h / bh
        else:
            scale = box_w / bw
        if relative and base_scale is not None:
            scale = base_scale   # 待機と同じ縮尺（大きさの差を残す）
        if base_scale is None:
            base_scale = scale
        # 切り出しには余白（pad）が付いているので、余白込みの大きさに縮尺を掛ける
        alpha_img = Image.open(work / "alpha" / fname)
        tw = max(1, round(alpha_img.width * scale)); th = max(1, round(alpha_img.height * scale))
        extra_opt = ["--keep-alpha"] if keep_alpha else []
        run(TOOLS / "pixel_snap.py", work / "alpha" / fname, "-o", OUT, "--size", f"{tw}x{th}",
            "--colors", 40, "--keep-specks", *extra_opt)
        # 余白を落とす（透明な縁を切り詰める）
        out_img = Image.open(OUT / fname).convert("RGBA")
        bbox = out_img.getbbox()
        if bbox:
            out_img.crop(bbox).save(OUT / fname)
    return True


def contact(keyword):
    """切った結果を4倍にして1枚に並べる（確認用）。"""
    files = sorted(p for p in OUT.glob("*.png") if keyword in p.name)
    if not files:
        return
    scale = 4
    cols = 6
    cell_w, cell_h = 96 * scale + 16, 96 * scale + 40
    rows = (len(files) + cols - 1) // cols
    sheet = Image.new("RGBA", (cols * cell_w, rows * cell_h), (60, 60, 60, 255))
    from PIL import ImageDraw
    d = ImageDraw.Draw(sheet)
    for i, f in enumerate(files):
        im = Image.open(f).convert("RGBA")
        im = im.resize((im.width * scale, im.height * scale), Image.Resampling.NEAREST)
        cx, cy = (i % cols) * cell_w, (i // cols) * cell_h
        sheet.alpha_composite(im, (cx + (cell_w - im.width) // 2, cy + (cell_h - 40 - im.height) // 2))
        d.text((cx + 4, cy + cell_h - 36), f"{f.stem} {Image.open(f).size}", fill=(255, 255, 255, 255))
    WORK.mkdir(parents=True, exist_ok=True)
    dst = WORK / f"contact_{keyword or 'all'}.png"
    sheet.save(dst)
    print(f"一覧：{dst}")


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("keyword", nargs="?", default="", help="名前に含む物だけ（例 ch1_）")
    ap.add_argument("--check", action="store_true", help="切らずに升の数だけ確かめる")
    ap.add_argument("--contact", action="store_true", help="切った結果の一覧（4倍）を作る")
    args = ap.parse_args()
    targets = [(n, c) for n, c in CELLS.items() if args.keyword in n]
    ok = bad = 0
    for name, cells in targets:
        if cut_sheet(name, cells, args.check):
            ok += 1
        else:
            bad += 1
    print(f"{ok}枚できた" + (f"・{bad}枚は升が合わない" if bad else ""))
    if args.contact and not args.check:
        contact(args.keyword)


if __name__ == "__main__":
    main()
