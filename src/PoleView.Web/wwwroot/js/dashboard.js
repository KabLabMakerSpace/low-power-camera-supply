(() => {
    const fpsEl = document.getElementById('metric-fps');
    const stitchMsEl = document.getElementById('metric-stitch-ms');
    const activeCamsEl = document.getElementById('metric-active-cams');
    const resolutionEl = document.getElementById('metric-resolution');
    const coverageEl = document.getElementById('metric-coverage');
    const navDotEl = document.getElementById('nav-status-dot');
    const navTextEl = document.getElementById('nav-status-text');

    async function pollStatus() {
        try {
            const resp = await fetch('/api/status', { cache: 'no-store' });
            if (!resp.ok) {
                throw new Error(`HTTP ${resp.status}`);
            }
            const status = await resp.json();

            if (fpsEl) fpsEl.textContent = Number(status.fps ?? 0).toFixed(1);
            if (stitchMsEl) stitchMsEl.textContent = `${Number(status.lastStitchMs ?? 0).toFixed(1)} ms`;
            if (activeCamsEl) activeCamsEl.textContent = `${status.activeCameraCount} / ${status.cameras.length}`;
            if (resolutionEl) resolutionEl.textContent = `${status.outputWidth}×${status.outputHeight}`;
            if (coverageEl) {
                const span = (Number(status.coverageRadiusMeters ?? 10) * 2).toFixed(1).replace(/\.0$/, '');
                coverageEl.textContent = `${span}m × ${span}m`;
            }

            if (navDotEl && navTextEl) {
                const allUp = status.activeCameraCount > 0;
                navDotEl.className = `pv-status-dot ${allUp ? 'pv-dot-live' : 'pv-dot-warn'}`;
                navTextEl.textContent = `${Number(status.fps ?? 0).toFixed(1)} fps • ${status.activeCameraCount}/${status.cameras.length} cams`;
            }

            for (const cam of status.cameras || []) {
                const tile = document.querySelector(`.pv-cam-tile[data-cam-id="${CSS.escape(cam.id)}"]`);
                if (!tile) continue;

                const stateBadge = tile.querySelector('[data-role="state"]');
                const fpsSpan = tile.querySelector('[data-role="fps"]');
                const urlSpan = tile.querySelector('[data-role="url"]');

                if (stateBadge) {
                    stateBadge.textContent = cam.state || 'Unknown';
                    stateBadge.title = cam.lastError || '';
                    stateBadge.className = 'badge pv-cam-state ' + stateBadgeClass(cam.state);
                }
                if (fpsSpan) {
                    const dim = cam.frameWidth > 0 ? `${cam.frameWidth}×${cam.frameHeight} • ` : '';
                    fpsSpan.textContent = `${dim}${Number(cam.fps ?? 0).toFixed(1)} fps`;
                }
                if (urlSpan) {
                    urlSpan.textContent = cam.streamUrl || '';
                    urlSpan.title = cam.streamUrl || '';
                }
            }
        } catch {
            if (navDotEl && navTextEl) {
                navDotEl.className = 'pv-status-dot pv-dot-warn';
                navTextEl.textContent = 'Reconnecting...';
            }
        }
    }

    function stateBadgeClass(state) {
        switch (state) {
            case 'Connected':
                return 'bg-success-subtle text-success-emphasis';
            case 'Connecting':
            case 'Starting':
                return 'bg-info-subtle text-info-emphasis';
            case 'Reconnecting':
                return 'bg-warning-subtle text-warning-emphasis';
            case 'Disabled':
                return 'bg-secondary';
            default:
                return 'bg-danger-subtle text-danger-emphasis';
        }
    }

    document.querySelectorAll('.overlay-toggle').forEach((checkbox) => {
        checkbox.addEventListener('change', async () => {
            const payload = {};
            payload[checkbox.dataset.key] = checkbox.checked;
            try {
                await fetch('/api/config/overlays', {
                    method: 'POST',
                    headers: { 'Content-Type': 'application/json' },
                    body: JSON.stringify(payload)
                });
            } catch (err) {
                console.error('Failed to toggle overlay', err);
            }
        });
    });

    const copyBtn = document.getElementById('btn-copy-url');
    if (copyBtn) {
        copyBtn.addEventListener('click', async () => {
            const url = copyBtn.dataset.streamUrl || `${window.location.origin}/stream/birdseye.mjpg`;
            try {
                await navigator.clipboard.writeText(url);
                const original = copyBtn.textContent;
                copyBtn.textContent = 'Copied!';
                setTimeout(() => { copyBtn.textContent = original; }, 1600);
            } catch {
                window.prompt('Copy stitched MJPEG stream URL:', url);
            }
        });
    }

    pollStatus();
    setInterval(pollStatus, 1500);
})();
