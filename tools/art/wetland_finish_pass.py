"""D-227 East Wetland finish: S0 (drained) / S2 (water back) / S3 (sedges) / boardwalk plates registered to BASE (S4,
flourishing); boardwalk overlay cut from the registered boardwalk plate by difference. Reuses settlement_finish_pass helpers. OpenCV/numpy.
Usage: wetland_finish_pass.py <raw_dir> <out_dir>"""
import sys, os, importlib.util, numpy as np, cv2
R, O = sys.argv[1], sys.argv[2]
here = os.path.dirname(os.path.abspath(__file__))
src = open(os.path.join(here, "settlement_finish_pass.py")).read().split("os.makedirs(O, exist_ok=True)")[0]
ns = {"__name__": "sfp", "sys": sys}; sys_argv = sys.argv; sys.argv = [sys_argv[0], R, O]; exec(compile(src, "settlement_finish_pass.py", "exec"), ns); sys.argv = sys_argv
pal_pull, grain, load, register = ns["pal_pull"], ns["grain"], ns["load"], ns["register"]
os.makedirs(O, exist_ok=True)
base = load("EW-ENV-BASE-01"); s0 = register(base, load("EW-ENV-S0-01")); s2 = register(base, load("EW-ENV-S2-02")); s3 = register(base, load("EW-ENV-S3-01"))
bw = register(base, load("EW-BOARDWALK-01"))
def fin(x): return grain(pal_pull(x, .25))
def save_rgb(name, rgb): cv2.imwrite(f"{O}/{name}.png", cv2.cvtColor(fin(rgb), cv2.COLOR_RGB2BGR))
save_rgb("wetland_ground_S0", s0); save_rgb("wetland_ground_S2", s2); save_rgb("wetland_ground_S3", s3); save_rgb("wetland_ground_S4", base)
def lab(x): return cv2.cvtColor(cv2.GaussianBlur(x,(0,0),1.5), cv2.COLOR_RGB2LAB).astype(float)
def save_rgba(name, src_rgb, a):
    rgba = np.dstack([fin(src_rgb), a.clip(0,255).astype(np.uint8)])
    keep = cv2.dilate((rgba[..., 3] > 0).astype(np.uint8), np.ones((13, 13), np.uint8)) > 0
    rgba[~keep] = 0
    cv2.imwrite(f"{O}/{name}.png", cv2.cvtColor(rgba, cv2.COLOR_RGBA2BGRA), [cv2.IMWRITE_PNG_COMPRESSION, 9])
    print(name, "alpha px", int((a > 12).sum()))
# --- boardwalk: difference between the boardwalk plate and BASE.
d = np.sqrt(((lab(bw)-lab(base))**2).sum(-1))
m = (d > 20).astype(np.uint8) * 255
m = cv2.morphologyEx(m, cv2.MORPH_OPEN, cv2.getStructuringElement(cv2.MORPH_ELLIPSE,(5,5)))
m = cv2.morphologyEx(m, cv2.MORPH_CLOSE, cv2.getStructuringElement(cv2.MORPH_ELLIPSE,(17,17)))
n_, lbl, st, _ = cv2.connectedComponentsWithStats(m, 8)
keep = st[:, cv2.CC_STAT_AREA] > 4000; keep[0] = False
m = (keep[lbl] * 255).astype(np.uint8)
save_rgba("wetland_boardwalk_B", bw, cv2.GaussianBlur(m.astype(float), (0,0), 1.6))
