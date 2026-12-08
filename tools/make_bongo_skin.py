# -*- coding: utf-8 -*-
"""
Generate a Bongo Cat skin from the classic white frames.

    python tools/make_bongo_skin.py                # writes assets/bongo/skins/silver/
    python tools/make_bongo_skin.py --only f00.png # quick test on one frame

Skin "silver" = silver-tabby British Shorthair (the photo cat):
silver body darker on top, white muzzle/chin, tabby "M" stripes on the forehead,
big pale-green eyes and a pink nose. Pink paw pads, outlines, the mouse and the
keyboard are left untouched.

Only Pillow + numpy are needed. The base colour is a pure function of canvas
position, so the paw overlays (left-keys / right-keys) join the body seamlessly;
face details are anchored to the detected eyes of each frame, so they follow the head.
"""
import argparse
import json
import math
import os
from collections import deque

import numpy as np
from PIL import Image, ImageDraw, ImageFilter

W, H = 612, 354

# ---------------------------------------------------------------- palette (sampled from the photos)
TOP = np.array([148, 152, 158], np.float32)       # back of the head
BOTTOM = np.array([212, 214, 218], np.float32)    # lower body / paws
MUZZLE = np.array([241, 241, 243], np.float32)    # white chin & muzzle
STRIPE = np.array([96, 100, 108], np.float32)     # tabby stripes
IRIS_OUT = np.array([108, 140, 98], np.float32)
IRIS_IN = np.array([176, 204, 152], np.float32)
NOSE = np.array([214, 146, 148], np.float32)


def base_layer():
    """Silver gradient + very soft fur grain, defined on the whole canvas."""
    y = np.arange(H, dtype=np.float32)[:, None]
    t = np.clip((y - 30.0) / 230.0, 0, 1) ** 0.85
    col = TOP[None, None, :] * (1 - t[..., None]) + BOTTOM[None, None, :] * t[..., None]
    col = np.broadcast_to(col, (H, W, 3)).copy()
    rng = np.random.RandomState(7)
    grain = Image.fromarray((rng.rand(H, W) * 255).astype(np.uint8)).filter(ImageFilter.GaussianBlur(1.2))
    g = (np.asarray(grain, np.float32) / 255.0 - 0.5) * 10.0
    return col + g[..., None]


BASE = base_layer()


# ---------------------------------------------------------------- helpers

def components(mask, max_comp=None):
    """4-connected labelling with a plain BFS (no scipy)."""
    lab = np.zeros(mask.shape, np.int32)
    comps = []
    hh, ww = mask.shape
    ys, xs = np.nonzero(mask)
    n = 0
    for sy, sx in zip(ys, xs):
        if lab[sy, sx]:
            continue
        n += 1
        lab[sy, sx] = n
        q = deque([(sy, sx)])
        pts = []
        while q:
            y, x = q.popleft()
            pts.append((y, x))
            for dy, dx in ((1, 0), (-1, 0), (0, 1), (0, -1)):
                yy, xx = y + dy, x + dx
                if 0 <= yy < hh and 0 <= xx < ww and mask[yy, xx] and not lab[yy, xx]:
                    lab[yy, xx] = n
                    q.append((yy, xx))
        comps.append(np.array(pts))
    return lab, comps


def dilate(m, r):
    out = m.copy()
    for _ in range(r):
        o = out.copy()
        o[1:] |= out[:-1]; o[:-1] |= out[1:]
        o[:, 1:] |= out[:, :-1]; o[:, :-1] |= out[:, 1:]
        out = o
    return out


