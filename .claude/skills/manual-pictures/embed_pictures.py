"""Replace and insert pictures in the manual (LocalHelp.rtf), each with a new PNG and a new WMF fallback.

Usage: python embed_pictures.py <table.json> [--rtf <file.rtf>] [--write]
Without --write it is a dry run: it prints what it would do and the new size. With --write the old file is kept as
<file.rtf>.bak (ignored by git).

Numbering as extract_pictures.py (extract the current file first; numbers shift after an insert).
A replaced inline picture gets the PNG in its \\shppict and an 8 bit WMF fallback in the \\nonshppict after it; a
replaced floating picture (shape) gets the PNG in its pib, the WMF in its \\shprslt, and its box fitted.
An inserted picture copies the headers of the template picture (an inline one) and gets a \\shplid of its own.
PNGs over 8 KB are quantized to 256 colours (a third of the size, no visible loss on screenshots).

The table (JSON; a backslash of RTF is written \\\\ in it):
{
  "crops": "C:/Temp/next-player/<task>/round<N>/crops",
  "replace": { "pic006": ["overview", 9000], "pic130": ["channel", null] },
  "insert": [ ["stop_kind", 360, "PLACEHOLDERWORD", "replace", "", " "],
              ["voice_tab", 9000, "text just before the picture.", "after", "\\\\line ", ""] ],
  "insert_size_like": { "crop of an insert with width null": "name of a replaced picture of the same height" },
  "template": "pic008"
}
replace: picture name -> [crop file name without .png, displayed width in twips or null = the old displayed width].
insert: [crop, width in twips, anchor text (must occur once), where = after | before | replace, RTF before the
picture, RTF after it]. Displayed size = width in twips; 567 twips per cm; height from the crop's aspect.
"""
import hashlib
import io
import json
import os
import re
import struct
import sys

from PIL import Image

args = sys.argv[1:]
WRITE = '--write' in args
if WRITE:
    args.remove('--write')
RTF = os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '..', '..', 'NextPlayer', 'Resources', 'LocalHelp.rtf')
if '--rtf' in args:
    i = args.index('--rtf')
    RTF = args[i + 1]
    del args[i:i + 2]
RTF = os.path.abspath(RTF)
table = json.load(open(args[0], encoding='utf-8'))
CROPS = table['crops']
REPLACE = table.get('replace', {})
INSERT = table.get('insert', [])
INSERT_SIZE_LIKE = table.get('insert_size_like', {})
TEMPLATE = table.get('template', 'pic008')

data = open(RTF, 'rb').read().decode('latin-1')
NL = '\r\n'


def crop_path(crop):
    return os.path.join(CROPS, crop + '.png')


def group_end(pos):
    depth, i = 0, pos
    while True:
        c = data[i]
        if c == '\\':
            i += 2
            continue
        if c == '{':
            depth += 1
        elif c == '}':
            depth -= 1
            if depth == 0:
                return i + 1
        i += 1


def hex_start(grp):
    m = re.search(r'[\s}]([0-9a-f]{64,}[0-9a-f\s]*)\}$', grp)
    return m.start(1)


groups, n = {}, 0
order = []
for m in re.finditer(r'\{\\pict', data):
    s = m.start()
    e = group_end(s)
    if data[max(0, s - 40):s].rstrip().endswith('{\\nonshppict'):
        order.append(('fallback', s, e))
        continue
    n += 1
    name = 'pic%03d' % n
    if '\\sn pib' in data[max(0, s - 200):s]:
        kind = 'shape'
    elif '\\shprslt' in data[max(0, s - 300):s]:
        kind = 'shprslt'
    else:
        kind = 'inline'
    groups[name] = (kind, s, e)
    order.append((name, s, e))


def word(grp, w):
    m = re.search(r'\\' + w + r'(-?\d+)', grp)
    return int(m.group(1)) if m else None


def old_display(name):
    kind, s, e = groups[name]
    g = data[s:e]
    return (word(g, 'picwgoal') * (word(g, 'picscalex') or 100) / 100.0,
            word(g, 'pichgoal') * (word(g, 'picscaley') or 100) / 100.0)


