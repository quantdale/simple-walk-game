"""D-226 Millbrook Settlement finish: S0/S2 registered to BASE (S4), workshop/well/market overlays cut from BASE
over the S2 plate, villager + ledger chroma-key via green_key_finish.py. OpenCV/numpy.
Usage: settlement_finish_pass.py <raw_dir> <out_dir>"""
import sys, os, numpy as np, cv2
R, O = sys.argv[1], sys.argv[2]
PAL = ["F5EBDD","3D4038","A89B88","858D72","83A878","527A5B","83B8C4","E5BA69","CB866C","DDA8AA","5A3E2B","3F6248","8E5240","C4BCAC","7A8070"]
P = np.array([[int(h[i:i+2],16) for i in (0,2,4)] for h in PAL], float)
def pal_pull(rgb, k):
    f = rgb.reshape(-1,3).astype(float); d = ((f[:,None,:]-P[None])**2).sum(-1)
    return np.clip(f*(1-k)+P[d.argmin(1)]*k,0,255).reshape(rgb.shape).astype(np.uint8)
def grain(rgb, amp=0.04, seed=13):
    g = cv2.GaussianBlur(np.random.default_rng(seed).normal(0,1,rgb.shape[:2]),(0,0),0.8)
    return np.clip(rgb.astype(float)*(1+amp*g[...,None]),0,255).astype(np.uint8)
def load(n): return cv2.cvtColor(cv2.imread(f"{R}/{n}.jpg"), cv2.COLOR_BGR2RGB)
dis = cv2.DISOpticalFlow_create(cv2.DISOPTICAL_FLOW_PRESET_MEDIUM)
def smooth_flow(a, b, sigma=25):
    ga, gb = [cv2.equalizeHist(cv2.cvtColor(x, cv2.COLOR_RGB2GRAY)) for x in (a, b)]
    return cv2.GaussianBlur(dis.calc(ga, gb, None), (0,0), sigma)
def warp(img, flow):
    h, w = flow.shape[:2]; gx, gy = np.meshgrid(np.arange(w), np.arange(h))
    return cv2.remap(img, (gx+flow[...,0]).astype(np.float32), (gy+flow[...,1]).astype(np.float32), cv2.INTER_LINEAR, borderMode=cv2.BORDER_REFLECT)
def register(master, raw):
    f = smooth_flow(master, raw, 8)
    ys, xs = np.mgrid[200:1200:20, 20:700:20]; src = np.stack([xs.ravel(), ys.ravel()], 1).astype(np.float32)
    M, _ = cv2.estimateAffinePartial2D(src, src + f[ys.ravel(), xs.ravel()], method=cv2.RANSAC, ransacReprojThreshold=3)
    out = cv2.warpAffine(raw, M, (720, 1280), flags=cv2.INTER_LINEAR | cv2.WARP_INVERSE_MAP, borderMode=cv2.BORDER_REFLECT)
    return warp(out, smooth_flow(master, out, 40))
os.makedirs(O, exist_ok=True)
base = load("MS-ENV-BASE-01"); s0 = register(base, load("MS-ENV-S0-01")); s2 = register(base, load("MS-ENV-S2-01"))
def save_rgb(name, rgb): cv2.imwrite(f"{O}/{name}.png", cv2.cvtColor(grain(pal_pull(rgb, .25)), cv2.COLOR_RGB2BGR))
save_rgb("settlement_ground_S0", s0); save_rgb("settlement_ground_S2", s2); save_rgb("settlement_ground_S4", base)
def lab(x): return cv2.cvtColor(cv2.GaussianBlur(x,(0,0),1.5), cv2.COLOR_RGB2LAB).astype(float)
# Building silhouettes (core, always replaced) and ROI (diff allowed) in 720x1280 art space.
CORE = {
 "W1": [(512,520),(600,490),(668,430),(700,445),(720,500),(720,800),(520,790),(512,640)],
 "P2": [(372,690),(440,690),(456,790),(412,830),(362,810),(356,760)],
 "M3": [(20,520),(90,410),(270,398),(312,520),(300,640),(150,650),(60,620)],
}
ROI = {
 "W1": [(480,410),(720,400),(720,830),(480,830)],
 "P2": [(340,660),(475,660),(475,850),(340,850)],
 "M3": [(0,380),(330,370),(330,670),(0,670)],
}
UNLIT_LANTERNS = [(316, 551), (497, 676)]
NAMES = {"W1": "settlement_workshop_W1", "P2": "settlement_well_P2", "M3": "settlement_market_M3"}
for g in CORE:
    roi = np.zeros((1280,720), np.uint8); cv2.fillPoly(roi, [np.int32(ROI[g])], 255)
    core = np.zeros((1280,720), np.uint8); cv2.fillPoly(core, [np.int32(CORE[g])], 255)
    d = np.sqrt(((lab(base)-lab(s2))**2).sum(-1))
    m = (((d > 22) & (roi > 0)) | (core > 0)).astype(np.uint8) * 255
    m = cv2.morphologyEx(m, cv2.MORPH_CLOSE, cv2.getStructuringElement(cv2.MORPH_ELLIPSE,(15,15)))
    m = cv2.morphologyEx(m, cv2.MORPH_OPEN, cv2.getStructuringElement(cv2.MORPH_ELLIPSE,(7,7)))
    n_, lbl, st, _ = cv2.connectedComponentsWithStats(m, 8)
    keep = np.zeros(n_, bool); keep[np.unique(lbl[core > 0])] = True; keep[0] = False
    m = (keep[lbl] * 255).astype(np.uint8)
    # Street lanterns stay dark until power (arc 4): punch them out so the S2 plate's unlit lantern shows.
    for (lx, ly) in UNLIT_LANTERNS: cv2.circle(m, (lx, ly), 24, 0, -1)
    a = cv2.GaussianBlur(m.astype(float), (0,0), 2.5)
    a *= cv2.GaussianBlur(cv2.erode(roi, np.ones((21,21),np.uint8)).astype(float)/255, (0,0), 6)
    rgba = np.dstack([grain(pal_pull(base, .25)), a.clip(0,255).astype(np.uint8)])
    keep = cv2.dilate((rgba[..., 3] > 0).astype(np.uint8), np.ones((13, 13), np.uint8)) > 0   # bilinear bleed margin
    rgba[~keep] = 0
    cv2.imwrite(f"{O}/{NAMES[g]}.png", cv2.cvtColor(rgba, cv2.COLOR_RGBA2BGRA), [cv2.IMWRITE_PNG_COMPRESSION, 9])
    print(g, "alpha px", int((a > 12).sum()))
