"""D-228 Ridge Observatory finish: S0 (abandoned) / S2 (dome refitted, working) plates registered to BASE (S4, restored
evening with survey pennants). Reuses settlement_finish_pass helpers. OpenCV/numpy.
Usage: observatory_finish_pass.py <raw_dir> <out_dir>"""
import sys, os, numpy as np, cv2
R, O = sys.argv[1], sys.argv[2]
here = os.path.dirname(os.path.abspath(__file__))
src = open(os.path.join(here, "settlement_finish_pass.py")).read().split("os.makedirs(O, exist_ok=True)")[0]
ns = {"__name__": "sfp", "sys": sys}; sys_argv = sys.argv; sys.argv = [sys_argv[0], R, O]; exec(compile(src, "settlement_finish_pass.py", "exec"), ns); sys.argv = sys_argv
pal_pull, grain, load, register = ns["pal_pull"], ns["grain"], ns["load"], ns["register"]
os.makedirs(O, exist_ok=True)
base = load("RO-ENV-BASE-01"); s0 = register(base, load("RO-ENV-S0-01")); s2 = register(base, load("RO-ENV-S2-01"))
def fin(x): return grain(pal_pull(x, .25))
for name, rgb in [("observatory_ground_S0", s0), ("observatory_ground_S2", s2), ("observatory_ground_S4", base)]:
    cv2.imwrite(f"{O}/{name}.png", cv2.cvtColor(fin(rgb), cv2.COLOR_RGB2BGR)); print(name, rgb.shape)
