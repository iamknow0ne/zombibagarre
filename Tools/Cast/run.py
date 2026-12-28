#!/usr/bin/env python3
"""run.py [-t seconds] Class.Method args...  |  run.py build  (take in changed files, compile, show errors)"""
import os, sys, time, re
R = os.path.realpath(os.path.join(os.path.dirname(os.path.abspath(__file__)), '../..')); I = R + '/Tools/out/run.txt'; O = R + '/Tools/out/run.out'; L = R + '/Logs/zb_editor.log'
def errs(n):
    with open(L, 'rb') as f: f.seek(n); s = f.read().decode('utf8', 'replace')
    c = {}; X = s.split('\n')
    for i, l in enumerate(X):
        if re.search(r'error CS|Exception:|Exception$|Shader error|^Error|cast:', l) and 'MCP' not in l:
            k = l[:260] + ''.join(' < ' + q.strip()[:120] for q in X[i + 1:i + 7] if '(at Assets' in q); c[k] = c.get(k, 0) + 1
    for k, v in list(c.items())[:12]: print(v, 'x', k)
def call(line, t=100):
    if os.path.exists(O): os.remove(O)
    if os.path.exists(I): print('(an earlier request is still waiting)')
    open(I + '.t', 'w').write(line); os.rename(I + '.t', I); e = time.time() + t
    while time.time() < e:
        if os.path.exists(O): time.sleep(.03); return open(O).read()
        time.sleep(.05)
    return None
a = sys.argv[1:]; t = 100
if a[0] == '-t': t = float(a[1]); a = a[2:]
n = os.path.getsize(L); t0 = time.time()
if a[0] == 'build':
    r = call('refresh', t); time.sleep(1.5); r = call('CastRun.In', 1) if r is None else r
    while time.time() - t0 < t:   # answers again once the new code is loaded
        r = call('refresh', 20)
        if r: break
    print(r, '%.0fs' % (time.time() - t0)); errs(n)
else:
    r = call(' '.join(a), t); print(r if r is not None else 'no answer yet'); errs(n)
