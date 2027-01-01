# Low-power camera supply enclosure

Weatherproof 3D-printed OpenSCAD enclosure for a small USB-C fast-charge buck module. The module takes USB-C power in and feeds a low-voltage DC camera line through screw terminals. Matching collars hold the power box on a standard US studded fence post, and hold one or four Wyze Cam v3 cameras on that T-post or on 1/2" EMT conduit.

The default build is the **PD65W step-down module without a DC barrel jack** (`pd65w_standard`, 32 × 20 mm). That is the 10-pack from AliExpress order 8216757311009078. Other presets and custom caliper measurements stay available.

## Module presets

Set `module_preset` in [`scad/weatherproof_params.scad`](scad/weatherproof_params.scad) (or pass `-D 'module_preset="..."'`). The standalone base, lid, and gasket files all include that shared parameter file:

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

Print the three weatherproof parts from their standalone files:

| File | STL | Print orientation |
| --- | --- | --- |
| [`scad/weatherproof_base.scad`](scad/weatherproof_base.scad) | [`stl/weatherproof_base.stl`](stl/weatherproof_base.stl) | Floor on the bed |
| [`scad/weatherproof_lid.scad`](scad/weatherproof_lid.scad) | [`stl/weatherproof_lid.stl`](stl/weatherproof_lid.stl) | Roof on the bed, drip skirt pointing up |
| [`scad/weatherproof_gasket.scad`](scad/weatherproof_gasket.scad) | [`stl/weatherproof_gasket.stl`](stl/weatherproof_gasket.stl) | Gasket flat on the bed |

[`scad/weatherproof_enclosure.scad`](scad/weatherproof_enclosure.scad) is only an exploded / assembled preview. Shared sizes live in [`scad/weatherproof_params.scad`](scad/weatherproof_params.scad) and [`scad/weatherproof_lib.scad`](scad/weatherproof_lib.scad).

Print the base and lid in PETG or ASA. Seal the lid with either:

- **2.0 mm silicone O-ring cord** pressed into the perimeter groove, or
- the printable **TPU gasket** from `weatherproof_gasket.scad`

The lid drip skirt is sized with FDM fit clearance so the printed cover drops onto the base without binding:

- `lid_skirt_clearance = 0.70` — XY gap between the base outer wall and the lid skirt (was 0.35 mm)
- `lid_ear_clearance = 0.70` — gap around the bolt-ear hulls in the skirt notches (was a 0.40 mm cylinder that did not clear the ear-to-wall blend)
- `lid_tongue_clearance = 0.40` — XY gap each side between the compression tongue and the gasket groove (was 0.30 mm)
- `drip_overhang = 2.4` — roof overhang (was 2.0 mm) so the skirt wall stays about 1.7 mm thick after the looser fit

If a printed lid still drags, raise `lid_skirt_clearance` in `weatherproof_params.scad` and reprint the lid. Screw holes stay on the same bolt-ear centers, and the gasket groove / tongue still compress the seal.

Close the lid with **four M3 screws** in the external flanges. Those screws sit outside the gasket so the holes are not a leak path. Use M3×10 or M3×12. The default base holes are 2.9 mm for self-tapping into plastic; change `screw_tap_d` to 4.2 mm if you install M3 heat-set inserts.

Cable entry:

- **PG7 gland** (about 12.5 mm panel hole) on the low-voltage end
- **PG9 gland** (about 15.2 mm panel hole) on the USB-C end when `usbc_entry_mode = "internal_gland"` (recommended)

Tighten each gland onto the cable jacket. Leave a drip loop on both cables so water runs off below the glands instead of into them.

`usbc_entry_mode = "shrouded_port"` puts the USB-C receptacle on the wall under a downward rain hood. Use that only if the plug must stay accessible from outside.

## T-post mounts

