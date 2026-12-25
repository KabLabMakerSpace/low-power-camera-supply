// =============================================================================
// Weatherproof 3D-Printed Enclosure: USB-C Fast-Charge Module -> Low-Voltage Line
// =============================================================================
// Print in PETG or ASA (4+ perimeters, 0.2 mm layers) for outdoor durability.
// Includes:
//   - Sealed walls (no vents) + overhanging drip-edge lid
//   - Perimeter gasket groove (2 mm silicone O-ring cord OR printable TPU gasket)
//   - External M3 bolt flanges (screws sit OUTSIDE the gasket seal)
//   - PG7 cable gland hole for the low-voltage line
//   - Two weatherproof USB-C entry modes:
//       "internal_gland" (recommended): USB-C plug connects INSIDE the dry box;
//           cable exits through a PG9 gland or split grommet.
//       "shrouded_port": USB-C port flush to wall under a downward rain hood.
//
// Default module_preset is "pd65w_standard" (32 x 20 mm PD65W step-down board).
// That preset leaves 16 mm above the PCB and 26 mm past the input edge so a
// 5.08 mm 2-pin screw-terminal block (~10-13 mm tall, ~8-10 mm deep) can be
// soldered onto the board pads with room for screw heads, wire bend, and the
// internal PG7 locknut. Terminal-end retainers stay flush with the PCB top
// and sit only at the corners so they do not collide with the terminal block.
// =============================================================================

/* [Output Selection] */
// "both" = base + lid flat; "gasket" = printable TPU seal; "all", "base", "lid", "assembly"
part = "all"; // [all, both, base, lid, gasket, assembly]

/* [Module Preset] */
// pd65w_standard : 32 x 20 mm PD65W step-down, solder/screw-terminal pads
// pd65w_dc       : 44 x 20 mm PD65W step-down with DC barrel jack
// sw3518_100w    : 57 x 22 mm 100W SW3518 full-protocol fast-charge module
// custom         : uses the Custom Module Dimensions below
module_preset = "pd65w_standard"; // [pd65w_standard, pd65w_dc, sw3518_100w, custom]

/* [Custom Module Dimensions (mm)] */
// Used only when module_preset == "custom". Named presets ignore these values.
board_len       = 32.0;  // PCB length (USB-C end to screw-terminal / pad end)
board_wid       = 20.0;  // PCB width
component_h     = 16.0;  // Tallest component above PCB (include screw-terminal + screw heads)
terminal_space  = 26.0;  // Internal space past the pad/terminal edge for overhang, wire bend, PG7 nut

/* [Board Fit (mm)] */
board_thick     = 1.6;   // PCB thickness
pcb_clearance   = 0.6;   // Fit clearance around PCB edges
standoff_h      = 3.0;   // Height under PCB for solder joints

/* [Weatherproof Cable Entry] */
// "internal_gland" keeps the USB-C plug completely dry inside the box (best).
// "shrouded_port" exposes the USB-C port under an angled rain hood.
usbc_entry_mode = "internal_gland"; // [internal_gland, shrouded_port]
usbc_plug_space = 32.0;  // Extra internal length on USB-C side for plug + bend + PG9 nut
usbc_gland_d    = 15.6;  // PG9 cable gland hole (15.2 mm thread + clearance)
lv_gland_d      = 12.8;  // PG7 cable gland hole for low-voltage cable (12.5 mm + clearance)

// Used only when usbc_entry_mode == "shrouded_port":
usbc_w          = 12.5;
usbc_h          = 7.5;
usbc_z_from_pcb = 2.0;
usbc_y_offset   = 0.0;
hood_depth      = 14.0;  // Rain hood projection over exposed USB-C port

/* [Gasket & Weatherproofing (mm)] */
gasket_d        = 2.2;   // 2.0 mm silicone O-ring cord (or printed TPU)
gasket_groove_w = 2.4;   // Groove width
gasket_groove_d = 1.6;   // Groove depth (leaves ~0.6 mm crush for compression)
wall            = 4.6;   // Thick rim to hold the perimeter gasket groove cleanly
floor_t         = 3.0;   // Floor thickness
lid_t           = 3.0;   // Lid thickness
drip_overhang   = 2.0;   // Roof overhang around outer wall to shed rain
drip_skirt_h    = 3.5;   // Downward drip skirt around lid perimeter
corner_r        = 4.0;   // Outer corner radius
lid_headroom    = 4.0;   // Extra air gap above the tallest component

