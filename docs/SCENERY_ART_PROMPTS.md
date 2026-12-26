# 背景の置き物の生成プロンプト（視点をそろえる版。2026-12-25）

背景は「置き物・地面の模様＝生成 AI ＋ 共通の仕上げ／形と陰・水・霧・動き＝コード」で作る（`docs/WORLD_DECISIONS.md`「背景を先に決める」）。

## 視点の決まり
**斜め上から見下ろす、遠近の無い 1 つのカメラ**。全部の置き物・地面・敵の足元の影がこれに合わせる。
- 地面の丸は**縦 6 割の楕円**に見える（奥行き ×0.6）。高さは **8 割**に見える（×0.8）
- 物の**上の面が必ず見える**：屋根の上・床板・杭の切り口・石の平らな上・舟の内側
- 向き（左右の回り方）は物ごとに違ってよい。見下ろす角度だけは変えない
- 光は左上の手前から。地面の影は絵に入れない（コードで付ける）
- 角度は言葉だけだとずれるので、**同じカメラで組んだ立体の下絵を必ず渡す**。下絵は `ArtSource/raw/ch2/pose/`（作る道具＝`ArtSource/work/world_c2_4/gif/make_guides.py`・`c_view.py`）

生成する時：絵を 2 枚渡す。**1 枚目＝下絵（形と角度）、2 枚目＝今の絵（質感だけ）**。
見る所：①屋根・床・切り口の上の面が、下絵と同じ広さで見えるか　②縦の柱が平行のままか（上や下へすぼまっていないか）　③下絵の丸みや灰色の粘土っぽさが残っていないか。角度がずれたら、文は変えずに作り直す

## 2 章 4 面①見張り台（生きた木。2 回目）
1 回目は「伐った丸太を組んだ台」になった（開発者「木を見張り台にしたというより、そのまま木を組み合わせて作った」）。エルフは木を伐らない。**根を張った生きた大木が枝で足場を抱え、葉の茂みが屋根になる**形に直す。1 回目の絵＝`ArtSource/raw/ch2/river_v2_watch_post_logs.png`（使わない）
見る所：①根・幹・枝・葉が 1 本の木としてつながっているか　②柱や板屋根など、伐った丸太の骨組みが無いか　③床が広く見えるか
見本：ArtSource/raw/ch2/pose/river_v2_tree_post_guide.png, ArtSource/raw/ch2/river_v2_props.png
→ `ArtSource/raw/ch2/river_v2_watch_post.png`
```
Pixel art game scenery object, ONE elven lookout made from a single LIVING TREE, on a flat magenta (#FF00FF) background, vertical image, wide empty margin on every side.
IMAGE 1 is a plain 3D block model. It defines the shape, proportions and CAMERA. Keep the trunk, the roots, the round platform, the railing with its gap, the rope ladder, the banner, the leaf crown and the rocks at the same place, the same size and the same angle as in image 1. The smooth round leaf shapes and tube branches are only placeholders: turn them into a natural tree. IMAGE 2 is only a reference for materials, colors, pixel size and level of detail.
Most important: this is ONE old living tree with roots in the ground, not a building. The tree was never cut. One thick twisted trunk rises through the middle of the platform. Its own branches bend out below and around the platform and hold it like a hand. Its own leaf crown above is the only roof. The elves only guided its growth and added a few light things.
Camera: orthographic, looking down from above at a steep angle, no perspective. The upper side of the leaf crown and the whole round floor in front of the trunk must be clearly visible.
Materials: rough bark with deep grooves, knots and moss; strong roots gripping the rocks; a dense crown of leaves in a few big clear clumps with a light upper side and a dark underside; a round floor of old fallen wood, worn smooth; a railing grown from thin living branches woven together, with a few small leaves; a rope ladder with thin wooden steps; one worn green cloth banner with a torn lower edge and one simple pale leaf emblem; mossy grey boulders. Quiet, sacred, cared for over hundreds of years. Empty: no people.
Keep large calm surfaces with clear light and shadow: detail comes from bark and leaf clumps, not from noise. Strong light from the top-left, muted natural greens and browns, a little darker than image 2, crisp square pixels, a thin dark outline.
NOT a hut, no cut log posts, no beams, no plank roof, no shingles, no square frame, no walls, no windows. NOT cute, no cartoon shine, no sparkles, no glowing lights, no lanterns, no flowers, no fruit, no face on the tree, no text, no ground, no water, no shadow on the ground, no pink or magenta tint on the object.
```

