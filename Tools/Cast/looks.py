"""Who the infected of Saint-Roch used to be. Each look is one mesh; colours, wounds, dirt and size vary again per seed in the game."""
import numpy as np, mh
from build import *

LOOKS = {}
def look(f): LOOKS[f.__name__] = f; return f

FEAT = ['nose/nose-hump', 'nose/nose-scale-horiz', 'nose/nose-scale-vert', 'nose/nose-volume', 'nose/nose-point-width', 'mouth/mouth-scale-horiz', 'mouth/mouth-lowerlip-volume', 'chin/chin-width', 'chin/chin-prominent', 'chin/chin-height',
        'cheek/l-cheek-bones', 'forehead/forehead-scale-vert', 'head/head-scale-horiz', 'head/head-scale-vert', 'eyes/l-eye-scale', 'eyes/l-eye-bag', 'neck/neck-scale-horiz', 'ears/l-ear-wing']
SHAPES = ['oval', 'round', 'rectangular', 'square', 'triangular', 'invertedtriangular', 'diamond']
def face(seed, amount=.7, gaunt=.6, asym=.6):
    """A face of its own: random features, then hollowed out by the sickness and pulled out of true."""
    r = np.random.RandomState(seed); t = {'head/head-' + SHAPES[r.randint(len(SHAPES))]: .5 + .4 * r.rand()}
    for f in FEAT:
        v = r.uniform(-1, 1) * amount; n = f + ('-incr' if v > 0 else '-decr'); t[n] = abs(v)
        if '/l-' in f: t[n.replace('/l-', '/r-')] = abs(v)
    for s in 'lr':
        t[f'cheek/{s}-cheek-volume-decr'] = gaunt; t[f'cheek/{s}-cheek-inner-decr'] = gaunt * .7; t[f'eyes/{s}-eye-push1-in'] = gaunt * .5; t[f'eyes/{s}-eye-bag-incr'] = gaunt * .8
    import glob, os
    A = sorted(os.path.basename(p)[:-7] for p in glob.glob(mh.DATA + '/targets/asym/*.target'))
    for k in r.choice(len(A), 6, replace=False): t['asym/' + A[k]] = asym * r.rand()
    t['mouth/mouth-scale-depth-incr'] = .3; return t

def person(id, seed, skin, hair=None, hairtint=4, jaw=.5, feat=None, gaunt=.6, eye='eye_dead', **m):
    t = mh.macro(**m); t.update(face(seed, gaunt=gaunt)); t.update(feat or {}); c = Char(id, t, skin); c.jaw = jaw; c.hairname = hair; c.eyetex = eye; return c
def done(c, tex=None):
    c.nude(); c.eyes(c.eyetex)
    if c.hairname: c.hair(c.hairname, tex=tex)
    return c

@look
def postman():
    c = person('postman', 1, 'male_mid', 'short02', gender=1, age=.62, muscle=.45, weight=.5, height=.55)
    c.wear('male_casualsuit05', tint=1, detail=D_CANVAS, dscale=9); c.wear('shoes04', detail=D_LEATHER, kind=LEATHER, dscale=4); return done(c)
@look
def suit():
    c = person('suit', 2, 'male_old', 'short04', gender=1, age=.75, muscle=.35, weight=.62, height=.5)
    c.wear('male_elegantsuit01', tint=1, detail=D_WOOL, dscale=9); c.wear('shoes03', detail=D_LEATHER, kind=LEATHER, dscale=4); return done(c)
@look
def dress():
    c = person('dress', 3, 'female_zed', 'toigo_blunt_bob', gender=0, age=.68, muscle=.4, weight=.55, height=.6, cup=.65)
    c.wear('toigo_camisole_dress_with_full_skirt', tex='toigo_camisole_dress_with_full_skirt#grey', tint=1, detail=D_POPLIN, dscale=9); c.wear('toigo_ballet_flats', detail=D_LEATHER, kind=LEATHER, dscale=4); return done(c)
@look
def worker():
    c = person('worker', 4, 'male_afr', 'afro01', gender=1, age=.5, muscle=.7, weight=.55, height=.6, african=1, caucasian=0)
    c.wear('male_worksuit01', tint=1, detail=D_DENIM, dscale=9); c.wear('shoes01', detail=D_LEATHER, kind=LEATHER, dscale=4); return done(c)

