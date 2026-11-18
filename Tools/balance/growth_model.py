import json,math
inc=json.load(open('Tools/balance/income.json'))
hp={1:(1.2,2.52),2:(3.4,5.2),3:(5.3,6.5),4:(6.7,7.7),5:(7.8,8.8),6:(8.9,9.9),7:(10.0,11.0),8:(11.1,12.1),9:(12.2,13.2),10:(13.3,14.3),11:(14.4,15.4),12:(15.5,16.5)}
coin={1:5,2:6,3:7,4:8,5:9,6:10,7:11,8:12,9:13,10:14,11:15,12:20}
# weapon slots at END of chapter c (plan): shop buys + achievement
shop_buy={3:1,6:1,9:1}      # chapter in which the shop slot is expected to be bought
ach={1:1,4:1,7:1}          # chapter clear achievement gives a slot
RATE=0.03   # 武器の枠 1 Lv ごとの攻撃（★ 2026-11-17 0.05 → 0.03。SlotLevels.RatePerLevel）
def cum(L,g=1.2,b=300): return b*(g**(L-1)-1)/(g-1)
# 0 章のチュートリアルで 3 本になる（HomeTutorial.Chapter0WeaponSlots）。最大 9 本
slots=3; cg=0; cm_now=20; cm_new=20
rows=[]
for c in range(1,13):
    start=slots
    slots+=shop_buy.get(c,0); mid=slots
    slots+=ach.get(c,0)
    g=inc[str(c)]['gold']; cg+=g
    cm_now+=inc[str(c)]['medals']; cm_new+=coin[c]*inc[str(c)]['stages']
    cleared=c-1
    cap=min(50,4*(cleared+1)+2)   # SlotLevels.Cap
    bonus=1+0.04*cleared
    # needed level multiplier so that power keeps pace with boss-stage HP scale (relative to ch1 stage1: 2 weapons, lv1)
    need=hp[c][1]/1.2
    have=(mid/2)*bonus
    lvmul=need/have
    lv=1+(lvmul-1)/RATE
    rows.append((c,hp[c][0],hp[c][1],start,mid,slots,cap,bonus,need,have,lvmul,lv,g,cg,cm_now,cm_new))
print('章|HP倍率 1面→ボス|武器枠 始め→途中→終わり|枠Lv上限|章強化|必要な強さ|枠と章強化|残り(倍)|それを枠Lvだけで出すLv|章のG|累計G|累計メダル今|累計メダル案')
for r in rows:
    print('%d|%.1f→%.1f|%d→%d→%d|%d|×%.2f|×%.1f|×%.2f|×%.2f|Lv%.0f|%d|%d|%d|%d'%r)
print()
for g in (1.2,1.15,1.1):
    print('growth',g,[ (L,round(cum(L,g))) for L in (5,8,10,13,15,20,25,30)])
print()
# その他（レア度・限界突破・スキル・刻印・腕前）。記録 2 つから合わせた：
#  1 章＝3 本・枠 Lv1 でぎりぎりクリア → 1.4 ／ 2 章＝4 本・枠 Lv2 でクリア → 2.0。3 章から先は 2.0 のまま（分からない）
def other(c): return 1.4 if c==1 else 2.0
def lvl_for_cost(g,gr=1.2,b=300): return 1+math.log(g*(gr-1)/b+1)/math.log(gr)
print('章|本数(章の中)|敵の数|必要|枠×章強化×その他|残り|要るLv|全枠の費用 1.2|1.15|1.1|累計G|6割で届くLv(1.2)|(1.1)')
for r in rows:
    c=r[0]; cnt=1.0 if c<=3 else 1.1**(c-3)
    need=r[8]*cnt; have=r[9]*other(c); rem=max(1,need/have); lv=round(1+(rem-1)/RATE)
    n=r[4]
    print('%d|%d|×%.2f|×%.1f|×%.1f|×%.2f|Lv%d|%d|%d|%d|%d|Lv%.1f|Lv%.1f'%(c,n,cnt,need,have,rem,lv,cum(lv)*n,cum(lv,1.15)*n,cum(lv,1.1)*n,r[13],lvl_for_cost(r[13]*0.6/n),lvl_for_cost(r[13]*0.6/n,1.1)))
print()
# ━━ 章ごとの目標難易度（docs/GROWTH_REVERSE_CALC.md §7。2026-11-17）━━
#   「その章のボスを、この本数・この枠のレベルでぎりぎりクリアできる」ように敵を合わせる。上限は目標 +4（12 章で Lv50）。目標＝4×章−2
target={c:4*c-2 for c in range(1,13)}
print('章|本数|目標の枠Lv|上限|枠Lvだけの攻撃|要る強さ|本数×章強化×枠Lv|その他に要る倍率|全枠の費用 1.2（前）|1.1|1.05（今。SlotLevels.CostGrowth）|累計G|足りない倍')
for r in rows:
    c=r[0]; cnt=1.0 if c<=3 else 1.1**(c-3); n=r[4]; L=target[c]
    need=r[8]*cnt; base=r[9]*(1+RATE*(L-1))
    print('%d|%d|Lv%d|Lv%d|×%.2f|×%.1f|×%.1f|×%.2f|%d|%d|%d|%d|×%.1f'%(c,n,L,r[6],1+RATE*(L-1),need,base,need/base,cum(L)*n,cum(L,1.1)*n,cum(L,1.05)*n,r[13],cum(L,1.05)*n/r[13]))
