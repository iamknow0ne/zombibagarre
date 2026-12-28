#!/usr/bin/env python3
"""Drives the windowless editor with light commands only (no C# compiled per call), and takes stills of any page.
  stills.py build                     take in changed files, compile, print errors
  stills.py up | play | stop         (shut the editor with Tools/zb.py down)
  stills.py menu "<menu item>"        run an editor menu item, for instance "Zombie Bagarre/Interface assets"
  stills.py <pages> <sizes> [en|fr] [folder]
  stills.py do <line> [<line> ...]    raw lines for UiJobs
pages: title loading play arsenal survivor dossier people foes wardens settings sound keys quit cards pad pause dead won hud shoulder boss quiet low lull, or all
sizes: d 1920x1080, u 2560x1080, l 844x390, p 390x844, k 3840x2160, t 1366x1024, or all (d u l p)
"""
import os, sys, time
ROOT = '/'.join(os.path.abspath(__file__).split('/')[:-6]); sys.path.insert(0, ROOT + '/Tools'); import zb
PAGES = 'title loading play arsenal survivor dossier people foes wardens settings sound keys quit cards pad pause dead won hud shoulder boss quiet low lull'.split()
SIZES = dict(d=(1920, 1080, 1), u=(2560, 1080, 1), l=(844, 390, 2), p=(390, 844, 2), k=(1920, 1080, 2), t=(1366, 1024, 1))

def ask(kind, params, to=40):
    for _ in range(40):
        try: r = zb.call(kind, params, to); return r.get('result', r)
        except Exception as e: err = e; time.sleep(2)
    return {'error': repr(err)}
def state():
    r = ask('get_editor_state', {}); return (r.get('data') or r)
def calm(t=900):
    e = time.time() + t
    while time.time() < e:
        s = str(state()); 
        if "'is_compiling': True" not in s and "'is_updating': True" not in s and "'is_domain_reload_pending': True" not in s and 'error' not in s[:12]: return True
        time.sleep(1.5)
    return False
def playing(): s = str(state()); return "'is_playing': True" in s or "'isPlaying': True" in s
def stop():
    if playing(): ask('manage_editor', {'action': 'stop'}); time.sleep(3); calm()
def up():
    import subprocess
    if zb.alive(): print('already up'); return
    for f, _ in list(zb.status()): os.remove(f)
    lock = ROOT + '/Temp/UnityLockfile'; os.path.exists(lock) and os.remove(lock)
    p = subprocess.Popen([zb.U, '-batchmode', '-projectPath', zb.P, '-accept-apiupdate', '-logFile', zb.LOG], env=dict(os.environ, UNITY_MCP_ALLOW_BATCH='1'), start_new_session=True, stdout=subprocess.DEVNULL, stderr=subprocess.DEVNULL, stdin=subprocess.DEVNULL); open(zb.PID, 'w').write(str(p.pid))
    for _ in range(600):
        if list(zb.status()): break
        time.sleep(2)
    print('up' if calm() else 'not ready'); ask('manage_scene', {'action': 'load', 'path': 'Assets/ZB/Scenes/Game.unity'}); print(str(state())[:300])
def build():
    stop(); n = zb.size(); ask('refresh_unity', {'mode': 'force', 'scope': 'all', 'compile': 'request', 'wait_for_ready': False}, 100); time.sleep(4); calm(); import re
    x = zb.tail(n); er = sorted(set(re.findall(r'.*error CS.*|.*Shader error.*|.*\.uss.*(?:error|warning).*', x))); print('ERRORS\n' + '\n'.join(e[:260] for e in er[:24]) if er else 'compiled'); return not er
def play():
    if playing(): return
    n = zb.size(); ask('manage_editor', {'action': 'play'}); time.sleep(4); calm(); 
    for _ in range(60):
        if playing(): break
        time.sleep(1)
    time.sleep(2); zb.errs(n)
def do(lines, t=600):
    n = zb.size(); d = ROOT + '/Logs/ui_done.txt'; open(ROOT + '/Logs/.jobs', 'w').write('\n'.join(lines)); os.path.exists(d) and os.remove(d); os.rename(ROOT + '/Logs/.jobs', ROOT + '/Logs/ui_jobs.txt'); e = time.time() + t
    while time.time() < e:
        if os.path.exists(d) and open(d).read().endswith('done\n'): break
        time.sleep(.5)
    else: print('late')
    s = open(d).read()[:-5] if os.path.exists(d) else ''; s and print(s); zb.errs(n)

if __name__ == '__main__':
    a = sys.argv[1:]
    if a[0] == 'build': sys.exit(0 if build() else 1)
    elif a[0] == 'up': up()
    elif a[0] == 'state': print(state())
    elif a[0] == 'play': play()
    elif a[0] == 'stop': stop()
    elif a[0] == 'menu': n = zb.size(); print(ask('execute_menu_item', {'menu_path': a[1]}, 300)); time.sleep(1); calm(); zb.errs(n)
    elif a[0] == 'do': play(); do(a[1:])
    else:
        play(); lang = a[2] if len(a) > 2 else 'fr'; out = a[3] if len(a) > 3 else 'Captures/ui'
        do([f'still {p} {SIZES[s][0]} {SIZES[s][1]} {SIZES[s][2]} {lang} {out}/{p}_{s}.jpg' for s in (list('dulp') if a[1] == 'all' else a[1].split(',')) for p in (PAGES if a[0] == 'all' else a[0].split(','))]); print('ok')
