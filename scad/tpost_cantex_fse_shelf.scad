// =============================================================================
// T-post shelf-link plate for a Cantex Type FSE 1-gang box
// =============================================================================
// Holds Cantex 5133363 / R5133363 (Home Depot SKU 202043495):
//   1/2 in. hub, 22.5 cu. in., four rear mounting lugs.
// Catalog centers: 3.438 in. horizontal (87.325 mm) by 2.625 in. vertical
// (66.675 mm). The plate bolts to tpost_mount_collar.scad on the same two
// M4 / #8 holes used by the weatherproof power box.
//
// Print flat on the bed, Cantex mounting face down, ribs and collar pad up.
// No supports. PETG or ASA.
// =============================================================================

/* [Enclosure Match] */
// Keep these aligned with tpost_mount.scad so the collar holes stay on the
// weatherproof-box ear spacing (48.2 mm for pd65w_standard).
module_preset = "pd65w_standard"; // [pd65w_standard, pd65w_dc, sw3518_100w, custom]
board_len       = 32.0;
board_wid       = 20.0;
component_h     = 16.0;
terminal_space  = 26.0;
board_thick     = 1.6;
pcb_clearance   = 0.6;
standoff_h      = 3.0;
usbc_entry_mode = "internal_gland";
usbc_plug_space = 32.0;
usbc_gland_d    = 15.6;
wall            = 4.6;
floor_t         = 3.0;
corner_r        = 4.0;
lid_headroom    = 4.0;
mount_hole_d    = 4.5;

/* [Cantex FSE 5133363] */
// Nominal catalog inches converted to millimeters.
cantex_box_w      = 2.875 * 25.4;  // A, body width
cantex_box_h      = 4.563 * 25.4;  // B, body height
cantex_box_d      = 2.375 * 25.4;  // D, body depth
cantex_lug_dx     = 3.438 * 25.4;  // E, horizontal hole centers
cantex_lug_dy     = 2.625 * 25.4;  // C, vertical hole centers
cantex_hub_bore   = 0.875 * 25.4;  // F, 1/2 in. hub bore
cantex_hub_od     = 30.0;          // Typical 1/2 in. hub outside diameter

/* [Plate] */
plate_t           = 6.0;
plate_margin_x    = 14.0;          // Material past each lug-hole center
plate_margin_y    = 16.0;
plate_corner_r    = 6.0;
rib_t             = 4.0;
rib_h             = 7.0;
collar_pad_w      = 34.0;          // Matches tpost collar lug_w
collar_pad_extra  = 18.0;          // Pad length past the two collar holes
collar_standoff   = 10.0;          // Nut clearance behind the Cantex lugs
collar_bolt_d     = 4.5;           // M4 / #8, matching the power-box collar

/* [Lug Hardware] */
lug_slot_d        = 5.2;           // #10 / M5 clearance, also takes #8 / M4
lug_slot_l        = 8.0;           // Short horizontal slot for PVC molding variance
nut_clear_r       = 8.5;           // Keep ribs off the nut seats

/* [Conduit Hub] */
hub_notch_w       = 44.0;          // Hub OD plus a fitting or cable gland
hub_notch_h       = 30.0;
hub_notch_r       = 6.0;

$fn = 48;

include <weatherproof_dims.scad>

plate_w = cantex_lug_dx + 2 * plate_margin_x;
plate_h = cantex_box_h + 2 * plate_margin_y;
collar_pad_h = mount_hole_span + collar_pad_extra;
collar_pad_z = plate_t + collar_standoff;
lug_x = cantex_lug_dx / 2;
lug_y0 = plate_h / 2 - cantex_lug_dy / 2;
lug_y1 = plate_h / 2 + cantex_lug_dy / 2;

echo(str("tpost_cantex_fse_shelf plate=", plate_w, "x", plate_h,
         " lug=", cantex_lug_dx, "x", cantex_lug_dy,
         " collar_span=", mount_hole_span,
         " hub_notch=", hub_notch_w, "x", hub_notch_h));

