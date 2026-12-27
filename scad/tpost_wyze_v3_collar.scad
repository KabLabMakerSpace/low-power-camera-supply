// =============================================================================
// Wrap-around T-post / 1/2" EMT collar for a Wyze Cam v3 shelf
// =============================================================================
// Same slide-over collar as the power-box mount, with a shorter front lug and
// a 1/4"-20 hole. Bolt tpost_wyze_v3_shelf.scad to this lug.
// The open center keeps the T-post cutout and adds a round bore for 1/2" EMT
// (17.93 mm OD). Two side 1/4"-20 clamp screws lock the collar on smooth EMT.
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

/* [1/2 in EMT] */
// Assigned after the include so these values win over the shared defaults.
wyze_emt_fit    = true;
emt_od          = 17.93;  // UL 797 / ANSI C80.3 1/2" trade-size EMT OD
emt_clearance   = 1.20;   // Radial slip; ~20.3 mm clear bore after FDM shrink
emt_bore_d      = emt_od + 2 * emt_clearance;

lug_h = collar_h;
emt_screw_z = collar_h / 2;

echo(str("tpost_wyze_v3_collar tpost_clearance=", tpost_clearance,
         " collar=", collar_span_x, "x", collar_span_y,
         " emt_bore=", emt_bore_d, " screw_z=", emt_screw_z));

module tpost_wyze_v3_collar() {
    difference() {
        tpost_collar_with_lug(lug_h);
        translate([0, lug_y - 1, collar_h / 2])
            rotate([-90, 0, 0])
                cylinder(d = camera_bolt_d, h = lug_t + 2);
        wyze_emt_cuts(collar_x1, emt_screw_z);
    }
}

tpost_wyze_v3_collar();
