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

## 1 章 2・3 面の森（2026-12-26）
**★ 不採用（2026-12-26）。昼の森はコードで描く（`docs/STAGE_QUALITY_REVIEW.md`「昼の森の木」）**
開発者「木などの生成物はこっちでイラスト生成した方がよさそう」。2 章 4 面と同じ分け方にする：**木・茂み・倒木・岩＝生成した絵／地面・道・草・光・影・霧＝コード**。
下絵を作る道具＝`Tools/scenery/c1_forest_guides.py`。5 枚とも、2 面「荒れた森」と 3 面「けもの道」の両方で使う（①②③は 4〜12 面の森でも使い回せる）。
- 1 枚目＝下絵（形と角度）、2 枚目＝質感の見本（2 章 4 面の絵から、エルフの足場・印・布を外した物）
- **昼のふつうの光で作る**。朝の色・木漏れ日・地面の影はコードで付ける
- 赤・桃色・紫の花や実は入れない（赤は敵の攻撃の色）
- 作る順番のおすすめ：① → ③ → ② → ④ → ⑤。①の絵が決まったら、②〜⑤の 2 枚目を①の絵に替えると、もっとそろう

## 1 章の森①木 6 種（3×2）
一番大事な 1 枚。左右の森は、ほとんどこの 6 本でできる。
見る所：①葉が 1 枚ずつの形に見え、大きなかたまりに分かれているか　②葉の上の面が、下絵と同じ広さで見えるか　③6 本のドットの細かさがそろっているか　④根が地面をつかむ形か（平らに切れていないか）
見本：ArtSource/raw/forest/pose/forest_trees_guide.png, ArtSource/raw/forest/pose/forest_ref_tree.png
→ `ArtSource/raw/forest/forest_trees.png`
```
Pixel art game scenery sprite sheet on a flat magenta (#FF00FF) background, horizontal image: a grid of 3 columns and 2 rows of equal cells. One tree per cell, nothing touching or crossing the cell edges, wide magenta gaps between trees.
IMAGE 1 is a sheet of plain 3D block models. It defines the exact position, size, trunk direction, crown size and CAMERA of every tree. Trace it cell by cell. The smooth round balls and tubes are only placeholders: turn them into natural leaves, bark and roots. IMAGE 2 is only a reference for leaf shape, bark, colors, pixel size and level of detail: do not copy its layout.
Camera, the same for all six: orthographic, looking down from above at a steep angle, no perspective. The upper side of every leaf crown is clearly visible, and the crown hides the top of the trunk.
Story: an old wild forest on an island that is shaken by earthquakes. Nobody has cut or cared for these trees for many years. They are strong, heavy and a little crooked.
Row 1: a broad round tree; a taller tree with a long bare trunk and a smaller crown; a tree leaning to the left, pushed by earthquakes, with its roots pulled tight on the right side.
Row 2: a very old thick tree with heavy roots spreading wide; a young tree with two thin trunks growing from one root and two separate crowns; a low full tree whose crown hides almost the whole trunk.
Leaves: broad leaves drawn as single readable leaf shapes, overlapping like roof tiles, gathered into 4 to 7 big clear clumps per crown. Each clump has a light upper-left side and a dark underside, with deep dark gaps between clumps. Bark: rough, with long deep vertical grooves, a few knots, moss near the base. Roots grip the ground and taper away; a few small grass blades and pebbles only at the foot.
Colors: muted olive and natural greens, a little darker and less yellow than image 2; grey-brown bark. Keep large calm surfaces with clear light and shadow in 4 or 5 flat tones: detail comes from leaf shapes and bark, not from noise. Strong neutral daylight from the top-left, crisp square pixels, a thin dark outline, the same pixel size in all six cells.
NOT cute, no smooth green balls, no blurry shading, no cartoon shine, no sparkles, no flowers, no fruit, no autumn red or orange leaves, no faces, no claw marks, no animals, no banners, no platforms, no text, no numbers, no grid lines, no ground, no shadow on the ground, no pink or magenta tint on the trees.
```

## 1 章の森②茂みと下草 9 種（3×3）
見る所：①茂みが、①の木と同じ葉の描き方か　②真ん中の段の左「獣の抜け道」の穴が、低くて暗く見えるか　③シダと草が細い線だらけになっていないか
見本：ArtSource/raw/forest/pose/forest_under_guide.png, ArtSource/raw/forest/pose/forest_ref_tree.png, ArtSource/raw/forest/pose/forest_ref_props.png
→ `ArtSource/raw/forest/forest_under.png`
```
Pixel art game scenery sprite sheet on a flat magenta (#FF00FF) background, square image: a grid of 3 columns and 3 rows of equal cells. One group per cell, nothing touching or crossing the cell edges, wide magenta gaps between groups.
IMAGE 1 is a sheet of plain 3D block models. It defines the exact shape, position, size and CAMERA of every object. Trace it cell by cell. The smooth balls and flat blades are only placeholders: turn them into natural plants. IMAGES 2 and 3 are only references for leaf shape, colors, pixel size and level of detail: do not copy their layout.
Camera, the same for all nine: orthographic, looking down from above at a steep angle, no perspective. The upper side of every plant is clearly visible.
Story: the undergrowth of an old wild forest. Only animals pass here now.
Row 1: a big round leafy bush; a wide low bush; a small dense bush.
Row 2: a thick bush with a low dark tunnel through its base, pushed open by wild animals, with two or three bent and broken twigs around the opening; a large fern with long arching fronds; a smaller fern with fewer fronds.
Row 3: a tall tuft of wild grass with two small stones at its foot; a low loose tuft of grass; a fallen thin branch lying flat, half covered with moss and a few dry brown leaves.
Leaves: broad leaves drawn as single readable leaf shapes, overlapping, gathered into a few big clear clumps with a light upper-left side, a dark underside and deep dark gaps. Ferns: each frond is one clear shape with simple leaflets, not a net of thin lines.
Colors: muted olive and natural greens, a little darker than the references. Keep large calm surfaces with clear light and shadow in 4 or 5 flat tones: detail comes from leaf shapes, not from noise. Strong neutral daylight from the top-left, crisp square pixels, a thin dark outline, the same pixel size in all nine cells.
NOT cute, no smooth green balls, no blurry shading, no cartoon shine, no sparkles, no flowers, no berries, no mushrooms, no bright red or orange, no eyes in the dark tunnel, no animals, no text, no numbers, no grid lines, no ground, no shadow on the ground, no pink or magenta tint on the plants.
```

## 1 章の森③倒木・折れた幹・岩 9 種（3×3）
見る所：①真ん中の段の岩 2 つに、横の層のしま模様が見え、右上がりに傾いているか　②折れた幹の折れ口が、のこぎりで切ったように平らでないか　③岩の上の面が見えるか
見本：ArtSource/raw/forest/pose/forest_wood_rock_guide.png, ArtSource/raw/forest/pose/forest_ref_props.png
→ `ArtSource/raw/forest/forest_wood_rock.png`
```
Pixel art game scenery sprite sheet on a flat magenta (#FF00FF) background, square image: a grid of 3 columns and 3 rows of equal cells. One group per cell, nothing touching or crossing the cell edges, wide magenta gaps between groups.
IMAGE 1 is a sheet of plain 3D block models. It defines the exact shape, position, rotation, tilt and CAMERA of every object. Trace it cell by cell. IMAGE 2 is only a reference for materials, colors, pixel size and level of detail: do not copy its angles or its shapes.
Camera, the same for all nine: orthographic, looking down from above at a steep angle, no perspective. A flat round top looks like an ellipse 60 percent as high as it is wide. The top surfaces must be clearly visible.
Story: an old forest on an island that is shaken by earthquakes. Trees were snapped and thrown down, and slanted layers of rock were pushed up through the soil.
Row 1: a fallen tree trunk lying on the ground with two broken branches and moss on its upper side; a tree snapped at half height by an earthquake, still standing, with long sharp splinters of pale fresh wood at the broken top; a low snapped stump with splinters and wide roots.
Row 2: a flat tangle of long bare tree roots pulled out of the soil; a large slab of layered rock pushed up at a slant, higher on the right, with a flat top and clearly visible layers on its front side; a smaller piece of the same layered rock.
Row 3: one big boulder with thick moss on top; seven loose stones of different sizes; three flat stone slabs half sunk in the ground.
Wood: rough grey-brown bark with long grooves, cracks and knots; the broken ends are torn, never cut by a saw. Rocks: warm grey, broad planes and small cracks, natural irregular outlines, not smooth balls; the layers are alternating thin darker and lighter grey-brown bands.
Keep large calm surfaces with clear light and shadow in 4 or 5 flat tones: detail comes from the material, not from noise. Strong neutral daylight from the top-left, muted natural colors, crisp square pixels, a thin dark outline, the same pixel size in all nine cells.
NOT cute, no blurry shading, no cartoon shine, no sparkles, no axe marks, no saw cuts, no carved marks, no flowers, no mushrooms, no text, no numbers, no grid lines, no water, no ground, no shadow on the ground, no pink or magenta tint on the objects.
```

## 1 章の森④2 面の見せ場：根ごと倒れた大木
地震の大きさがひと目で分かる物。画面の端から道へ向かって倒れ、根鉢（土と根の塊）が土の壁になって立つ。
見る所：①根鉢が**蜘蛛や虫に見えないか**（前に、細い根を放射状に出して失敗した）　②幹と根鉢が 1 本の木としてつながっているか　③根の先が細かすぎないか
見本：ArtSource/raw/forest/pose/forest_fallen_giant_guide.png, ArtSource/raw/forest/pose/forest_ref_props.png, ArtSource/raw/forest/pose/forest_ref_tree.png
→ `ArtSource/raw/forest/forest_fallen_giant.png`
```
Pixel art game scenery object, ONE huge old tree torn out of the ground by an earthquake, lying on its side, on a flat magenta (#FF00FF) background, horizontal image, wide empty margin on every side.
IMAGE 1 is a plain 3D block model. It defines the shape, proportions, rotation and CAMERA. Keep the trunk, the wall of soil and roots at the left end, the broken branches, the moss and the stones at the same place, the same size and the same angle as in image 1. The smooth tubes and balls are only placeholders. IMAGES 2 and 3 are only references for materials, colors, pixel size and level of detail: do not copy their shapes.
Camera: orthographic, looking down from above at a steep angle, no perspective. The upper side of the trunk is clearly visible along its whole length.
Story: the earthquake pulled the whole tree out of the soil. Its root plate, a thick round slab of earth held together by roots, was lifted with it and now stands upright like a wall.
The root plate must read as a heavy lump of torn EARTH first: a solid dark brown mass with embedded stones, clods of soil and hanging grass at its rim. Thick roots run inside and across it, bend in different directions and break off short at different lengths; only a few longer ones reach out. The roots must NOT spread evenly from one center like the legs of a spider.
Trunk: massive, rough grey-brown bark with long deep grooves, cracks and knots, thick moss in a few patches on its upper side, three broken branches with torn ends, the far right end torn and splintered. A few loose stones and clods below the root plate.
Keep large calm surfaces with clear light and shadow in 4 or 5 flat tones: detail comes from bark, soil and roots, not from noise. Strong neutral daylight from the top-left, muted natural colors, crisp square pixels, a thin dark outline.
NOT a monster, no face, no eyes, no spider shape, no insect legs. NOT cute, no leaves on the tree, no axe marks, no saw cuts, no blurry shading, no sparkles, no flowers, no mushrooms, no text, no ground, no pit, no shadow on the ground, no pink or magenta tint on the object.
```

