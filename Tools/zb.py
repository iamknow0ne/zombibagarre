#!/usr/bin/env python3
"""Drives this project's own editor (whichever folder this file sits in). Never touches another project.
  zb.py up                 start the editor without a window and wait until it answers
  zb.py down               close it
  zb.py build              take in changed files, compile, print errors
  zb.py play [s] | stop    enter play mode and wait s seconds | leave it
  zb.py cs '<C#>' [s]      run C# in the editor or the running game; use return to print
  zb.py shot name ['<C#>' [s]]   run C#, wait s, save Captures/name.jpg from the main camera
  zb.py log [n]            last errors and warnings
"""
import glob, json, os, re, signal, socket, struct, subprocess, sys, time
P = os.path.realpath(os.path.join(os.path.dirname(os.path.abspath(__file__)), '..'))
U = '/Applications/Unity/Hub/Editor/6000.5.1f1/Unity.app/Contents/MacOS/Unity'
LOG = P + '/Logs/zb_editor.log'; PID = P + '/Logs/zb_editor.pid'

def rx(s, n):
    b = b''
    while len(b) < n:
        c = s.recv(n - len(b))
        if not c: raise EOFError
        b += c
    return b
def status():
    for f in glob.glob(os.path.expanduser('~/.unity-mcp/unity-mcp-status-*.json')):
        try: j = json.load(open(f))
        except ValueError: continue
        q = j.get('project_path', '')
        if os.path.realpath(q[:-7] if q.endswith('/Assets') else q) == P: yield f, j
def port():
    for _ in range(25):
        for f, j in status(): return j['unity_port']
        time.sleep(1)
    raise IOError('no bridge: is the editor up?')
def call(kind, params, to=60):
    for k in range(5):
        try:
            s = socket.create_connection(('127.0.0.1', port()), timeout=to); s.settimeout(to); h = b''
            while not h.endswith(b'\n'): h += s.recv(1)
            m = json.dumps({'type': kind, 'params': params}).encode(); s.sendall(struct.pack('>Q', len(m)) + m)
            while True:
                n = struct.unpack('>Q', rx(s, 8))[0]
                if n: r = json.loads(rx(s, n)); s.close(); return r
        except (EOFError, ConnectionError):
            if k == 4: raise
            time.sleep(1.5 + k)
def cs(code, to=60):
    r = call('execute_code', {'action': 'execute', 'code': code, 'safety_checks': False, 'compiler': 'auto'}, to); r = r.get('result', r)
    return (r.get('data') or {}).get('result', r) if r.get('success') else r
def ready(t=1800):
    e = time.time() + t
    while time.time() < e:
        try:
            if cs('return (EditorApplication.isCompiling||EditorApplication.isUpdating).ToString();', 8) == 'False': return True
        except Exception: pass
        if not alive(): return False
        time.sleep(1)
    return False
def alive():
    try: os.kill(int(open(PID).read()), 0); return True
    except Exception: return False
def size(): return os.path.getsize(LOG) if os.path.exists(LOG) else 0
def tail(n):
    with open(LOG, 'rb') as f: f.seek(n); return f.read().decode('utf8', 'replace')
def errs(n, top=10):
    L = tail(n).split('\n'); c = {}
    for i, l in enumerate(L):
        if re.search(r'Exception|(^|\s)[Ee]rror[: ]', l) and 'ErrorCode' not in l and 'Curl' not in l:
            k = l[:220] + ''.join(' < ' + q.strip()[:110] for q in L[i + 1:i + 5] if '(at ' in q); c[k] = c.get(k, 0) + 1
    for k, v in list(c.items())[:top]: print(v, 'x', k)
def up():
    if alive(): print('already up'); return
    for f, _ in list(status()): os.remove(f)
    os.makedirs(P + '/Logs', exist_ok=True); lock = P + '/Temp/UnityLockfile'
    if os.path.exists(lock): os.remove(lock)
    p = subprocess.Popen([U, '-batchmode', '-projectPath', P, '-accept-apiupdate', '-logFile', LOG], env=dict(os.environ, UNITY_MCP_ALLOW_BATCH='1'), start_new_session=True, stdout=subprocess.DEVNULL, stderr=subprocess.DEVNULL, stdin=subprocess.DEVNULL)
    open(PID, 'w').write(str(p.pid)); time.sleep(5); ok = ready()
    if ok and os.path.exists(P + '/Assets/ZB/Scenes/Game.unity'): cs('UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/ZB/Scenes/Game.unity"); return "ok";')
    print('up' if ok else 'did not start'); errs(0)
def down():
    if alive(): os.kill(int(open(PID).read()), signal.SIGTERM)
    for _ in range(20):
        if not alive(): break
        time.sleep(.5)
    else: os.kill(int(open(PID).read()), signal.SIGKILL)
    print('down')
def playing(): return cs('return EditorApplication.isPlaying.ToString();') == 'True'
def build():
    if playing(): cs('EditorApplication.isPlaying=false; return 1;'); time.sleep(2); ready()
    n = size(); call('refresh_unity', {'mode': 'force', 'scope': 'all', 'compile': 'request', 'wait_for_ready': False}, 60); time.sleep(3); ready()
    x = tail(n); er = sorted(set(re.findall(r'.*error CS.*|.*Shader error.*|Shader Graph at .*error.*', x))); bad = cs('return EditorUtility.scriptCompilationFailed.ToString();') != 'False'
    print('ERRORS\n' + '\n'.join(e[:300] for e in er[:16]) if er or bad else 'compiled ok'); return not (er or bad)
def play(w):
    if playing(): cs('EditorApplication.isPlaying=false; return 1;'); time.sleep(2); ready()
    n = size(); cs('EditorApplication.isPlaying=true; return 1;'); time.sleep(3); ready(180); time.sleep(w); errs(n)
def shot(name, code, w):
    n = size()
    if code: r = cs(code); r not in (None, 1, '1') and print('->', r)
    time.sleep(w); f = P + '/Captures/%s.jpg' % name
    if os.path.exists(f): os.remove(f)
    print(cs('ZB.Eye.file="Captures/%s.jpg"; return "fps "+(1f/Time.smoothDeltaTime).ToString("0");' % name))
    for _ in range(40):
        if os.path.exists(f) and os.path.getsize(f): break
        time.sleep(.25)
    else: print('no picture')
    print(f); errs(n)
if __name__ == '__main__':
    a = sys.argv[1:] or ['help']; k = a[0]
    if k == 'up': up()
    elif k == 'down': down()
    elif k == 'build': sys.exit(0 if build() else 1)
    elif k == 'play': play(float(a[1]) if len(a) > 1 else 4)
    elif k == 'stop': cs('EditorApplication.isPlaying=false; return 1;')
    elif k == 'cs': n = size(); print(cs(a[1], float(a[2]) if len(a) > 2 else 60)); time.sleep(.3); errs(n)
    elif k == 'shot': shot(a[1], a[2] if len(a) > 2 else '', float(a[3]) if len(a) > 3 else 1.5)
    elif k == 'log': errs(0, int(a[1]) if len(a) > 1 else 20)
    else: print(__doc__)
