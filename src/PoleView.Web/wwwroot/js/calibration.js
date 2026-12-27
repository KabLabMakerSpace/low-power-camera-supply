(() => {
    const alertBox = document.getElementById('cal-alert');
    const camerasContainer = document.getElementById('cameras-container');
    const lutMsEl = document.getElementById('cal-lut-ms');
    const saveBtn = document.getElementById('btn-save-config');
    const resetBtn = document.getElementById('btn-reset-defaults');

    let currentConfig = null;

    const globalNumberFields = [
        'outputWidth',
        'outputHeight',
        'coverageRadiusMeters',
        'poleBlindSpotRadiusMeters',
        'targetFps',
        'blendFeatherDegrees',
        'jpegQuality',
        'rangeRingSpacingMeters',
        'captureWidth',
        'captureHeight'
    ];

    const globalBoolFields = [
        'showCompassOverlay',
        'showRangeRings',
        'showSeamGuides'
    ];

    function showAlert(message, type = 'success') {
        if (!alertBox) return;
        alertBox.className = `alert alert-${type} py-2 px-3 small`;
        alertBox.textContent = message;
    }

    function escapeHtml(str) {
        return String(str ?? '')
            .replace(/&/g, '&amp;')
            .replace(/</g, '&lt;')
            .replace(/>/g, '&gt;')
            .replace(/"/g, '&quot;');
    }

    function populateForm(config) {
        currentConfig = config;

        for (const key of globalNumberFields) {
            const el = document.getElementById(`cfg-${key}`);
            if (el) el.value = config[key] ?? '';
        }

        const ffmpegEl = document.getElementById('cfg-ffmpegPath');
        if (ffmpegEl) ffmpegEl.value = config.ffmpegPath ?? 'ffmpeg';

        for (const key of globalBoolFields) {
            const el = document.getElementById(`cfg-${key}`);
            if (el) el.checked = Boolean(config[key]);
        }

        renderCameraCards(config.cameras || []);
    }

    function renderCameraCards(cameras) {
        if (!camerasContainer) return;
        camerasContainer.innerHTML = '';

        cameras.forEach((cam, idx) => {
            const card = document.createElement('div');
            card.className = 'card pv-card';
            card.dataset.camIndex = String(idx);

            const mh = cam.manualHomography || {
                enabled: false,
                sourceNormalized: [
                    { x: 0.20, y: 0.35 },
                    { x: 0.80, y: 0.35 },
                    { x: 0.90, y: 0.90 },
                    { x: 0.10, y: 0.90 }
                ],
                groundMeters: [
                    { x: -3.0, y: 6.0 },
                    { x: 3.0, y: 6.0 },
                    { x: 1.5, y: 1.5 },
                    { x: -1.5, y: 1.5 }
                ]
            };

            card.innerHTML = `
                <div class="card-header pv-card-header d-flex justify-content-between align-items-center">
                    <div class="d-flex align-items-center gap-2">
                        <span class="badge bg-info-subtle text-info-emphasis font-monospace">#${idx + 1}</span>
                        <strong>${escapeHtml(cam.name)}</strong>
                        <span class="small text-secondary font-monospace">(${escapeHtml(cam.id)})</span>
                    </div>
                    <div class="form-check form-switch mb-0">
                        <input class="form-check-input" type="checkbox" data-field="enabled" id="cam-${idx}-enabled" ${cam.enabled ? 'checked' : ''} />
                        <label class="form-check-label small" for="cam-${idx}-enabled">Enabled</label>
                    </div>
                </div>
                <div class="card-body">
                    <div class="row g-2">
                        <div class="col-12 col-md-4">
                            <label class="form-label small">Display Name</label>
                            <input type="text" class="form-control form-control-sm" data-field="name" value="${escapeHtml(cam.name)}" />
                        </div>
                        <div class="col-12 col-md-5">
                            <label class="form-label small">Video Stream URL</label>
                            <input type="text" class="form-control form-control-sm font-monospace" data-field="streamUrl"
                                   value="${escapeHtml(cam.streamUrl)}"
                                   placeholder="rtsp://user:pass@192.168.1.50/live or sim://north" />
                        </div>
                        <div class="col-12 col-md-3">
                            <label class="form-label small">Source Type</label>
                            <select class="form-select form-select-sm" data-field="sourceType">
                                ${['Auto', 'Simulated', 'Ffmpeg', 'Mjpeg', 'Snapshot'].map(t =>
                                    `<option value="${t}" ${cam.sourceType === t ? 'selected' : ''}>${t}</option>`
                                ).join('')}
                            </select>
                        </div>

                        <div class="col-6 col-md-3">
                            <label class="form-label small">Azimuth (°)</label>
                            <input type="number" class="form-control form-control-sm" data-field="azimuthDegrees" step="1" min="0" max="359" value="${cam.azimuthDegrees}" />
                        </div>
                        <div class="col-6 col-md-3">
                            <label class="form-label small">Tilt Down (°)</label>
                            <input type="number" class="form-control form-control-sm" data-field="tiltDownDegrees" step="0.5" min="5" max="85" value="${cam.tiltDownDegrees}" />
                        </div>
                        <div class="col-6 col-md-3">
                            <label class="form-label small">Roll Trim (°)</label>
                            <input type="number" class="form-control form-control-sm" data-field="rollDegrees" step="0.5" min="-45" max="45" value="${cam.rollDegrees}" />
                        </div>
                        <div class="col-6 col-md-3">
                            <label class="form-label small">Horizontal FOV (°)</label>
                            <input type="number" class="form-control form-control-sm" data-field="horizontalFovDegrees" step="1" min="40" max="160" value="${cam.horizontalFovDegrees}" />
                        </div>

                        <div class="col-6 col-md-3">
                            <label class="form-label small">Mount Height (m)</label>
                            <input type="number" class="form-control form-control-sm" data-field="mountHeightMeters" step="0.05" min="0.3" max="30" value="${cam.mountHeightMeters}" />
                        </div>
                        <div class="col-6 col-md-3">
                            <label class="form-label small">Pole Offset (m)</label>
                            <input type="number" class="form-control form-control-sm" data-field="radialOffsetMeters" step="0.01" min="0" max="2" value="${cam.radialOffsetMeters}" />
                        </div>
                        <div class="col-6 col-md-3">
                            <label class="form-label small">Lens Distortion k1</label>
                            <input type="number" class="form-control form-control-sm" data-field="radialDistortionK1" step="0.01" min="-0.5" max="0.5" value="${cam.radialDistortionK1}" />
                        </div>
                        <div class="col-6 col-md-3">
                            <label class="form-label small">Exposure Gain</label>
                            <input type="number" class="form-control form-control-sm" data-field="exposureGain" step="0.05" min="0.4" max="2.0" value="${cam.exposureGain}" />
                        </div>

                        <div class="col-12 mt-2 pt-2 border-top border-secondary-subtle">
                            <div class="form-check form-switch">
                                <input class="form-check-input" type="checkbox" data-field="mhEnabled" id="cam-${idx}-mh" ${mh.enabled ? 'checked' : ''} />
                                <label class="form-check-label small text-secondary" for="cam-${idx}-mh">
                                    Use Manual 4-Point Ground Homography Override (overrides physical pose above)
                                </label>
                            </div>
                        </div>
                    </div>
                </div>
            `;

            camerasContainer.appendChild(card);
        });
    }

    function readConfigFromForm() {
        const next = structuredClone(currentConfig);

        for (const key of globalNumberFields) {
            const el = document.getElementById(`cfg-${key}`);
            if (el) next[key] = Number(el.value);
        }

        const ffmpegEl = document.getElementById('cfg-ffmpegPath');
        if (ffmpegEl) next.ffmpegPath = ffmpegEl.value.trim();

        for (const key of globalBoolFields) {
            const el = document.getElementById(`cfg-${key}`);
            if (el) next[key] = el.checked;
        }

        const cards = camerasContainer.querySelectorAll('.card[data-cam-index]');
        cards.forEach((card) => {
            const idx = Number(card.dataset.camIndex);
            const cam = next.cameras[idx];
            if (!cam) return;

            cam.enabled = card.querySelector('[data-field="enabled"]').checked;
            cam.name = card.querySelector('[data-field="name"]').value.trim();
            cam.streamUrl = card.querySelector('[data-field="streamUrl"]').value.trim();
            cam.sourceType = card.querySelector('[data-field="sourceType"]').value;
            cam.azimuthDegrees = Number(card.querySelector('[data-field="azimuthDegrees"]').value);
            cam.tiltDownDegrees = Number(card.querySelector('[data-field="tiltDownDegrees"]').value);
            cam.rollDegrees = Number(card.querySelector('[data-field="rollDegrees"]').value);
            cam.horizontalFovDegrees = Number(card.querySelector('[data-field="horizontalFovDegrees"]').value);
            cam.mountHeightMeters = Number(card.querySelector('[data-field="mountHeightMeters"]').value);
            cam.radialOffsetMeters = Number(card.querySelector('[data-field="radialOffsetMeters"]').value);
            cam.radialDistortionK1 = Number(card.querySelector('[data-field="radialDistortionK1"]').value);
            cam.exposureGain = Number(card.querySelector('[data-field="exposureGain"]').value);

            const mhEnabled = card.querySelector('[data-field="mhEnabled"]').checked;
            if (mhEnabled || cam.manualHomography) {
                cam.manualHomography = cam.manualHomography || {
                    enabled: mhEnabled,
                    sourceNormalized: [
                        { x: 0.20, y: 0.35 },
                        { x: 0.80, y: 0.35 },
                        { x: 0.90, y: 0.90 },
                        { x: 0.10, y: 0.90 }
                    ],
                    groundMeters: [
                        { x: -3.0, y: 6.0 },
                        { x: 3.0, y: 6.0 },
                        { x: 1.5, y: 1.5 },
                        { x: -1.5, y: 1.5 }
                    ]
                };
                cam.manualHomography.enabled = mhEnabled;
            }
        });

        return next;
    }

    async function loadConfig() {
        const resp = await fetch('/api/config', { cache: 'no-store' });
        if (!resp.ok) throw new Error(`HTTP ${resp.status}`);
        const cfg = await resp.json();
        populateForm(cfg);
        await refreshLutBadge();
    }

    async function refreshLutBadge() {
        try {
            const resp = await fetch('/api/status', { cache: 'no-store' });
            if (!resp.ok) return;
            const status = await resp.json();
            if (lutMsEl) {
                lutMsEl.textContent = `LUT ${Number(status.lutBuildMs ?? 0).toFixed(1)}ms • Stitch ${Number(status.lastStitchMs ?? 0).toFixed(1)}ms`;
            }
        } catch {
            // ignore transient poll errors
        }
    }

    if (saveBtn) {
        saveBtn.addEventListener('click', async () => {
            saveBtn.disabled = true;
            try {
                const payload = readConfigFromForm();
                const resp = await fetch('/api/config', {
                    method: 'PUT',
                    headers: { 'Content-Type': 'application/json' },
                    body: JSON.stringify(payload)
                });
                if (!resp.ok) throw new Error(`HTTP ${resp.status}`);
                const saved = await resp.json();
                populateForm(saved);
                showAlert('Calibration saved and bird\'s-eye lookup table rebuilt.', 'success');
                setTimeout(refreshLutBadge, 400);
            } catch (err) {
                showAlert(`Failed to save calibration: ${err.message}`, 'danger');
            } finally {
                saveBtn.disabled = false;
            }
        });
    }

    if (resetBtn) {
        resetBtn.addEventListener('click', async () => {
            resetBtn.disabled = true;
            try {
                const resp = await fetch('/api/config/reset', { method: 'POST' });
                if (!resp.ok) throw new Error(`HTTP ${resp.status}`);
                const defaults = await resp.json();
                populateForm(defaults);
                showAlert('Reset to 4-way Wyze Cam v3 T-post defaults.', 'info');
                setTimeout(refreshLutBadge, 400);
            } catch (err) {
                showAlert(`Reset failed: ${err.message}`, 'danger');
            } finally {
                resetBtn.disabled = false;
            }
        });
    }

    loadConfig().catch((err) => showAlert(`Unable to load configuration: ${err.message}`, 'danger'));
    setInterval(refreshLutBadge, 2500);
})();
