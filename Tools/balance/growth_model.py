import json,math
inc=json.load(open('Tools/balance/income.json'))
hp={1:(1.2,2.52),2:(3.4,5.2),3:(5.3,6.5),4:(6.7,7.7),5:(7.8,8.8),6:(8.9,9.9),7:(10.0,11.0),8:(11.1,12.1),9:(12.2,13.2),10:(13.3,14.3),11:(14.4,15.4),12:(15.5,16.5)}
coin={1:5,2:6,3:7,4:8,5:9,6:10,7:11,8:12,9:13,10:14,11:15,12:20}
# weapon slots at END of chapter c (plan): shop buys + achievement
shop_buy={1:1,2:1,4:1,6:1,9:1}      # chapter in which the shop slot is expected to be bought
ach={1:1,3:1,5:1,8:1,10:1}          # chapter clear achievement gives a slot
def cum(L,g=1.2,b=300): return b*(g**(L-1)-1)/(g-1)
slots=2; cg=0; cm_now=20; cm_new=20
rows=[]
for c in range(1,13):
    start=slots
    slots+=shop_buy.get(c,0); mid=slots
    slots+=ach.get(c,0)
    g=inc[str(c)]['gold']; cg+=g
    cm_now+=inc[str(c)]['medals']; cm_new+=coin[c]*inc[str(c)]['stages']
    cleared=c-1
    cap=min(50,10*(cleared+1))
    bonus=1+0.04*cleared
    # needed level multiplier so that power keeps pace with boss-stage HP scale (relative to ch1 stage1: 2 weapons, lv1)
    need=hp[c][1]/1.2
    have=(mid/2)*bonus
    lvmul=need/have
    lv=1+(lvmul-1)/0.05
    rows.append((c,hp[c][0],hp[c][1],start,mid,slots,cap,bonus,need,have,lvmul,lv,g,cg,cm_now,cm_new))
print('章|HP倍率 1面→ボス|武器枠 始め→途中→終わり|枠Lv上限|章強化|必要な強さ|枠と章強化|残り(倍)|それを枠Lvだけで出すLv|章のG|累計G|累計メダル今|累計メダル案')
for r in rows:
    print('%d|%.1f→%.1f|%d→%d→%d|%d|×%.2f|×%.1f|×%.2f|×%.2f|Lv%.0f|%d|%d|%d|%d'%r)
print()
for g in (1.2,1.15,1.1):
    print('growth',g,[ (L,round(cum(L,g))) for L in (5,8,10,13,15,20,25,30)])
print()
OTHER=1.6
def lvl_for_cost(g,gr=1.2,b=300): return 1+math.log(g*(gr-1)/b+1)/math.log(gr)
print('章|敵の数の倍率|必要(HP×数)|枠×章強化×その他1.6|残り|枠Lv|武器枠ぜんぶをそのLvにするG|累計G(1回ずつ)|そのGで上げられる武器枠の平均Lv')
for r in rows:
    c=r[0]; cnt=1.0 if c<=3 else 1.1**(c-3)
    need=r[8]*cnt; have=r[9]*OTHER; rem=max(1,need/have); lv=1+(rem-1)/0.05
    costall=cum(lv)*r[4]
    # assume 60% of gold goes to weapon slots
    reach=lvl_for_cost(r[13]*0.6/r[4])
    print('%d|×%.2f|×%.1f|×%.1f|×%.2f|Lv%.0f|%d|%d|Lv%.1f'%(c,cnt,need,have,rem,lv,costall,r[13],reach))
