#!/usr/bin/env python3
"""アドバイス会に持っていく資料（A4 表裏）の PDF を作る。
文は docs/ADVICE_SESSION_HANDOUT.md と同じ内容（直す時は両方を直す）。
使い方: python3 Tools/make_handout_pdf.py  → docs/ADVICE_SESSION_HANDOUT.pdf
画面写真は docs/handout/ の title.jpg / battle.jpg / build_weapon.jpg / build_skill.jpg / skill_detail.jpg。
"""
import os
from reportlab.lib.pagesizes import A4
from reportlab.lib.units import mm
from reportlab.lib import colors
from reportlab.pdfgen import canvas
from reportlab.pdfbase import pdfmetrics
from reportlab.pdfbase.ttfonts import TTFont
from reportlab.platypus import Paragraph, Frame, Table, TableStyle, Spacer
from reportlab.lib.styles import ParagraphStyle
from PIL import Image

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
IMG = os.path.join(ROOT, "docs", "handout")
OUT = os.path.join(ROOT, "docs", "ADVICE_SESSION_HANDOUT.pdf")
CONTACT = ""  # 名前・連絡先が決まったらここに書く（空なら手書き用の線）

pdfmetrics.registerFont(TTFont("Body", os.path.join(ROOT, "Assets/Fonts/DotGothic16-Regular.ttf")))
pdfmetrics.registerFont(TTFont("Head", os.path.join(ROOT, "Assets/Fonts/DotGothic16-Regular.ttf")))  # 見出しも同じフォント（太い字は読みにくい）

W, H = A4
M = 12 * mm
INK = colors.HexColor("#221a14")
RED = colors.HexColor("#9c1f24")
GOLD = colors.HexColor("#a8761c")
NAVY = colors.HexColor("#17122a")
PAPER = colors.HexColor("#f6efdc")

def st(size, lead, color=INK, font="Body", **kw):
    return ParagraphStyle("s", fontName=font, fontSize=size, leading=lead, textColor=color, wordWrap="CJK", **kw)

BODY = st(10.8, 16.4, spaceAfter=3.2)
BODYB = st(11.4, 18.5)
H2 = st(14, 18, RED, "Head", spaceBefore=7, spaceAfter=5)
H2B = st(15, 20, RED, "Head", spaceBefore=6, spaceAfter=6)

def em(t):  # 強調（太字の代わりに色）
    return '<font color="#9c1f24">%s</font>' % t

def head(c, y, text):
    c.setFillColor(RED); c.rect(M, y - 1.2 * mm, 2.2 * mm, 6 * mm, stroke=0, fill=1)
    c.setFont("Head", 12.5); c.drawString(M + 4 * mm, y, text)

