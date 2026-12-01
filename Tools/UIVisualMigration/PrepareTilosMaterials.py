"""Stage the CC0 source maps as offline Unity materials for Barrio de los Tilos."""

from concurrent.futures import ThreadPoolExecutor
from hashlib import md5, sha256
from io import BytesIO
import json
from pathlib import Path
from urllib.request import Request, urlopen

import numpy as np
from PIL import Image


USER_AGENT = "BistroBuilder-TextureBaking/0.28.22"
REPOSITORY = Path(__file__).resolve().parents[2]
DESTINATION = (
    REPOSITORY / "Integration" / "ApprovedEditorV2" / "UnityProject" /
    "Assets" / "Art" / "TilosMaterials"
)

# The untreated surfaces retain the scanned colors. Neutral surfaces supply
# hue and contrast beneath the existing facade, paver and street palette.
SURFACES = {
    "road": ("asphalt_03", False),
    "stucco": ("rough_plaster_03", True),
    "stone": ("old_sandstone_02", True),
    "paving": ("sandstone_cracks", True),
    "setts": ("patterned_cobblestone_02", True),
    "brick": ("castle_brick_01", False),
    "terracotta": ("roof_tiles_14", False),
    "slate": ("roof_slates_03", False),
    "timber": ("roof_planks", False),
    "joinery": ("wood_peeling_paint_weathered", True),
    "bark": ("trident_maple_bark", False),
    "grass": ("grass_ground", False),
    "soil": ("brown_mud_dry", False),
    "gravel": ("floor_pebbles_01", False),
    "metal": ("rusty_metal_03", True),
}


def get(url):
    request = Request(url, headers={"User-Agent": USER_AGENT})
    with urlopen(request, timeout=35) as response:
        return response.read()


def files(asset):
    return json.loads(get(f"https://api.polyhaven.com/files/{asset}"))


def verified(entry):
    url = entry["url"]
    if not url.startswith("https://dl.polyhaven.org/file/ph-assets/"):
        raise ValueError(f"Unexpected asset URL {url}")
    payload = get(url)
    if len(payload) != entry["size"] or md5(payload).hexdigest() != entry["md5"]:
        raise ValueError(f"Poly Haven checksum mismatch for {url}")
    return payload


def image_entry(index, key):
    variants = index[key]["1k"]
    return variants.get("jpg") or variants["png"]


def read_image(entry, mode):
    return Image.open(BytesIO(verified(entry))).convert(mode)


def write_image(image, destination):
    destination.parent.mkdir(parents=True, exist_ok=True)
    temporary = destination.with_suffix(".part")
    if destination.suffix == ".jpg":
        image.save(temporary, format="JPEG", quality=95, subsampling=0)
    else:
        image.save(temporary, format="PNG", optimize=True)
    temporary.replace(destination)


def packed_surface(arm):
    channels = np.array(arm, dtype=np.uint8)
    result = np.zeros((*channels.shape[:2], 4), dtype=np.uint8)
    result[:, :, 0] = channels[:, :, 2]             # metallic
    result[:, :, 1] = channels[:, :, 0]             # ambient occlusion
    result[:, :, 3] = 255 - channels[:, :, 1]       # smoothness
    return Image.fromarray(result)


def neutralize(image, contrast):
    rgb = np.array(image, dtype=np.float32)
    luminance = rgb @ np.array([.2126, .7152, .0722], dtype=np.float32)
    target = 224.0 + (luminance - np.median(luminance)) * contrast
    chroma = (rgb - luminance[:, :, None]) * .21
    return Image.fromarray(np.clip(target[:, :, None] + chroma, 0, 255).astype(np.uint8))


def stage_surface(item):
    name, (asset, neutral) = item
    index = files(asset)
    inputs = {key: image_entry(index, key) for key in ("Diffuse", "nor_gl", "arm")}
    base = read_image(inputs["Diffuse"], "RGB")
    if neutral:
        base = neutralize(base, .69 if name != "metal" else .47)
    folder = DESTINATION / name
    write_image(base, folder / "color.jpg")
    write_image(read_image(inputs["nor_gl"], "RGB"), folder / "normal.png")
    write_image(packed_surface(read_image(inputs["arm"], "RGB")), folder / "surface.png")
    print(f"{name}: {asset}")
    return name, {"source": f"https://polyhaven.com/a/{asset}", "files": inputs}


def stage_leaves():
    asset = "tree_small_02"
    index = files(asset)
    inputs = {key: image_entry(index, key) for key in ("leaves_diff", "leaves_alpha", "leaves_nor_gl", "leaves_arm")}
    color = read_image(inputs["leaves_diff"], "RGB")
    alpha = read_image(inputs["leaves_alpha"], "L")
    color.putalpha(alpha)
    folder = DESTINATION / "leaves"
    write_image(color, folder / "color.png")
    write_image(read_image(inputs["leaves_nor_gl"], "RGB"), folder / "normal.png")
    write_image(packed_surface(read_image(inputs["leaves_arm"], "RGB")), folder / "surface.png")
    return "leaves", {"source": f"https://polyhaven.com/a/{asset}", "files": inputs}


def stage_sky():
    asset = "kloofendal_48d_partly_cloudy_puresky"
    entry = files(asset)["hdri"]["1k"]["hdr"]
    path = DESTINATION / "daylight.hdr"
    temporary = path.with_suffix(".part")
    temporary.write_bytes(verified(entry))
    temporary.replace(path)
    return "daylight", {"source": f"https://polyhaven.com/a/{asset}", "files": {"hdr": entry}}


def main():
    DESTINATION.mkdir(parents=True, exist_ok=True)
    with ThreadPoolExecutor(max_workers=4) as executor:
        entries = dict(executor.map(stage_surface, SURFACES.items()))
        leaves, sky = executor.submit(stage_leaves), executor.submit(stage_sky)
        entries.update([leaves.result(), sky.result()])
    output_hashes = {
        file.relative_to(DESTINATION).as_posix(): sha256(file.read_bytes()).hexdigest()
        for file in sorted(DESTINATION.rglob("*"))
        if file.suffix in (".jpg", ".png", ".hdr")
    }
    manifest = {"license": "https://polyhaven.com/license", "sources": entries, "sha256": output_hashes}
    (DESTINATION / "PolyHaven.sources.json").write_text(
        json.dumps(manifest, indent=2, sort_keys=True) + "\n", encoding="utf-8"
    )


if __name__ == "__main__":
    main()