## 1 章の森⑤3 面の見せ場：獣のねぐらがある老木
姿は見えないのに、ここに住んでいると分かる物。道のわき（画面の端）に 1 本だけ立つ。
見る所：①穴が低く暗く、獣が出入りできる大きさに見えるか　②穴の中に目や顔が無いか　③爪跡が浅く、すぐには気付かないくらいか
見本：ArtSource/raw/forest/pose/forest_den_tree_guide.png, ArtSource/raw/forest/pose/forest_ref_tree.png, ArtSource/raw/forest/pose/forest_ref_props.png
→ `ArtSource/raw/forest/forest_den_tree.png`
```
Pixel art game scenery object, ONE ancient forest tree with an animal den between its roots, on a flat magenta (#FF00FF) background, vertical image, wide empty margin on every side.
IMAGE 1 is a plain 3D block model. It defines the shape, proportions and CAMERA. Keep the leaf crown, the trunk, the big roots, the dark opening, the two small bones and the rocks at the same place, the same size and the same angle as in image 1. The smooth balls and tubes are only placeholders: turn them into a natural tree. IMAGES 2 and 3 are only references for leaf shape, bark, rocks, colors, pixel size and level of detail: do not copy their layout.
Camera: orthographic, looking down from above at a steep angle, no perspective. The upper side of the leaf crown is clearly visible.
Story: wild animals have lived under this tree for many generations. Nobody is home right now, but they were here a moment ago.
The den: a low, wide, dark hollow under two thick arching roots. Its rim is worn smooth and pale by many bodies passing through. In front of it: flattened dry grass, two small old bones, a small tuft of grey-brown fur caught on a root. On the trunk above, a few old shallow claw scratches, only slightly lighter than the bark, easy to miss.
Tree: a massive twisted trunk, rough grey-brown bark with long deep grooves and knots, moss on the roots, heavy roots gripping the rocks. Leaves: broad leaves drawn as single readable leaf shapes, overlapping, gathered into big clear clumps with a light upper-left side, a dark underside and deep dark gaps between clumps.
Colors: muted olive and natural greens, a little darker and less yellow than image 2. Keep large calm surfaces with clear light and shadow in 4 or 5 flat tones: detail comes from leaf shapes and bark, not from noise. Strong neutral daylight from the top-left, crisp square pixels, a thin dark outline.
NOT a house, no door, no windows, no face on the tree, no eyes in the hollow, no animals, no skulls, no blood. NOT cute, no smooth green balls, no blurry shading, no glowing lights, no sparkles, no flowers, no fruit, no mushrooms, no text, no ground, no shadow on the ground, no pink or magenta tint on the object.
```

## 地面ごと 1 枚の絵で作る（2026-12-26〜。1 章 3 面のねぐらの所で試す）
**★ 不採用（2026-12-26）。昼の森はコードで描く（`docs/STAGE_QUALITY_REVIEW.md`「昼の森の木」）**
開発者「倒木も巣のある木も浮いている。素材はいくらでも作り直す」。原因＝地面はコード、木は生成と、描き手が 2 人いたこと。**地面・草・木・影・日差しを 1 枚の絵として描いてもらい、描き手を 1 人にする**（霧・光の粒・敵・弾はコードのまま）。
- 下絵を作る道具＝`Tools/scenery/c1_scene_guides.py`。1 枚＝背景の幅 427×高さ 640 ドット（iPad の広さまで入る）。面 1 つは 3 枚で、上下を少しずつ重ねてつなぐ
- まずこの 1 枚だけで試す。なじめば、残り 2 枚と 2 面も同じやり方にする
- マゼンタの背景は**使わない**（全部塗る）

## 1 章 3 面「けもの道」①ねぐらの老木（地面ごと。試し）
見る所：①木と倒木が、地面から生えて見えるか　②木を上から見下ろしているか（幹が長く見えていないか）　③葉が 1 枚ずつ目立たず、大きなかたまりの明暗で見えるか　④真ん中の道が静かで、敵と弾が見えそうか　⑤道の位置が下絵と同じか（ずれると上下がつながらない）
見本：ArtSource/raw/forest/pose/scene_1_3_den_guide.png, ArtSource/raw/forest/pose/scene_1_3_ground_ref.png, ArtSource/raw/forest/pose/scene_2_4_ref.png
→ `ArtSource/raw/forest/scene_1_3_den.png`
```
A complete pixel art background for a vertical scrolling mobile game, one finished painting that fills the whole vertical image from edge to edge. A forest path used only by wild animals, seen from above, in the late morning.
IMAGE 1 is a rough layout. It defines the CAMERA and the exact position and size of the path, every tree, the bushes, the rocks and the fallen log. Keep the layout exactly: the path must leave the top edge and the bottom edge at the same places and with the same width as in image 1. Everything in image 1 is only a blurry placeholder: repaint ALL of it, the ground too, as one picture by one artist.
IMAGE 2 shows the ground I want: fine mixed grass, worn earth and soft slanting sunlight. Match its colors, its grass and its light. IMAGE 3 comes from another stage of the same game: use it only to see how objects sit in the ground, how much detail they have and how large the pixels are. Do not copy its water or its layout.
Camera: orthographic, looking down from above at a steep angle, the same for the ground and every object, no perspective, no horizon, no sky. We see mostly the TOP of each tree: a wide rounded crown that hides nearly the whole trunk, with only the foot of the trunk and the roots showing below it.
Main object, left of the center: a huge, very old tree. Thick roots spread out over the ground in all directions, and under the front roots there is a low dark hollow, the den of a wild animal, with flattened dry grass at its mouth. The hollow is empty.
Right side, lower part: an old fallen log lying flat, half sunk into the grass, with broken branch stubs and a little moss.
Both sides: a deep, dense old forest. The crowns stand close together and overlap, darker toward the left and right edges.
Everything must grow out of the same ground: earth is piled up against the roots, grass and small stones cover the lower edge of every trunk, rock and log, fallen leaves collect beside them, and the ground is darker and damp where they touch it. Every object throws a soft shadow to the lower right, across the grass and the path.
Leaves: paint each crown as a few large soft masses of light and shadow, with small broken leaf texture only along the lit edges. Do not draw big single leaves and do not repeat the same leaf shape.
The path and the grass beside it, the middle third of the image, stay calm and evenly lit, with low contrast and only a few faint, worn animal footprints, because small characters and bullets must be easy to see there.
Light: soft sunlight from the top-left, broad slanting beams that fall across the crowns, the grass and the path alike, warm in the light and slightly blue-green in the shade. Muted olive greens, grey-brown bark, pale brown earth. Use the same contrast and softness for the ground and for the objects.
Pixel art with crisp square pixels of one single size everywhere, as if the whole picture were about 430 pixels wide. No black outlines: edges are only a darker shade of the object's own color.
NOT cute, no smooth green balls, no cut-out or sticker look, no bright rim around objects, no empty flat areas, no animals, no eyes in the hollow, no people, no buildings, no water, no flowers, no mushrooms, no bright red, pink or purple, no text, no frame, no border, no magenta.
```

## 1 章 4 面「村の大門」①大門（2026-12-26。**絵が届き、ゲームに入れた**。②の鐘も）
島の人は揺れに慣れている。傾いた門を建て直さず、つっかえ棒と縄で支えて使い続けている。最後の波で着き、門番や敵がこの下をくぐって出てくる。
- 下絵＝`Tools/scenery/c1_4_guides.py`。**門の開いた所（扉の間）は必ずマゼンタのまま**（敵が通る）
- 届いたら、横木から上（屋根）だけを切り分けて敵より手前に出す
見る所：①柱の足と扉の間隔が下絵と同じか　②屋根の上の面が見えているか（真正面の門になっていないか）　③扉の間がマゼンタで抜けているか　④古くて重いが、廃墟には見えないか（人が今も使っている）　⑤赤・金・文字・紋章が無いか
見本：ArtSource/raw/ch1/pose/gate_guide.png, ArtSource/raw/ch1/pose/gate_ref.png
→ `ArtSource/raw/ch1/village_gate.png`
```
Pixel art game scenery object, ONE large wooden village gate, on a flat magenta (#FF00FF) background, horizontal image, wide empty margin on every side.
IMAGE 1 is a plain 3D block model. It defines the shape, proportions and CAMERA. Keep the two gate posts, the slanting props, the crossbeam, the plank roof, the two open door leaves and the stones at the same place, the same size and the same angle as in image 1. The smooth tubes are only placeholders: turn them into real old logs. IMAGE 2 is a view from the game where this gate will stand: use it only for the wood colors, the light, the pixel size and the level of detail. Do not copy its ground, fence or bell.
Camera: orthographic, looking down from above at a steep angle, no perspective. The upper side of the plank roof is clearly visible.
Story: a small farming and logging village on an island where the earth shakes often. The gate has been shaken crooked many times. The villagers never rebuilt it: they prop it up, tie it again and keep using it every day.
Gate: two thick upright log posts leaning slightly to the right, dark at the foot from damp soil. Long slanting props hold each post from the front. Many turns of thick pale straw rope bind the posts, the props and the crossbeam together, some rope old and grey, some newer. A heavy rough crossbeam that sinks a little to the right. On top a narrow roof of split wooden planks, uneven lengths, one plank missing, a few replaced with paler wood. Stones are packed around the foot of the posts. The two door leaves, made of upright logs tied to crossbars, stand open and point away from the viewer.
The opening between the two door leaves is completely empty and shows only flat magenta, because characters walk through it.
Wood: weathered grey-brown bark and split wood with long clear grooves, cracks and knots drawn as shapes, not as blur. Keep large calm surfaces with clear light and shadow in 5 or 6 flat tones. Daylight at noon from the top-left, crisp square pixels of one single size, as if the gate were about 190 pixels wide. Edges are a darker shade of the wood, no thick black outline.
NOT a castle, NOT a Japanese shrine gate, no stone walls, no metal plates, no towers, no flags, no signboard, no letters, no emblem, no skulls, no torches, no fire, no lantern, no people, no ruins, no broken-down look, no vines, no flowers, no red, no gold, NOT cute, no glow, no sparkles, no text, no ground, no shadow on the ground, no pink or magenta tint on the object.
```

## 1 章 4 面「村の大門」②知らせの鐘
揺れや獣を村に知らせる鐘。門の左の手前に立つ。
見る所：①鐘の形が一目で分かるか　②小屋根の上の面が見えているか　③金ぴかでなく、くすんだ青銅か　④柱の間がマゼンタで抜けているか
見本：ArtSource/raw/ch1/pose/bell_guide.png, ArtSource/raw/ch1/pose/gate_ref.png
→ `ArtSource/raw/ch1/village_bell.png`
```
Pixel art game scenery object, ONE small wooden bell stand with a bronze warning bell, on a flat magenta (#FF00FF) background, square image, wide empty margin on every side.
IMAGE 1 is a plain 3D block model. It defines the shape, proportions and CAMERA. Keep the two posts, the beam, the small plank roof, the hanging bell, the leaning wooden striker and the stones at the same place, the same size and the same angle as in image 1. The smooth tubes are only placeholders: turn them into real old wood and cast bronze. IMAGE 2 is a view from the game where this bell will stand: use it only for the wood colors, the light, the pixel size and the level of detail. Do not copy its ground, fence or gate.
Camera: orthographic, looking down from above at a steep angle, no perspective. The upper side of the small roof is clearly visible.
Story: the village rings this bell when the earth shakes or when wild animals come near. It has been struck for many years.
Stand: two rough log posts leaning slightly toward each other, tied to the beam with many turns of thick pale straw rope, a few stones packed around their feet. A small roof of split planks. A short wooden striker leans against the right post.
Bell: a plain heavy bronze bell, dull brown-green, with a wide rim, a few shallow dents and one worn paler spot where it is struck. It hangs from a thick rope, and a short pull rope hangs below it.
The space between the posts around the bell shows only flat magenta.
Weathered grey-brown wood with clear grooves and knots drawn as shapes, not as blur. Clear light and shadow in 5 or 6 flat tones. Daylight at noon from the top-left, crisp square pixels of one single size, as if the stand were about 56 pixels wide. Edges are a darker shade of the object's own color, no thick black outline.
NOT a church bell tower, NOT a temple bell, no letters or patterns on the bell, no shiny gold, no red, no paper charms, no lantern, no people, NOT cute, no glow, no sparkles, no flowers, no text, no ground, no shadow on the ground, no pink or magenta tint on the object.
```