def front(c):
    # 題名の帯
    sh = 42 * mm
    y0 = H - M - sh
    c.setFillColor(NAVY); c.rect(M, y0, W - 2 * M, sh, stroke=0, fill=1)
    logo = os.path.join(IMG, "title.jpg")
    iw, ih = Image.open(logo).size
    lw = sh * iw / ih
    c.drawImage(logo, M, y0, lw, sh)
    tx = M + lw + 5 * mm
    c.setFillColor(colors.HexColor("#f3d98a")); c.setFont("Head", 17)
    c.drawString(tx, y0 + sh - 11 * mm, "ORBITAL REQUIEM")
    fr = Frame(tx, y0 + 2 * mm, W - M - tx - 3 * mm, sh - 15 * mm, 0, 0, 0, 0, showBoundary=0)
    fr.addFromList([
        Paragraph("動かない主人公の周りを武器が回る。<br/>敵を倒して、その武器とスキルを奪う。", st(11.2, 16.5, colors.white)),
        Spacer(1, 2 * mm),
        Paragraph("縦持ち・片手・スマホ向け 2D ドット絵アクション<br/>（サバイバー系＋装備育成）", st(8.6, 12.5, colors.HexColor("#cfc6e6"))),
    ], c)

    # 画面写真 4 枚
    shots = [("battle.jpg", "戦闘：武器が周りを回る"), ("build_weapon.jpg", "武器の組み合わせ"),
             ("build_skill.jpg", "スキルの組み合わせ"), ("skill_detail.jpg", "奪ったスキルの詳細")]
    gap = 4 * mm
    pw = (W - 2 * M - gap * 3) / 4
    ph = pw * 2556 / 1179
    y1 = y0 - 4 * mm - ph
    for i, (f, cap) in enumerate(shots):
        x = M + i * (pw + gap)
        c.drawImage(os.path.join(IMG, f), x, y1, pw, ph)
        c.setStrokeColor(INK); c.setLineWidth(0.8); c.rect(x, y1, pw, ph, stroke=1, fill=0)
        c.setFillColor(INK); c.setFont("Body", 8.4)
        c.drawCentredString(x + pw / 2, y1 - 4.2 * mm, cap)

    y2 = y1 - 8 * mm
    story = [
        Paragraph("このゲームの特徴", H2),
        Paragraph(em("1. 指 1 本・長押しと離すだけ") + "：長押しで武器を引き寄せて溜め、離すと薙ぎ払い・溜め撃ちが出ます。狙う操作はありません。", BODY),
        Paragraph(em("2. 敵の持ち物がそのまま自分の物になる") + "：敵が使ってきた武器・スキルを奪って装備できます。「あの敵のあれが欲しい」を、次に遊ぶ理由にしたいと考えています。", BODY),
        Paragraph(em("3. 組み合わせで戦い方が変わる") + "：近接・遠距離・防御の武器を回る軌道に並べ、発動・自動・常時のスキルを足して、自分の戦い方を作ります。", BODY),
        Paragraph("今の状況", H2),
        Paragraph("・個人で開発しています（プログラム・絵・音まで 1 人）／Unity／iPhone", BODY),
        Paragraph("・作り始めて 5 か月目です。全 13 章（0〜12）の予定のうち、本日遊んでいただけるのは 0 章（チュートリアル）〜 2 章です", BODY),
        Paragraph("・公開の目標：12 月", BODY),
        Paragraph("・絵：生成 AI で作った絵を、自作のプログラムでマゼンタの背景を切り取り、シェーダーでドット絵にしています", BODY),
        Paragraph("・音：音作り用の軽いソフトを自作し、AI に仕上げてもらっています", BODY),
    ]
    boxh = 17 * mm
    fr = Frame(M, M + boxh + 2 * mm, W - 2 * M, y2 - (M + boxh + 2 * mm), 0, 0, 0, 0, showBoundary=0)
    fr.addFromList(story, c)
    if story:
        raise SystemExit("表の文が入り切らない: 残り %d" % len(story))
    # お願い
    c.setFillColor(PAPER); c.setStrokeColor(GOLD); c.setLineWidth(1.2)
    c.roundRect(M, M, W - 2 * M, boxh, 2 * mm, stroke=1, fill=1)
    fr = Frame(M + 4 * mm, M + 1 * mm, W - 2 * M - 8 * mm, boxh - 3 * mm, 0, 0, 0, 0)
    fr.addFromList([Paragraph("本日はお時間をいただき、誠にありがとうございます。<br/>" + em("お願い") + "：初めての方に伝わるかを確かめたいので、最初は説明なしで遊んでいただけますと幸いです。", st(10.4, 15.5))], c)

