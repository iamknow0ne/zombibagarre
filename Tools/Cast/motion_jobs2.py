# Second round, after looking at the first: arms that hang, real lunges, wider swings.
import json, os
J = [
 ('zx_tired', 8, 'A person walks forward very slowly, exhausted, arms hanging loosely, head down, shoulders slumped'),
 ('zx_limp', 8, 'A person walks forward with a heavy limp, dragging the right foot, arms hanging at the sides'),
 ('zx_thigh', 8, 'An injured person limps forward holding their thigh with one hand, bent over'),
 ('zx_sleep', 8, 'A sleepwalker walks forward slowly with the head tilted back and arms hanging'),
 ('zx_swing', 8, 'A person walks forward lurching heavily from side to side, arms swinging loosely like dead weight'),
 ('zx_hunch', 8, 'A hunchback walks forward with one shoulder low, dragging one foot'),
 ('zx_arm', 8, 'A person staggers forward with one arm stretched out in front, the other arm hanging'),
 ('zx_angry', 6, 'An angry person strides forward aggressively, leaning forward, fists low'),
 ('zy_loose', 5, 'A person runs forward fast, leaning far forward, arms hanging loosely behind'),
 ('zy_stumble', 5, 'A person runs forward stumbling, almost falling, arms flailing for balance'),
 ('zy_chase', 5, 'A person chases someone at full speed, reaching forward with the right hand'),
 ('zq_lunge', 2.6, 'A person lunges forward with a big step, throwing both arms forward to tackle someone'),
 ('zq_over', 2.6, 'A person steps forward and swings the right arm overhead in a wild downward slap'),
 ('zq_left', 2.6, 'A person steps forward and swings the left arm in a wide wild hook'),
 ('zq_bite', 2.6, 'A person throws themselves forward, bends far over and shakes the upper body violently from side to side'),
 ('zq_two', 2.6, 'A person raises both arms and slams them down in front while stepping forward'),
 ('zq_jump', 3, 'A person jumps forward high through the air with both arms reaching out and lands in a crouch'),
 ('zq_spit', 3, 'A person leans the head and chest far back, then whips forward and spits'),
 ('zq_stomp', 3, 'A person lifts one knee high and stomps the ground hard'),
 ('hx_roll', 2.4, 'A person dives forward into a quick shoulder roll and comes back up running'),
 ('hx_rollr', 2.4, 'A person dives to the right, rolls and gets back up'),
 ('hx_melee', 6, 'A swordsman stands in a ready guard stance holding a sword with both hands, breathing'),
 ('hx_death', 4, 'A person is hit hard, staggers backwards and collapses on the ground'),
]
out = [dict(name=n, sec=s, prompt=p, n=4, seed=11, steps=50) for n, s, p in J]
json.dump(out, open(os.path.dirname(os.path.abspath(__file__)) + '/../dl/kimodo/jobs2.json', 'w'), indent=1); print(len(out))
