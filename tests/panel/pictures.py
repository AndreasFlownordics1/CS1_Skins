"""Takes the game's own pictures of pillars, street lights, trees and catenaries out of its files, for pictures of the panel only.

python pictures.py <game folder> <target folder>

It writes things.png with all small pictures side by side, and things.txt with a line for each thing. They belong to the game, so they
stay in bin and are never committed.
"""
import glob
import mmap
import os
import re
import struct
import sys

from PIL import Image

game, target = sys.argv[1:]
DATA = os.path.join(game, 'Cities_Data')
CELL, SIDE, MOST = (112, 103), 4096, {'TreeInfo': 200, 'PropInfo': 1180, 'BuildingInfo': 500}


def text(d, p):
    n, = struct.unpack_from('<i', d, p)
    return bytes(d[p + 4:p + 4 + n]).decode('utf-8', 'replace'), (p + 4 + n + 3) & ~3


def pointer(d, p):
    return struct.unpack_from('<iq', d, p)


class File:
    """A file of the kind Unity 5.6 writes, without its list of types."""
    all = {}

    def __new__(cls, name):
        name = os.path.basename(name)
        if name not in cls.all:
            cls.all[name] = f = object.__new__(cls)
            f.read(name)
        return cls.all[name]

    def read(self, name):
        with open(os.path.join(DATA, name), 'rb') as file:
            self.d = d = mmap.mmap(file.fileno(), 0, access=mmap.ACCESS_READ)
        data, = struct.unpack_from('>I', d, 12)
        p = d.find(b'\0', 20) + 6
        count, = struct.unpack_from('<i', d, p)
        p += 4
        types = []
        for _ in range(count):
            types.append(struct.unpack_from('<i', d, p)[0])
            p += 7 + (32 if types[-1] == 114 else 16)
        count, = struct.unpack_from('<i', d, p)
        p += 4
        self.objects = {}
        for _ in range(count):
            p = (p + 3) & ~3
            number, start, size, kind = struct.unpack_from('<qIIi', d, p)
            self.objects[number] = (types[kind], data + start, size)
            p += 20
        count, = struct.unpack_from('<i', d, p)
        p += 4
        for _ in range(count):
            p = ((p + 4 + 3) & ~3) + 8
        count, = struct.unpack_from('<i', d, p)
        p += 4
        self.files = [name]
        for _ in range(count):
            p = d.find(b'\0', p) + 21
            end = d.find(b'\0', p)
            self.files.append(d[p:end].decode())
            p = end + 1

    def of(self, kind):
        return ((n, at, size) for n, (k, at, size) in self.objects.items() if k == kind)

    def follow(self, to):
        return File(self.files[to[0]]), to[1]


