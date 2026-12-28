#!/usr/bin/env python3
"""Fetches the recordings the game's sounds are cut from.
FSD50K (Freesound clips, human-checked labels), only those their authors released as CC0.
Clips already fetched for Gloamreach are read from there; the rest land in Tools/dl/snd/wav.
  get.py          show what would be fetched
  get.py go       fetch
"""
import json, os, re, subprocess, sys
from concurrent.futures import ThreadPoolExecutor

HERE = os.path.dirname(os.path.abspath(__file__))
ROOT = os.path.abspath(os.path.join(HERE, '../../../../..'))
MINE = ROOT + '/Tools/dl/snd/wav'
THEIRS = '/Users/hostin/vibecoding/Gloamreach/Tools/dl/snd'
CC0 = json.load(open(THEIRS + '/cc0.json'))

# group: words in the title, words anywhere that rule it out, how many at most
GROUPS = {
    'gun': (r'gun ?shot|rifle|pistol|shotgun|revolver|9mm|ak-?47|machine ?gun|smg|m16|m1 g|ar-?15|mp5|mp-?40|desert eagle|357mag|357 mag|50 ?cal|gshot|ruger|sauer|mossberg|spas|sniper|bryco|beretta|barreta|five-seven|silenced shot|howitzer|m240h|avenger',
            r'cricket|sci-|toy|laser|basket|golf|doom|pour|hammer|synth', 170),
    'case': (r'bullet|casing|shells1|brass(up|hit)|coin', r'keyboard|arcade|mario|speeding|slot|game', 45),
    'mech': (r'ratchet|bolt|latch|leg vise|gear.?shift|camera shutter|stapler|lever|drill press|clip|lock(ing)?\b|unlock|hinge|zip|velcro|gun version|power hammer', r'clock|video ?game|alarm|hair|nail|marimba|glock|synth|music', 70),
    'glass': (r'glass|bottle.*(smash|destr|break)|window.*(break|smash)', r'wine|\brub|music|pour|drink|water|cork|rocket|coin|bowed|tap\b|stir|ice', 45),
    'voice': (r'groan|moan|zombie|monster|gargl|gurgl|rasp|snarl|growl|wheez|chok|retch|vomit|hissy|velocirap|kargyraa|cough|breath|dying|death|agony|snore|snoring|burp|inhal|grunt|yell|scream|roar',
              r'stomach|dead ?lift|door|kitten|steam|motor|car\b|truck|thunder|baby|\bsex|orgasm|child|kid|crowd|music|robot|drain|pour|bath|plane|drill|tap |bird|sky|tiny', 190),
    'dog': (r'bark|howl|dogs?\b', r'toy|prairie|chihuahua|food|walking|snoring', 24),
    'siren': (r'siren|ambulance|air ?raid', r'clock|phone|smoke|whistle|crowd', 22),
    'hum': (r'\bhum\b|humming|buzz|electricity|transformer|neon|fluoresc|fridge|spark|weld|zap', r'\bbee|\bfly|insect|guitar|razor|mosquito|trombone|snare|door|alarm|sparkl|duck|stove', 40),
    'rain': (r'\brain|gutter|drip|drainpipe', r'train|brain|sink|music', 45),
    'city': (r'night|distant|small town|outdoorurban|city sound|wind\b', r'music|festival|party|telephone|clock|baby|kid|zip|video|orches|applau|cheer|laugh|microwave|plastic|chime|instrument', 40),
    'radio': (r'static|radio waves|interference|morse|tuning', r'burger|bike|guitar|ensemble|scooter', 16),
    'boom': (r'explosion|boom|blast|grenade|cannon|firework|collaps', r'box|beat|bass|sci|space|energy|anime|synth|airbrake|siren', 80),
    'paper': (r'paper|stamp|typewriter|printer|receipt|pencil|marker|book|cardboard|staple|chalk', r'towel|toilet|sand|facebook|glasses|magazine', 60),
    'metal': (r'metal|tin\b|sheet|gate|chain ?link|fence|car door|hood|shutter|steel|iron|anvil|cans?\b', r'music|slide guitar|heavy metal|ultra|eating|electric razor|goat|cat|chips|apple|zipper|coin|pencil|bell|detector', 110),
    'stone': (r'concrete|brick|plaster|tile|rock|stone|gravel|rubble|debris', r'music|guitar|rocket|band|drill|bath|rocking|wine|skate', 60),
    'thump': (r'taiko|floor tom|bass drum|timpani|frame drum|impact|slam|thump|\bhit\b|punch|body ?fall', r'electro|808|synth|loop|dubstep|soccer|video|toy|bpm|laughter|applause|cheer', 90),
    'strings': (r'cello|contrabass|double bass|standup.?bass|prepared|viola|violin|harmonium|accordion|hurdy|melodica|concertina|bowed|organ - |piano\.(mf|pp)|piano (c|g|bb|f)|tuba|trombone', r'loop|bpm|toy', 330),
    'fire': (r'fire|flame|torch|burn|furnace|ignit|gas ', r'firework|cracker|alarm|gun|truck|place$|paper|vinyl|zippo|cooker|leaves|firefl|fireman|cannon|weapon|voice|field|stick_shake', 60),
    'water': (r'splash|puddle|squelch|squish|splat|mud|footstep.*(wet|water)|steam|hiss|bubbl', r'toilet|cymbal|pool|bird|train|coffee', 50),
    'steps': (r'footstep|walking on|running on|boots|steps', r'heels|escalator|snow|slipper|barefoot|sneaker', 45),
    'whoosh': (r'swosh|swoosh|whoosh|woosh|swish|swing|whip', r'bird|door|bpm|playground|logo|lamp|dance', 50),
}


def pick():
    out = {}
    for name, (want, bar, cap) in GROUPS.items():
        ids = [i for i, v in CC0.items() if re.search(want, v['title'].lower())
               and not re.search(bar, (v['title'] + ' ' + ' '.join(v['tags'])).lower())]
        out[name] = ids[:cap]
    return out


def have(i):
    return any(os.path.exists(d + f'/{i}.wav') and os.path.getsize(d + f'/{i}.wav') > 1000 for d in (MINE, THEIRS + '/wav'))


def fetch(i):
    p = f'{MINE}/{i}.wav'
    url = f"https://huggingface.co/datasets/Fhrozen/FSD50k/resolve/main/clips/{CC0[i]['set']}/{i}.wav"
    r = subprocess.run(['curl', '-sLf', '--retry', '4', '--retry-delay', '3', '-o', p + '.t', url]).returncode
    if r == 0:
        os.rename(p + '.t', p)
    return r


if __name__ == '__main__':
    groups = pick()
    ids = sorted({i for g in groups.values() for i in g})
    need = [i for i in ids if not have(i)]
    print({g: len(v) for g, v in groups.items()}, 'all', len(ids), 'to fetch', len(need))
    if len(sys.argv) > 1:
        os.makedirs(MINE, exist_ok=True)
        json.dump(groups, open(os.path.dirname(MINE) + '/groups.json', 'w'))
        with ThreadPoolExecutor(8) as ex:
            bad = sum(1 for r in ex.map(fetch, need) if r)
        print('failed', bad, 'DONE')
