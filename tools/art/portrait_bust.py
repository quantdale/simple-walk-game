"""D-228: crop a dialogue portrait bust from a chroma-keyed full-body cut-out (Eli's expression plates are keyed
independently with green_key_finish.py + dark_key_pocket_clean.py, so no cross-plate face blending is needed).
Usage: portrait_bust.py <cutout.png> <out.png> [bust_fraction=0.27]"""
import sys, numpy as np, cv2
src, out = sys.argv[1], sys.argv[2]
frac = float(sys.argv[3]) if len(sys.argv) > 3 else 0.27
b = cv2.imread(src, cv2.IMREAD_UNCHANGED)
ys, xs = np.where(b[..., 3] > 8)
y0, y1 = int(ys.min()), int(ys.max()) + 1
y1b = y0 + int((y1 - y0) * frac)
cols = np.where((b[y0:y1b, :, 3] > 8).any(0))[0]
x0, x1 = int(cols.min()), int(cols.max()) + 1
bust = b[y0:y1b, x0:x1]
h, w = bust.shape[:2]
p = np.zeros((((h + 3) // 4) * 4, ((w + 3) // 4) * 4, 4), np.uint8); p[:h, :w] = bust
cv2.imwrite(out, p); print(out, p.shape)
