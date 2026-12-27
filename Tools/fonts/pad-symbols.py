"""A08 · gera PadSymbols.ttf: os quatro símbolos do controle da PlayStation (U+2715, U+25CB, U+25A1, U+25B3).

As fontes do HTML (DM Sans, Cormorant, Caveat) não os têm; no navegador vêm de uma fonte do sistema, que no Steam Deck
pode faltar. Uso: python Tools/fonts/pad-symbols.py Assets/_Glasswright/Art/Fonts/PadSymbols.ttf
"""
import math
import struct
import sys

EM, ASCENT, DESCENT, WIDTH = 1000, 800, -200, 860
CX, CY = WIDTH / 2, 350


def circle(radius, clockwise):
    """Círculo só com pontos fora da curva: o TrueType completa os do meio."""
    r = radius / math.cos(math.pi / 8)
    points = [(CX + r * math.cos(math.pi / 4 * k + math.pi / 8), CY + r * math.sin(math.pi / 4 * k + math.pi / 8), 0)
              for k in range(8)]
    return points[::-1] if clockwise else points


def polygon(points, clockwise):
    area = sum(a[0] * b[1] - b[0] * a[1] for a, b in zip(points, points[1:] + points[:1]))
    points = points if (area < 0) == clockwise else points[::-1]
    return [(x, y, 1) for x, y in points]


def square(half):
    return [(CX - half, CY - half), (CX + half, CY - half), (CX + half, CY + half), (CX - half, CY + half)]


def triangle(radius):
    return [(CX + radius * math.cos(math.radians(a)), CY - 50 + radius * math.sin(math.radians(a))) for a in (90, 210, 330)]


def cross(reach, half):
    arm = [(half, reach), (half, half), (reach, half), (reach, -half), (half, -half), (half, -reach),
           (-half, -reach), (-half, -half), (-reach, -half), (-reach, half), (-half, half), (-half, reach)]
    c = math.sqrt(.5)
    return [(CX + (x - y) * c, CY + (x + y) * c) for x, y in arm]


GLYPHS = [
    (None, [polygon(square(300), True), polygon(square(250), False)]),
    (0x25A1, [polygon(square(310), True), polygon(square(215), False)]),
    (0x25B3, [polygon(triangle(430), True), polygon(triangle(240), False)]),
    (0x25CB, [circle(350, True), circle(255, False)]),
    (0x2715, [polygon(cross(400, 50), True)]),
]


def glyph(contours):
    points = [(round(x), round(y), on) for c in contours for x, y, on in c]
    xs, ys = [p[0] for p in points], [p[1] for p in points]
    out = struct.pack(">hhhhh", len(contours), min(xs), min(ys), max(xs), max(ys))
    end = -1
    for c in contours:
        end += len(c)
        out += struct.pack(">H", end)
    out += struct.pack(">H", 0) + bytes(p[2] for p in points)
    for values in (xs, ys):
        out += b"".join(struct.pack(">h", b - a) for a, b in zip([0] + values, values))
    return out + b"\0" * (-len(out) % 4), (min(xs), min(ys), max(xs), max(ys))


def cmap():
    codes = [(c, i) for i, (c, _) in enumerate(GLYPHS) if c] + [(0xFFFF, 0)]
    n = len(codes)
    search = 2 ** int(math.log2(n))
    ends = b"".join(struct.pack(">H", c) for c, _ in codes)
    deltas = b"".join(struct.pack(">H", (i - c) & 0xFFFF if c != 0xFFFF else 1) for c, i in codes)
    body = struct.pack(">HHHH", n * 2, search * 2, int(math.log2(search)), (n - search) * 2)
    body += ends + b"\0\0" + ends + deltas + b"\0\0" * n
    table = struct.pack(">HHH", 4, len(body) + 6, 0) + body
    return struct.pack(">HHHHI", 0, 1, 3, 1, 12) + table


def names():
    texts = {1: "Glasswright Pad Symbols", 2: "Regular", 3: "GlasswrightPadSymbols-1", 4: "Glasswright Pad Symbols",
             5: "Version 1.0", 6: "GlasswrightPadSymbols"}
    records, data = b"", b""
    for k, text in texts.items():
        raw = text.encode("utf-16-be")
        records += struct.pack(">HHHHHH", 3, 1, 0x409, k, len(raw), len(data))
        data += raw
    return struct.pack(">HHH", 0, len(texts), 6 + len(records)) + records + data


def checksum(data):
    data += b"\0" * (-len(data) % 4)
    return sum(struct.unpack(">%dI" % (len(data) // 4), data)) & 0xFFFFFFFF


def build():
    glyphs = [glyph(c) for _, c in GLYPHS]
    n = len(glyphs)
    offsets, glyf = [0], b""
    for data, _ in glyphs:
        glyf += data
        offsets.append(len(glyf))
    box = (min(b[0] for _, b in glyphs), min(b[1] for _, b in glyphs), max(b[2] for _, b in glyphs), max(b[3] for _, b in glyphs))
    most_points = max(sum(len(c) for c in cs) for _, cs in GLYPHS)
    most_contours = max(len(cs) for _, cs in GLYPHS)
    tables = {
        "OS/2": struct.pack(">HhHHHhhhhhhhhhhh10sIIII4sHHHhhhHHIIhhHHH", 4, WIDTH, 700, 5, 0, 650, 600, 0, 75, 650, 600, 0,
                            350, 50, 300, 0, bytes(10), 0, 0, 0, 0, b"GLSW", 0x40, 0x25A1, 0x2715, ASCENT, DESCENT, 0,
                            ASCENT, -DESCENT, 1, 0, 500, 700, 0, 32, 0),
        "cmap": cmap(),
        "glyf": glyf,
        "head": struct.pack(">IIIIHHQQhhhhHHhhh", 0x10000, 0x10000, 0, 0x5F0F3CF5, 3, EM, 0, 0, *box, 0, 8, 2, 1, 0),
        "hhea": struct.pack(">IhhhHhhhhhhhhhhhH", 0x10000, ASCENT, DESCENT, 0, WIDTH, box[0], WIDTH - box[2], box[2],
                            1, 0, 0, 0, 0, 0, 0, 0, n),
        "hmtx": b"".join(struct.pack(">Hh", WIDTH, b[0]) for _, b in glyphs),
        "loca": b"".join(struct.pack(">I", o) for o in offsets),
        "maxp": struct.pack(">IHHHHHHHHHHHHHH", 0x10000, n, most_points, most_contours, 0, 0, 2, 0, 0, 0, 0, 0, 0, 0, 0),
        "name": names(),
        "post": struct.pack(">IIhhIIIII", 0x30000, 0, -100, 50, 0, 0, 0, 0, 0),
    }
    count = len(tables)
    search = 2 ** int(math.log2(count))
    header = struct.pack(">IHHHH", 0x10000, count, search * 16, int(math.log2(search)), (count - search) * 16)
    at, records, body = 12 + 16 * count, b"", b""
    for tag in sorted(tables):
        data = tables[tag]
        records += tag.encode() + struct.pack(">III", checksum(data), at + len(body), len(data))
        body += data + b"\0" * (-len(data) % 4)
    font = bytearray(header + records + body)
    head = at + sum(len(tables[t]) + -len(tables[t]) % 4 for t in sorted(tables) if t < "head")
    font[head + 8:head + 12] = struct.pack(">I", (0xB1B0AFBA - checksum(bytes(font))) & 0xFFFFFFFF)
    return bytes(font)


if __name__ == "__main__":
    with open(sys.argv[1], "wb") as out:
        out.write(build())
