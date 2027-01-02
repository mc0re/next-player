"""Crop the shots by a table: python crops.py <table.txt> <shots dir> <crops dir>

Table lines: name shot x y w h (pixels of the shot; '#' starts a comment). Writes <crops dir>/<name>.png.
Take the coordinates from a Dump-Elements list of the shot (manual-lib.ps1).
"""
import os
import sys

from PIL import Image

table, shots, crops = sys.argv[1], sys.argv[2], sys.argv[3]
os.makedirs(crops, exist_ok=True)
cache = {}
for line in open(table, encoding='utf-8'):
    line = line.split('#')[0].strip()
    if not line:
        continue
    name, shot, x, y, w, h = line.split()
    x, y, w, h = int(x), int(y), int(w), int(h)
    if shot not in cache:
        cache[shot] = Image.open(os.path.join(shots, shot)).convert('RGB')
    cache[shot].crop((x, y, x + w, y + h)).save(os.path.join(crops, name + '.png'))
    print(name, w, h)