# ---- the rest of the town, as a table -------------------------------------------------------------------
# id: (seed, skin, hair, body sliders, clothes, extras). Clothes: name or (name, options); g(...) = colour comes from the seed's palette
import own
def g(name, slot=1, **k): return (name, dict(tex=name + '#grey', tint=slot, **k))
def pl(name, slot=1, **k): return (name, dict(tex=name + '#plain', tint=slot, **k))
def col(name, h, **k): return (name, dict(tex=name + '#grey', col=h, **k))
def shoe(n): return (n, dict(kind=LEATHER, detail=D_LEATHER, dscale=4))
def man(name, tex, **k): return ('man:' + name, dict(tex=tex, **k))
MALE = dict(gender=1); FEM = dict(gender=0, cup=.6)
TOWN = {
 'waiter':   (11, 'male_young', 'short03', dict(MALE, age=.45, muscle=.4, weight=.4, height=.55), ['toigo_suit_with_dinner_jacket', shoe('shoes03')], {}),
 'baker':    (12, 'male_beard', 'short04', dict(MALE, age=.62, muscle=.5, weight=.80, height=.45), [('male_casualsuit04', dict(tex='male_casualsuit04#plain', col='d8d2c4')), shoe('shoes01')], dict(apron='d9d3c6', hat=('jujube_newsboy_cap', 'ddd8cc'))),
 'hoodie':   (13, 'male_young', None, dict(MALE, age=.38, muscle=.4, weight=.42, height=.6), [g('toigo_fisherman_sweater', 1, detail=D_JERSEY), g('donitz_monk_robe_hood', 1, detail=D_JERSEY, dscale=6), g('toigo_wool_pants', 2, detail=D_JERSEY), shoe('shoes05')], {}),
 'pyjamas':  (14, 'female_old', 'culturalibre_hair_01', dict(FEM, age=0.80, muscle=.3, weight=.6, height=0.55), ['toigo_harem_pants', pl('joepal_crude_t-shirt_female', 1, detail=D_JERSEY)], dict(barefoot=1)),
 'robe':     (15, 'male_old', None, dict(MALE, age=.85, muscle=.3, weight=.55, height=.5), ['mindfront_kimono'], dict(barefoot=1)),
 'gendarme': (16, 'male_mid', 'short04', dict(MALE, age=.55, muscle=.6, weight=.5, height=.6), [col('male_casualsuit01', '39455c', detail=D_CANVAS), shoe('shoes03')], dict(belt=1, hat=('toigo_maga_hat', '20283a'))),
 'nurse':    (17, 'female_afr', 'culturalibre_hair_02', dict(FEM, age=0.60, muscle=.4, weight=.5, height=0.55, african=1, caucasian=0), [col('namuhekam_male_polo_shirt', '8fb0a4', detail=D_POPLIN), col('toigo_wool_pants', '8fb0a4', detail=D_POPLIN), shoe('shoes05')], dict(mask=1)),
 'casual':   (18, 'female_young', 'ponytail01', dict(FEM, age=0.60, muscle=.45, weight=.42, height=0.55), [('female_casualsuit01', dict(tex='female_casualsuit01#nologo', tint=1, detail=D_JERSEY)), shoe('shoes06')], {}),
 'office':   (19, 'female_zed', 'toigo_blunt_bob', dict(FEM, age=0.60, muscle=.35, weight=.5, height=0.55), ['female_elegantsuit01', shoe('toigo_ballet_flats')], {}),
 'jogger':   (20, 'female_young', 'braid01', dict(FEM, age=0.60, muscle=.65, weight=.35, height=0.55), [('female_sportsuit01', dict(tex='female_sportsuit01#nologo', tint=1, detail=D_JERSEY)), shoe('shoes05')], {}),
 'granny':   (21, 'female_old', 'rehmanpolanski_hair_bun_brown', dict(FEM, age=0.95, muscle=.25, weight=.6, height=0.55), [g('toigo_fisherman_sweater', 1, detail=D_KNIT), 'toigo_long_full_skirt', shoe('toigo_ballet_flats')], dict(glasses='kwnet_at_optical_glasses')),
 'grandpa':  (22, 'male_old', 'short04', dict(MALE, age=.98, muscle=.25, weight=.5, height=.45), [('male_casualsuit03', dict(detail=D_LINEN)), shoe('shoes01')], dict(glasses='spamrakuen_tbm_glasses_frames_01', hat=('jujube_newsboy_cap', '5a5348'))),
 'priest':   (23, 'male_mid', 'short03', dict(MALE, age=.7, muscle=.35, weight=.45, height=.6), [col('donitz_monk_robe', '1d1b1c', detail=D_WOOL), shoe('shoes03')], {}),
 'biker':    (24, 'male_beard2', 'culturalibre_hair_01', dict(MALE, age=.6, muscle=.7, weight=.6, height=.65), [man('Pants', 'own_man_down3', detail=D_DENIM), man('Pullover_For_Jacket', 'own_man_up3'), man('Jacket', 'own_man_up1', kind=LEATHER, detail=D_LEATHER), man('Shoes', 'own_man_down1', kind=LEATHER, detail=D_LEATHER)], {}),
 'shirtless':(25, 'male_young', 'cortu_short_messy_hair', dict(MALE, age=.42, muscle=.6, weight=.32, height=.6), [man('Pants', 'own_man_down1', detail=D_DENIM)], dict(barefoot=1)),
 'patient':  (26, 'male_mid', None, dict(MALE, age=.7, muscle=.3, weight=.35, height=.55), [col('wdg_mycenaean_tunic', 'a9bcb8', detail=D_POPLIN)], dict(barefoot=1)),
 'evening':  (27, 'female_asn', 'long01', dict(FEM, age=0.60, muscle=.4, weight=.35, height=0.60, asian=1, caucasian=0), [g('toigo_shift_dress', 1, detail=D_POPLIN), shoe('toigo_ballet_flats')], {}),
 'jumper':   (28, 'male_mid', 'short01', dict(MALE, age=.55, muscle=.45, weight=.7, height=.5), [g('toigo_fisherman_sweater', 1, detail=D_KNIT), man('Pants', 'own_man_down2', detail=D_DENIM), man('Shoes', 'own_man_down2', kind=LEATHER, detail=D_LEATHER)], {}),
 'banker':   (29, 'male_afr', None, dict(MALE, age=.65, muscle=.45, weight=.6, height=.6, african=1, caucasian=0), ['toigo_male_suit_3', shoe('shoes03')], {}),
 'lawyer':   (30, 'female_zed', 'bob02', dict(FEM, age=0.62, muscle=.4, weight=.45, height=0.55), ['toigo_female_double-breasted_suit', shoe('toigo_ballet_flats')], {}),
 'flapper':  (31, 'female_young', 'littleright_bobcut_hair', dict(FEM, age=0.60, muscle=.4, weight=.55, height=0.55), ['aethelraed_flapper_dress', shoe('toigo_mj_cloth_shoes')], {}),
 'farmer':   (32, 'male_beard', 'short01', dict(MALE, age=.7, muscle=.7, weight=.65, height=.5), [pl('male_casualsuit02', 1, detail=D_LINEN), shoe('shoes01')], dict(hat=('fedora01', '4a4034'))),
 # Port des Cendres: the docks
 'oilskin':  (91, 'male_beard2', None, dict(MALE, age=.72, muscle=.6, weight=.65, height=.6), [man('Pants', 'own_man_down3_grey', col='8a6a22', kind=RUBBER, detail=D_CANVAS, girth=1.12), man('Shoes', 'own_man_down3_grey', col='26302a', kind=RUBBER, detail=D_LEATHER, girth=1.08), man('Jacket', 'own_man_up1_grey', col='a57f27', kind=RUBBER, detail=D_CANVAS, girth=1.10)], dict(harbour=('souwester', 'a57f27'), belt=1)),
 'waders':   (92, 'male_beard', None, dict(MALE, age=.6, muscle=.6, weight=.7, height=.55), [col('toigo_fisherman_sweater', '5b6470', detail=D_KNIT), man('Pants', 'own_man_down3_grey', col='3a4436', kind=RUBBER, detail=D_CANVAS, girth=1.16), man('Shoes', 'own_man_down3_grey', col='2a3228', kind=RUBBER, detail=D_LEATHER, girth=1.08)], dict(bib='3a4436', harbour=('beanie', '3b2f3a'))),
 'sailor':   (93, 'male_young', 'short03', dict(MALE, age=.48, muscle=.6, weight=.45, height=.65), [man('Pants', 'own_man_down2_grey', col='2a2f3a', detail=D_WOOL), man('Jacket', 'own_man_up1_grey', col='222a3a', detail=D_WOOL), man('Shoes', 'own_man_down2', kind=LEATHER, detail=D_LEATHER)], dict(harbour=('beanie', '7a2620'))),
 'stevedore':(94, 'male_afr', None, dict(MALE, age=.55, muscle=.85, weight=.55, height=.7, african=1, caucasian=0), [('toigo_fisherman_sweater', dict(tex='own_stripes', col='ffffff', detail=D_KNIT)), man('Pants', 'own_man_down2', detail=D_DENIM), man('Shoes', 'own_man_down2', kind=LEATHER, detail=D_LEATHER)], dict(belt=1, harbour=('beanie', '27303c'))),
 'hivis':    (95, 'female_zed', 'bob02', dict(FEM, age=0.66, muscle=.6, weight=.55, height=0.60), [col('toigo_fisherman_sweater', '4b5158', detail=D_KNIT), col('toigo_wool_pants', '39424e', detail=D_CANVAS), shoe('shoes01')], dict(vest=('d9531e', 'toigo_fisherman'), harbour=('hardhat', 'd8d4c8'))),
 'customs':  (96, 'male_mid', 'short04', dict(MALE, age=.62, muscle=.5, weight=.6, height=.6), [col('male_casualsuit01', '2b3445', detail=D_CANVAS), shoe('shoes04')], dict(belt=1, harbour=('peaked', '1d2535'))),
 # Les Serres: the infected gardens. grow = how far the garden has come with them, 0..1
 'gardener': (101, 'male_beard', 'short01', dict(MALE, age=.76, muscle=.55, weight=.62, height=.55), [('male_casualsuit04', dict(tex='male_casualsuit04#plain', col='8a8468')), man('Shoes', 'own_man_down3_grey', col='2c3a2a', kind=RUBBER, detail=D_LEATHER, girth=1.06)], dict(apron='2f5238', straw='a58d64', grow=.62)),
 'watchman': (102, 'male_mid', 'short04', dict(MALE, age=.74, muscle=.5, weight=.66, height=.6), [man('Pants', 'own_canvas', col='23262d', detail=D_WOOL), man('Jacket', 'own_man_up1_grey', col='262c38', detail=D_CANVAS, girth=1.04), man('Shoes', 'own_man_down3', kind=LEATHER, detail=D_LEATHER)], dict(belt=1, torch=1, harbour=('peaked', '20242e'), grow=.28)),
 'botanist': (103, 'female_zed', 'rehmanpolanski_hair_bun_brown', dict(FEM, age=.78, muscle=.4, weight=.5, height=.60), [col('toigo_fisherman_sweater', 'c9c6b8', detail=D_POPLIN), col('toigo_wool_pants', '4a4438', detail=D_WOOL), shoe('shoes01')], dict(coat='b9b5a4', glasses='kwnet_at_optical_glasses', grow=.45)),
 'visitor':  (104, 'female_old', 'rehmanpolanski_hair_bun_brown', dict(FEM, age=.74, muscle=.4, weight=.48, height=.62), [col('toigo_shift_dress', '3c1f2c', detail=D_POPLIN), shoe('toigo_ballet_flats')], dict(skirt='3c1f2c', grow=.85)),
 'courier':  (105, 'male_afr', None, dict(MALE, age=.56, muscle=.55, weight=.48, height=.62, african=1, caucasian=0), [col('namuhekam_male_polo_shirt', '2f6f78', detail=D_JERSEY), man('Pants', 'own_man_down2_grey', col='2b2d33', detail=D_CANVAS), shoe('shoes05')], dict(hat=('toigo_maga_hat', '2a5f68'), satchel='8a4a22', grow=.35)),
 'groundsman': (106, 'male_beard2', None, dict(MALE, age=.68, muscle=.65, weight=.6, height=.65), [man('Pants', 'own_canvas', col='34452f', kind=RUBBER, detail=D_CANVAS, girth=1.14), man('Shoes', 'own_man_down3_grey', col='1f2620', kind=RUBBER, detail=D_LEATHER, girth=1.08), man('Jacket', 'own_canvas', col='3f5636', kind=RUBBER, detail=D_CANVAS, girth=1.12)], dict(harbour=('souwester', '3a4d32'), belt=1, grow=.55)),
 'mildew':   (111, 'female_zed', 'culturalibre_hair_01', dict(FEM, age=.70, muscle=.3, weight=.66, height=.60, cup=.12), [col('male_worksuit01', '37474a', detail=D_DENIM), shoe('shoes01')], dict(sap=1, grow=.16)),
 'puffball': (112, 'male_mid', None, dict(MALE, age=.7, muscle=.45, weight=.90, height=.58), [man('Pants', 'own_canvas', col='45443a', detail=D_DENIM), man('Shoes', 'own_man_down2', kind=LEATHER, detail=D_LEATHER)], dict(tumour=1, puffs=1, grow=.30)),
 # the ones that run
 'sprinter': (41, 'male_young', 'culturalibre_hair_05', dict(MALE, age=.4, muscle=.6, weight=.25, height=.65), [pl('elvs_crude_t-shirt_male', 1, detail=D_JERSEY), g('toigo_wool_pants', 2, detail=D_JERSEY), shoe('shoes05')], {}),
 'racer':    (42, 'female_young', 'elvs_unkempt_french_braid', dict(FEM, age=0.60, muscle=.7, weight=.25, height=0.60), [('female_sportsuit01', dict(tex='female_sportsuit01#nologo', tint=1, detail=D_JERSEY)), shoe('shoes06')], {}),
 'lean':     (43, 'male_afr', None, dict(MALE, age=.42, muscle=.65, weight=.22, height=.7, african=1, caucasian=0), [man('Pants', 'own_man_down3', detail=D_DENIM), shoe('shoes05')], {}),
 # the heavy ones
 'butcher':  (51, 'male_mid', None, dict(MALE, age=.62, muscle=1., weight=1., height=.8, proportions=.2), [('male_worksuit01', dict(tex='male_worksuit01#grey', tint=1, detail=D_DENIM)), shoe('shoes01')], dict(big=1)),
 'docker':   (52, 'male_beard2', None, dict(MALE, age=.6, muscle=1., weight=.9, height=.85, proportions=.2), [man('Pants', 'own_man_down2', detail=D_DENIM), man('Shoes', 'own_man_down2', kind=LEATHER, detail=D_LEATHER)], dict(big=1, chainbelt=1)),
 # spit, swollen throats and bellies
 'bloated':  (61, 'male_old', None, dict(MALE, age=.75, muscle=.3, weight=1., height=.45), [pl('male_casualsuit04', 1, detail=D_JERSEY), shoe('shoes01')], dict(throat=1)),
 'gorged':   (62, 'female_zed', 'culturalibre_hair_01', dict(FEM, age=0.70, muscle=.3, weight=.95, height=0.55), [g('toigo_camisole_dress_with_full_skirt', 1)], dict(throat=1, barefoot=1)),
 # riot police and soldiers in what is left of their armour
 'riot':     (71, 'male_mid', None, dict(MALE, age=.55, muscle=.8, weight=.6, height=.7), [man('Pants', 'own_man_down3_grey', col='1e2430', detail=D_CANVAS), man('Jacket', 'own_man_up1_grey', col='1f2633', detail=D_CANVAS), man('Shoes', 'own_man_down3', kind=LEATHER, detail=D_LEATHER)], dict(armour='riot')),
 'soldier':  (72, 'male_afr', None, dict(MALE, age=.5, muscle=.8, weight=.55, height=.7, african=1, caucasian=0), [man('Pants', 'own_man_down2_grey', col='4b4c36', detail=D_CANVAS), man('Jacket', 'own_man_up1_grey', col='50513a', detail=D_CANVAS), man('Shoes', 'own_man_down2', kind=LEATHER, detail=D_LEATHER)], dict(armour='army')),
 # about to burst
 'swollen':  (81, 'male_mid', None, dict(MALE, age=.65, muscle=.6, weight=1., height=.55), [man('Pants', 'own_man_down1', detail=D_DENIM)], dict(tumour=1, barefoot=1)),
 'blister':  (82, 'female_zed', None, dict(FEM, age=0.60, muscle=.5, weight=1., height=0.55), [pl('joepal_crude_t-shirt_female', 1, detail=D_JERSEY), g('toigo_wool_pants', 2)], dict(tumour=1, barefoot=1)),
}

