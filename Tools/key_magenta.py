# -*- coding: utf-8 -*-
"""マゼンタ（#FF00FF）の背景を抜いて、透過PNGにする（2026-11-04）。
使い方（Windows は python3 の代わりに py -3）：
  python3 Tools/key_magenta.py <入れたフォルダ> [出すフォルダ] [--fit <一覧のtxt>]
  出すフォルダを省くと Assets/Resources/UI/Build に入れる。
  --fit docs/ui_prompts_build.txt を付けると、抜いた後に透明の余白を切り落とし、
  一覧の「大きさ」（例 320x64）に縮める（ドット絵なので最近傍で縮める）。
  ・角の色がマゼンタに近い画像だけ処理する（それ以外はそのままコピー）
  ・外側から続いているマゼンタだけを消す（絵の中のマゼンタは残す）
  ・縁のにじみ（マゼンタが混ざった画素）は、マゼンタ成分を引いて半透明にする
必要な物：pip install pillow
"""
import os, re, sys
from collections import deque
from PIL import Image

KEY = (255, 0, 255)
TOL = 60   # どのくらい近ければマゼンタと見なすか

def near(c, tol=TOL):
    return abs(c[0] - KEY[0]) <= tol and abs(c[1] - KEY[1]) <= tol and abs(c[2] - KEY[2]) <= tol

def key_out(src, dst):
    img = Image.open(src).convert("RGBA")
    w, h = img.size
    px = img.load()
    corners = [px[0, 0], px[w - 1, 0], px[0, h - 1], px[w - 1, h - 1]]
    if sum(1 for c in corners if near(c)) < 2:
        img.save(dst)
        return False
    seen = bytearray(w * h)
    q = deque()
    for x in range(w):
        for y in (0, h - 1):
            if near(px[x, y]): q.append((x, y)); seen[y * w + x] = 1
    for y in range(h):
        for x in (0, w - 1):
            if near(px[x, y]) and not seen[y * w + x]: q.append((x, y)); seen[y * w + x] = 1
    while q:
        x, y = q.popleft()
        px[x, y] = (0, 0, 0, 0)
        for nx, ny in ((x + 1, y), (x - 1, y), (x, y + 1), (x, y - 1)):
            if 0 <= nx < w and 0 <= ny < h and not seen[ny * w + nx]:
                c = px[nx, ny]
                if near(c):
                    seen[ny * w + nx] = 1; q.append((nx, ny))
                elif near(c, 140):
                    # 縁のにじみ：マゼンタの混ざり具合を透明度にする
                    r, g, b, a = c
                    m = max(0.0, min(1.0, (min(r, b) - g) / 255.0))
                    px[nx, ny] = (r, g, b, int(a * (1.0 - m * 0.9)))
                    seen[ny * w + nx] = 1
    img.save(dst)
    return True

def read_sizes(txt):
    """一覧（名前 | 大きさ | …）から 名前 → (幅, 高さ) を読む"""
    sizes = {}
    for line in open(txt, encoding="utf-8"):
        t = line.strip()
        if not t or t.startswith("#"): continue
        parts = [x.strip() for x in t.split("|")]
        if len(parts) < 2: continue
        m = re.match(r"(\d+)\s*[x×]\s*(\d+)", parts[1])
        if m: sizes[parts[0]] = (int(m.group(1)), int(m.group(2)))
    return sizes

def fit(path, size):
    """透明の余白を切り落とし、指定の大きさに最近傍で縮める（縦横比は保ち、指定の枠に収める）"""
    img = Image.open(path).convert("RGBA")
    box = img.getbbox()
    if box: img = img.crop(box)
    w, h = img.size
    tw, th = size
    k = min(tw / w, th / h)
    nw, nh = max(1, round(w * k)), max(1, round(h * k))
    img = img.resize((nw, nh), Image.NEAREST)
    img.save(path)
    return nw, nh

def main():
    args = [a for a in sys.argv[1:]]
    fit_txt = None
    if "--fit" in args:
        i = args.index("--fit")
        fit_txt = args[i + 1]
        del args[i:i + 2]
    if not args:
        print(__doc__); return
    src_dir = args[0]
    dst_dir = args[1] if len(args) > 1 else os.path.join(os.path.dirname(os.path.dirname(os.path.abspath(__file__))), "Assets", "Resources", "UI", "Build")
    os.makedirs(dst_dir, exist_ok=True)
    sizes = read_sizes(fit_txt) if fit_txt else {}
    for name in sorted(os.listdir(src_dir)):
        if not name.lower().endswith((".png", ".jpg", ".jpeg", ".webp")): continue
        base = os.path.splitext(name)[0]
        out = os.path.join(dst_dir, base + ".png")
        done = key_out(os.path.join(src_dir, name), out)
        note = ""
        if base in sizes:
            nw, nh = fit(out, sizes[base])
            note = f"　→ {nw}x{nh} に縮めた"
        print(("抜いた " if done else "そのまま ") + out + note)

if __name__ == "__main__":
    main()