## 2 章 4 面②沈みかけた小舟
見本：ArtSource/raw/ch2/pose/river_v2_boat_guide.png, ArtSource/raw/ch2/river_boat.png
→ `ArtSource/raw/ch2/river_v2_boat.png`
```
Pixel art game scenery object, ONE small old wooden rowing boat on a flat magenta (#FF00FF) background, horizontal image, wide empty margin on every side.
IMAGE 1 is a plain 3D block model. It defines the exact shape, proportions, rotation, tilt and CAMERA. Trace it: the hull, the rim, the three seats, the flat stern and the pointed bow stay at the same place, the same size and the same angle as in image 1. IMAGE 2 is only a reference for materials, colors and level of detail: do not copy its angle or its shape.
Camera: orthographic, looking down from above at a steep angle, no perspective. The inside of the boat is clearly visible: the floor boards, the three seats, the inner side of the far wall.
Story: a boat left tied up for many years, waiting for someone who never came back; it is slowly sinking. The wood is grey-brown and weathered, with long visible grain, one cracked plank, one loose board on the floor, moss and wet dark stains growing up from the bottom edge of the hull, a coil of old rope lying in the bow, a few fallen leaves inside. The boat is empty: no oars, no people.
Keep large calm surfaces with clear light and shadow: detail comes from planks and grain, not from noise. Strong light from the top-left, muted natural colors, crisp square pixels, a thin dark outline.
NOT cute, no cartoon shine, no sparkles, no text, no water, no ripples, no mooring post, no ground, no shadow around the boat, no pink or magenta tint on the object.
```

## 2 章 4 面③小物 9 種（3×3）
見本：ArtSource/raw/ch2/pose/river_v2_props_guide.png, ArtSource/raw/ch2/river_objects.png
→ `ArtSource/raw/ch2/river_v2_props.png`
```
Pixel art game scenery sprite sheet on a flat magenta (#FF00FF) background, square image: a grid of 3 columns and 3 rows of equal cells. One group per cell, nothing touching or crossing the cell edges, wide magenta gaps between groups.
IMAGE 1 is a sheet of plain 3D block models. It defines the exact shape, position, rotation and CAMERA of every object. Trace it cell by cell. IMAGE 2 is only a reference for materials, colors and level of detail: do not copy its angles.
Camera, the same for all nine: orthographic, looking down from above at a steep angle, no perspective. A flat round top looks like an ellipse 60 percent as high as it is wide. The top surfaces must be clearly visible.
Row 1: a fallen driftwood log with broken branches, pale dry wood, moss on its upper side; a stack of flat river stones piled by hand; an old standing border stone with a simple carved leaf mark, its top face visible, moss at the foot.
Row 2: a short round wooden border stake with its cut top face and growth rings visible, one plain off-white cloth strip tied around it; tall river reeds with brown cattails; a low tuft of grass between pebbles.
Row 3: three flat stepping stones, separated, with wide flat tops that look safe to stand on, thin wet dark sides, a little moss at the edges; one mossy boulder; a few loose river pebbles.
Rocks: broad planes and small cracks, natural irregular outlines, not smooth balls. Keep large calm surfaces with clear light and shadow; detail comes from the material, not from noise. Strong light from the top-left, muted natural colors, crisp square pixels, a thin dark outline, the same pixel size in all nine cells.
NOT cute, no cartoon shine, no sparkles, no flowers, no text, no numbers, no grid lines, no water, no ground, no shadow on the ground, no pink or magenta tint on the objects.
```

## 0 章 1 面「封印跡」（2026-12-26。小物は届いた絵を使う。柱は前の絵に戻した）
決まり＝`docs/CHAPTER0_REWORK.md` §1-1。下絵を作る道具＝`Tools/scenery/c0_guides.py`。形と広さの見本＝`Tools/scenery/c0_seal.py`。
**昼のふつうの光で、灰色の石として作る**。月明かりの青・影・鎖・塩の線はコードで付けるので、絵を青くしない。

