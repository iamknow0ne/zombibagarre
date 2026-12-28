#!/usr/bin/env python3
"""Drives this copy's editor through Editor/Arms/Mailbox.cs.
  drive.py up | build | play | stop | run Class.Method arg ... | errs [n]"""
import os, re, subprocess, sys, time
P = os.path.realpath(os.path.join(os.path.dirname(os.path.abspath(__file__)), '../../../../..')); LOG = P + '/Logs/zb_editor.log'; PID = P + '/Logs/zb_editor.pid'
U = '/Applications/Unity/Hub/Editor/6000.5.1f1/Unity.app/Contents/MacOS/Unity'; T = P + '/Temp/arms_'
def beat():
    try: return open(T + 'beat.txt').read() if time.time() - os.path.getmtime(T + 'beat.txt') < 6 else ''
    except OSError: return ''
def ready(t=600, play=None):
    e = time.time() + t; calm = 0
    while time.time() < e:
        b = beat(); calm = calm + 1 if b.startswith('ready') and (play is None or ('playing' in b) == play) else 0
        if calm > 2: return True
        time.sleep(.4)
    return False
def run(*a, to=110):
    for f in ('in', 'out'):
        if os.path.exists(T + f + '.txt'): os.remove(T + f + '.txt')
    open(T + 'in~', 'w').write('\n'.join(a)); os.rename(T + 'in~', T + 'in.txt'); e = time.time() + to
    while time.time() < e:
        if os.path.exists(T + 'out.txt'): return open(T + 'out.txt').read()
        time.sleep(.1)
    return 'NO ANSWER'
def size(): return os.path.getsize(LOG)
def errs(n, top=12):
    L = open(LOG, 'rb').read()[n:].decode('utf8', 'replace').split('\n'); c = {}
    for i, l in enumerate(L):
        if re.search(r'error CS|Shader error|Exception', l) and 'Licens' not in l: k = l[:260] + ''.join(' < ' + q.strip()[:110] for q in L[i + 1:i + 6] if '(at ' in q); c[k] = c.get(k, 0) + 1
    for k, v in list(c.items())[:top]: print(v, 'x', k)
k = sys.argv[1]; a = sys.argv[2:]
if k == 'up':
    try: os.kill(int(open(PID).read()), 0); print('already up')
    except Exception:
        l = P + '/Temp/UnityLockfile'; os.path.exists(l) and os.remove(l)
        p = subprocess.Popen([U, '-batchmode', '-projectPath', P, '-accept-apiupdate', '-logFile', LOG], env=dict(os.environ, UNITY_MCP_ALLOW_BATCH='0'), start_new_session=True, stdout=subprocess.DEVNULL, stderr=subprocess.DEVNULL, stdin=subprocess.DEVNULL); open(PID, 'w').write(str(p.pid)); print('starting')
elif k == 'wait': print(ready(float(a[0]) if a else 100), beat())
elif k == 'build':
    if 'playing' in beat(): run('stop'); ready(60, False)
    n = size(); run('refresh'); time.sleep(1.5); ok = ready(100); errs(n); print('built' if ok and 'broken' not in beat() else 'BROKEN or busy: ' + beat())
elif k == 'play':
    n = size(); run('play'); time.sleep(1); print(ready(100, True)); time.sleep(float(a[0]) if a else 2); errs(n)
elif k == 'stop': print(run('stop'))
elif k == 'run': n = size(); print(run(*a)); time.sleep(.2); errs(n)
elif k == 'errs': errs(max(0, size() - int(a[0] if a else 200000)))
