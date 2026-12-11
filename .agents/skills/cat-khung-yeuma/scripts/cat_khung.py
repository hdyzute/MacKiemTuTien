"""Cắt khung video Gemini (nền xanh) thành chuỗi ảnh động cho yêu ma trong Mặc Kiếm Tu Tiên.

Ba lệnh, dùng theo thứ tự:

  xem   <video> <ảnh_ra.png> [--buoc 4]
        Bảng xem nhanh: cứ --buoc khung lấy một khung, có ghi số khung. Mở ảnh này ra xem
        để biết video quay con gì, động tác gì, đoạn nào đẹp.

  vong  <video> [--min 8] [--max 96] [--tu 0] [--den 239]
        Tìm chu kỳ lặp của chuyển động (số khung một vòng) và khung bắt đầu nối liền đẹp nhất.
        In ra vài ứng viên, ứng viên đầu là tốt nhất. "loi" càng nhỏ, chỗ nối càng liền.

  xuat  <video> --ten <tên_clip> --tu <khung_đầu> --den <khung_cuối> [--buoc 2]
        [--cao 256] [--ra -1] [--ra-thu-muc Assets/Resources/YeuMa]
        [--json Assets/Resources/YeuMa/hoat_anh_yeuma.json] [--xem-truoc <ảnh.png>]
        Tách nền, xóa ngôi sao watermark, cắt chung một khung cho mọi ảnh (giữ nguyên độ nhấp nhô),
        thu nhỏ sao cho con vật ở khung đầu cao --cao px, lưu <tên_clip>_00.png, _01.png...
        Cập nhật file json mô tả clip (số khung, fps, điểm neo, chiều cao).
        Với vòng lặp: --den = --tu + chu kỳ - --buoc (KHÔNG lấy khung trùng với khung đầu).

Cần: ffmpeg trong PATH, và  pip install numpy pillow scipy
"""
import argparse
import json
import os
import subprocess
import sys

import numpy as np
from PIL import Image, ImageDraw
from scipy import ndimage

GIAY = (233, 224, 203, 255)   # màu nền giấy của game, dùng cho ảnh xem trước

# Cửa sổ dòng lệnh Windows mặc định không in được tiếng Việt có dấu
for _s in (sys.stdout, sys.stderr):
    try:
        _s.reconfigure(encoding='utf-8')
    except (AttributeError, ValueError):
        pass


# ---------------------------------------------------------------- đọc video
def thong_tin(video):
    out = subprocess.run(['ffprobe', '-v', 'error', '-select_streams', 'v:0', '-show_entries',
                          'stream=width,height,r_frame_rate,nb_frames', '-of', 'csv=p=0', video],
                         capture_output=True, text=True, check=True).stdout.strip().split(',')
    w, h = int(out[0]), int(out[1])
    a, b = out[2].split('/')
    n = int(out[3]) if len(out) > 3 and out[3].isdigit() else 0
    return w, h, float(a) / float(b), n


def doc_khung(video, w, h, chon=None):
    """Đọc khung dạng mảng RGB. chon = danh sách số khung cần lấy (None = tất cả)."""
    vf = [f'scale={w}:{h}']
    if chon is not None:
        vf.insert(0, 'select=' + '+'.join(f'eq(n\\,{i})' for i in sorted(set(chon))))
    cmd = ['ffmpeg', '-v', 'error', '-i', video, '-vf', ','.join(vf), '-vsync', '0',
           '-f', 'rawvideo', '-pix_fmt', 'rgb24', '-']
    raw = subprocess.run(cmd, capture_output=True, check=True).stdout
    arr = np.frombuffer(raw, np.uint8).reshape(-1, h, w, 3)
    if chon is None:
        return arr
    thu_tu = sorted(set(chon))
    return np.stack([arr[thu_tu.index(i)] for i in chon])