## 0 章 1 面①封印の石柱 6 種（3×2）
**使わない**（開発者「柱は前の見た目の方がイメージに合っている」→ `pillar_standing`・`pillar_leaning`・`pillar_fallen` を使う）
見る所：①柱の頭の四角い石の上の面が、下絵と同じ広さで見えるか　②6 本の太さがそろっているか　③傾きの向きが下絵と同じか　④鎖が付いていないか（鎖はコードで描く）
見本：ArtSource/raw/seal/pose/seal_v2_pillars_guide.png, ArtSource/raw/seal/pose/seal_v2_pillars_ref.png
→ `ArtSource/raw/seal/seal_v2_pillars.png`
```
Pixel art game scenery sprite sheet on a flat magenta (#FF00FF) background, horizontal image: a grid of 3 columns and 2 rows of equal cells. One object per cell, nothing touching or crossing the cell edges, wide magenta gaps between objects.
IMAGE 1 is a sheet of plain 3D block models. It defines the exact shape, position, size, tilt and CAMERA of every object. Trace it cell by cell: every pillar leans the same way and by the same amount as in image 1, and all pillars have the same thickness. IMAGE 2 is only a reference for stone material and level of detail: do not copy its shapes, its angles or its chains.
Camera, the same for all six: orthographic, looking down from above at a steep angle, no perspective. The flat square top of each standing pillar and the top of each square base must be clearly visible, as large as in image 1.
Story: these pillars held an ancient seal. The ruin sank into the sea, lay on the sea floor for hundreds of years, and was lifted up again by earthquakes. Nobody has repaired it.
Row 1: three tall fluted stone pillars that still stand but lean from earthquakes. Each has a square base, a square capital with broken corners, one plain rusted iron band around the shaft with one empty iron ring on each side. A few worn carved marks, almost gone.
Row 2: two pillars broken off low, with a rough uneven broken top and the same iron band near the base; one pillar lying on the ground, split into three round drums, with a few stone pieces.
Sea traces on all of them: small groups of pale barnacles and dry crusts only on the lowest part, worn soft edges, thin cracks, a few chips. The upper parts are cleaner.
Materials: old pale grey limestone, slightly cool, neutral daylight color. Keep large calm surfaces with clear light and shadow: detail comes from cracks and flutes, not from noise. Strong light from the top-left, muted colors, crisp square pixels, a thin dark outline, the same pixel size in all six cells.
NOT cute, no cartoon shine, no sparkles, no glowing marks, no chains, no ropes, no moss, no plants, no blue night light, no text, no numbers, no grid lines, no water, no ground, no shadow on the ground, no pink or magenta tint on the objects.
```

## 0 章 1 面②小物 9 種（3×3）
見る所：①岩棚のかけらの上の面と、手前の地層のしま模様が見えるか　②珊瑚と海藻が鮮やかな赤や桃色になっていないか（赤は敵の攻撃の色）　③祠が小さく素朴で、日本の神社に寄りすぎていないか
見本：ArtSource/raw/seal/pose/seal_v2_props_guide.png, ArtSource/raw/seal/pose/seal_v2_props_ref.png
→ `ArtSource/raw/seal/seal_v2_props.png`
```
Pixel art game scenery sprite sheet on a flat magenta (#FF00FF) background, square image: a grid of 3 columns and 3 rows of equal cells. One group per cell, nothing touching or crossing the cell edges, wide magenta gaps between groups.
IMAGE 1 is a sheet of plain 3D block models. It defines the exact shape, position, rotation and CAMERA of every object. Trace it cell by cell. IMAGE 2 is only a reference for materials and level of detail: do not copy its angles or its shapes.
Camera, the same for all nine: orthographic, looking down from above at a steep angle, no perspective. A flat round top looks like an ellipse 60 percent as high as it is wide. The top surfaces must be clearly visible.
Story: a sea floor that was lifted out of the water long ago. Everything is dry, old and pale.
Row 1: a dark sea rock with a few groups of pale barnacles; a broken piece of rock shelf pushed up at a slant, with a flat top and clearly visible layers on its front side (dark sand layers and thin pale shell layers); a dead dry branching coral, bone-white and grey, on a small stone.
Row 2: a fallen driftwood log with broken branches, pale dry grey wood; the dry skeleton of one large fish lying on its side; three old sea shells (two fan shells and one long spiral shell), worn and chipped.
Row 3: rubble of an old stone building (one round piece of a fluted pillar, two square blocks, small pieces); an old rusted iron ship anchor with a wooden crossbar, lying flat; a very small simple stone shrine made by poor villagers from rough stones, with a dark empty opening, a stone roof, and a small wooden bowl and one clay cup with a few dry flowers in front of it.
Rocks: broad planes and small cracks, natural irregular outlines, not smooth balls. Keep large calm surfaces with clear light and shadow; detail comes from the material, not from noise. Neutral daylight, cool greys and pale bone colors, dull brown rust, strong light from the top-left, muted colors, crisp square pixels, a thin dark outline, the same pixel size in all nine cells.
NOT cute, no cartoon shine, no sparkles, no bright red, orange or pink, no glowing parts, no lantern, no letters on the shrine, no blue night light, no living plants, no text, no numbers, no grid lines, no water, no ground, no shadow on the ground, no pink or magenta tint on the objects.
```
