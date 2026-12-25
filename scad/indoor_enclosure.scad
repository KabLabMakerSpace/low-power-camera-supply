// =============================================================================
// Parametric 3D-Printed Enclosure: USB-C Fast-Charge Module -> Low-Voltage Line
// =============================================================================
// Indoor / vented variant with a top-loading wire U-slot and zip-tie strain
// relief. Use weatherproof_enclosure.scad for outdoor camera installs.
//
// Default module_preset is "pd65w_standard". Named presets ignore the custom
// caliper fields. Measure a different board and choose "custom" if needed.
// =============================================================================

/* [Output Selection] */
// "both" = base + lid side-by-side for printing; "base", "lid", or "assembly"
part = "both"; // [both, base, lid, assembly]

/* [Module Preset] */
module_preset = "pd65w_standard"; // [pd65w_standard, pd65w_dc, sw3518_100w, custom]

/* [Custom Module Dimensions (mm)] */
// Used only when module_preset == "custom".
board_len       = 32.0;  // PCB length (USB-C end to screw-terminal end)
board_wid       = 20.0;  // PCB width
component_h     = 16.0;  // Tallest component above PCB (include screw terminal)
terminal_space  = 26.0;  // Extra internal length past screw terminals for wire bend

/* [Board Fit (mm)] */
board_thick     = 1.6;   // PCB thickness
pcb_clearance   = 0.6;   // Fit clearance around PCB edges
standoff_h      = 3.0;   // Height under PCB for solder joints & airflow

/* [USB-C Cutout (X = 0 end)] */
usbc_w          = 12.5;  // Cutout width (wider than 9 mm port to clear cable overmold)
usbc_h          = 7.5;   // Cutout height (taller than 3.2 mm port to clear cable overmold)
usbc_z_from_pcb = 2.0;   // Center of USB-C port above top surface of PCB
usbc_y_offset   = 0.0;   // Lateral offset from board centerline (+Y or -Y)

/* [Low-Voltage Wire Exit (Opposite end)] */
wire_dia        = 6.5;   // Outer diameter of jacketed 2-conductor cable (or pair of wires)
wire_slot_mode  = true;  // true = open U-slot from top so wired cable drops in; false = round hole
zip_tie_w       = 4.0;   // Width of zip-tie channel for internal strain relief
zip_tie_h       = 2.0;   // Thickness of zip-tie channel

/* [Box & Lid Structure (mm)] */
wall            = 2.4;   // Outer wall thickness
floor_t         = 2.4;   // Floor thickness
lid_t           = 2.4;   // Lid thickness
lid_lip_h       = 3.0;   // Inner alignment lip height on lid
lid_tol         = 0.30;  // Clearance between lid lip and inner wall
corner_r        = 3.0;   // Outer corner fillet radius

/* [Fasteners, Vents & Mounting] */
use_screws      = true;  // Corner M3 screws to secure lid
screw_hole_d    = 2.8;   // Tap/self-thread hole in base bosses (M3)
screw_clear_d   = 3.4;   // Clearance hole in lid (M3)
screw_head_d    = 6.0;   // Countersink / socket head recess diameter
boss_d          = 6.4;   // Corner boss outer diameter
add_vents       = true;  // Ventilation slots in lid & sides for buck converter heat
mounting_ears   = true;  // Side mounting tabs with M4 screw holes
mount_hole_d    = 4.2;   // Mounting tab hole diameter

$fn = 36;

// =============================================================================
// Preset Resolution
// =============================================================================
mod_len = (module_preset == "pd65w_dc")     ? 44.0 :
          (module_preset == "sw3518_100w")  ? 57.0 :
          (module_preset == "custom")       ? board_len :
                                              32.0;

mod_wid = (module_preset == "sw3518_100w")  ? 22.0 :
          (module_preset == "custom")       ? board_wid :
                                              20.0;

mod_h   = (module_preset == "pd65w_dc")     ? 10.0 :
          (module_preset == "sw3518_100w")  ? 14.0 :
          (module_preset == "custom")       ? component_h :
                                              16.0;

mod_term_space = (module_preset == "custom") ? terminal_space :
                 (module_preset == "pd65w_standard") ? 26.0 :
                                                       24.0;

echo(str("module_preset=", module_preset,
         " board=", mod_len, "x", mod_wid, "x", mod_h,
         " terminal_space=", mod_term_space));

// =============================================================================
// Derived Dimensions
// =============================================================================
inner_l = mod_len + 2 * pcb_clearance + mod_term_space;
inner_w = mod_wid + 2 * pcb_clearance + (use_screws ? 2 * boss_d : 0);
inner_h = standoff_h + board_thick + mod_h + 3.0; // extra top headroom for screw heads