def find_face(rgba):
    """Return (left_eye, right_eye, eye_r, mouth_center) in canvas px, or None."""
    a = rgba[..., 3]
    lum = rgba[..., :3].mean(axis=2)
    dark = (a > 128) & (lum < 90)
    _, comps = components(dark)
    eyes, others = [], []
    for c in comps:
        y0, x0 = c.min(0); y1, x1 = c.max(0)
        h, w = y1 - y0 + 1, x1 - x0 + 1
        if 7 <= h <= 30 and 7 <= w <= 30 and 0.6 < w / float(h) < 1.6 and len(c) > 0.55 * w * h:
            eyes.append((len(c), (x0 + x1) / 2.0, (y0 + y1) / 2.0, (w + h) / 4.0))
        elif 6 <= len(c) and w < 80 and h < 40:
            others.append(((x0 + x1) / 2.0, (y0 + y1) / 2.0, x0, x1, y0, y1))
    if len(eyes) < 2:
        return None
    best = None
    for i in range(len(eyes)):
        for j in range(i + 1, len(eyes)):
            e1, e2 = eyes[i], eyes[j]
            d = math.hypot(e1[1] - e2[1], e1[2] - e2[2])
            if 60 < d < 220 and abs(e1[2] - e2[2]) < 0.45 * d and abs(e1[3] - e2[3]) < 4:
                score = e1[0] + e2[0]
                if best is None or score > best[0]:
                    best = (score, e1, e2)
    if best is None:
        return None
    e1, e2 = sorted([best[1], best[2]], key=lambda e: e[1])
    L, R = np.array(e1[1:3]), np.array(e2[1:3])
    r = (e1[3] + e2[3]) / 2.0
    mid = (L + R) / 2.0
    mouth = None
    for o in others:  # mouth: between the eyes, a bit below
        if L[0] < o[0] < R[0] and o[1] > mid[1] - 5 and o[1] < mid[1] + 0.6 * np.linalg.norm(R - L):
            if mouth is None or abs(o[0] - mid[0]) < abs(mouth[0] - mid[0]):
                mouth = o
    mc = np.array([mouth[0], mouth[4]]) if mouth else mid + np.array([0, 0.18 * np.linalg.norm(R - L)])
    return L, R, r, mc


# ---------------------------------------------------------------- face decoration

def face_layers(face):
    """Return (light, stripe) alpha maps (H, W) in [0,1], drawn in the face frame."""
    L, R, r, mouth = face
    d = float(np.linalg.norm(R - L))
    ux = (R - L) / d                     # along the eyes
    uy = np.array([-ux[1], ux[0]])       # "down" in face space
    if uy[1] < 0:
        uy = -uy
    mid = (L + R) / 2.0

    def P(u, v):  # face units (d) -> canvas px
        p = mid + ux * (u * d) + uy * (v * d)
        return (float(p[0]) * 4, float(p[1]) * 4)

    S = 4  # supersample
    light = Image.new("L", (W * S, H * S), 0)
    dl = ImageDraw.Draw(light)
    # white muzzle / chin, plus light rims under the eyes
    m = mouth
    for (cu, cv, ru, rv) in ((0.0, None, 0.42, 0.30),):
        c = mid + uy * float(np.dot(m - mid, uy)) + uy * (0.06 * d)
        dl.ellipse([c[0] * S - ru * d * S, c[1] * S - rv * d * S, c[0] * S + ru * d * S, c[1] * S + rv * d * S], fill=255)
    for e in (L, R):
        c = e + uy * (0.10 * d)
        dl.ellipse([c[0] * S - 0.17 * d * S, c[1] * S - 0.10 * d * S, c[0] * S + 0.17 * d * S, c[1] * S + 0.12 * d * S], fill=170)
    light = light.filter(ImageFilter.GaussianBlur(0.07 * d * S)).resize((W, H), Image.LANCZOS)

    stripe = Image.new("L", (W * S, H * S), 0)
    ds = ImageDraw.Draw(stripe)
    wid = max(4, int(0.055 * d * S))

    def line(pts, w=wid, fill=255):
        ds.line([P(u, v) if True else None for (u, v) in pts], fill=fill, width=w, joint="curve")

    # tabby "M": centre stripe + two inner arcs + two outer arcs above each eye
    line([(0.0, -0.18), (0.01, -0.36), (-0.01, -0.55), (0.0, -0.75)])
    line([(-0.13, -0.17), (-0.15, -0.36), (-0.12, -0.58), (-0.10, -0.75)])
    line([(0.13, -0.17), (0.15, -0.36), (0.12, -0.58), (0.10, -0.75)])
    line([(-0.30, -0.16), (-0.36, -0.33), (-0.38, -0.52)], w=int(wid * 0.8), fill=200)
    line([(0.30, -0.16), (0.36, -0.33), (0.38, -0.52)], w=int(wid * 0.8), fill=200)
    # cheek stripes from the outer eye corners
    line([(-0.62, -0.02), (-0.80, -0.06), (-0.95, -0.02)], w=int(wid * 0.75), fill=190)
    line([(-0.64, 0.12), (-0.84, 0.12), (-0.98, 0.18)], w=int(wid * 0.7), fill=160)
    line([(0.62, -0.02), (0.80, -0.06), (0.95, -0.02)], w=int(wid * 0.75), fill=190)
    line([(0.64, 0.12), (0.84, 0.12), (0.98, 0.18)], w=int(wid * 0.7), fill=160)
    stripe = stripe.filter(ImageFilter.GaussianBlur(0.025 * d * S)).resize((W, H), Image.LANCZOS)
    return np.asarray(light, np.float32) / 255.0, np.asarray(stripe, np.float32) / 255.0