## 1 章 6 面「市の立つ広場」①屋台 6 種（3×2）
夕方の市。店の人は、さっきまでここにいた。下絵＝`Tools/scenery/c1_6_guides.py`（①②③とも）。塗りの細かさは、届いている大門・鐘とそろえる。
見る所：①布の縞・しわ・すその影が、絵として塗られているか（3D の模型のつるつるした陰になっていないか）　②布の屋根の上の面が、下絵と同じ広さで見えるか　③品物が 1 つずつ読めるか　④6 つの大きさとドットの細かさがそろっているか　⑤赤・文字・看板が無いか
見本：ArtSource/raw/ch1/pose/market_stalls_guide.png, ArtSource/raw/ch1/pose/market_ref.png
→ `ArtSource/raw/ch1/market_stalls.png`
```
Pixel art game scenery sprite sheet on a flat magenta (#FF00FF) background, horizontal image: a grid of 3 columns and 2 rows of equal cells. One market stall per cell, nothing touching or crossing the cell edges, wide magenta gaps between stalls.
IMAGE 1 is a sheet of plain 3D block models. It defines the exact position, size, shape and CAMERA of every stall. Trace it cell by cell. The smooth plain surfaces are only placeholders. IMAGE 2 shows finished art from the same game: a wooden gate, a bell stand and the stone ground where these stalls will stand. Match its hand-painted brushwork, wood colors, light, pixel size and amount of detail exactly. Do not copy its objects.
Camera, the same for all six: orthographic, looking down from above at a steep angle, no perspective. The upper side of every cloth roof is clearly visible and takes up more than half of the stall's height.
Style: a richly detailed 2D illustration painted by hand in pixels, that gives a strong feeling of volume through painted light and shadow. It must look painted, NOT like a 3D render: no smooth gradients, no plastic or clay surfaces, no perfectly straight machine edges.
Story: an evening market in a small farming village on an island where the earth shakes often. The sellers left a moment ago. Everything is old, mended by hand and still used every day.
Row 1: a stall with an ochre and cream striped roof, a basket of yellow pears, loaves of bread, and one small square lantern with a warm pale-yellow light standing on the right end of the counter; a stall with a moss-green and cream striped roof, baskets of cabbages and pears; a stall with a cream and dull blue striped roof, loaves of bread on the left, an empty place in the middle, a basket of pears on the right.
Row 2: a stall with a plain dull blue roof and rolled cloth on both ends of the counter; a stall with a plain cream linen roof with one sewn patch, clay pots and bread; a collapsed stall: the right posts have broken, the green and cream striped cloth has slid down to the ground on the right, clay pots are still on the counter on the left, one broken pole lies in front.
Cloth: heavy woven fabric that hangs between the poles, with painted folds, darker valleys, light ridges, small worn holes, stitched seams, a scalloped hem and a clear dark shadow under the hem. Counter: rough split planks of uneven width with grooves, cracks and knots drawn as shapes. Posts: thin logs with bark, tied with pale straw rope. The space behind the counter is deep dark brown shadow. The front of the counter is solid wood, no gaps.
Clear light and shadow in 5 or 6 flat tones for each material. Warm late-afternoon light from the top-left, slightly cool shadows, crisp square pixels of one single size, as if each stall were about 90 pixels wide. Edges are a darker shade of the object's own color, no thick black outline.
NOT cute, no toy look, no people, no animals, no signboard, no letters, no price tags, no flags, no emblem, no red, no gold, no glow halo around the lantern, no sparkles, no vines, no flowers, no text, no numbers, no grid lines, no ground, no shadow on the ground, no pink or magenta tint on the objects.
```

## 1 章 6 面「市の立つ広場」②沈んで傾いた井戸
この面の見せ場。地震で足元の地面が沈み、井戸ごと右へ傾いた。村の人は今も使っている。沈んだ地面と地割れはコードで描く。
見る所：①石が 1 つずつ違う形で、割れ・欠け・苔・光の当たる縁まで塗られているか　②井戸の丸い口が縦 6 割の楕円で、中の水が見えるか　③板屋根の上の面が見えるか　④右へ傾いたままか（まっすぐに直されていないか）
見本：ArtSource/raw/ch1/pose/market_well_guide.png, ArtSource/raw/ch1/pose/market_ref.png
→ `ArtSource/raw/ch1/market_well.png`
```
Pixel art game scenery object, ONE old stone village well with a small plank roof, on a flat magenta (#FF00FF) background, square image, magenta margin on every side.
IMAGE 1 is a plain 3D block model. It defines the shape, proportions, TILT and CAMERA. Keep the round stone wall, the dark round opening, the two posts, the rope roller, the crank, the plank roof with one missing plank at the same place, the same size and the same angle as in image 1. The smooth round stones and tubes are only placeholders: turn them into real rough stones and old wood. IMAGE 2 shows finished art from the same game: a wooden gate, a bell stand and the stone ground where this well will stand. Match its hand-painted brushwork, colors, light, pixel size and amount of detail exactly. Do not copy its objects.
Camera: orthographic, looking down from above at a steep angle, no perspective. The opening is a wide ellipse and the dark water inside is visible. The upper side of the roof is clearly visible.
Style: a richly detailed 2D illustration painted by hand in pixels, that gives a strong feeling of volume through painted light and shadow. It must look painted, NOT like a 3D render: no smooth gradients, no plastic or clay surfaces, no smooth balls.
Story: an island where the earth shakes often. The ground under the well sank and the whole well leans to the right. The villagers never straightened it. They still draw water here every day.
Wall: about three rows of heavy field stones, every stone a different angular shape, with flat worn tops, chipped corners, thin cracks, deep dark gaps, a little dry moss low on the wall. Each stone has a light upper-left edge and a dark lower-right side. Two stones are missing from the top row at the front. Inside the opening, darker inner stones and still dark blue-grey water with one pale reflection.
Wood: rough log posts with bark, grooves and knots, bound to the roller with many turns of thick pale straw rope. A worn roller with rope wound around it, and one rope hanging into the water. A simple bent wooden crank on the right. Roof of split planks of uneven length, one plank missing, one replaced with paler wood.
The space between the posts, above the stone wall, shows only flat magenta.
Clear light and shadow in 5 or 6 flat tones for each material. Warm late-afternoon light from the top-left, slightly cool shadows, crisp square pixels of one single size, as if the well were about 100 pixels wide. Edges are a darker shade of the object's own color, no thick black outline.
NOT cute, not a wishing well from a fairy tale, not straight, no bucket, no people, no animals, no ruins, no vines, no flowers, no red, no gold, no glow, no sparkles, no letters, no text, no ground, no shadow on the ground, no pink or magenta tint on the object.
```

## 1 章 6 面「市の立つ広場」③市の小物 9 種（3×3）
屋台のすぐ横に並ぶので、塗りがそろうように小物も同じ絵でそろえる。7・8 面でも使う。
見る所：①9 つのドットの細かさがそろっているか　②木目・たが・割れが形として描かれているか　③上の面が見えているか
見本：ArtSource/raw/ch1/pose/market_props_guide.png, ArtSource/raw/ch1/pose/market_ref.png
→ `ArtSource/raw/ch1/market_props.png`
```
Pixel art game scenery sprite sheet on a flat magenta (#FF00FF) background, square image: a grid of 3 columns and 3 rows of equal cells. One object per cell, nothing touching or crossing the cell edges, wide magenta gaps between objects.
IMAGE 1 is a sheet of plain 3D block models. It defines the exact position, size, shape and CAMERA of every object. Trace it cell by cell. The smooth plain surfaces are only placeholders. IMAGE 2 shows finished art from the same game: match its hand-painted brushwork, wood colors, light, pixel size and amount of detail exactly. Do not copy its objects.
Camera, the same for all nine: orthographic, looking down from above at a steep angle, no perspective. The upper side of every object is clearly visible.
Style: a richly detailed 2D illustration painted by hand in pixels, that gives a strong feeling of volume through painted light and shadow. It must look painted, NOT like a 3D render: no smooth gradients, no plastic or clay surfaces.
Row 1: a closed wooden barrel with dark iron hoops; an open empty barrel, dark inside; a wooden bucket lying on its side.
Row 2: a closed crate of rough slats; an open crate full of yellow pears; an open crate full of small green cabbages.
Row 3: a plain wooden bench with a thick worn seat; the same bench knocked over on its side, legs pointing back; a woven basket tipped over with yellow pears rolling out to the right.
Wood: weathered brown planks with long grooves, cracks, dents and knots drawn as shapes, not as blur, a lighter worn edge on the upper left and a dark side on the lower right. Fruit and cabbages are single readable shapes with a light side and a dark side.
Clear light and shadow in 5 or 6 flat tones for each material. Warm late-afternoon light from the top-left, slightly cool shadows, crisp square pixels of the same single size in all nine cells, as if each cell were about 70 pixels wide. Edges are a darker shade of the object's own color, no thick black outline.
NOT cute, no toy look, no people, no animals, no letters, no labels, no red, no gold, no glow, no sparkles, no vines, no flowers, no text, no numbers, no grid lines, no ground, no shadow on the ground, no pink or magenta tint on the objects.
```

## 1 章 6 面「市の立つ広場」④向きと形の違う店 6 種（3×2）
①②③④とも届いた（2026-12-26）。①の店は全部が真正面で同じ大きさなので、並べると均一に見えた。向き・間口・形の違う店を足して、①と混ぜて並べる。
見る所：①6 つの向きが下絵と同じか（真正面に直されていないか）　②斜めの店の横の面（台の横・布の横のすそ）が描かれているか　③布と木の塗りが①とそろっているか　④柱が縦にまっすぐ平行か（遠近が付いていないか）
見本：ArtSource/raw/ch1/pose/market_stalls2_guide.png, ArtSource/raw/ch1/pose/market_ref2.png
→ `ArtSource/raw/ch1/market_stalls2.png`
```
Pixel art game scenery sprite sheet on a flat magenta (#FF00FF) background, horizontal image: a grid of 3 columns and 2 rows of equal cells. One market stall per cell, nothing touching or crossing the cell edges, wide magenta gaps between stalls.
IMAGE 1 is a sheet of plain 3D block models. It defines the exact position, size, shape, DIRECTION and CAMERA of every stall. Every stall is turned to a different direction on purpose: trace each one exactly and never turn it back to a front view. The smooth plain surfaces are only placeholders. IMAGE 2 shows finished art of the same market: match its hand-painted brushwork, cloth, wood, food, light, pixel size and amount of detail exactly, so that both sets can stand side by side. Do not copy its front-facing layout.
Camera, the same for all six: orthographic, looking down from above at a steep angle, no perspective: all posts are vertical and parallel, and parallel edges stay parallel. The upper side of every cloth roof is clearly visible.
Style: a richly detailed 2D illustration painted by hand in pixels, that gives a strong feeling of volume through painted light and shadow. It must look painted, NOT like a 3D render: no smooth gradients, no plastic or clay surfaces, no perfectly straight machine edges.
Story: an evening market in a small farming village on an island where the earth shakes often. The sellers left a moment ago. Everything is old, mended by hand and still used every day.
Row 1: a stall turned toward the lower right, ochre and cream striped roof, a basket of pears, bread, cabbages, and one small square lantern with a warm pale-yellow light at the right end of the counter; a tent stall turned toward the lower left, with a ridge pole and a two-sided moss-green and cream striped roof, baskets of cabbages and pears; a stall seen almost from its side, facing right, dull blue and cream striped roof, rolled cloth and bread on the counter.
Row 2: a wide double stall almost facing the viewer, cream and ochre striped roof, clay pots, bread, pears and cabbages on a long counter with three front posts; a stall turned toward the lower left, plain cream linen roof with a sewn patch, clay pots and bread, and three more clay pots standing on the ground beside it; an open-air spot without a counter: a dull blue cloth spread flat on the ground with baskets of pears and cabbages, clay pots and rolled cloth on it, under one plain cream awning on four thin poles.
Cloth: heavy woven fabric that hangs between the poles, with painted folds, darker valleys, light ridges, small worn holes, stitched seams, a ragged hem on the front AND on the visible side, and a clear dark shadow under the hem. Counter: rough split planks with grooves, cracks and knots drawn as shapes; the visible side of the counter is boarded too, and darker than the front. Posts: thin logs with bark, tied with pale straw rope.
Clear light and shadow in 5 or 6 flat tones for each material. Warm late-afternoon light from the top-left, slightly cool shadows, crisp square pixels of one single size, as if each stall were about 100 pixels wide. Edges are a darker shade of the object's own color, no thick black outline.
NOT cute, no toy look, no people, no animals, no signboard, no letters, no price tags, no flags, no emblem, no red, no gold, no glow halo around the lantern, no sparkles, no vines, no flowers, no text, no numbers, no grid lines, no ground, no shadow on the ground, no pink or magenta tint on the objects.
```

# 1 章 7 面「村の中心」（2026-12-26）
案は `CHAPTER1_REWORK.md` §17。下絵＝`Tools/scenery/c1_7_guides.py`。まず③の礼拝堂を 1 枚作って、塗りが合うか見る。