def back(c):
    c.setFillColor(NAVY); c.rect(M, H - M - 12 * mm, W - 2 * M, 12 * mm, stroke=0, fill=1)
    c.setFillColor(colors.HexColor("#f3d98a")); c.setFont("Head", 13)
    c.drawString(M + 4 * mm, H - M - 8.3 * mm, "ORBITAL REQUIEM")
    c.setFillColor(colors.white); c.setFont("Body", 10)
    c.drawRightString(W - M - 4 * mm, H - M - 8 * mm, "遊んでいただいた後に、お聞かせください")
    cell = st(10, 14.5)
    cellh = st(10, 14.5, colors.white)
    rows = [[Paragraph(t, cellh) for t in ("順番", "遊んでいただく所", "見ていただきたい事")],
            [Paragraph("1", cell), Paragraph("0 章（チュートリアル 3 ステージ）", cell), Paragraph("説明なしで操作が伝わるか", cell)],
            [Paragraph("2", cell), Paragraph("1 章の最初のステージ", cell), Paragraph("奪った武器・スキルを付け替える楽しさ（ビルド）", cell)],
            [Paragraph("3", cell), Paragraph("1 章の中ボス（ステージ 4）", cell), Paragraph("敵のスキルを読んで対処する手応え", cell)]]
    tw = W - 2 * M
    tbl = Table(rows, colWidths=[16 * mm, 70 * mm, tw - 86 * mm])
    tbl.setStyle(TableStyle([
        ("BACKGROUND", (0, 0), (-1, 0), INK), ("BACKGROUND", (0, 1), (-1, -1), PAPER),
        ("GRID", (0, 0), (-1, -1), 0.6, GOLD), ("VALIGN", (0, 0), (-1, -1), "MIDDLE"),
        ("TOPPADDING", (0, 0), (-1, -1), 5), ("BOTTOMPADDING", (0, 0), (-1, -1), 6),
    ]))
    sp = Spacer(1, 2.2 * mm)
    story = [
        Paragraph("ご意見を伺いたい事（上から順に）", H2B),
        Paragraph(em("1. 面白いか") + "：続きを遊びたいと思われたか。どこで「おっ」と思われ、どこで飽きを感じられたかをお聞かせください。", BODYB), sp,
        Paragraph(em("2. 初めての方に伝わったか") + "：何をすればよいか分かりにくかった所はどこでしょうか。「長押し → 離す」と「奪う」は、説明なしで伝わりましたでしょうか。", BODYB), sp,
        Paragraph(em("3. UI をどう改善するか") + "：画面の見やすさ、ボタンの置き場所や大きさ、出している情報の量について、直した方がよい所と、その直し方をご教示ください。", BODYB), sp,
        Paragraph(em("4. プログラマーの目でご覧になって") + "：手触り（反応の速さ・当たった感じ）で気になった所や、現場であればまずここを直すという所をお聞かせください。", BODYB),
        Spacer(1, 7 * mm),
        Paragraph("自分で課題だと感じている所", H2B),
        Paragraph("・" + em("ビルド（武器・スキルの組み合わせ）は楽しいか") + "：付け替えることで、戦い方が変わる手応えがあるかどうか。", BODYB), sp,
        Paragraph("・" + em("初めて遊ぶ方に、楽しさが伝わるか") + "：最初の数分で「これは面白い」と思っていただける所があるかどうか。", BODYB), sp,
        Paragraph("・" + em("お客さんをしっかり掴めるか") + "：続けて遊ぶ理由になる物があるかどうか。", BODYB),
        Spacer(1, 7 * mm),
        Paragraph("遊んでいただきたい順番", H2B),
        tbl,
        Spacer(1, 9 * mm),
        Paragraph("厳しいご指摘も含めて、率直なご意見をいただけますと幸いです。<br/>どうぞよろしくお願いいたします。", BODYB),
    ]
    ch = 22 * mm
    top = H - M - 18 * mm
    fr = Frame(M, M + ch + 4 * mm, W - 2 * M, top - (M + ch + 4 * mm), 0, 0, 0, 0)
    fr.addFromList(story, c)
    if story:
        raise SystemExit("裏の文が入り切らない: 残り %d" % len(story))
    # 連絡先
    c.setFillColor(PAPER); c.setStrokeColor(GOLD); c.setLineWidth(1.2)
    c.roundRect(M, M, W - 2 * M, ch, 2 * mm, stroke=1, fill=1)
    c.setFillColor(RED); c.setFont("Head", 11.5); c.drawString(M + 4 * mm, M + ch - 7.5 * mm, "連絡先")
    c.setFillColor(INK)
    if CONTACT:
        c.setFont("Body", 11); c.drawString(M + 4 * mm, M + 6 * mm, CONTACT)
    else:
        c.setFont("Body", 10)
        c.drawString(M + 4 * mm, M + 5.5 * mm, "名前")
        c.drawString(M + 78 * mm, M + 5.5 * mm, "メール / SNS")
        c.setStrokeColor(INK); c.setLineWidth(0.6)
        c.line(M + 15 * mm, M + 4.8 * mm, M + 72 * mm, M + 4.8 * mm)
        c.line(M + 104 * mm, M + 4.8 * mm, W - M - 5 * mm, M + 4.8 * mm)

def build(path, pages):
    c = canvas.Canvas(path, pagesize=A4)
    c.setTitle("ORBITAL REQUIEM"); c.setAuthor("")
    for f in pages:
        c.setFillColor(colors.white); c.rect(0, 0, W, H, stroke=0, fill=1)
        f(c); c.showPage()
    c.save()

build(OUT, [front, back])
if os.environ.get("HANDOUT_PREVIEW"):  # 確認用：裏だけの PDF
    build(os.environ["HANDOUT_PREVIEW"], [back])
print("wrote", OUT)
