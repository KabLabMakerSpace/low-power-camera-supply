// =============================================================================
// Wrap-around T-post collar for a Wyze Cam v3 shelf
// =============================================================================
// Same slide-over collar as the power-box mount, with a shorter front lug and
// a 1/4"-20 hole. Bolt tpost_wyze_v3_shelf.scad to this lug.
// Print collar axis vertical, flared entry on the bed.
// =============================================================================

/* [T-Post Clearance] */
tpost_clearance = 4.0;

/* [T-Post Dimensions (mm)] */
tpost_face_w    = 37.0;
tpost_stem_d    = 35.0;
tpost_web_t     = 4.8;

/* [Camera Hardware] */
camera_bolt_d   = 6.8;   // 1/4"-20 clearance

$fn = 48;

include <tpost_collar_common.scad>

lug_h = collar_h;

echo(str("tpost_wyze_v3_collar tpost_clearance=", tpost_clearance,
         " collar=", collar_span_x, "x", collar_span_y));

module tpost_wyze_v3_collar() {
    difference() {
        tpost_collar_with_lug(lug_h);
        translate([0, lug_y - 1, collar_h / 2])
            rotate([-90, 0, 0])
                cylinder(d = camera_bolt_d, h = lug_t + 2);
    }
}

tpost_wyze_v3_collar();
