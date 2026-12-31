// =============================================================================
// Snap-in cable grommet for a 3/8" hole drilled through the side wall of
// 1/2" EMT conduit.
//
// - The flange underside is saddled to the conduit's outside curve, so it sits
//   flat on the tube instead of rocking on two points.
// - The barrel is split into snap fingers. Their barbs catch on the inside of
//   the thin conduit wall, and the barb shoulder follows the inner curve so the
//   grommet is held tight all the way round the hole.
// - A smooth, chamfered throat in the flange carries the camera cable, so the
//   jacket never touches the drilled steel edge.
//
// Print orientation: the exported STL is already flipped. The flat top of the
// flange goes on the bed and the fingers point up. No supports.
//
// Model coordinates (before the print flip): the conduit runs along X with its
// top at z = 0, and the drilled hole points along +Z.
// =============================================================================

// ---- Conduit and hole -------------------------------------------------------
emt_od        = 17.93;   // 1/2" EMT outside diameter (0.706 in., UL 797 / ANSI C80.3)
emt_wall      = 1.07;    // 1/2" EMT wall (0.042 in.)
hole_d        = 9.525;   // Drilled hole, 3/8 in.

// ---- Cable ------------------------------------------------------------------
cable_d         = 4.0;   // Cable jacket diameter (stock Wyze v3 lead is about 3.5 mm)
cable_clearance = 0.30;  // Radial slip between the jacket and the throat
throat_chamfer  = 0.5;   // Rounds off the cable entry at the top of the throat

// ---- Flange -----------------------------------------------------------------
flange_d       = 15.0;   // Outer diameter, seen from above
flange_t       = 3.0;    // Thickness above the top line of the conduit
flange_chamfer = 0.8;    // Chamfer on the flat top edge (on the bed when printing)
saddle_clearance = 0.10; // Gap between the saddle and the conduit's outside

// ---- Barrel and snap fingers ------------------------------------------------
barrel_clearance = 0.14; // Radial gap between the barrel and the drilled hole
barb_depth    = 0.60;    // How far each barb stands proud of the barrel
barb_land     = 0.60;    // Straight part of the barb below the shoulder
barb_lead     = 2.40;    // Tapered lead-in below the land
tip_relief    = 0.25;    // Tip radius is this much under the barrel radius
grip_clearance = 0.15;   // Shoulder sits this far inside the inner wall
finger_count  = 4;
slit_w        = 1.00;    // Slit between fingers
finger_bore_d = 6.4;     // Bore inside the fingers, leaves room for them to flex in
slit_top_z    = 1.0;     // Slits run up into the flange to this height (stress relief)

// TPU option: one thin slit through the flange so a cable with plugs already
// on both ends can be pressed in from the side. Leave false for PETG / ASA.
cable_slit    = false;
cable_slit_w  = 0.6;

// ---- Output -----------------------------------------------------------------
print_orientation = true; // false shows the grommet in place on the conduit
show_conduit      = false; // Preview only: draws a short length of EMT

lead_steps = 12;          // Steps that make up the curved lead-in
$fn = 96;

// ---- Derived ----------------------------------------------------------------
emt_r     = emt_od / 2;
emt_ri    = emt_r - emt_wall;
barrel_r  = hole_d / 2 - barrel_clearance;
barb_r    = barrel_r + barb_depth;
tip_r     = barrel_r - tip_relief;
throat_d  = cable_d + 2 * cable_clearance;
grip_r    = emt_ri - grip_clearance;            // Pipe radius of the barb shoulder
finger_in = barb_land + barb_lead;              // Finger length below the shoulder
flange_top_z = saddle_clearance + flange_t;
emt_cz    = -emt_r;                             // Conduit axis height

// Inner wall height at the hole edge across the tube (worst case for grip).
side_inner_z = sqrt(emt_ri * emt_ri - (hole_d / 2) * (hole_d / 2)) - emt_r;

echo(str("emt_snap_grommet: barrel OD ", 2 * barrel_r,
         " mm, barb OD ", 2 * barb_r,
         " mm, throat ", throat_d,
         " mm, grip from ", -emt_wall, " to ", side_inner_z, " mm"));

assert(barb_r > hole_d / 2, "Barbs must stand proud of the drilled hole");
assert(tip_r < hole_d / 2, "Finger tips must start inside the hole");
assert(finger_bore_d / 2 + (barb_r - hole_d / 2) < barrel_r,
       "Fingers need a wall after flexing in");
assert(finger_bore_d > throat_d + 2 * (barb_r - hole_d / 2),
       "Finger bore must leave room to flex past the cable");
