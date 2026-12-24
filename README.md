# Low-power camera supply enclosure

Weatherproof 3D-printed OpenSCAD enclosure for a small USB-C fast-charge buck module. The module takes USB-C power in and feeds a low-voltage DC camera line through screw terminals. Matching T-post clamps hold the power box and a Wyze Cam v3 on a standard US studded fence post.

The default build is the **PD65W step-down module without a DC barrel jack** (`pd65w_standard`, 32 × 20 mm). That is the 10-pack from AliExpress order 8216757311009078. Other presets and custom caliper measurements stay available.

## Module presets

Set `module_preset` at the top of [`scad/weatherproof_enclosure.scad`](scad/weatherproof_enclosure.scad) (OpenSCAD Customizer or `-D`):

| Preset | Board | Notes |
| --- | --- | --- |
| `pd65w_standard` **(default)** | 32 × 20 mm | PD65W step-down, solder / pad variant. Height budget is **16 mm** above the PCB so a mounted 5.08 mm 2-pin screw terminal (~10–13 mm tall) and its screw heads clear the lid. **26 mm** of space past the pad edge for terminal overhang, wire bend, and the PG7 locknut. |
| `pd65w_dc` | 44 × 20 × 10 mm | Same PD65W family with a DC barrel jack. |
| `sw3518_100w` | 57 × 22 × 14 mm | 100 W SW3518 full-protocol fast-charge module. |
| `custom` | your calipers | Uses `board_len`, `board_wid`, `component_h`, and `terminal_space`. |

Named presets ignore the custom caliper fields. Choose `custom` after measuring a different board:

- `board_len` — USB-C end to the pad / terminal end
- `board_wid` — PCB width
- `component_h` — tallest part above the PCB, including a screw-terminal block and screw heads
- `terminal_space` — free length past the pad edge (keep at least 24–26 mm when a terminal block and PG7 gland are used)

The indoor / vented box in [`scad/indoor_enclosure.scad`](scad/indoor_enclosure.scad) uses the same presets. Prefer the weatherproof file for outdoor cameras.

### Screw terminals on `pd65w_standard`

Solder a standard 5.08 mm pitch 2-pin PCB screw terminal onto the board pads before the board goes in the box. The default weatherproof geometry is sized for that stack:

- 16 mm component height plus 4 mm lid headroom
- 26 mm of cavity past the pad edge
- Terminal-end PCB retainers that sit only at the two corners and stop flush with the top of the board, so they do not hit the terminal body

USB-C stays on the opposite end. In the default `internal_gland` mode the USB-C plug lives inside the dry box.

## Weatherproofing hardware

Print the base and lid in PETG or ASA. Seal the lid with either:

- **2.0 mm silicone O-ring cord** pressed into the perimeter groove, or
- the printable **TPU gasket** exported from the same SCAD file

Close the lid with **four M3 screws** in the external flanges. Those screws sit outside the gasket so the holes are not a leak path. Use M3×10 or M3×12. The default base holes are 2.9 mm for self-tapping into plastic; change `screw_tap_d` to 4.2 mm if you install M3 heat-set inserts.

Cable entry:

- **PG7 gland** (about 12.5 mm panel hole) on the low-voltage end
- **PG9 gland** (about 15.2 mm panel hole) on the USB-C end when `usbc_entry_mode = "internal_gland"` (recommended)

Tighten each gland onto the cable jacket. Leave a drip loop on both cables so water runs off below the glands instead of into them.

`usbc_entry_mode = "shrouded_port"` puts the USB-C receptacle on the wall under a downward rain hood. Use that only if the plug must stay accessible from outside.

## T-post mounts

Two front plates share one rear clamp saddle and the same two-bolt spacing:

| File | Printed parts | Purpose |
| --- | --- | --- |
| [`scad/tpost_mount.scad`](scad/tpost_mount.scad) | `tpost_mount_front.stl`, `tpost_mount_clamp.stl` | Holds the weatherproof power box |
| [`scad/tpost_wyze_v3_mount.scad`](scad/tpost_wyze_v3_mount.scad) | `tpost_wyze_v3_front.stl` | Holds a Wyze Cam v3. Reuse `tpost_mount_clamp.stl` |

Both clamps fit a typical 1.25–1.33 lb/ft US studded T-post (about 36–38 mm face, 34–36 mm stem depth, 4.5–5 mm web). A stud pocket and lip on the front plate drop over a T-post stud so the bracket cannot slide down. The two-piece design wraps the post from the side, so you do not have to slide the mount over the top of a tall post.

### `tpost_clearance` and mushroomed tops

Driven T-posts are often mushroomed at the top. Both mount files expose:

