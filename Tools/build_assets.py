"""ArtSource/raw の素材を、レシピどおりに一括で Assets/assets へ取り込む。

  背景透過（remove_bg）→ 切り出し（split_sheet）→ ドットに揃える（pixel_snap）

素材を差し替えた・大きさを変えたい時は、下の RECIPES を書き換えて実行し直す。
同じファイル名で上書きされるので、Unity側の参照はそのまま保たれる。

使い方：
    py -3 Tools/build_assets.py            # 全部
    py -3 Tools/build_assets.py tree_giant # 名前に含む物だけ
"""
import shutil
import subprocess
import sys
from pathlib import Path

ROOT = Path(__file__).resolve().parent.parent
TOOLS = ROOT / "Tools"
RAW = ROOT / "ArtSource" / "raw"
WORK = ROOT / "ArtSource" / "work"      # 途中経過（Git管理外）
ASSETS = ROOT / "Assets" / "assets"

# ─── レシピ ───
# raw    : ArtSource/raw からの相対パス
# out    : Assets/assets からの出力フォルダ
# name   : 出力名（シートは name_00, name_01 …）
# sheet  : 複数の絵が並んだシートなら True
# merge  : シートで、この距離（px）以内の破片を同じまとまりにする
# cell   : 元画像の何pxを1ドットにするか（シート向け。同じ層は同じ値で細かさを揃える）
# width  : 出力の横幅（単体の地上物向け。32px＝1マス）
# height : 出力の高さ（キャラの身長を揃える時）
# accent_dots : 縮めて消えた目・宝石を1ドットで描き足す（元画像でこのpx数以上のまとまりが対象）
# pad    : 出力の周りの透明な余白（シェーダーの外側の輪郭用）
# keep_specks : 孤立した1ドットを消さない（細い線が途切れる素材用）
# bg     : remove_bg.py に渡す引数（絵が外周まで届いて背景色の読み取りが狂う立ち絵は ["--key", "magenta", "--tolerance", "60"]）
# plain  : 出力名に _00 を付けない（スキルのアイコン・技の見た目・アクセサリ。コードが名前で探す物）
RECIPES = [
    # 地面（L1の土は不透明のシームレス画像なので、README の --split 手順で別に作る）
    dict(raw="ground/grass_sheet.png",       out="ground/L2_moss",        name="grass",       sheet=True, merge=10, cell=9, colors=24),
    dict(raw="ground/undergrowth_sheet.png", out="ground/L3_undergrowth", name="undergrowth", sheet=True, merge=5,  cell=9, colors=32, min_area=3000),
    dict(raw="ground/roots_sheet.png",       out="ground/L4_decor",       name="roots",       sheet=True, merge=10, cell=9, colors=24),
    # 地上物（画面の横幅は約5.6マス＝180px）
    dict(raw="objects/tree_giant.png",     out="objects", name="tree_giant",     width=128),
    dict(raw="objects/tree_broadleaf.png", out="objects", name="tree_broadleaf", width=96),
    dict(raw="objects/tree_dead.png",      out="objects", name="tree_dead",      width=96),
    dict(raw="objects/fern_bush.png",      out="objects", name="fern_bush",      width=72),
    dict(raw="objects/log.png",            out="objects", name="log",            width=88),
    dict(raw="objects/rock_large.png",     out="objects", name="rock_large",     width=64),
    dict(raw="objects/rock_small.png",     out="objects", name="rock_small",     width=36),
    dict(raw="objects/mushroom.png",       out="objects", name="mushroom",       width=40),
    dict(raw="objects/flower_grass.png",   out="objects", name="flower_grass",   width=32),
    # ─── 0章 封印跡（干上がった海底）。地面は ground_seal、地上物は objects_seal ───
    #   L1（塩の割れた地面）は不透明のシームレス画像なので、README の --split 手順で別に作る
    dict(raw="seal/salt_sheet.png",    out="ground_seal/L2_moss",        name="salt",    sheet=True, merge=10, cell=9, colors=24, min_area=3000),
    dict(raw="seal/seaweed_sheet.png", out="ground_seal/L3_undergrowth", name="seaweed", sheet=True, merge=10, cell=9, colors=32),
    dict(raw="seal/shells_sheet.png",  out="ground_seal/L4_decor",       name="shells",  sheet=True, merge=20, cell=9, colors=24),
    dict(raw="seal/sand_ripple_a.png", out="ground_seal/L4_decor",       name="sand_a",  cell=9, colors=24),
    dict(raw="seal/sand_ripple_b.png", out="ground_seal/L4_decor",       name="sand_b",  cell=9, colors=24),
    dict(raw="seal/dry_puddle.png",    out="ground_seal/L4_decor",       name="puddle",  cell=9, colors=24),
    dict(raw="seal/lantern_post.png",    out="objects_seal", name="lantern_post",    width=44),
    dict(raw="seal/shrine.png",          out="objects_seal", name="shrine",          width=72),
    dict(raw="seal/pillar_fallen.png",   out="objects_seal", name="pillar_fallen",   width=112, merge=120),
    dict(raw="seal/shipwreck.png",       out="objects_seal", name="shipwreck",       width=160, merge=120),
    dict(raw="seal/chain_broken.png",    out="objects_seal", name="chain_broken",    width=64,  merge=200),
    dict(raw="seal/pillar_leaning.png",  out="objects_seal", name="pillar_leaning",  width=64,  merge=120),
    dict(raw="seal/pillar_standing.png", out="objects_seal", name="pillar_standing", width=60,  merge=120),
    dict(raw="seal/driftwood.png",       out="objects_seal", name="driftwood",       width=72),
    dict(raw="seal/barnacle_rock.png",   out="objects_seal", name="barnacle_rock",   width=64),
    dict(raw="seal/coral.png",           out="objects_seal", name="coral",           width=36),
    dict(raw="seal/fish_skeleton.png",   out="objects_seal", name="fish_skeleton",   width=56),
    # 封印の魔法陣：ランダムには置かず、0章の目覚めの場所に1つだけ置く（S4）
    dict(raw="seal/seal_circle.png",     out="story",        name="seal_circle",     width=160, merge=120),
    # 敵（魔物化した姿）。以前の敵と同じ身長（31px≒1マス弱）に揃える。
    # 縮めると小さな赤い目は消えるので、accent_dots で元画像の目の位置に1ドット描き足す。
    # pad：シェーダーの外側の輪郭（1ドット）がはみ出せる余白
    # 離れたパーツ（甲冑の肩当てなど）も1体にまとめるため、merge を大きめにする
    dict(raw="enemies/armor.png",  out="enemies/armor",  name="armor",  height=31, accent_dots=40, pad=1, merge=90, min_area=500),
    dict(raw="enemies/witch.png",  out="enemies/witch",  name="witch",  height=31, accent_dots=40, pad=1, merge=90, min_area=500),
    dict(raw="enemies/archer.png", out="enemies/archer", name="archer", height=31, accent_dots=40, pad=1, merge=90, min_area=500),
    # 0章：見回り兵（脅威C）と名もなき民（脅威D）。ランタン・袖など離れたパーツもまとめる
    dict(raw="enemies/patrol.png",         out="enemies/patrol",   name="patrol",         height=31, accent_dots=40, pad=1, merge=120, min_area=500),
    dict(raw="enemies/nameless_hood.png",  out="enemies/nameless", name="nameless_hood",  height=31, accent_dots=40, pad=1, merge=120, min_area=500),
    dict(raw="enemies/nameless_straw.png", out="enemies/nameless", name="nameless_straw", height=31, accent_dots=40, pad=1, merge=120, min_area=500),
    # 名もなき民の差分（シートを4×2に切り分けた物。頭巾・麦わらと重なる2体は除いた）
    dict(raw="enemies/nameless_pot.png", out="enemies/nameless", name="nameless_pot", height=31, accent_dots=20, pad=1, merge=60, min_area=300),
    dict(raw="enemies/nameless_headband.png", out="enemies/nameless", name="nameless_headband", height=31, accent_dots=20, pad=1, merge=60, min_area=300),
    dict(raw="enemies/nameless_hair.png", out="enemies/nameless", name="nameless_hair", height=31, accent_dots=20, pad=1, merge=60, min_area=300),
    dict(raw="enemies/nameless_kerchief.png", out="enemies/nameless", name="nameless_kerchief", height=31, accent_dots=20, pad=1, merge=60, min_area=300),
    dict(raw="enemies/nameless_cap.png", out="enemies/nameless", name="nameless_cap", height=31, accent_dots=20, pad=1, merge=60, min_area=300),
    dict(raw="enemies/nameless_bandage.png", out="enemies/nameless", name="nameless_bandage", height=31, accent_dots=20, pad=1, merge=60, min_area=300),
    # 0章③：盾持ちの村人（脅威C）、見回りの長（脅威B・ボス。他の敵の1.5倍）。狩人（弓の見回り兵の体）
    dict(raw="enemies/hunter.png",          out="enemies/hunter",        name="hunter",          height=31, accent_dots=40, pad=1, merge=120, min_area=500),
    dict(raw="enemies/shield_villager.png", out="enemies/shield_villager", name="shield_villager", height=28, accent_dots=40, pad=1, merge=120, min_area=500),
    dict(raw="enemies/patrol_leader.png",   out="enemies/patrol_leader", name="patrol_leader",   height=46, accent_dots=40, pad=1, merge=120, min_area=500),
    dict(raw="weapons/crude_shield.png", out="weapons", name="crude_shield", height=100, keep_specks=True),
    # 1章（深い森と小さな村）：農民（籠）・草刈り（小柄）・牧夫（細長い）・木こり（肩幅の広い）
    dict(raw="enemies/farmer.png",       out="enemies/farmer",       name="farmer",       height=31, accent_dots=40, pad=1, merge=120, min_area=500),
    dict(raw="enemies/grass_cutter.png", out="enemies/grass_cutter", name="grass_cutter", height=26, accent_dots=30, pad=1, merge=120, min_area=500),
    dict(raw="enemies/herder.png",       out="enemies/herder",       name="herder",       height=34, accent_dots=40, pad=1, merge=120, min_area=500),
    dict(raw="enemies/woodcutter.png",   out="enemies/woodcutter",   name="woodcutter",   height=31, accent_dots=40, pad=1, merge=120, min_area=500),
    # 1章の残り：占い師・聖職者（脅威C、スキルのみ）、門番（B・中ボス）、村長（B）、魔族の動物使い（A・ボス）
    #   【仮のデザイン】1章が完成したら見直す。大きさ：門番1.3倍・村長1.2倍・動物使い1.5倍
    dict(raw="enemies/fortune_teller.png",     out="enemies/fortune_teller",     name="fortune_teller",     height=31, accent_dots=40, pad=1, merge=120, min_area=500),
    dict(raw="enemies/cleric.png",             out="enemies/cleric",             name="cleric",             height=34, accent_dots=40, pad=1, merge=120, min_area=500),
    dict(raw="enemies/village_gatekeeper.png", out="enemies/village_gatekeeper", name="village_gatekeeper", height=40, accent_dots=40, pad=1, merge=120, min_area=500),
    dict(raw="enemies/village_chief.png",      out="enemies/village_chief",      name="village_chief",      height=37, accent_dots=40, pad=1, merge=120, min_area=500),
    dict(raw="enemies/beastmaster.png",        out="enemies/beastmaster",        name="beastmaster",        height=46, accent_dots=40, pad=1, merge=120, min_area=500),
    # 動物使い（Aクラス）の立ち絵：タップ詳細・図鑑で黒塗りで出す
    dict(raw="story/beastmaster_portrait.png", out="story/portraits", name="beastmaster_portrait", width=200, keep_specks=True, merge=200),
    # 2章のボスの立ち絵（elf_prince_clone_portrait）は、透けた分身が背景の判定を乱すので、マゼンタにごく近い色だけ抜いて pixel_snap --width 240 で作った（2026-10-28）
    dict(raw="weapons/gate_spear.png",   out="weapons", name="gate_spear",   height=100, keep_specks=True),
    dict(raw="weapons/wooden_sword.png", out="weapons", name="wooden_sword", height=100, keep_specks=True),
    # 1章の武器（農具）。0章の武器と同じく高めの解像度で作り、weaponScale で縮める
    dict(raw="weapons/hoe.png",       out="weapons", name="hoe",       height=100, keep_specks=True),
    dict(raw="weapons/sickle.png",    out="weapons", name="sickle",    height=100, keep_specks=True),
    dict(raw="weapons/pitchfork.png", out="weapons", name="pitchfork", height=100, keep_specks=True),
    dict(raw="weapons/hand_axe.png",  out="weapons", name="hand_axe",  height=100, keep_specks=True),
    # 武器（0章）。細い線（弓の弦・輪郭）が消えないよう高めの解像度で作り、WeaponData.weaponScale で縮める
    #   （武器は回転するので、どのみちドットのマス目には揃わない。既存の武器画像と同じ考え方）
    #   長さ100px × 0.28 ≒ 画面で28px（見習いの弓と同じくらい）。ピボットは中央
    dict(raw="weapons/stick.png",       out="weapons", name="stick",       height=96,  keep_specks=True),
    dict(raw="weapons/stone.png",       out="weapons", name="stone",       width=26),
    dict(raw="weapons/crude_spear.png", out="weapons", name="crude_spear", height=100, keep_specks=True),
    dict(raw="weapons/crude_bow.png",   out="weapons", name="crude_bow",   height=100, keep_specks=True),
    # 1章（12ステージ版、2026-10-18）：村の地上物。大きさは「大きさの目安」に合わせる（32px＝1マス、画面の横幅≒180px）
    dict(raw="village/house_thatched.png", out="village", name="house_thatched", width=160, merge=120),
    dict(raw="village/field_plot.png",     out="village", name="field_plot",     width=160, merge=120),
    dict(raw="village/gate.png",           out="village", name="gate",           width=176, merge=160),
    dict(raw="village/well.png",           out="village", name="well",           width=72,  merge=120),
    dict(raw="village/fence.png",          out="village", name="fence",          width=72,  merge=120),
    dict(raw="village/campfire.png",       out="village", name="campfire",       width=44,  merge=80),
    # 樽と木箱（受け取った時は1枚に2つ並んでいたので、左右に分けて置いた）
    dict(raw="village/barrel.png",         out="village", name="barrel",         width=30,  merge=80),
    dict(raw="village/crate.png",          out="village", name="crate",          width=34,  merge=80),
    # 土の道（9）の地面 L2：土の道（S字・T字・曲がり・まっすぐ）。L1 は ground/village_dirt（README の NEAREST の手順）。森の L2 と同じ細かさ（9px＝1ドット）
    # 土の道の大きな絵（village/path_*.png）は使わない（2026-10-19：どのステージでも浮いて見えた）
    # 1章の地面のセット（2026-10-18）。L2〜L4 は森と同じ細かさ（9px＝1ドット）。L1 は README の NEAREST の手順で別に作る
    #   砂浜（1）：L1 ground/beach_sand
    dict(raw="beach/wet_sand_sheet.png",      out="ground_beach/L2_moss",        name="beach_wet",     sheet=True, merge=12, cell=9, colors=24, min_area=3000),
    dict(raw="beach/beach_seaweed_sheet.png", out="ground_beach/L3_undergrowth", name="beach_seaweed", sheet=True, merge=30, cell=9, colors=32),
    dict(raw="beach/beach_decor_sheet.png",   out="ground_beach/L4_decor",       name="beach_decor",   sheet=True, merge=50, cell=9, colors=24),
    #   荒れた森（2〜4）：L1 は森の土（ground/L1_base）を使う
    dict(raw="wild/dead_leaves_sheet.png",    out="ground_wild/L2_moss",         name="wild_leaves",   sheet=True, merge=40, cell=9, colors=24),
    dict(raw="wild/bramble_sheet.png",        out="ground_wild/L3_undergrowth",  name="wild_bramble",  sheet=True, merge=12, cell=9, colors=32),
    dict(raw="wild/wild_decor_sheet.png",     out="ground_wild/L4_decor",        name="wild_decor",    sheet=True, merge=30, cell=9, colors=24),
    #   畑（5）：L1 ground/farm_soil。L2（あぜ道の草）は土の道の草を使う
    dict(raw="farm/crops_sheet.png",          out="ground_farm/L3_undergrowth",  name="farm_crops",    sheet=True, merge=25, cell=9, colors=32),
    dict(raw="farm/farm_decor_sheet.png",     out="ground_farm/L4_decor",        name="farm_decor",    sheet=True, merge=40, cell=9, colors=24),
    #   村の広場・中心地（6〜8）：L1 ground/cobblestone
    dict(raw="village/paving_sheet.png",      out="ground_village/L2_moss",       name="plaza_paving",  sheet=True, merge=40, cell=9, colors=24),
    dict(raw="village/straw_sheet.png",       out="ground_village/L3_undergrowth",name="plaza_straw",   sheet=True, merge=40, cell=9, colors=24),
    dict(raw="village/village_decor_sheet.png", out="ground_village/L4_decor",    name="plaza_decor",   sheet=True, merge=15, cell=9, colors=24),
    #   土の道（9）：L1 ground/village_dirt、L2 は上の土の道4種＋道の端の草
    dict(raw="road/road_grass_sheet.png",     out="ground_road/L2_moss",          name="road_grass",    sheet=True, merge=60, cell=9, colors=24),
    dict(raw="road/road_bush_sheet.png",      out="ground_road/L3_undergrowth",   name="road_bush",     sheet=True, merge=25, cell=9, colors=32),
    dict(raw="road/road_weeds_sheet.png",     out="ground_road/L3_undergrowth",   name="road_weeds",    sheet=True, merge=25, cell=9, colors=32),
    dict(raw="road/road_decor_sheet.png",     out="ground_road/L4_decor",         name="road_decor",    sheet=True, merge=30, cell=9, colors=24),
    #   荒れた森（2〜4）の足し：明るい茂み（L3）・獣道（L2）
    dict(raw="wild/shrub_sheet.png",          out="ground_wild/L3_undergrowth",   name="wild_shrub",    sheet=True, merge=25, cell=9, colors=32),
    dict(raw="wild/trail.png",                out="ground_wild/L2_moss",          name="wild_trail",    cell=9, colors=32, merge=40),
    #   森の奥（10〜12）：L1 ground/deep_soil
    dict(raw="deep/moss_sheet.png",           out="ground_deep/L2_moss",          name="deep_moss",     sheet=True, merge=20, cell=9, colors=24),
    dict(raw="deep/fern_sheet.png",           out="ground_deep/L3_undergrowth",   name="deep_fern",     sheet=True, merge=8, cell=9, colors=32),
    dict(raw="deep/deep_decor_sheet.png",     out="ground_deep/L4_decor",         name="deep_decor",    sheet=True, merge=30, cell=9, colors=24),
    # 1章の地上物：森（荒れた森・森の奥）と海辺（砂浜）
    dict(raw="wild/thicket.png",   out="objects_wild",  name="wild_thicket",  width=96,  merge=120),
    dict(raw="wild/burrow.png",    out="objects_wild",  name="wild_burrow",   width=112, merge=120),
    dict(raw="wild/mossrock.png",  out="objects_wild",  name="wild_mossrock", width=88,  merge=120),
    dict(raw="beach/rocks.png",    out="objects_beach", name="beach_rocks",   width=112, merge=120),
    dict(raw="beach/pier.png",     out="objects_beach", name="beach_pier",    width=44,  merge=120),
    dict(raw="beach/boat.png",     out="objects_beach", name="beach_boat",    width=128, merge=120),
    dict(raw="beach/net.png",      out="objects_beach", name="beach_net",     width=128, merge=200, keep_specks=True),
    # 1章の村の地上物（2026-10-18、4回目）：柵・畑・家・教会・村長の家・市場など
    dict(raw="village/palisade_straight.png", out="village", name="palisade_straight", width=128, merge=160),
    dict(raw="village/palisade_corner.png", out="village", name="palisade_corner", width=128, merge=160),
    dict(raw="village/scarecrow.png", out="village", name="scarecrow", width=56, merge=160),
    dict(raw="village/brazier.png", out="village", name="brazier", width=40, merge=160),
    dict(raw="village/watchtower.png", out="village", name="watchtower", width=96, merge=160),
    dict(raw="village/shed.png", out="village", name="shed", width=112, merge=160),
    dict(raw="village/cart.png", out="village", name="cart", width=112, merge=160),
    dict(raw="village/haystack.png", out="village", name="haystack", width=56, merge=160),
    dict(raw="village/house_shingle.png", out="village", name="house_shingle", width=176, merge=160),
    dict(raw="village/house_cottage.png", out="village", name="house_cottage", width=128, merge=160),
    dict(raw="village/well2.png", out="village", name="well2", width=72, merge=160),
    dict(raw="village/church.png", out="village", name="church", width=160, merge=160),
    dict(raw="village/chief_house.png", out="village", name="chief_house", width=192, merge=160),
    dict(raw="village/house_tall.png", out="village", name="house_tall", width=112, merge=160),
    dict(raw="village/barrels_group.png", out="village", name="barrels_group", width=64, merge=160),
    dict(raw="village/market_stall.png", out="village", name="market_stall", width=112, merge=160),    # 1章の地上物（2026-10-18、5回目）：村の小物・土の道・森の奥（ねぐら）
    dict(raw="village/woodpile.png", out="village", name="woodpile", width=96, merge=160),
    dict(raw="village/clothesline.png", out="village", name="clothesline", width=128, merge=200, keep_specks=True),
    dict(raw="road/signpost.png", out="objects_road", name="road_signpost", width=48, merge=160),
    dict(raw="road/stump.png", out="objects_road", name="road_stump", width=72, merge=160),
    dict(raw="deep/poison_mushroom.png", out="objects_deep", name="deep_poison_mushroom", width=56, merge=160),
    dict(raw="deep/carcass.png", out="objects_deep", name="deep_carcass", width=112, merge=200, keep_specks=True),
    dict(raw="deep/roots.png", out="objects_deep", name="deep_roots", width=176, merge=200),
    dict(raw="deep/claw_rock.png", out="objects_deep", name="deep_claw_rock", width=88, merge=160),
    dict(raw="deep/bone_pile.png", out="objects_deep", name="deep_bone_pile", width=128, merge=200, keep_specks=True),
    dict(raw="deep/cave.png", out="objects_deep", name="deep_cave", width=160, merge=200),
    # ━━━ 2章（エルフの森、2026-10-28）━━━ 元の絵は ArtSource/raw/ch2/（シートは段ごとに切った物：_l2＝広い模様、_l3＝茂み、_l4＝小物）
    #   L1 は make_l1.py（README の NEAREST の手順）で別に作る。L2〜L4 は 5px＝1ドット（1章と同じくらいの大きさになる）
    #   草原（1・2）
    dict(raw="ch2/meadow_l2.png", out="ground_meadow/L2_moss",         name="c2_meadow_l2", sheet=True, merge=6, cell=5, colors=32),
    dict(raw="ch2/meadow_l3.png", out="ground_meadow/L3_undergrowth",  name="c2_meadow_l3", sheet=True, merge=6, cell=5, colors=32),
    dict(raw="ch2/meadow_l4.png", out="ground_meadow/L4_decor",        name="c2_meadow_l4", sheet=True, merge=8, cell=5, colors=32, keep_specks=True),
    #   河原（3・4）
    dict(raw="ch2/river_l2.png", out="ground_river/L2_moss",         name="c2_river_l2", sheet=True, merge=6, cell=5, colors=32),
    dict(raw="ch2/river_l3.png", out="ground_river/L3_undergrowth",  name="c2_river_l3", sheet=True, merge=6, cell=5, colors=32),
    dict(raw="ch2/river_l4.png", out="ground_river/L4_decor",        name="c2_river_l4", sheet=True, merge=8, cell=5, colors=32, keep_specks=True),
    #   苔の森（5・6・9）
    dict(raw="ch2/mossforest_l2.png", out="ground_mossforest/L2_moss",         name="c2_mossforest_l2", sheet=True, merge=6, cell=5, colors=32),
    dict(raw="ch2/mossforest_l3.png", out="ground_mossforest/L3_undergrowth",  name="c2_mossforest_l3", sheet=True, merge=6, cell=5, colors=32),
    dict(raw="ch2/mossforest_l4.png", out="ground_mossforest/L4_decor",        name="c2_mossforest_l4", sheet=True, merge=8, cell=5, colors=32, keep_specks=True),
    #   樹上の里（7・8）
    dict(raw="ch2/treetop_l2a.png", out="ground_treetop/L2_moss", name="c2_treetop_l2a", cell=5, colors=32, merge=40),
    dict(raw="ch2/treetop_l2b.png", out="ground_treetop/L2_moss", name="c2_treetop_l2b", cell=5, colors=32, merge=40),
    dict(raw="ch2/treetop_l2c.png", out="ground_treetop/L2_moss", name="c2_treetop_l2c", cell=5, colors=32, merge=40),
    dict(raw="ch2/treetop_l2d.png", out="ground_treetop/L2_moss", name="c2_treetop_l2d", cell=5, colors=32, merge=40),
    dict(raw="ch2/treetop_l3.png", out="ground_treetop/L3_undergrowth",  name="c2_treetop_l3", sheet=True, merge=6, cell=5, colors=32),
    dict(raw="ch2/treetop_l4.png", out="ground_treetop/L4_decor",        name="c2_treetop_l4", sheet=True, merge=8, cell=5, colors=32, keep_specks=True),
    #   光る苔と世界樹（10〜12）
    dict(raw="ch2/worldtree_l2a.png", out="ground_worldtree/L2_moss", name="c2_worldtree_l2a", cell=5, colors=32, merge=40),
    dict(raw="ch2/worldtree_l2b.png", out="ground_worldtree/L2_moss", name="c2_worldtree_l2b", cell=5, colors=32, merge=40),
    dict(raw="ch2/worldtree_l2c.png", out="ground_worldtree/L2_moss", name="c2_worldtree_l2c", cell=5, colors=32, merge=40),
    dict(raw="ch2/worldtree_l2d.png", out="ground_worldtree/L2_moss", name="c2_worldtree_l2d", cell=5, colors=32, merge=40),
    dict(raw="ch2/worldtree_l3.png", out="ground_worldtree/L3_undergrowth",  name="c2_worldtree_l3", sheet=True, merge=6, cell=5, colors=32),
    dict(raw="ch2/worldtree_l4.png", out="ground_worldtree/L4_decor",        name="c2_worldtree_l4", sheet=True, merge=8, cell=5, colors=32, keep_specks=True),
    #   地上物（シートから1つずつ切った物。width は出力の横幅、32px＝1マス）
    dict(raw="ch2/meadow_tree.png", out="objects_meadow", name="c2_meadow_tree", width=112, merge=40),
    dict(raw="ch2/meadow_flower_bush.png", out="objects_meadow", name="c2_meadow_flower_bush", width=112, merge=40),
    dict(raw="ch2/meadow_boulder.png", out="objects_meadow", name="c2_meadow_boulder", width=72, merge=40),
    dict(raw="ch2/meadow_rock.png", out="objects_meadow", name="c2_meadow_rock", width=32, merge=40),
    dict(raw="ch2/meadow_standing_stone.png", out="objects_meadow", name="c2_meadow_standing_stone", width=48, merge=40),
    dict(raw="ch2/meadow_signpost.png", out="objects_meadow", name="c2_meadow_signpost", width=40, merge=40),
    dict(raw="ch2/meadow_tall_grass.png", out="objects_meadow", name="c2_meadow_tall_grass", width=48, merge=40),
    dict(raw="ch2/river_driftwood.png", out="objects_river", name="c2_river_driftwood", width=112, merge=40),
    dict(raw="ch2/river_stone_stack.png", out="objects_river", name="c2_river_stone_stack", width=48, merge=40),
    dict(raw="ch2/river_post.png", out="objects_river", name="c2_river_post", width=28, merge=40),
    dict(raw="ch2/river_boat.png", out="objects_river", name="c2_river_boat", width=112, merge=40),
    dict(raw="ch2/river_reeds.png", out="objects_river", name="c2_river_reeds", width=56, merge=40),
    dict(raw="ch2/river_log_bridge.png", out="objects_river", name="c2_river_log_bridge", width=144, merge=40),
    dict(raw="ch2/river_watch_post.png", out="objects_river", name="c2_river_watch_post", width=88, merge=40),
    dict(raw="ch2/mossforest_tree.png", out="objects_mossforest", name="c2_mossforest_tree", width=112, merge=40),
    dict(raw="ch2/mossforest_fallen_log.png", out="objects_mossforest", name="c2_mossforest_fallen_log", width=128, merge=40),
    dict(raw="ch2/mossforest_giant_mushroom.png", out="objects_mossforest", name="c2_mossforest_giant_mushroom", width=96, merge=40),
    dict(raw="ch2/mossforest_fern.png", out="objects_mossforest", name="c2_mossforest_fern", width=72, merge=40),
    dict(raw="ch2/mossforest_hollow_stump.png", out="objects_mossforest", name="c2_mossforest_hollow_stump", width=56, merge=40),
    dict(raw="ch2/mossforest_glow_flowers.png", out="objects_mossforest", name="c2_mossforest_glow_flowers", width=48, merge=40),
    dict(raw="ch2/mossforest_vine_rock.png", out="objects_mossforest", name="c2_mossforest_vine_rock", width=72, merge=40),
    dict(raw="ch2/treetop_treehouse.png", out="objects_treetop", name="c2_treetop_treehouse", width=176, merge=40),
    dict(raw="ch2/treetop_rope_bridge.png", out="objects_treetop", name="c2_treetop_rope_bridge", width=144, merge=40),
    dict(raw="ch2/treetop_lookout.png", out="objects_treetop", name="c2_treetop_lookout", width=96, merge=40),
    dict(raw="ch2/treetop_lantern.png", out="objects_treetop", name="c2_treetop_lantern", width=40, merge=40),
    dict(raw="ch2/treetop_banner.png", out="objects_treetop", name="c2_treetop_banner", width=44, merge=40),
    dict(raw="ch2/treetop_barrels.png", out="objects_treetop", name="c2_treetop_barrels", width=96, merge=40),
    dict(raw="ch2/worldtree_arch_root.png", out="objects_worldtree", name="c2_worldtree_arch_root", width=160, merge=40),
    dict(raw="ch2/worldtree_moss_rock.png", out="objects_worldtree", name="c2_worldtree_moss_rock", width=72, merge=40),
    dict(raw="ch2/worldtree_seed_pod.png", out="objects_worldtree", name="c2_worldtree_seed_pod", width=64, merge=40),
    dict(raw="ch2/worldtree_shrine.png", out="objects_worldtree", name="c2_worldtree_shrine", width=80, merge=40),
    dict(raw="ch2/worldtree_pool.png", out="objects_worldtree", name="c2_worldtree_pool", width=96, merge=40),
    dict(raw="ch2/worldtree_golden_flowers.png", out="objects_worldtree", name="c2_worldtree_golden_flowers", width=56, merge=40),
    dict(raw="ch2/worldtree_trunk.png", out="objects_worldtree", name="c2_worldtree_trunk", width=176, merge=40),
    dict(raw="ch2/treetop_shrine.png", out="objects_treetop", name="c2_treetop_shrine", width=80, merge=40),
    # ━━━ 3章（ドワーフの鉱山、2026-10-30）━━━ 元の絵は ArtSource/raw/ch3/（シートは段ごとに切った物：_l2＝広い模様、_l3＝茂みや小物の山、_l4＝小さな飾り）
    #   L1 は make_l1.py で別に作る。渓谷（1・2）・鉱山（3・4・11）・洞窟（5・6）・鍛冶の街（7・8・10）・溶鉱炉（9・12）
    dict(raw="ch3/canyon_l2.png", out="ground_canyon/L2_moss", name="c3_canyon_l2", sheet=True, merge=6, cell=5, colors=32),
    dict(raw="ch3/canyon_l3.png", out="ground_canyon/L3_undergrowth", name="c3_canyon_l3", sheet=True, merge=6, cell=5, colors=32),
    dict(raw="ch3/canyon_l4.png", out="ground_canyon/L4_decor", name="c3_canyon_l4", sheet=True, merge=16, cell=5, colors=32, keep_specks=True),
    dict(raw="ch3/mine_l2.png", out="ground_mine/L2_moss", name="c3_mine_l2", sheet=True, merge=6, cell=5, colors=32),
    dict(raw="ch3/mine_l3.png", out="ground_mine/L3_undergrowth", name="c3_mine_l3", sheet=True, merge=6, cell=5, colors=32),
    dict(raw="ch3/mine_l4.png", out="ground_mine/L4_decor", name="c3_mine_l4", sheet=True, merge=8, cell=5, colors=32, keep_specks=True),
    dict(raw="ch3/cave_l2.png", out="ground_cave/L2_moss", name="c3_cave_l2", sheet=True, merge=6, cell=5, colors=32),
    dict(raw="ch3/cave_l3.png", out="ground_cave/L3_undergrowth", name="c3_cave_l3", sheet=True, merge=6, cell=5, colors=32),
    dict(raw="ch3/cave_l4.png", out="ground_cave/L4_decor", name="c3_cave_l4", sheet=True, merge=8, cell=5, colors=32, keep_specks=True),
    dict(raw="ch3/forgetown_l2.png", out="ground_forgetown/L2_moss", name="c3_forgetown_l2", sheet=True, merge=6, cell=5, colors=32),
    dict(raw="ch3/forgetown_l3.png", out="ground_forgetown/L3_undergrowth", name="c3_forgetown_l3", sheet=True, merge=6, cell=5, colors=32),
    dict(raw="ch3/forgetown_l4.png", out="ground_forgetown/L4_decor", name="c3_forgetown_l4", sheet=True, merge=8, cell=5, colors=32, keep_specks=True),
    dict(raw="ch3/smelter_l2.png", out="ground_smelter/L2_moss", name="c3_smelter_l2", sheet=True, merge=6, cell=5, colors=32),
    dict(raw="ch3/smelter_l3.png", out="ground_smelter/L3_undergrowth", name="c3_smelter_l3", sheet=True, merge=6, cell=5, colors=32),
    dict(raw="ch3/smelter_l4.png", out="ground_smelter/L4_decor", name="c3_smelter_l4", sheet=True, merge=8, cell=5, colors=32, keep_specks=True),
    #   地上物（シートから1つずつ切った物。ArtSource/raw/ch3/<地面>_<名前>.png）
    dict(raw="ch3/canyon_rock_pillar.png", out="objects_canyon", name="c3_canyon_rock_pillar", width=64, merge=40),
    dict(raw="ch3/canyon_boulder.png", out="objects_canyon", name="c3_canyon_boulder", width=88, merge=40),
    dict(raw="ch3/canyon_rock.png", out="objects_canyon", name="c3_canyon_rock", width=36, merge=40),
    dict(raw="ch3/canyon_dead_tree.png", out="objects_canyon", name="c3_canyon_dead_tree", width=88, merge=40),
    dict(raw="ch3/canyon_waymarker.png", out="objects_canyon", name="c3_canyon_waymarker", width=40, merge=40),
    dict(raw="ch3/canyon_rope_post.png", out="objects_canyon", name="c3_canyon_rope_post", width=72, merge=40),
    dict(raw="ch3/canyon_thorn_bush.png", out="objects_canyon", name="c3_canyon_thorn_bush", width=56, merge=40),
    dict(raw="ch3/mine_ore_cart.png", out="objects_mine", name="c3_mine_ore_cart", width=72, merge=40),
    dict(raw="ch3/mine_timber_frame.png", out="objects_mine", name="c3_mine_timber_frame", width=128, merge=40),
    dict(raw="ch3/mine_lantern_post.png", out="objects_mine", name="c3_mine_lantern_post", width=48, merge=40),
    dict(raw="ch3/mine_crates.png", out="objects_mine", name="c3_mine_crates", width=64, merge=40),
    dict(raw="ch3/mine_ore_pile.png", out="objects_mine", name="c3_mine_ore_pile", width=56, merge=40),
    dict(raw="ch3/mine_watch_tower.png", out="objects_mine", name="c3_mine_watch_tower", width=80, merge=40),
    dict(raw="ch3/mine_wheelbarrow.png", out="objects_mine", name="c3_mine_wheelbarrow", width=64, merge=40),
    dict(raw="ch3/cave_crystal_cluster.png", out="objects_cave", name="c3_cave_crystal_cluster", width=88, merge=40),
    dict(raw="ch3/cave_stalagmite.png", out="objects_cave", name="c3_cave_stalagmite", width=48, merge=40),
    dict(raw="ch3/cave_rune_pillar.png", out="objects_cave", name="c3_cave_rune_pillar", width=44, merge=40),
    dict(raw="ch3/cave_glow_mushrooms.png", out="objects_cave", name="c3_cave_glow_mushrooms", width=64, merge=40),
    dict(raw="ch3/cave_crystal_rock.png", out="objects_cave", name="c3_cave_crystal_rock", width=80, merge=40),
    dict(raw="ch3/cave_pond.png", out="objects_cave", name="c3_cave_pond", width=112, merge=40),
    dict(raw="ch3/cave_stone_arch.png", out="objects_cave", name="c3_cave_stone_arch", width=104, merge=40),
    dict(raw="ch3/forgetown_chimney.png", out="objects_forgetown", name="c3_forgetown_chimney", width=64, merge=40),
    dict(raw="ch3/forgetown_anvil.png", out="objects_forgetown", name="c3_forgetown_anvil", width=64, merge=40),
    dict(raw="ch3/forgetown_weapon_rack.png", out="objects_forgetown", name="c3_forgetown_weapon_rack", width=80, merge=40),
    dict(raw="ch3/forgetown_ale_barrels.png", out="objects_forgetown", name="c3_forgetown_ale_barrels", width=72, merge=40),
    dict(raw="ch3/forgetown_lamp_post.png", out="objects_forgetown", name="c3_forgetown_lamp_post", width=36, merge=40),
    dict(raw="ch3/forgetown_banner.png", out="objects_forgetown", name="c3_forgetown_banner", width=44, merge=40),
    dict(raw="ch3/forgetown_workshop.png", out="objects_forgetown", name="c3_forgetown_workshop", width=176, merge=40),
    dict(raw="ch3/smelter_crucible.png", out="objects_smelter", name="c3_smelter_crucible", width=80, merge=40),
    dict(raw="ch3/smelter_ingots.png", out="objects_smelter", name="c3_smelter_ingots", width=56, merge=40),
    dict(raw="ch3/smelter_bellows.png", out="objects_smelter", name="c3_smelter_bellows", width=88, merge=40),
    dict(raw="ch3/smelter_slag_pile.png", out="objects_smelter", name="c3_smelter_slag_pile", width=56, merge=40),
    dict(raw="ch3/smelter_chain_frame.png", out="objects_smelter", name="c3_smelter_chain_frame", width=88, merge=40),
    dict(raw="ch3/smelter_dwarf_statue.png", out="objects_smelter", name="c3_smelter_dwarf_statue", width=96, merge=40),
    dict(raw="ch3/smelter_brazier.png", out="objects_smelter", name="c3_smelter_brazier", width=72, merge=40),
    # ━━━ 4章（蒸気機関の雪国、2026-11-02）━━━ 元の絵は ArtSource/raw/ch4/（Tools/cut_chapter_art.py 4 で切った物。L1 もそこで作る）
    #   地面の飾り（元のシートが 1024px なので、3章より細かく 4px＝1ドット）
    dict(raw="ch4/snowfield_l2.png", out="ground_snowfield/L2_moss", name="c4_snowfield_l2", sheet=True, merge=6, cell=4, colors=32),
    dict(raw="ch4/snowfield_l3.png", out="ground_snowfield/L3_undergrowth", name="c4_snowfield_l3", sheet=True, merge=6, cell=4, colors=32),
    dict(raw="ch4/snowfield_l4.png", out="ground_snowfield/L4_decor", name="c4_snowfield_l4", sheet=True, merge=8, cell=4, colors=32, keep_specks=True),
    dict(raw="ch4/steam_town_l2.png", out="ground_steam_town/L2_moss", name="c4_steam_town_l2", sheet=True, merge=6, cell=4, colors=32),
    dict(raw="ch4/steam_town_l3.png", out="ground_steam_town/L3_undergrowth", name="c4_steam_town_l3", sheet=True, merge=6, cell=4, colors=32),
    dict(raw="ch4/steam_town_l4.png", out="ground_steam_town/L4_decor", name="c4_steam_town_l4", sheet=True, merge=8, cell=4, colors=32, keep_specks=True),
    dict(raw="ch4/railway_l2.png", out="ground_railway/L2_moss", name="c4_railway_l2", sheet=True, merge=6, cell=4, colors=32),
    dict(raw="ch4/railway_l3.png", out="ground_railway/L3_undergrowth", name="c4_railway_l3", sheet=True, merge=6, cell=4, colors=32),
    dict(raw="ch4/railway_l4.png", out="ground_railway/L4_decor", name="c4_railway_l4", sheet=True, merge=8, cell=4, colors=32, keep_specks=True),
    dict(raw="ch4/factory_l2.png", out="ground_factory/L2_moss", name="c4_factory_l2", sheet=True, merge=6, cell=4, colors=32),
    dict(raw="ch4/factory_l3.png", out="ground_factory/L3_undergrowth", name="c4_factory_l3", sheet=True, merge=6, cell=4, colors=32),
    dict(raw="ch4/factory_l4.png", out="ground_factory/L4_decor", name="c4_factory_l4", sheet=True, merge=8, cell=4, colors=32, keep_specks=True),
    dict(raw="ch4/laboratory_l2.png", out="ground_laboratory/L2_moss", name="c4_laboratory_l2", sheet=True, merge=6, cell=4, colors=32),
    dict(raw="ch4/laboratory_l3.png", out="ground_laboratory/L3_undergrowth", name="c4_laboratory_l3", sheet=True, merge=6, cell=4, colors=32),
    dict(raw="ch4/laboratory_l4.png", out="ground_laboratory/L4_decor", name="c4_laboratory_l4", sheet=True, merge=8, cell=4, colors=32, keep_specks=True),
    #   地上物（1つずつ。width は出力の横幅、32px＝1マス）
    dict(raw="ch4/snowfield_pine.png", out="objects_snowfield", name="c4_snowfield_pine", width=96, merge=40),
    dict(raw="ch4/snowfield_boulder.png", out="objects_snowfield", name="c4_snowfield_boulder", width=88, merge=40),
    dict(raw="ch4/snowfield_rock.png", out="objects_snowfield", name="c4_snowfield_rock", width=36, merge=40),
    dict(raw="ch4/snowfield_fence.png", out="objects_snowfield", name="c4_snowfield_fence", width=80, merge=40),
    dict(raw="ch4/snowfield_lamp_post.png", out="objects_snowfield", name="c4_snowfield_lamp_post", width=36, merge=40),
    dict(raw="ch4/snowfield_cart.png", out="objects_snowfield", name="c4_snowfield_cart", width=88, merge=40),
    dict(raw="ch4/snowfield_snow_pile.png", out="objects_snowfield", name="c4_snowfield_snow_pile", width=56, merge=40),
    dict(raw="ch4/steam_town_chimney.png", out="objects_steam_town", name="c4_steam_town_chimney", width=56, merge=40),
    dict(raw="ch4/steam_town_street_lamp.png", out="objects_steam_town", name="c4_steam_town_street_lamp", width=36, merge=40),
    dict(raw="ch4/steam_town_crates.png", out="objects_steam_town", name="c4_steam_town_crates", width=64, merge=40),
    dict(raw="ch4/steam_town_pressure_tank.png", out="objects_steam_town", name="c4_steam_town_pressure_tank", width=80, merge=40),
    dict(raw="ch4/steam_town_gear_sign.png", out="objects_steam_town", name="c4_steam_town_gear_sign", width=56, merge=40),
    dict(raw="ch4/steam_town_house.png", out="objects_steam_town", name="c4_steam_town_house", width=176, merge=40),
    dict(raw="ch4/steam_town_pipe_junction.png", out="objects_steam_town", name="c4_steam_town_pipe_junction", width=72, merge=40),
    dict(raw="ch4/railway_signal_post.png", out="objects_railway", name="c4_railway_signal_post", width=44, merge=40),
    dict(raw="ch4/railway_water_tower.png", out="objects_railway", name="c4_railway_water_tower", width=128, merge=40),
    dict(raw="ch4/railway_coal_pile.png", out="objects_railway", name="c4_railway_coal_pile", width=72, merge=40),
    dict(raw="ch4/railway_snow_rock.png", out="objects_railway", name="c4_railway_snow_rock", width=64, merge=40),
    dict(raw="ch4/railway_sleeper_stack.png", out="objects_railway", name="c4_railway_sleeper_stack", width=80, merge=40),
    dict(raw="ch4/railway_pine.png", out="objects_railway", name="c4_railway_pine", width=80, merge=40),
    dict(raw="ch4/railway_switch_lever.png", out="objects_railway", name="c4_railway_switch_lever", width=56, merge=40),
    dict(raw="ch4/factory_boiler.png", out="objects_factory", name="c4_factory_boiler", width=112, merge=40),
    dict(raw="ch4/factory_conveyor.png", out="objects_factory", name="c4_factory_conveyor", width=128, merge=40),
    dict(raw="ch4/factory_crane.png", out="objects_factory", name="c4_factory_crane", width=128, merge=40),
    dict(raw="ch4/factory_iron_plates.png", out="objects_factory", name="c4_factory_iron_plates", width=72, merge=40),
    dict(raw="ch4/factory_toolbox_cart.png", out="objects_factory", name="c4_factory_toolbox_cart", width=64, merge=40),
    dict(raw="ch4/factory_giant_gear.png", out="objects_factory", name="c4_factory_giant_gear", width=88, merge=40),
    dict(raw="ch4/factory_furnace.png", out="objects_factory", name="c4_factory_furnace", width=72, merge=40),
    dict(raw="ch4/laboratory_tesla_coil.png", out="objects_laboratory", name="c4_laboratory_tesla_coil", width=104, merge=40),
    dict(raw="ch4/laboratory_glass_tank.png", out="objects_laboratory", name="c4_laboratory_glass_tank", width=64, merge=40),
    dict(raw="ch4/laboratory_lab_desk.png", out="objects_laboratory", name="c4_laboratory_lab_desk", width=96, merge=40),
    dict(raw="ch4/laboratory_crystal_pillar.png", out="objects_laboratory", name="c4_laboratory_crystal_pillar", width=40, merge=40),
    dict(raw="ch4/laboratory_cable_spool.png", out="objects_laboratory", name="c4_laboratory_cable_spool", width=64, merge=40),
    dict(raw="ch4/laboratory_broken_capsule.png", out="objects_laboratory", name="c4_laboratory_broken_capsule", width=88, merge=40),
    dict(raw="ch4/laboratory_telescope.png", out="objects_laboratory", name="c4_laboratory_telescope", width=80, merge=40),
    #   武器（高さをそろえる。Tools/cut_chapter_art.py 4 で raw/ch4/weapons/cut/ に切った物）
    dict(raw="ch4/weapons/cut/grapple_gun.png", out="weapons", name="c4_grapple_gun", height=80, merge=40),
    dict(raw="ch4/weapons/cut/steam_pile.png", out="weapons", name="c4_steam_pile", height=90, merge=40),
    dict(raw="ch4/weapons/cut/chainsaw.png", out="weapons", name="c4_chainsaw", height=90, merge=40),
    dict(raw="ch4/weapons/cut/ram_cannon.png", out="weapons", name="c4_ram_cannon", height=80, merge=40),
    dict(raw="ch4/weapons/cut/long_rifle.png", out="weapons", name="c4_long_rifle", height=100, merge=40),
    dict(raw="ch4/weapons/cut/gear_launcher.png", out="weapons", name="c4_gear_launcher", height=80, merge=40),
    dict(raw="ch4/weapons/cut/lightning_coil.png", out="weapons", name="c4_lightning_coil", height=96, merge=40),
    dict(raw="ch4/weapons/cut/frost_mine.png", out="weapons", name="c4_frost_mine", height=56, merge=40),
    dict(raw="ch4/weapons/cut/clockwork_soldier.png", out="weapons", name="c4_clockwork_soldier", height=64, merge=40),
    dict(raw="ch4/weapons/cut/steam_vent.png", out="weapons", name="c4_steam_vent", height=80, merge=40),
    dict(raw="ch4/weapons/cut/lightning_rod.png", out="weapons", name="c4_lightning_rod", height=96, merge=40),
    dict(raw="ch4/weapons/cut/alchemist_twin_swords.png", out="weapons", name="c4_alchemist_twin_swords", height=90, merge=40),
    dict(raw="ch4/weapons/cut/great_pile_driver.png", out="weapons", name="c4_great_pile_driver", height=100, merge=40),
    dict(raw="ch4/weapons/cut/great_discharge.png", out="weapons", name="c4_great_discharge", height=100, merge=40),
    #   スキルのアイコン（Assets/assets/skills/icons_ch4/<名前>.png）
    dict(raw="ch4/skills/cut/OverheatFurnace.png", out="skills/icons_ch4", name="c4_icon_OverheatFurnace", file="OverheatFurnace", plain=True, width=70, merge=40),
    dict(raw="ch4/skills/cut/BoilerDoll.png", out="skills/icons_ch4", name="c4_icon_BoilerDoll", file="BoilerDoll", plain=True, width=70, merge=40),
    dict(raw="ch4/skills/cut/ScoutDrone.png", out="skills/icons_ch4", name="c4_icon_ScoutDrone", file="ScoutDrone", plain=True, width=70, merge=40),
    dict(raw="ch4/skills/cut/BlizzardVeil.png", out="skills/icons_ch4", name="c4_icon_BlizzardVeil", file="BlizzardVeil", plain=True, width=70, merge=40),
    dict(raw="ch4/skills/cut/RecoilCannon.png", out="skills/icons_ch4", name="c4_icon_RecoilCannon", file="RecoilCannon", plain=True, width=70, merge=40),
    dict(raw="ch4/skills/cut/OrbitExpander.png", out="skills/icons_ch4", name="c4_icon_OrbitExpander", file="OrbitExpander", plain=True, width=70, merge=40),
    dict(raw="ch4/skills/cut/MirrorCharge.png", out="skills/icons_ch4", name="c4_icon_MirrorCharge", file="MirrorCharge", plain=True, width=70, merge=40),
    dict(raw="ch4/skills/cut/GrandExperiment.png", out="skills/icons_ch4", name="c4_icon_GrandExperiment", file="GrandExperiment", plain=True, width=70, merge=40),
    #   壊す置物・技の見た目（effects/ch4/）とアクセサリ（accessories/）
    dict(raw="ch4/special/cut/steam_valve.png", out="effects/ch4", name="c4_fx_steam_valve", file="steam_valve", plain=True, width=52, merge=40),
    dict(raw="ch4/special/cut/steam_valve_broken.png", out="effects/ch4", name="c4_fx_steam_valve_broken", file="steam_valve_broken", plain=True, width=52, merge=40),
    dict(raw="ch4/special/cut/lightning_pillar.png", out="effects/ch4", name="c4_fx_lightning_pillar", file="lightning_pillar", plain=True, width=40, merge=40),
    dict(raw="ch4/special/cut/lightning_pillar_broken.png", out="effects/ch4", name="c4_fx_lightning_pillar_broken", file="lightning_pillar_broken", plain=True, width=40, merge=40),
    dict(raw="ch4/special/cut/boiler_doll.png", out="effects/ch4", name="c4_fx_boiler_doll", file="boiler_doll", plain=True, width=40, merge=40),
    dict(raw="ch4/special/cut/scout_drone.png", out="effects/ch4", name="c4_fx_scout_drone", file="scout_drone", plain=True, width=44, merge=40),
    dict(raw="ch4/special/cut/steam_stake.png", out="effects/ch4", name="c4_fx_steam_stake", file="steam_stake", plain=True, width=28, merge=40),
    dict(raw="ch4/special/cut/frost_mine_placed.png", out="effects/ch4", name="c4_fx_frost_mine_placed", file="frost_mine_placed", plain=True, width=48, merge=40),
    dict(raw="ch4/special/cut/vial_burst.png", out="effects/ch4", name="c4_fx_vial_burst", file="vial_burst", plain=True, width=44, merge=40),
    dict(raw="ch4/special/cut/aiming_goggles.png", out="accessories", name="c4_acc_aiming_goggles", file="aiming_goggles", plain=True, width=48, merge=40),
    dict(raw="ch4/special/cut/spare_gear.png", out="accessories", name="c4_acc_spare_gear", file="spare_gear", plain=True, width=48, merge=40),
    #   立ち絵（タップ詳細・図鑑。3章のドワーフの王は、前の取り込みで全部透明になっていたので一緒に作り直す）
    dict(raw="story/dwarf_king_portrait.png", out="story/portraits", name="dwarf_king_portrait", file="dwarf_king_portrait", plain=True, bg=["--key", "magenta", "--tolerance", "60"], width=240, keep_specks=True, merge=200),
    dict(raw="story/elf_science_queen_portrait.png", out="story/portraits", name="elf_science_queen_portrait", file="elf_science_queen_portrait", plain=True, bg=["--key", "magenta", "--tolerance", "60"], width=200, keep_specks=True, merge=200),
    dict(raw="story/elf_prince_portrait.png", out="story/portraits", name="elf_prince_portrait", file="elf_prince_portrait", plain=True, bg=["--key", "magenta", "--tolerance", "60"], width=200, keep_specks=True, merge=200),
    #   ステージの詳細の絵（100ドット幅。Resources/UI/Stages/）
    dict(raw="stages/ch4_blizzard_field.png", out="../Resources/UI/Stages", name="ch4_blizzard_field", file="ch4_blizzard_field", plain=True, width=100, merge=200),
    dict(raw="stages/ch4_city_gate.png", out="../Resources/UI/Stages", name="ch4_city_gate", file="ch4_city_gate", plain=True, width=100, merge=200),
    dict(raw="stages/ch4_engine_depot.png", out="../Resources/UI/Stages", name="ch4_engine_depot", file="ch4_engine_depot", plain=True, width=100, merge=200),
    dict(raw="stages/ch4_experiment_hall.png", out="../Resources/UI/Stages", name="ch4_experiment_hall", file="ch4_experiment_hall", plain=True, width=100, merge=200),
    dict(raw="stages/ch4_frozen_canal.png", out="../Resources/UI/Stages", name="ch4_frozen_canal", file="ch4_frozen_canal", plain=True, width=100, merge=200),
    dict(raw="stages/ch4_frozen_factory.png", out="../Resources/UI/Stages", name="ch4_frozen_factory", file="ch4_frozen_factory", plain=True, width=100, merge=200),
    dict(raw="stages/ch4_gear_plaza.png", out="../Resources/UI/Stages", name="ch4_gear_plaza", file="ch4_gear_plaza", plain=True, width=100, merge=200),
    dict(raw="stages/ch4_lab_wall.png", out="../Resources/UI/Stages", name="ch4_lab_wall", file="ch4_lab_wall", plain=True, width=100, merge=200),
    dict(raw="stages/ch4_mountain_railway.png", out="../Resources/UI/Stages", name="ch4_mountain_railway", file="ch4_mountain_railway", plain=True, width=100, merge=200),
    dict(raw="stages/ch4_polar_pass.png", out="../Resources/UI/Stages", name="ch4_polar_pass", file="ch4_polar_pass", plain=True, width=100, merge=200),
    dict(raw="stages/ch4_research_tower.png", out="../Resources/UI/Stages", name="ch4_research_tower", file="ch4_research_tower", plain=True, width=100, merge=200),
    dict(raw="stages/ch4_workshop_street.png", out="../Resources/UI/Stages", name="ch4_workshop_street", file="ch4_workshop_street", plain=True, width=100, merge=200),
]


