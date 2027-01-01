#!/usr/bin/env python3
"""Gera o desenho do prato de alface que aparece no pedido: a tigela das sopas com alface dentro.

A alface é o IconLettuce do Undercooked (Assets/Art/UI/UndercookedIcons1.png). A tigela é redesenhada
aqui com as mesmas cores.

Uso, na raiz do repositório (precisa de Pillow):  python3 scripts/alface/gerar_icone.py
"""
from PIL import Image, ImageDraw

SHEET = "Assets/Art/UI/UndercookedIcons1.png"
OUTPUT = "Assets/Art/Lettuce/SaladBowl.png"
RIM, BOWL, INSIDE = (188, 169, 122, 255), (230, 217, 191, 255), (205, 190, 158, 255)
SCALE = 4  # desenha maior e reduz, para as bordas ficarem lisas


def s(*values):
    return [v * SCALE for v in values]


lettuce = Image.open(SHEET).convert("RGBA").crop((40, 30, 470, 460))
# O desenho original fica sobre um círculo branco, que sai daqui.
white = Image.new("L", lettuce.size, 0)
white.putdata([0 if min(r, g, b) > 200 else a for r, g, b, a in lettuce.getdata()])
lettuce.putalpha(white)
image = Image.new("RGBA", (256 * SCALE, 256 * SCALE), (0, 0, 0, 0))
draw = ImageDraw.Draw(image)
draw.ellipse(s(26, 86, 230, 154), fill=INSIDE, outline=RIM, width=7 * SCALE)
for size, angle, left, top in ((118, 25, 28, 12), (124, -20, 96, 6)):
    leaf = lettuce.resize((size * SCALE, size * SCALE), Image.LANCZOS).rotate(angle, Image.BICUBIC, expand=True)
    image.alpha_composite(leaf, tuple(s(left, top)))

# A frente da tigela, por cima da alface: meia elipse embaixo, e a boca recortada em cima.
front = Image.new("RGBA", image.size, (0, 0, 0, 0))
draw = ImageDraw.Draw(front)
draw.pieslice(s(26, -10, 230, 244), 0, 180, fill=BOWL)
draw.arc(s(26, -10, 230, 244), 0, 180, fill=RIM, width=7 * SCALE)
draw.ellipse(s(26, 86, 230, 154), fill=(0, 0, 0, 0))
draw.arc(s(26, 86, 230, 154), 0, 180, fill=RIM, width=7 * SCALE)
image.alpha_composite(front)
image.resize((256, 256), Image.LANCZOS).save(OUTPUT)
