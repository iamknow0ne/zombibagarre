#!/usr/bin/env python3
"""Fetches CC0 surfaces and props from Poly Haven and packs them the way HDRP wants them.
  Surfaces -> Assets/ZB/Art/World/Surf/<id>_d.jpg, _n.jpg, _m.png (R metal, G occlusion, B height, A smoothness)
  Props    -> Assets/ZB/Art/World/Props/<id>/...
Run with Tools/.venv/bin/python. Files that are already there are left alone."""
import concurrent.futures as cf, io, json, os, sys, urllib.request as u
import numpy as np
from PIL import Image
HERE = os.path.dirname(os.path.abspath(__file__))
OUT = os.path.join(HERE, '../../Assets/ZB/Art/World')
HEAD = {'User-Agent': 'zb-game'}
SURF = '''red_brick_03 rubble large_sandstone_blocks_01 medieval_blocks_05 rustic_stone_wall_02 clay_roof_tiles_02 roof_tiles_14
roof_slates_03 hessian_230 rusty_metal_02 corrugated_iron_02 rusty_painted_metal worn_mossy_plasterwall decrepit_wallpaper
concrete_debris winter_leaves leafy_grass brown_mud_leaves_01 box_profile_metal_sheet concrete_wall_008 patterned_cobblestone
asphalt_02 worn_asphalt cobblestone_floor_04 damaged_plaster gravel_floor_02 green_metal_rust worn_planks blue_metal_plate'''.split()
PROP = '''Barrel_01 Barrel_02 barrel_03 concrete_road_barrier_02 flood_lights portable_generator old_military_crate
wooden_military_crate propane_tank small_lpg_tank metal_jerrycan old_tyre wooden_crate_01 wooden_crate_02 plastic_crate_01
plastic_crate_03 cement_bag hand_truck modular_street_seating painted_wooden_bench plastic_monobloc_chair_01 round_wooden_table_01
shrub_03 nettle_plant weed_plant_02 grass_medium_01 dry_branches_medium_01 water_manhole_cover industrial_wall_lamp security_light
rusted_wheel_rim_01 old_military_compressor portable_searchlight wooden_ladder vintage_suitcase wheelchair_01 power_box_01
industrial_pastic_container television_02 metal_toolbox lion_head wooden_barrels_01 planter_box_03 dead_tree_trunk_02 medical_box
cardboard_box_01 concrete_road_barrier metal_trash_can modular_chainlink_fence trashbag planter_box_01 planter_box_02 utility_box_01
utility_box_02 rollershutter_door shrub_01 shrub_02 shrub_04 tree_small_02 plastic_crate_02 large_iron_gate gothic_statue
exterior_aircon_unit security_camera_01 potted_plant_01 potted_plant_02 standing_chalkboard_01 modular_metal_gutter
outdoor_table_chair_set_01 street_lamp_01 street_lamp_02 covered_car island_tree_02 grass_bermuda_01 root_cluster_01 stone_01'''.split()


def get(url, tries=4):
    for k in range(tries):
        try:
            return u.urlopen(u.Request(url, headers=HEAD), timeout=120).read()
        except Exception as e:
            err = e
    print('FAIL', url, err); return None


def info(i): return json.loads(get('https://api.polyhaven.com/files/' + i))
def grey(b, size=None):
    im = Image.open(io.BytesIO(b)); a = np.asarray(im).astype(np.float32)
    if a.ndim == 3: a = a[..., 0]
    if a.max() > 255: a = a / 257
    im = Image.fromarray(np.clip(a, 0, 255).astype(np.uint8))
    return im.resize(size, Image.LANCZOS) if size and im.size != size else im


