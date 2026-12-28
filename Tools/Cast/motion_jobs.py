# Writes the list of performances asked of Kimodo (text to motion, runs on this Mac). Then:
#   cd Tools/dl/kimodo && T/bin/python gen.py jobs.json out/
import json, os
Z = 'A person moves like a zombie, '
J = [
 # infected: walks. 8 s so a clean loop can be cut out
 ('zw_drag_l', 8, 'A zombie walks forward slowly dragging its stiff left leg behind, head tilted, arms hanging limp'),
 ('zw_drag_r', 8, 'A zombie limps forward heavily on an injured right leg, leaning to one side, one arm dangling'),
 ('zw_shuffle', 8, 'A zombie shuffles forward with short dragging steps, hunched over, head hanging low'),
 ('zw_reach', 8, 'A zombie staggers forward with both arms reaching out in front of it'),
 ('zw_sway', 8, 'A zombie lurches forward, swaying drunkenly from side to side, off balance'),
 ('zw_twist', 8, 'A zombie walks forward with a twisted spine, one shoulder raised, arms bent and twitching'),
 ('zw_drunk', 8, 'A very drunk person staggers forward, stumbling, almost falling at every step'),
 ('zw_stiff', 8, 'A person walks forward very stiffly with straight knees and a rigid back, arms hanging'),
 ('zw_fast', 6, 'A zombie walks forward quickly and aggressively, leaning forward, arms half raised'),
 ('zw_old', 8, 'A hunched injured person holding their belly walks forward slowly in pain'),
 # runners
 ('zr_sprint', 5, 'A person sprints forward wildly like a rabid animal, leaning far forward, arms flailing'),
 ('zr_arms', 5, 'A zombie runs forward fast with both arms stretched out to grab someone'),
 ('zr_limp', 5, 'A person runs forward with a limp, uneven and frantic, arms swinging loosely'),
 ('zr_hunch', 5, 'A person runs forward hunched low to the ground like a beast'),
 # heavy ones
 ('zb_walk', 7, 'A huge heavy giant walks forward slowly with wide heavy stomping steps, shoulders rolling'),
 ('zb_run', 5, 'A heavy giant charges forward like a bull, leaning forward with the shoulder leading'),
 ('zb_smash', 4, 'A giant raises both fists above the head and smashes them down on the ground'),
 ('zb_swipe', 3, 'A giant swings its right arm in a wide powerful horizontal swipe'),
 ('zb_roar', 4, 'A person leans forward and roars furiously with arms spread wide and chest out'),
 ('zb_leap', 4, 'A person crouches and then leaps forward, landing heavily on both feet'),
 # idles
 ('zi_sway', 8, 'A zombie stands in place swaying slowly, head lolling, arms hanging'),
 ('zi_twitch', 8, 'A person stands hunched in place, twitching and jerking the head and shoulders'),
 ('zi_look', 8, 'A zombie stands and slowly looks around, turning the head and the upper body'),
 # attacks
 ('za_grab', 3, 'A zombie lunges forward and grabs at someone with both hands, biting'),
 ('za_claw', 3, 'A person lunges forward and claws violently with the right hand from above'),
 ('za_claw2', 3, 'A zombie swings both arms wildly one after the other, clawing at someone in front'),
 ('za_leap', 3, 'A person sprints and dives forward through the air to tackle someone'),
 ('za_scream', 3, 'A person throws the head back, screams, then leans forward aggressively'),
 ('za_vomit', 4, 'A person leans back, then bends forward and vomits violently forward, arms back'),
 ('za_burst', 4, 'A person clutches the chest and convulses violently, bending backwards'),
 # reactions
 ('zh_front', 2.5, 'A person is hit hard in the chest and staggers back two steps'),
 ('zh_left', 2.5, 'A person is hit in the left shoulder, the body twists to the left and stumbles'),
 ('zh_right', 2.5, 'A person is hit in the right shoulder, the body twists to the right and stumbles'),
 ('zh_head', 2.5, 'A person is punched in the face, the head snaps back, and stumbles'),
 ('zh_leg', 3, 'A person is shot in the leg, the knee buckles and they stumble forward and recover'),
 ('zd_back', 4, 'A person is shot in the chest and falls backwards onto the ground, dead'),
 ('zd_front', 4, 'A person collapses, falls to the knees and then face down on the ground, dead'),
 ('zd_spin', 4, 'A person is shot, spins around and falls to the ground, dead'),
 ('zd_run', 4, 'A person running forward trips, falls hard on the ground and lies still'),
 ('zd_slump', 4, 'A person suddenly goes limp and drops to the ground like a puppet'),
 ('z_rise_f', 6, 'A person lying face down on the ground slowly pushes up and stands up like a zombie'),
 ('z_rise_b', 6, 'A person lying on their back sits up and gets to their feet awkwardly'),
 ('z_crawl', 8, 'A person lying face down drags themselves forward on the ground with the arms only, legs limp'),
 ('z_crawl2', 8, 'A wounded person crawls forward on the elbows, belly on the ground'),
 # survivors: empty upper bodies are replaced by the hold, so legs and weight matter
 ('h_idle_rifle', 8, 'A soldier stands alert holding a rifle low across the chest, breathing, looking around'),
 ('h_aim_rifle', 6, 'A soldier stands in a combat stance aiming a rifle forward at shoulder height'),
 ('h_aim_pistol', 6, 'A police officer stands aiming a pistol forward with both hands'),
 ('h_run_rifle', 5, 'A soldier runs forward holding a rifle across the chest with both hands'),
 ('h_roll', 3, 'A person performs a fast forward combat roll and gets back on their feet'),
 ('h_dive', 3, 'A person dives sideways, rolls over the shoulder and gets up into a crouch'),
 ('h_dash', 2.5, 'A fighter makes a quick low sidestep dash and stops in a ready stance'),
 ('h_throw', 3, 'A person throws a grenade overhand forward with the right hand'),
 ('h_kick', 2.5, 'A person performs a strong front push kick'),
 ('h_reload', 4, 'A soldier reloads a rifle, taking a magazine from the belt with the left hand'),
 ('h_pick', 3, 'A person bends down quickly to pick something up from the ground and stands up'),
 ('h_hit', 2.5, 'A person is hit from the front and staggers but keeps their guard up'),
 ('h_death', 5, 'A wounded person drops to their knees, holds their belly, and falls on their side'),
 ('h_death2', 5, 'A person is knocked down, falls on their back and stops moving'),
]
# three-hit chains: each a single performance so the blows flow into each other
M = {
 'katana': 'a samurai with a katana held in both hands performs a fast three hit combo: a diagonal downward slash, a rising slash, and a powerful horizontal slash with a step forward',
 'katana_b': 'a swordsman strikes three times with a katana: a right to left cut, a left to right cut, then a heavy overhead cut',
 'twin': 'a fighter with a short sword in each hand performs a fast three hit combo, slashing with the right, then the left, then both together',
 'axe': 'a person swings a fire axe with both hands three times: a diagonal chop from the right, a horizontal swing from the left, and a big overhead chop',
 'spear': 'a warrior with a spear held in both hands thrusts forward twice and then sweeps it in a wide horizontal arc',
 'hammer': 'a strong person swings a heavy sledgehammer with both hands: a wide swing from the right, a wide swing from the left, then slams it down from overhead',
}
for k, p in M.items():
    J.append(('m_' + k, 4.5 if k != 'hammer' else 5.5, 'A person: ' + p))