outer_l = inner_l + 2 * wall;
outer_w = inner_w + 2 * wall;
outer_h = floor_t + inner_h;

// Board origin inside cavity (centered in Y, pushed to USB-C wall in X)
pcb_x0 = wall + pcb_clearance;
pcb_y0 = (outer_w - mod_wid) / 2;
pcb_z0 = floor_t + standoff_h;

boss_inset = wall + boss_d / 2 - 0.4;
boss_positions = [
    [boss_inset,           boss_inset],
    [outer_l - boss_inset, boss_inset],
    [boss_inset,           outer_w - boss_inset],
    [outer_l - boss_inset, outer_w - boss_inset]
];

// =============================================================================
// Helpers
// =============================================================================
module rounded_rect(l, w, r) {
    hull() {
        for (x = [r, l - r], y = [r, w - r])
            translate([x, y]) circle(r = r);
    }
}

module rounded_box(l, w, h, r) {
    linear_extrude(height = h) rounded_rect(l, w, r);
}

// =============================================================================
// Base Enclosure
// =============================================================================
module enclosure_base() {
    difference() {
        union() {
            // Main outer shell
            rounded_box(outer_l, outer_w, outer_h, corner_r);

            // Optional external mounting ears
            if (mounting_ears) {
                ear_w = 10.0;
                ear_l = 12.0;
                for (side = [-1, 1]) {
                    ey = (side < 0) ? -ear_w + corner_r : outer_w - corner_r;
                    translate([outer_l / 2 - ear_l / 2, ey, 0])
                        rounded_box(ear_l, ear_w, floor_t + 1.2, 2.5);
                }
            }
        }

        // Main inner cavity
        translate([wall, wall, floor_t])
            rounded_box(inner_l, inner_w, inner_h + 1, max(0.8, corner_r - wall * 0.6));

        // USB-C port cutout on X = 0 wall
        usbc_yc = outer_w / 2 + usbc_y_offset;
        usbc_zc = pcb_z0 + board_thick + usbc_z_from_pcb;
        translate([-1, usbc_yc, usbc_zc])
            rotate([0, 90, 0])
                linear_extrude(height = wall + 2)
                    hull() {
                        translate([0, -usbc_w / 2 + usbc_h / 2]) circle(d = usbc_h);
                        translate([0,  usbc_w / 2 - usbc_h / 2]) circle(d = usbc_h);
                    }

        // Low-voltage cable exit on X = outer_l wall
        wire_zc = floor_t + max(wire_dia / 2 + 2.0, inner_h * 0.45);
        translate([outer_l - wall - 1, outer_w / 2, wire_zc])
            rotate([0, 90, 0])
                cylinder(d = wire_dia, h = wall + 2);
        if (wire_slot_mode) {
            // Open U-slot up to top rim so pre-terminated wires drop straight in
            translate([outer_l - wall - 1, outer_w / 2 - wire_dia / 2, wire_zc])
                cube([wall + 2, wire_dia, outer_h - wire_zc + 1]);
        }

        // Side ventilation slots
        if (add_vents) {
            slot_count = max(3, floor((mod_len - 8) / 5.0));
            for (i = [0 : slot_count - 1]) {
                sx = pcb_x0 + 5 + i * 5.0;
                for (sy = [-1, outer_w - wall - 1]) {
                    translate([sx, sy, floor_t + standoff_h + 3.0])
                        cube([2.2, wall + 2, max(4.0, inner_h - standoff_h - lid_lip_h - 5.0)]);
                }
            }
        }

        // Mounting ear screw holes
        if (mounting_ears) {
            for (side = [-1, 1]) {
                hy = (side < 0) ? -5.0 + corner_r / 2 : outer_w + 5.0 - corner_r / 2;
                translate([outer_l / 2, hy, -1])
                    cylinder(d = mount_hole_d, h = floor_t + 3);
            }
        }
    }

