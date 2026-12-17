"""Turns metallic/roughness PBR textures into the maps of EFT's "p0/Reflective/Bumped Specular SMap" shader.

Usage (Pillow, numpy): convert_pbr_textures.py <folder with *_BaseColor*, *_Metallic, *_Roughness, *_Normal_opengl, *_AO> <out folder> <size> [ao strength 0..1] [brightness]

Out (PNG, size x size):
  main.png    RGB = base colour x brightness x ambient occlusion (at the given strength); A = specular strength:
              lerp(0.04, luminance(base), metallic)
  gloss.png   grey = 1 - roughness (the shader's _SpecMap, "GlossMap")
  normal.png  the OpenGL (Unity) normal map, resized
"""
import glob
import os
import sys

import numpy as np
from PIL import Image

Image.MAX_IMAGE_PIXELS = None


def find(folder, part):
    hits = [f for f in glob.glob(os.path.join(folder, "*.png")) if part.lower() in os.path.basename(f).lower()]
    if not hits:
        raise SystemExit(f"no *{part}* texture in {folder}")
    return hits[0]


def load(path, size, mode):
    """0..1. Greyscale maps may be 16-bit ("I;16"): Pillow's convert("L") clips those, so they are scaled by hand."""
    image = Image.open(path)
    if mode == "L" and image.mode in ("I;16", "I;16B", "I;16L", "I"):
        a = np.asarray(image, dtype=np.float32)
        top = 65535.0 if image.mode.startswith("I;16") or a.max() > 255 else 255.0
        image = Image.fromarray(np.clip(a / top * 255.0 + 0.5, 0, 255).astype(np.uint8), "L")
    return np.asarray(image.convert(mode).resize((size, size), Image.LANCZOS), dtype=np.float32) / 255.0


def main():
    folder, out, size = sys.argv[1], sys.argv[2], int(sys.argv[3])
    ao_strength = float(sys.argv[4]) if len(sys.argv) > 4 else 1.0
    brightness = float(sys.argv[5]) if len(sys.argv) > 5 else 1.0
    os.makedirs(out, exist_ok=True)
    base = load(find(folder, "BaseColor"), size, "RGB")
    ao = load(find(folder, "_AO"), size, "L")
    metal = load(find(folder, "Metallic"), size, "L")
    rough = load(find(folder, "Roughness"), size, "L")
    luminance = base @ np.array([0.2126, 0.7152, 0.0722], dtype=np.float32)
    spec = 0.04 + (luminance - 0.04) * metal
    occlusion = 1.0 - ao_strength * (1.0 - ao)
    main_rgba = np.dstack([base * brightness * occlusion[..., None], spec])
    Image.fromarray((np.clip(main_rgba, 0, 1) * 255 + 0.5).astype(np.uint8), "RGBA").save(os.path.join(out, "main.png"))
    Image.fromarray(((1 - rough) * 255 + 0.5).astype(np.uint8), "L").save(os.path.join(out, "gloss.png"))
    Image.open(find(folder, "Normal_opengl")).convert("RGB").resize((size, size), Image.LANCZOS).save(os.path.join(out, "normal.png"))
    print(f"@@ {size}x{size}: main (spec mean {spec.mean():.3f}), gloss (mean {1 - rough.mean():.3f}), normal -> {out}")


main()