The power box and Wyze Cam v3 use a compact wrap-around collar. Each collar is a rounded ring with a T-shaped interior cutout that slides over a standard US studded T-post, plus a flat lug for the mounting bolts. The two Wyze camera collars also have a round center bore so the same ring can slide over 1/2" EMT. Shared collar geometry lives in [`scad/tpost_collar_common.scad`](scad/tpost_collar_common.scad). The same collar family also has a 4-way Wyze Cam v3 mount that points cameras at 0°, 90°, 180°, and 270°.

| File | Printed parts | Purpose |
| --- | --- | --- |
| [`scad/tpost_mount.scad`](scad/tpost_mount.scad) | [`stl/tpost_mount_collar.stl`](stl/tpost_mount_collar.stl) | Holds the weatherproof power box |
| [`scad/tpost_wyze_v3_collar.scad`](scad/tpost_wyze_v3_collar.scad) | [`stl/tpost_wyze_v3_collar.stl`](stl/tpost_wyze_v3_collar.stl) | Collar and 1/4"-20 lug for the camera; fits a T-post or 1/2" EMT |
| [`scad/tpost_wyze_v3_shelf.scad`](scad/tpost_wyze_v3_shelf.scad) | [`stl/tpost_wyze_v3_shelf.stl`](stl/tpost_wyze_v3_shelf.stl) | Horizontal Wyze shelf that bolts to the camera collar |
| [`scad/tpost_wyze_v3_quad_collar.scad`](scad/tpost_wyze_v3_quad_collar.scad) | [`stl/tpost_wyze_v3_quad_collar.stl`](stl/tpost_wyze_v3_quad_collar.stl) | 4-way collar with a 1/4"-20 lug on each face; fits a T-post or 1/2" EMT |
| [`scad/tpost_wyze_v3_quad_pin.scad`](scad/tpost_wyze_v3_quad_pin.scad) | [`stl/tpost_wyze_v3_quad_pin.stl`](stl/tpost_wyze_v3_quad_pin.stl) | Longer lock pin for the 4-way collar |
| [`scad/tpost_lock_pin.scad`](scad/tpost_lock_pin.scad) | [`stl/tpost_lock_pin.stl`](stl/tpost_lock_pin.stl) | Pin that locks a single-lug collar under a T-post stud |
| [`scad/tpost_cantex_fse_shelf.scad`](scad/tpost_cantex_fse_shelf.scad) | [`stl/tpost_cantex_fse_shelf.stl`](stl/tpost_cantex_fse_shelf.stl) | Compact plate that mounts a Cantex FSE box to the Wyze camera collar |

[`scad/tpost_wyze_v3_mount.scad`](scad/tpost_wyze_v3_mount.scad) is an assembly preview of the single-camera collar, shelf, and pin. [`scad/tpost_wyze_v3_quad_mount.scad`](scad/tpost_wyze_v3_quad_mount.scad) is the 4-way assembly preview.

The power-box collar and both Wyze camera collars fit a typical 1.25–1.33 lb/ft US studded T-post (about 36–38 mm face, 34–36 mm stem depth, 4.5–5 mm web). Slide the collar down from the top of the post. A stud channel lets the ring pass the nubs. When the collar is at the desired height, push the printed lock pin through the collar slot so it sits under a stud and the mount cannot slide down.

The Wyze camera collars keep that T-cutout and add a round bore, so the same printed ring can also slide over 1/2" EMT. The power-box collar stays T-post only.

### `tpost_clearance` and mushroomed tops

Driven T-posts are often mushroomed at the top. The collar files expose:

- **`tpost_clearance = 4.0`** — extra millimeters around the T-post cross-section. The T-cutout is oversized by this amount, and the entry end is flared so the collar can slide over a battered top, thick paint, or a slight bend.

If a particular post is badly mushroomed or heavily painted, raise `tpost_clearance` to 5–6 mm and reprint. After the collar is at the desired height, install the lock pin under a stud.

### 1/2" EMT conduit

