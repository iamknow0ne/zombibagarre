# VOITURE DE PATROUILLE: the saloon in the white and blue of a police that does not exist, with a light bar, a searchlight and two aerials.
from common import *
import saloon, subprocess

def picture(name, code):
    p = kit.STAMPS + name + '.png'; os.makedirs(kit.STAMPS, exist_ok=True); subprocess.check_call([ROOT + '/Tools/.venv/bin/python', '-c', 'from PIL import Image, ImageDraw, ImageFont\nF="/System/Library/Fonts/Supplemental/DIN Condensed Bold.ttf"\n%s\nim.save(%r)' % (code, p)]); return p
BAND = '''im=Image.new("L",(2048,128),0); d=ImageDraw.Draw(im); d.rectangle((0,22,2048,106),fill=255); d.rectangle((0,4,2048,12),fill=255); d.rectangle((0,116,2048,124),fill=255)
[d.polygon([(x,22),(x+26,22),(x+2,106),(x-24,106)],fill=0) for x in (300,344,388,1640,1684,1728)]; f=ImageFont.truetype(F,92); w=d.textlength("PATROUILLE",font=f); d.text(((2048-w)/2-20,64),"PATROUILLE",font=f,fill=0,anchor="lm")'''
WORD = '''im=Image.new("L",(1024,192),0); d=ImageDraw.Draw(im); f=ImageFont.truetype(F,170); d.text((512,104),"SECTEUR 4",font=f,fill=255,anchor="mm")'''
NUMBER = '''im=Image.new("L",(256,256),0); d=ImageDraw.Draw(im); f=ImageFont.truetype(F,230); d.text((128,140),"27",font=f,fill=255,anchor="mm")'''

def build():
    band, word, number = picture('pat_band', BAND), picture('pat_word', WORD), picture('pat_no', NUMBER); blue = (.020, .050, .17)
    paint.marks['white'] = [paint.print_on(-2.26, .628, 2.14, .772, band, s, blue, 'x') for s in (1, -1)] + [paint.print_on(.18, .300, .62, .450, word, s, blue, 'x') for s in (1, -1)] + [paint.print_on(.72, .790, .86, .90, number, s, blue, 'x') for s in (1, -1)]
    info = saloon.build('white')
    # the bar: a low aluminium foot, two blue domes, a loudspeaker between them
    y = 1.412; into('shell'); use('plastic'); box(0, y + .022, -.10, 1.18, .030, .20, .010); [box(k * .47, y - .004, -.10, .10, .050, .12, .010) for k in (-1, 1)]; box(0, y + .075, -.10, .30, .085, .17, .020); use('steel'); [box(0, y + .058 + i * .012, -.012, .24, .005, .012, .002) for i in range(4)]
    into('beacon'); use('beacon')
    for k in (-1, 1): loft([(-.185, y + .034, .195, .010, 4, 0, k * .365), (-.165, y + .075, .200, .048, 4.5, 0, k * .365), (-.10, y + .080, .205, .056, 4.5, 0, k * .365), (-.035, y + .075, .200, .048, 4.5, 0, k * .365), (-.015, y + .034, .195, .010, 4, 0, k * .365)], 20, 2)
    # a searchlight at the driver's pillar, two aerials on the boot
    into('shell'); use('plastic'); tube([(-.800, .93, .82), (-.835, .985, .84), (-.845, 1.035, .86)], .010, 7); lathe([(.80, .012), (.82, .050), (.875, .064), (.895, .066), (.896, .058)], (-.850, 1.05, 0), 'z', 18); use('reflect'); lathe([(.880, 0), (.882, .058)], (-.850, 1.05, 0), 'z', 18)
    use('plastic'); [rod(.93, .955, .018, (k * .52, 0, -1.80), 'y', n=10) for k in (-1, 1)]; [tube([(k * .52, .94, -1.80), (k * .53, 1.45, -1.90), (k * .54, 1.90, -2.06)], .0024, 5) for k in (-1, 1)]
    return dict(info, name='patrol')