## 1 章 7 面「村の中心」①家 2 軒（板ぶきの大きな家・2 階建ての細い家）
見る所：①2 軒の向きが下絵と同じか（真正面に直されていないか）　②屋根の上の面が広く見え、板が 1 枚ずつ読めるか　③窓が板でふさがれ、すき間から灯りがもれているか　④廃墟ではなく、今も人が住む家に見えるか
見本：ArtSource/raw/ch1/pose/village_houses1_guide.png, ArtSource/raw/ch1/pose/village_ref.png
→ `ArtSource/raw/ch1/village_houses1.png`
```
Pixel art game scenery sprite sheet on a flat magenta (#FF00FF) background, horizontal image, two equal halves: one house in the left half, one house in the right half. They do not touch each other or the center line, with a wide magenta gap between them.
IMAGE 1 is a sheet of plain 3D block models. It defines the exact position, size, shape, DIRECTION and CAMERA of both houses. The two houses are turned to different directions on purpose: trace each one exactly and never turn it to a front view. The smooth plain surfaces are only placeholders. IMAGE 2 shows finished art of the same village: a gate, a well and the stone street where these objects will stand. Match its hand-painted brushwork, wood and stone colors, light, pixel size and amount of detail exactly. Do not copy its objects.
Camera: orthographic, looking down from above at a steep angle, no perspective: all vertical edges are vertical and parallel, and parallel edges stay parallel. The upper side of every roof is clearly visible and takes up a large part of the picture.
Style: a richly detailed 2D illustration painted by hand in pixels, that gives a strong feeling of volume through painted light and shadow. It must look painted, NOT like a 3D render: no smooth gradients, no plastic or clay surfaces, no perfectly straight machine edges.
Story: a small farming village on an island where the earth shakes often. Nobody rebuilds: people prop the walls up, tie things with rope and put stones on the roofs. This evening something is coming. The children were sent away, and the adults who stayed have shut themselves in. Every house is still lived in.
Left: a large house turned toward the lower right. A long roof, a round-cornered stone chimney at the back, one missing shingle near the middle, four stones on the roof, two boarded windows and a barred door on the front, one boarded window on the side wall, and a long slanting log that props up the right corner, its foot held by a stone.
Right: a tall narrow two-storey house turned toward the lower left, with its pointed gable facing the viewer. A thick beam runs between the two floors, a small dark hole in the gable, four boarded windows and a barred door, and an open wooden outdoor staircase with a handrail that climbs along the right wall to a small landing.
Walls: rough old lime plaster in dull grey-beige with stains, cracks and patches where the clay shows, held in a frame of dark crooked beams, on a low base of field stones. Roof: thick split wooden shingles in uneven overlapping rows, some missing, some replaced with paler wood, a rough log along the ridge, and a few heavy stones lying on it to hold it down. Windows: closed with rough boards nailed across them, with thin lines of warm pale-yellow light showing between the boards. Doors: heavy planks with two thick wooden bars across them. By each door one small square lantern with a warm pale-yellow light hangs from a short wooden arm.
Clear light and shadow in 5 or 6 flat tones for each material. Low warm evening light from the top-left, slightly cool shadows, crisp square pixels of one single size, as if each house were about 200 pixels wide. Edges are a darker shade of the object's own color, no thick black outline.
NOT cute, not a fairy-tale cottage, not a castle, not Japanese, no ruins, no people, no animals, no signboard, no letters, no emblem, no cross, no flags, no red, no gold, no glow halo, no smoke, no sparkles, no vines, no flowers, no text, no numbers, no ground, no shadow on the ground, no pink or magenta tint on the objects.
```

## 1 章 7 面「村の中心」②家 2 軒（かやぶきの低い家・縁側のある家）
見る所：①と同じ。加えて、⑤かやの屋根が、束の段として描かれているか（板に見えないか）
見本：ArtSource/raw/ch1/pose/village_houses2_guide.png, ArtSource/raw/ch1/pose/village_ref.png
→ `ArtSource/raw/ch1/village_houses2.png`
```
Pixel art game scenery sprite sheet on a flat magenta (#FF00FF) background, horizontal image, two equal halves: one house in the left half, one house in the right half. They do not touch each other or the center line, with a wide magenta gap between them.
IMAGE 1 is a sheet of plain 3D block models. It defines the exact position, size, shape, DIRECTION and CAMERA of both houses. The two houses are turned to different directions on purpose: trace each one exactly and never turn it to a front view. The smooth plain surfaces are only placeholders. IMAGE 2 shows finished art of the same village: a gate, a well and the stone street where these objects will stand. Match its hand-painted brushwork, wood and stone colors, light, pixel size and amount of detail exactly. Do not copy its objects.
Camera: orthographic, looking down from above at a steep angle, no perspective: all vertical edges are vertical and parallel, and parallel edges stay parallel. The upper side of every roof is clearly visible and takes up a large part of the picture.
Style: a richly detailed 2D illustration painted by hand in pixels, that gives a strong feeling of volume through painted light and shadow. It must look painted, NOT like a 3D render: no smooth gradients, no plastic or clay surfaces, no perfectly straight machine edges.
Story: a small farming village on an island where the earth shakes often. Nobody rebuilds: people prop the walls up, tie things with rope and put stones on the roofs. This evening something is coming. The children were sent away, and the adults who stayed have shut themselves in. Every house is still lived in.
Left: a low wide house almost facing the viewer, turned slightly to the right. Its roof is thick old straw thatch: grey-gold bundles laid in clear overlapping rows with ragged edges, a few darker wet patches and pale straw rope along the ridge, NOT shingles. A barred door, two boarded windows, a small lean-to shed full of stacked firewood on the left side, and a slanting log that props up the right corner.
Right: a long house seen almost from its side, its long front facing the lower left. A raised wooden porch runs along the whole front under a lower plank roof on four log posts. A stone chimney at the back, three stones on the main roof, a barred door and boarded windows deep in the shadow of the porch, one boarded window on the end wall.
Walls: rough old lime plaster in dull grey-beige with stains, cracks and patches where the clay shows, held in a frame of dark crooked beams, on a low base of field stones. Roof: thick split wooden shingles in uneven overlapping rows, some missing, some replaced with paler wood, a rough log along the ridge, and a few heavy stones lying on it to hold it down. Windows: closed with rough boards nailed across them, with thin lines of warm pale-yellow light showing between the boards. Doors: heavy planks with two thick wooden bars across them. By each door one small square lantern with a warm pale-yellow light hangs from a short wooden arm.
Clear light and shadow in 5 or 6 flat tones for each material. Low warm evening light from the top-left, slightly cool shadows, crisp square pixels of one single size, as if each house were about 200 pixels wide. Edges are a darker shade of the object's own color, no thick black outline.
NOT cute, not a fairy-tale cottage, not a castle, not Japanese, no ruins, no people, no animals, no signboard, no letters, no emblem, no cross, no flags, no red, no gold, no glow halo, no smoke, no sparkles, no vines, no flowers, no text, no numbers, no ground, no shadow on the ground, no pink or magenta tint on the objects.
```

## 1 章 7 面「村の中心」③礼拝堂（この面の見せ場。8 面でも使う）
見る所：①丸窓の灯りが一目で目に入るか　②石の壁の石が 1 つずつ違うか　③左の棚に、空の掛け金が 3 つと灯りが 1 つ残っているか　④十字架や紋章が付いていないか　⑤左下を向いたままか
見本：ArtSource/raw/ch1/pose/village_chapel_guide.png, ArtSource/raw/ch1/pose/village_ref.png
→ `ArtSource/raw/ch1/village_chapel.png`
```
Pixel art game scenery object, ONE small old stone chapel, on a flat magenta (#FF00FF) background, square image, magenta margin on every side.
IMAGE 1 is a plain 3D block model. It defines the shape, proportions, DIRECTION and CAMERA. Keep the building turned toward the lower left, the steep roof, the small bell frame, the round window, the double door, the two steps, the slanting props on the right and the lantern rack on the left at the same place, the same size and the same angle as in image 1. The smooth plain surfaces are only placeholders. IMAGE 2 shows finished art of the same village: a gate, a well and the stone street where these objects will stand. Match its hand-painted brushwork, wood and stone colors, light, pixel size and amount of detail exactly. Do not copy its objects.
Camera: orthographic, looking down from above at a steep angle, no perspective: all vertical edges are vertical and parallel, and parallel edges stay parallel. The upper side of every roof is clearly visible and takes up a large part of the picture.
Style: a richly detailed 2D illustration painted by hand in pixels, that gives a strong feeling of volume through painted light and shadow. It must look painted, NOT like a 3D render: no smooth gradients, no plastic or clay surfaces, no perfectly straight machine edges.
Story: a small village chapel on an island where the earth shakes often. Every night the watchmen took their lanterns from the rack beside the door. Tonight they have all left, and only one lantern is still hanging there. Inside, a light is still burning for them.
Building: heavy walls of rough field stones, every stone a different angular shape with worn tops, chipped corners, thin cracks and dark gaps, some dry moss low on the wall. A steep roof of thick split wooden shingles in uneven overlapping rows, some missing, some replaced with paler wood, with a rough log along the ridge. In the front gable one large round window with six simple wooden spokes, filled with calm warm pale-yellow light: it is the brightest spot of the whole picture. Narrow windows with the same light on the side wall. A heavy closed double door of dark planks, two worn stone steps. On the front end of the roof a simple open wooden frame with a small roof and one small dull bronze bell. Two long slanting logs hold up the right wall, each foot held by a stone, tied with pale straw rope.
Lantern rack: two low posts with a crossbar and four hooks. Three hooks are empty. On one hook hangs a small square lantern with a warm pale-yellow light.
Clear light and shadow in 5 or 6 flat tones for each material. Low warm evening light from the top-left, slightly cool shadows, crisp square pixels of one single size, as if the chapel were about 220 pixels wide. Edges are a darker shade of the object's own color, no thick black outline.
NOT cute, not a fairy-tale cottage, not a castle, not Japanese, no ruins, no people, no animals, no signboard, no letters, no emblem, no cross, no flags, no red, no gold, no glow halo, no smoke, no sparkles, no vines, no flowers, no text, no numbers, no ground, no shadow on the ground, no pink or magenta tint on the objects.
```

## 1 章 7 面「村の中心」④庭の物 6 種（3×2）
見る所：①薪の切り口と、洗濯物の布のしわが塗られているか　②6 つのドットの細かさがそろっているか　③布に赤が無いか
見本：ArtSource/raw/ch1/pose/village_props_guide.png, ArtSource/raw/ch1/pose/village_ref.png
→ `ArtSource/raw/ch1/village_props.png`
```
Pixel art game scenery sprite sheet on a flat magenta (#FF00FF) background, horizontal image: a grid of 3 columns and 2 rows of equal cells. One object per cell, nothing touching or crossing the cell edges, wide magenta gaps between objects.
IMAGE 1 is a sheet of plain 3D block models. It defines the exact position, size, shape, direction and CAMERA of every object. Trace it cell by cell. The smooth plain surfaces are only placeholders. IMAGE 2 shows finished art of the same village: a gate, a well and the stone street where these objects will stand. Match its hand-painted brushwork, wood and stone colors, light, pixel size and amount of detail exactly. Do not copy its objects.
Camera: orthographic, looking down from above at a steep angle, no perspective: all vertical edges are vertical and parallel, and parallel edges stay parallel. The upper side of every object is clearly visible.
Style: a richly detailed 2D illustration painted by hand in pixels, that gives a strong feeling of volume through painted light and shadow. It must look painted, NOT like a 3D render: no smooth gradients, no plastic or clay surfaces, no perfectly straight machine edges.
Story: a small farming village on an island where the earth shakes often. Nobody rebuilds: people prop the walls up, tie things with rope and put stones on the roofs. This evening something is coming. The children were sent away, and the adults who stayed have shut themselves in. Every house is still lived in.
Row 1: a big stack of split firewood between four posts, every cut end with its own rings and cracks; a clothesline between two leaning poles with a cream sheet, a small dull blue cloth, a long cream shirt-like cloth and an ochre cloth, forgotten there, hanging in soft folds; a barricade made in a hurry from an overturned table, two crossed poles, a barrel and a crate, tied with straw rope.
Row 2: a small two-wheeled handcart loaded with three full cream sacks; a chopping block with an axe stuck in it and four split logs lying around it; a low roadside stone pedestal with a flat top and one small square lantern with a warm pale-yellow light standing on it.
Wood: weathered brown with long grooves, cracks and knots drawn as shapes, not as blur. Cloth: heavy, worn, with painted folds and stitched patches.
Clear light and shadow in 5 or 6 flat tones for each material. Low warm evening light from the top-left, slightly cool shadows, crisp square pixels of one single size, as if each cell were about 110 pixels wide. Edges are a darker shade of the object's own color, no thick black outline.
NOT cute, not a fairy-tale cottage, not a castle, not Japanese, no ruins, no people, no animals, no signboard, no letters, no emblem, no cross, no flags, no red, no gold, no glow halo, no smoke, no sparkles, no vines, no flowers, no text, no numbers, no ground, no shadow on the ground, no pink or magenta tint on the objects.
```

