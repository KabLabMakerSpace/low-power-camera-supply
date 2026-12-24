// =============================================================================
// Shared US studded T-post clamp geometry.
// Include AFTER the parent file assigns T-post, tpost_clearance, clamp_gap,
// and clamp-bolt customizer values.
// Both tpost_mount.scad and tpost_wyze_v3_mount.scad use this rear saddle and
// the same two-bolt spacing so the hardware is interchangeable.
// =============================================================================

clamp_wall          = 6.0;   // plastic beside the T-post channel
front_plate_t       = 10.0;  // front plate / back-plate thickness
clamp_saddle_t      = 10.0;  // rear saddle plate thickness
stud_clear_w        = 12.0;  // relief width for T-post studs
stud_clear_d        = 5.5;   // relief depth (studs protrude ~3-4 mm)
stud_hook_h         = 4.0;   // bearing lip that sits on top of a stud
lead_in_h           = 6.0;   // flared lead-in length at each end of the channel
lead_in_extra       = 3.0;   // extra opening at the flare compared with the channel

// Full T-post cross-section, oversized so the open clamp can slide over a
// mushroomed, painted, or slightly bent top, then cinch down on the shaft.
face_open_w   = tpost_face_w + 2 * tpost_clearance;
channel_w     = face_open_w;
channel_d     = tpost_stem_d + tpost_clearance;
channel_w_flare = channel_w + 2 * lead_in_extra;
channel_d_flare = channel_d + lead_in_extra;

// Bolt centers sit outside the channel walls.
clamp_bolt_span = channel_w + 2 * clamp_wall + clamp_bolt_d + 8.0;
clamp_bolt_x1   = -clamp_bolt_span / 2;
clamp_bolt_x2   =  clamp_bolt_span / 2;

front_plate_w = clamp_bolt_span + clamp_bolt_d + 2 * clamp_wall;

// Shared front/rear plate height. Tall enough for the enclosure ear span and
// two zip-tie slots, and identical on both mounts so the rear saddle fits.
clamp_plate_h = max(80.0, mount_hole_span + 28.0);

module tpost_rounded_plate(w, h, t, r) {
    hull() {
        for (x = [r, w - r], y = [r, h - r])
            translate([x, y, 0])
                cylinder(r = r, h = t);
    }
}

// Rear saddle: wide U-channel that clears the whole T-post cross-section,
// two bolt ears, and zip-tie slots. Print with the flat back on the bed.
module tpost_rear_clamp() {
    saddle_w = front_plate_w;
    plate_h  = clamp_plate_h;
    wall_h   = channel_d + clamp_gap;

    difference() {
        union() {
            tpost_rounded_plate(saddle_w, plate_h, clamp_saddle_t, 4.0);

            // Channel walls. Height includes clamp_gap so that, when the bolts
            // are snug on a standard post, ~6-8 mm of shank stays open between
            // the front plate and this saddle.
            translate([(saddle_w - channel_w) / 2 - clamp_wall, 0, clamp_saddle_t - 0.2])
                cube([channel_w + 2 * clamp_wall, plate_h, wall_h + 0.2]);
        }

        // Through-channel sized for the T-post face and stem
        translate([(saddle_w - channel_w) / 2, -1, clamp_saddle_t - 0.1])
            cube([channel_w, plate_h + 2, wall_h + 1.2]);

        // Chamfered / flared lead-in at both ends so a mushroomed top can enter
        hull() {
            translate([(saddle_w - channel_w) / 2, -0.2, clamp_saddle_t - 0.1])
                cube([channel_w, lead_in_h, wall_h + 1.2]);
            translate([(saddle_w - channel_w_flare) / 2, -0.2, clamp_saddle_t + wall_h - channel_d_flare])
                cube([channel_w_flare, 0.5, channel_d_flare + 1.2]);
        }
        hull() {
            translate([(saddle_w - channel_w) / 2, plate_h - lead_in_h, clamp_saddle_t - 0.1])
                cube([channel_w, lead_in_h + 0.2, wall_h + 1.2]);
            translate([(saddle_w - channel_w_flare) / 2, plate_h - 0.3, clamp_saddle_t + wall_h - channel_d_flare])
                cube([channel_w_flare, 0.5, channel_d_flare + 1.2]);
        }

        for (bx = [clamp_bolt_x1, clamp_bolt_x2]) {
            translate([saddle_w / 2 + bx, plate_h / 2, -1])
                cylinder(d = clamp_bolt_d, h = clamp_saddle_t + wall_h + 2);
        }

        for (side = [0, 1]) {
            sx = (side == 0) ? 3.2 : saddle_w - 7.2;
            translate([sx, plate_h * 0.18, -1])
                cube([4.0, 8.0, clamp_saddle_t + 2]);
            translate([sx, plate_h * 0.82 - 8.0, -1])
                cube([4.0, 8.0, clamp_saddle_t + 2]);
        }
    }
}

// Front-plate T-post face features. Print with the T-post side up (+Z).
// A vertical stud groove lets the plate sit flat on the face; the groove
// stops at a hook that bears on a stud so the mount cannot slide down.
module tpost_stud_features_cut(plate_w, plate_h) {
    groove_top = plate_h / 2 + 6.0;
    translate([plate_w / 2 - stud_clear_w / 2, -0.2, front_plate_t - stud_clear_d])
        cube([stud_clear_w, groove_top + 0.2, stud_clear_d + 0.2]);
}

module tpost_front_clamp_holes(plate_w, plate_h) {
    for (bx = [clamp_bolt_x1, clamp_bolt_x2]) {
        translate([plate_w / 2 + bx, plate_h / 2, -1])
            cylinder(d = clamp_bolt_d, h = front_plate_t + 2);
    }
}

module tpost_front_zip_slots(plate_w, plate_h) {
    for (side = [0, 1]) {
        sx = (side == 0) ? 3.2 : plate_w - 7.2;
        translate([sx, plate_h * 0.18, -1])
            cube([4.0, 8.0, front_plate_t + 2]);
        translate([sx, plate_h * 0.82 - 8.0, -1])
            cube([4.0, 8.0, front_plate_t + 2]);
    }
}
