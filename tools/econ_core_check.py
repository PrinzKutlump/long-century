#!/usr/bin/env python3
"""GD9e part 2 (#799): field-level check of the econMonth core against the JS dump.

Usage: python3 tools/econ_core_check.py DIR
DIR is a --work folder of tools/parity.py --step econMonth --at M (it holds js/ and cs/ step-after.json).
Compares the fields that the production, demand, market and price part writes (not incomes or the treasury,
which are GD9E3). stat.exp is skipped: the JS overwrites it in the treasury block. Provinces whose factory count
differs are skipped: investMonth (part 3) adds factories at the end of econMonth. Exit 1 on a mismatch."""
import json, math, sys, os
D = sys.argv[1]
js = json.load(open(os.path.join(D, "js", "step-after.json")))
cs = json.load(open(os.path.join(D, "cs", "step-after.json")))
def eq(a,b):
    if isinstance(a,(int,float)) and isinstance(b,(int,float)): return a==b or (math.isnan(a) and math.isnan(b))
    return a==b
bad=[]; n=0; skipped=[]
def check(path,a,b):
    global n; n+=1
    if not eq(a,b) and not path.endswith('.stat.exp'): bad.append((path,a,b))
for g in ['price','pricePrev','tight','_popD']:
    for k in js['G'][g] if isinstance(js.get('G'),dict) and g in js.get('G',{}) else js.get(g,{}):
        pass
def get(d,k): return d.get(k)
for g in ['price','pricePrev','tight','_popD']:
    jv=js.get(g); cv=cs.get(g)
    if jv is None: continue
    for k in jv: check(f'{g}.{k}', jv[k], (cv or {}).get(k))
for t,jc in js['c'].items():
    if not isinstance(jc,dict) or not jc.get('alive'): continue
    cc=cs['c'][t]
    for f in ['fill','sold','impSh','home','sphI','bp','fx','_tIm','_tEx']:
        if isinstance(jc.get(f),dict):
            for k in jc[f]: check(f'{t}.{f}.{k}', jc[f][k], (cc.get(f) or {}).get(k))
    if 'tc' in jc: check(f'{t}.tc', jc['tc'], cc.get('tc'))
    check(f'{t}.exportValue', jc.get('exportValue'), cc.get('exportValue'))
    for k in ['imp','exp','impS','tariffs']:
        check(f'{t}.stat.{k}', jc['stat'].get(k), cc['stat'].get(k))
for pid,jp in js['prov'].items():
    cp=cs['prov'][pid]
    for f in ['_n','_out','landUse','sw','_staff','_craUn','_art','localMarket']:
        if f in jp: 
            if isinstance(jp[f],dict) and f in ('localMarket',):
                for gk in jp[f]:
                    for fk in ['id','supply','demand','capacity','freight','local','landed','wanted','delivered','received','fill','available','unallocated','month']:
                        if fk in jp[f][gk]: check(f'{pid}.localMarket.{gk}.{fk}', jp[f][gk][fk], (cp.get(f) or {}).get(gk,{}).get(fk))
            else: check(f'{pid}.{f}', jp[f], cp.get(f))
    if len(jp.get('factories',[]))!=len(cp.get('factories',[])): skipped.append(pid)
    for i,jf in enumerate(jp.get('factories',[])[:len(cp.get('factories',[]))]):
        cf=cp['factories'][i]
        for f in ['_out','_e','_im','_limitingInput','_inputFill']:
            if f in jf: check(f'{pid}.factory{i}.{f}', jf[f], cf.get(f))
    for i,jq in enumerate(jp.get('pops',[])):
        if '_a' in jq: check(f'{pid}.pop{i}._a', jq['_a'], cp['pops'][i].get('_a'))
check('tradeReceipts', js.get('tradeReceipts'), cs.get('tradeReceipts'))
print('provinces with a different factory count (investMonth, part 3):',len(skipped))
print("checked", n, "mismatches", len(bad))
for b in bad[:12]: print(b)
sys.exit(1 if bad else 0)