assert(flange_d > hole_d + 3, "Flange must cover the drilled edge");

// A cylinder along X that matches the conduit's axis.
module pipe_cyl(r, len = 60) {
    translate([0, 0, emt_cz])
        rotate([0, 90, 0])
            cylinder(r = r, h = len, center = true, $fn = 192);
}

// The part of a vertical cylinder of radius rz that lies between two
// conduit-axis radii (r_out > r_in).
module pipe_shell_piece(rz, r_out, r_in) {
    intersection() {
        // Upper half of the tube only.
        translate([0, 0, emt_cz]) cylinder(r = rz, h = emt_r + 2);
        difference() {
            pipe_cyl(r_out);
            pipe_cyl(r_in);
        }
    }
}

module flange() {
    // Flat-topped puck with a chamfered top edge, saddled underneath.
    difference() {
        union() {
            translate([0, 0, emt_cz])
                cylinder(d = flange_d, h = flange_top_z - flange_chamfer - emt_cz);
            translate([0, 0, flange_top_z - flange_chamfer])
                cylinder(d1 = flange_d, d2 = flange_d - 2 * flange_chamfer, h = flange_chamfer);
        }
        pipe_cyl(emt_r + saddle_clearance);
    }
}

// Neck: fills the drilled hole from the flange down to the inner wall.
module neck() {
    intersection() {
        translate([0, 0, emt_cz]) cylinder(r = barrel_r, h = flange_top_z - emt_cz);
        difference() {
            translate([0, 0, emt_cz - emt_r]) cylinder(r = flange_d, h = 3 * emt_r);
            pipe_cyl(grip_r);
        }
    }
}

// Barbs and lead-in. Every step is measured from the inner wall along the
// conduit's radius, so the shoulder and taper follow the tube's curve.
module fingers_solid() {
    pipe_shell_piece(barb_r, grip_r + 0.01, grip_r - barb_land);
    for (i = [0 : lead_steps - 1]) {
        s0 = barb_land + barb_lead * i / lead_steps;
        s1 = barb_land + barb_lead * (i + 1) / lead_steps;
        rz = barb_r - (barb_r - tip_r) * (i + 0.5) / lead_steps;
        pipe_shell_piece(rz, grip_r - s0 + 0.01, grip_r - s1);
    }
}

module bore() {
    // Throat in the flange, chamfered top and bottom.
    cone_h = (finger_bore_d - throat_d) / 2;
    translate([0, 0, slit_top_z]) {
        cylinder(d1 = finger_bore_d, d2 = throat_d, h = cone_h);
        cylinder(d = throat_d, h = flange_top_z - slit_top_z + 1);
    }
    translate([0, 0, flange_top_z - throat_chamfer])
        cylinder(d1 = throat_d, d2 = throat_d + 2 * throat_chamfer, h = throat_chamfer + 0.001);
    // Relief bore through the fingers.
    translate([0, 0, emt_cz - emt_r])
        cylinder(d = finger_bore_d, h = slit_top_z - emt_cz + emt_r + 0.01);
}

module slits() {
    for (i = [0 : finger_count - 1])
        rotate([0, 0, 45 + i * 360 / finger_count]) {
            // Only as wide as the fingers, so the saddle is not notched.
            translate([0, -slit_w / 2, emt_cz - emt_r])
                cube([barb_r + 0.2, slit_w, slit_top_z - emt_cz + emt_r]);
            // Round the slit end so it does not start a crack.
            translate([0, 0, slit_top_z])
                rotate([0, 90, 0])
                    cylinder(d = slit_w, h = barb_r + 0.2, $fn = 24);
        }
    if (cable_slit)
        rotate([0, 0, 45])
            translate([0, -cable_slit_w / 2, emt_cz - emt_r])
                cube([flange_d, cable_slit_w, flange_top_z - emt_cz + emt_r + 1]);
}

module grommet() {
    difference() {
        union() {
            flange();
            neck();
            fingers_solid();
        }
        bore();
        slits();
    }
}

module conduit_preview() {
    color("silver", 0.35)
        difference() {
            pipe_cyl(emt_r, 50);
            pipe_cyl(emt_ri, 52);
            translate([0, 0, -10]) cylinder(d = hole_d, h = 20);
        }
}

// Fit-check files set _fit to skip the default output below.
if (!is_undef(_fit)) {
} else if (print_orientation) {
    // Flip so the flat flange top is on the bed.
    translate([0, 0, flange_top_z])
        rotate([180, 0, 0])
            grommet();
} else {
    grommet();
    if (show_conduit) conduit_preview();
}
