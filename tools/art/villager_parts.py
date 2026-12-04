"""D-226: split a cut-out character into head + body parts for the cut-out idle (Millbrook villager; D-228 Eli). OpenCV/numpy.
Usage: villager_parts.py <body.png> <out_dir> [name=villager] [neck_fraction=0.255]"""
import sys, json, numpy as np, cv2
M, O = sys.argv[1:3]
NAME = sys.argv[3] if len(sys.argv) > 3 else "villager"
NECK_F = float(sys.argv[4]) if len(sys.argv) > 4 else 0.255
b = cv2.imread(M, cv2.IMREAD_UNCHANGED)
b = np.pad(b, ((0, (-b.shape[0]) % 4), (0, (-b.shape[1]) % 4), (0, 0)), mode='constant')
H, W = b.shape[:2]; alpha = b[..., 3]
NECK = int(H * NECK_F)                       # chin line (spectacled face ends ~25% down a 3-heads figure)
ys, xs = np.where(alpha[:NECK] > 8); cx = int(np.median(xs))
hx0, hx1 = int(xs.min()), int(xs.max() + 1)
head = np.zeros((H, W), np.uint8)
cv2.fillPoly(head, [np.int32([(hx0, 0), (hx1, 0), (hx1, NECK - 30), (cx + int(W * .09), NECK + 14), (cx - int(W * .09), NECK + 14), (hx0, NECK - 30)])], 255)
head = cv2.dilate(head & ((alpha > 0) * 255).astype(np.uint8), np.ones((5, 5), np.uint8)) & ((alpha > 0) * 255).astype(np.uint8)
yy, xx = np.where(head > 0); x0, x1, y0, y1 = int(xx.min()), int(xx.max() + 1), int(yy.min()), int(yy.max() + 1)
pw, ph = ((x1 - x0 + 3) // 4) * 4, ((y1 - y0 + 3) // 4) * 4
p = b.copy(); p[..., 3] = np.minimum(alpha, head)
rgb = cv2.copyMakeBorder(p[y0:y1, x0:x1, :3], 0, ph - (y1 - y0), 0, pw - (x1 - x0), cv2.BORDER_REPLICATE)
aa = cv2.copyMakeBorder(p[y0:y1, x0:x1, 3], 0, ph - (y1 - y0), 0, pw - (x1 - x0), cv2.BORDER_CONSTANT, value=0)
cv2.imwrite(f"{O}/{NAME}_part_head.png", np.dstack([rgb, aa]))
# body keeps the neck under the head (no see-through gap while the head tilts)
core = cv2.erode(head, np.ones((9, 9), np.uint8)); core[NECK - 40:, :] = 0
body = b.copy(); body[..., 3] = np.where(core > 0, 0, alpha)
cv2.imwrite(f"{O}/{NAME}_part_body.png", body)
out = {"canvas": [W, H], "head": {"x": x0, "y": y0, "w": x1 - x0, "h": y1 - y0, "pivot": [cx, NECK], "tex": [pw, ph]}}
json.dump(out, open(f"{O}/{NAME}_parts.json", "w"), indent=1); print(json.dumps(out))
