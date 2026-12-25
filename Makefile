# Export printable STLs from the OpenSCAD sources.
# Default preset matches Paul's PD65W boards (no DC barrel jack).

PRESET     ?= pd65w_standard
OPENSCAD   ?= openscad
DIST       ?= dist
SCAD_WP    := scad/weatherproof_enclosure.scad
SCAD_IN    := scad/indoor_enclosure.scad
SCAD_TP    := scad/tpost_mount.scad
SCAD_WZ    := scad/tpost_wyze_v3_mount.scad

# OpenSCAD 2021.01 needs a display; wrap with xvfb-run when available.
OPENSCAD_RUN := $(shell command -v xvfb-run >/dev/null 2>&1 && echo "xvfb-run -a $(OPENSCAD)" || echo "$(OPENSCAD)")

WP_STLS := $(DIST)/weatherproof_base.stl \
           $(DIST)/weatherproof_lid.stl \
           $(DIST)/weatherproof_gasket.stl

TP_STLS := $(DIST)/tpost_mount_front.stl \
           $(DIST)/tpost_mount_clamp.stl \
           $(DIST)/tpost_wyze_v3_front.stl

IN_STLS := $(DIST)/indoor_base.stl \
           $(DIST)/indoor_lid.stl

ALL_STLS := $(WP_STLS) $(TP_STLS)

.PHONY: all stl weatherproof tpost indoor clean check

all: stl

stl: weatherproof tpost

weatherproof: $(WP_STLS)

tpost: $(TP_STLS)

indoor: $(IN_STLS)

$(DIST):
	mkdir -p $(DIST)

$(DIST)/weatherproof_base.stl: $(SCAD_WP) scad/weatherproof_dims.scad | $(DIST)
	$(OPENSCAD_RUN) -o $@ -D 'part="base"' -D 'module_preset="$(PRESET)"' $<

$(DIST)/weatherproof_lid.stl: $(SCAD_WP) scad/weatherproof_dims.scad | $(DIST)
	$(OPENSCAD_RUN) -o $@ -D 'part="lid"' -D 'module_preset="$(PRESET)"' $<

$(DIST)/weatherproof_gasket.stl: $(SCAD_WP) scad/weatherproof_dims.scad | $(DIST)
	$(OPENSCAD_RUN) -o $@ -D 'part="gasket"' -D 'module_preset="$(PRESET)"' $<

$(DIST)/tpost_mount_front.stl: $(SCAD_TP) scad/tpost_clamp_common.scad scad/weatherproof_dims.scad | $(DIST)
	$(OPENSCAD_RUN) -o $@ -D 'part="front"' -D 'module_preset="$(PRESET)"' $<

$(DIST)/tpost_mount_clamp.stl: $(SCAD_TP) scad/tpost_clamp_common.scad scad/weatherproof_dims.scad | $(DIST)
	$(OPENSCAD_RUN) -o $@ -D 'part="clamp"' -D 'module_preset="$(PRESET)"' $<

$(DIST)/tpost_wyze_v3_front.stl: $(SCAD_WZ) scad/tpost_clamp_common.scad scad/weatherproof_dims.scad | $(DIST)
	$(OPENSCAD_RUN) -o $@ -D 'part="front"' -D 'module_preset="$(PRESET)"' $<

$(DIST)/indoor_base.stl: $(SCAD_IN) | $(DIST)
	$(OPENSCAD_RUN) -o $@ -D 'part="base"' -D 'module_preset="$(PRESET)"' $<

$(DIST)/indoor_lid.stl: $(SCAD_IN) | $(DIST)
	$(OPENSCAD_RUN) -o $@ -D 'part="lid"' -D 'module_preset="$(PRESET)"' $<

check: stl
	@python3 scripts/check_stl.py $(ALL_STLS)

clean:
	rm -rf $(DIST)