- **`tpost_clearance = 4.0`** — extra millimeters around the T-post cross-section. The stem channel and face opening are oversized by this amount, and the channel ends are chamfered / flared so the open clamp can slide over a battered top, thick paint, or a slight bend.
- **`clamp_gap = 7.0`** — nominal gap left between the front plate and rear saddle when the bolts are snug on a standard post (6–8 mm is the intended range). That gap is bolt travel: loosen the nuts to clear a mushroomed top, then cinch the halves down on the shaft.

If a particular post is badly mushroomed or heavily painted, raise `tpost_clearance` to 5–6 mm and reprint. After the clamp is on the shaft, tighten the two **M5, M6, or 1/4"-20** bolts until the post is locked. Optional zip-tie or hose-clamp slots on the plates take a heavy zip tie as a backup.

`clamp_bolt_d` defaults to 5.5 mm for M5. Use 6.6 mm for M6 or 6.8 mm for 1/4"-20.

### Power-box orientation

`tpost_mount.scad` reads the same `module_preset` as the weatherproof box, so the front-plate holes stay on the enclosure mounting-ear spacing (about 48 mm for the default `pd65w_standard` box). Screw the box to the plate with M4 or #8 screws through the two bottom ears.

Recommended outdoor orientation:

1. Clamp the power box **below** the camera, lid facing out, box standing vertical.
2. Put the **PG7 low-voltage gland at the bottom** and the USB-C gland at the top.
3. Leave a drip loop on the USB-C lead and on the camera power cable so water drips off below each gland.

### Wyze Cam v3 shelf

`tpost_wyze_v3_front.stl` is a gusseted horizontal shelf about 52 × 52 mm, matching the camera body. It has:

- a **41 mm × 1.5 mm** recessed pocket for the magnetic base or the included ~40 mm steel disc
- a center **1/4"-20 clearance hole (6.8 mm)** so you can bolt the camera’s 1/4"-20 thread, add a small swivel, or screw the steel disc down
- a side slot for the USB power pigtail, zip-tied so the cable runs down to the power box

The shelf has no visor or hood. Keep the lens open so the wide field of view is not blocked and IR light is not bounced back into the camera.

Mount the camera above the power box, shelf level, lens pointing at the area you want to watch.

## Print settings

- Material: **PETG or ASA** (ASA if the parts sit in direct sun)
- Layer height: 0.20 mm
- Perimeters: **4 or more**
- Infill: 30–40% (50% for the T-post clamp halves)
- Supports: none for the default orientations (enclosure base floor down, lid roof down, power-box T-post plate with the stud groove up, Wyze shelf on the bed with the back plate standing, rear clamp with the channel up)
- Gasket: TPU, 0.20 mm layers, 100% infill, or skip it and use silicone cord

## Export STLs locally

Install OpenSCAD, then from the repo root:

```bash
make
# or
./scripts/export-stl.sh pd65w_standard
```

That writes:

- `dist/weatherproof_base.stl`
- `dist/weatherproof_lid.stl`
- `dist/weatherproof_gasket.stl`
- `dist/tpost_mount_front.stl`
- `dist/tpost_mount_clamp.stl`
- `dist/tpost_wyze_v3_front.stl`

Other presets:

```bash
make PRESET=pd65w_dc
make PRESET=sw3518_100w
make PRESET=custom
make indoor
```

One-off OpenSCAD export:

```bash
openscad -o dist/weatherproof_base.stl \
  -D 'part="base"' \
  -D 'module_preset="pd65w_standard"' \
  scad/weatherproof_enclosure.scad

openscad -o dist/tpost_mount_clamp.stl \
  -D 'part="clamp"' \
  scad/tpost_mount.scad
```

On a headless machine, prefix OpenSCAD with `xvfb-run -a`.

## Download STLs from GitHub

Pushes and pull requests run [`.github/workflows/build-stl.yml`](.github/workflows/build-stl.yml), which renders the default `pd65w_standard` enclosure parts and both T-post mounts, then stores them as workflow artifacts.

Tagged releases (`v*`) and a manual **workflow_dispatch** run with `release_version` (for example `v1.0.0`) publish those STLs on the GitHub Release for that version. Download them from the repository Releases page if you do not want to run OpenSCAD yourself.

## Project layout

```
scad/weatherproof_enclosure.scad   outdoor sealed box, lid, TPU gasket
scad/weatherproof_dims.scad        shared box size and mounting-ear spacing
scad/indoor_enclosure.scad         vented indoor box with wire U-slot
scad/tpost_clamp_common.scad       shared T-post rear saddle
scad/tpost_mount.scad              T-post clamp for the power box
scad/tpost_wyze_v3_mount.scad      T-post shelf for Wyze Cam v3
Makefile                           local STL export
scripts/export-stl.sh              same export without make
.github/workflows/build-stl.yml    CI renders and optional GitHub Release
```
