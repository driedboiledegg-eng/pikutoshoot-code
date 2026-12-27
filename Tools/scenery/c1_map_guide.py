#!/usr/bin/env python3
"""1 章の地図の下絵（面の順番どおりの並び）と、12 面の景色の見本。
  ArtSource/raw/ch1/pose/map_guide.png … 生成に渡す下絵（文字なし）
  ArtSource/raw/ch1/pose/map_places.png … 12 面の景色（面の札の横長の絵を 3×4 に並べた物）
  ArtSource/raw/ch1/pose/map_ref.png … 前の地図から、合っている所（海岸・森・紙のふち）だけを切り抜いた、地図の描き方の見本
  ArtSource/work/map_c1_番号入り.png … 開発者が見る用（面の番号と道）
SPOTS は、出来た絵をゲームに入れる時の印の位置（StageData.mapPosition。左下が 0,0）の元。
絵が届いた後の本当の位置は、C1_Stage*_Data.asset の mapPosition（出来た絵の道に合わせて直した）"""
import math, os, random
from PIL import Image, ImageDraw, ImageFont, ImageFilter
N = 1254
SPOTS = [(.15, .17), (.25, .285), (.37, .375), (.50, .455), (.50, .555), (.45, .665), (.545, .75), (.47, .875),
         (.715, .69), (.80, .535), (.745, .365), (.83, .195)]
P = lambda x, y: (x * N, (1 - y) * N)
rnd = random.Random(5)
COAST = [(.10, .115), (.20, .095), (.33, .13), (.40, .17), (.50, .12), (.58, .105), (.64, .13), (.72, .09), (.86, .075), (.95, .13), (.965, .27), (.94, .38),
         (.965, .52), (.95, .66), (.965, .76), (.90, .87), (.80, .93), (.70, .945), (.56, .965), (.42, .96), (.33, .92), (.22, .915), (.12, .83), (.11, .74),
         (.075, .64), (.10, .55), (.06, .46), (.08, .36), (.12, .28), (.075, .20)]


def smooth(pts, k=3):
    for _ in range(k):
        pts = [q for i in range(len(pts)) for a, b in [(pts[i], pts[(i + 1) % len(pts)])]
               for q in ((a[0] * .75 + b[0] * .25, a[1] * .75 + b[1] * .25), (a[0] * .25 + b[0] * .75, a[1] * .25 + b[1] * .75))]
    return pts


im = Image.new('RGB', (N, N), (40, 92, 98)); d = ImageDraw.Draw(im)
poly = [P(*p) for p in smooth(COAST)]
d.polygon([(x, y + 16) for x, y in poly], fill=(74, 140, 136)); d.polygon([(x, y + 34) for x, y in poly], fill=(84, 74, 62))
d.polygon(poly, fill=(106, 110, 62))
land = Image.new('L', (N, N), 0); ImageDraw.Draw(land).polygon(poly, fill=255)


def zone(pts, col):                                     # 陸の上だけに塗る
    m = Image.new('L', (N, N), 0); ImageDraw.Draw(m).polygon([P(*p) for p in smooth(pts)], fill=255)
    im.paste(col, (0, 0), Image.composite(m, Image.new('L', (N, N), 0), land))


zone([(.0, .0), (.36, .04), (.38, .16), (.26, .20), (.16, .27), (.02, .30)], (196, 172, 126))            # 砂浜
zone([(.66, .98), (1, .98), (1, .02), (.62, .02), (.60, .20), (.64, .40), (.68, .56), (.66, .70), (.70, .84)], (54, 70, 54))   # 暗い森
zone([(.70, .02), (1, .02), (1, .27), (.88, .29), (.76, .27), (.70, .16)], (86, 84, 78))                 # ねぐらの岩場