def run(*args):
    subprocess.run([sys.executable, *map(str, args)], check=True, stdout=subprocess.DEVNULL)


def build(r):
    name = r["name"]
    work = WORK / name
    shutil.rmtree(work, ignore_errors=True)
    (work / "pieces").mkdir(parents=True)

    run(TOOLS / "remove_bg.py", RAW / r["raw"], "-o", work, *r.get("bg", []))
    keyed = work / Path(r["raw"]).with_suffix(".png").name

    if r.get("sheet"):
        run(TOOLS / "split_sheet.py", keyed, "-o", work / "pieces", "--prefix", name,
            "--merge", r.get("merge", 10), "--min-area", r.get("min_area", 400))
    else:
        # 単体の絵：余白を切り詰め、離れたゴミを捨てる（出力名は name_00）
        run(TOOLS / "split_sheet.py", keyed, "-o", work / "pieces", "--prefix", name,
            "--merge", r.get("merge", 40), "--min-area", r.get("min_area", 2000))

    if "cell" in r:
        size_opt = ["--cell", r["cell"]]
    elif "height" in r:
        size_opt = ["--height", r["height"]]
    else:
        size_opt = ["--width", r["width"]]
    extra = []
    if r.get("accent_dots"):
        extra += ["--accent-dots", r["accent_dots"]]
    if r.get("pad"):
        extra += ["--pad", r["pad"]]
    if r.get("keep_specks"):
        extra += ["--keep-specks"]
    out_dir = ASSETS / r["out"]

    # シートは数が変わることがあるので、古い分を消してから出力する（.metaは残す＝参照を保つ）
    if r.get("sheet"):
        for old in out_dir.glob(f"{name}_*.png"):
            old.unlink()

    run(TOOLS / "pixel_snap.py", work / "pieces", "-o", out_dir, *size_opt,
        "--colors", r.get("colors", 40), "--accent", r.get("accent", 0), *extra)

    if r.get("plain"):
        made = out_dir / f"{name}_00.png"
        made.replace(out_dir / f"{r.get('file', name)}.png")

    count = len(list((work / "pieces").glob("*.png")))
    print(f"[build_assets] {name}：{count}枚 -> Assets/assets/{r['out']}")


def main():
    keyword = sys.argv[1] if len(sys.argv) > 1 else ""
    targets = [r for r in RECIPES if keyword in r["name"]]
    if not targets:
        raise SystemExit(f"「{keyword}」に一致するレシピがありません")
    for r in targets:
        build(r)


if __name__ == "__main__":
    main()
