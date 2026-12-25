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

## 2 章 4 面①見張り台
見本：ArtSource/raw/ch2/pose/river_v2_watch_post_guide.png, ArtSource/raw/ch2/river_watch_post.png
→ `ArtSource/raw/ch2/river_v2_watch_post.png`
```
Pixel art game scenery object, ONE elven river watchtower on a flat magenta (#FF00FF) background, vertical image, wide empty margin on every side.
IMAGE 1 is a plain 3D block model. It defines the exact shape, proportions, rotation and CAMERA. Trace it: every post, the floor, the railing, the ladder, the banner, the roof and the rocks stay at the same place, the same size and the same angle as in image 1. IMAGE 2 is only a reference for materials, colors and level of detail. Its camera is WRONG (seen from the side): do not copy its angle.
Camera: orthographic, looking down from above at a steep angle, no perspective, all vertical posts stay perfectly parallel. The top surfaces must be clearly visible: the upper side of the roof, the whole plank floor of the platform between the posts, the top ends of the logs, the tops of the rocks.
Materials: rough round logs with bark, knots and visible grain, joints bound with old rope; a roof of large overlapping leaves laid in rows like shingles, moss at the edges; floor planks with small gaps; ivy hanging over a part of the railing; a worn green cloth banner with a torn lower edge and one simple pale leaf emblem; mossy grey boulders at the feet of the posts, a few tufts of grass. Old, quiet, well cared for by hand. The tower is empty: no people.
Keep large calm surfaces with clear light and shadow: detail comes from planks, leaves and rope, not from noise. Strong light from the top-left, muted natural greens and browns, crisp square pixels, a thin dark outline.
NOT cute, no cartoon shine, no sparkles, no glowing lights, no lantern light, no flowers, no text, no ground, no water, no shadow on the ground, no pink or magenta tint on the object.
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
