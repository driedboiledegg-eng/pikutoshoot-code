# 生成プロンプト（2026-10-31）戦闘画面の下の専用エリア

並びは `docs/ui_mock_battle_v2.png`。決まりはこれまでと同じ：背景はマゼンタ（#FF00FF）、文字は入れない、部品の間を広く空ける、ドット絵。

## デザインの方向：「古い作戦机」
- 今のHP・MPのゲージ（木の枠と真鍮、左に赤いハート・青い宝石）に合わせ、**暗い木の板に真鍮の縁取り**の机にする
- 戦場（明るい地面）と分けるため、**暗く、落ち着いた色**。飾りは縁と角だけに寄せ、真ん中は無地（カード・数字が乗る）
- カードを置く所は**くぼみ（受け皿）**にする。カードが少ない時も、空いた受け皿が見えて寂しくない
- 自動のスキルは**丸い真鍮のメダルの受け**、状態の印は**細い溝**に並べる
- 上の縁の真ん中に**宝石の飾り**。HPが少ない時は、この宝石とHPのハートが赤く光る（コードで明滅）
- MPの球は**真鍮の爪で支えたガラスの球**。中身（青い液）はコードで下から溜める

---

## 1. エリアの板（9分割で伸ばす）と上の縁
```
Pixel art game UI sprite sheet on a flat magenta (#FF00FF) background, pieces clearly separated with wide gaps, front view, no text, no letters, no numbers.
Style: medieval fantasy, an old commander's war table, dark stained wooden planks with polished brass trim and small rivets, crisp 1-pixel outlines, limited palette, 16-bit era, calm and dark so bright UI cards stand out on it.
1. a large rectangular panel (about 240x120 pixels) made of dark horizontal wooden planks, a thick brass frame on all four edges with ornate brass corner fittings and rivets, the inner area plain dark wood with very subtle grain (no objects in the middle), designed for 9-slice stretching: corners decorated, edges a simple repeating pattern.
2. a horizontal top trim strip (about 240x14 pixels): a polished brass rail with tiny rivets, simple and repeatable left-to-right, with a small empty round socket in the exact center (about 14x14) for a gem.
3. the center gem for that socket, two versions side by side: a calm dark teal faceted gem with a tiny highlight, and the same gem glowing bright red with a soft red glow (warning state), each about 14x14.
4. a thin horizontal divider line (about 200x4 pixels): a brass inlay line in the wood with a tiny diamond ornament in the middle.
```

## 2. HPのバーの枠（大きく、横に伸ばす）
今の `gauge_hp` と同じ考え方で、エリアの幅いっぱいの太いバーにする。中身の棒はコードで描く。
```
Pixel art game UI sprite sheet on a flat magenta (#FF00FF) background, pieces clearly separated with wide gaps, front view, no text, no letters, no numbers.
Style: medieval fantasy, dark wood and polished brass, crisp 1-pixel outlines, limited palette, 16-bit era.
1. a long horizontal health bar frame (about 200x22 pixels): a brass-rimmed dark wooden slot with a deep empty black inner channel (the inner channel is plain flat black, about 170x10, for the fill drawn by code), on the left end a red heart crystal set in a brass cap, the right end a small rounded brass cap, designed for 9-slice stretching (only the middle of the channel repeats).
2. the same red heart crystal alone, two versions side by side: normal (deep red with a white highlight) and glowing bright (lighter red with a soft red glow), each about 18x18.
3. a tiny brass tick mark (about 3x14 pixels) for marking 50% and 25% on the bar.
```

## 3. MPの球
中は空っぽ（マゼンタ）。青い液はコードで下から溜め、上にハイライトを重ねる。
```
Pixel art game UI sprite sheet on a flat magenta (#FF00FF) background, pieces clearly separated with wide gaps, front view, no text, no letters, no numbers.
Style: medieval fantasy, polished brass and glass, crisp 1-pixel outlines, limited palette, 16-bit era.
1. a round glass orb frame about 44x44 pixels held by four curved brass claws, sitting on a small brass base; the glass rim is a thin light-blue outline and the inside of the orb is completely empty and filled with the flat magenta background (it will be filled by code).
2. a glass highlight overlay for the orb, same size: only a soft white curved reflection on the upper left and a small sparkle, everything else flat magenta.
3. a tiny white tick mark (about 6x2 pixels) to mark skill costs on the orb's rim.
```

## 4. カードの受け皿・自動スキルの受け・状態の印の溝
```
Pixel art game UI sprite sheet on a flat magenta (#FF00FF) background, pieces clearly separated with wide gaps, front view, no text, no letters, no numbers.
Style: medieval fantasy war table, dark wood with brass, crisp 1-pixel outlines, limited palette, 16-bit era, calm and dark.
1. an empty square card socket carved into dark wood (about 44x44 pixels): a recessed slot with a darker inner floor, a thin brass edge, and tiny brass corner pins; plain empty center (a card will sit on top of it).
2. the same socket in a highlighted version: the brass edge glowing soft cyan (used when a card is selected).
3. a small round brass medallion holder (about 26x26 pixels) with an empty dark circular center, for automatic skill icons; and next to it the same holder with a soft green glow on the rim (skill just triggered).
4. a thin horizontal groove carved into the wood (about 120x12 pixels) with brass end caps, for a row of small status icons, designed for 9-slice stretching.
```

---

## 作り方のメモ（コード側でやること）
- 板・HPの枠・溝は9分割（Sliced）で、画面の幅に合わせて伸ばす
- HPの中身の棒・減った分の白い棒・MPの青い液は、今まで通りコードで描く（絵は枠だけ）
- HPが25%を切った時：上の縁の宝石とHPのハートを赤い版に替えて明滅させる
- 絵ができたら `Assets/Resources/UI/HUD/` に置く（ファイル名は作る時に決める）。マゼンタの抜きは今まで通り
