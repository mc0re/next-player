"""Extract every picture of an RTF file to picNNN.png (or .wmf, .jpg) and write index.txt.

Usage: python extract_pictures.py <file.rtf> <outdir>

Numbering: every {\\pict group except one directly inside {\\nonshppict (the WMF fallback of an inline picture), in
document order. A floating picture's WMF result (\\shprslt) gets a number of its own. An inserted picture shifts the
numbers after it: extract again after every insert.
index.txt: name, line, kind (inline / shape / shprslt), format, pixels, goal size in twips, scale, bytes, the heading
above it and the text before and after it.
"""
import bisect
import os
import re
import struct
import sys

src, out = sys.argv[1], sys.argv[2]
os.makedirs(out, exist_ok=True)
data = open(src, 'rb').read().decode('latin-1')

CW = re.compile(r'\\([a-z]+)(-?\d+)? ?')


def plain(s, n=200):
    s = re.sub(r'\{\\\*\\[a-z]+[^{}]*\}', '', s)
    s = re.sub(r"\\'([0-9a-f]{2})", lambda m: bytes([int(m.group(1), 16)]).decode('cp1252'), s)
    s = re.sub(r'\\par\b', ' / ', s)
    s = re.sub(r'\\tab\b', ' ', s)
    s = re.sub(r'\\endash ?', '-', s)
    s = re.sub(r'\\rquote ?', "'", s)
    s = re.sub(r'[0-9a-f]{60,}', '', s)
    s = CW.sub('', s)
    s = s.replace('{', '').replace('}', '').replace('\r', '').replace('\n', '')
    s = re.sub(r'\s+', ' ', s)
    return s[:n]


def group_end(pos):
    depth = 0
    i = pos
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


headings = [(m.start(), plain(data[m.end():m.end() + 2500], 60)) for m in re.finditer(r'\\outlinelevel\d', data)]


def heading_at(pos):
    h = ''
    for p, t in headings:
        if p > pos:
            break
        h = t
    return h


line_starts = [0] + [m.end() for m in re.finditer('\n', data)]

idx = open(os.path.join(out, 'index.txt'), 'w', encoding='utf-8')
n = 0
for m in re.finditer(r'\{\\pict', data):
    start = m.start()
    end = group_end(start)
    nonshp = data[max(0, start - 40):start].rstrip().endswith('{\\nonshppict')
    inshprslt = '\\shprslt' in data[max(0, start - 300):start]
    grp = data[start:end]
    hexm = re.search(r'[\s}]([0-9a-f]{64,}[0-9a-f\s]*)\}$', grp)
    words = dict()
    header = grp[:hexm.start() + 1 if hexm else len(grp)]
    for w in re.finditer(r'\\(picwgoal|pichgoal|picw|pich|picscalex|picscaley|bliptag|pngblip|jpegblip|wmetafile|emfblip|dibitmap)(-?\d+)?', header):
        words[w.group(1)] = w.group(2)
    kind = ('png' if 'pngblip' in words else 'jpg' if 'jpegblip' in words else 'emf' if 'emfblip' in words
            else 'wmf' if 'wmetafile' in words else 'bin')
    raw = bytes.fromhex(re.sub(r'\s', '', hexm.group(1))) if hexm else b''
    line = bisect.bisect_right(line_starts, start)
    if nonshp:
        name = 'fallback-L%d' % line
    else:
        n += 1
        name = 'pic%03d' % n
        open(os.path.join(out, name + '.' + kind), 'wb').write(raw)
    shape = ('shape' if '\\sn pib' in data[max(0, start - 200):start]
             else 'shprslt' if inshprslt else 'nonshp' if nonshp else 'inline')
    px = ''
    if kind == 'png' and len(raw) > 24:
        w, h = struct.unpack('>II', raw[16:24])
        px = '%dx%d' % (w, h)
    goal = '%sx%s twips, scale %s/%s' % (words.get('picwgoal'), words.get('pichgoal'), words.get('picscalex'),
                                         words.get('picscaley'))
    ctx_after = plain(data[end:end + 3000], 120)
    ctx_before = plain(data[max(0, start - 3000):start], 400)[-120:]
    idx.write('%s\tL%d\t%s\t%s\t%s\t%s\t%d bytes\t[%s]\n\tbefore: %s\n\tafter: %s\n' % (
        name, line, shape, kind, px, goal, len(raw), heading_at(start), ctx_before, ctx_after))
idx.close()
print(n, 'pictures')
