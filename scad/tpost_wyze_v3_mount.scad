// =============================================================================
// Two-piece T-post mount for a Wyze Cam v3
// =============================================================================
// Uses the same rear T-post clamp saddle and bolt spacing as tpost_mount.scad.
// The front piece is a gusseted horizontal shelf (~52 x 52 mm) with a recessed
// pocket for the camera's magnetic base or 40 mm steel disc, a 1/4"-20 hole,
// and a side slot for the USB power pigtail. No visor is added, so the
// camera's wide field of view stays clear.
//
// tpost_clearance and the flared channel let the open clamp pass a mushroomed
// T-post top, then cinch down on the shaft.
// =============================================================================

/* [Output Selection] */
part = "all"; // [all, front, clamp, assembly]

/* [Enclosure Match] */
// Used only so the shared rear clamp stays the same size as tpost_mount.scad.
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
// Extra room around the steel cross-section. 4 mm default lets the open clamp
// slide over a mushroomed T-post top, then cinch down on the shaft.
tpost_clearance = 4.0;
// Nominal gap left between the front plate and rear saddle when the bolts are
// snug on a standard 1.25-1.33 lb/ft T-post.
clamp_gap       = 7.0;   // 6-8 mm recommended

/* [T-Post Dimensions (mm)] */
tpost_face_w    = 37.0;
tpost_stem_d    = 35.0;
tpost_web_t     = 4.8;

/* [Clamp Hardware] */
clamp_bolt_d    = 5.5;   // 5.5 = M5, 6.6 = M6, 6.8 = 1/4"-20

/* [Wyze Cam v3 Shelf] */
shelf_size      = 52.0;  // matches the ~52 mm camera body
shelf_t         = 5.0;
pocket_d        = 41.0;  // 40 mm steel disc + clearance
pocket_depth    = 1.5;
camera_bolt_d   = 6.8;   // 1/4"-20 clearance
gusset_t        = 4.0;
cable_slot_w    = 8.0;
cable_slot_h    = 4.0;

$fn = 40;

include <weatherproof_dims.scad>
include <tpost_clamp_common.scad>

echo(str("tpost_wyze_v3 tpost_clearance=", tpost_clearance,
         " clamp_gap=", clamp_gap,
         " plate=", front_plate_w, "x", clamp_plate_h,
         " shelf=", shelf_size));

module wyze_back_plate(plate_w, plate_h) {
    // Vertical rounded plate: X = width, Z = height, Y = thickness.
    hull() {
        for (x = [4.0, plate_w - 4.0], z = [4.0, plate_h - 4.0])
            translate([x, shelf_size, z])
                rotate([-90, 0, 0])
                    cylinder(r = 4.0, h = front_plate_t);
    }
}

module wyze_v3_front() {
    plate_w = front_plate_w;
    plate_h = clamp_plate_h;
    shelf_x = (plate_w - shelf_size) / 2;
    groove_top = plate_h / 2 + 6.0;

    difference() {
        union() {
            // Camera shelf, open on all sides so the lens FOV stays clear
            translate([shelf_x, 0, 0])
                cube([shelf_size, shelf_size, shelf_t]);

            wyze_back_plate(plate_w, plate_h);

            // Gussets from shelf up the back plate
            hull() {
                translate([shelf_x, shelf_size - 12.0, 0])
                    cube([gusset_t, 12.0, shelf_t]);
                translate([shelf_x, shelf_size - 0.2, 0])
                    cube([gusset_t, 0.2, 22.0]);
            }
            hull() {
                translate([shelf_x + shelf_size - gusset_t, shelf_size - 12.0, 0])
                    cube([gusset_t, 12.0, shelf_t]);
                translate([shelf_x + shelf_size - gusset_t, shelf_size - 0.2, 0])
                    cube([gusset_t, 0.2, 22.0]);
            }
        }

        // Stud groove / hook on the T-post face of the back plate
        translate([plate_w / 2 - stud_clear_w / 2,
                   shelf_size + front_plate_t - stud_clear_d,
                   -0.2])
            cube([stud_clear_w, stud_clear_d + 0.2, groove_top + 0.2]);

        // Clamp bolt holes through the back plate
        for (bx = [clamp_bolt_x1, clamp_bolt_x2]) {
            translate([plate_w / 2 + bx, shelf_size - 1, plate_h / 2])
                rotate([-90, 0, 0])
                    cylinder(d = clamp_bolt_d, h = front_plate_t + 2);
        }

        // Zip-tie / hose-clamp slots through the back plate
        for (side = [0, 1]) {
            sx = (side == 0) ? 3.2 : plate_w - 7.2;
            translate([sx, shelf_size - 1, plate_h * 0.18])
                cube([4.0, front_plate_t + 2, 8.0]);
            translate([sx, shelf_size - 1, plate_h * 0.82 - 8.0])
                cube([4.0, front_plate_t + 2, 8.0]);
        }

        // Recessed pocket for the magnetic base or included steel disc
        translate([plate_w / 2, shelf_size / 2, shelf_t - pocket_depth])
            cylinder(d = pocket_d, h = pocket_depth + 0.2);

        // 1/4"-20 clearance through the shelf
        translate([plate_w / 2, shelf_size / 2, -1])
            cylinder(d = camera_bolt_d, h = shelf_t + 2);

        // USB pigtail routing slot on the side of the shelf
        translate([shelf_x + shelf_size - cable_slot_h,
                   shelf_size / 2 - cable_slot_w / 2,
                   shelf_t - cable_slot_h])
            cube([cable_slot_h + 0.2, cable_slot_w, cable_slot_h + 0.2]);
    }
}

if (part == "front") {
    wyze_v3_front();
} else if (part == "clamp") {
    tpost_rear_clamp();
} else if (part == "assembly") {
    wyze_v3_front();
    translate([0, shelf_size + front_plate_t + clamp_gap + channel_d + clamp_gap + clamp_saddle_t, clamp_plate_h])
        rotate([90, 0, 0])
            tpost_rear_clamp();
} else {
    wyze_v3_front();
    translate([front_plate_w + 12, 0, 0])
        tpost_rear_clamp();
}