def hexlines(b):
    h = b.hex()
    return NL.join(h[i:i + 128] for i in range(0, len(h), 128))


def make_wmf(img):
    # An 8 bit DIBSTRETCHBLT metafile of at most 300 px, as Word writes the fallback
    im = img.convert('RGB')
    if max(im.size) > 300:
        f = 300.0 / max(im.size)
        im = im.resize((max(1, int(im.width * f)), max(1, int(im.height * f))), Image.LANCZOS)
    q = im.quantize(256)
    pal = q.getpalette()[:768]
    pal += [0] * (768 - len(pal))
    w, h = q.size
    row = (w + 3) // 4 * 4
    px = q.tobytes()
    bits = b''.join(px[y * w:(y + 1) * w] + b'\0' * (row - w) for y in range(h - 1, -1, -1))
    bih = struct.pack('<IiiHHIIiiII', 40, w, h, 1, 8, 0, len(bits), 0, 0, 256, 0)
    rgbq = b''.join(bytes((pal[i * 3 + 2], pal[i * 3 + 1], pal[i * 3], 0)) for i in range(256))
    dib = bih + rgbq + bits
    params = struct.pack('<IHhhhhhhhh', 0x00CC0020, 0, h, w, 0, 0, h, w, 0, 0)
    body = params + dib
    sd = struct.pack('<IH', (6 + len(body)) // 2, 0x0F43) + body
    recs = (struct.pack('<IHH', 4, 0x0103, 8) + struct.pack('<IHhh', 5, 0x020B, 0, 0) +
            struct.pack('<IHhh', 5, 0x020C, h, w) + sd + struct.pack('<IH', 3, 0))
    total = (18 + len(recs)) // 2
    header = struct.pack('<HHHIHIH', 1, 9, 0x0300, total, 0, len(sd) // 2, 0)
    return header + recs


def sized(crop, width):
    img = Image.open(crop_path(crop))
    gw = int(round(width))
    gh = int(round(width * img.height / img.width))
    return img, gw, gh


def png_bytes(crop):
    raw = open(crop_path(crop), 'rb').read()
    if len(raw) < 8000:
        return raw
    q = Image.open(crop_path(crop)).convert('RGB').quantize(256, method=Image.Quantize.MEDIANCUT,
                                                            dither=Image.Dither.NONE)
    b = io.BytesIO()
    q.save(b, 'PNG', optimize=True)
    return b.getvalue() if len(b.getvalue()) < len(raw) else raw


def new_header(old_header, gw, gh, uid, png):
    hdr = old_header
    hdr = re.sub(r'\\picscalex\d+', r'\\picscalex100', hdr)
    hdr = re.sub(r'\\picscaley\d+', r'\\picscaley100', hdr)
    hdr = re.sub(r'\\piccrop([lrtb])-?\d+', r'\\piccrop\g<1>0', hdr)
    hdr = re.sub(r'\\picw\d+', r'\\picw%d' % round(gw * 2540 / 1440), hdr)
    hdr = re.sub(r'\\pich\d+', r'\\pich%d' % round(gh * 2540 / 1440), hdr)
    hdr = re.sub(r'\\picwgoal\d+', r'\\picwgoal%d' % gw, hdr)
    hdr = re.sub(r'\\pichgoal\d+', r'\\pichgoal%d' % gh, hdr)
    tag = struct.unpack('>i', bytes.fromhex(uid[:8]))[0]
    hdr = re.sub(r'\\bliptag-?\d+', r'\\bliptag%d' % tag, hdr)
    hdr = re.sub(r'\{\\\*\\blipuid [0-9a-f]+\}', r'{\\*\\blipuid %s}' % uid, hdr)
    if png:
        hdr = hdr.replace('\\jpegblip', '\\pngblip')
    return hdr.rstrip()


def pict_text(old_grp, gw, gh, uid, payload, png):
    hdr = old_grp[:hex_start(old_grp)]
    return new_header(hdr, gw, gh, uid, png) + NL + hexlines(payload) + '}'


edits = []  # (start, end, text)
new_sizes = {}
names = [o[0] for o in order]
for name, (crop, width) in REPLACE.items():
    kind, s, e = groups[name]
    ow, oh = old_display(name)
    img, gw, gh = sized(crop, width or ow)
    new_sizes[name] = (gw, gh)
    png = png_bytes(crop)
    uid = hashlib.md5(png).hexdigest()
    edits.append((s, e, pict_text(data[s:e], gw, gh, uid, png, True)))
    # The fallback is the next group in document order
    fb_name, fs, fe = order[names.index(name) + 1]
    if kind == 'inline':
        assert fb_name == 'fallback', (name, fb_name)
    elif kind == 'shape':
        assert groups.get(fb_name, ('',))[0] == 'shprslt', (name, fb_name)
        shp = data.rfind('{\\shp{', 0, s)
        if shp < 0:
            shp = data.rfind('{\\shp', 0, s)
        inst = re.compile(r'\\shpleft(-?\d+)\\shptop(-?\d+)\\shpright(-?\d+)\\shpbottom(-?\d+)')
        m = inst.search(data, shp, s)
        left, top = int(m.group(1)), int(m.group(2))
        edits.append((m.start(), m.end(),
                      '\\shpleft%d\\shptop%d\\shpright%d\\shpbottom%d' % (left, top, left + gw, top + gh)))
    else:
        raise SystemExit('cannot replace %s: it is a %s; replace its shape picture' % (name, kind))
    edits.append((fs, fe, pict_text(data[fs:fe], gw, gh, uid, make_wmf(img), False)))
    print('%s <- %s: %s, old %.0fx%.0f, new %dx%d twips (%dx%d px)' % (name, crop, kind, ow, oh, gw, gh,
                                                                        img.width, img.height))

if INSERT:
    t_kind, ts, te = groups[TEMPLATE]
    assert t_kind == 'inline', ('the template must be an inline picture', TEMPLATE, t_kind)
    t_png = data[ts:te]
    _, tfs, tfe = order[names.index(TEMPLATE) + 1]
    t_wmf = data[tfs:tfe]
    shplid = max(int(x) for x in re.findall(r'\\shplid(\d+)', data))
    for crop, width, anchor, where, before, after in INSERT:
        cnt = data.count(anchor)
        assert cnt == 1, ('the anchor must occur once', anchor, cnt)
        pos = data.index(anchor) + (len(anchor) if where == 'after' else 0)
        end = pos + len(anchor) if where == 'replace' else pos
        if width is None:
            like = new_sizes[INSERT_SIZE_LIKE[crop]]
            img0 = Image.open(crop_path(crop))
            width = like[1] * img0.width / img0.height
        img, gw, gh = sized(crop, width)
        png = png_bytes(crop)
        uid = hashlib.md5(png).hexdigest()
        shplid += 1
        p1 = pict_text(re.sub(r'\\shplid\d+', r'\\shplid%d' % shplid, t_png), gw, gh, uid, png, True)
        p2 = pict_text(t_wmf, gw, gh, uid, make_wmf(img), False)
        text = before + '{\\*\\shppict' + p1 + '}{\\nonshppict' + p2 + '}' + after
        edits.append((pos, end, text))
        print('insert %s %s "%s": %dx%d twips (%dx%d px)' % (crop, where, anchor[-40:], gw, gh, img.width,
                                                             img.height))

edits.sort(key=lambda x: x[0])
for a, b in zip(edits, edits[1:]):
    assert a[1] <= b[0], ('overlap', a[:2], b[:2])
out = data
for s, e, t in sorted(edits, key=lambda x: -x[0]):
    out = out[:s] + t + out[e:]
assert '\n' not in out.replace('\r\n', ''), 'a bare LF would be written'
print('size %d -> %d' % (len(data), len(out)))
if WRITE:
    open(RTF + '.bak', 'wb').write(data.encode('latin-1'))
    open(RTF, 'wb').write(out.encode('latin-1'))
    print('written', RTF)
else:
    print('dry run: add --write to write')
