// =============================================================================
// T-post collar locking pin. Print flat on the bed.
// Slide a collar to height, then push this pin through the collar slot under
// a stud so the mount cannot slide down.
// =============================================================================

tpost_clearance = 4.0;
tpost_face_w    = 37.0;
tpost_stem_d    = 35.0;
tpost_web_t     = 4.8;

$fn = 48;

include <tpost_collar_common.scad>

tpost_lock_pin();