`tpost_wyze_v3_collar` and `tpost_wyze_v3_quad_collar` fit standard US 1/2" trade-size EMT (UL 797 / ANSI C80.3), nominal outer diameter **0.706 in. (17.93 mm)**. The open center is the union of the existing T-slot and a round bore, so a mushroomed T-post still passes and the conduit has a slip fit.

Both camera collar files expose:

- **`emt_od = 17.93`** — 1/2" EMT outside diameter in millimeters
- **`emt_clearance = 1.20`** — radial print / slip clearance. The modeled bore is **20.33 mm**, and the rendered STL clear inscribed opening is about **20.32 mm**. That leaves roughly 1.2 mm radial margin over 17.93 mm EMT, including room for PETG/ASA hole shrinkage. Raise `emt_clearance` if a printed collar still drags on the conduit, then reprint.

The 34 × 22 mm lug face and 1/4"-20 hole are unchanged, so `tpost_wyze_v3_shelf` and `tpost_cantex_fse_shelf` still bolt on.

Both camera collars are **22 mm** tall. Smooth EMT has no studs, so the printed lock pin cannot stop the collar from sliding or spinning. Each camera collar has two 6.8 mm holes for **1/4"-20 clamp screws**:

- Single-camera collar: opposing holes on the left and right walls at mid-height
- 4-way collar: diagonal holes through small bosses between the side and back lugs, so the screws stay reachable after the four shelves are bolted on

EMT hardware:

- Single-camera collar: 2× **1/4"-20 × 1-1/4 inch** bolts, each with a nut and washer
- 4-way collar: 2× **1/4"-20 × 1-3/4 inch** bolts, each with a nut and washer, through the diagonal boss holes
- Tighten both screws until they bite the conduit. The lock pin is not used on EMT
- Optional: a drop of thread locker on the clamp screws if the mast vibrates

On a T-post, leave the clamp holes empty and use the lock pin as before. The clamp screws can also be added on a T-post if the collar feels loose after the pin is in.

### Power-box orientation

`tpost_mount.scad` reads the same `module_preset` as the weatherproof box, so the lug holes stay on the enclosure mounting-ear spacing (about 48 mm for the default `pd65w_standard` box). Screw the box to the lug with M4 or #8 screws through the two bottom ears.

Recommended outdoor orientation:

1. Mount the power box **below** the camera, lid facing out, box standing vertical.
2. Put the **PG7 low-voltage gland at the bottom** and the USB-C gland at the top.
3. Leave a drip loop on the USB-C lead and on the camera power cable so water drips off below each gland.

### Cantex FSE box shelf-link

`tpost_cantex_fse_shelf.stl` mounts a **Cantex 1/2 in. 1-gang 22.5 cu. in. PVC FSE half box** to [`stl/tpost_wyze_v3_collar.stl`](stl/tpost_wyze_v3_collar.stl). The same 1/4"-20 lug face is on each side of [`stl/tpost_wyze_v3_quad_collar.stl`](stl/tpost_wyze_v3_quad_collar.stl). Compatible box:

- Cantex part **5133363** / **R5133363**
- Home Depot SKU **202043495**
- Trade size 1/2 in., one conduit hub, cover sold separately

The plate is a solid compact rectangle about **105 × 85 mm**, sized around the four side tabs only. It uses the catalog tab centers from the Cantex FSE drawing: **87.325 mm** horizontal (`E = 3.438 in.`) by **66.675 mm** vertical (`C = 2.625 in.`). Each tab sits on an **18 mm** ear with a short **4.8 × 7.0 mm** slot for #8 or M4 hardware and PVC molding variance. The area between those holes is filled in for stiffness. The top and bottom of the box, including the 1/2 in. conduit hub, stay outside the plate, leaving a clear path for a fitting or cable gland from below.