/* [External Bolt Flanges & Mounting] */
screw_clear_d   = 3.4;   // M3 clearance hole through lid flange
screw_tap_d     = 2.9;   // M3 self-tap (or change to 4.2 for M3 heat-set brass inserts)
flange_w        = 9.0;   // Width of corner bolt ears outside gasket seal
mounting_ears   = true;  // Bottom mounting tabs for wall/post mounting
mount_hole_d    = 4.5;   // M4 / #8 screw mounting holes

$fn = 40;

include <weatherproof_dims.scad>

echo(str("module_preset=", module_preset,
         " board=", mod_len, "x", mod_wid, "x", mod_h,
         " terminal_space=", mod_term_space,
         " mount_hole_span=", mount_hole_span));

// =============================================================================
// Derived Positions
// =============================================================================

// PCB position inside cavity
pcb_x0 = wall + extra_usbc_len + pcb_clearance;
pcb_y0 = (outer_w - mod_wid) / 2;
pcb_z0 = floor_t + standoff_h;

// Gasket centerline runs down the middle of the thick rim
gasket_inset = wall / 2;

// 4 external bolt bosses on the +Y and -Y sides (completely outside the seal)
bolt_x1 = corner_r + 6.0;
bolt_x2 = outer_l - corner_r - 6.0;
bolt_y1 = -flange_w / 2;
bolt_y2 = outer_w + flange_w / 2;
bolt_positions = [
    [bolt_x1, bolt_y1],
    [bolt_x2, bolt_y1],
    [bolt_x1, bolt_y2],
    [bolt_x2, bolt_y2]
];

// =============================================================================
// Helpers
// =============================================================================
module rounded_rect(l, w, r) {
    hull() {
        for (x = [r, l - r], y = [r, w - r])
            translate([x, y]) circle(r = r);
    }
}

module rounded_box(l, w, h, r) {
    linear_extrude(height = h) rounded_rect(l, w, r);
}

// Closed perimeter path centered at `inset` from outer box edges
module gasket_track_2d(track_w) {
    r_mid = max(1.0, corner_r - gasket_inset);
    difference() {
        offset(delta = track_w / 2)
            translate([gasket_inset, gasket_inset])
                rounded_rect(outer_l - 2 * gasket_inset, outer_w - 2 * gasket_inset, r_mid);
        offset(delta = -track_w / 2)
            translate([gasket_inset, gasket_inset])
                rounded_rect(outer_l - 2 * gasket_inset, outer_w - 2 * gasket_inset, r_mid);
    }
}

