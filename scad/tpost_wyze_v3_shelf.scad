// =============================================================================
// Wyze Cam v3 shelf for the T-post collar
// =============================================================================
// Horizontal shelf about 52 x 52 mm with a recessed pocket for the magnetic
// base or 40 mm steel disc, a 1/4"-20 hole, a rear tab that bolts to the
// collar lug, and a side slot for the USB power pigtail. No visor, so the
// camera FOV stays clear.
// Print shelf flat on the bed, pocket facing up.
// =============================================================================

shelf_size      = 52.0;
shelf_t         = 5.0;
pocket_d        = 41.0;
pocket_depth    = 1.5;
camera_bolt_d   = 6.8;
tab_w           = 34.0;
tab_h           = 22.0;
tab_t           = 6.0;
gusset_t        = 4.0;
cable_slot_w    = 8.0;
cable_slot_h    = 4.0;

$fn = 48;

echo(str("tpost_wyze_v3_shelf shelf=", shelf_size));

module tpost_wyze_v3_shelf() {
    difference() {
        union() {
            translate([-shelf_size / 2, 0, 0])
                cube([shelf_size, shelf_size, shelf_t]);

            // Rear tab that bolts to the collar lug
            translate([-tab_w / 2, shelf_size - 0.2, 0])
                cube([tab_w, tab_t, tab_h]);

            // Gussets
            hull() {
                translate([-shelf_size / 2, shelf_size - 12.0, 0])
                    cube([gusset_t, 12.0, shelf_t]);
                translate([-shelf_size / 2, shelf_size - 0.2, 0])
                    cube([gusset_t, 0.2, 18.0]);
            }
            hull() {
                translate([shelf_size / 2 - gusset_t, shelf_size - 12.0, 0])
                    cube([gusset_t, 12.0, shelf_t]);
                translate([shelf_size / 2 - gusset_t, shelf_size - 0.2, 0])
                    cube([gusset_t, 0.2, 18.0]);
            }
        }

        translate([0, shelf_size / 2, shelf_t - pocket_depth])
            cylinder(d = pocket_d, h = pocket_depth + 0.2);

        translate([0, shelf_size / 2, -1])
            cylinder(d = camera_bolt_d, h = shelf_t + 2);

        // 1/4"-20 through the rear tab, matching the collar lug
        translate([0, shelf_size - 1, tab_h / 2])
            rotate([-90, 0, 0])
                cylinder(d = camera_bolt_d, h = tab_t + 2);

        translate([shelf_size / 2 - cable_slot_h, shelf_size / 2 - cable_slot_w / 2, shelf_t - cable_slot_h])
            cube([cable_slot_h + 0.2, cable_slot_w, cable_slot_h + 0.2]);
    }
}

tpost_wyze_v3_shelf();
