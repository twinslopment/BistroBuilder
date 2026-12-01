"""Seamless pearl limestone porcelain floor: 3x3 tiles of 60 cm in one 2048 px texture (1.8 m)."""
import numpy as np
from PIL import Image

N = 2048
TILES = 3
rng = np.random.default_rng(20261118)

def spectral(n, beta, seed, fmin=1, fmax=None):
    r = np.random.default_rng(seed)
    fx = np.fft.fftfreq(n) * n
    kx, ky = np.meshgrid(fx, fx)
    k = np.sqrt(kx**2 + ky**2)
    k[0, 0] = 1
    amp = k ** (-beta / 2)
    amp[k < fmin] = 0
    if fmax: amp *= np.exp(-(k / fmax) ** 2)
    ph = r.standard_normal((n, n)) + 1j * r.standard_normal((n, n))
    f = np.real(np.fft.ifft2(amp * ph))
    f -= f.mean(); f /= f.std() + 1e-9
    return f.astype(np.float32)

def warp(field, dx, dy, s):
    n = field.shape[0]
    y, x = np.mgrid[0:n, 0:n].astype(np.float32)
    xs = (x + dx * s) % n; ys = (y + dy * s) % n
    x0 = np.floor(xs).astype(int) % n; y0 = np.floor(ys).astype(int) % n
    fx = xs - x0; fy = ys - y0; x1 = (x0 + 1) % n; y1 = (y0 + 1) % n
    return (field[y0, x0] * (1-fx)*(1-fy) + field[y0, x1]*fx*(1-fy) + field[y1, x0]*(1-fx)*fy + field[y1, x1]*fx*fy)

print("noise...")
clouds = spectral(N, 3.2, 1, fmin=2)          # large tonal patches
mid    = spectral(N, 2.6, 2, fmin=4)
grain  = spectral(N, 0.6, 3, fmin=60)         # fine mineral grain
micro  = spectral(N, 0.2, 4, fmin=300)
wx = spectral(N, 3.0, 5, fmin=3, fmax=50); wy = spectral(N, 3.0, 6, fmin=3, fmax=50)
vein_base = spectral(N, 2.9, 7, fmin=3, fmax=40)
vein2_base = spectral(N, 2.6, 8, fmin=6, fmax=70)
light_base = spectral(N, 3.0, 9, fmin=3)

# Per-tile roll so each 60 cm tile is its own "print"
tp = N / TILES
yy, xx = np.mgrid[0:N, 0:N]
tile_ix = np.minimum((xx / tp).astype(int), TILES-1)
tile_iy = np.minimum((yy / tp).astype(int), TILES-1)
tile_id = tile_iy * TILES + tile_ix

def per_tile(field, seed):
    r = np.random.default_rng(seed)
    out = np.empty_like(field)
    for t in range(TILES*TILES):
        sh = r.integers(0, N, 2)
        rolled = np.roll(field, tuple(sh), axis=(0, 1))
        if r.random() < .5: rolled = rolled.T
        m = tile_id == t
        out[m] = rolled[m]
    return out

print("veins...")
def gradmag(f):
    gx=(np.roll(f,-1,1)-np.roll(f,1,1))*.5; gy=(np.roll(f,-1,0)-np.roll(f,1,0))*.5
    return np.sqrt(gx*gx+gy*gy)+1e-6
def line_field(f, width):
    g=gradmag(f); g=np.maximum(g, np.median(g)*.9)
    d=np.abs(f)/g            # ~pixel distance to the zero isoline
    return np.exp(-(d/width)**2), np.sign(f)
vw = warp(vein_base, wx, wy, 70)
l1, side1 = line_field(vw, 1.7)
m1 = np.clip(spectral(N, 3.0, 10, fmin=2)*1.2 + .35, 0, 1)
veins = l1 * m1
halo1 = np.exp(-(np.abs(vw)/np.maximum(gradmag(vw),np.median(gradmag(vw))*.9)/3.5)**2) * m1 * (side1>0)
v2 = warp(vein2_base, wy, wx, 45)
l2, side2 = line_field(v2, 1.2)
m2 = np.clip(spectral(N, 3.0, 12, fmin=2)*1.2 - .2, 0, 1)
veins2 = l2 * m2
terrace = np.clip(vw*3,-1,1) * m1 * .5 + np.clip(v2*3,-1,1)*m2*.3
frag = np.clip(spectral(N, 2.2, 31, fmin=8, fmax=160)*1.1+.95, 0, 1)
frag2 = np.clip(spectral(N, 2.2, 32, fmin=8, fmax=160)*1.1+.6, 0, 1)
veins = veins*frag; veins2 = veins2*frag2
rough = 1-np.abs(warp(spectral(N, 2.9, 33, fmin=3), wx, wy, 70))
fossil = np.clip((rough-.88)/.12,0,1)**.8 * np.clip(spectral(N, 3.0, 34, fmin=2, fmax=30)*1.2-.3,0,1)
fossil = per_tile(fossil, 35)
veins = per_tile(veins, 11); veins2 = per_tile(veins2, 13)
halo1 = per_tile(halo1, 11); terrace = per_tile(terrace, 11)
lightp = np.clip((warp(light_base, wx, wy, 60) - .55) / .9, 0, 1) ** 1.3
lightp = per_tile(lightp, 14)
cl = per_tile(clouds, 15)
md = per_tile(mid, 16)

