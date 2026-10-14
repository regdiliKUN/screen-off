"""
Generate ScreenOff.ico (multi-size, 32bpp BGRA) + a PNG preview.
Pure standard library - no Pillow required.

Artwork: a monitor with a crescent moon on the screen = "screen asleep".
"""
import struct
import zlib
import os

OUT_DIR = os.path.dirname(os.path.abspath(__file__))

SHELL = (232, 237, 246, 255)   # near-white bezel
SCREEN = (14, 17, 24, 255)     # near-black panel
MOON = (255, 208, 96, 255)     # warm yellow crescent

SS = 4  # supersampling factor


def in_round_rect(u, v, x0, y0, x1, y1, r):
    if u < x0 or u > x1 or v < y0 or v > y1:
        return False
    cx = min(max(u, x0 + r), x1 - r)
    cy = min(max(v, y0 + r), y1 - r)
    return (u - cx) ** 2 + (v - cy) ** 2 <= r * r


def in_rect(u, v, x0, y0, x1, y1):
    return x0 <= u <= x1 and y0 <= v <= y1


def sample(u, v):
    """Return RGBA for a normalised point, or None when transparent."""
    col = None
    # monitor bezel
    if in_round_rect(u, v, 0.05, 0.13, 0.95, 0.75, 0.10):
        col = SHELL
    # dark panel
    if in_round_rect(u, v, 0.10, 0.18, 0.90, 0.70, 0.06):
        col = SCREEN
    # crescent moon (big disc minus an offset disc)
    if (u - 0.40) ** 2 + (v - 0.45) ** 2 <= 0.16 ** 2 and \
       (u - 0.47) ** 2 + (v - 0.40) ** 2 > 0.14 ** 2:
        col = MOON
    # stand
    if in_rect(u, v, 0.45, 0.75, 0.55, 0.83):
        col = SHELL
    # base
    if in_round_rect(u, v, 0.33, 0.83, 0.67, 0.90, 0.03):
        col = SHELL
    return col


def render(size):
    """Return a list of rows (top-down) of (r, g, b, a) tuples."""
    rows = []
    inv = 1.0 / size
    sub = 1.0 / SS
    total = SS * SS
    for y in range(size):
        row = []
        for x in range(size):
            ar = ag = ab = 0
            cov = 0
            for sy in range(SS):
                v = (y + (sy + 0.5) * sub) * inv
                for sx in range(SS):
                    u = (x + (sx + 0.5) * sub) * inv
                    c = sample(u, v)
                    if c is not None:
                        ar += c[0]
                        ag += c[1]
                        ab += c[2]
                        cov += 1
            if cov == 0:
                row.append((0, 0, 0, 0))
            else:
                row.append((ar // cov, ag // cov, ab // cov, (255 * cov) // total))
        rows.append(row)
    return rows


def bmp_payload(rows, size):
    """BITMAPINFOHEADER + 32bpp XOR bitmap (bottom-up) + AND mask."""
    hdr = struct.pack('<IiiHHIIiiII', 40, size, size * 2, 1, 32, 0,
                      size * size * 4, 0, 0, 0, 0)
    xor = bytearray()
    for y in range(size - 1, -1, -1):
        for (r, g, b, a) in rows[y]:
            xor += bytes((b, g, r, a))
    mask_row = ((size + 31) // 32) * 4
    return hdr + bytes(xor) + b'\x00' * (mask_row * size)


def write_ico(path, sizes):
    images = []
    for s in sizes:
        images.append((s, bmp_payload(render(s), s)))
    out = bytearray()
    out += struct.pack('<HHH', 0, 1, len(images))
    offset = 6 + 16 * len(images)
    for s, data in images:
        dim = 0 if s >= 256 else s
        out += struct.pack('<BBBBHHII', dim, dim, 0, 0, 1, 32, len(data), offset)
        offset += len(data)
    for _, data in images:
        out += data
    with open(path, 'wb') as f:
        f.write(out)


def write_png(path, size):
    rows = render(size)
    raw = bytearray()
    for row in rows:
        raw.append(0)
        for (r, g, b, a) in row:
            raw += bytes((r, g, b, a))

    def chunk(tag, data):
        c = struct.pack('>I', len(data)) + tag + data
        return c + struct.pack('>I', zlib.crc32(tag + data) & 0xffffffff)

    png = b'\x89PNG\r\n\x1a\n'
    png += chunk(b'IHDR', struct.pack('>IIBBBBB', size, size, 8, 6, 0, 0, 0))
    png += chunk(b'IDAT', zlib.compress(bytes(raw), 9))
    png += chunk(b'IEND', b'')
    with open(path, 'wb') as f:
        f.write(png)


if __name__ == '__main__':
    ico = os.path.join(OUT_DIR, 'ScreenOff.ico')
    write_ico(ico, [16, 24, 32, 48, 64, 128, 256])
    print('ICO  ->', ico, os.path.getsize(ico), 'bytes')

    png = os.path.join(OUT_DIR, 'ScreenOff-preview.png')
    write_png(png, 256)
    print('PNG  ->', png, os.path.getsize(png), 'bytes')
