"""Compare the pictures of two versions of the manual: which ones changed, came or went.

Usage: python compare_pictures.py <before.rtf> <after.rtf>

Numbering as extract_pictures.py. A picture is compared by its payload (the hex of its PNG or WMF), so an insert that
shifts the numbers does not count as a change. Prints the picture counts, the pictures of <before> that are gone
(named by their number there), the new pictures of <after> (named by their number there), and the CR and LF bytes of
<after> (they must be equal). Only the pictures the pass meant to change may appear.
"""
import hashlib
import re
import sys


def pictures(path):
    data = open(path, 'rb').read()
    text = data.decode('latin-1')
    result, n = [], 0
    for m in re.finditer(r'\{\\pict', text):
        s = m.start()
        if text[max(0, s - 40):s].rstrip().endswith('{\\nonshppict'):
            continue
        n += 1
        # The end of the group; the payload is its last run of hex
        depth, i = 0, s
        while True:
            c = text[i]
            if c == '\\':
                i += 2
                continue
            if c == '{':
                depth += 1
            elif c == '}':
                depth -= 1
                if depth == 0:
                    break
            i += 1
        grp = text[s:i + 1]
        hexm = re.search(r'[\s}]([0-9a-f]{64,}[0-9a-f\s]*)\}$', grp)
        payload = re.sub(r'\s', '', hexm.group(1)) if hexm else grp
        result.append(('pic%03d' % n, hashlib.md5(payload.encode('ascii')).hexdigest()))
    return data, result


before_data, before = pictures(sys.argv[1])
after_data, after = pictures(sys.argv[2])
b_hashes = {h for _, h in before}
a_hashes = {h for _, h in after}
print('pictures: before %d, after %d' % (len(before), len(after)))
print('gone (numbers of before):', ' '.join(name for name, h in before if h not in a_hashes) or '-')
print('new (numbers of after):  ', ' '.join(name for name, h in after if h not in b_hashes) or '-')
print('after: CR %d, LF %d, %d bytes (before %d bytes)' % (after_data.count(b'\r'), after_data.count(b'\n'),
                                                           len(after_data), len(before_data)))