# 1 章 8 面「村長の家の前」（2026-12-26）
案は `CHAPTER1_REWORK.md` §18。下絵＝`Tools/scenery/c1_8_guides.py`。まず①の村長の家を作る。礼拝堂・ほかの家・樽などは 6・7 面の絵を使う。

## 1 章 8 面「村長の家の前」①村長の家（この面の見せ場）
見る所：①戸が大きく開いて、中の灯りが一目で目に入るか　②土台の石が、7 面の家より大きく古く見えるか　③窓に板が打たれておらず、つっかえ棒も無いか　④戸の上の日の彫り物が、金色でなく、すり減った石に見えるか　⑤向きが下絵と同じか（真正面に直されていないか）
見本：ArtSource/raw/ch1/pose/village_chief_guide.png, ArtSource/raw/ch1/pose/village_ref2.png
→ `ArtSource/raw/ch1/village_chief.png`
```
Pixel art game scenery object, ONE large old village house, on a flat magenta (#FF00FF) background, square image, magenta margin on every side.
IMAGE 1 is a plain 3D block model. It defines the shape, proportions, DIRECTION and CAMERA. Keep the long main house, the entrance wing that juts out toward the viewer, both roofs, the chimney, the windows, the steps and the open double door at the same place, the same size and the same angle as in image 1. Keep the building turned toward the lower right and never turn it to a front view. The smooth plain surfaces are only placeholders. IMAGE 2 shows finished art of the same village: a house, a chapel and the stone street where these objects will stand. Match its hand-painted brushwork, wood and stone colors, light, pixel size and amount of detail exactly. Do not copy its buildings.
Camera: orthographic, looking down from above at a steep angle, no perspective: all vertical edges are vertical and parallel, and parallel edges stay parallel. The upper side of both roofs is clearly visible and takes up a large part of the picture.
Style: a richly detailed 2D illustration painted by hand in pixels, that gives a strong feeling of volume through painted light and shadow. It must look painted, NOT like a 3D render: no smooth gradients, no plastic or clay surfaces, no perfectly straight machine edges.
Story: the house of the village chief, on an island where the earth shakes often. Every other house in the village leans on props and has its windows nailed shut tonight. This house needs no props: its stone base is far older than the village itself and has never moved. The timber house on top has been rebuilt many times. Tonight it is the only house with its door wide open. The chief and his wife have just walked out to stand in front of it, and nobody is left inside.
Stone base: huge ancient blocks, much bigger and heavier than the stones of the other houses, each a different worn shape, fitted tightly together, with rounded corners, chips, thin old cracks and a little dry moss. A low wide foundation of the same stone runs around the whole house. It looks solid and unmoved.
Walls above it: rough old lime plaster in dull grey-beige with stains and fine cracks, held in a strong frame of thick dark beams with visible joints and wooden pegs.
Roofs: thick split wooden shingles in uneven overlapping rows, well kept, a few replaced with paler wood, a heavy rough log along each ridge. A stone chimney at the back.
Windows: open wooden shutters and simple wooden bars, with calm warm pale-yellow light inside. No boards across them.
Entrance: a heavy double door of dark planks, both leaves swung wide open to the outside. The doorway is filled with warm pale-yellow light, it is the brightest spot of the whole picture. Only the edge of a plank floor is visible inside, no furniture. Two broad worn stone steps lead up to it. Above the door, a long stone lintel, and in the small gable a round carving of a simple sun in plain bare grey stone: a disc with short straight rays, very old, half worn away, one ray broken off. It is only carved stone, not painted, not metal, with no face.
Clear light and shadow in 5 or 6 flat tones for each material. Low warm evening light from the top-left, slightly cool shadows, crisp square pixels of one single size, as if the house were about 280 pixels wide. Edges are a darker shade of the object's own color, no thick black outline.
NOT cute, not a fairy-tale cottage, not a castle, not a church, not Japanese, no ruins, no people, no animals, no signboard, no letters, no cross, no flags, no red, no gold, no glow halo, no flames, no smoke, no sparkles, no vines, no flowers, no text, no numbers, no ground, no shadow on the ground, no pink or magenta tint on the objects.
```

## 1 章 8 面「村長の家の前」②庭の物 6 種（3×2）
見る所：①机の椀とパンが読めるか　②農具の掛け台が、ほとんど空に見えるか　③稽古の柱が大・小の 2 本で、刀の跡があるか　④鉄のかごに炎でなく熾火が描かれているか　⑤6 つのドットの細かさがそろっているか
見本：ArtSource/raw/ch1/pose/village_chief_props_guide.png, ArtSource/raw/ch1/pose/village_ref2.png
→ `ArtSource/raw/ch1/village_chief_props.png`
```
Pixel art game scenery sprite sheet on a flat magenta (#FF00FF) background, horizontal image: a grid of 3 columns and 2 rows of equal cells. One object per cell, nothing touching or crossing the cell edges, wide magenta gaps between objects.
IMAGE 1 is a sheet of plain 3D block models. It defines the exact position, size, shape, direction and CAMERA of every object. Trace it cell by cell. The smooth plain surfaces are only placeholders. IMAGE 2 shows finished art of the same village: a house, a chapel and the stone street where these objects will stand. Match its hand-painted brushwork, wood and stone colors, light, pixel size and amount of detail exactly. Do not copy its buildings.
Camera: orthographic, looking down from above at a steep angle, no perspective: all vertical edges are vertical and parallel, and parallel edges stay parallel. The upper side of every object is clearly visible.
Style: a richly detailed 2D illustration painted by hand in pixels, that gives a strong feeling of volume through painted light and shadow. It must look painted, NOT like a 3D render: no smooth gradients, no plastic or clay surfaces, no perfectly straight machine edges.
Story: the yard of the village chief. The adults who stayed in the village ate together here one last time, then each took a farm tool from the rack and went to stand in the road.
Row 1: a long rough plank table with two benches, on it wooden bowls, two torn loaves of dark bread and one clay jug, left in the middle of a meal; a wide wooden rack for farm tools that is almost empty, with a row of bare pegs and only two tools still leaning on it, one hay fork and one hoe; two wooden practice posts for sword training, one tall for a grown man and one short for a child, each with a crossbar, wrapped in worn straw rope, full of old cut marks, their feet held by a ring of stones.
Row 2: a thick wooden board hung by ropes from a heavy log frame, its middle worn into a dark hollow from many years of being struck to call the village together, with a wooden mallet hanging beside it; a three-legged iron fire basket holding dark logs and a few pale orange embers, no flames; a square gate pillar of old stone blocks with a flat top stone and one small square lantern with a warm pale-yellow light standing on it.
Wood: weathered brown with long grooves, cracks and knots drawn as shapes, not as blur. Iron: dull dark grey with worn edges.
Clear light and shadow in 5 or 6 flat tones for each material. Low warm evening light from the top-left, slightly cool shadows, crisp square pixels of one single size, as if each cell were about 130 pixels wide. Edges are a darker shade of the object's own color, no thick black outline.
NOT cute, not a fairy-tale cottage, not a castle, not a church, not Japanese, no ruins, no people, no animals, no signboard, no letters, no cross, no flags, no red, no gold, no glow halo, no flames, no smoke, no sparkles, no vines, no flowers, no text, no numbers, no ground, no shadow on the ground, no pink or magenta tint on the objects.
```

# 1 章 9 面「森へ続く道」（2026-12-26）
案は `CHAPTER1_REWORK.md` §19。下絵＝`Tools/scenery/c1_9_guides.py`。道・木・草・足跡・割れ目はコード。まず①を作る。

## 1 章 9 面「森へ続く道」①荷車と村の裏の門（2×1）
見る所：①荷車が傾き、外れた車輪が手前に落ちているか　②積み荷（包み・毛布・かご・小さな椅子）が 1 つずつ読めるか　③門の戸が 2 枚とも開いているか　④門の灯りが消えているか　⑤2 つの向きが下絵と同じか
見本：ArtSource/raw/ch1/pose/road_big_guide.png, ArtSource/raw/ch1/pose/road_ref.png
→ `ArtSource/raw/ch1/road_big.png`
```
Pixel art game scenery sprite sheet on a flat magenta (#FF00FF) background, horizontal image, two equal halves: one object in the left half, one object in the right half. They do not touch each other or the center line, with a wide magenta gap between them.
IMAGE 1 is a sheet of plain 3D block models. It defines the exact position, size, shape, DIRECTION and CAMERA of both objects. Trace each one exactly and never turn it to a front view or a side view. The smooth plain surfaces are only placeholders. IMAGE 2 shows finished art of the same village and the forest road where these objects will stand. Match its hand-painted brushwork, wood and stone colors, light, pixel size and amount of detail exactly. Do not copy its objects.
Camera: orthographic, looking down from above at a steep angle, no perspective: all vertical edges are vertical and parallel, and parallel edges stay parallel. The upper side of every object is clearly visible.
Style: a richly detailed 2D illustration painted by hand in pixels, that gives a strong feeling of volume through painted light and shadow. It must look painted, NOT like a 3D render: no smooth gradients, no plastic or clay surfaces, no perfectly straight machine edges.
Story: the road from a small village into a deep forest, on an island where the earth shakes often. A short time ago the adults of the village sent their children away along this road and then went back to stand and fight. Everything here was left in a hurry. The mood is quiet and worried, not horror.
Left: a two-wheeled wooden handcart, abandoned with its load. Its front wheel has come off and lies flat on the ground in front of it, so the cart leans toward the viewer. The two shafts point to the upper right and rest on the ground. The load is a family's belongings, tied down with straw rope: three cloth bundles in cream, dull blue and ochre with knotted tops, a rolled cream blanket, a round wicker basket, and one small wooden child's chair lying on its side. Weathered planks with cracks and worn edges, iron bands on the wheels.
Right: the back gate of the village. Two thick log posts with a rough log across the top, tied with straw rope, wide enough for a cart. Two low plank gate leaves are swung wide open toward the viewer, one at each post. A short stretch of uneven stake fence on each side. One small square lantern hangs from the top log: it has gone out, its panes are dark. The space between the posts is empty and shows only the magenta background.
Clear light and shadow in 5 or 6 flat tones for each material. Low warm light of the setting sun from the top-left, slightly cool shadows, crisp square pixels of one single size, as if each object were about 160 pixels wide. Edges are a darker shade of the object's own color, no thick black outline.
NOT cute, not a toy, no people, no animals, no blood, no letters, no emblem, no cross, no flags, no red, no gold, no glow halo, no smoke, no sparkles, no flowers, no text, no numbers, no ground, no grass around the objects, no shadow on the ground, no pink or magenta tint on the objects.
```

## 1 章 9 面「森へ続く道」②道ばたの物 6 種（3×2）
見る所：①道しるべに文字が無いか　②渡した板が、真上に近い所から見た形のままか　③人形が布の人形に見え、本物の人に見えないか　④木剣が小さく、木でできているか　⑤6 つのドットの細かさがそろっているか
見本：ArtSource/raw/ch1/pose/road_props_guide.png, ArtSource/raw/ch1/pose/road_ref.png
→ `ArtSource/raw/ch1/road_props.png`
```
Pixel art game scenery sprite sheet on a flat magenta (#FF00FF) background, horizontal image: a grid of 3 columns and 2 rows of equal cells. One object per cell, nothing touching or crossing the cell edges, wide magenta gaps between objects.
IMAGE 1 is a sheet of plain 3D block models. It defines the exact position, size, shape, direction and CAMERA of every object. Trace it cell by cell. The smooth plain surfaces are only placeholders. IMAGE 2 shows finished art of the same village and the forest road where these objects will stand. Match its hand-painted brushwork, wood and stone colors, light, pixel size and amount of detail exactly. Do not copy its objects.
Camera: orthographic, looking down from above at a steep angle, no perspective: all vertical edges are vertical and parallel, and parallel edges stay parallel. The upper side of every object is clearly visible.
Style: a richly detailed 2D illustration painted by hand in pixels, that gives a strong feeling of volume through painted light and shadow. It must look painted, NOT like a 3D render: no smooth gradients, no plastic or clay surfaces, no perfectly straight machine edges.
Story: the road from a small village into a deep forest, on an island where the earth shakes often. A short time ago the adults of the village sent their children away along this road and then went back to stand and fight. Everything here was left in a hurry. The mood is quiet and worried, not horror.
Row 1: an old wooden signpost with two plain pointed boards in opposite directions, both completely blank, its foot held by stones, one board freshly tied on again with pale straw rope; a makeshift footbridge of three thick rough planks of different lengths, laid side by side and tied to two crossbars with straw rope, seen from high above, running up and down the picture; a dull blue cloth bundle that has come open on the ground, with two small dark loaves of bread and a little leather water bag on it, one piece of bread rolled off the cloth.
Row 2: a simple homemade rag doll with yarn hair and a plain ochre dress, clearly a small cloth toy with a blank face, sitting against a rounded grey stone, and next to it a small wooden practice sword for a child, lying flat on the ground; three little cairns of flat stacked pebbles, piled up as a wish for a safe journey; a tall roadside lamp post of rough wood with one arm, a small square lantern with a warm pale-yellow light hanging from the arm, its foot held by stones.
Wood: weathered brown with long grooves, cracks and knots drawn as shapes, not as blur. Cloth: worn, with painted folds and stitches.
Clear light and shadow in 5 or 6 flat tones for each material. Low warm light of the setting sun from the top-left, slightly cool shadows, crisp square pixels of one single size, as if each cell were about 100 pixels wide. Edges are a darker shade of the object's own color, no thick black outline.
NOT cute, not a toy, no people, no animals, no blood, no letters, no emblem, no cross, no flags, no red, no gold, no glow halo, no smoke, no sparkles, no flowers, no text, no numbers, no ground, no grass around the objects, no shadow on the ground, no pink or magenta tint on the objects.
```

