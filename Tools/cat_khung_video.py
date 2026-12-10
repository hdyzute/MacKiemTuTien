import sys, json, numpy as np
from PIL import Image
from scipy import ndimage
S, OUT = sys.argv[1], sys.argv[2]
SC = .55
def load(v, i):
    a = np.asarray(Image.open(f'{S}/f_{v}/{i:03d}.png').convert('RGB')).astype(np.float32)
    r, g, b = a[..., 0], a[..., 1], a[..., 2]
    al = np.clip(1 - (g - np.maximum(r, b) - 25) / 60, 0, 1); al[540:, 1090:] = 0   # bỏ ngôi sao watermark
    lab, n = ndimage.label(al > .4)
    if n:
        sz = ndimage.sum(np.ones_like(al), lab, range(1, n + 1)); ok = [k + 1 for k, s in enumerate(sz) if s > sz.max() * .004]
        al = al * ndimage.binary_dilation(np.isin(lab, ok), iterations=3)
    m = np.maximum(r, b); g = np.where(g > m, m + (g - m) * .1, g)                 # khử ám xanh
    return np.dstack([r, g, b, al * 255]).clip(0, 255).astype(np.uint8)
def foot(al):
    rows = (al > 128).sum(1); ys = np.nonzero(rows >= 14)[0]; fy = ys.max()
    band = al[fy - 60:fy + 1] > 128; xs = np.nonzero(band.any(0))[0]
    top = np.nonzero(rows > 0)[0].min()
    return (xs.min() + xs.max()) / 2, fy, fy - top
def export(name, v, idx, rest, fps, extra=None):
    fr = [load(v, i) for i in idx]
    rf = load(v, rest); fx, fy, h = foot(rf[..., 3])
    R = rf[..., :3].astype(int); red = (R[..., 0] > 150) & (R[..., 1] < 90) & (R[..., 2] < 100) & (rf[..., 3] > 200)
    fx = np.nonzero(red)[1].mean()   # tâm người lấy theo đai đỏ ở thắt lưng
    al = np.max([f[..., 3] for f in fr], 0); ys, xs = np.nonzero(al > 8); p = 8
    x0, x1, y0, y1 = xs.min() - p, xs.max() + p, ys.min() - p, max(ys.max(), fy) + p
    W, H = round((x1 - x0) * SC), round((y1 - y0) * SC)
    for k, f in enumerate(fr):
        im = Image.fromarray(f).crop((x0, y0, x1, y1)).resize((W, H), Image.LANCZOS)
        im.save(f'{OUT}/{name}_{k:02d}.png', optimize=True)
    d = {'n': len(fr), 'fps': fps, 'px': (fx - x0) / (x1 - x0), 'py': 1 - (fy - y0) / (y1 - y0), 'cao': h * SC}
    if extra: d.update(extra)
    print(name, W, H, d); return d
meta = {
  'dung': export('dung', '4d044f99', [6], 6, 1),
  'chay': export('chay', '29687413', list(range(73, 98, 2)), 73, 13),
  'chem': export('chem', '4d044f99', [88, 94, 98, 101, 104, 107, 109, 111, 113, 115, 117, 120, 124, 127], 88, 28, {'ra': 6}),
  'niem': export('niem', '9715bc2c', [347, 349, 351, 353, 356, 362, 370, 378, 385, 389, 392, 395], 347, 24),
}
json.dump(meta, open(f'{OUT}/hoat_anh.json', 'w'), indent=1)