def road(pts, w, col=(158, 130, 92)):
    q = [P(*p) for p in pts]
    for _ in range(3): q = [q[0]] + [r for a, b in zip(q, q[1:]) for r in ((a[0]*.75+b[0]*.25, a[1]*.75+b[1]*.25), (a[0]*.25+b[0]*.75, a[1]*.25+b[1]*.75))] + [q[-1]]
    d.line(q, fill=col, width=w, joint='curve')


def crack(pts):
    q = []
    for a, b in zip(pts, pts[1:]):
        for t in range(6): q.append(P(a[0]+(b[0]-a[0])*t/6+rnd.uniform(-.006, .006), a[1]+(b[1]-a[1])*t/6+rnd.uniform(-.006, .006)))
    d.line(q, fill=(40, 32, 26), width=6)


VIL = [(.36, .47), (.50, .445), (.64, .47), (.69, .56), (.70, .70), (.665, .82), (.58, .915), (.44, .935), (.335, .87), (.295, .74), (.30, .58)]
zone(VIL, (124, 120, 70))
road(SPOTS[:4], 13); road([SPOTS[3], SPOTS[4], (.50, .62), SPOTS[5], (.50, .71), SPOTS[6], (.50, .82), SPOTS[7]], 20)
road([(.52, .69), (.60, .70), (.67, .705), SPOTS[8], (.77, .63), SPOTS[9]], 13); road([SPOTS[9], (.79, .47)], 7, (92, 92, 66))
d.ellipse([*P(.375, .725), *P(.60, .615)], fill=(134, 124, 108))                                          # 石だたみの広場
crack([(.02, .50), (.16, .47), (.24, .43), (.30, .30)]); crack([(.31, .60), (.42, .575), (.58, .59), (.68, .545), (.88, .60)]); crack([(.62, .30), (.72, .28), (.80, .30)])

things = []                                             # 奥から順に描く


def put(y, f): things.append((y, f))


def tree(x, y, r, c):
    def f():
        X, Y = P(x, y); d.rectangle([X-r*.14, Y-r*.4, X+r*.14, Y+r*.25], fill=(70, 50, 34))
        d.ellipse([X-r, Y-r*1.9, X+r, Y-r*.1], fill=tuple(int(v*.72) for v in c)); d.ellipse([X-r*.9, Y-r*1.9, X+r*.7, Y-r*.5], fill=c)
    put(y, f)


def house(x, y, w, h, roof, side=1, wall=(158, 140, 110)):
    def f():
        X, Y = P(x, y); s = w*.42*side; R = h*.95
        d.polygon([(X-w/2, Y), (X+w/2, Y), (X+w/2, Y-h*.55), (X-w/2, Y-h*.55)], fill=wall)
        d.polygon([(X+side*w/2, Y), (X+side*w/2+s, Y-h*.3), (X+side*w/2+s, Y-h*.85), (X+side*w/2, Y-h*.55)], fill=tuple(int(v*.7) for v in wall))
        d.polygon([(X-w*.56, Y-h*.5), (X+w*.56, Y-h*.5), (X+w*.5+s*.4, Y-h*.55-R*.6), (X-w*.5+s*.4, Y-h*.55-R*.6)], fill=roof)
        d.polygon([(X+side*w*.56, Y-h*.5), (X+side*w*.56+s, Y-h*.8), (X+side*w*.5+s*.4, Y-h*.55-R*.6)], fill=tuple(int(v*.7) for v in roof))
        d.rectangle([X-w*.1, Y-h*.36, X+w*.1, Y], fill=(74, 50, 32))
    put(y, f)


