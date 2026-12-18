import zlib, struct, numpy as np

def read_png(path):
    data = open(path, 'rb').read()
    assert data[:8] == b'\x89PNG\r\n\x1a\n'
    pos = 8; idat = b''; w = h = bd = ct = None
    while pos < len(data):
        ln = struct.unpack('>I', data[pos:pos+4])[0]
        typ = data[pos+4:pos+8]
        chunk = data[pos+8:pos+8+ln]
        pos += 12 + ln
        if typ == b'IHDR':
            w, h, bd, ct, comp, filt, inter = struct.unpack('>IIBBBBB', chunk)
            assert bd == 8 and inter == 0, (bd, inter)
        elif typ == b'IDAT': idat += chunk
        elif typ == b'IEND': break
    raw = zlib.decompress(idat)
    nch = {0: 1, 2: 3, 4: 2, 6: 4}[ct]
    stride = w * nch
    arr = np.frombuffer(raw, dtype=np.uint8).reshape(h, stride + 1)
    filters = arr[:, 0].astype(np.int32)
    lines = arr[:, 1:].astype(np.int32)
    out = np.zeros((h, stride), dtype=np.int32)
    prev = np.zeros(stride, dtype=np.int32)
    for y in range(h):
        f = filters[y]; row = lines[y]
        if f == 0:
            cur = row.copy()
        elif f == 1:
            cur = row.copy()
            for c in range(nch):
                cur[c::nch] = np.cumsum(row[c::nch]) & 0xFF
        elif f == 2:
            cur = (row + prev) & 0xFF
        elif f == 3:
            cur = row.copy()
            for i in range(stride):
                left = cur[i - nch] if i >= nch else 0
                cur[i] = (row[i] + ((left + prev[i]) >> 1)) & 0xFF
        elif f == 4:
            cur = row.copy()
            for i in range(stride):
                a = cur[i - nch] if i >= nch else 0
                b = prev[i]
                c = prev[i - nch] if i >= nch else 0
                p = a + b - c
                pa = abs(p - a); pb = abs(p - b); pc = abs(p - c)
                pr = a if (pa <= pb and pa <= pc) else (b if pb <= pc else c)
                cur[i] = (row[i] + pr) & 0xFF
        else:
            raise ValueError('filter ' + str(f))
        prev = cur
        out[y] = cur
    img = out.reshape(h, w, nch).astype(np.uint8)
    if nch == 3:
        img = np.dstack([img, np.full((h, w), 255, np.uint8)])
    elif nch == 1:
        img = np.dstack([img, img, img, np.full((h, w), 255, np.uint8)])
    return img

def write_png(path, arr):
    assert arr.dtype == np.uint8 and arr.ndim == 3 and arr.shape[2] == 4
    h, w, _ = arr.shape
    raw = b''.join(b'\x00' + arr[y].tobytes() for y in range(h))
    def chunk(t, d):
        return struct.pack('>I', len(d)) + t + d + struct.pack('>I', zlib.crc32(t + d) & 0xffffffff)
    png = b'\x89PNG\r\n\x1a\n' + chunk(b'IHDR', struct.pack('>IIBBBBB', w, h, 8, 6, 0, 0, 0)) + chunk(b'IDAT', zlib.compress(raw, 9)) + chunk(b'IEND', b'')
    open(path, 'wb').write(png)

def dilate(mask, n=1):
    m = mask.copy()
    for _ in range(n):
        g = m.copy()
        g[1:, :] |= m[:-1, :]; g[:-1, :] |= m[1:, :]; g[:, 1:] |= m[:, :-1]; g[:, :-1] |= m[:, 1:]
        m = g
    return m

def cutout(img, tol=28.0, feather=22.0):
    rgb = img[..., :3].astype(np.int32)
    h, w, _ = rgb.shape
    border = np.concatenate([rgb[0], rgb[-1], rgb[:, 0], rgb[:, -1]])
    bg = np.median(border, axis=0)
    dist = np.abs(rgb - bg).sum(axis=2).astype(np.float32)
    cand = dist <= tol
    seed = np.zeros((h, w), bool)
    seed[0, :] = cand[0, :]; seed[-1, :] = cand[-1, :]; seed[:, 0] |= cand[:, 0]; seed[:, -1] |= cand[:, -1]
    mask = seed.copy()
    while True:
        new = dilate(mask) & cand
        if (new == mask).all():
            break
        mask = new
    alpha = np.full((h, w), 255, np.uint8)
    alpha[mask] = 0
    edge = dilate(mask, 2) & ~mask
    frac = np.clip((dist - tol) / max(feather, 1.0), 0.0, 1.0)
    a_edge = (frac * 255).astype(np.uint8)
    alpha[edge] = np.minimum(alpha[edge], a_edge[edge])
    out = img.copy()
    out[..., 3] = alpha
    return out

def bbox_alpha(img, thresh=10):
    a = img[..., 3] > thresh
    ys, xs = np.where(a)
    if len(xs) == 0:
        return 0, 0, img.shape[1], img.shape[0]
    return int(xs.min()), int(ys.min()), int(xs.max()) + 1, int(ys.max()) + 1

def crop(img, box):
    l, t, r, b = box
    return img[t:b, l:r]

def resize(img, w, h):
    sh, sw, _ = img.shape
    ys = (np.arange(h) + 0.5) * sh / h - 0.5
    xs = (np.arange(w) + 0.5) * sw / w - 0.5
    y0 = np.clip(np.floor(ys).astype(int), 0, sh - 1); y1 = np.clip(y0 + 1, 0, sh - 1)
    x0 = np.clip(np.floor(xs).astype(int), 0, sw - 1); x1 = np.clip(x0 + 1, 0, sw - 1)
    wy = np.clip(ys - y0, 0, 1)[:, None, None]; wx = np.clip(xs - x0, 0, 1)[None, :, None]
    f = img.astype(np.float32)
    top = f[y0][:, x0] * (1 - wx) + f[y0][:, x1] * wx
    bot = f[y1][:, x0] * (1 - wx) + f[y1][:, x1] * wx
    out = top * (1 - wy) + bot * wy
    return np.clip(out + 0.5, 0, 255).astype(np.uint8)
