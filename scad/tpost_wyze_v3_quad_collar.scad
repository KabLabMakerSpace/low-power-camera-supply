// =============================================================================
// 4-way wrap-around T-post / 1/2" EMT collar for Wyze Cam v3 shelves
// =============================================================================
// Same slide-over collar, T-cutout, stud channel, lead-in flare, and lock-pin
// slot as the single-camera mount. Four 1/4"-20 lugs sit 90° apart so
// tpost_wyze_v3_shelf.scad can be bolted on each face. camera_standoff pushes
// the shelves out far enough that the camera bodies, tilt travel, and rear
// USB pigtails stay clear of each other.
//
// The open center keeps the T-post cutout and adds a round bore for 1/2" EMT
// (17.93 mm OD). The collar is the same 22 mm height as the single-camera
// collar. Two diagonal 1/4"-20 clamp screws sit on bosses between the side
// and back lugs so they stay reachable after the shelves are bolted on.
//
// Print collar axis vertical, flared entry on the bed. No supports.
// Pair with four shelves, the longer quad lock pin, and four 1/4"-20 bolts.
// On EMT, also fit two 1/4"-20 clamp screws in the diagonal boss holes.
// =============================================================================

/* [T-Post Clearance] */
tpost_clearance = 4.0;

/* [T-Post Dimensions (mm)] */
tpost_face_w    = 37.0;
tpost_stem_d    = 35.0;
tpost_web_t     = 4.8;

/* [Camera Hardware] */
camera_bolt_d   = 6.8;   // 1/4"-20 clearance
camera_standoff = 8.0;   // Extra lug depth so adjacent cameras clear

/* [Cable Routing] */
cable_groove_d  = 7.0;   // Vertical USB drop channel at each collar corner
zip_slot_w      = 3.4;   // Zip-tie slot width
zip_slot_h      = 4.6;   // Zip-tie slot height
zip_slot_z      = 14.0;  // Above the lock-pin slot, below the lug tops

$fn = 48;

include <tpost_collar_common.scad>

/* [1/2 in EMT] */
// Assigned after the include so these values win over the shared defaults.
wyze_emt_fit    = true;
emt_od          = 17.93;  // UL 797 / ANSI C80.3 1/2" trade-size EMT OD
emt_clearance   = 1.20;   // Radial slip; ~20.3 mm clear bore after FDM shrink
emt_bore_d      = emt_od + 2 * emt_clearance;

lug_h       = collar_h;  // Same 22 mm height as tpost_wyze_v3_collar
quad_lug_t  = lug_t + camera_standoff;
side_lug_y  = (collar_y0 + collar_y1) / 2;
front_lug_y = collar_y1 - 2.0;
back_lug_y  = collar_y0 - quad_lug_t + 2.0;
pin_slot_y  = tpost_face_t + stud_clear_d / 2 - pin_slot_w / 2;
quad_span_x = collar_span_x + 2 * quad_lug_t;
emt_screw_z = collar_h / 2;
emt_boss_t  = 8.0;
emt_boss_w  = 10.0;
emt_boss_gap = 1.6;  // Clearance behind each side lug
emt_boss_y1 = side_lug_y - lug_w / 2 - emt_boss_gap;
emt_boss_y0 = emt_boss_y1 - emt_boss_w;
emt_boss_cy = (emt_boss_y0 + emt_boss_y1) / 2;
emt_boss_cx = collar_x1 + emt_boss_t;
emt_clamp_angle = atan2(emt_boss_cy - emt_cy, emt_boss_cx - emt_cx);
emt_clamp_len = sqrt(pow(emt_boss_cx - emt_cx, 2) + pow(emt_boss_cy - emt_cy, 2)) + 2.0;

echo(str("tpost_wyze_v3_quad_collar tpost_clearance=", tpost_clearance,
         " collar=", collar_span_x, "x", collar_span_y,
         " collar_h=", collar_h,
         " quad_lug_t=", quad_lug_t,
         " pin_extra=", 2 * quad_lug_t,
         " emt_bore=", emt_bore_d,
         " clamp_angle=", emt_clamp_angle,
         " boss_y=", emt_boss_y0, ":", emt_boss_y1));

module quad_front_lug() {
    translate([-lug_w / 2, front_lug_y, 0])
        cube([lug_w, quad_lug_t, lug_h]);
    hull() {
        translate([-lug_w / 2 + 2.0, collar_y1 - 8.0, 0])
            cube([lug_w - 4.0, 8.0, lug_h]);
        translate([-lug_w / 2, front_lug_y, 0])
            cube([lug_w, 2.0, lug_h]);
    }
}