The raised center pad is **34 × 22 mm**, matching the Wyze collar lug and the rear tab on `tpost_wyze_v3_shelf`, and stands **8 mm** off the plate. One **6.8 mm** hole takes the same **1/4"-20** bolt as the camera shelf.

Print the plate flat on the bed, Cantex tab face down, collar pad up. No supports.

Hardware:

- 4× M4 or #8 screws, about **16–20 mm** long, with washers and nuts, through the Cantex side tabs
- 1× **1/4"-20** bolt, **1-1/2 inch** long, with washer and nut, through the collar pad and `tpost_wyze_v3_collar` lug
- On a 4-way collar the lug is 18 mm thick, so use a **1/4"-20 × 1-3/4 inch** bolt

Assemble:

1. Bolt the Cantex box to the four side-tab ears, hub pointing down, nuts on the back of the plate.
2. Bolt the collar pad to `tpost_wyze_v3_collar` with the 1/4"-20 bolt, the same way `tpost_wyze_v3_shelf` bolts to that lug.
3. Slide that collar onto the T-post or 1/2" EMT, lock it with `tpost_lock_pin.stl` on a T-post or with the two 1/4"-20 clamp screws on EMT, and bring conduit or a cable gland into the hub from below.
4. Leave a drip loop under the hub.

Keep the weatherproof power box on its own `tpost_mount_collar`. The Cantex plate uses the camera-collar 1/4"-20 interface, so it can sit on a single Wyze collar or on one lug of the 4-way collar.

### Wyze Cam v3 shelf

`tpost_wyze_v3_shelf.stl` is a gusseted horizontal shelf about 52 × 52 mm, matching the camera body. It has:

- a **41 mm × 1.5 mm** recessed pocket for the magnetic base or the included ~40 mm steel disc
- a center **1/4"-20 clearance hole (6.8 mm)** so you can bolt the camera’s 1/4"-20 thread, add a small swivel, or screw the steel disc down
- a rear tab with a matching **1/4"-20** hole that bolts to the camera collar lug
- a side slot for the USB power pigtail, zip-tied so the cable runs down to the power box

The shelf has no visor or hood. Keep the lens open so the wide field of view is not blocked and IR light is not bounced back into the camera.

Mount the camera above the power box, shelf level, lens pointing at the area you want to watch.

### 4-way Wyze Cam v3 mount

Use this kit when one T-post or 1/2" EMT mast needs four Wyze Cam v3 cameras covering the four compass directions around the support.

Print:

| File | Quantity | Print orientation |
| --- | --- | --- |
| [`scad/tpost_wyze_v3_quad_collar.scad`](scad/tpost_wyze_v3_quad_collar.scad) | 1 | Collar axis vertical, flared entry on the bed |
| [`scad/tpost_wyze_v3_shelf.scad`](scad/tpost_wyze_v3_shelf.scad) | 4 | Shelf flat on the bed, pocket facing up |
| [`scad/tpost_wyze_v3_quad_pin.scad`](scad/tpost_wyze_v3_quad_pin.scad) | 1 | Pin flat on the bed |

The 4-way collar reuses the same 22 mm height, T-cutout, stud channel, lead-in flare, `tpost_clearance = 4.0`, and 1/2" EMT bore as the single-camera collar, so it still slides over a mushroomed post top or EMT. Four lugs sit 90° apart. `camera_standoff = 8.0` makes each lug 18 mm deep so the camera bodies, magnetic-base tilt travel, and rear USB pigtails stay clear of the neighboring cameras and leave each lens field of view open. On EMT, lock the collar with the two diagonal clamp screws in the bosses between the side and back lugs.

Hardware:

- 4× 1/4"-20 bolts, **1-1/4 inch** long, with nuts or the camera hardware
- Optional 40 mm steel discs or the Wyze magnetic bases
- 4× zip ties for the USB drops
- On EMT: 2× 1/4"-20 × 1-3/4 inch clamp screws with nuts and washers

