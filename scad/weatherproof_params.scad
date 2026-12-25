// =============================================================================
// Shared weatherproof enclosure parameters.
// Include this from the standalone base, lid, gasket, and assembly files so
// every part stays dimensionally locked together. Edit defaults here, or
// override with OpenSCAD -D (for example -D 'module_preset="pd65w_dc"').
// =============================================================================

/* [Module Preset] */
// pd65w_standard : 32 x 20 mm PD65W step-down, solder/screw-terminal pads
// pd65w_dc       : 44 x 20 mm PD65W step-down with DC barrel jack
// sw3518_100w    : 57 x 22 mm 100W SW3518 full-protocol fast-charge module
// custom         : uses the Custom Module Dimensions below
module_preset = "pd65w_standard"; // [pd65w_standard, pd65w_dc, sw3518_100w, custom]

/* [Custom Module Dimensions (mm)] */
// Used only when module_preset == "custom". Named presets ignore these values.
board_len       = 32.0;  // PCB length (USB-C end to screw-terminal / pad end)
board_wid       = 20.0;  // PCB width
component_h     = 16.0;  // Tallest component above PCB (include screw-terminal + screw heads)
terminal_space  = 26.0;  // Internal space past the pad/terminal edge for overhang, wire bend, PG7 nut

/* [Board Fit (mm)] */
board_thick     = 1.6;   // PCB thickness
pcb_clearance   = 0.6;   // Fit clearance around PCB edges
standoff_h      = 3.0;   // Height under PCB for solder joints

/* [Weatherproof Cable Entry] */
// "internal_gland" keeps the USB-C plug completely dry inside the box (best).
// "shrouded_port" exposes the USB-C port under an angled rain hood.
usbc_entry_mode = "internal_gland"; // [internal_gland, shrouded_port]
usbc_plug_space = 32.0;  // Extra internal length on USB-C side for plug + bend + PG9 nut
usbc_gland_d    = 15.6;  // PG9 cable gland hole (15.2 mm thread + clearance)
lv_gland_d      = 12.8;  // PG7 cable gland hole for low-voltage cable (12.5 mm + clearance)

// Used only when usbc_entry_mode == "shrouded_port":
usbc_w          = 12.5;
usbc_h          = 7.5;
usbc_z_from_pcb = 2.0;
usbc_y_offset   = 0.0;
hood_depth      = 14.0;  // Rain hood projection over exposed USB-C port

/* [Gasket & Weatherproofing (mm)] */
gasket_d        = 2.2;   // 2.0 mm silicone O-ring cord (or printed TPU)
gasket_groove_w = 2.4;   // Groove width
gasket_groove_d = 1.6;   // Groove depth (leaves ~0.6 mm crush for compression)
wall            = 4.6;   // Thick rim to hold the perimeter gasket groove cleanly
floor_t         = 3.0;   // Floor thickness
lid_t           = 3.0;   // Lid thickness
drip_overhang   = 2.4;   // Roof overhang around outer wall to shed rain
drip_skirt_h    = 3.5;   // Downward drip skirt around lid perimeter
corner_r        = 4.0;   // Outer corner radius
lid_headroom    = 4.0;   // Extra air gap above the tallest component
lid_seat_gap    = 0.4;   // Assembly gap between lid inner face and base rim for gasket crush

/* [Lid Fit Clearance (mm)] */
// FDM prints typically come out slightly oversized on outer walls and
// undersized on pockets. These clearances keep the cover from binding.
// Raise lid_skirt_clearance if a printed lid still drags on the base.
lid_skirt_clearance  = 0.70;  // XY gap between base outer wall and lid drip skirt
lid_ear_clearance    = 0.70;  // Radial gap around bolt ears in the lid skirt notches
lid_tongue_clearance = 0.40;  // XY gap each side between compression tongue and gasket groove

/* [External Bolt Flanges & Mounting] */
screw_clear_d   = 3.4;   // M3 clearance hole through lid flange
screw_tap_d     = 2.9;   // M3 self-tap (or change to 4.2 for M3 heat-set brass inserts)
flange_w        = 9.0;   // Width of corner bolt ears outside gasket seal
mounting_ears   = true;  // Bottom mounting tabs for wall/post mounting
mount_hole_d    = 4.5;   // M4 / #8 screw mounting holes

$fn = 40;
