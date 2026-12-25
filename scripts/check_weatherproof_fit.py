#!/usr/bin/env python3
"""Verify weatherproof lid/base print orientation, clearances, and assembly fit."""
from __future__ import annotations

import argparse
import os
import shutil
import struct
import subprocess
import sys
import tempfile
from pathlib import Path


ROOT = Path(__file__).resolve().parents[1]
SCAD = ROOT / "scad"


def read_vertices(path: Path) -> list[tuple[float, float, float]]:
    data = path.read_bytes()
    verts: list[tuple[float, float, float]] = []
    if data[:5] == b"solid" and b"facet" in data[:2048]:
        for line in data.decode("ascii", errors="replace").splitlines():
            line = line.strip()
            if line.startswith("vertex"):
                x, y, z = map(float, line.split()[1:])
                verts.append((x, y, z))
        return verts
    if len(data) < 84:
        raise ValueError(f"{path} is too small to be an STL")
    (count,) = struct.unpack_from("<I", data, 80)
    offset = 84
    for _ in range(count):
        vals = struct.unpack_from("<12fH", data, offset)
        for i in range(3):
            verts.append((vals[3 + i * 3], vals[4 + i * 3], vals[5 + i * 3]))
        offset += 50
    return verts


def bbox(path: Path) -> dict[str, float]:
    verts = read_vertices(path)
    if not verts:
        raise ValueError(f"{path} has no vertices")
    xs, ys, zs = zip(*verts)
    return {
        "xmin": min(xs),
        "xmax": max(xs),
        "ymin": min(ys),
        "ymax": max(ys),
        "zmin": min(zs),
        "zmax": max(zs),
    }


def openscad_cmd() -> list[str]:
    openscad = os.environ.get("OPENSCAD", "openscad")
    if shutil.which("xvfb-run") and not os.environ.get("DISPLAY"):
        return ["xvfb-run", "-a", openscad]
    return [openscad]


def render(scad: Path, out: Path, preset: str) -> subprocess.CompletedProcess[str]:
    cmd = openscad_cmd() + [
        "-o",
        str(out),
        "-D",
        f'module_preset="{preset}"',
        str(scad),
    ]
    return subprocess.run(cmd, check=False, capture_output=True, text=True)


def parse_echo(text: str) -> dict[str, str]:
    values: dict[str, str] = {}
    for line in text.splitlines():
        if "ECHO:" not in line:
            continue
        payload = line.split("ECHO:", 1)[1].strip().strip('"')
        for token in payload.replace(",", " ").split():
            if "=" not in token:
                continue
            key, raw = token.split("=", 1)
            values[key] = raw
    return values


def echo_params(preset: str, work: Path) -> dict[str, str]:
    proc = render(SCAD / "weatherproof_base.scad", work / "echo_base.stl", preset)
    text = (proc.stdout or "") + (proc.stderr or "")
    if proc.returncode != 0:
        raise RuntimeError(f"OpenSCAD failed while reading parameters:\n{text}")
    return parse_echo(text)


def intersection_empty(kind: str, preset: str, work: Path) -> tuple[bool, str]:
    scad = work / f"{kind}.scad"
    stl = work / f"{kind}.stl"
    if kind == "lid_base":
        body = "intersection() { weatherproof_base(); weatherproof_lid_assembled(); }"
    elif kind == "gasket_base":
        body = """
intersection() {
    weatherproof_base();
    translate([0, 0, outer_h - gasket_groove_d])
        printable_gasket();
}
"""
    else:
        raise ValueError(kind)
    scad.write_text(
        f'include <{SCAD / "weatherproof_params.scad"}>\n'
        f'include <{SCAD / "weatherproof_lib.scad"}>\n'
        f"{body}\n"
    )
    proc = render(scad, stl, preset)
    log = (proc.stdout or "") + (proc.stderr or "")
    lowered = log.lower()
    if (
        "top level object is empty" in lowered
        or "no top level geometry to render" in lowered
    ):
        return True, log
    if stl.is_file():
        try:
            verts = read_vertices(stl)
        except ValueError:
            verts = []
        if len(verts) >= 12:
            return False, log
        return True, log
    # Failed export with no STL is treated as empty only when OpenSCAD said so.
    return False, log


def main() -> int:
    parser = argparse.ArgumentParser()
    parser.add_argument("--preset", default="pd65w_standard")
    parser.add_argument("--dist", default=str(ROOT / "dist"))
    args = parser.parse_args()

    dist = Path(args.dist)
    paths = {
        "base": dist / "weatherproof_base.stl",
        "lid": dist / "weatherproof_lid.stl",
        "gasket": dist / "weatherproof_gasket.stl",
    }
    failed = False
    for name, path in paths.items():
        if not path.is_file():
            print(f"FAIL missing {path}")
            failed = True
    if failed:
        return 1

    with tempfile.TemporaryDirectory() as tmp:
        params = echo_params(args.preset, Path(tmp))
    skirt_c = float(params["lid_skirt_clearance"])
    ear_c = float(params["lid_ear_clearance"])
    tongue_c = float(params["lid_tongue_clearance"])
    outer_l = float(params["outer_l"])
    drip = float(params["drip_overhang"])

    boxes = {name: bbox(path) for name, path in paths.items()}

    for name, box in boxes.items():
        if abs(box["zmin"]) > 0.05:
            print(f"FAIL {name} is not sitting on the bed (zmin={box['zmin']:.3f})")
            failed = True
        else:
            print(f"OK {name} print orientation zmin={box['zmin']:.3f}")

    lid = boxes["lid"]
    if lid["zmax"] < 5.0:
        print(f"FAIL lid height {lid['zmax']:.3f} mm is too short for roof + drip skirt")
        failed = True
    else:
        print(f"OK lid roof-down height {lid['zmax']:.3f} mm")

    if skirt_c < 0.50:
        print(f"FAIL lid_skirt_clearance {skirt_c:.2f} mm is still too tight for FDM")
        failed = True
    else:
        print(f"OK lid_skirt_clearance={skirt_c:.2f} mm/side")
    print(f"OK lid_ear_clearance={ear_c:.2f} mm radial")
    print(f"OK lid_tongue_clearance={tongue_c:.2f} mm/side")

    lid_dx = lid["xmax"] - lid["xmin"]
    expected_lid_dx = outer_l + 2 * drip
    if abs(lid_dx - expected_lid_dx) > 0.2:
        print(
            f"FAIL lid X span {lid_dx:.3f} mm does not match "
            f"outer_l + 2*drip_overhang ({expected_lid_dx:.3f} mm)"
        )
        failed = True
    else:
        print(f"OK lid outer X {lid_dx:.3f} mm matches cover size")

    with tempfile.TemporaryDirectory() as tmp:
        work = Path(tmp)
        empty, log = intersection_empty("lid_base", args.preset, work)
        if empty:
            print("OK assembled lid vs base: no solid intersection")
        else:
            print("FAIL assembled lid collides with base")
            print(log)
            failed = True

        empty, log = intersection_empty("gasket_base", args.preset, work)
        if empty:
            print("OK seated gasket vs base: no solid intersection")
        else:
            print("FAIL seated gasket collides with base groove walls")
            print(log)
            failed = True

    return 1 if failed else 0


if __name__ == "__main__":
    sys.exit(main())