def draw_eye(out, c, r):
    """Big pale-green eye with dark rim, slit-ish pupil and a highlight (4x supersampled)."""
    R = r * 1.45
    S = 4
    x0, y0 = int(math.floor(c[0] - R - 3)), int(math.floor(c[1] - R - 3))
    x1, y1 = int(math.ceil(c[0] + R + 3)), int(math.ceil(c[1] + R + 3))
    x0, y0, x1, y1 = max(0, x0), max(0, y0), min(W, x1), min(H, y1)
    yy, xx = np.mgrid[y0 * S:y1 * S, x0 * S:x1 * S].astype(np.float32)
    px = (xx + 0.5) / S - c[0]
    py = (yy + 0.5) / S - c[1]
    dist = np.hypot(px, py)
    col = np.zeros(px.shape + (4,), np.float32)
    inside = dist <= R
    t = np.clip(dist / R, 0, 1)[..., None]
    iris = IRIS_IN * (1 - t) + IRIS_OUT * t
    col[..., :3] = iris
    col[..., 3] = inside * 255
    rim = (dist > R - max(1.3, 0.16 * R)) & inside
    col[rim, :3] = (34, 36, 38)
    pupil = (px / (0.42 * R)) ** 2 + (py / (0.80 * R)) ** 2 <= 1
    col[pupil, :3] = (14, 14, 16)
    hl = np.hypot(px + 0.32 * R, py + 0.36 * R) <= 0.22 * R
    col[hl, :3] = (250, 250, 250)
    small = col.reshape(y1 - y0, S, x1 - x0, S, 4).mean(axis=(1, 3))
    a = small[..., 3:4] / 255.0
    region = out[y0:y1, x0:x1]
    region[..., :3] = region[..., :3] * (1 - a) + small[..., :3] * a
    region[..., 3:4] = np.maximum(region[..., 3:4], small[..., 3:4])


def draw_nose(out, face):
    L, R, r, mouth = face
    d = float(np.linalg.norm(R - L))
    w, h = 0.10 * d, 0.065 * d
    cx, top = mouth[0], mouth[1] - h * 0.95
    S = 4
    img = Image.new("RGBA", (W * S, H * S), (0, 0, 0, 0))
    dr = ImageDraw.Draw(img)
    pts = [((cx - w / 2) * S, top * S), ((cx + w / 2) * S, top * S), (cx * S, (top + h) * S)]
    dr.polygon(pts, fill=tuple(int(v) for v in NOSE) + (255,), outline=(70, 40, 42, 255), width=max(2, int(S * 0.9)))
    img = img.resize((W, H), Image.LANCZOS)
    n = np.asarray(img, np.float32)
    a = n[..., 3:4] / 255.0
    out[..., :3] = out[..., :3] * (1 - a) + n[..., :3] * a
    out[..., 3:4] = np.maximum(out[..., 3:4], n[..., 3:4])


# ---------------------------------------------------------------- recolour

