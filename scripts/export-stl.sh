#!/usr/bin/env bash
# Render weatherproof enclosure and T-post mount STLs.
# Usage: scripts/export-stl.sh [preset]
#   preset defaults to pd65w_standard
set -euo pipefail

ROOT="$(cd "$(dirname "$0")/.." && pwd)"
PRESET="${1:-pd65w_standard}"
DIST="${ROOT}/dist"
OPENSCAD="${OPENSCAD:-openscad}"

mkdir -p "${DIST}"

run_openscad() {
  if command -v xvfb-run >/dev/null 2>&1 && [[ -z "${DISPLAY:-}" ]]; then
    xvfb-run -a "${OPENSCAD}" "$@"
  else
    "${OPENSCAD}" "$@"
  fi
}

render() {
  local scad="$1"
  local part="$2"
  local out="$3"
  echo "Rendering ${out} (preset=${PRESET})"
  run_openscad -o "${out}" -D "part=\"${part}\"" -D "module_preset=\"${PRESET}\"" "${scad}"
}

render "${ROOT}/scad/weatherproof_enclosure.scad" base   "${DIST}/weatherproof_base.stl"
render "${ROOT}/scad/weatherproof_enclosure.scad" lid    "${DIST}/weatherproof_lid.stl"
render "${ROOT}/scad/weatherproof_enclosure.scad" gasket "${DIST}/weatherproof_gasket.stl"
render "${ROOT}/scad/tpost_mount.scad"            front  "${DIST}/tpost_mount_front.stl"
render "${ROOT}/scad/tpost_mount.scad"            clamp  "${DIST}/tpost_mount_clamp.stl"
render "${ROOT}/scad/tpost_wyze_v3_mount.scad"    front  "${DIST}/tpost_wyze_v3_front.stl"

echo "Wrote enclosure and T-post STLs to ${DIST}"