def town(id):
    seed, skin_, hair, m, clothes, x = TOWN[id]; feat = {}
    if x.get('throat'): feat = {'neck/neck-double-incr': 1., 'neck/neck-scale-horiz-incr': 1., 'neck/neck-scale-depth-incr': .9, 'stomach/stomach-pregnant-incr': .9}
    if x.get('tumour'): feat = {'stomach/stomach-pregnant-incr': 1., 'neck/neck-scale-horiz-incr': .7, 'torso/torso-scale-depth-incr': .6}
    if x.get('big'): feat = {'torso/torso-vshape-incr': .5, 'neck/neck-scale-horiz-incr': .9, 'torso/torso-scale-horiz-incr': .6, 'head/head-scale-horiz-decr': .3}
    c = person(id, seed, skin_, hair, feat=feat, gaunt=.35 if x.get('throat') or x.get('tumour') else .65, **m)
    if x.get('tumour') or x.get('throat') or x.get('big'): lumps(c, seed, x)
    if id in GARDEN: c.meta['district'] = 'garden'   # its own pictures lie behind everybody's: see build.py
    from heroes import lin
    for it in clothes:
        n, k = (it, {}) if isinstance(it, str) else (it[0], dict(it[1]))
        if isinstance(k.get('col'), str): k['col'] = lin(k['col'])
        k.setdefault('dscale', 9.)
        if n.startswith('man:'): own.man_item(n[4:], c, **{'detail': D_LINEN, **k})
        else: k.setdefault('detail', D_WOOL if 'suit' in n else D_LINEN); c.wear(n, **k)
    extras(c, x); c.nude(hide=underneath(c)); c.eyes(c.eyetex)
    if hair: c.hair(hair)
    if x.get('hat'): n, h = x['hat']; c.wear(n, tex='own_canvas', kind=CLOTH, detail=D_CANVAS, dscale=5., col=lin(h), grow=.002, frays=False); c.parts[-1].T = c.parts[-1].T * .4
    if x.get('straw'): import garden; garden.straw(c, lin(x['straw']), seed)
    if x.get('harbour'): import harbour; getattr(harbour, x['harbour'][0])(c, lin(x['harbour'][1]))
    if x.get('glasses'): c.wear(x['glasses'], tex=None, kind=METAL, detail=D_LEATHER, col=(.10, .09, .08), frays=False)
    if x.get('sap'): import garden; garden.sapped(c, seed)
    if x.get('puffs'): import garden; garden.puffs(c, seed)
    if x.get('grow'): import garden; garden.overgrow(c, seed, x['grow'], not x.get('sap'))
    if x.get('mask'): c.wear('joepal_medical_mouth_protection', tex='own_canvas', kind=CLOTH, detail=D_POPLIN, col=lin('b9c7c9'), frays=False)
    return c