# 1 章 10 面「深い森」（2026-12-26）
案は `CHAPTER1_REWORK.md` §21。下絵＝`Tools/scenery/c1_10_guides.py`。道・木・草・足跡・割れ目・割れ目をつなぐ根はコード。森の中の物は 11・12 面でも使う。まず①を作る。

## 1 章 10 面「深い森」①道をまたぐ大きな根と、大きな獣の骨（2×1）
見る所：①根が 1 本の太い弧で、下が大きく空いているか（自機と敵がくぐる）　②根に葉や枝が付いていないか　③骨のあばらが、地面から突き出た大きな爪のように見えるか　④骨に血や肉が無いか　⑤2 つの向きが下絵と同じか
見本：ArtSource/raw/ch1/pose/deep_big_guide.png, ArtSource/raw/ch1/pose/deep_ref.png
→ `ArtSource/raw/ch1/deep_big.png`
```
Pixel art game scenery sprite sheet on a flat magenta (#FF00FF) background, horizontal image, two equal halves: one object in the left half, one object in the right half. They do not touch each other or the center line, with a wide magenta gap between them.
IMAGE 1 is a sheet of plain 3D block models. It defines the exact position, size, shape, DIRECTION and CAMERA of both objects. Trace each one exactly and never turn it to a front view or a side view. The smooth plain surfaces and the ring lines are only placeholders. IMAGE 2 shows finished art of the same world and the forest floor where these objects will stand. Match its hand-painted brushwork, colors, light, pixel size and amount of detail exactly. Do not copy its objects.
Camera: orthographic, looking down from above at a steep angle, no perspective: all vertical edges are vertical and parallel, and parallel edges stay parallel. The upper side of every object is clearly visible.
Style: a richly detailed 2D illustration painted by hand in pixels, that gives a strong feeling of volume through painted light and shadow. It must look painted, NOT like a 3D render: no smooth gradients, no plastic or clay surfaces, no perfectly straight machine edges.
Story: a very old, dark forest on an island where the earth shakes often. Huge beasts live here. A few children passed through only a day ago. The mood is quiet, ancient and uneasy, not horror.
Left: one gigantic old tree root that an earthquake pushed up out of the ground, so it now stands as a wide arch over a forest path. A second, thinner root twists along it. Both ends split into a few thick fingers that go down into the earth between stones. Rough grey-brown bark with deep long grooves that follow the length of the root, knots, scars and torn bark, with patches of dark moss on the top side and a few thin rootlets and crumbs of soil hanging from the underside. The space under the arch is wide, empty and shows only the magenta background.
Right: the skeleton of an enormous beast, much bigger than a bear, half sunk into the ground and very old. The backbone lies on the ground. Two rows of long curved ribs stand up from it and bend inward like claws, one rib is broken off short. A long heavy skull with a dark eye socket and worn teeth lies in front, pointing to the right. The bone is weathered ivory-grey with cracks, chips and green-brown stains, and low mounds of dark moss cover parts of the spine.
Clear light and shadow in 5 or 6 flat tones for each material. Weak, pale evening light from the top-left, cool green-blue shadows, crisp square pixels of one single size, as if the root were about 240 pixels wide and the skeleton about 190 pixels wide. Edges are a darker shade of the object's own color, no thick black outline.
NOT cute, not a toy, no people, no living animals, no blood, no flesh, no letters, no emblem, no cross, no red, no gold, no glow, no smoke, no fire, no sparkles, no flowers, no leaves or branches with foliage, no text, no numbers, no ground, no grass around the objects, no shadow on the ground, no pink or magenta tint on the objects.
```

## 1 章 10 面「深い森」②森の中の物 6 種（3×2）
見る所：①頭の骨が作り物の飾りでなく、古い本物の骨に見えるか　②焚き火が消えているか　③靴が小さく、片方だけか　④きのこが地味な色か（赤・光るのは×）　⑤6 つのドットの細かさがそろっているか
見本：ArtSource/raw/ch1/pose/deep_props_guide.png, ArtSource/raw/ch1/pose/deep_ref.png
→ `ArtSource/raw/ch1/deep_props.png`
```
Pixel art game scenery sprite sheet on a flat magenta (#FF00FF) background, horizontal image: a grid of 3 columns and 2 rows of equal cells. One object per cell, nothing touching or crossing the cell edges, wide magenta gaps between objects.
IMAGE 1 is a sheet of plain 3D block models. It defines the exact position, size, shape, direction and CAMERA of every object. Trace it cell by cell. The smooth plain surfaces are only placeholders. IMAGE 2 shows finished art of the same world and the forest floor where these objects will stand. Match its hand-painted brushwork, colors, light, pixel size and amount of detail exactly. Do not copy its objects.
Camera: orthographic, looking down from above at a steep angle, no perspective: all vertical edges are vertical and parallel, and parallel edges stay parallel. The upper side of every object is clearly visible.
Style: a richly detailed 2D illustration painted by hand in pixels, that gives a strong feeling of volume through painted light and shadow. It must look painted, NOT like a 3D render: no smooth gradients, no plastic or clay surfaces, no perfectly straight machine edges.
Story: a very old, dark forest on an island where the earth shakes often. Huge beasts live here. A few children passed through only a day ago. The mood is quiet, ancient and uneasy, not horror.
Row 1: the old skull of a horned wild beast lying on the ground, with two curved horns, one horn chipped; a few scattered old bones, three long ones and one broken rib; a big cracked boulder with a smaller one beside it, their tops covered with thick dark moss that hangs over the edges.
Row 2: the place where children spent a night: a small ring of stones with cold black ashes and burnt sticks, completely out, and next to it a small worn dull-blue blanket left crumpled on the ground with a little cream cloth bundle on it; one single small child's leather shoe, worn, its lace open, next to a small wooden bowl and a wooden spoon; an old rotten tree stump with roots, moss on its top and a few flat dull tan mushrooms growing on its side.
Bone: weathered ivory-grey with cracks and green-brown stains. Moss: dark olive green, painted as small uneven clumps. Cloth: worn, with painted folds.
Clear light and shadow in 5 or 6 flat tones for each material. Weak, pale evening light from the top-left, cool green-blue shadows, crisp square pixels of one single size, as if each cell were about 90 pixels wide. Edges are a darker shade of the object's own color, no thick black outline.
NOT cute, not a toy, no people, no living animals, no blood, no flesh, no letters, no emblem, no cross, no red, no gold, no glow, no smoke, no fire, no sparkles, no flowers, no leaves or branches with foliage, no text, no numbers, no ground, no grass around the objects, no shadow on the ground, no pink or magenta tint on the objects.
```

# 1 章 11 面「森の奥深く」（2026-12-26）
案は `CHAPTER1_REWORK.md` §22。下絵＝`Tools/scenery/c1_11_guides.py`。地面・踏み跡・立っている木・草・這う根・光る目はコード。森の奥の物は 12 面でも使う。まず①を作る。きのこを紫・赤にしない（紫は背景色を抜く時に削れる。赤は敵の攻撃の色）。

## 1 章 11 面「森の奥深く」①きのこの生えた巨大な倒木と、爪で裂かれた大きな折れ木（2×1）
見る所：①倒木が左下から右上へ少し傾き、左の端がうろ（空洞）か　②きのこがくすんだ青灰で、光っていないか　③爪の跡が 4 本、太く深く、遠目にも見えるか　④折れ木に葉が付いていないか　⑤2 つの向きが下絵と同じか
見本：ArtSource/raw/ch1/pose/wild_big_guide.png, ArtSource/raw/ch1/pose/wild_ref.png
→ `ArtSource/raw/ch1/wild_big.png`
```
Pixel art game scenery sprite sheet on a flat magenta (#FF00FF) background, horizontal image, two equal halves: one object in the left half, one object in the right half. They do not touch each other or the center line, with a wide magenta gap between them.
IMAGE 1 is a sheet of plain 3D block models. It defines the exact position, size, shape, DIRECTION and CAMERA of both objects. Trace each one exactly and never turn it to a front view or a side view. The smooth plain surfaces and the ring bulges are only placeholders. IMAGE 2 shows finished art of the same forest and the forest floor where these objects will stand. Match its hand-painted brushwork, bark, moss, colors, light, pixel size and amount of detail exactly. Do not copy its objects.
Camera: orthographic, looking down from above at a steep angle, no perspective: all vertical edges are vertical and parallel, and parallel edges stay parallel. The upper side of every object is clearly visible.
Style: a richly detailed 2D illustration painted by hand in pixels, that gives a strong feeling of volume through painted light and shadow. It must look painted, NOT like a 3D render: no smooth gradients, no plastic or clay surfaces, no perfectly straight machine edges.
Story: the deepest part of a very old forest where almost no daylight comes in and no people walk. Huge beasts hunt here. The mood is quiet, damp and threatening, not gory.
Left: a gigantic fallen tree trunk that has been lying here for a hundred years. The left end is broken and hollow, with a black hole inside. At the right end a few thick torn roots stick out. Grey-brown bark with deep grooves along its length, soft rotten places, patches of thick dark moss on top. Flat shelf mushrooms grow on its side and a small group of tall mushrooms stands on top. All mushrooms have dull slate-blue caps with a few pale spots and pale tan stems, they look poisonous but do not glow.
Right: a huge old tree that snapped off long ago, only its thick standing lower trunk is left, with a jagged crown of long wood splinters at the broken top and heavy roots spreading over the ground. On the front of the trunk are four very long, deep, parallel claw marks that run diagonally down, ripped by an enormous beast: the bark is torn away and the pale raw wood shows, with curled splinters at the edges. Dark moss at the foot and on one side. One short broken branch on the right. No leaves at all.
Clear light and shadow in 5 or 6 flat tones for each material. Dim, greenish light from the top-left, deep blue-green shadows, crisp square pixels of one single size, as if the fallen trunk were about 220 pixels wide and the broken tree about 125 pixels wide. Edges are a darker shade of the object's own color, no thick black outline.
NOT cute, not a toy, no people, no living animals, no blood, no flesh, no letters, no emblem, no cross, no red, no gold, no glow, no smoke, no fire, no sparkles, no flowers, no text, no numbers, no ground, no grass around the objects, no shadow on the ground, no pink or magenta tint on the objects.
```