def picture(file, number):
    d, p = file.d, file.objects[number][1]
    _, p = text(d, p)
    wide, high, _, kind = struct.unpack_from('<4i', d, p)
    p += 20 + 4 + 8 + 16 + 8
    size, = struct.unpack_from('<i', d, p)
    raw = d[p + 4:p + 4 + size]
    if not size:
        start, size = struct.unpack_from('<2I', d, p + 4)
        with open(os.path.join(DATA, os.path.basename(text(d, p + 12)[0])), 'rb') as beside:
            beside.seek(start)
            raw = beside.read(size)
    if kind == 1:
        im = Image.new('RGBA', (wide, high), 'white')
        im.putalpha(Image.frombytes('L', (wide, high), raw[:wide * high]))
    elif kind in (10, 12):
        im = Image.frombytes('RGBA', (wide, high), raw[:wide * high // (2 if kind == 10 else 1)], 'bcn', 1 if kind == 10 else 3)
    else:
        im = Image.frombytes('RGBA', (wide, high), raw[:wide * high * 4])
        if kind == 5:
            a, r, g, b = im.split()
            im = Image.merge('RGBA', (r, g, b, a))
    return im.transpose(Image.FLIP_TOP_BOTTOM)


def titles():
    """The names in English, as the player sees them."""
    with open(os.path.join(game, 'Files', 'Locale', 'en.locale'), 'rb') as file:
        d = file.read()
    at = [0]

    def number(size):
        at[0] += size
        return int.from_bytes(d[at[0] - size:at[0]], 'big')

    def word():
        n = number(1)
        if n == 255:
            return None
        n = n << 16 | number(2)
        wide = not n & 0x800000
        c, out = 0x80, []
        for _ in range(n & 0x7fffff):
            c = c + number(2) & 0xffff if wide else c + number(1) & 0xff
            out.append(chr(c))
        return ''.join(out)

    shared = []

    def again():
        if d[at[0]] == 255:
            at[0] += 1
            return None
        if d[at[0]] != 254:
            return shared[number(2)]
        at[0] += 1
        shared.append(word())
        return shared[-1]

    number(6), word(), word(), word(), number(4)
    for _ in range(number(4)):
        again(), number(4), again(), number(4)
    return {(again(), number(4), again()): word() for _ in range(number(4))}


def things():
    scripts = File('globalgamemanagers.assets')
    known = {n: text(scripts.d, at)[0] for n, at, _ in scripts.of(115)}
    names, atlases = titles(), {}
    lines, count, sheet = [], dict.fromkeys(MOST, 0), Image.new('RGBA', (SIDE, SIDE))
    for path in sorted(glob.glob(os.path.join(DATA, 'sharedassets*.assets')), key=os.path.getsize):
        f, objects = File(path), None
        for _, at, _ in f.of(114):
            script, number = f.follow(pointer(f.d, at + 16)) if pointer(f.d, at + 16)[1] else (None, 0)
            kind = known.get(number) if script is scripts else None
            if kind not in MOST or count[kind] >= MOST[kind]:
                continue
            if objects is None:
                objects = {n: text(f.d, a + 8 + 12 * struct.unpack_from('<i', f.d, a)[0])[0] for n, a, _ in f.of(1)}
            name = objects[struct.unpack_from('<q', f.d, at + 4)[0]]
            low=name.lower()
            if kind=='BuildingInfo' and 'pillar' not in low: continue
            if kind=='PropInfo' and not any(w in low for w in ('catenary','powerline','tram pole','street light','streetlight','streetlamp','lantern','road light','lamp','plaza light')): continue
            # A map has either these or the plain ones.
            if 'winter' in name.lower() or 'Template' in name:
                continue
            p = text(f.d, at + 28)[1] + 16
            atlas, (thumb, p) = pointer(f.d, p), text(f.d, p + 12)
            p = text(f.d, text(f.d, p + 12)[1] + 12)[1] + 4
            ui, p = text(f.d, p)
            category = text(f.d, p)[0]
            title = names.get(({'TreeInfo': 'TREE_TITLE', 'PropInfo': 'PROPS_TITLE'}.get(kind, 'BUILDING_TITLE'), 0, name)) or re.sub(r'(?<=[a-z0-9])(?=[A-Z])', ' ', name)
            place = -1
            if thumb and atlas[1]:
                key = f.follow(atlas)
                if key not in atlases:
                    atlases[key] = sprites = {}
                    d, q = key[0].d, text(key[0].d, key[0].objects[key[1]][1] + 28)[1] + 24
                    for _ in range(struct.unpack_from('<i', d, q)[0]):
                        word, q = text(d, q + 4 if not sprites else q)
                        sprites[word] = pointer(d, q + 32)
                        q += 44
                found = atlases[key].get(thumb)
                if found and found[1]:
                    im = picture(*key[0].follow(found))
                    im.thumbnail((CELL[0] - 2, CELL[1] - 2))
                    place = sum(1 for x in lines if x[4] >= 0)
                    sheet.paste(im, (place % (SIDE // CELL[0]) * CELL[0], place // (SIDE // CELL[0]) * CELL[1]))
                    size = im.size
            count[kind] += 1
            lines.append((kind[:-4], name, title, ui if category == 'SameAsGame' else category, place) + (size if place >= 0 else (0, 0)))
    sheet.save(os.path.join(target, 'things.png'))
    with open(os.path.join(target, 'things.txt'), 'w', encoding='utf-8') as out:
        out.writelines('|'.join(str(x).replace('|', ' ').replace('\n', ' ') for x in line) + '\n' for line in lines)
    print(count, sum(1 for x in lines if x[4] >= 0), 'with a picture')


os.makedirs(target, exist_ok=True)
things()