def underneath(c):
    """Body hidden by the re-cut outfits, which carry no list of their own."""
    h = set(); W = mh.weights(); y = c.B[:, 1]; names = [p.name for p in c.parts]
    def lim(*n): return W[:, [i for i, m in enumerate(NAMES) if m.startswith(n)]].sum(1)
    if 'Pants' in names: h |= set(np.flatnonzero((lim('hips', 'thigh', 'shin') > .7) & (y < c.P[IDX['hips']][1] + .02)))
    if 'Shoes' in names: h |= set(np.flatnonzero(lim('foot', 'toe') > .4))
    if 'Jacket' in names: h |= set(np.flatnonzero((lim('hips', 'spine', 'chest', 'upper', 'clav', 'arm') > .7) & (y < c.P[IDX['neck']][1] - .08)))
    return h

def lumps(c, seed, x):
    """Growths: smooth swellings pushed out of the back, shoulders, belly and neck."""
    r = np.random.RandomState(seed); B = c.B; bf, _ = mh.body_faces(('body',)); N = np.zeros_like(B); N[:] = mh.normals(B, mh.base()[2]); W = mh.weights(); trunk = W[:, [IDX[n] for n in ('hips', 'spine', 'chest', 'upper', 'neck', 'clavL', 'clavR', 'armL', 'armR', 'armTL', 'armTR')]].sum(1); ok = np.flatnonzero((trunk > .6) & (B[:, 1] < c.P[IDX['neck']][1] + .02) & (np.arange(len(B)) < 13380)); n = 16 if x.get('tumour') else 7; D = np.zeros(len(B))
    for i in r.choice(ok, n, replace=False): R = r.uniform(.05, .11) * (1.3 if x.get('tumour') else 1); d = np.linalg.norm(B - B[i], axis=1); D = np.maximum(D, R * .52 * np.clip(1 - (d / R) ** 2, 0, 1) ** 1.3)
    if x.get('throat'): t = c.P[IDX['neck']] + [0, .015, .06]; d = np.linalg.norm((B - t) * [1, .85, 1], axis=1); D = np.maximum(D, .055 * np.clip(1 - (d / .105) ** 2, 0, 1))
    hands = W[:, [i for i, m in enumerate(NAMES) if m[:4] in ('hand', 'thum', 'inde', 'mid1', 'mid2', 'mid3', 'ring', 'pink')]].sum(1); c.B = B + N * (D * (1 - hands))[:, None]