    // Internal PCB support rails & end stop
    rail_w = 2.5;
    for (ry = [pcb_y0, pcb_y0 + mod_wid - rail_w]) {
        translate([pcb_x0, ry, floor_t])
            cube([mod_len, rail_w, standoff_h]);
    }
    // Side alignment walls to cradle the PCB horizontally
    guide_h = standoff_h + board_thick + 1.5;
    for (gy = [pcb_y0 - 1.6 - pcb_clearance / 2, pcb_y0 + mod_wid + pcb_clearance / 2]) {
        translate([pcb_x0 + 4, gy, floor_t])
            cube([max(4.0, mod_len - 10), 1.6, guide_h]);
    }
    // Terminal-end retainers: corner-only and flush with the PCB top so a
    // mounted screw-terminal block can overhang the pad edge.
    term_stop_h = standoff_h + board_thick;
    term_stop_w = 3.0;
    stop_x = pcb_x0 + mod_len + pcb_clearance;
    for (sy = [pcb_y0, pcb_y0 + mod_wid - term_stop_w]) {
        translate([stop_x, sy, floor_t])
            cube([1.6, term_stop_w, term_stop_h]);
    }

    // Internal zip-tie strain-relief bridge near wire exit.
    // Keep it short so it stays below a 10-13 mm screw-terminal block.
    bridge_x = outer_l - wall - 9.0;
    difference() {
        translate([bridge_x, outer_w / 2 - 7.0, floor_t])
            cube([6.0, 14.0, 5.0]);
        // Tunnel underneath for zip tie
        translate([bridge_x + (6.0 - zip_tie_w) / 2, outer_w / 2 - 8.0, floor_t + 0.8])
            cube([zip_tie_w, 16.0, zip_tie_h]);
        // Cradle groove on top for cable
        translate([bridge_x - 1, outer_w / 2, floor_t + 5.0 + wire_dia * 0.25])
            rotate([0, 90, 0])
                cylinder(d = wire_dia, h = 8.0);
    }

    // Corner M3 screw bosses
    if (use_screws) {
        boss_h = inner_h - lid_lip_h - 0.5;
        for (p = boss_positions) {
            translate([p[0], p[1], floor_t])
                difference() {
                    cylinder(d = boss_d, h = boss_h);
                    translate([0, 0, boss_h - 10.0])
                        cylinder(d = screw_hole_d, h = 11.0);
                }
        }
    }
}

// =============================================================================
// Lid
// =============================================================================
module enclosure_lid() {
    difference() {
        union() {
            // Flat top plate
            rounded_box(outer_l, outer_w, lid_t, corner_r);

            // Inner perimeter alignment lip
            translate([wall + lid_tol, wall + lid_tol, lid_t])
                difference() {
                    rounded_box(inner_l - 2 * lid_tol, inner_w - 2 * lid_tol, lid_lip_h,
                                max(0.6, corner_r - wall * 0.6));
                    translate([1.8, 1.8, -0.5])
                        rounded_box(inner_l - 2 * lid_tol - 3.6, inner_w - 2 * lid_tol - 3.6,
                                    lid_lip_h + 1.5, max(0.4, corner_r - wall * 0.6 - 1.2));
                }

            // If wire_slot_mode is enabled, add a small plug tab on the lid to close the U-slot
            if (wire_slot_mode) {
                wire_zc = floor_t + max(wire_dia / 2 + 2.0, inner_h * 0.45);
                tab_h = max(0, outer_h - wire_zc - wire_dia / 2 - 0.4);
                if (tab_h > 0.8) {
                    translate([outer_l - wall + lid_tol, outer_w / 2 - (wire_dia - 0.6) / 2, lid_t])
                        cube([wall - lid_tol, wire_dia - 0.6, tab_h]);
                }
            }
        }

        // Corner M3 screw clearance + countersink
        if (use_screws) {
            for (p = boss_positions) {
                translate([p[0], p[1], -0.5])
                    cylinder(d = screw_clear_d, h = lid_t + lid_lip_h + 2);
                translate([p[0], p[1], -0.1])
                    cylinder(d = screw_head_d, h = 1.4);
            }
        }

        // Top ventilation slots above the converter board
        if (add_vents) {
            slot_count = max(3, floor((mod_len - 10) / 5.5));
            for (i = [0 : slot_count - 1]) {
                sx = pcb_x0 + 6 + i * 5.5;
                translate([sx, outer_w / 2 - mod_wid * 0.35, -0.5])
                    cube([2.2, mod_wid * 0.70, lid_t + 1.0]);
            }
        }
    }
}

// =============================================================================
// Layout
// =============================================================================
if (part == "base") {
    enclosure_base();
} else if (part == "lid") {
    enclosure_lid();
} else if (part == "assembly") {
    enclosure_base();
    translate([0, outer_w, outer_h + lid_t])
        rotate([180, 0, 0])
            enclosure_lid();
} else {
    // "both" - laid flat side-by-side ready to export STL
    enclosure_base();
    translate([0, outer_w + (mounting_ears ? 18 : 8), 0])
        enclosure_lid();
}
