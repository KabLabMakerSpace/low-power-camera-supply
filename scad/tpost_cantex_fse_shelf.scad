// =============================================================================
// Compact T-post frame for a Cantex Type FSE 1-gang box
// =============================================================================
// Holds Cantex 5133363 / R5133363 (Home Depot SKU 202043495) by the four
// side mounting tabs only. Catalog centers: 3.438 in. horizontal (87.325 mm)
// by 2.625 in. vertical (66.675 mm). The frame is an open rectangle sized
// around those tabs, so the top and bottom of the box, including the 1/2 in.
// conduit hub, stay clear.
//
// The center pad bolts to tpost_wyze_v3_collar.scad on the same 1/4"-20 hole,
// 34 mm lug width, and 22 mm lug height used by tpost_wyze_v3_shelf.scad.
// The 4-way collar uses that same lug face.
//
// Print flat on the bed, Cantex tab face down, collar pad up. No supports.
// PETG or ASA.
// =============================================================================

/* [Cantex FSE 5133363] */
// Nominal catalog inches converted to millimeters.
cantex_box_w      = 2.875 * 25.4;  // A, body width
cantex_box_h      = 4.563 * 25.4;  // B, body height
cantex_lug_dx     = 3.438 * 25.4;  // E, horizontal tab-hole centers
cantex_lug_dy     = 2.625 * 25.4;  // C, vertical tab-hole centers

/* [Frame] */
frame_t           = 6.0;
bar_w             = 10.0;          // Skeleton rail width
ear_d             = 18.0;          // Pad under each side tab
collar_standoff   = 8.0;           // Raises the collar pad off the frame back

/* [Wyze Collar Link] */
// Match tpost_wyze_v3_collar.scad and the rear tab on tpost_wyze_v3_shelf.scad.
collar_pad_w      = 34.0;          // lug_w on the Wyze collar
collar_pad_h      = 22.0;          // collar_h / shelf tab_h
collar_bolt_d     = 6.8;           // 1/4"-20 clearance

/* [Tab Hardware] */
// #8 / M4 clearance, with a short slot for PVC molding variance.
lug_slot_d        = 4.8;
lug_slot_l        = 7.0;

$fn = 48;

lug_x = cantex_lug_dx / 2;
lug_y = cantex_lug_dy / 2;
frame_w = cantex_lug_dx + ear_d;
frame_h = cantex_lug_dy + ear_d;
collar_pad_z = frame_t + collar_standoff;

echo(str("tpost_cantex_fse_shelf frame=", frame_w, "x", frame_h,
         " lug=", cantex_lug_dx, "x", cantex_lug_dy,
         " collar_bolt=", collar_bolt_d,
         " pad=", collar_pad_w, "x", collar_pad_h));

module slot_2d(d, l) {
    hull() {
        translate([-(l - d) / 2, 0])
            circle(d = d);
        translate([(l - d) / 2, 0])
            circle(d = d);
    }
}

module tab_ears() {
    for (x = [-lug_x, lug_x],
         y = [-lug_y, lug_y])
        translate([x, y, 0])
            cylinder(d = ear_d, h = frame_t);
}

module frame_rails() {
    // Left and right rails tie the upper and lower tabs on each side.
    for (x = [-lug_x, lug_x])
        translate([x - bar_w / 2, -lug_y, 0])
            cube([bar_w, cantex_lug_dy, frame_t]);

    // Center crossbar carries the collar pad and ties the two sides together.
    translate([-lug_x, -bar_w / 2, 0])
        cube([cantex_lug_dx, bar_w, frame_t]);
}

module collar_pad() {
    // Same 34 x 22 mm face as the Wyze shelf rear tab, raised so the side
    // rails clear the collar body and the tab nuts stay reachable.
    translate([-collar_pad_w / 2, -collar_pad_h / 2, frame_t - 0.2])
        cube([collar_pad_w, collar_pad_h, collar_standoff + 0.2]);
}

module tab_hole_positions() {
    for (x = [-lug_x, lug_x],
         y = [-lug_y, lug_y])
        translate([x, y])
            children();
}

module tpost_cantex_fse_shelf() {
    difference() {
        union() {
            tab_ears();
            frame_rails();
            collar_pad();
        }

        // Four side-tab slots, open through the frame for a nut on the back.
        tab_hole_positions()
            translate([0, 0, -1])
                linear_extrude(height = frame_t + 2)
                    slot_2d(lug_slot_d, lug_slot_l);

        // One 1/4"-20 hole through the standoff pad, matching the Wyze collar lug.
        translate([0, 0, -1])
            cylinder(d = collar_bolt_d, h = collar_pad_z + 2);
    }
}

// Center the print on the bed. The open frame leaves the box top, box bottom,
// and conduit hub outside the bracket.
translate([0, frame_h / 2, 0])
    tpost_cantex_fse_shelf();