def extras(c, x):
    from kit import Skin
    import kit, wear as wr
    from heroes import lin, HIDE, DARK
    sk = Skin(c, None, True) if c.parts else None; h = c.P[IDX['hips']][1]
    if x.get('belt') or x.get('chainbelt'): wr.belt(c, sk, h + .075, .045, DARK)
    if x.get('apron'):
        V, F, T = [], [], []; nx = 13; rows = np.linspace(c.P[IDX['chest']][1] + .10, h - .34, 20)
        for j, y in enumerate(rows):
            w = np.interp(j / 19, [0, .35, .45, 1], [.10, .13, .20, .21])
            for i in range(nx): q = i / (nx - 1) * 2 - 1; yy = max(y, h - .02); s, d = sk.out(np.array([q * w, yy, .4]), np.array([q * w * .5, yy, c.P[IDX['hips']][2]]), .03); s = s + d * .010; s[1] = y; s[2] += max(0, h - y) * .05 + .010 * np.sin(q * 6 + 1) * max(0, h - y) * 2; V.append(s); T.append((q * w, y))
        for j in range(19):
            for i in range(nx - 1): a = j * nx + i; F.append([a, a + nx, a + nx + 1, a + 1])
        p = Part('apron', V, F, T, None, None, kind=CLOTH, tex='own_canvas', detail=D_CANVAS, dscale=5.); n = mh.normals(p.V, p.F)
        if n[:, 2].mean() < 0: p.F = [f[::-1] for f in p.F]; p.FT = [f[::-1] for f in p.FT]
        p.col = wr.worn(p.V, p.F, lin(x['apron']), .2); W = sk.w(p.V, 12); t = np.clip((h - .02 - p.V[:, 1]) / .3, 0, 1)[:, None]; H_ = np.zeros_like(W); H_[:, IDX['hips']] = .5; H_[:, IDX['thighL']] = .25; H_[:, IDX['thighR']] = .25; p.W = W * (1 - t) + H_ * t; c.parts.append(p)
    if x.get('coat'): import garden; y = c.P[IDX['spine']][1] + .02; harbour_shell(c, lin(x['coat'])); garden.skirts(c, lin(x['coat']), y + .05, h - .46)
    if x.get('skirt'): import garden; garden.skirts(c, lin(x['skirt']), h + .02, h - .70, detail=D_POPLIN, open_=-.20, ease=.018, flare=.10, name='gown')
    if x.get('torch'): import garden; garden.torch(c, h + .07)
    if x.get('satchel'): import garden; garden.satchel(c, lin(x['satchel']))
    if x.get('bib'): import harbour; harbour.bib(c, lin(x['bib']))
    if x.get('vest'): import harbour; harbour.vest(c, lin(x['vest'][0]), x['vest'][1])
    if x.get('armour'): armour(c, x['armour'])