Keep `camera_standoff` the same in the quad collar and the quad pin. The longer pin spans the two side lugs. The single-camera `tpost_lock_pin.stl` is too short for this collar.

Assemble:

1. Print four shelves and bolt each rear tab to one collar lug with a 1/4"-20 bolt.
2. Slide the collar down the T-post or 1/2" EMT to the camera height.
3. On a T-post, push the quad lock pin through the collar slot under a stud. On EMT, tighten the two diagonal boss clamp screws against the conduit.
4. Set each camera on a shelf pocket, lens pointing outward, and aim the tilt.
5. Route each USB pigtail through the shelf side slot, down the nearest collar corner groove, and zip-tie it at the corner slot. Continue the four cables down the post to the power box and leave a drip loop at the box.

Mount the 4-way collar above the power-box collar. [`scad/tpost_wyze_v3_quad_mount.scad`](scad/tpost_wyze_v3_quad_mount.scad) shows the assembled collar, four shelves, pin, and preview-only camera envelopes.

## EMT cable grommet

[`scad/emt_snap_grommet.scad`](scad/emt_snap_grommet.scad) → [`stl/emt_snap_grommet.stl`](stl/emt_snap_grommet.stl) is a snap-in grommet for a **3/8 in. (9.525 mm) hole drilled through the side wall of 1/2" EMT**. It keeps the camera cable off the sharp drilled edge where the cable leaves or enters the conduit.

- **Saddled flange.** The 15 mm flange sits on the outside of the tube. Its underside follows the 17.93 mm conduit curve, so it seats all the way round instead of rocking.
- **Snap fingers.** The barrel is split into four fingers. Their barbs stand 0.6 mm proud of the hole and catch on the inside of the 1.07 mm wall. The barb shoulder follows the tube's inner curve, so the grommet is held just as tightly across the tube as along it.
- **Smooth throat.** A 4.6 mm throat in the flange, chamfered at the entry, carries a cable up to about 4 mm. Below it the bore opens to 6.4 mm so the fingers have room to flex in.

Install:

1. Drill a clean 3/8 in. hole in the side of the conduit and deburr both the outside and, as far as you can reach, the inside edge.
2. Thread the cable through the grommet first, flange end toward the outside of the conduit. The bare-wire end of the camera power lead that goes to the screw terminals passes through easily.
3. Push the fingers into the hole until they click past the inner wall and the flange sits down on the tube. Turn it so the flange lines up with the conduit.
4. Point the hole down or to the side where you can, and leave a drip loop in the cable below the grommet so water runs off before it reaches the hole.

Parameters at the top of the file:

| Parameter | Default | Notes |
| --- | --- | --- |
| `hole_d` | 9.525 | Drilled hole, 3/8 in. |
| `emt_od`, `emt_wall` | 17.93, 1.07 | 1/2" EMT outside diameter and wall |
| `cable_d` | 4.0 | Cable jacket. The throat is this plus 2 × `cable_clearance` (0.30) |
| `barrel_clearance` | 0.14 | Radial gap between the barrel and the hole. Raise it if the barrel itself drags in the hole |
| `barb_depth` | 0.60 | How far the barbs catch past the hole edge. Lower it to 0.4–0.5 if the fingers are too hard to push in, raise it if the grommet pulls out of an oversize hole |
| `grip_clearance` | 0.15 | Play between the barb shoulder and the inside of the wall |
| `flange_d`, `flange_t` | 15.0, 3.0 | Flange size and thickness above the top line of the tube |
| `cable_slit` | `false` | For a **TPU** print only: a thin slit through one side so a cable with plugs already on both ends can be pressed in from the side. The slit closes once the grommet is in the hole |

Printing:

