"""Draws the empty bayonet slot's icon (Slots/mod_bayonet) in the game's style from the 6Kh5 mesh.

The game's slot icons (resources.assets, Slots/<slot name>) are about 60-75 px: a part seen from the side, laid
diagonally, a dark see-through fill with soft shading, a thin light outline and a faint dark halo. This draws the 6Kh5's
triangles (assets_private/blender/bayonet_ref.json, tools/extract_bayonet_ref.py) the same way: no render, plain 2D
rasterising with Pillow at 8x and a downscale.

Usage (Pillow, numpy): make_slot_icon.py <bayonet_ref.json> <out.png> [angle_degrees] [size]
"""
import json
import sys

import numpy as np
from PIL import Image, ImageDraw, ImageFilter

SS = 8  # supersampling


def project(vertices):
    """Side view: the blade's flat side to the camera. Long axis to x, height to y."""
    v = np.asarray(vertices, dtype=float)
    c = v - v.mean(axis=0)
    _, _, axes = np.linalg.svd(c, full_matrices=False)
    long_axis, height_axis, view_axis = axes  # largest, middle, smallest extent
    return np.stack([c @ long_axis, c @ height_axis], axis=1), c @ view_axis, axes


def main():
    src, out = sys.argv[1], sys.argv[2]
    angle = float(sys.argv[3]) if len(sys.argv) > 3 else 35.0
    size = int(sys.argv[4]) if len(sys.argv) > 4 else 72
    ref = json.load(open(src, encoding="utf-8"))
    v = np.asarray(ref["vertices"], dtype=float)
    tris = np.asarray(ref["triangles"], dtype=int)
    p2, depth, axes = project(v)

    # Tip to the left, ring (handle) up, as the item's own icon.
    tip_side = np.sign(p2[np.argmax(np.abs(p2[:, 0])), 0])
    if tip_side > 0:
        p2[:, 0] *= -1
    # The muzzle ring (seen edge-on: the stub at the guard) is the farthest point from the axis: put it up, as in the
    # item's own icon.
    if p2[np.argmax(np.abs(p2[:, 1])), 1] < 0:
        p2[:, 1] *= -1
    # Diagonal: tip to the upper left.
    a = -np.radians(angle)  # clockwise: the left (tip) end goes up
    rot = np.array([[np.cos(a), -np.sin(a)], [np.sin(a), np.cos(a)]])
    p2 = p2 @ rot.T
    p2[:, 1] *= -1  # image y grows down

    margin = 0.1
    lo, hi = p2.min(axis=0), p2.max(axis=0)
    scale = (size * (1 - 2 * margin)) / max(hi - lo)
    canvas = size * SS
    p = (p2 - (lo + hi) / 2) * scale * SS + canvas / 2

    # Flat shading by each triangle's normal against a light from the upper left, painter's order by depth.
    light = np.array([-0.4, 0.5, 0.77])
    light /= np.linalg.norm(light)
    fill = Image.new("L", (canvas, canvas), 0)
    mask = Image.new("L", (canvas, canvas), 0)
    df, dm = ImageDraw.Draw(fill), ImageDraw.Draw(mask)
    order = np.argsort(depth[tris].mean(axis=1))
    vv = v - v.mean(axis=0)
    for t in tris[order]:
        a3, b3, c3 = vv[t]
        n = np.cross(b3 - a3, c3 - a3)
        ln = np.linalg.norm(n)
        if ln == 0:
            continue
        n = n / ln
        n2 = np.array([n @ axes[0], n @ axes[1], n @ axes[2]])
        shade = 0.35 + 0.65 * abs(n2 @ light)
        poly = [tuple(p[i]) for i in t]
        df.polygon(poly, fill=int(255 * shade))
        dm.polygon(poly, fill=255)

    mask = mask.filter(ImageFilter.MaxFilter(3)).filter(ImageFilter.MinFilter(3))  # close pinholes
    edge = mask.filter(ImageFilter.MaxFilter(SS + 1 | 1))
    inner = mask.filter(ImageFilter.MinFilter(SS + 1 | 1))
    ring = Image.fromarray(np.clip(np.asarray(edge, int) - np.asarray(inner, int), 0, 255).astype(np.uint8))
    halo = mask.filter(ImageFilter.MaxFilter(3 * SS + 1)).filter(ImageFilter.GaussianBlur(SS))

    f = np.asarray(fill, float) / 255
    m = np.asarray(mask, float) / 255
    r = np.asarray(ring, float) / 255
    h = np.asarray(halo, float) / 255

    # Colours sampled from the game's slot icons: fill grey 60-100 at about a quarter alpha, outline (130,145,145)
    # at about half alpha, halo black at about an eighth.
    rgba = np.zeros((canvas, canvas, 4))
    halo_a = 0.13 * h
    fill_rgb = (45 + 70 * f)[..., None] * np.array([1.0, 1.04, 1.04])
    fill_a = 0.30 * m
    line_rgb = np.array([132.0, 146.0, 146.0])
    line_a = 0.55 * r

    def over(dst_rgb, dst_a, src_rgb, src_a):
        out_a = src_a + dst_a * (1 - src_a)
        safe = np.where(out_a > 0, out_a, 1)
        out_rgb = (src_rgb * src_a[..., None] + dst_rgb * (dst_a * (1 - src_a))[..., None]) / safe[..., None]
        return out_rgb, out_a

    rgb, alpha = np.zeros((canvas, canvas, 3)), halo_a
    rgb, alpha = over(rgb, alpha, fill_rgb, fill_a)
    rgb, alpha = over(rgb, alpha, np.broadcast_to(line_rgb, rgb.shape), line_a)
    rgba[..., :3], rgba[..., 3] = rgb, alpha * 255
    img = Image.fromarray(np.clip(rgba, 0, 255).astype(np.uint8), "RGBA")
    img = img.resize((size, size), Image.LANCZOS)
    img = img.crop(img.getbbox())
    img.save(out)
    print(out, img.size)


if __name__ == "__main__":
    main()