# Pores / speckles (periodic splats)
print("pores...")
pores = np.zeros((N, N), np.float32); specks = np.zeros((N, N), np.float32)
def splat(buf, count, rmin, rmax, val):
    pts = rng.integers(0, N, (count, 2)); rad = rng.uniform(rmin, rmax, count)
    for (py, px), r in zip(pts, rad):
        R = int(np.ceil(r)) + 1
        ys = np.arange(py - R, py + R + 1) % N; xs = np.arange(px - R, px + R + 1) % N
        gy, gx = np.meshgrid(np.arange(-R, R+1), np.arange(-R, R+1), indexing='ij')
        d = np.sqrt(gx**2 + gy**2) / r
        a = np.clip(1 - d, 0, 1) ** .7 * val * rng.uniform(.5, 1)
        buf[np.ix_(ys, xs)] = np.maximum(buf[np.ix_(ys, xs)], a)
splat(pores, 9000, .6, 1.8, 1.0)
splat(pores, 900, 1.5, 3.2, .8)
splat(specks, 6000, .5, 1.5, 1.0)

pit = spectral(N, 1.2, 21, fmin=40)
pitmask = np.clip(spectral(N, 3.0, 22, fmin=3)*.9-.1,0,1)
pits = np.clip((pit-1.6)/.8,0,1)*pitmask
pores = np.maximum(pores, pits*.5)
# ---- Albedo ----
print("albedo...")
base = np.array([201, 195, 182], np.float32) / 255      # pearl beige-grey
warmc = np.array([208, 200, 185], np.float32) / 255
coolc = np.array([200, 195, 185], np.float32) / 255
lightc = np.array([224, 220, 210], np.float32) / 255
veinc = np.array([150, 141, 126], np.float32) / 255
vein2c = np.array([170, 162, 148], np.float32) / 255
porec = np.array([150, 142, 127], np.float32) / 255

t = (np.tanh(cl * .7) * .5 + .5)[..., None]
col = coolc * (1 - t) + warmc * t
col = col * (1 + md[..., None] * .018 + grain[..., None] * .028 + micro[..., None] * .02)
col = col * (1 - lightp[..., None] * .3) + lightc * lightp[..., None] * .3
col = col * (1 + terrace[..., None] * .022)
col = col * (1 - halo1[..., None] * .12) + lightc * halo1[..., None] * .12
col = col * (1 - veins[..., None] * .5) + veinc * veins[..., None] * .5
col = col * (1 - veins2[..., None] * .3) + vein2c * veins2[..., None] * .3
col = col * (1 - pores[..., None] * .45) + porec * pores[..., None] * .45
col = col * (1 - fossil[..., None]*.28) + porec*fossil[..., None]*.28
col = col * (1 - specks[..., None] * .25) + lightc * specks[..., None] * .25

# per-tile tone shade (rectified porcelain batches vary a touch)
shade = np.random.default_rng(17).uniform(-.018, .018, TILES*TILES)
col *= (1 + shade[tile_id])[..., None]

# Grout lines (~2.5 mm) + soft edge
lx = (xx % tp); ly = (yy % tp)
dist = np.minimum(np.minimum(lx, tp - lx), np.minimum(ly, tp - ly)).astype(np.float32)
GW = 1.6
grout = np.clip((GW + .8 - dist) / 1.0, 0, 1)
edge = np.clip((5.0 - dist) / 3.4, 0, 1) * (1 - grout)
groutc = np.array([168, 163, 152], np.float32) / 255
col = col * (1 - edge[..., None] * .05)
col = col * (1 - grout[..., None]) + groutc * (1 + grain[..., None] * .03) * grout[..., None]
col = col * (np.array([203.0, 196.5, 185.5], np.float32)/255 / col.reshape(-1,3).mean(0))
col = np.clip(col, 0, 1)
Image.fromarray((col * 255 + .5).astype(np.uint8)).save("out/finish_floor_pearlstone.png", optimize=True)

# ---- Height -> normal (OpenGL Y+) ----
print("normal...")
h = (grain * .35 + micro * .25 + md * .5 - pores * 3.0 - fossil*1.2 - veins * 1.2 - veins2*.6 + terrace*.6 + lightp * .25)
bevel = np.clip(dist / 4.0, 0, 1) ** .5
h = h * bevel - grout * 4.0 + (bevel - 1) * 2.0
k = 0.22
gx = (np.roll(h, -1, 1) - np.roll(h, 1, 1)) * .5 * k
gy = (np.roll(h, -1, 0) - np.roll(h, 1, 0)) * .5 * k
nrm = np.stack([-gx, gy, np.ones_like(h)], -1)   # image rows go down; Unity V goes up
nrm /= np.linalg.norm(nrm, axis=-1, keepdims=True)
Image.fromarray(((nrm * .5 + .5) * 255 + .5).astype(np.uint8)).save("out/finish_floor_pearlstone_normal.png", optimize=True)
np.save("out/height.npy", h.astype(np.float32))
print("done")
for nm,a in [('veins',veins),('veins2',veins2),('halo1',halo1),('pits',pits),('pores',pores),('lightp',lightp),('terrace',terrace)]:
    print(nm, float(a.mean()), float((a>.3).mean()))
