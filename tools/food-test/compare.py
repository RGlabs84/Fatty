#!/usr/bin/env python3
"""compare.py edit <1.4.1's file> <out>: four edits by hand.   compare.py check <folder>: the verdict on old, new, upgrade and oldedit .json"""
import json, os, sys
A = json.load(open(os.path.join(os.path.dirname(os.path.abspath(__file__)), 'approved.json')))
rd = lambda p: json.load(open(p, encoding='utf-8-sig')); by = lambda d: {f['PrefabName']: (f['Category'], f['IsDrink']) for f in d['Foods']}
EDIT = {'Raspberry': ('Fish', False), 'VC_NeckSoup': ('Produce', False), 'VC_Butter': ('Sweet', False), 'VC_Blaand': ('Sweet', False)}   # vanilla; on the old list; on the new list; a listed drink made a food
if sys.argv[1] == 'edit':
    d = rd(sys.argv[2]); n = 0
    for f in d['Foods']:
        if f['PrefabName'] in EDIT: f['Category'], f['IsDrink'] = EDIT[f['PrefabName']]; n += 1
    json.dump(d, open(sys.argv[3], 'w'), indent=1); sys.exit(n != len(EDIT))
F = {n: rd(f'{sys.argv[2]}/{n}.json') for n in ('old', 'new', 'upgrade', 'oldedit')}; O, N, U, E = (by(F[n]) for n in ('old', 'new', 'upgrade', 'oldedit')); ok = n = 0
def check(good, text, detail=''):
    global ok, n; n += 1; ok += bool(good); print(('PASS ' if good else 'FAIL ') + text + (f': {detail}' if not good else ''))
want = {**{k: (g, False) for k, g in A['diet'].items()}, **{k: (g, True) for k, g in A['drinks'].items()}}
check(set(O) == set(N) and len(N) > 400, f'both versions see the same foods, {len(N)}, {sum(k.startswith("VC_") for k in N)} of them Cuisine\'s')
was = [k for k in want if O.get(k, ('?',))[0] != 'Unknown']; check(not was, f'1.4.1 had all {len(want)} without a group', was)
bad = {k: (N.get(k), w) for k, w in want.items() if N.get(k) != w}; check(not bad, f'every approved food is where the owner put it, {len(want)}', bad)
bad = {k: N.get(k) for k in A['none'] if N.get(k) != ('Unknown', False)}; check(not bad, f'potions and ointments left alone, {len(A["none"])}', bad)
bad = {k: (O[k], N[k]) for k in O if k not in want and O[k] != N[k]}; check(not bad, f'nothing else moved, {len(O) - len(want)} foods', bad)
bad = {k: (U.get(k), v) for k, v in EDIT.items() if U.get(k) != v}; check(not bad, 'an update keeps the four foods edited by hand', bad)
bad = {k: (U.get(k), N[k]) for k in N if k not in EDIT and U.get(k) != N[k]}; check(not bad, f'an update files the rest as a fresh start does, {len(N) - len(EDIT)}', bad)
check(E.get('VC_NeckSoup') != EDIT['VC_NeckSoup'] and E.get('Raspberry') == EDIT['Raspberry'], '1.4.1 put the edited list dish back (the fault this fixes)', {k: E.get(k) for k in EDIT})
check(all(x['DataVersion'] == 7 for x in F.values()), 'the file\'s version is still 7: nobody\'s file is thrown away'); left = sorted(k for k in N if k.startswith('VC_') and N[k][0] == 'Unknown' and k not in A['none'])
print('Cuisine foods still without a group, beside the potions:', left); print(f'--- {"PASS" if ok == n else "FAIL"}: {ok} of {n}'); sys.exit(ok != n)