def recolor(path, is_frame):
    im = Image.open(path).convert("RGBA")
    src = np.asarray(im, np.float32)
    rgb, a = src[..., :3], src[..., 3]
    lum = rgb.mean(axis=2) / 255.0
    sat = rgb.max(axis=2) - rgb.min(axis=2)
    grey = (a > 0) & (sat < 28)

    pink = (a > 0) & (rgb[..., 0] > 200) & (rgb[..., 1] < 170) & (rgb[..., 0] - rgb[..., 2] > 60)
    light = grey & (lum > 0.55)
    lab, comps = components(light)
    col = BASE.copy()
    keep = np.zeros_like(grey)       # pixels left exactly as they were (the mouse)
    socks = np.zeros(grey.shape, np.float32)  # raised paws: lighter "socks"
    face = find_face(src) if is_frame else None
    if face is not None:
        mid = (face[0] + face[1]) / 2.0
        seed = lab[int(mid[1]) - 4, int(mid[0])]
        head = np.zeros_like(light)
        if seed:
            pts = comps[seed - 1]
            head[pts[:, 0], pts[:, 1]] = True
        pink_near = dilate(pink, 6)
        for i, pts in enumerate(comps, 1):
            if i == seed or len(pts) < 30:
                continue
            m = np.zeros_like(light)
            m[pts[:, 0], pts[:, 1]] = True
            if (m & pink_near).any():
                socks[dilate(m, 2) & grey & ~head] = 0.55   # raised paw with pink pads
            else:
                keep |= dilate(m, 2) & grey & ~dilate(head, 1)  # the mouse
        light_a, stripe_a = face_layers(face)
        hd = dilate(head, 2)
        light_a *= hd
        stripe_a *= hd
        col = col * (1 - light_a[..., None]) + MUZZLE * light_a[..., None]
        col = col * (1 - 0.62 * stripe_a[..., None]) + STRIPE * (0.62 * stripe_a[..., None])
        col = col * (1 - socks[..., None]) + MUZZLE * socks[..., None]

    out = src.copy()
    m = grey & ~keep
    out[m, :3] = np.clip(col[m] * lum[m][:, None] ** 1.1, 0, 255)

    if face is not None:
        L, R, r, _ = face
        draw_eye(out, L, r)
        draw_eye(out, R, r)
        draw_nose(out, face)
    return Image.fromarray(np.clip(out, 0, 255).astype(np.uint8), "RGBA"), face is not None


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("--root", default=os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "assets", "bongo"))
    ap.add_argument("--skin", default="silver")
    ap.add_argument("--only", default=None)
    ap.add_argument("--out", default=None)
    args = ap.parse_args()
    root = os.path.abspath(args.root)
    out_root = args.out or os.path.join(root, "skins", args.skin)
    misses = []
    for model in ("keyboard", "standard"):
        mdir = os.path.join(root, model)
        if not os.path.isfile(os.path.join(mdir, "frames.json")):
            continue
        odir = os.path.join(out_root, model)
        os.makedirs(odir, exist_ok=True)
        jobs = [(f, True) for f in sorted(os.listdir(mdir)) if f.startswith("f") and f.endswith(".png")]
        for sub in ("left-keys", "right-keys"):
            sd = os.path.join(mdir, sub)
            if os.path.isdir(sd):
                os.makedirs(os.path.join(odir, sub), exist_ok=True)
                jobs += [(os.path.join(sub, f), False) for f in sorted(os.listdir(sd)) if f.endswith(".png")]
        for rel, is_frame in jobs:
            if args.only and os.path.basename(rel) != args.only:
                continue
            img, ok = recolor(os.path.join(mdir, rel), is_frame)
            if is_frame and not ok:
                misses.append(model + "/" + rel)
            # palette PNG like the originals (~10 KB each instead of ~45 KB)
            img = img.quantize(colors=256, method=Image.Quantize.FASTOCTREE, dither=Image.Dither.NONE)
            img.save(os.path.join(odir, rel), optimize=True)
        with open(os.path.join(odir, "skin.json"), "w", encoding="utf-8") as fh:
            json.dump({"skin": args.skin, "name": "银虎斑", "base": model}, fh, ensure_ascii=False)
        print(model, "done,", len(jobs), "images")
    if misses:
        print("face not found in:", ", ".join(misses))


if __name__ == "__main__":
    main()
