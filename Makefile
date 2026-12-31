# Export printable STLs from the OpenSCAD sources.
# Default preset matches Paul's PD65W boards (no DC barrel jack).
# Committed, GitHub-viewable meshes live in stl/.

PRESET     ?= pd65w_standard
OPENSCAD   ?= openscad
DIST       ?= stl
SCAD_WP_BASE   := scad/weatherproof_base.scad
SCAD_WP_LID    := scad/weatherproof_lid.scad
SCAD_WP_GASKET := scad/weatherproof_gasket.scad
SCAD_WP_LIB    := scad/weatherproof_lib.scad scad/weatherproof_params.scad scad/weatherproof_dims.scad
SCAD_IN    := scad/indoor_enclosure.scad
SCAD_TP    := scad/tpost_mount.scad
SCAD_TP_PIN := scad/tpost_lock_pin.scad
SCAD_WZ_COLLAR := scad/tpost_wyze_v3_collar.scad
SCAD_WZ_SHELF  := scad/tpost_wyze_v3_shelf.scad
SCAD_WZ_QUAD   := scad/tpost_wyze_v3_quad_collar.scad
SCAD_WZ_QUAD_PIN := scad/tpost_wyze_v3_quad_pin.scad
SCAD_CANTEX    := scad/tpost_cantex_fse_shelf.scad
SCAD_TP_LIB := scad/tpost_collar_common.scad
SCAD_GROMMET := scad/emt_snap_grommet.scad

# OpenSCAD 2021.01 needs a display; wrap with xvfb-run when available.
OPENSCAD_RUN := $(shell command -v xvfb-run >/dev/null 2>&1 && echo "xvfb-run -a $(OPENSCAD)" || echo "$(OPENSCAD)")

WP_STLS := $(DIST)/weatherproof_base.stl \
           $(DIST)/weatherproof_lid.stl \
           $(DIST)/weatherproof_gasket.stl

TP_STLS := $(DIST)/tpost_mount_collar.stl \
           $(DIST)/tpost_lock_pin.stl \
           $(DIST)/tpost_wyze_v3_collar.stl \
           $(DIST)/tpost_wyze_v3_shelf.stl \
           $(DIST)/tpost_wyze_v3_quad_collar.stl \
           $(DIST)/tpost_wyze_v3_quad_pin.stl \
           $(DIST)/tpost_cantex_fse_shelf.stl

EMT_STLS := $(DIST)/emt_snap_grommet.stl

IN_STLS := $(DIST)/indoor_base.stl \
           $(DIST)/indoor_lid.stl

ALL_STLS := $(WP_STLS) $(TP_STLS) $(EMT_STLS)

.PHONY: all weatherproof tpost emt indoor clean check

all: weatherproof tpost emt

weatherproof: $(WP_STLS)

tpost: $(TP_STLS)

emt: $(EMT_STLS)

indoor: $(IN_STLS)

$(DIST):
	mkdir -p $(DIST)

$(DIST)/weatherproof_base.stl: $(SCAD_WP_BASE) $(SCAD_WP_LIB) | $(DIST)
	$(OPENSCAD_RUN) -o $@ -D 'module_preset="$(PRESET)"' $<

$(DIST)/weatherproof_lid.stl: $(SCAD_WP_LID) $(SCAD_WP_LIB) | $(DIST)
	$(OPENSCAD_RUN) -o $@ -D 'module_preset="$(PRESET)"' $<

$(DIST)/weatherproof_gasket.stl: $(SCAD_WP_GASKET) $(SCAD_WP_LIB) | $(DIST)
	$(OPENSCAD_RUN) -o $@ -D 'module_preset="$(PRESET)"' $<

$(DIST)/tpost_mount_collar.stl: $(SCAD_TP) $(SCAD_TP_LIB) scad/weatherproof_dims.scad | $(DIST)
	$(OPENSCAD_RUN) -o $@ -D 'module_preset="$(PRESET)"' $<

$(DIST)/tpost_lock_pin.stl: $(SCAD_TP_PIN) $(SCAD_TP_LIB) | $(DIST)
	$(OPENSCAD_RUN) -o $@ $<

$(DIST)/tpost_wyze_v3_collar.stl: $(SCAD_WZ_COLLAR) $(SCAD_TP_LIB) | $(DIST)
	$(OPENSCAD_RUN) -o $@ $<

$(DIST)/tpost_wyze_v3_shelf.stl: $(SCAD_WZ_SHELF) | $(DIST)
	$(OPENSCAD_RUN) -o $@ $<

$(DIST)/tpost_wyze_v3_quad_collar.stl: $(SCAD_WZ_QUAD) $(SCAD_TP_LIB) | $(DIST)
	$(OPENSCAD_RUN) -o $@ $<

$(DIST)/tpost_wyze_v3_quad_pin.stl: $(SCAD_WZ_QUAD_PIN) $(SCAD_TP_LIB) | $(DIST)
	$(OPENSCAD_RUN) -o $@ $<

$(DIST)/tpost_cantex_fse_shelf.stl: $(SCAD_CANTEX) | $(DIST)
	$(OPENSCAD_RUN) -o $@ $<

$(DIST)/emt_snap_grommet.stl: $(SCAD_GROMMET) | $(DIST)
	$(OPENSCAD_RUN) -o $@ $<

$(DIST)/indoor_base.stl: $(SCAD_IN) | $(DIST)
	$(OPENSCAD_RUN) -o $@ -D 'part="base"' -D 'module_preset="$(PRESET)"' $<

$(DIST)/indoor_lid.stl: $(SCAD_IN) | $(DIST)
	$(OPENSCAD_RUN) -o $@ -D 'part="lid"' -D 'module_preset="$(PRESET)"' $<

check: all
	@python3 scripts/check_stl.py $(ALL_STLS)
	@python3 scripts/check_weatherproof_fit.py --preset $(PRESET) --dist $(DIST)

clean:
	rm -rf dist
	rm -f $(ALL_STLS) $(IN_STLS)