- The STL is already in print orientation: flat top of the flange on the bed, fingers pointing up. No supports.
- PETG or ASA, 0.20 mm layers (0.12–0.16 mm makes smoother barbs), 100% infill or 4+ perimeters so the fingers are solid.
- A TPU print (95A) also works and seals better around the cable. Set `cable_slit = true` for a side-loading TPU grommet.
- Drilled holes in thin steel often come out a little oversize or with a burr. Print one, try it, then adjust `barb_depth` or `barrel_clearance` before printing a batch.

## Print settings

- Material: **PETG or ASA** (ASA if the parts sit in direct sun)
- Layer height: 0.20 mm
- Perimeters: **4 or more**
- Infill: 30–40% (50% for the T-post collars)
- Supports: none for the default orientations (weatherproof base floor down, weatherproof lid roof down, gasket flat, T-post collars with the post axis vertical and the flared entry on the bed, Wyze shelf flat on the bed, Cantex tab plate flat on the bed with the tab face down, lock pins flat on the bed, EMT grommet flange top on the bed)
- Gasket: TPU, 0.20 mm layers, 100% infill, or skip it and use silicone cord

## Preview and download STLs

The default `pd65w_standard` printable meshes are committed in [`stl/`](stl/). Open any file on GitHub to use the built-in 3D viewer, or download it directly:

- [`stl/weatherproof_base.stl`](stl/weatherproof_base.stl)
- [`stl/weatherproof_lid.stl`](stl/weatherproof_lid.stl)
- [`stl/weatherproof_gasket.stl`](stl/weatherproof_gasket.stl)
- [`stl/tpost_mount_collar.stl`](stl/tpost_mount_collar.stl)
- [`stl/tpost_lock_pin.stl`](stl/tpost_lock_pin.stl)
- [`stl/tpost_wyze_v3_collar.stl`](stl/tpost_wyze_v3_collar.stl)
- [`stl/tpost_wyze_v3_shelf.stl`](stl/tpost_wyze_v3_shelf.stl)
- [`stl/tpost_wyze_v3_quad_collar.stl`](stl/tpost_wyze_v3_quad_collar.stl)
- [`stl/tpost_wyze_v3_quad_pin.stl`](stl/tpost_wyze_v3_quad_pin.stl)
- [`stl/tpost_cantex_fse_shelf.stl`](stl/tpost_cantex_fse_shelf.stl)
- [`stl/emt_snap_grommet.stl`](stl/emt_snap_grommet.stl)

GitHub Actions automatically rebuilds these STLs and commits any changed files back to `main` when the OpenSCAD sources or build scripts change. You can preview and download the current parts from the repository without rendering them locally.

## Export STLs locally

Install OpenSCAD, then from the repo root:

```bash
make
# or
./scripts/export-stl.sh pd65w_standard
make check
```

That writes:

- `stl/weatherproof_base.stl`
- `stl/weatherproof_lid.stl`
- `stl/weatherproof_gasket.stl`
- `stl/tpost_mount_collar.stl`
- `stl/tpost_lock_pin.stl`
- `stl/tpost_wyze_v3_collar.stl`
- `stl/tpost_wyze_v3_shelf.stl`
- `stl/tpost_wyze_v3_quad_collar.stl`
- `stl/tpost_wyze_v3_quad_pin.stl`
- `stl/tpost_cantex_fse_shelf.stl`
- `stl/emt_snap_grommet.stl`

`make check` also confirms the three weatherproof STLs are present, sit on the print bed, and that the assembled lid and gasket do not collide with the base.

Other presets:

```bash
make PRESET=pd65w_dc
make PRESET=sw3518_100w
make PRESET=custom
make indoor
```

One-off OpenSCAD export:

