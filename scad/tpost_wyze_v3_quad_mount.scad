// =============================================================================
// 4-way Wyze Cam v3 T-post mount assembly preview
// =============================================================================
// Print the parts from their standalone files:
//   tpost_wyze_v3_quad_collar.scad  collar axis vertical; fits a T-post or 1/2" EMT
//   tpost_wyze_v3_shelf.scad        shelf flat on the bed, print 4
//   tpost_wyze_v3_quad_pin.scad     longer locking pin for a T-post; use the
//                                   upper clamp screws when the support is EMT
// preview = "assembly" seats four shelves on the collar.
// preview = "exploded" pulls the shelves and pin away for inspection.
// Camera envelopes are preview-only and are not printed.
// =============================================================================

/* [Preview] */
preview = "assembly"; // [assembly, exploded]
show_cameras = true;

tpost_clearance = 4.0;
tpost_face_w    = 37.0;
tpost_stem_d    = 35.0;
tpost_web_t     = 4.8;
camera_bolt_d   = 6.8;
camera_standoff = 8.0;

$fn = 48;

include <tpost_collar_common.scad>

use <tpost_wyze_v3_quad_collar.scad>
use <tpost_wyze_v3_shelf.scad>

quad_lug_t   = lug_t + camera_standoff;
front_lug_y  = collar_y1 - 2.0;
side_lug_y   = (collar_y0 + collar_y1) / 2;
shelf_size   = 52.0;
shelf_t      = 5.0;
tab_t        = 6.0;
shelf_tab_outer = shelf_size - 0.2 + tab_t;

cam_w = 52.0;
cam_d = 51.0;
cam_h = 58.5;

module wyze_v3_envelope() {
    // Shelf local coords: tab at +Y, outer lens edge at Y=0.
    cam_y0 = shelf_size - 0.6 - cam_d;
    color("white", 0.45)
        translate([-cam_w / 2, cam_y0, shelf_t])
            cube([cam_w, cam_d, cam_h]);
    color("black", 0.55)
        translate([0, cam_y0, shelf_t + 32.0])
            rotate([90, 0, 0])
                cylinder(d = 16.0, h = 3.0);
    // Rear USB pigtail, pointing back toward the T-post.
    color("dimgray", 0.7)
        translate([0, cam_y0 + cam_d, shelf_t + 10.0])
            rotate([-90, 0, 0])
                cylinder(d = 4.5, h = 10.0);
}

module assembled_shelf() {
    tpost_wyze_v3_shelf();
    if (show_cameras)
        wyze_v3_envelope();
}

module shelf_on_front(gap = 0) {
    translate([0, front_lug_y + quad_lug_t + shelf_tab_outer + gap, 0])
        rotate([0, 0, 180])
            assembled_shelf();
}

module shelf_on_back(gap = 0) {
    translate([0, collar_y0 - quad_lug_t + 2.0 - shelf_tab_outer - gap, 0])
        assembled_shelf();
}

module shelf_on_right(gap = 0) {
    translate([collar_x1 - 2.0 + quad_lug_t + shelf_tab_outer + gap, side_lug_y, 0])
        rotate([0, 0, 90])
            assembled_shelf();
}

module shelf_on_left(gap = 0) {
    translate([collar_x0 + 2.0 - quad_lug_t - shelf_tab_outer - gap, side_lug_y, 0])
        rotate([0, 0, -90])
            assembled_shelf();
}

explode = (preview == "exploded") ? 22.0 : 0.0;

tpost_wyze_v3_quad_collar();
shelf_on_front(explode);
shelf_on_back(explode);
shelf_on_right(explode);
shelf_on_left(explode);

translate([collar_x1 + quad_lug_t + 18.0 + explode, side_lug_y - 20.0, 0])
    tpost_lock_pin(2 * quad_lug_t);