// =============================================================================
// Base Enclosure
// =============================================================================
module weatherproof_base() {
    difference() {
        union() {
            // Main sealed shell
            rounded_box(outer_l, outer_w, outer_h, corner_r);

            // External bolt ears (outside the gasket seal so screws never leak)
            for (p = bolt_positions) {
                hull() {
                    translate([p[0], p[1], outer_h - 12.0])
                        cylinder(d = flange_w, h = 12.0);
                    // Blend smoothly into side wall
                    wall_y = (p[1] < 0) ? 1.0 : outer_w - 1.0;
                    translate([p[0], wall_y, outer_h - 14.0])
                        cylinder(d = flange_w, h = 14.0);
                }
            }

            // Optional downward rain shroud over exposed USB-C port
            if (usbc_entry_mode == "shrouded_port") {
                usbc_yc = outer_w / 2 + usbc_y_offset;
                usbc_zc = pcb_z0 + board_thick + usbc_z_from_pcb;
                hood_w = usbc_w + 8.0;
                hood_top_z = usbc_zc + usbc_h / 2 + 4.0;
                difference() {
                    // Angled outer hood (open on the bottom for drainage & cable entry)
                    hull() {
                        translate([-0.5, usbc_yc - hood_w / 2, floor_t])
                            cube([0.5, hood_w, hood_top_z - floor_t]);
                        translate([-hood_depth, usbc_yc - hood_w / 2, floor_t])
                            cube([2.0, hood_w, hood_top_z - floor_t - 4.0]);
                    }
                    // Hollow underside of hood
                    translate([-hood_depth - 1, usbc_yc - (hood_w - 4.0) / 2, -1])
                        cube([hood_depth + 1.5, hood_w - 4.0, hood_top_z - 2.4]);
                }
            }

            // Bottom mounting ears
            if (mounting_ears) {
                ear_l = 14.0;
                ear_w = 11.0;
                for (side = [-1, 1]) {
                    ey = (side < 0) ? -ear_w + corner_r : outer_w - corner_r;
                    translate([outer_l / 2 - ear_l / 2, ey, 0])
                        rounded_box(ear_l, ear_w, floor_t + 1.5, 3.0);
                }
            }
        }

        // Main inner electronics cavity
        translate([wall, wall, floor_t])
            rounded_box(inner_l, inner_w, inner_h + 1, max(1.0, corner_r - wall * 0.5));

        // Perimeter gasket groove in top rim
        translate([0, 0, outer_h - gasket_groove_d])
            linear_extrude(height = gasket_groove_d + 0.5)
                gasket_track_2d(gasket_groove_w);

        // External M3 bolt holes (tap or brass heat-set inserts)
        for (p = bolt_positions) {
            translate([p[0], p[1], outer_h - 11.0])
                cylinder(d = screw_tap_d, h = 12.0);
        }

        // USB-C end wall (X = 0): PG9 gland hole OR shrouded USB-C cutout
        if (usbc_entry_mode == "internal_gland") {
            gland_z = floor_t + inner_h / 2;
            translate([-1, outer_w / 2, gland_z])
                rotate([0, 90, 0])
                    cylinder(d = usbc_gland_d, h = wall + 2);
        } else {
            usbc_yc = outer_w / 2 + usbc_y_offset;
            usbc_zc = pcb_z0 + board_thick + usbc_z_from_pcb;
            translate([-1, usbc_yc, usbc_zc])
                rotate([0, 90, 0])
                    linear_extrude(height = wall + 2)
                        hull() {
                            translate([0, -usbc_w / 2 + usbc_h / 2]) circle(d = usbc_h);
                            translate([0,  usbc_w / 2 - usbc_h / 2]) circle(d = usbc_h);
                        }
        }

        // Low-voltage end wall (X = outer_l): PG7 cable gland hole
        lv_gland_z = floor_t + inner_h / 2;
        translate([outer_l - wall - 1, outer_w / 2, lv_gland_z])
            rotate([0, 90, 0])
                cylinder(d = lv_gland_d, h = wall + 2);

        // Bottom mounting ear holes
        if (mounting_ears) {
            for (side = [-1, 1]) {
                hy = (side < 0) ? -5.5 + corner_r / 2 : outer_w + 5.5 - corner_r / 2;
                translate([outer_l / 2, hy, -1])
                    cylinder(d = mount_hole_d, h = floor_t + 3.5);
            }
        }
    }

    // Internal PCB support rails, side guides & stops
    rail_w = 2.5;
    for (ry = [pcb_y0, pcb_y0 + mod_wid - rail_w]) {
        translate([pcb_x0, ry, floor_t])
            cube([mod_len, rail_w, standoff_h]);
    }
    guide_h = standoff_h + board_thick + 1.8;
    // Side guides stop short of both ends so a terminal block on the pad edge
    // and the USB-C plug body stay clear of the rails.
    for (gy = [pcb_y0 - 1.8 - pcb_clearance / 2, pcb_y0 + mod_wid + pcb_clearance / 2]) {
        translate([pcb_x0 + 4, gy, floor_t])
            cube([max(4.0, mod_len - 10), 1.8, guide_h]);
    }