# ---------------------------------------------------------------- tách nền
def tach_nen(rgb):
    """Trả về ảnh RGBA đã tách nền xanh, bỏ watermark, bỏ hạt vụn, khử ám xanh ở viền."""
    a = rgb.astype(np.float32)
    r, g, b = a[..., 0], a[..., 1], a[..., 2]
    d = g - np.maximum(r, b)
    al = np.clip(1 - (d - 25) / 60, 0, 1)
    # Nền xanh bị video làm tối (quanh quầng lửa, bóng): vẫn là "xanh" xét theo tỉ lệ, dù chênh lệch nhỏ
    al = np.minimum(al, np.clip(1 - (d / np.maximum(g, 1) - .14) / .3, 0, 1))
    H, W = al.shape
    lab, n = ndimage.label(al > .4)
    if n:
        idx = range(1, n + 1)
        sz = ndimage.sum(np.ones_like(al), lab, idx)
        hop = ndimage.find_objects(lab)
        giu = []
        for k, s in enumerate(sz):
            sl = hop[k]
            # Ngôi sao watermark: mảng nằm GỌN trong góc dưới phải. Mảng to lấn vào góc (lửa, kiếm) vẫn giữ.
            trong_goc = sl[0].start >= H * .72 and sl[1].start >= W * .82
            if s > sz.max() * .004 and not trong_goc:
                giu.append(k + 1)
        al = al * ndimage.binary_dilation(np.isin(lab, giu), iterations=3)
    # Viền bán trong suốt (tóc, khói, quầng lửa) bị trộn với nền xanh: trừ màu nền ra để không bị viền xanh đen
    nen = np.median(a[al < .02], axis=0) if (al < .02).any() else np.array([0, 255, 0], np.float32)
    ban = (al > .02) & (al < .98)
    if ban.any():
        k = np.maximum(al[ban], .15)[:, None]
        a[ban] = np.clip((a[ban] - (1 - k) * nen) / k, 0, 255)
        r, g, b = a[..., 0], a[..., 1], a[..., 2]
    m = np.maximum(r, b)
    g = np.where(g > m, m + (g - m) * .1, g)
    return np.dstack([r, g, b, al * 255]).clip(0, 255).astype(np.uint8)


