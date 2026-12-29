#!/usr/bin/env python3
"""Draws the signs of Les Serres (invented names): Assets/ZB/Art/World/Gen/enseignes_serres_*.png. Run with Tools/.venv/bin/python."""
import os
SRC = open(os.path.join(os.path.dirname(os.path.abspath(__file__)), 'gentex.py')).read(); exec(SRC.split('# ----------------------------------------------------------------')[0])
R = np.random.RandomState(31); SIGNS = ['GRANDE SERRE', 'ORANGERIE', 'CHAUFFERIE', 'POMPES', 'LOGE DU GARDIEN', 'LES SERRES', 'JARDIN MUNICIPAL', 'GRAINETERIE', 'PÉPINIÈRE', 'NE PAS NOURRIR', 'PELOUSE INTERDITE', 'SEMIS', 'COMPOST', 'SORTIE', 'BOUTURES', 'LABYRINTHE']
W, H = 1024, 1024; cw, ch = W // 2, H // 8; im = Image.new('RGB', (W, H)); ST = [((30, 52, 40), (224, 214, 176), 'Didot'), ((212, 206, 188), (38, 56, 42), 'Copperplate'), ((26, 26, 28), (214, 190, 120), 'Rockwell'), ((150, 40, 32), (240, 232, 214), 'Futura')]
for i, n in enumerate(SIGNS):
    bg, fg, fo = ST[[0, 1, 2, 2, 1, 0, 1, 0, 1, 3, 3, 1, 2, 0, 1, 0][i]]; c = Image.new('RGB', (cw * 2, ch * 2), bg); d = ImageDraw.Draw(c); d.rectangle([12, 12, cw * 2 - 12, ch * 2 - 12], outline=fg, width=5); text(d, (56, 50, cw * 2 - 56, ch * 2 - 50), n, fo, fg); im.paste(age(c, .85, i + 300, True).resize((cw, ch), Image.LANCZOS), ((i % 2) * cw, (i // 2) * ch))
im.save(OUT + 'enseignes_serres_d.png'); mask('enseignes_serres', (512, 512), .5); print('drawn')
