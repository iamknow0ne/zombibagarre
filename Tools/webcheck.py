#!/usr/bin/env python3
"""Does the browser project still compile with these scripts? Reads ../ZombieBagarre-web (never writes there): its patches, its own files and its compiler line."""
import glob, os, re, shutil, subprocess, tempfile
M = os.path.realpath(os.path.join(os.path.dirname(os.path.abspath(__file__)), '..')) + '/'; W = os.path.realpath(M + '../ZombieBagarre-web') + '/'
src = open(W + 'Tools/sync.py').read(); SKIP = eval(re.search(r'^SKIP = (\{.*?\})', src, re.M | re.S)[1]); exec(open(W + 'Tools/patches.py').read())
# A comment that swallows the code behind it on its line compiles and says nothing: it happened four times.
def swallowed(line):
    m = re.match(r'(.*?\S.*?)(?<!:)//(?!/)(.*)', re.sub(r'"(?:\\.|[^"\\])*"', '""', line)); return bool(m and re.search(r'(\)|=[^;=]+)\s*;\s*($|\}|[\w.]+\s*(\(|=|\+=|-=|\+\+))', m[2]))
eaten = [os.path.relpath(p, M) + ':' + str(i + 1) + ' ' + l.strip()[-110:] for d, _, fs in os.walk(M + 'Assets/ZB') for f in fs if f.endswith('.cs') for p in [d + '/' + f] for i, l in enumerate(open(p, encoding='utf8')) if '//' in l and swallowed(l)]
if eaten: print('code inside a comment:\n' + '\n'.join(eaten)); raise SystemExit(1)
mine = {f for _, _, fs in os.walk(W + 'Assets/Web/Scripts') for f in fs if f.endswith('.cs')}
out = tempfile.mkdtemp(prefix='webcheck'); files = []
for d, _, fs in os.walk(M + 'Assets/ZB/Scripts'):
    for f in fs:
        if not f.endswith('.cs') or f in SKIP or f in mine: continue
        t = open(d + '/' + f, encoding='utf8').read(); rel = os.path.relpath(d + '/' + f, M)
        for rx, to, least in PATCHES.get(f, []) + PATCHES.get('/'.join(rel.split('/')[-2:]), []):
            t, n = re.subn(rx, to, t, flags=re.S)
            if n < least: print('patch no longer fits:', f, rx[:80])
        p = out + '/' + rel.replace('/', '_'); open(p, 'w', encoding='utf8').write(t); files.append(p)
best = max((r for r in glob.glob(W + 'Library/Bee/artifacts/*.dag/Assembly-CSharp.rsp') if 'UNITY_WEBGL' in open(r).read()), key=os.path.getmtime)
lines = []
for l in open(best).read().splitlines():
    if re.match(r'^"?[^-/].*\.cs"?$', l):
        if 'Assets/ZB/Scripts/' not in l: lines.append('"' + W + l.strip('"') + '"')
        continue
    if re.match(r'^[-/](out|refout|analyzer|additionalfile|generatedfilesout)', l): continue
    l = re.sub(r'^([-/]r(?:eference)?:"?)(?!["/])', lambda m: m[1] + W, l); lines.append(l)
lines += ['"' + f + '"' for f in files] + ['-out:"' + out + '/a.dll"']; open(out + '/a.rsp', 'w').write('\n'.join(lines))
E = '/Applications/Unity/Hub/Editor/6000.5.1f1/Unity.app/Contents/Resources/Scripting/DotNetSdk/'
r = subprocess.run([E + 'dotnet', 'exec', glob.glob(E + 'sdk/*/Roslyn/bincore/csc.dll')[0], '/nostdlib', '/noconfig', '@' + out + '/a.rsp'], capture_output=True, text=True, cwd=W)
bad = sorted({re.sub(r'^.*?webcheck\w+/', '', l) for l in r.stdout.splitlines() if ' error ' in l}); print('\n'.join(b[:230] for b in bad[:25]) or (r.stdout + r.stderr)[-600:] if r.returncode else 'browser build compiles, ' + str(len(files)) + ' scripts'); shutil.rmtree(out)
