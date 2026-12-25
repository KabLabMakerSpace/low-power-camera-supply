// =============================================================================
// Shared weatherproof enclosure dimensions and mounting-ear hole layout.
// Include AFTER the parent file assigns module_preset, board, wall, and related
// customizer values. tpost_mount.scad includes this so its front-plate holes
// stay locked to the weatherproof box. weatherproof_lib.scad includes this
// after weatherproof_params.scad.
// =============================================================================

mod_len = (module_preset == "pd65w_dc")     ? 44.0 :
          (module_preset == "sw3518_100w")  ? 57.0 :
          (module_preset == "custom")       ? board_len :
                                              32.0;   // pd65w_standard

mod_wid = (module_preset == "sw3518_100w")  ? 22.0 :
          (module_preset == "custom")       ? board_wid :
                                              20.0;   // pd65w_standard / pd65w_dc

// pd65w_standard uses 16 mm so a mounted 5.08 mm screw terminal (~10-13 mm)
// plus screw heads clears the lid. Other named presets keep catalog heights.
mod_h   = (module_preset == "pd65w_dc")     ? 10.0 :
          (module_preset == "sw3518_100w")  ? 14.0 :
          (module_preset == "custom")       ? component_h :
                                              16.0;   // pd65w_standard

// Generous run past the pad/terminal edge: terminal overhang, wire bend, PG7 nut.
mod_term_space = (module_preset == "custom") ? terminal_space :
                 (module_preset == "pd65w_standard") ? 26.0 :
                                                       24.0;

extra_usbc_len = (usbc_entry_mode == "internal_gland") ? usbc_plug_space : 0;
inner_l = extra_usbc_len + mod_len + 2 * pcb_clearance + mod_term_space;
inner_w = max(mod_wid + 2 * pcb_clearance + 8.0, 32.0);
inner_h = max(standoff_h + board_thick + mod_h + lid_headroom, usbc_gland_d + 8.0);

outer_l = inner_l + 2 * wall;
outer_w = inner_w + 2 * wall;
outer_h = floor_t + inner_h;

// Bottom mounting-ear holes from weatherproof_enclosure.scad
// hy = -5.5 + corner_r/2  and  outer_w + 5.5 - corner_r/2
mount_hole_y0 = -5.5 + corner_r / 2;
mount_hole_y1 = outer_w + 5.5 - corner_r / 2;
mount_hole_span = mount_hole_y1 - mount_hole_y0;
mount_hole_x = outer_l / 2;