# ---------------------------------------------------------------- lệnh xem
def lenh_xem(a):
    w, h, fps, n = thong_tin(a.video)
    chon = list(range(0, n or 240, a.buoc))
    fr = doc_khung(a.video, 240, 135, chon)
    cot = 10
    hang = (len(fr) + cot - 1) // cot
    tam = Image.new('RGB', (cot * 240, hang * 135), (0, 0, 0))
    ve = ImageDraw.Draw(tam)
    for k, (i, f) in enumerate(zip(chon, fr)):
        x, y = (k % cot) * 240, (k // cot) * 135
        tam.paste(Image.fromarray(f), (x, y))
        ve.rectangle((x, y, x + 38, y + 16), fill=(0, 0, 0))
        ve.text((x + 3, y + 2), str(i), fill=(255, 255, 0))
    tam.save(a.anh_ra)
    print(f'{a.video}: {w}x{h}, {fps:g} fps, {n} khung. Bảng xem: {a.anh_ra}')


# ---------------------------------------------------------------- lệnh vòng
def dac_trung(video):
    fr = doc_khung(video, 160, 90)
    F = []
    for f in fr:
        rgba = tach_nen(f).astype(np.float32) / 255
        al = rgba[..., 3]
        F.append(np.concatenate([(rgba[..., :3].mean(2) * al).ravel(), al.ravel()]))
    return np.array(F)


def lenh_vong(a):
    F = dac_trung(a.video)
    den = min(a.den, len(F) - 1)
    F = F[a.tu:den + 1]
    n = len(F)
    dong = np.mean([np.abs(F[i] - F[i + 1]).mean() for i in range(n - 1)])
    kq = []
    for P in range(a.min, min(a.max, n - 2) + 1):
        tb = np.mean([np.abs(F[i] - F[i + P]).mean() for i in range(n - P)])
        kq.append((tb, P))
    tot = min(kq)[0]
    # Chỉ xét chu kỳ có độ lặp gần tốt nhất, rồi chấm chỗ nối: cả hình (khung S với S+P)
    # lẫn hướng chuyển động (khung S+1 với S+P+1), để vòng lặp không bị giật ở chỗ nối.
    ung = []
    for tb, P in kq:
        if tb > tot * 1.25:
            continue
        best = None
        for s in range(n - P - 1):
            noi = (np.abs(F[s] - F[s + P]).mean() + np.abs(F[s + 1] - F[s + P + 1]).mean()) / 2
            if best is None or noi < best[0]:
                best = (noi, s)
        if best:
            ung.append((best[0], P, best[1] + a.tu, tb))
    ung.sort()
    print(f'Độ chuyển động trung bình giữa 2 khung liền nhau: {dong:.4f}')
    print('Ứng viên tốt nhất trước (P = số khung một vòng, S = khung bắt đầu):')
    for noi, P, S, tb in ung[:6]:
        danh_gia = 'liền' if noi < dong * .5 else ('tạm' if noi < dong else 'giật')
        print(f'  P={P:3d}  S={S:3d}  lỗi nối={noi:.4f} ({danh_gia})  độ lặp={tb:.4f}')
    print('Xuất vòng lặp: --tu S --den S+P-buoc. Nếu độ chuyển động rất nhỏ (< 0.002) video gần như đứng yên.')


# ---------------------------------------------------------------- lệnh xuất
def lenh_xuat(a):
    w, h, fps_goc, n = thong_tin(a.video)
    chon = list(range(a.tu, a.den + 1, a.buoc))
    if not chon:
        sys.exit('Không có khung nào: kiểm tra --tu, --den, --buoc.')
    fr = [tach_nen(f) for f in doc_khung(a.video, w, h, chon)]

    # Điểm neo lấy theo khung đầu: x = tâm khối lượng, y = đáy con vật
    al0 = fr[0][..., 3].astype(np.float32)
    ys, xs = np.nonzero(al0 > 128)
    if len(ys) == 0:
        sys.exit('Khung đầu trống sau khi tách nền: video có đúng nền xanh không?')
    day, dinh = ys.max(), ys.min()
    tam_x = float((np.arange(w)[None, :] * al0).sum() / al0.sum())
    cao_goc = day - dinh

    # Một khung cắt chung cho mọi ảnh để giữ nguyên chuyển động nhấp nhô
    gop = np.max([f[..., 3] for f in fr], 0)
    ys, xs = np.nonzero(gop > 8)
    p = 8
    x0, x1 = max(0, xs.min() - p), min(w, xs.max() + p)
    y0, y1 = max(0, ys.min() - p), min(h, max(ys.max(), day) + p)
    k = a.cao / cao_goc
    W, H = round((x1 - x0) * k), round((y1 - y0) * k)

    os.makedirs(a.ra_thu_muc, exist_ok=True)
    # Xóa ảnh cũ của clip này (nếu xuất lại với ít khung hơn)
    for f in os.listdir(a.ra_thu_muc):
        if f.startswith(a.ten + '_') and f[len(a.ten) + 1:-4].isdigit() and f.endswith('.png'):
            os.remove(os.path.join(a.ra_thu_muc, f))
    anh = []
    for i, f in enumerate(fr):
        im = Image.fromarray(f).crop((x0, y0, x1, y1)).resize((W, H), Image.LANCZOS)
        im.save(os.path.join(a.ra_thu_muc, f'{a.ten}_{i:02d}.png'), optimize=True)
        anh.append(im)

    fps = round(fps_goc / a.buoc, 2)
    clip = {'ten': a.ten, 'n': len(anh), 'fps': fps,
            'px': round((tam_x - x0) / (x1 - x0), 4),
            'py': round(1 - (day - y0) / (y1 - y0), 4),
            'cao': round(cao_goc * k, 1), 'ra': a.ra,
            'nguon': os.path.basename(a.video), 'khung': [a.tu, a.den, a.buoc]}

    # Gộp vào file json: { "clips": [ ... ] } — JsonUtility của Unity đọc được dạng này
    data = {'clips': []}
    if os.path.exists(a.json):
        with open(a.json, encoding='utf-8') as fh:
            data = json.load(fh)
    data['clips'] = [c for c in data.get('clips', []) if c.get('ten') != a.ten] + [clip]
    data['clips'].sort(key=lambda c: c['ten'])
    with open(a.json, 'w', encoding='utf-8') as fh:
        json.dump(data, fh, ensure_ascii=False, indent=1)

    # Kiểm tra chỗ nối vòng lặp: khung cuối so với khung đầu
    arr = [np.asarray(im, np.float32) / 255 for im in anh]
    buoc_tb = np.mean([np.abs(arr[i] - arr[i + 1]).mean() for i in range(len(arr) - 1)]) if len(arr) > 1 else 0
    noi = np.abs(arr[-1] - arr[0]).mean()
    ty_le = noi / buoc_tb if buoc_tb > 0 else 0
    danh_gia = 'liền' if ty_le < 1.5 else ('tạm' if ty_le < 2.5 else 'giật')
    print(f'{a.ten}: {len(anh)} khung {W}x{H}, {fps} fps, neo ({clip["px"]}, {clip["py"]}), cao {clip["cao"]} px')
    print(f'  Chỗ nối khung cuối -> khung đầu lệch gấp {ty_le:.2f} lần một bước bình thường ({danh_gia}). '
          'Chỉ cần quan tâm với clip lặp (di chuyển, bay).')

    if a.xem_truoc:
        cot = min(len(anh), 8)
        hang = (len(anh) + cot - 1) // cot
        tam = Image.new('RGBA', (cot * W, hang * H), GIAY)
        ve = ImageDraw.Draw(tam)
        for i, im in enumerate(anh):
            x, y = (i % cot) * W, (i // cot) * H
            tam.alpha_composite(im, (x, y))
            px, py = x + clip['px'] * W, y + (1 - clip['py']) * H
            ve.line((px, y, px, y + H), fill=(184, 52, 42, 255))         # đường neo dọc
            ve.line((x, py, x + W, py), fill=(184, 52, 42, 255))         # đường đáy
            ve.text((x + 4, y + 4), str(i), fill=(0, 0, 0, 255))
        tam.save(a.xem_truoc)
        print('Ảnh xem trước:', a.xem_truoc)


def main():
    ap = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    sub = ap.add_subparsers(dest='lenh', required=True)
    x = sub.add_parser('xem'); x.add_argument('video'); x.add_argument('anh_ra'); x.add_argument('--buoc', type=int, default=4)
    v = sub.add_parser('vong'); v.add_argument('video')
    v.add_argument('--min', type=int, default=8); v.add_argument('--max', type=int, default=96)
    v.add_argument('--tu', type=int, default=0); v.add_argument('--den', type=int, default=10 ** 6)
    e = sub.add_parser('xuat'); e.add_argument('video'); e.add_argument('--ten', required=True)
    e.add_argument('--tu', type=int, required=True); e.add_argument('--den', type=int, required=True)
    e.add_argument('--buoc', type=int, default=2); e.add_argument('--cao', type=int, default=256)
    e.add_argument('--ra', type=int, default=-1, help='chỉ số khung ra đòn trong clip (clip đánh), -1 nếu không có')
    e.add_argument('--ra-thu-muc', default='Assets/Resources/YeuMa')
    e.add_argument('--json', default='Assets/Resources/YeuMa/hoat_anh_yeuma.json')
    e.add_argument('--xem-truoc', default='')
    a = ap.parse_args()
    {'xem': lenh_xem, 'vong': lenh_vong, 'xuat': lenh_xuat}[a.lenh](a)


if __name__ == '__main__':
    main()
