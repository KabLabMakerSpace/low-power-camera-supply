// =============================================================================
// Two-piece T-post mount for the weatherproof power enclosure
// =============================================================================
// Clamps onto a standard US studded steel fence T-post without sliding the
// bracket over the top of a tall post. The two halves can also be loosened and
// passed over a mushroomed post top: tpost_clearance and the flared channel
// lead-in leave room for a battered top, thick paint, or a slight bend.
//
// Front plate holes match the mounting-ear spacing of
// weatherproof_enclosure.scad for the selected module_preset.
// Rear saddle is shared with tpost_wyze_v3_mount.scad.
// =============================================================================

/* [Output Selection] */
part = "all"; // [all, front, clamp, assembly]

/* [Enclosure Match] */
// Same preset names as weatherproof_enclosure.scad. Hole spacing follows that box.
module_preset = "pd65w_standard"; // [pd65w_standard, pd65w_dc, sw3518_100w, custom]

/* [Custom Module Dimensions (mm)] */
board_len       = 32.0;
board_wid       = 20.0;
component_h     = 16.0;
terminal_space  = 26.0;

/* [Enclosure Fit — keep in sync with weatherproof_enclosure.scad] */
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
// Extra room around the steel cross-section. 4 mm default lets the open clamp
// slide over a mushroomed T-post top, then cinch down on the shaft.
tpost_clearance = 4.0;
// Nominal gap left between the front plate and rear saddle when the bolts are
// snug on a standard 1.25-1.33 lb/ft T-post. Gives the bolts travel to tighten.
clamp_gap       = 7.0;   // 6-8 mm recommended

/* [T-Post Dimensions (mm)] */
// Defaults match a typical 1.25-1.33 lb/ft US studded T-post.
tpost_face_w    = 37.0;  // flat face width (~36-38 mm)
tpost_stem_d    = 35.0;  // face-to-back stem depth (~34-36 mm)
tpost_web_t     = 4.8;   // web / stem thickness (~4.5-5 mm)

/* [Clamp Hardware] */
// 5.5 = M5, 6.6 = M6, 6.8 = 1/4"-20 clearance
clamp_bolt_d    = 5.5;
mount_bolt_d    = 4.5;   // M4 / #8 through the enclosure ears

$fn = 40;

include <weatherproof_dims.scad>
include <tpost_clamp_common.scad>

echo(str("tpost_mount preset=", module_preset,
         " hole_span=", mount_hole_span,
         " tpost_clearance=", tpost_clearance,
         " clamp_gap=", clamp_gap,
         " plate=", front_plate_w, "x", clamp_plate_h));

module tpost_mount_front() {
    plate_w = front_plate_w;
    plate_h = clamp_plate_h;
    hole_y0 = (plate_h - mount_hole_span) / 2;
    hole_y1 = hole_y0 + mount_hole_span;

    difference() {
        tpost_rounded_plate(plate_w, plate_h, front_plate_t, 4.0);

        tpost_stud_features_cut(plate_w, plate_h);
        tpost_front_clamp_holes(plate_w, plate_h);
        tpost_front_zip_slots(plate_w, plate_h);

        // Enclosure mounting-ear holes, stacked so the box stands vertical:
        // PG7 low-voltage gland at the bottom, USB-C at the top.
        translate([plate_w / 2, hole_y0, -1])
            cylinder(d = mount_bolt_d, h = front_plate_t + 2);
        translate([plate_w / 2, hole_y1, -1])
            cylinder(d = mount_bolt_d, h = front_plate_t + 2);
    }
}

if (part == "front") {
    tpost_mount_front();
} else if (part == "clamp") {
    tpost_rear_clamp();
} else if (part == "assembly") {
    tpost_mount_front();
    translate([0, 0, -(clamp_saddle_t + channel_d + clamp_gap)])
        tpost_rear_clamp();
} else {
    tpost_mount_front();
    translate([front_plate_w + 12, 0, 0])
        tpost_rear_clamp();
}
