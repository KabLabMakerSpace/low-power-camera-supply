#!/usr/bin/env bash
# Render weatherproof enclosure and T-post mount STLs.
# Usage: scripts/export-stl.sh [preset]
#   preset defaults to pd65w_standard
# Writes committed, GitHub-viewable meshes to stl/ unless DIST is set.
set -euo pipefail

ROOT="$(cd "$(dirname "$0")/.." && pwd)"
PRESET="${1:-pd65w_standard}"
DIST="${DIST:-${ROOT}/stl}"
OPENSCAD="${OPENSCAD:-openscad}"
OPENSCAD_STRICT="${OPENSCAD_STRICT:-0}"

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
  local out="$2"
  shift 2
  echo "Rendering ${out} (preset=${PRESET})"
  if [[ "${OPENSCAD_STRICT}" == "1" ]]; then
    local log
    log="$(mktemp)"
    run_openscad -o "${out}" -D "module_preset=\"${PRESET}\"" "$@" "${scad}" >"${log}" 2>&1
    cat "${log}"
    if grep -Eiq 'WARNING|ERROR:' "${log}"; then
      echo "OpenSCAD reported warnings or errors for ${out}"
      rm -f "${log}"
      exit 1
    fi
    rm -f "${log}"
  else
    run_openscad -o "${out}" -D "module_preset=\"${PRESET}\"" "$@" "${scad}"
  fi
}

render "${ROOT}/scad/weatherproof_base.scad"     "${DIST}/weatherproof_base.stl"
render "${ROOT}/scad/weatherproof_lid.scad"      "${DIST}/weatherproof_lid.stl"
render "${ROOT}/scad/weatherproof_gasket.scad"   "${DIST}/weatherproof_gasket.stl"
render "${ROOT}/scad/tpost_mount.scad"           "${DIST}/tpost_mount_collar.stl"
render "${ROOT}/scad/tpost_lock_pin.scad"        "${DIST}/tpost_lock_pin.stl"
render "${ROOT}/scad/tpost_wyze_v3_collar.scad"  "${DIST}/tpost_wyze_v3_collar.stl"
render "${ROOT}/scad/tpost_wyze_v3_shelf.scad"   "${DIST}/tpost_wyze_v3_shelf.stl"
render "${ROOT}/scad/tpost_wyze_v3_quad_collar.scad" "${DIST}/tpost_wyze_v3_quad_collar.stl"
render "${ROOT}/scad/tpost_wyze_v3_quad_pin.scad"    "${DIST}/tpost_wyze_v3_quad_pin.stl"
render "${ROOT}/scad/tpost_cantex_fse_shelf.scad"    "${DIST}/tpost_cantex_fse_shelf.stl"
render "${ROOT}/scad/emt_snap_grommet.scad"          "${DIST}/emt_snap_grommet.stl"

echo "Wrote enclosure, T-post, and EMT grommet STLs to ${DIST}"