module quad_back_lug() {
    translate([-lug_w / 2, back_lug_y, 0])
        cube([lug_w, quad_lug_t, lug_h]);
    hull() {
        translate([-lug_w / 2 + 2.0, collar_y0, 0])
            cube([lug_w - 4.0, 8.0, lug_h]);
        translate([-lug_w / 2, collar_y0 - 2.0, 0])
            cube([lug_w, 2.0, lug_h]);
    }
}

module quad_side_lug(dir = 1) {
    x_outer = (dir > 0) ? collar_x1 - 2.0 : collar_x0 + 2.0 - quad_lug_t;
    translate([x_outer, side_lug_y - lug_w / 2, 0])
        cube([quad_lug_t, lug_w, lug_h]);
    hull() {
        if (dir > 0) {
            translate([collar_x1 - 8.0, side_lug_y - lug_w / 2 + 2.0, 0])
                cube([8.0, lug_w - 4.0, lug_h]);
            translate([collar_x1 - 2.0, side_lug_y - lug_w / 2, 0])
                cube([2.0, lug_w, lug_h]);
        } else {
            translate([collar_x0, side_lug_y - lug_w / 2 + 2.0, 0])
                cube([8.0, lug_w - 4.0, lug_h]);
            translate([collar_x0, side_lug_y - lug_w / 2, 0])
                cube([2.0, lug_w, lug_h]);
        }
    }
}

module quad_emt_clamp_boss(dir = 1) {
    // Flat pad between a side lug and the back corner so a diagonal EMT
    // clamp screw can seat a nut without covering a shelf lug.
    x0 = (dir > 0) ? collar_x1 - 1.0 : collar_x0 + 1.0 - emt_boss_t;
    translate([x0, emt_boss_y0, 0])
        cube([emt_boss_t + 1.0, emt_boss_w, collar_h]);
}

module corner_zip_slot(x, y, along_x = true) {
    // Horizontal zip-tie tunnel beside a corner cable groove. Prints as a
    // short bridge with the collar axis vertical.
    if (along_x)
        translate([x, y - zip_slot_w / 2, zip_slot_z])
            cube([12.0, zip_slot_w, zip_slot_h]);
    else
        translate([x - zip_slot_w / 2, y, zip_slot_z])
            cube([zip_slot_w, 12.0, zip_slot_h]);
}

module tpost_wyze_v3_quad_collar() {
    difference() {
        union() {
            tpost_collar();
            quad_front_lug();
            quad_back_lug();
            quad_side_lug(1);
            quad_side_lug(-1);
            quad_emt_clamp_boss(1);
            quad_emt_clamp_boss(-1);
        }

        // 1/4"-20 holes through each lug, matching the shelf rear tab.
        translate([0, front_lug_y - 1.0, lug_h / 2])
            rotate([-90, 0, 0])
                cylinder(d = camera_bolt_d, h = quad_lug_t + 2.0);
        translate([0, collar_y0 + 1.0, lug_h / 2])
            rotate([90, 0, 0])
                cylinder(d = camera_bolt_d, h = quad_lug_t + 2.0);
        translate([collar_x1 - 1.0, side_lug_y, lug_h / 2])
            rotate([0, 90, 0])
                cylinder(d = camera_bolt_d, h = quad_lug_t + 2.0);
        translate([collar_x0 + 1.0, side_lug_y, lug_h / 2])
            rotate([0, -90, 0])
                cylinder(d = camera_bolt_d, h = quad_lug_t + 2.0);

        // 1/2" EMT bore plus diagonal clamp screws through the rear side bosses.
        wyze_emt_bore_cuts();
        emt_diag_setscrew_cut(emt_clamp_angle, emt_screw_z, emt_clamp_len);
        emt_diag_setscrew_cut(180 - emt_clamp_angle, emt_screw_z, emt_clamp_len);

        // Carry the lock-pin slot through the side lugs so the pin can still
        // be pushed in from either side after the shelves are bolted on.
        translate([collar_x0 - quad_lug_t - 1.0, pin_slot_y, 3.0])
            cube([quad_span_x + 2.0, pin_slot_w, pin_slot_h]);

        // Vertical cable drops at the four outer corners.
        for (x = [collar_x0 + 2.2, collar_x1 - 2.2],
             y = [collar_y0 + 2.2, collar_y1 - 2.2])
            translate([x, y, -0.1])
                cylinder(d = cable_groove_d, h = collar_h + 0.2);

        // Zip-tie slots that catch a cable sitting in each corner groove.
        corner_zip_slot(collar_x1 - 11.0, collar_y1 - 3.2, true);
        corner_zip_slot(collar_x0 - 1.0, collar_y1 - 3.2, true);
        corner_zip_slot(collar_x1 - 11.0, collar_y0 + 3.2, true);
        corner_zip_slot(collar_x0 - 1.0, collar_y0 + 3.2, true);
    }
}

tpost_wyze_v3_quad_collar();
