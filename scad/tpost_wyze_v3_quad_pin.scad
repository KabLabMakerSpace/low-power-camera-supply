// =============================================================================
// Longer T-post lock pin for the 4-way Wyze Cam v3 collar.
// Print flat on the bed. The extra length spans the two side camera lugs so
// the pin can still be pushed through the collar slot under a T-post stud.
// Keep camera_standoff matched to tpost_wyze_v3_quad_collar.scad.
// =============================================================================

tpost_clearance = 4.0;
tpost_face_w    = 37.0;
tpost_stem_d    = 35.0;
tpost_web_t     = 4.8;

camera_standoff = 8.0;

$fn = 48;

include <tpost_collar_common.scad>

quad_lug_t = lug_t + camera_standoff;

echo(str("tpost_wyze_v3_quad_pin extra_l=", 2 * quad_lug_t,
         " pin_l=", collar_span_x + 10.0 + 2 * quad_lug_t));

tpost_lock_pin(2 * quad_lug_t);
