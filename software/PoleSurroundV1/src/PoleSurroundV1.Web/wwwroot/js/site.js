// Camera tiles refresh as JPEG snapshots (one request at a time per tile) so the page never holds more
// than one long-lived stream; browsers allow only a few open connections per host.
(function () {
    const tiles = document.querySelectorAll("img.snap[data-src]");
    tiles.forEach(img => {
        const base = img.dataset.src;
        const next = () => setTimeout(() => { img.src = base + "?t=" + Date.now(); }, 400);
        img.addEventListener("load", next);
        img.addEventListener("error", () => setTimeout(next, 2000));
        img.src = base + "?t=" + Date.now();
    });

    const badges = document.querySelectorAll("[data-status]");
    if (badges.length === 0) return;
    async function poll() {
        try {
            const res = await fetch("/api/status", { cache: "no-store" });
            const data = await res.json();
            for (const cam of data.cameras) {
                const el = document.querySelector(`[data-status="${cam.id}"]`);
                if (!el) continue;
                el.textContent = cam.state === "streaming" ? `${cam.fps} fps` : cam.state;
                el.className = "status " + cam.state;
                el.title = cam.lastError || "";
            }
        } catch { /* app restarting */ }
        setTimeout(poll, 2000);
    }
    poll();
})();
