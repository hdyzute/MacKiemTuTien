"""Tách nền xanh lá của một ảnh Gemini, xóa ngôi sao watermark, cắt sát và thu về chiều cao cho trước.

Cách dùng:
    python Tools/tach_nen_anh.py <ảnh_nguồn.png> <ảnh_đích.png> <chiều_cao_px>
Ví dụ:
    python Tools/tach_nen_anh.py NguonAnh/yeuma_holy.png Assets/Resources/YeuMa/holy.png 256

Yêu cầu: pip install numpy pillow scipy
Ảnh nguồn phải nền xanh lá thuần (#00FF00) và nhân vật không có màu xanh lá.
"""
import sys

import numpy as np
from PIL import Image
from scipy import ndimage

src, dst, H = sys.argv[1], sys.argv[2], int(sys.argv[3])
a = np.asarray(Image.open(src).convert('RGB')).astype(np.float32)
r, g, b = a[..., 0], a[..., 1], a[..., 2]
d = g - np.maximum(r, b)                        # độ "xanh" của điểm ảnh
alpha = np.clip(1 - (d - 25) / 60, 0, 1)        # >85 là nền, <25 là nhân vật

# Ngôi sao watermark của Gemini nằm ở góc dưới bên phải: xóa vùng đó.
h, w = alpha.shape
alpha[int(h * .86):, int(w * .88):] = 0

# Chỉ giữ các mảng đủ lớn so với mảng lớn nhất (bỏ hạt lấm tấm).
lab, n = ndimage.label(alpha > .5)
sizes = ndimage.sum(np.ones_like(alpha), lab, range(1, n + 1))
keep = np.isin(lab, [i + 1 for i, s in enumerate(sizes) if s > sizes.max() * .002])
keep = ndimage.binary_dilation(keep, iterations=3)
alpha = alpha * keep

m = np.maximum(r, b)
g2 = np.where(g > m, m + (g - m) * .15, g)      # khử ám xanh ở viền
out = np.dstack([r, g2, b, alpha * 255]).clip(0, 255).astype(np.uint8)

ys, xs = np.nonzero(alpha > .05)
pad = 12
im = Image.fromarray(out).crop((max(0, xs.min() - pad), max(0, ys.min() - pad), xs.max() + pad, ys.max() + pad))
im = im.resize((round(im.width * H / im.height), H), Image.LANCZOS)
im.save(dst, optimize=True)
print(dst, im.size)