module rounded_plate_2d(w, h, r) {
    hull() {
        for (x = [-w / 2 + r, w / 2 - r],
             y = [r, h - r])
            translate([x, y])
                circle(r = r);
    }
}

module slot_2d(d, l) {
    hull() {
        translate([-(l - d) / 2, 0])
            circle(d = d);
        translate([(l - d) / 2, 0])
            circle(d = d);
    }
}

module hub_notch_2d() {
    // Open at the bottom edge so a conduit fitting or gland can enter from below.
    hull() {
        translate([-hub_notch_w / 2, -1])
            square([hub_notch_w, 1.2]);
        translate([-hub_notch_w / 2 + hub_notch_r, hub_notch_h - hub_notch_r])
            circle(r = hub_notch_r);
        translate([ hub_notch_w / 2 - hub_notch_r, hub_notch_h - hub_notch_r])
            circle(r = hub_notch_r);
    }
}

module plate_blank() {
    linear_extrude(height = plate_t)
        difference() {
            rounded_plate_2d(plate_w, plate_h, plate_corner_r);
            hub_notch_2d();
        }
}

module collar_pad() {
    translate([-collar_pad_w / 2, (plate_h - collar_pad_h) / 2, plate_t - 0.2])
        cube([collar_pad_w, collar_pad_h, collar_standoff + 0.2]);
}

module rib_bar(x, y, w, h) {
    translate([x, y, plate_t - 0.2])
        cube([w, h, rib_h + 0.2]);
}

module stiffening_ribs() {
    inset = 3.0;
    notch_keep = hub_notch_w / 2 + 5.0;

    // Side rails stay outboard of the lug-nut seats.
    rib_bar(-plate_w / 2 + inset, inset, rib_t, plate_h - 2 * inset);
    rib_bar( plate_w / 2 - inset - rib_t, inset, rib_t, plate_h - 2 * inset);

    // Top rail
    rib_bar(-plate_w / 2 + inset, plate_h - inset - rib_t, plate_w - 2 * inset, rib_t);

    // Bottom rails stop beside the hub notch
    rib_bar(-plate_w / 2 + inset, inset, plate_w / 2 - notch_keep - inset, rib_t);
    rib_bar( notch_keep, inset, plate_w / 2 - notch_keep - inset, rib_t);

    // Short rails between the collar pad and each lug column so a nut and
    // wrench still fit on every Cantex hole.
    rail_x0 = collar_pad_w / 2 + 1.0;
    rail_w = lug_x - nut_clear_r - rail_x0;
    if (rail_w > 2.0) {
        // Skip a rail under the lower lugs: that band is the hub notch and
        // the lower nut seats.
        for (y = [(lug_y0 + lug_y1) / 2 - rib_t / 2,
                  lug_y1 + nut_clear_r + 1.0]) {
            rib_bar(-rail_x0 - rail_w, y, rail_w, rib_t);
            rib_bar( rail_x0, y, rail_w, rib_t);
        }
    }
}

module lug_hole_positions() {
    for (x = [-lug_x, lug_x],
         y = [lug_y0, lug_y1])
        translate([x, y])
            children();
}

module collar_hole_positions() {
    hole_y0 = (plate_h - mount_hole_span) / 2;
    for (y = [hole_y0, hole_y0 + mount_hole_span])
        translate([0, y])
            children();
}

module tpost_cantex_fse_shelf() {
    difference() {
        union() {
            plate_blank();
            collar_pad();
            stiffening_ribs();
        }

        // Four Cantex lug slots, open through the plate for a nut on the back.
        lug_hole_positions()
            translate([0, 0, -1])
                linear_extrude(height = plate_t + 2)
                    slot_2d(lug_slot_d, lug_slot_l);

        // Two collar holes through the standoff pad, matching tpost_mount_collar.
        collar_hole_positions()
            translate([0, 0, -1])
                cylinder(d = collar_bolt_d, h = collar_pad_z + 2);
    }
}

tpost_cantex_fse_shelf();
