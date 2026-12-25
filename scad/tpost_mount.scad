// =============================================================================
// Wrap-around T-post collar for the weatherproof power enclosure
// =============================================================================
// Compact rounded collar that slides over a standard US studded T-post.
// The T-shaped cutout is oversized by tpost_clearance so a mushroomed top can
// pass. A stud channel lets the collar drop past the nubs. Print
// tpost_lock_pin.scad and push the pin through the collar slot under a stud
// so the mount cannot slide down.
//
// Print this file as-is: collar axis vertical, flared entry on the bed.
// Shared collar geometry: tpost_collar_common.scad
// Matching Wyze Cam v3 collar: tpost_wyze_v3_collar.scad
// =============================================================================

/* [Enclosure Match] */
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

/* [T-Post Clearance] */
// Extra millimeters around the T-post. 4 mm default clears a mushroomed,
// painted, or slightly bent top. Raise to 5-6 mm if a post is badly battered.
tpost_clearance = 4.0;

/* [T-Post Dimensions (mm)] */
tpost_face_w    = 37.0;
tpost_stem_d    = 35.0;
tpost_web_t     = 4.8;

/* [Mounting Hardware] */
mount_bolt_d    = 4.5;   // M4 / #8 through the enclosure ears

$fn = 48;

include <weatherproof_dims.scad>
include <tpost_collar_common.scad>

lug_h = max(collar_h, mount_hole_span + 24.0);

echo(str("tpost_mount preset=", module_preset,
         " hole_span=", mount_hole_span,
         " tpost_clearance=", tpost_clearance,
         " collar=", collar_span_x, "x", collar_span_y,
         " lug_h=", lug_h));

module tpost_mount_collar() {
    hole_z0 = (lug_h - mount_hole_span) / 2;
    hole_z1 = hole_z0 + mount_hole_span;

    difference() {
        tpost_collar_with_lug(lug_h);

        // Enclosure mounting-ear holes, stacked so the box stands vertical:
        // PG7 low-voltage gland at the bottom, USB-C at the top.
        translate([0, lug_y - 1, hole_z0])
            rotate([-90, 0, 0])
                cylinder(d = mount_bolt_d, h = lug_t + 2);
        translate([0, lug_y - 1, hole_z1])
            rotate([-90, 0, 0])
                cylinder(d = mount_bolt_d, h = lug_t + 2);
    }
}

tpost_mount_collar();