def harbour_shell(c, col):
    """The upper half of a coat: the sweater below it, once more, a little wider, open in front."""
    import wear as wr
    src = [p for p in c.parts if p.name.startswith('toigo_fisherman')][0]; N = mh.normals(src.V, src.F); V = src.V + N * .012; h, u = c.P[IDX['hips']], c.P[IDX['upper']]; y = V[:, 1]; ok = ~((V[:, 2] > h[2] + .02) & (np.abs(V[:, 0]) < .022 + np.clip((y - (u[1] - .16)) / .16, 0, 1) * .06)) & (y > c.P[IDX['spine']][1] - .02); k = [i for i, f in enumerate(src.F) if ok[f].all()]; p = Part('coat', V, [src.F[i] for i in k], src.T, [src.FT[i] for i in k], src.W, kind=CLOTH, tex='own_canvas', detail=D_POPLIN, dscale=6., frays=True); p.T = p.T * 1.5; p.col = wr.worn(p.V, p.F, col, .3); c.parts.append(p)

def helmet(c, col):
    from kit import strap, Skin; import wear as wr
    e = (c.P[IDX['eyeL']] + c.P[IDX['eyeR']]) / 2; hd = c.B[:13380]; hd = hd[hd[:, 1] > e[1] + .01]; cen = np.array([0, e[1] + .03, hd[:, 2].mean() - .004]); q = hd - cen; n = 40; V = []; prof = [(1.17, -.022, 0), (1.21, -.026, 0), (1.18, -.012, 0), (1.12, .01, .02), (1.10, .05, .02), (1.05, .09, .02), (.92, .122, .02), (.66, .143, .02), (.34, .152, .02), (0, .155, .02)]
    for k, y, _ in prof:
        for i in range(n): a = i / n * 2 * np.pi; d = np.array([np.sin(a), 0, np.cos(a)]); w = np.abs(q[:, 1] - .03) < .03; r = (q[w] @ d).max() + .012; V.append(cen + d * r * k + [0, y + (.026 * max(0, np.cos(a)) if y < .02 else 0) - (.022 * abs(np.sin(a)) if y < .02 else 0), 0])
    F = [[j * n + i, j * n + (i + 1) % n, (j + 1) * n + (i + 1) % n, (j + 1) * n + i] for j in range(len(prof) - 1) for i in range(n)]; V = np.array(V); p = Part('helmet', V, F, np.stack([V[:, 0] + V[:, 1], V[:, 2]], 1), None, None, kind=CLOTH, tex='own_canvas', detail=D_CANVAS, dscale=5., col=col, bone='head', frays=False); from kit import outward; c.parts.append(outward(p, cen[None]))