SH, TH = (104, 76, 54), (150, 122, 74)
for x, y, w, h, c, s in [(.365, .80, 62, 50, SH, 1), (.355, .705, 56, 46, TH, 1), (.64, .80, 60, 50, TH, -1), (.645, .66, 56, 46, SH, -1), (.42, .775, 50, 42, SH, 1)]: house(x, y, w, h, c, s)
house(.56, .765, 56, 62, SH, 1, (150, 146, 134))                                                          # 礼拝堂（小さい石の家に、低い鐘の台）
put(.7649, lambda: (d.rectangle([P(.545, 0)[0]-9, P(0, .765)[1]-92, P(.545, 0)[0]+9, P(0, .765)[1]-52], fill=(110, 84, 58)), d.ellipse([P(.545, 0)[0]-9, P(0, .765)[1]-48, P(.545, 0)[0]+9, P(0, .765)[1]-30], fill=(232, 190, 96))))
house(.455, .885, 104, 78, SH, 1); put(.8849, lambda: d.rectangle([P(.455, 0)[0]-10, P(0, .885)[1]-28, P(.455, 0)[0]+10, P(0, .885)[1]], fill=(244, 188, 84)))   # 村長の家（灯り）
for x, y, c in [(.39, .685, (176, 120, 66)), (.555, .675, (92, 108, 112)), (.565, .635, (106, 112, 76)), (.40, .635, (176, 160, 128))]:   # 店
    def f(x=x, y=y, c=c):
        X, Y = P(x, y); d.rectangle([X-22, Y-12, X+22, Y], fill=(104, 72, 46))
        for i in range(6): d.polygon([(X-26+i*8.7, Y-20), (X-17.3+i*8.7, Y-20), (X-15+i*7.6, Y-40), (X-22.6+i*7.6, Y-40)], fill=c if i % 2 else (200, 186, 156))
    put(y, f)


def well():
    X, Y = P(.48, .655); d.ellipse([X-18, Y-16, X+18, Y+8], fill=(130, 126, 118)); d.ellipse([X-11, Y-13, X+11, Y], fill=(36, 54, 62))
    d.rectangle([X-17, Y-38, X-13, Y-4], fill=(86, 60, 40)); d.rectangle([X+13, Y-38, X+17, Y-4], fill=(86, 60, 40)); d.polygon([(X-24, Y-36), (X+24, Y-36), (X+16, Y-52), (X-16, Y-52)], fill=(118, 86, 58))