```bash
openscad -o stl/weatherproof_base.stl \
  -D 'module_preset="pd65w_standard"' \
  scad/weatherproof_base.scad

openscad -o stl/weatherproof_lid.stl \
  -D 'module_preset="pd65w_standard"' \
  scad/weatherproof_lid.scad

openscad -o stl/weatherproof_gasket.stl \
  -D 'module_preset="pd65w_standard"' \
  scad/weatherproof_gasket.scad

openscad -o stl/tpost_mount_collar.stl \
  -D 'module_preset="pd65w_standard"' \
  scad/tpost_mount.scad

openscad -o stl/tpost_wyze_v3_collar.stl \
  scad/tpost_wyze_v3_collar.scad

openscad -o stl/tpost_wyze_v3_shelf.stl \
  scad/tpost_wyze_v3_shelf.scad

openscad -o stl/tpost_wyze_v3_quad_collar.stl \
  scad/tpost_wyze_v3_quad_collar.scad

openscad -o stl/tpost_wyze_v3_quad_pin.stl \
  scad/tpost_wyze_v3_quad_pin.scad

openscad -o stl/tpost_cantex_fse_shelf.stl \
  scad/tpost_cantex_fse_shelf.scad

openscad -o stl/emt_snap_grommet.stl \
  scad/emt_snap_grommet.scad
```

On a headless machine, prefix OpenSCAD with `xvfb-run -a`.

## GitHub Actions

Pull requests run [`.github/workflows/build-stl.yml`](.github/workflows/build-stl.yml), which renders the default `pd65w_standard` weatherproof base, lid, and gasket from their standalone SCAD files, plus the T-post mounts and the EMT grommet, checks that the meshes are valid, and stores them as workflow artifacts.

Pushes to `main` that touch the OpenSCAD sources, `Makefile`, export scripts, or the workflow itself, and a manual **workflow_dispatch** run, rebuild the same STLs and commit any changed files under `stl/` back to `main`. The workflow skips the commit when the meshes are already up to date.

Tagged releases (`v*`) run [`.github/workflows/release-stl.yml`](.github/workflows/release-stl.yml). A manual **workflow_dispatch** of the build workflow with `release_version` (for example `v1.0.0`) also publishes those STLs on the GitHub Release for that version.

## Project layout

```
scad/weatherproof_base.scad        outdoor sealed box base, floor on the bed
scad/weatherproof_lid.scad         weatherproof cover, roof on the bed
scad/weatherproof_gasket.scad      printable TPU gasket, flat on the bed
scad/weatherproof_enclosure.scad   exploded / assembled preview of the three parts
scad/weatherproof_params.scad      shared presets, gasket, and lid-fit clearances
scad/weatherproof_lib.scad         shared base / lid / gasket geometry
scad/weatherproof_dims.scad        shared box size and mounting-ear spacing
scad/indoor_enclosure.scad         vented indoor box with wire U-slot
scad/tpost_collar_common.scad      shared wrap-around T-post collar and optional 1/2" EMT bore
scad/tpost_mount.scad              T-post collar for the power box
scad/tpost_lock_pin.scad           T-post collar lock pin
scad/tpost_wyze_v3_collar.scad     T-post collar for the Wyze Cam v3
scad/tpost_wyze_v3_shelf.scad      Wyze Cam v3 shelf, flat on the bed
scad/tpost_wyze_v3_mount.scad      camera collar / shelf / pin preview
scad/tpost_wyze_v3_quad_collar.scad  4-way Wyze Cam v3 T-post collar
scad/tpost_wyze_v3_quad_pin.scad     longer lock pin for the 4-way collar
scad/tpost_wyze_v3_quad_mount.scad   4-way collar / shelves / pin preview
scad/tpost_cantex_fse_shelf.scad    compact Cantex FSE tab plate for the Wyze camera collar
scad/emt_snap_grommet.scad          snap-in cable grommet for a 3/8" hole in 1/2" EMT
stl/                               committed printable STLs for GitHub preview
Makefile                           local STL export into stl/
scripts/export-stl.sh              same export without make
scripts/check_weatherproof_fit.py  lid/base clearance and collision check
.github/workflows/build-stl.yml    CI renders, commits STLs, optional GitHub Release
.github/workflows/release-stl.yml  tagged GitHub Release of the rendered STLs
```
