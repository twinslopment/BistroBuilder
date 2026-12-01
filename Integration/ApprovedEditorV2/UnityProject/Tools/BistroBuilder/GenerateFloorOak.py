"""Light-oak floor family for Bistro Builder. Each texture is seamless and covers 2.0 x 2.0 m
(1024 px/m at 2048 px). Planks run along V (image rows = length). Outputs albedo + OpenGL normal."""
import sys, numpy as np
from PIL import Image

N = 2048; SIZE = 2.0; PPM = N / SIZE
yy, xx = np.mgrid[0:N, 0:N].astype(np.float32)
U = (xx + .5) / PPM          # metres across planks
V = (yy + .5) / PPM          # metres along planks

def spectral(seed, beta, fmin=1, fmax=None, ax=1.0, ay=1.0):
    r = np.random.default_rng(seed)
    f = np.fft.fftfreq(N) * N
    kx, ky = np.meshgrid(f, f)
    k = np.sqrt((kx * ax) ** 2 + (ky * ay) ** 2); k[0, 0] = 1
    amp = k ** (-beta / 2); amp[k < fmin] = 0
    if fmax: amp *= np.exp(-(k / fmax) ** 2)
    ph = r.standard_normal((N, N)) + 1j * r.standard_normal((N, N))
    out = np.real(np.fft.ifft2(amp * ph)).astype(np.float32)
    out -= out.mean(); out /= out.std() + 1e-9
    return out

def columns(widths):
    edges = np.concatenate([[0], np.cumsum(widths)]); edges *= SIZE / edges[-1]
    return edges

def layout(rng, edges, lmin, lmax):
    """Per column a periodic partition of [0, SIZE) into planks with a random offset."""
    planks = []
    for c in range(len(edges) - 1):
        off = rng.uniform(0, SIZE); pos = 0.0; lens = []
        while pos < SIZE - 1e-6:
            l = rng.uniform(lmin, lmax)
            if SIZE - pos - l < lmin * .6: l = SIZE - pos
            lens.append(l); pos += l
        start = off
        for l in lens:
            planks.append(dict(c=c, u0=edges[c], u1=edges[c + 1], v0=start % SIZE, L=l)); start += l
    return planks

def plank_coords(p):
    vrel = (V - p['v0']) % SIZE
    m = (U >= p['u0']) & (U < p['u1']) & (vrel < p['L'])
    return m, U - p['u0'], vrel

def wood(rng, p, m, u, v, ring=.011, flat=True, knots=0, contrast=1.0, straight=False, pore_w=.09, knot_scale=1.0):
    """Returns grain value g in [0,1] (1 = latewood/dark), pore mask, knot darkness for one plank."""
    w = p['u1'] - p['u0']; uu = u[m]; vv = v[m]
    nwarp = rolled(warpf, rng)[m]
    ph = rng.uniform(0, 6.28, 6)
    if straight:
        uc = rng.uniform(-.6, -.3) if rng.random() < .5 else rng.uniform(w + .3, w + .6)
        h0 = rng.uniform(.04, .12)
    else:
        uc = rng.uniform(.25 * w, .75 * w); h0 = rng.uniform(.005, .03)
    slope = rng.uniform(-.05, .05)
    h = h0 + slope * vv + .012 * np.sin(vv * rng.uniform(1.2, 2.6) + ph[0]) + .004 * np.sin(vv * 6.1 + ph[1])
    du = (uu - uc) * (1 + .12 * np.sin(vv * 2.3 + ph[2])) + .004 * np.sin(vv * 9 + ph[3]) + .0015 * np.sin(vv * 23 + ph[4]) + .0015 * nwarp
    r = np.sqrt(du ** 2 + h ** 2)
    kn = np.zeros_like(uu)
    for _ in range(knots):
        ku = rng.uniform(.15 * w, .85 * w); kv = rng.uniform(.1, p['L'] - .1) if p['L'] > .3 else p['L'] / 2
        kr = rng.uniform(.006, .016) * knot_scale
        d = np.sqrt(((uu - ku) * 1.0) ** 2 + ((vv - kv) * .55) ** 2)
        r = r + .018 * np.exp(-(d / (kr * 2.6)) ** 2)          # grain flows around the knot
        core = np.clip(1 - d / kr, 0, 1)
        ringk = .5 + .5 * np.sin(d / kr * 18)
        hard = np.clip((1 - d / kr) * 4, 0, 1)                  # crisp knot edge
        rim = np.exp(-((d / kr - 1) / .12) ** 2) * .35          # dark rim where the branch met the board
        kn = np.maximum(kn, np.maximum(hard * (.7 + .3 * ringk) * (.75 + .25 * core), rim))
    q = r / ring
    q = q + .35 * np.sin(q * .73 + ph[5]) + .18 * np.sin(q * 1.9 + ph[0])   # irregular growth rings
    t = q % 1.0
    late = np.clip((t - .35) / .6, 0, 1) ** 1.6 * np.clip((1 - t) / .06, 0, 1)
    early = np.clip(1 - t / pore_w, 0, 1) ** .7                  # big pores of ring-porous oak sit at the ring start
    return late * contrast, early, kn