put(.655, well)
for x0, x1, y0, y1, k in [(.335, .475, .50, .555, 0), (.525, .66, .50, .555, 1), (.335, .475, .565, .605, 1), (.525, .67, .565, .605, 0)]:   # 門の内側の畑
    A, B, C, D = P(x0, y1)[0], P(x1, y1)[0], P(0, y1)[1], P(0, y0)[1]; d.rectangle([A, C, B, D], fill=(186, 146, 66) if k == 0 else (98, 72, 50))
    if k:
        for i in range(int((D-C)//13)):
            for j in range(int((B-A)//14)): d.ellipse([A+4+j*14, C+3+i*13, A+12+j*14, C+10+i*13], fill=(92, 118, 62))
for x, y in [(.425, .515), (.455, .51), (.60, .575), (.63, .572)]: put(y, lambda x=x, y=y: d.pieslice([P(x, y)[0]-15, P(x, y)[1]-24, P(x, y)[0]+15, P(x, y)[1]+14], 180, 360, fill=(208, 168, 84)))

fence = smooth(VIL, 2)                                  # 低い丸太の柵。前＝門、右＝裏の門
for a, b in zip(fence, fence[1:]+fence[:1]):
    L = max(1, int(math.dist(P(*a), P(*b))/9))
    for t in range(L):
        x, y = a[0]+(b[0]-a[0])*t/L, a[1]+(b[1]-a[1])*t/L
        if (abs(x-.5) < .04 and y < .5) or (x > .66 and abs(y-.705) < .02): continue
        put(y, lambda x=x, y=y: (d.rectangle([P(x, y)[0]-4, P(x, y)[1]-24, P(x, y)[0]+4, P(x, y)[1]], fill=(112, 82, 54)), d.rectangle([P(x, y)[0]-4, P(x, y)[1]-24, P(x, y)[0]-1, P(x, y)[1]], fill=(140, 106, 70))))


def gate(x, y, w, h):
    def f():
        X, Y = P(x, y)
        for s in (-1, 1): d.polygon([(X+s*w*.42, Y-h), (X+s*w*.52, Y-h), (X+s*w*.62, Y), (X+s*w*.48, Y)], fill=(96, 68, 44))
        d.polygon([(X-w*.66, Y-h*.86), (X+w*.66, Y-h*.86), (X+w*.6, Y-h*1.2), (X-w*.6, Y-h*1.2)], fill=(132, 98, 64))
    put(y, f)


gate(.50, .445, 84, 58); gate(.70, .698, 46, 38)
inside = lambda x, y: ImageDraw.Draw(im) and vil.getpixel((min(N-1, int(x*N)), min(N-1, int((1-y)*N)))) > 0
vil = Image.new('L', (N, N), 0); ImageDraw.Draw(vil).polygon([P(*p) for p in smooth(VIL)], fill=255); vil = vil.filter(ImageFilter.MaxFilter(41))
clear = [(x, y, .040) for x, y in SPOTS[:3]] + [(SPOTS[8][0], SPOTS[8][1], .035), (.80, .53, .05), (.745, .36, .045), (.83, .20, .10)]
path = [SPOTS[i] for i in range(4)]
pt = [(a[0]+(b[0]-a[0])*t/9, a[1]+(b[1]-a[1])*t/9) for r in (path, [(.70, .705), SPOTS[8], (.77, .63), SPOTS[9]]) for a, b in zip(r, r[1:]) for t in range(10)]
ok = lambda x, y, m: 0 < x < 1 and 0 < y < 1 and land.getpixel((int(x*N), int((1-y)*N))) and not inside(x, y) and all(math.dist((x, y), c[:2]) > c[2] for c in clear) and all(math.dist((x, y), q) > m for q in pt)
got = []
for _ in range(9000):
    x, y = rnd.uniform(.05, .97), rnd.uniform(.08, .97); dark = x > .655 - .05*(y < .4)
    if x < .34 and y < .205 or x < .20 and y < .26 or (x < .30 and y > .60 and rnd.random() < .9) or (x > .70 and y < .27): continue
    gap = .034 if dark else .030
    if ok(x, y, .024) and all(math.dist((x, y), g) > gap for g in got):
        got.append((x, y)); tree(x, y, rnd.uniform(26, 33) if dark else rnd.uniform(16, 23), (46, 70, 52) if dark else (88, 108, 52))


def blob(x, y, f): put(y, lambda: f(*P(x, y)))


blob(.165, .175, lambda X, Y: (d.polygon([(X-44, Y-14), (X+44, Y-24), (X+30, Y+6), (X-28, Y+12)], fill=(150, 128, 96)), d.polygon([(X-34, Y-12), (X+34, Y-19), (X+22, Y-7), (X-24, Y-1)], fill=(92, 74, 54)), d.rectangle([X-2, Y-56, X+2, Y-12], fill=(120, 94, 64)), d.rectangle([X-20, Y-56, X+18, Y-49], fill=(214, 202, 172))))   # 引き上げた小舟
blob(.265, .15, lambda X, Y: (d.rectangle([X-28, Y-26, X-24, Y], fill=(120, 94, 64)), d.rectangle([X+24, Y-26, X+28, Y], fill=(120, 94, 64)), d.rectangle([X-28, Y-25, X+28, Y-5], fill=(140, 138, 114))))                                             # 干した網
blob(.285, .30, lambda X, Y: (d.line([(X-34, Y-4), (X+44, Y-20)], fill=(120, 92, 64), width=13), d.ellipse([X-50, Y-22, X-24, Y+12], fill=(92, 66, 44))))   # 倒れた大木
blob(.405, .385, lambda X, Y: (d.ellipse([X-22, Y-36, X+22, Y-6], fill=(126, 120, 106)), d.ellipse([X-24, Y-12, X+24, Y+10], fill=(62, 116, 124))))        # 水場
blob(.755, .665, lambda X, Y: (d.rectangle([X-17, Y-18, X+17, Y-4], fill=(130, 96, 62)), d.ellipse([X-16, Y-10, X-2, Y+4], fill=(74, 52, 36))))             # 荷車
blob(.80, .55, lambda X, Y: d.arc([X-46, Y-40, X+46, Y+44], 180, 360, fill=(104, 84, 64), width=15))                                                       # 根のアーチ
blob(.75, .375, lambda X, Y: (d.polygon([(X-17, Y), (X+17, Y), (X+12, Y-50), (X+4, Y-66), (X-3, Y-48), (X-12, Y-58)], fill=(118, 96, 70)), d.line([(X-8, Y-38), (X+6, Y-16)], fill=(60, 44, 32), width=3)))   # 爪あとの折れ木
blob(.845, .235, lambda X, Y: (d.ellipse([X-100, Y-104, X+100, Y+16], fill=(100, 98, 92)), d.arc([X-78, Y-100, X+78, Y+50], 180, 360, fill=(110, 88, 64), width=18), d.ellipse([X-42, Y-62, X+42, Y+10], fill=(18, 18, 20))))   # ねぐら
blob(.76, .155, lambda X, Y: [d.arc([X-40+i*13, Y-34, X-14+i*13, Y+8], 180, 330, fill=(206, 198, 174), width=5) for i in range(5)])                          # 骨
blob(.90, .145, lambda X, Y: d.ellipse([X-14, Y-12, X+14, Y+8], fill=(206, 198, 174)))
blob(.075, .085, lambda X, Y: (d.ellipse([X-46, Y-16, X+46, Y+20], fill=(92, 92, 88)), [d.rectangle([X+a-5, Y-h, X+a+5, Y+4], fill=(132, 132, 124)) for a, h in ((-26, 22), (-6, 36), (16, 14), (32, 28))]))   # 0 章の封印跡（岩礁の上の折れた柱）
for y, f in sorted(things, key=lambda t: -t[0]): f()

frame = Image.new('L', (N, N), 255); fd = ImageDraw.Draw(frame); fd.rounded_rectangle([44, 40, N-44, N-40], 30, fill=0); im.paste((176, 134, 84), (0, 0), frame)
os.makedirs('ArtSource/raw/ch1/pose', exist_ok=True); im.save('ArtSource/raw/ch1/pose/map_guide.png')

names = 'beach wild_forest beast_trail village_gate farm plaza village_center chief_house forest_road deep_forest forest_depths beast_lair'.split()
s = Image.new('RGB', (3*480-6, 4*186-6), (20, 20, 20))
for i, n in enumerate(names): s.paste(Image.open(f'Assets/Resources/UI/Stages/Wide/{n}.png').convert('RGB').resize((474, 180), Image.LANCZOS), (i % 3*480, i//3*186))
s.save('ArtSource/raw/ch1/pose/map_places.png')
o = Image.open('ArtSource/raw/ui/serpentia_map.png').convert('RGB'); s = Image.new('RGB', (1000, 470), (20, 20, 20)); x = 0
for b in [(0, 440, 330, 900), (430, 1000, 770, 1254), (874, 180, 1190, 498)]:
    c = o.crop(b); s.paste(c, (x, 5)); x += c.width + 6
s.save('ArtSource/raw/ch1/pose/map_ref.png')

d = ImageDraw.Draw(im); font = ImageFont.truetype('/System/Library/Fonts/Helvetica.ttc', 34)
q = [P(*p) for p in SPOTS]; d.line(q, fill=(255, 240, 200), width=4)
for i, (x, y) in enumerate(q): d.ellipse([x-26, y-26, x+26, y+26], fill=(244, 196, 72), outline=(40, 30, 20), width=4); d.text((x, y), str(i+1), fill=(30, 20, 10), font=font, anchor='mm')
os.makedirs('ArtSource/work', exist_ok=True); im.save('ArtSource/work/map_c1_番号入り.png')