    // USB-C end: corner stops only, center left open for the plug.
    usbc_stop_h = standoff_h + board_thick + 2.5;
    usbc_stop_x = pcb_x0 - 2.0 - pcb_clearance;
    if (usbc_stop_x > wall + 1.5) {
        for (sy = [pcb_y0, pcb_y0 + mod_wid - 3.0]) {
            translate([usbc_stop_x, sy, floor_t])
                cube([2.0, 3.0, usbc_stop_h]);
        }
    }

    // Terminal / pad end: corner-only retainers flush with the PCB top.
    // A 5.08 mm 2-pin block (~10 mm wide, 8-10 mm deep) sits in the open
    // center and can overhang the board edge into terminal_space.
    term_stop_h = standoff_h + board_thick;
    term_stop_w = 3.0;
    term_stop_x = pcb_x0 + mod_len + pcb_clearance;
    for (sy = [pcb_y0, pcb_y0 + mod_wid - term_stop_w]) {
        translate([term_stop_x, sy, floor_t])
            cube([1.6, term_stop_w, term_stop_h]);
    }
}

// =============================================================================
// Weatherproof Overhanging Lid (with gasket compression tongue)
// =============================================================================
module weatherproof_lid() {
    lid_l = outer_l + 2 * drip_overhang;
    lid_w = outer_w + 2 * drip_overhang;
    lid_r = corner_r + drip_overhang;

    difference() {
        union() {
            // Top roof plate with rain overhang
            translate([-drip_overhang, -drip_overhang, 0])
                rounded_box(lid_l, lid_w, lid_t, lid_r);

            // Downward drip skirt around outer perimeter (notched for bolt ears)
            translate([-drip_overhang, -drip_overhang, lid_t])
                difference() {
                    rounded_box(lid_l, lid_w, drip_skirt_h, lid_r);
                    translate([drip_overhang - 0.35, drip_overhang - 0.35, -0.5])
                        rounded_box(outer_l + 0.70, outer_w + 0.70, drip_skirt_h + 1.5, corner_r + 0.35);
                }

            // Matching compression tongue that presses into the gasket groove
            translate([0, 0, lid_t])
                linear_extrude(height = 1.0)
                    gasket_track_2d(gasket_groove_w - 0.6);

            // External bolt ears matching base
            for (p = bolt_positions) {
                hull() {
                    translate([p[0], p[1], 0])
                        cylinder(d = flange_w, h = lid_t);
                    wall_y = (p[1] < 0) ? 0.0 : outer_w;
                    translate([p[0], wall_y, 0])
                        cylinder(d = flange_w, h = lid_t);
                }
            }
        }

        // Clearances around external bolt ears so the drip skirt doesn't collide
        for (p = bolt_positions) {
            translate([p[0], p[1], lid_t - 0.1])
                cylinder(d = flange_w + 0.8, h = drip_skirt_h + 1.0);
            // M3 screw clearance holes
            translate([p[0], p[1], -0.5])
                cylinder(d = screw_clear_d, h = lid_t + 2.0);
        }
    }
}

// =============================================================================
// Printable TPU Gasket (optional alternative to 2 mm silicone O-ring cord)
// =============================================================================
module printable_gasket() {
    linear_extrude(height = gasket_d)
        gasket_track_2d(gasket_groove_w - 0.25);
}

// =============================================================================
// Layout
// =============================================================================
if (part == "base") {
    weatherproof_base();
} else if (part == "lid") {
    weatherproof_lid();
} else if (part == "gasket") {
    printable_gasket();
} else if (part == "assembly") {
    weatherproof_base();
    color("orange", 0.9)
        translate([0, 0, outer_h - gasket_groove_d])
            printable_gasket();
    color("steelblue", 0.8)
        translate([0, outer_w, outer_h + lid_t + 0.4])
            rotate([180, 0, 0])
                weatherproof_lid();
} else if (part == "both") {
    weatherproof_base();
    translate([0, outer_w + flange_w + 14, 0])
        weatherproof_lid();
} else {
    // "all" - base, lid, and printable TPU gasket laid flat
    weatherproof_base();
    translate([0, outer_w + flange_w + 14, 0])
        weatherproof_lid();
    translate([outer_l + 14, 0, 0])
        printable_gasket();
}
