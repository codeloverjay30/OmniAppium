"""Replay the Issue #59 reference frames with fixed-region grayscale correlation.

Requires Pillow and NumPy. Pass the homepage, sign-in tab, and trial tab
reference images in that order. Uses no device or automation credentials.
"""
import argparse
from pathlib import Path

import numpy as np
from PIL import Image


def load_frame(path):
    with Image.open(path) as image:
        return np.asarray(image.convert("L").resize((2048, 945), Image.Resampling.BILINEAR))


def correlation(reference, candidate):
    reference = reference.astype(float) - reference.mean()
    candidate = candidate.astype(float) - candidate.mean()
    denominator = np.linalg.norm(reference) * np.linalg.norm(candidate)
    return float(np.sum(reference * candidate) / denominator) if denominator else 0.0


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("home", type=Path)
    parser.add_argument("signin", type=Path)
    parser.add_argument("trial", type=Path)
    args = parser.parse_args()
    frames = {name: load_frame(getattr(args, name)) for name in ("home", "signin", "trial")}
    threshold = 0.85
    markers = (
        ("adventure-title", "signin", (178, 17, 401, 71), {"signin", "trial"}),
        ("seven-day-signin", "signin", (1120, 126, 1580, 249), {"signin"}),
        ("stage-info", "trial", (1442, 169, 1570, 211), {"trial"}),
        ("challenge", "trial", (1533, 828, 1803, 892), {"trial"}),
    )
    passed = True
    for marker, reference, (left, top, right, bottom), expected in markers:
        crop = np.s_[top:bottom, left:right]
        scores = {name: correlation(frames[reference][crop], frame[crop]) for name, frame in frames.items()}
        actual = {name for name, score in scores.items() if score >= threshold}
        passed &= actual == expected
        print(marker, " ".join(f"{name}={score:.3f}" for name, score in scores.items()),
              "PASS" if actual == expected else "FAIL")
    return 0 if passed else 1


if __name__ == "__main__":
    raise SystemExit(main())
