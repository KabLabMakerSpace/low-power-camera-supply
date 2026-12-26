// =============================================================================
// Shared wrap-around T-post collar geometry.
// Inspired by compact slide-over T-post collars: rounded outer ring, T-shaped
// interior cutout, stud channel, and a lock-pin slot that holds the collar
// under a T-post nub.
// Include AFTER the parent file assigns T-post dimensions and tpost_clearance.
// =============================================================================

collar_wall     = 7.0;   // Plastic around the T-post cutout
collar_h        = 22.0;  // Collar height; sits between typical 57 mm stud spacing
stud_clear_w    = 12.0;  // Stud channel width
stud_clear_d    = 5.5;   // Stud channel depth (studs protrude ~3-4 mm)
lead_in_h       = 6.0;   // Flared entry at the bottom of the slide-over cutout
lead_in_extra   = 3.0;   // Extra opening at the flare
tpost_face_t    = 5.0;   // Nominal T-post face thickness
lug_t           = 10.0;  // Front mounting lug thickness
lug_w           = 34.0;  // Front mounting lug width
pin_slot_w      = 8.4;   // Locking-pin slot width
pin_slot_h      = 4.4;   // Locking-pin slot height
pin_w           = 8.0;
pin_h           = 4.0;
pin_head        = 12.0;

face_open_w     = tpost_face_w + 2 * tpost_clearance;
face_open_t     = tpost_face_t + tpost_clearance;
web_open_w      = tpost_web_t + 2 * tpost_clearance;
stem_open_d     = tpost_stem_d + 2 * tpost_clearance;
stud_open_d     = stud_clear_d + tpost_clearance;

// Compact rounded envelope around the T-post, not a large circumscribed disk.
tpost_x_half    = face_open_w / 2;
tpost_y_front   = face_open_t + stud_open_d;
tpost_y_back    = -(stem_open_d - face_open_t);
collar_corner_r = 8.0;
collar_x0       = -(tpost_x_half + collar_wall);
collar_x1       =  (tpost_x_half + collar_wall);
collar_y0       = tpost_y_back - collar_wall;
collar_y1       = tpost_y_front + collar_wall;
collar_span_x   = collar_x1 - collar_x0;
collar_span_y   = collar_y1 - collar_y0;
collar_od       = max(collar_span_x, collar_span_y);
lug_y           = collar_y1 - 2.0;

module tpost_t_2d(extra = 0, stud = true) {
    face_w = face_open_w + 2 * extra;
    face_t = face_open_t + extra;
    web_w  = web_open_w + 2 * extra;
    stem_d = stem_open_d + 2 * extra;
    stud_d = stud_open_d + extra;
    union() {
        translate([-face_w / 2, 0])
            square([face_w, face_t]);
        translate([-web_w / 2, -(stem_d - face_t)])
            square([web_w, stem_d - face_t + 0.05]);
        if (stud) {
            // Start at the real T-post face so protruding nubs ride in the channel
            // even after the face opening is enlarged by tpost_clearance.
            translate([-stud_clear_w / 2, tpost_face_t - 0.05])
                square([stud_clear_w, (face_t - tpost_face_t) + stud_d + 0.05]);
        }
    }
}

module tpost_t_cutout(h, extra = 0, stud = true) {
    linear_extrude(height = h)
        tpost_t_2d(extra, stud);
}

// Rounded collar with T-cutout, stud channel, pin slot, and lead-in flare.
// Print with the collar axis vertical and the flared entry on the bed.
// Slide the collar to height, then push the lock pin through the slot under a stud.
module tpost_collar() {
    difference() {
        hull() {
            for (x = [collar_x0 + collar_corner_r, collar_x1 - collar_corner_r],
                 y = [collar_y0 + collar_corner_r, collar_y1 - collar_corner_r])
                translate([x, y, 0])
                    cylinder(r = collar_corner_r, h = collar_h);
        }

        // Full T-hole plus stud channel so the collar can pass nubs and a
        // mushroomed post top.
        translate([0, 0, -0.1])
            tpost_t_cutout(collar_h + 0.2, 0, true);

        // Flared lead-in at the bed / entry end for mushroomed post tops.
        hull() {
            translate([0, 0, -0.1])
                linear_extrude(height = 0.2)
                    tpost_t_2d(lead_in_extra, true);
            translate([0, 0, lead_in_h])
                linear_extrude(height = 0.2)
                    tpost_t_2d(0, true);
        }

        // Locking-pin slot across the stud channel.
        translate([collar_x0 - 1,
                   tpost_face_t + stud_clear_d / 2 - pin_slot_w / 2,
                   3.0])
            cube([collar_span_x + 2, pin_slot_w, pin_slot_h]);
    }
}

module tpost_front_lug(lug_h) {
    // Lug sits on the T-post face side, overlapping the collar so the joint is solid.
    translate([-lug_w / 2, lug_y, 0])
        cube([lug_w, lug_t, lug_h]);
    hull() {
        translate([-lug_w / 2 + 2.0, collar_y1 - 8.0, 0])
            cube([lug_w - 4.0, 8.0, min(collar_h, lug_h)]);
        translate([-lug_w / 2, lug_y, 0])
            cube([lug_w, 2.0, min(collar_h, lug_h)]);
    }
}

module tpost_lock_pin(extra_l = 0) {
    pin_l = collar_span_x + 10.0 + extra_l;
    union() {
        cube([pin_l, pin_w, pin_h]);
        translate([0, -(pin_head - pin_w) / 2, 0])
            cube([3.2, pin_head, pin_h + 2.0]);
    }
}

module tpost_collar_with_lug(lug_h) {
    union() {
        tpost_collar();
        tpost_front_lug(lug_h);
    }
}
