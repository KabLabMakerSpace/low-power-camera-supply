// =============================================================================
// Wyze Cam v3 T-post mount assembly preview
// =============================================================================
// Print the collar and shelf from their standalone files:
//   tpost_wyze_v3_collar.scad  collar axis vertical; fits a T-post or 1/2" EMT
//   tpost_wyze_v3_shelf.scad   shelf flat on the bed
//   tpost_lock_pin.scad        locking pin for a T-post; use the collar clamp
//                              screws instead when the support is 1/2" EMT
// =============================================================================

tpost_clearance = 4.0;
tpost_face_w    = 37.0;
tpost_stem_d    = 35.0;
tpost_web_t     = 4.8;
camera_bolt_d   = 6.8;

$fn = 48;

include <tpost_collar_common.scad>

use <tpost_wyze_v3_collar.scad>
use <tpost_wyze_v3_shelf.scad>

// Collar in print orientation, shelf exploded in front of the lug.
tpost_wyze_v3_collar();
translate([0, lug_y + lug_t + 18.0, 0])
    tpost_wyze_v3_shelf();
translate([collar_x1 + 16.0, -8.0, 0])
    tpost_lock_pin();