## 1 章 11 面「森の奥深く」②森の奥の物 6 種（3×2）
見る所：①きのこがくすんだ青灰か（紫・赤・光るのは×）　②いばらの枝に、結んだ布の目印が 1 つ見えるか　③巣穴の中が真っ暗で、獣が描かれていないか　④食べ跡に血や肉が無いか　⑤6 つのドットの細かさがそろっているか
見本：ArtSource/raw/ch1/pose/wild_props_guide.png, ArtSource/raw/ch1/pose/wild_ref.png
→ `ArtSource/raw/ch1/wild_props.png`
```
Pixel art game scenery sprite sheet on a flat magenta (#FF00FF) background, horizontal image: a grid of 3 columns and 2 rows of equal cells. One object per cell, nothing touching or crossing the cell edges, wide magenta gaps between objects.
IMAGE 1 is a sheet of plain 3D block models. It defines the exact position, size, shape, direction and CAMERA of every object. Trace it cell by cell. The smooth plain surfaces are only placeholders. IMAGE 2 shows finished art of the same forest and the forest floor where these objects will stand. Match its hand-painted brushwork, bark, moss, colors, light, pixel size and amount of detail exactly. Do not copy its objects.
Camera: orthographic, looking down from above at a steep angle, no perspective: all vertical edges are vertical and parallel, and parallel edges stay parallel. The upper side of every object is clearly visible.
Style: a richly detailed 2D illustration painted by hand in pixels, that gives a strong feeling of volume through painted light and shadow. It must look painted, NOT like a 3D render: no smooth gradients, no plastic or clay surfaces, no perfectly straight machine edges.
Story: the deepest part of a very old forest where almost no daylight comes in and no people walk. Huge beasts hunt here. The mood is quiet, damp and threatening, not gory.
Row 1: a group of five tall poisonous mushrooms of different heights with wide, sagging, dull slate-blue caps, a few pale spots, thin torn edges and pale tan stems; a low loose cluster of small mushrooms of the same kind; a tangle of dry brown thorn vines that arch over the ground, and on one upright twig in the middle a strip of torn cream cloth, tied there by a child as a way mark, clearly visible.
Row 2: one big dark-green fern with long arching fronds that open in a ring; the den of a beast under the roots of an old tree: a low mound of dark earth held by thick roots, dark moss on top, a wide opening at the front that is completely black inside, and one old bone lying in front of it; the remains of a beast's meal: a few black crow feathers and a small old ribcage, dry and clean.
Bark and earth: dark grey-brown. Moss and fern: dark green with cool shadows, painted as clear leaf shapes, not as noise. Bone: weathered ivory-grey.
Clear light and shadow in 5 or 6 flat tones for each material. Dim, greenish light from the top-left, deep blue-green shadows, crisp square pixels of one single size, as if each cell were about 90 pixels wide. Edges are a darker shade of the object's own color, no thick black outline.
NOT cute, not a toy, no people, no living animals, no blood, no flesh, no letters, no emblem, no cross, no red, no gold, no glow, no smoke, no fire, no sparkles, no flowers, no text, no numbers, no ground, no grass around the objects, no shadow on the ground, no pink or magenta tint on the objects.
```

# 1 章 12 面「獣のねぐら」（2026-12-26）
案は `CHAPTER1_REWORK.md` §23。下絵＝`Tools/scenery/c1_12_guides.py`。地面・立っている木・茂み・草・這う根・光る目はコード。まず①を作る。骨は全部、獣の骨（人の骨は×）。洞窟の中に目や獣を描かない（目はコードで光らせる）。

## 1 章 12 面「獣のねぐら」①古い木の根が抱えこんだ岩の洞窟と、積み上がった骨の山（2×1）
見る所：①洞窟の口が真っ暗で、中に目や獣が描かれていないか　②太い根が岩をつかんでいて、置いただけに見えないか　③岩がつるつるでなく、ひび・苔が描かれているか　④骨の山が、岩に骨を貼った形でなく、骨だけで積み上がっているか　⑤人の頭の骨が無いか
見本：ArtSource/raw/ch1/pose/lair_big_guide.png, ArtSource/raw/ch1/pose/lair_ref.png
→ `ArtSource/raw/ch1/lair_big.png`
```
Pixel art game scenery sprite sheet on a flat magenta (#FF00FF) background, horizontal image, two equal halves: one object in the left half, one object in the right half. They do not touch each other or the center line, with a wide magenta gap between them.
IMAGE 1 is a sheet of plain 3D block models. It defines the exact position, size, shape, DIRECTION and CAMERA of both objects. Trace each one exactly and never turn it to a front view or a side view. The smooth plain balls, the ring bulges and the thin dark seams are only placeholders. IMAGE 2 shows finished art of the same forest and the forest floor where these objects will stand. Match its hand-painted brushwork, rock, bark, moss, colors, light, pixel size and amount of detail exactly. Do not copy its objects.
Camera: orthographic, looking down from above at a steep angle, no perspective: all vertical edges are vertical and parallel, and parallel edges stay parallel. The upper side of every object is clearly visible.
Style: a richly detailed 2D illustration painted by hand in pixels, that gives a strong feeling of volume through painted light and shadow. It must look painted, NOT like a 3D render: no smooth gradients, no plastic or clay surfaces, no perfectly straight machine edges.
Story: a clearing at the very heart of a huge ancient forest at night, the lair of great beasts. A lonely child who can talk to animals lives here with them. The mood is eerie, cold and sad, not gory.
Left: the mouth of a beast's cave. Huge old boulders lean on each other, and the thick gnarled roots of an ancient tree grip them from above like long fingers and run down into the ground on both sides. Two thinner roots hang down over the opening. The wide low opening is completely black and empty. Rock and roots close tightly around it: no magenta gap may show between the opening and the rocks. The rock is cold grey, rough, cracked and layered, with chipped edges, damp dark streaks and patches of thick dark moss on top. In front of the opening lie a few old bones and two weathered animal skulls, one with horns.
Right: a big heap of old animal bones piled up over many years: long leg bones, ribs, shoulder blades, jaws and spines lying in every direction, large ones and small ones, tightly interlocked with black gaps between them. Four long curved ribs rise out of it on the right. Several animal skulls of different sizes lie in the heap: a horned bull skull, a wolf skull, a boar skull. The whole heap is made of bones only, there is no rock inside. Dark moss and dead leaves have gathered between the lowest bones.
Bone: weathered ivory-grey, darker and brownish near the ground, dry and clean.
Clear light and shadow in 5 or 6 flat tones for each material. Dim, cold moonlight from the top-left, deep blue shadows, crisp square pixels of one single size, as if the cave were about 225 pixels wide and the heap about 130 pixels wide. Edges are a darker shade of the object's own color, no thick black outline.
NOT cute, not a toy, no people, no living animals, no eyes in the dark, no human bones, no blood, no flesh, no letters, no emblem, no cross, no red, no gold, no glow, no smoke, no fire, no sparkles, no flowers, no text, no numbers, no ground, no grass around the objects, no shadow on the ground, no pink or magenta tint on the objects.
```

## 1 章 12 面「獣のねぐら」②ねぐらの物 6 種（3×2）
見る所：①獣の頭の骨が枝に結ばれ、細い骨がひもで吊られているか　②寝床の中に、くしゃっとした毛布が 1 枚見えるか　③折れた枝のからまりの、まん中が押し分けられているか　④隠れ場所が、子どもが作ったように粗く小さいか（中は空）　⑤6 つのドットの細かさがそろっているか
見本：ArtSource/raw/ch1/pose/lair_props_guide.png, ArtSource/raw/ch1/pose/lair_ref.png
→ `ArtSource/raw/ch1/lair_props.png`
```
Pixel art game scenery sprite sheet on a flat magenta (#FF00FF) background, horizontal image: a grid of 3 columns and 2 rows of equal cells. One object per cell, nothing touching or crossing the cell edges, wide magenta gaps between objects.
IMAGE 1 is a sheet of plain 3D block models. It defines the exact position, size, shape, direction and CAMERA of every object. Trace it cell by cell. The smooth plain surfaces, balls and tubes are only placeholders. IMAGE 2 shows finished art of the same forest and the forest floor where these objects will stand. Match its hand-painted brushwork, rock, bark, moss, colors, light, pixel size and amount of detail exactly. Do not copy its objects.
Camera: orthographic, looking down from above at a steep angle, no perspective: all vertical edges are vertical and parallel, and parallel edges stay parallel. The upper side of every object is clearly visible.
Style: a richly detailed 2D illustration painted by hand in pixels, that gives a strong feeling of volume through painted light and shadow. It must look painted, NOT like a 3D render: no smooth gradients, no plastic or clay surfaces, no perfectly straight machine edges.
Story: a clearing at the very heart of a huge ancient forest at night, the lair of great beasts. A lonely child who can talk to animals lives here with them. The mood is eerie, cold and sad, not gory.
Row 1: a crooked dead branch standing upright in a small ring of stones as a border mark of the beasts' land, a horned animal skull tied to its top with old rope, and thin bones hanging on strings from its side twigs; a large round nest of dry straw, dead grass and leaves where a beast sleeps, pressed flat in the middle, with one small crumpled old cream-colored blanket lying inside; a small low heap of old animal bones with one animal skull, made of bones only, no rock inside.
Row 2: a thick tangle of dry broken branches that blocks the way, but the middle has just been pushed apart by someone who forced a way through: the snapped ends there show pale fresh wood; a small rough shelter built by a child from sticks leaned against a cross branch and covered with leafy twigs and moss, low, crooked, with a dark empty opening at the front and one small cloth bundle beside it; a low flat boulder that beasts use to sharpen their claws, its top and front covered with many deep parallel pale scratch marks, moss at the back.
Wood: dark grey-brown. Straw: dull greyish tan. Moss and leaves: dark green with cool shadows, painted as clear leaf shapes, not as noise. Rock: cold grey, rough and cracked. Bone: weathered ivory-grey.
Clear light and shadow in 5 or 6 flat tones for each material. Dim, cold moonlight from the top-left, deep blue shadows, crisp square pixels of one single size, as if each cell were about 90 pixels wide. Edges are a darker shade of the object's own color, no thick black outline.
NOT cute, not a toy, no people, no living animals, no eyes in the dark, no human bones, no blood, no flesh, no letters, no emblem, no cross, no red, no gold, no glow, no smoke, no fire, no sparkles, no flowers, no text, no numbers, no ground, no grass around the objects, no shadow on the ground, no pink or magenta tint on the objects.
```

# 1 章 2・3 面の見せ場（昼の森。2026-12-26）
案は `CHAPTER1_REWORK.md` §25。下絵＝`Tools/scenery/c1_23_guides.py`。**地面・地割れ・水・岸の土・影はコード**（前に生成した「根ごと倒れた大木」は地面から浮いて不採用。今回は木と岩だけを生成し、地面との境目をコードで作る）。

## 1 章 2 面「荒れた森」地割れをまたいで倒れた、根鉢ごとの大木（1 つ）
見る所：①左の根鉢が土の塊に見え、根が放射状にそろって蜘蛛のように見えないか　②幹が左から右奥へ少し上がって倒れているか（真横は×）　③葉が付いていないか　④地面・土の台・地割れが描かれていないか　⑤昼の明るさか（暗い森の色は×）
見本：ArtSource/raw/ch1/pose/day_fallen_guide.png, ArtSource/raw/ch1/pose/day_ref.png
→ `ArtSource/raw/ch1/day_fallen.png`
```
Pixel art game scenery sprite on a flat magenta (#FF00FF) background, horizontal image, one single object in the middle with a wide magenta margin on all sides.
IMAGE 1 is a plain 3D block model. It defines the exact position, size, shape, DIRECTION and CAMERA of the object. Trace it exactly and never turn it to a side view. The smooth plain surfaces, the ring bulges and the round balls are only placeholders. IMAGE 2 shows finished art of the same forest: a fallen trunk, living trees and the ground where this object will lie. Match its hand-painted brushwork, bark, moss, colors, daylight, pixel size and amount of detail exactly. Do not copy its objects or its mushrooms.
Camera: orthographic, looking down from above at a steep angle, no perspective: all vertical edges are vertical and parallel, and parallel edges stay parallel. The upper side of every object is clearly visible.
Style: a richly detailed 2D illustration painted by hand in pixels, that gives a strong feeling of volume through painted light and shadow. It must look painted, NOT like a 3D render: no smooth gradients, no plastic or clay surfaces, no perfectly straight machine edges.
Story: a wild forest near a village on an island of earthquakes, late morning, soft warm sunlight through the leaves. Peaceful but uneasy: the animals have noticed something.
Object: a great old tree that an earthquake has just thrown over, torn out of the ground together with its roots. On the left stands the upturned root plate: one heavy, thick, ragged slab of brown earth, taller than the trunk, with small stones, clods and fine root hairs in it. A few broken roots of very different length and thickness stick out of the earth in uneven directions, some bent, some snapped, NOT spread evenly like the legs of a spider. From it the thick trunk lies toward the right and slightly up into the distance, getting thinner, and ends in a rough broken end with splinters. Grey-brown bark with deep long grooves, a long strip of bark torn off that shows pale fresh wood, two broken branch stubs on top and one bent under the trunk. Flat patches of moss on the upper side. No leaves. A few clods and stones lie at the foot of the root plate.
Clear light and shadow in 5 or 6 flat tones for each material. Soft warm daylight from the top-left, cool blue-green shadows, medium brightness, not dark and not high-contrast, crisp square pixels of one single size, as if the whole tree were about 220 pixels wide. Edges are a darker shade of the object's own color, no thick black outline.
NOT cute, not a toy, no people, no animals, no mushrooms, no flowers, no letters, no emblem, no red, no gold, no glow, no smoke, no sparkles, no text, no numbers, no ground, no grass around the objects, no shadow on the ground, no pink or magenta tint on the objects. No crack, no pit, no hill, no soil base under the trunk.
```

