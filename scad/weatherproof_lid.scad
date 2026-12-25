// =============================================================================
// Weatherproof enclosure LID / COVER — print roof-down (skirt pointing up).
// Open this file to preview or export only the lid.
// Shared dimensions: weatherproof_params.scad / weatherproof_lib.scad
// Tune lid_skirt_clearance in weatherproof_params.scad if the printed cover
// still binds on the base.
// =============================================================================

include <weatherproof_params.scad>
include <weatherproof_lib.scad>

weatherproof_lid();
