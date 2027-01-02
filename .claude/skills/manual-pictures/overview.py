"""The window overview of manual section 2 (pic006): the main window shot with its nine areas outlined and numbered
in the margins, on a white canvas.

Usage: python overview.py <shot.png> <out.png>

The shot is the main window at 1000 x 940 px (the size of the manual's pictures). The areas are rectangles in pixels
of the shot, for the layout of 2027-01: check them against a Dump-Elements list of the shot when the layout changed.
Areas 1-4 are numbered in the left margin, 5-9 in the right one.
"""
import sys

from PIL import Image, ImageDraw, ImageFont

AREAS = {
    1: ((6, 38, 394, 71), (230, 30, 30)),      # playlist operations, additional windows
    2: ((6, 71, 394, 95), (30, 160, 30)),      # playlist title
    3: ((6, 887, 394, 936), (220, 180, 0)),    # list item operations (add bar)
    4: ((6, 95, 394, 887), (40, 70, 230)),     # playlist
    5: ((400, 38, 994, 104), (0, 170, 200)),   # playlist clock, clipped physical channels
    6: ((400, 104, 994, 204), (200, 0, 200)),  # "Now" and "Next"
    7: ((400, 204, 994, 277), (0, 120, 60)),   # playback buttons, relative volume
    8: ((400, 277, 994, 818), (240, 80, 130)), # action editor
    9: ((400, 820, 994, 936), (150, 90, 0)),   # message list
}
# Where the number circle sits when the middle of the area is not a good place (y in the shot)
LABEL_Y = {1: 30, 2: 100, 4: 480}

win = Image.open(sys.argv[1]).convert('RGB')
M, T = 90, 10
W, H = win.width + 2 * M, win.height + 2 * T
can = Image.new('RGB', (W, H), (255, 255, 255))
can.paste(win, (M, T))
d = ImageDraw.Draw(can)
font = ImageFont.truetype('C:/Windows/Fonts/arialbd.ttf', 44)
for n, ((x1, y1, x2, y2), col) in AREAS.items():
    d.rectangle((M + x1 + 1, T + y1 + 1, M + x2 - 1, T + y2 - 1), outline=col, width=4)
    left = x1 < 300
    cy = T + LABEL_Y.get(n, (y1 + y2) // 2)
    lx = M // 2 if left else W - M // 2
    tx = M + x1 + 3 if left else M + x2 - 3
    ty = T + (y1 + y2) // 2
    d.line((lx + (22 if left else -22), cy, tx, ty), fill=col, width=3)
    d.ellipse((lx - 30, cy - 30, lx + 30, cy + 30), fill=(255, 255, 255), outline=col, width=4)
    tw = d.textlength(str(n), font=font)
    d.text((lx - tw / 2, cy - 26), str(n), fill=col, font=font)
can.save(sys.argv[2], optimize=True)
print(can.size)
