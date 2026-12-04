"""D-226: remove enclosed chroma-key pockets of ANY brightness (dark #007000-style generator keys escape the
bright-only D-225 cleaner, e.g. inside a basket handle) and despill the 2px ring. In place.
Usage: dark_key_pocket_clean.py <rgba.png>..."""
import sys, numpy as np, cv2
def dark_key_mask(bgra):
    b, g, r = [bgra[..., i].astype(int) for i in range(3)]
    mx = np.maximum(np.maximum(r, g), b); mn = np.minimum(np.minimum(r, g), b)
    sat = np.where(mx == 0, 0, (mx - mn) / np.maximum(mx, 1))
    return (g > r + 60) & (g > b + 60) & (sat >= 0.70) & (g >= 60) & (bgra[..., 3] > 12)
def clean(bgra):
    k = dark_key_mask(bgra)
    if not k.any(): return bgra, 0
    ring = cv2.dilate(k.astype(np.uint8), np.ones((5, 5), np.uint8)) > 0
    out = bgra.copy(); out[k, 3] = 0
    b, g, r = [out[..., i].astype(int) for i in range(3)]
    ring3 = cv2.dilate(k.astype(np.uint8), np.ones((7, 7), np.uint8)) > 0
    out[ring3 & ~k & (g > r + 12) & (g > b + 12), 3] = 0               # drop the greenish halo of the pocket
    out[..., 1] = np.where(ring, np.minimum(g, np.maximum(r, b) + 10), g).astype(np.uint8)
    return out, int(k.sum())
if __name__ == "__main__":
    for p in sys.argv[1:]:
        im = cv2.imread(p, cv2.IMREAD_UNCHANGED); o, n = clean(im)
        if n: cv2.imwrite(p, o)
        print(n, p)
