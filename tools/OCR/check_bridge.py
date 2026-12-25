"""Exercise the installed bridge without the Android or .NET toolchain."""
import json
import os
from pathlib import Path
import subprocess
import sys
import tempfile

from PIL import Image


def main(config, fixture):
    bridge = json.loads(Path(config).read_text(encoding="utf-8-sig"))["Python"]["BridgeScript"]
    with tempfile.TemporaryDirectory() as folder:
        crop = Path(folder) / "region.png"
        with Image.open(fixture) as image:
            image.crop((1750, 200, 1980, 320)).save(crop)
        result = subprocess.run(
            [sys.executable, "-E", "-s", bridge, "--image", str(crop)],
            env={**os.environ, "ISSUE59_REGION_RESCAN": "1",
                 "PADDLE_PDX_DISABLE_MODEL_SOURCE_CHECK": "True"},
            stdout=subprocess.PIPE, check=True, timeout=600,
        )
    data = json.loads(result.stdout)
    if (data["schemaVersion"], data["coordinateSpace"], data["imageWidth"],
            data["imageHeight"]) != ("1.0.0", "original_image_pixels", 230, 120):
        raise ValueError("Unexpected OCR envelope")
    matches = [item for item in data["resolvedTextInstances"] if item["text"] == "限時禮包"]
    if len(matches) != 1:
        raise ValueError(f"Expected a unique fixture label, found {len(matches)}")
    target = matches[0]
    box = target["bounds"]
    if not (0.99 < target["confidence"] <= 1 and target["source"]
            and target["localizationStatus"] and 0 <= box["left"] < box["right"] <= 230
            and 0 <= box["top"] < box["bottom"] <= 120):
        raise ValueError("Invalid OCR confidence, provenance or bounds")
    print("PASS OCR fixture and provenance", target["confidence"], box)


if __name__ == "__main__":
    main(*sys.argv[1:])