def bevel(dist_px, width):
    return np.clip(dist_px / width, 0, 1)

def finalize(name, alb, height, ref_mean, ref_std, strength=.9):
    # match per-channel mean/std of the reference swatch (keeps structure, fixes colour)
    flat = alb.reshape(-1, 3); mu = flat.mean(0); sd = flat.std(0) + 1e-6
    alb = (alb - mu) / sd * (np.array(ref_std) / 255 * .95) + np.array(ref_mean) / 255
    alb = np.clip(alb, 0, 1)
    Image.fromarray((alb * 255 + .5).astype(np.uint8)).save(f'out/finish_floor_{name}.png', optimize=True)
    gx = (np.roll(height, -1, 1) - np.roll(height, 1, 1)) * .5 * strength
    gy = (np.roll(height, -1, 0) - np.roll(height, 1, 0)) * .5 * strength
    n = np.stack([-gx, gy, np.ones_like(height)], -1); n /= np.linalg.norm(n, axis=-1, keepdims=True)
    Image.fromarray(((n * .5 + .5) * 255 + .5).astype(np.uint8)).save(f'out/finish_floor_{name}_normal.png', optimize=True)
    print('ok', name, (alb.reshape(-1, 3).mean(0) * 255).round(1))

# shared fine fields
pore_field = spectral(101, 1.0, fmin=40, ax=1.0, ay=9.0)       # streaks along V
fleck = spectral(102, .6, fmin=200, ax=1.0, ay=5.0)
fiber = spectral(106, .8, fmin=120, ax=1.0, ay=14.0)
tone = spectral(103, 3.0, fmin=2, fmax=30)
micro = spectral(104, .3, fmin=400)
warpf = spectral(105, 2.2, fmin=6, fmax=160, ax=1.0, ay=3.0)
def rolled(field, rng):
    return np.roll(field, (int(rng.integers(0, N)), int(rng.integers(0, N))), axis=(0, 1))

BASE = np.array([.80, .68, .52]); LATE = np.array([.62, .50, .36]); WASH = np.array([.93, .89, .82])
KNOT = np.array([.36, .26, .17])

