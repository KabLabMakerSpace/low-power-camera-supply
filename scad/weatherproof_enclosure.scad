// =============================================================================
// Weatherproof 3D-Printed Enclosure: USB-C Fast-Charge Module -> Low-Voltage Line
// =============================================================================
// Assembly / exploded preview of the outdoor sealed box.
// Print from the standalone part files so each piece can be opened and exported
// directly:
//   weatherproof_base.scad    floor on the bed
//   weatherproof_lid.scad     roof on the bed, drip skirt pointing up
//   weatherproof_gasket.scad  gasket flat on the bed
//
// Print in PETG or ASA (4+ perimeters, 0.2 mm layers) for outdoor durability.
// Includes:
//   - Sealed walls (no vents) + overhanging drip-edge lid
//   - Perimeter gasket groove (2 mm silicone O-ring cord OR printable TPU gasket)
//   - External M3 bolt flanges (screws sit OUTSIDE the gasket seal)
//   - PG7 cable gland hole for the low-voltage line
//   - Two weatherproof USB-C entry modes:
//       "internal_gland" (recommended): USB-C plug connects INSIDE the dry box;
//           cable exits through a PG9 gland or split grommet.
//       "shrouded_port": USB-C port flush to wall under a downward rain hood.
//
// Default module_preset is "pd65w_standard" (32 x 20 mm PD65W step-down board).
// That preset leaves 16 mm above the PCB and 26 mm past the input edge so a
// 5.08 mm 2-pin screw-terminal block (~10-13 mm tall, ~8-10 mm deep) can be
// soldered onto the board pads with room for screw heads, wire bend, and the
// internal PG7 locknut. Terminal-end retainers stay flush with the PCB top
// and sit only at the corners so they do not collide with the terminal block.
// =============================================================================

/* [Preview] */
// "exploded" lays the three printable parts out for inspection.
// "assembly" seats the lid on the base with the gasket in the groove.
preview = "exploded"; // [exploded, assembly]

include <weatherproof_params.scad>
include <weatherproof_lib.scad>

if (preview == "assembly") {
    weatherproof_base();
    color("orange", 0.9)
        translate([0, 0, outer_h - gasket_groove_d])
            printable_gasket();
    color("steelblue", 0.8)
        weatherproof_lid_assembled();
} else {
    weatherproof_base();
    translate([0, outer_w + flange_w + 14, 0])
        weatherproof_lid();
    translate([outer_l + 14, 0, 0])
        printable_gasket();
}