one = {
 'katana1': 'A swordsman performs a fast powerful diagonal downward katana slash from the right shoulder with both hands and a forward step',
 'katana2': 'A swordsman performs a fast rising katana slash from low left to high right with both hands',
 'katana3': 'A swordsman performs a powerful spinning horizontal katana slash with a deep lunge',
 'twin1': 'A fighter slashes diagonally down with a short sword in the right hand while stepping forward, left sword held back',
 'twin2': 'A fighter slashes across with a short sword in the left hand while stepping forward',
 'twin3': 'A fighter jumps forward and slashes down with a sword in each hand at the same time',
 'axe1': 'A person chops diagonally with a two handed axe from the right shoulder with a step forward',
 'axe2': 'A person swings a two handed axe horizontally from left to right with force',
 'axe3': 'A person raises a two handed axe high overhead and chops straight down with full force',
 'spear1': 'A warrior lunges forward and thrusts a long spear with both hands',
 'spear2': 'A warrior thrusts a spear forward again, stepping with the other foot',
 'spear3': 'A warrior spins and sweeps a long spear in a wide horizontal arc with both hands',
 'hammer1': 'A strong person swings a heavy two handed sledgehammer from right to left at waist height',
 'hammer2': 'A strong person swings a heavy two handed sledgehammer from left to right, turning the hips',
 'hammer3': 'A strong person lifts a heavy sledgehammer overhead and slams it into the ground, bending the knees',
}
for k, p in one.items(): J.append(('s_' + k, 2.6 if 'hammer' not in k else 3.2, p))
out = [dict(name=n, sec=s, prompt=p, n=4, seed=7, steps=50) for n, s, p in J]
d = os.path.join(os.path.dirname(os.path.abspath(__file__)), '../dl/kimodo'); os.makedirs(d, exist_ok=True)
json.dump(out, open(d + '/jobs.json', 'w'), indent=1); print(len(out))
