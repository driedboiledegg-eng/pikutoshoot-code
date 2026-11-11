# 1章（深い森と小さな村）の追加の絵のプロンプト（2026-11-10）

1章の敵のうち、まだ絵が無い2体（投石紐を持つ羊飼い・投石器を持つ見張り番）。`Tools/generate_art.py` がこの文書を読む。

```
python3 Tools/generate_art.py docs/CHAPTER1_PROMPTS.md --list     # 作る物を並べるだけ
python3 Tools/generate_art.py docs/CHAPTER1_PROMPTS.md            # まだ無い絵を作る（ArtSource/raw/enemy_parts/ に出る）
python3 Tools/build_enemy_parts.py Tools/enemy_parts/shepherd.json
python3 Tools/build_enemy_parts.py Tools/enemy_parts/watchman.json
```
その後 Unity で「Tools/ストーリー/1章の羊飼い・見張り番を作る（投石紐・投石器）」。

## 敵の部品（1章の人間）　→ `ArtSource/raw/enemy_parts/<名前>_sheet.png`
1章の決まり（docs/DESIGN.md「敵の部品」）：中身の無い殻（顔は黒い空洞）、殻は明るめ、人間の名残を1つ。肩当ては付けない（雑魚）。**武器は描かない**（投石紐・投石器はゲームの武器の絵を持たせる）。
上の段に組み上がった見本、下の段に部品を左から：頭・胴・上腕×2・手×2（漁師と同じ6つ）。

→ `ArtSource/raw/enemy_parts/shepherd_sheet.png`
```
Pixel art game sprite sheet on a flat magenta (#FF00FF) background, 16-bit era, crisp 1-pixel dark outlines, front view slightly from above, no text, no weapon in the hands.
The character is a village shepherd, but an empty hollow shell: where the face should be there is only a pitch-black empty hole, no eyes, no face, no skin. Bright, light colors (undyed cream wool, light brown leather) so the shell does not sink into dark ground.
Top row (centered): the fully assembled character, floating, arms slightly out to the sides, empty hands closed as if gripping something.
Bottom row, left to right, each part separated by wide gaps, parts must not touch:
1. head: a soft cream wool hood pulled up, with a sprig of dry grass tucked in the brim, the black empty hole where the face would be
2. torso: a thick undyed sheep-wool cape over a light brown tunic, a small wooden sheep bell on a cord at the chest (the one human keepsake), a short cloth skirt at the hips
3. upper arm (pointing down): a plain cream sleeve
4. upper arm (mirror of 3)
5. hand: a bare light-brown hand, closed fist
6. hand (mirror of 5)
```

→ `ArtSource/raw/enemy_parts/watchman_sheet.png`
```
Pixel art game sprite sheet on a flat magenta (#FF00FF) background, 16-bit era, crisp 1-pixel dark outlines, front view slightly from above, no text, no weapon in the hands.
The character is a village night watchman, but an empty hollow shell: where the face should be there is only a pitch-black empty hole, no eyes, no face, no skin. Bright, light colors (pale grey-blue cloak, light tan leather) so the shell does not sink into dark ground.
Top row (centered): the fully assembled character, floating, arms slightly out to the sides, empty hands closed as if gripping something.
Bottom row, left to right, each part separated by wide gaps, parts must not touch:
1. head: a wide-brimmed pale felt hat with a thin band, the black empty hole where the face would be
2. torso: a short pale grey-blue watchman's cloak over a light tan jerkin, a small brass whistle on a cord at the chest (the one human keepsake), a leather pouch of pebbles on the belt
3. upper arm (pointing down): a pale grey-blue sleeve with a leather bracer
4. upper arm (mirror of 3)
5. hand: a light tan leather glove, closed fist
6. hand (mirror of 5)
```
