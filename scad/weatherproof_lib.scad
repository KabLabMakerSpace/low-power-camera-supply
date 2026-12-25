// =============================================================================
// Shared weatherproof enclosure geometry.
// Include AFTER weatherproof_params.scad (or equivalent parent assignments).
// =============================================================================

include <weatherproof_dims.scad>

echo(str("module_preset=", module_preset,
         " board=", mod_len, "x", mod_wid, "x", mod_h,
         " terminal_space=", mod_term_space,
         " mount_hole_span=", mount_hole_span,
         " outer_l=", outer_l,
         " outer_w=", outer_w,
         " outer_h=", outer_h,
         " drip_overhang=", drip_overhang,
         " lid_skirt_clearance=", lid_skirt_clearance,
         " lid_ear_clearance=", lid_ear_clearance,
         " lid_tongue_clearance=", lid_tongue_clearance));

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

lid_outer_l = outer_l + 2 * drip_overhang;
lid_outer_w = outer_w + 2 * drip_overhang;
lid_outer_r = corner_r + drip_overhang;
lid_tongue_w = gasket_groove_w - 2 * lid_tongue_clearance;
lid_skirt_inner_r = corner_r + lid_skirt_clearance;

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

// Lid as it sits on the assembled box: roof on top, drip skirt hanging down.
module weatherproof_lid_assembled() {
    translate([0, outer_w, outer_h + lid_t + lid_seat_gap])
        rotate([180, 0, 0])
            weatherproof_lid();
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
// Weatherproof Overhanging Lid (print orientation: roof on the bed, skirt up)
// =============================================================================
module weatherproof_lid() {
    difference() {
        union() {
            // Top roof plate with rain overhang
            translate([-drip_overhang, -drip_overhang, 0])
                rounded_box(lid_outer_l, lid_outer_w, lid_t, lid_outer_r);

            // Drip skirt around outer perimeter (notched for bolt ears).
            // Inner opening is oversized by lid_skirt_clearance so the printed
            // cover drops over the base without binding.
            translate([-drip_overhang, -drip_overhang, lid_t])
                difference() {
                    rounded_box(lid_outer_l, lid_outer_w, drip_skirt_h, lid_outer_r);
                    translate([drip_overhang - lid_skirt_clearance, drip_overhang - lid_skirt_clearance, -0.5])
                        rounded_box(outer_l + 2 * lid_skirt_clearance,
                                    outer_w + 2 * lid_skirt_clearance,
                                    drip_skirt_h + 1.5,
                                    lid_skirt_inner_r);
                }

            // Matching compression tongue that presses into the gasket groove
            translate([0, 0, lid_t])
                linear_extrude(height = 1.0)
                    gasket_track_2d(lid_tongue_w);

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

        // Skirt notches follow the same hull as the base bolt ears, expanded by
        // lid_ear_clearance. A plain cylinder at the bolt center does not clear
        // the ear blend into the side wall, which made printed lids bind.
        for (p = bolt_positions) {
            hull() {
                translate([p[0], p[1], lid_t - 0.1])
                    cylinder(d = flange_w + 2 * lid_ear_clearance, h = drip_skirt_h + 1.0);
                wall_y = (p[1] < 0) ? 1.0 : outer_w - 1.0;
                translate([p[0], wall_y, lid_t - 0.1])
                    cylinder(d = flange_w + 2 * lid_ear_clearance, h = drip_skirt_h + 1.0);
            }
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