def armour(c, sort):
    """Plate carrier, shoulder and shin guards, pouches, helmet: scratched, one or two pieces missing."""
    import kit, wear as wr
    from kit import Skin, box, strap, frame, dome
    from heroes import lin, DARK
    sk = Skin(c); u, h, m = c.P[IDX['upper']], c.P[IDX['hips']], c.P[IDX['hips']] * [0, 0, 1]; riot = sort == 'riot'; hard = lin('20242b') if riot else lin('4c4a35'); K = dict(sk=sk, kind=RUBBER if riot else CLOTH, tex='own_leather' if riot else 'own_canvas', detail=D_LEATHER if riot else D_CANVAS)
    for z, wd in ((1, .30), (-1, .32)):
        s, d = sk.out(np.array([0, u[1] - .13, .5 * z]), np.array([0, u[1] - .13, u[2]]), .07); R = frame((0, .05 if z > 0 else .1, z)); c.parts.append(box(s + [0, 0, .020 * z], R, (wd, .34, .055), 'plate', .45, 13, .008, .003, 3, col=hard, **K))
        for k in range(3 if z > 0 else 0): c.parts.append(box(s + [(k - 1) * .092, -.115, .058], R, (.078, .13, .040), 'mag', .4, 7, .003, .002, 5 + k, col=np.array(hard) * .85, **K))
    for g_ in (-1, 1):
        p, _, _ = strap(sk, [(.10 * g_, u[1] - .02, -.4), (.105 * g_, u[1] + .16, -.03), (.10 * g_, u[1] + .0, .4)], lambda q: np.array([q[0] * .6, min(q[1], u[1]), u[2]]), .055, .012, 24, tex=K['tex'], kind=K['kind'], detail=K['detail'], col=hard); c.parts.append(p); s_ = 'L' if g_ > 0 else 'R'
        if riot or g_ > 0:   # shoulder cap and shin guard
            a = c.P[IDX['arm' + s_]]; e = c.P[IDX['fore' + s_]]; q = a + (e - a) * .28; out_ = np.array([g_, .55, 0.]); s, d = sk.out(q + out_ * .3, q, .05); c.parts.append(box(s + d * .012, frame(out_, e - a), (.135, .17, .05), 'shoulder', .75, 11, .010, 0, 0, col=hard, bone='arm' + s_, **{**K, 'sk': None, 'kind': RUBBER, 'tex': 'own_leather', 'detail': D_LEATHER}))
            kn, an = c.P[IDX['shin' + s_]], c.P[IDX['foot' + s_]]
            for f_, L, zz in ((.0, .13, .026), (.42, .24, .018)): q = kn + (an - kn) * f_; s, d = sk.out(q + [0, 0, .3], q, .04); c.parts.append(box(s + d * zz * .5, frame((0, .0, 1.)), (.125, L, .045), 'guard', .7, 9, .008, 0, 0, col=np.array(hard) * 1.1, bone='shin' + s_, **{**K, 'sk': None, 'kind': RUBBER, 'tex': 'own_leather', 'detail': D_LEATHER}))
    wr.belt(c, Skin(c), h[1] + .07, .055, DARK)
    if not riot: helmet(c, lin('454732')); return
    c.wear('culturalibre_motorcycle_helmet', tex='own_leather', kind=RUBBER if riot else METAL, detail=D_LEATHER, dscale=4., col=lin('1a1e25') if riot else lin('454732'), frays=False, grow=.003, only=(lambda p, t: not (p[2] > c.P[IDX['eyeL']][2] - .03 and p[1] < c.P[IDX['eyeL']][1] + .055)) if riot else None); c.parts[-1].T = c.parts[-1].T * .5

GARDEN = ('gardener', 'watchman', 'botanist', 'visitor', 'courier', 'groundsman', 'mildew', 'puffball')
for _n in TOWN: LOOKS[_n] = (lambda n: lambda: town(n))(_n)
def _sap():
    import garden; return garden.sap_look()
LOOKS['sap'] = _sap
