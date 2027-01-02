"""Contact sheets of pictures, to look at many at once: python contact.py <dir> <out-prefix> [names...]

Without names it takes every pic*.png of <dir> (an extraction). Writes <out-prefix>1.png, 2.png, ... (1600 x 1400
px each); icons under 80 px are doubled, large pictures scaled down, each labelled with its name and pixel size.
"""
import glob
import os
import sys

from PIL import Image, ImageDraw

d, prefix = sys.argv[1], sys.argv[2]
names = sys.argv[3:]
files = [os.path.join(d, n + '.png') for n in names] if names else sorted(glob.glob(os.path.join(d, 'pic*.png')))
W, PAGE_H, MAXW = 1600, 1400, 380
cells = []
for f in files:
    im = Image.open(f).convert('RGBA')
    w, h = im.size
    s = 2 if w < 80 and h < 80 else 1
    if w * s > MAXW:
        s = MAXW / w
    if h * s > 300:
        s = 300 / h
    im = im.resize((max(1, int(w * s)), max(1, int(h * s))), Image.NEAREST if s >= 1 else Image.LANCZOS)
    cells.append((os.path.basename(f)[:-4] + ' %dx%d' % (w, h), im))

pages = []


def new_page():
    p = Image.new('RGB', (W, PAGE_H), (200, 200, 200))
    pages.append(p)
    return p


page, x, y, rowh = new_page(), 0, 0, 0
for label, im in cells:
    cw = max(im.width, 120) + 10
    if x + cw > W:
        x, y, rowh = 0, y + rowh + 18, 0
    if y + im.height + 18 > PAGE_H:
        page, x, y, rowh = new_page(), 0, 0, 0
    dr = ImageDraw.Draw(page)
    dr.text((x + 2, y), label, fill=(0, 0, 160))
    bg = Image.new('RGBA', im.size, (255, 255, 255, 255))
    bg.alpha_composite(im)
    page.paste(bg.convert('RGB'), (x, y + 14))
    x += cw
    rowh = max(rowh, im.height)
for i, p in enumerate(pages):
    p.save('%s%d.png' % (prefix, i + 1))
print(len(pages), 'sheets')