def pack(arm, disp, path):
    """occlusion, roughness, metal in one picture -> HDRP's mask"""
    a = np.asarray(Image.open(io.BytesIO(arm)).convert('RGB')); h, w = a.shape[:2]
    if disp:
        d = np.asarray(grey(disp, (w, h))).astype(np.float32); lo, hi = np.percentile(d, (1, 99)); d = np.clip((d - lo) / max(hi - lo, 1) * 255, 0, 255)
    else: d = np.full((h, w), 128, np.float32)
    Image.fromarray(np.dstack([a[..., 2], a[..., 0], d.astype(np.uint8), 255 - a[..., 1]]).astype(np.uint8), 'RGBA').save(path, compress_level=3)


def surface(i):
    o = f'{OUT}/Surf/{i}'
    if os.path.exists(o + '_m.png'): return 0
    d = info(i); r = '2k'; os.makedirs(OUT + '/Surf', exist_ok=True)
    key = next(k for k in ('Diffuse', 'diff', 'col', 'col_1') if k in d)
    open(o + '_d.jpg', 'wb').write(get(d[key][r]['jpg']['url'])); open(o + '_n.jpg', 'wb').write(get(d['nor_gl'][r]['jpg']['url']))
    disp = d.get('Displacement'); pack(get(d['arm'][r]['jpg']['url']), get(disp[r]['jpg']['url']) if disp else None, o + '_m.png'); return 1


def prop(i):
    o = f'{OUT}/Props/{i}'
    if os.path.exists(o + '/done'): return 0
    d = info(i); q = d['fbx'].get('2k') or d['fbx']['1k']; q = q['fbx']; os.makedirs(o, exist_ok=True)
    open(f'{o}/{i}.fbx', 'wb').write(get(q['url'])); part = {}
    for n, v in q.get('include', {}).items():
        b = os.path.basename(n); s = os.path.splitext(b)[0]; bits = s.split('_'); tail = '_'.join(bits)
        for k in ('_diff_', '_nor_gl_', '_arm_', '_alpha_', '_rough_', '_metal_', '_ao_', '_disp_', '_nor_dx_', '_col_', '_opacity_', '_translucent_', '_emissive_', '_emission_', '_spec_'):
            if k in tail: base = tail.split(k)[0]; part.setdefault(base, {})[k.strip('_')] = v['url'].replace('/exr/', '/jpg/').replace('.exr', '.jpg'); break
    for base, m in part.items():
        f = f'{o}/{base}'; rgb = Image.open(io.BytesIO(get(m.get('diff') or m['col']))).convert('RGB') if 'diff' in m or 'col' in m else None
        if rgb is None: continue
        al = m.get('alpha') or m.get('opacity')
        if al: a = grey(get(al), rgb.size); rgb = rgb.convert('RGBA'); rgb.putalpha(a)
        rgb.save(f + '_d.png', compress_level=3)
        if 'nor_gl' in m: Image.open(io.BytesIO(get(m['nor_gl']))).convert('RGB').save(f + '_n.png', compress_level=3)
        if 'arm' in m: pack(get(m['arm']), None, f + '_m.png')
        elif 'rough' in m:
            r = np.asarray(grey(get(m['rough']))); me = np.asarray(grey(get(m['metal']), r.shape[::-1])) if 'metal' in m else 0 * r; ao = np.asarray(grey(get(m['ao']), r.shape[::-1])) if 'ao' in m else 0 * r + 255
            Image.fromarray(np.dstack([me, ao, 0 * r + 128, 255 - r]).astype(np.uint8), 'RGBA').save(f + '_m.png', compress_level=3)
        e = m.get('emissive') or m.get('emission')
        if e: open(f + '_e.jpg', 'wb').write(get(e))
    open(o + '/done', 'w').write(' '.join(part)); return 1


def safe(f):
    def g(i):
        try: return f(i)
        except Exception as e: print('SKIP', i, repr(e)[:120], flush=True); return 0
    return g


if __name__ == '__main__':
    with cf.ThreadPoolExecutor(8) as ex:
        a, b = ex.map(safe(surface), SURF), ex.map(safe(prop), PROP); print('surfaces', sum(a), 'props', sum(b), flush=True)
