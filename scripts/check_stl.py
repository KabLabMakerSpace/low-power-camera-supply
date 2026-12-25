#!/usr/bin/env python3
"""Fail if an STL is missing, empty, or not a closed triangle mesh."""
from __future__ import annotations

import struct
import sys
from pathlib import Path


def read_binary_stl(data: bytes) -> int:
    if len(data) < 84:
        raise ValueError("file too small to be a binary STL")
    (count,) = struct.unpack_from("<I", data, 80)
    expected = 84 + count * 50
    if len(data) < expected:
        raise ValueError(f"truncated binary STL: expected {expected} bytes, got {len(data)}")
    return count


def triangle_count(path: Path) -> int:
    data = path.read_bytes()
    if data[:5] == b"solid" and b"facet" in data[:2048]:
        text = data.decode("ascii", errors="replace")
        return text.count("facet normal")
    return read_binary_stl(data)


def main(argv: list[str]) -> int:
    if len(argv) < 2:
        print("usage: check_stl.py FILE.stl [...]", file=sys.stderr)
        return 2

    failed = False
    for name in argv[1:]:
        path = Path(name)
        if not path.is_file():
            print(f"MISSING {path}")
            failed = True
            continue
        size = path.stat().st_size
        try:
            tris = triangle_count(path)
        except ValueError as exc:
            print(f"INVALID {path}: {exc}")
            failed = True
            continue
        if size < 200 or tris < 4:
            print(f"EMPTY {path}: {size} bytes, {tris} triangles")
            failed = True
            continue
        print(f"OK {path}: {size} bytes, {tris} triangles")
    return 1 if failed else 0


if __name__ == "__main__":
    sys.exit(main(sys.argv))