## 1 章 3 面「けもの道」水場の、湧き水の岩と岸の石（2×1）
見る所：①岩の割れ目から細い水が 1 本だけ落ちているか　②池・水たまりが描かれていないか（水はコードで描く）　③岩がつるつるでなく、ひび・段・苔があるか　④右の石の列が弓なりで、上側（水の入る所）が空いているか　⑤人が積んだ石垣に見えないか
見本：ArtSource/raw/ch1/pose/day_spring_guide.png, ArtSource/raw/ch1/pose/day_ref.png
→ `ArtSource/raw/ch1/day_spring.png`
```
Pixel art game scenery sprite sheet on a flat magenta (#FF00FF) background, horizontal image, two equal halves: one object in the left half, one object in the right half. They do not touch each other or the center line, with a wide magenta gap between them.
IMAGE 1 is a sheet of plain 3D block models. It defines the exact position, size, shape, DIRECTION and CAMERA of both objects. Trace each one exactly and never turn it to a front view or a side view. The smooth plain balls and the ring bulges are only placeholders. IMAGE 2 shows finished art of the same forest: a fallen trunk, living trees and the ground where this object will lie. Match its hand-painted brushwork, bark, moss, colors, daylight, pixel size and amount of detail exactly. Do not copy its objects or its mushrooms.
Camera: orthographic, looking down from above at a steep angle, no perspective: all vertical edges are vertical and parallel, and parallel edges stay parallel. The upper side of every object is clearly visible.
Style: a richly detailed 2D illustration painted by hand in pixels, that gives a strong feeling of volume through painted light and shadow. It must look painted, NOT like a 3D render: no smooth gradients, no plastic or clay surfaces, no perfectly straight machine edges.
Story: a wild forest near a village on an island of earthquakes, late morning, soft warm sunlight through the leaves. Peaceful but uneasy: the animals have noticed something.
Left: a group of big old boulders leaning on each other, with a natural spring. From a dark crack in the middle one thin clear stream of water runs down over the lowest stone and ends at its foot. The rock around the stream is wet and darker. Warm grey stone, rough, cracked, in tilted natural layers with chipped edges, thick soft green moss on the tops, small ferns in the gaps, one gnarled tree root that creeps down over the right boulder.
Right: a low curved row of eight natural shore stones of different sizes, open toward the top like a smile, half sunk into the ground, worn round by water, wet and dark on their inner upper side, moss on some of them, a few blades of reed grass between them. It looks natural, not built by people, not a wall.
Clear light and shadow in 5 or 6 flat tones for each material. Soft warm daylight from the top-left, cool blue-green shadows, medium brightness, not dark and not high-contrast, crisp square pixels of one single size, as if the boulders were about 105 pixels wide and the row of stones about 105 pixels wide. Edges are a darker shade of the object's own color, no thick black outline.
NOT cute, not a toy, no people, no animals, no mushrooms, no flowers, no letters, no emblem, no red, no gold, no glow, no smoke, no sparkles, no text, no numbers, no ground, no grass around the objects, no shadow on the ground, no pink or magenta tint on the objects. No pond, no pool, no puddle.
```

# 1 章 1 面「砂浜」の見せ場（朝の浜。2026-12-26）
案は `CHAPTER1_REWORK.md` §26。下絵＝`Tools/scenery/c1_1_guides.py`。砂・影・足跡・波・岩・草はコード。前に生成した物が「雰囲気に合っていない」となったので、**日に焼けて白っぽい木**にし、すそはコードで砂に埋める。

## 1 章 1 面「砂浜」引き上げた漁の舟・干した網・伏せた小舟・浮き玉と籠（2×2）
見る所：①木が日に焼けた明るい灰茶か（濃い茶は敵とまぎれるので×）　②舟の向きが下絵と同じで、上から中が見えるか　③網が布でなく、目の透ける網に見えるか　④砂・地面・水が描かれていないか　⑤4 つのドットの細かさがそろっているか
見本：ArtSource/raw/ch1/pose/shore_guide.png, ArtSource/raw/ch1/pose/shore_ref.png
→ `ArtSource/raw/ch1/shore.png`
```
Pixel art game scenery sprite sheet on a flat magenta (#FF00FF) background, horizontal image: a grid of 2 columns and 2 rows of equal cells. One object per cell, nothing touching or crossing the cell edges, wide magenta gaps between objects.
IMAGE 1 is a sheet of plain 3D block models. It defines the exact position, size, shape, DIRECTION and CAMERA of every object. Trace it cell by cell and never turn an object to a side view. The smooth plain tubes and balls are only placeholders. IMAGE 2 shows finished art of the same island: on the left the beach where these objects will lie, on the right a fallen tree. Match its hand-painted brushwork, soft morning colors, light, pixel size and amount of detail exactly. Do not copy its objects.
Camera: orthographic, looking down from above at a steep angle, no perspective: all vertical edges are vertical and parallel, and parallel edges stay parallel. The upper side of every object is clearly visible.
Style: a richly detailed 2D illustration painted by hand in pixels, that gives a strong feeling of volume through painted light and shadow. It must look painted, NOT like a 3D render: no smooth gradients, no plastic or clay surfaces, no perfectly straight machine edges.
Story: a quiet beach of a small fishing village on an island of earthquakes, early morning. The fishermen were here a moment ago and ran away. Everything is old, used every day and mended many times. Peaceful, but strangely empty.
Top left: a wooden fishing boat pulled up from the sea onto three round logs, leaning slightly to one side. Overlapping planks, some replaced with newer lighter ones, worn rim, three rowing benches, one long oar lying inside, a short mast with a small rolled-up cream sail tied to its crossbar with ropes, dried white salt marks and a little dry seaweed low on the hull, a short mooring rope at the bow.
Top right: a drying rack of crooked driftwood poles tied with rope, and a wide fishing net hung over it to dry. It is a real knotted net with an open mesh, thin olive-grey twine: the flat magenta background must be visible through many of the holes. It hangs in uneven folds with a torn, half-mended place, small wooden floats along its lower edge, and one end lies in a heap at the foot of the right pole.
Bottom left: a small old rowing boat lying upside down, its worn keel and planks facing up, patched with one board and dark tar lines, one oar leaning against it.
Bottom right: a round woven basket with some dark green seaweed hanging over its rim, and beside it five glass fishing floats of different sizes in rope nets, dull sea-green glass with a small soft reflection, no glow.
Wood: sun-bleached and salt-worn, light greyish tan with visible grain, clearly LIGHTER than dark brown. Rope: pale straw. Sail: dull cream.
Clear light and shadow in 5 or 6 flat tones for each material. Soft warm morning sunlight from the top-left, cool bluish shadows, medium brightness, not high-contrast, crisp square pixels of one single size, as if the big boat were about 125 pixels wide and the net rack about 110 pixels wide. Edges are a darker shade of the object's own color, no thick black outline.
NOT cute, not a toy, not new, not a luxury boat, no people, no animals, no fish, no letters, no emblem, no flag, no red, no gold, no glow, no sparkles, no text, no numbers, no sand, no ground, no water, no shadow on the ground, no pink or magenta tint on the objects.
```

# 1 章の地図（2026-12-27）
マップの画面の、島 1 枚の絵。前の地図は、作り直した面と合わない（畑が門の外・噴水・難破船・尖塔の教会・風車・赤と青の屋根・紫の遺跡）。下絵＝`Tools/scenery/c1_map_guide.py`（面の位置 `SPOTS` は、入れる時の `StageData.mapPosition` の元。番号入りは `ArtSource/work/map_c1_番号入り.png`）。
- **印・番号・道の点線はゲームが描く**ので、絵には入れない
- 左下の岩礁の折れた柱は 0 章の封印跡（★案。開発者が要らなければ、その 1 文と下絵の柱を消す）

## 1 章の地図「セルペンティア島」（真四角 1 枚）
見る所：①畑が門の内側（柵の中）にあるか　②噴水・難破船・風車・高い尖塔・赤や青の屋根が残っていないか　③村の奥でいちばん大きいのが、灯りのついた村長の家か　④右の森が下へ行くほど暗く、道が途中で消えるか　⑤文字・番号・点線・丸い印が描かれていないか　⑥左下の小舟から大門まで、道がつながっているか
見本：ArtSource/raw/ch1/pose/map_guide.png, ArtSource/raw/ch1/pose/map_places.png, ArtSource/raw/ch1/pose/map_ref.png
→ `ArtSource/raw/ch1/map_c1.png`
```
Pixel art game world map, one square image, a whole island seen from above, framed by a narrow torn parchment border.
IMAGE 1 is a plain block layout. It defines the exact position and size of every place, road, field, building, forest and rock. Follow it exactly: do not move, add, remove or mirror any place. Its flat colors, smooth coastline and round trees are only placeholders.
IMAGE 2 shows twelve finished places of this island, in order, left to right and top to bottom. The buildings and landmarks on the map must be recognizable small versions of these: same materials, same roofs, same muted colors.
IMAGE 3 shows pieces of an older map. Use it only for how small things are drawn on a map: rugged rocky cliffs, little rocks in the shallow water, dense tree crowns, torn paper edge, pixel size. It is too bright and too colorful: make the new map darker, warmer and more muted.
Camera: orthographic, looking down from above at a steep angle, no perspective, the same view for every building and tree. No sky, no horizon.
Style: a richly detailed 2D illustration painted by hand in pixels, with a strong feeling of volume through painted light and shadow. It must look painted, NOT like a 3D render. Light from the top-left, cool shadows.
Story: an island of earthquakes at the edge of the world. A small, poor fishing village lives between the sea and a deep forest. It is quiet, because the people have just heard the alarm bell. Thin dark cracks from the earthquakes run through the ground, as drawn in IMAGE 1.
Lower left: a pale sand beach in shallow turquoise water. One small wooden fishing boat with a rolled-up cream sail is pulled up on the sand, with a drying net rack beside it.
From the beach a narrow dirt road leads up to the right through a green daylight forest: first past a great tree torn out by its roots, lying beside the road, then past mossy boulders with a small spring pool, then to the main gate of the village.
Center and upper middle: the village, inside one low fence of rough logs. At the bottom of the fence stands the main gate: a simple open wooden gate with a flat shingle roof on leaning log posts. Directly behind the gate, INSIDE the fence, lie the four fields on both sides of the road: two of ripe wheat with haystacks and two with rows of green vegetables. Above the fields is a round cobblestone square with a roofed stone well in the middle and four poor market stalls with patched, faded striped cloth. Around and above the square stand a few small crooked houses with brown wooden shingle roofs or straw roofs, and one small, low stone chapel with a round window glowing warm yellow and a tiny wooden bell frame on its roof. At the top of the village stands the largest building, the house of the village chief: a wide, low, brown-roofed wooden house with a wide open door full of warm lamp light.
Right side of the fence: a small back gate. From it a road with an abandoned loaded cart leads into the forest on the right.
The whole right side: old, deep, dark green forest, darker and denser toward the bottom. The road passes under a huge arch of tree roots, becomes a faint trail and then disappears. Further down, with no road at all, a tall broken tree trunk with claw marks stands in a tiny clearing.
Lower right: a cold grey rocky hollow with the black mouth of a beast den, held by thick old tree roots, with weathered animal bones on the ground in front of it.
Lower left corner, in the sea: a small dark reef with a few broken, very old grey stone pillars.
Colors: muted and earthy. Old wood brown, straw, dull olive green, dark blue-green, grey stone, pale sand, deep teal sea. The only bright spots are the warm lights of the chapel window and the chief's door.
Clear light and shadow in 5 or 6 flat tones for each material, crisp square pixels of one single size, readable when shown small.
NO text, NO letters, NO numbers, NO icons, NO map pins, NO circles, NO dotted line, NO compass, NO fountain, NO shipwreck, NO windmill, NO tall church tower, NO castle walls, NO stone towers, NO red roofs, NO blue roofs, NO palm trees, NO purple, NO people, NO animals, NO monsters, NO dragon, NO glow effects, NO sparkles. NOT cute, not a toy.
```
- **結果（2026-12-27 採用）**：1 回目は、ねぐらの前の頭の骨が人に見えたので、絵を渡して「そこだけ獣の頭の骨に」と描き直した。ほかの所はほぼ変わらなかった。小さい直しは、作り直すより「1 つだけ変える」で頼むのがよい
- 2 章の地図は明るく鮮やかなまま。2 章の背景を作り直す時に、同じやり方（下絵＋面の景色 12 枚＋前の地図の切り抜き）で描き直す
