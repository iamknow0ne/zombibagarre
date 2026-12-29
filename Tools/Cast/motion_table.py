# name in the game, how to treat it, source (kimodo take:sample, or a .raw store clip), options
# walk = find a loop and take the travel out, idle = loop in place, cycle = already loops, act / hit = plays once (hit: finds the blow)
K = 'HumanM@'
D8 = [('F', 'Forward'), ('FR', 'ForwardRight'), ('R', 'Right'), ('BR', 'BackwardRight'), ('B', 'Backward'), ('BL', 'BackwardLeft'), ('L', 'Left'), ('FL', 'ForwardLeft')]
TABLE = []
def T(n, k, s, **o): TABLE.append((n, k, s, o))
# survivors: legs
for i, (a, b) in enumerate(D8): T('hwalk%d' % i, 'cycle', f'{K}Walk01_{b}.raw', rm=f'{K}Walk01_{b}_[RM].raw'); T('hrun%d' % i, 'cycle', f'{K}Run01_{b}.raw', rm=f'{K}Run01_{b}_[RM].raw')
T('hsprint', 'cycle', f'{K}Sprint01_Forward.raw', rm=f'{K}Sprint01_Forward_[RM].raw')
T('hidle', 'cycle', f'{K}Idle01.raw'); T('hready', 'cycle', f'{K}CombatIdle01.raw'); T('hturnL', 'act', f'{K}Turn01_Left.raw'); T('hturnR', 'act', f'{K}Turn01_Right.raw')
T('hguard', 'cycle', f'{K}CombatIdle2H01.raw')
# the infected: walks
W = ['zw_drag_l*0', 'zw_drag_r*0', 'zw_shuffle*0', 'zw_reach*0', 'zw_sway*0', 'zw_twist*0', 'zw_drunk*0', 'zw_drunk*1', 'zw_drag_l*1', 'zx_tired*0', 'zx_limp*0', 'zx_limp*1', 'zx_thigh*0', 'zx_sleep*0', 'zx_swing*0', 'zx_swing*1', 'zx_hunch*0', 'zx_hunch*1', 'zx_arm*0', 'zx_arm*1', 'zw_old*0', 'zw_sway*1']
for i, s in enumerate(W): T('zwalk%d' % i, 'walk', s, lo=1.4, hi=5)
for i, s in enumerate(['zw_fast*0', 'zx_angry*0', 'zw_fast*1', 'zx_angry*1']): T('zfast%d' % i, 'walk', s, lo=.8, hi=4, min=1.1)
for i, s in enumerate(['zr_sprint*0', 'zr_limp*0', 'zr_hunch*0', 'zr_sprint*1', 'zr_arms*0', 'zy_loose*0', 'zy_stumble*0', 'zy_chase*0', 'zy_chase*1', 'zr_limp*1']): T('zrun%d' % i, 'walk', s, lo=.5, hi=2.5, min=2.3)
for i, s in enumerate(['zb_walk*0', 'zb_walk*1']): T('bwalk%d' % i, 'walk', s, lo=1.2, hi=4, min=.5)
T('brun0', 'walk', 'zb_run*0', lo=.5, hi=2.5, min=2.2)
for i, s in enumerate(['z_crawl*0', 'z_crawl2*0', 'z_crawl*1']): T('zcrawl%d' % i, 'walk', s, lo=1.0, hi=5, min=.18)
for i, s in enumerate(['zi_sway*0', 'zi_twitch*0', 'zi_look*0', 'zi_sway*1', 'zi_twitch*1', 'zi_look*1']): T('zidle%d' % i, 'idle', s, lo=3)
# what they do
# at: when the blow lands, seconds after a, read off the stick figures by eye (motion_bake.py strip)
A = [('zq_lunge:0', .85, 2.35, .80), ('zq_over:0', .75, 1.9, .50), ('zq_lunge:1', .85, 2.3, .75), ('zq_left:0', .6, 1.85, .75), ('zq_bite:0', 0, 1.9, .60), ('zq_two:0', 1.4, 2.6, .83), ('za_claw:0', 0, 1.6, .52)]
for i, (s, a, b, h) in enumerate(A): T('zatk%d' % i, 'hit', s, a=a, b=b, square=1, at=h)
T('bsmash', 'hit', 'zb_smash:0', a=1.5, b=3.7, at=1.15); T('bswipe', 'hit', 'zb_swipe:0', a=0, b=2.4, at=1.25); T('broar', 'act', 'zb_roar:0', a=.4, b=3.6); T('bleap', 'act', 'zb_leap:0', a=1.2, b=3.4); T('bstomp', 'act', 'zq_stomp:0', a=.2, b=2.2)
T('zroar', 'act', 'za_scream:0', a=.4, b=2.6); T('zspit', 'act', 'za_vomit:1', a=.4, b=2.6); T('zvomit', 'act', 'za_vomit:0', a=.5, b=2.9); T('zburst', 'act', 'za_burst:0', a=.2, b=2.4); T('zleap', 'act', 'zq_jump:0', a=.35, b=2.1)
T('zrise0', 'act', 'z_rise_f:0', a=1.0, b=5.2); T('zrise1', 'act', 'z_rise_b:0', a=2.2, b=5.4)
for i, (s, a, b) in enumerate([('zh_front:0', .15, 1.6), ('zh_head:0', .15, 1.5), ('zh_left:0', .15, 1.5), ('zh_right:0', .15, 1.5), ('zh_leg:0', .45, 2.2)]): T('zhit%d' % i, 'act', s, a=a, b=b)
for i, (s, a, b) in enumerate([('zd_back:0', .5, 2.6), ('zd_front:0', .2, 2.2), ('zd_spin:0', .5, 2.6), ('zd_run:0', .4, 2.2), ('zd_slump:0', .3, 2.4)]): T('zdie%d' % i, 'act', s, a=a, b=b, travel=1)
# survivors: actions
T('hroll', 'act', 'hx_rollr:0', a=.3, b=2.05); T('hdive', 'act', 'h_roll:0'); T('hdash', 'act', 'h_dash:0'); T('hthrow', 'hit', 'h_throw:0', bones=('handR',)); T('hkick', 'act', 'h_kick:0'); T('hpick', 'act', 'h_pick:0')
T('hhit', 'act', 'h_hit:0', a=.1, b=1.4); T('hdie0', 'act', 'h_death:0', travel=1); T('hdie1', 'act', 'h_death2:0', travel=1)
C = dict(katana1=(.35, 1.55), katana2=(.40, 1.70), katana3=(.35, 1.60), twin1=(.35, 1.45), twin2=(.35, 1.45), twin3=(.35, 1.55), axe1=(1.05, 2.6), axe2=(.30, 1.60), axe3=(1.25, 2.6),
         spear1=(.50, 2.0), spear2=(.70, 2.1), spear3=(.25, 1.70), hammer1=(.45, 2.0), hammer2=(.45, 2.0), hammer3=(1.65, 3.2))
HIT = dict(katana1=.60, katana2=.55, katana3=.62, twin1=.60, twin2=.62, twin3=.60, axe1=1.32, axe2=.80, axe3=1.13, spear1=.48, spear2=.50, spear3=.95, hammer1=.78, hammer2=.78, hammer3=1.08)
for k, (a, b) in C.items(): T(k, 'hit', 's_hammer2:0' if k in ('hammer1', 'hammer2') else f's_{k}:0', a=a, b=b, at=HIT[k], mirror=k == 'hammer2')