def board_family(name, seed, widths, lmin, lmax, ref, *, ring=.0045, wash=.75, knots=(0, 0), contrast=1.0,
                 straight=False, joint='micro', groove_w=0.0, flute_pitch=0.0, tone_var=.05, strength=.9, pore_w=.09, fleck_w=.15, knot_scale=1.0, streak_w=0.0):
    rng = np.random.default_rng(seed)
    edges = columns(np.array(widths, float))
    planks = layout(rng, edges, lmin, lmax)
    alb = np.zeros((N, N, 3), np.float32); height = np.zeros((N, N), np.float32)
    edge_u = np.zeros((N, N), np.float32) + 1e9; edge_v = np.zeros((N, N), np.float32) + 1e9
    for p in planks:
        m, u, v = plank_coords(p)
        if not m.any(): continue
        late, early, kn = wood(rng, p, m, u, v, ring=ring * rng.uniform(.8, 1.25), knots=int(rng.integers(knots[0], knots[1] + 1)),
                               contrast=contrast, straight=straight, pore_w=pore_w, knot_scale=knot_scale)
        pf = rolled(pore_field, rng)[m]; fl = rolled(fleck, rng)[m]; tn = rolled(tone, rng)[m]
        dash = np.clip((pf + .3) / 1.3, 0, 1)                  # breaks ring lines into pore dashes
        pores = early * dash + np.clip((fl - 2.0) / .9, 0, 1) * fleck_w
        if streak_w: pores = pores + np.clip((rolled(fiber, rng)[m] - 1.1) / .9, 0, 1) * streak_w
        pores = np.clip(pores, 0, 1)
        shade = 1 + rng.uniform(-tone_var, tone_var) + .012 * tn
        hue = np.array([1 + rng.uniform(-.015, .015), 1, 1 + rng.uniform(-.03, .03)])
        fb = rolled(fiber, rng)[m]
        c = BASE * hue * (shade * (1 + .035 * fb))[:, None]
        c = c * (1 - late[:, None] * .55) + LATE * hue * late[:, None] * .55
        c = c * (1 - pores[:, None] * wash) + WASH * pores[:, None] * wash
        c = c * (1 - kn[:, None] * .85) + KNOT * kn[:, None] * .85
        alb[m] = c
        height[m] = late * .35 - pores * .6 - kn * .3 + micro[m] * .05 + fb * .08
        w = p['u1'] - p['u0']
        edge_u[m] = np.minimum(u[m], w - u[m]) * PPM
        edge_v[m] = np.minimum(v[m], p['L'] - v[m]) * PPM
    d = np.minimum(edge_u, edge_v)
    if joint == 'micro':      # pressed planks with a tiny bevel
        b = bevel(d, 2.5)
        alb *= (.82 + .18 * b)[..., None]; height += (b - 1) * 2.0
    elif joint == 'light':    # narrow strips: pale filled joint with a fine shadow line
        j = np.clip(1.6 - edge_u, 0, 1); s = np.clip(1 - np.abs(edge_u - 2.2) / 1.2, 0, 1) * (1 - j)
        alb = alb * (1 - j[..., None]) + WASH * j[..., None] * 1.02
        alb *= (1 - .18 * s)[..., None]
        bv = bevel(edge_v, 2.0); alb *= (.85 + .15 * bv)[..., None]
        height += -j * 1.5 - (1 - bevel(edge_u, 3.0)) * 1.2 + (bv - 1) * 1.5
    elif joint == 'groove':   # deep rounded grooves between boards
        gw = groove_w * PPM; half = gw / 2
        inside = np.clip((half - edge_u) / half, 0, 1)        # 1 at groove centre
        prof = np.sqrt(np.clip(1 - (1 - inside) ** 2, 0, 1))  # rounded
        ao = np.clip(1 - edge_u / (half + 10), 0, 1) ** 1.5
        alb = alb * (1 - .62 * prof[..., None] - .12 * ao[..., None])
        height += -prof * 22 - ao * 2
        bv = bevel(edge_v, 2.5); alb *= (.85 + .15 * bv)[..., None]; height += (bv - 1) * 2
    if flute_pitch:
        ph = (U / flute_pitch) % 1.0
        valley = np.clip(1 - np.abs(ph - .5) / .16, 0, 1) ** 1.5   # narrow V-cut between rounded crests
        crest = np.sin(ph * np.pi) ** 2
        alb *= (1 - .34 * valley)[..., None] * (1 + .06 * crest)[..., None]
        height += crest * 1.6 - valley * 2.5
    finalize(name, alb, height, ref[0], ref[1], strength)

REFS = {1: ([195.8, 171.2, 134.0], [7.6, 8.7, 11.7]), 2: ([207.1, 184.0, 153.2], [10.4, 10.9, 11.7]),
        3: ([201.8, 178.8, 141.8], [10.6, 11.5, 14.0]), 4: ([190.2, 165.9, 128.5], [20.6, 20.1, 18.4]),
        5: ([201.6, 178.9, 139.8], [10.0, 11.2, 14.9])}

which = sys.argv[1:] or ['1', '2', '3', '4', '5']
if '1' in which:  # wide whitewashed oak planks, cathedral grain
    board_family('oak_whitewashed', 11, [.2] * 10, .9, 1.9, REFS[1], wash=.90, knots=(0, 1), contrast=1.3, tone_var=.03, pore_w=.12)
if '2' in which:  # fine fluted oak (6 mm pitch), quiet grain
    board_family('oak_fluted', 12, [.2] * 10, 1.0, 2.0, REFS[2], wash=.35, contrast=.55, straight=True,
                 flute_pitch=.007, tone_var=.03, strength=1.1)
if '3' in which:  # narrow strips of varied width
    r = np.random.default_rng(13); ws = r.uniform(.04, .09, 40); ws = ws[: np.searchsorted(np.cumsum(ws), 2.0) + 1]
    board_family('oak_strips', 13, ws, 1.0, 2.0, REFS[3], wash=.6, knots=(0, 1), contrast=1.3, straight=False,
                 joint='light', tone_var=.07)
if '4' in which:  # 10 cm boards with deep rounded grooves, knotty
    board_family('oak_grooved', 14, [.1] * 20, 1.2, 2.0, REFS[4], wash=.45, knots=(0, 2), contrast=1.4, knot_scale=1.3,
                 joint='groove', groove_w=.012, tone_var=.06, strength=1.0)
if '5' in which:  # rustic whitewashed oak with knots, straighter rift grain
    board_family('oak_rustic', 15, [.2] * 10, .8, 1.8, REFS[5], wash=.95, knots=(1, 2), contrast=1.25,
                 straight=False, tone_var=.05, pore_w=.15, fleck_w=.35, knot_scale=1.4, streak_w=.8)
