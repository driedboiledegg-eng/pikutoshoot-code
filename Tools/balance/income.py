import glob,re,collections,json
gd={}
for f in glob.glob('Assets/Prefab/Enemy/*.prefab'):
    try: g=re.search(r'guid: (\w+)',open(f+'.meta').read()).group(1)
    except Exception: continue
    m=re.search(r'goldDrop: (\d+)',open(f,encoding='utf-8').read())
    gd[g]=int(m.group(1)) if m else 10
res=collections.defaultdict(list)
for f in glob.glob('Assets/Resources/StageData/*.asset'):
    m=re.search(r'/C(\d+)_Stage(\d+)',f)
    if not m: continue
    s=open(f,encoding='utf-8').read()
    gold=0;n=0;rg=0;rn=0
    # split entries vs reinforcements roughly by section
    mode='e'
    lines=s.split('\n')
    for i,l in enumerate(lines):
        if 'enemyEntries:' in l: mode='e'
        elif 'reinforcements:' in l: mode='r'
        mm=re.search(r'enemyPrefab: \{fileID: \d+, guid: (\w+)',l)
        if mm:
            c=1
            for j in range(i+1,min(i+4,len(lines))):
                cm=re.match(r'\s+count: (\d+)',lines[j])
                if cm: c=int(cm.group(1)); break
            v=gd.get(mm.group(1),10)*c
            if mode=='e': gold+=v;n+=c
            else: rg+=v;rn+=c
    res[int(m.group(1))].append((int(m.group(2)),n,gold,rn,rg))
out={}
for ch in sorted(res):
    v=sorted(res[ch]); 
    tot=sum(x[2] for x in v); med=sum(max(1,x[2]//100) for x in v)
    out[ch]=dict(stages=len(v),gold=tot,medals=med,rgold=sum(x[4] for x in v))
    print('C%d stages %d enemies/stage %.0f gold/stage %.0f (min %d max %d) chapter gold %d medals %d | reinforce list gold %d'%(ch,len(v),sum(x[1] for x in v)/len(v),tot/len(v),min(x[2] for x in v),max(x[2] for x in v),tot,med,sum(x[4] for x in v)))
json.dump(out,open('Tools/balance/income.json','w'))
