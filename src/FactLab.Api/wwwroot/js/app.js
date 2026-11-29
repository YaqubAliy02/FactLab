// FactLab Fleet dashboard.
// Polls the API every 3 seconds and draws trucks, warehouses and orders on a Leaflet map.
(() => {
  "use strict";

  const POLL_MS = 3000;
  const STATUS_LABEL = { Driving: "Driving", OnDuty: "On duty", OffDuty: "Off duty", Sleeper: "Sleeper" };
  const STATUS_COLOR = { Driving: "#1a9e5c", OnDuty: "#e0a100", OffDuty: "#8a94a3", Sleeper: "#3b6fd8" };

  // ---------- Map ----------
  const UZBEKISTAN = [[37.1, 55.9], [45.6, 73.2]];
  const map = L.map("map", { zoomControl: true }).fitBounds(UZBEKISTAN);
  L.tileLayer("https://{s}.tile.openstreetmap.org/{z}/{x}/{y}.png", {
    maxZoom: 18,
    attribution: '&copy; <a href="https://www.openstreetmap.org/copyright">OpenStreetMap</a> contributors'
  }).addTo(map);

  // Leaflet measures the map box when it starts. Re-measure once the page layout is final,
  // and whenever the window size changes, so the map always fills its box and shows Uzbekistan.
  window.addEventListener("load", () => { map.invalidateSize(); map.fitBounds(UZBEKISTAN); });
  window.addEventListener("resize", () => map.invalidateSize());

  const truckMarkers = new Map();   // truckId -> Leaflet marker
  let trucks = [];
  let selectedTruckId = null;
  let trail = null;

  // ---------- Helpers ----------
  const $ = (id) => document.getElementById(id);

  function escapeHtml(value) {
    return String(value ?? "").replace(/[&<>"']/g, (c) =>
      ({ "&": "&amp;", "<": "&lt;", ">": "&gt;", '"': "&quot;", "'": "&#39;" }[c]));
  }

  async function getJson(url) {
    const response = await fetch(url, { cache: "no-store" });
    if (response.status === 503) {
      showDbDown(true);
      throw new Error("database unavailable");
    }
    if (!response.ok) throw new Error(`${url}: HTTP ${response.status}`);
    return response.json();
  }

  function showDbDown(down) {
    $("db-banner").hidden = !down;
  }

  function hours(h) {
    const whole = Math.floor(h);
    const minutes = Math.round((h - whole) * 60);
    return `${whole}h ${String(minutes).padStart(2, "0")}m`;
  }

  // ---------- Health (which container answered, DB status) ----------
  async function refreshHealth() {
    try {
      const response = await fetch("/health", { cache: "no-store" });
      const health = await response.json();
      $("served-by").textContent = health.host;
      $("db-status").textContent = health.database;
      $("app-version").textContent = health.version;
      showDbDown(health.database !== "up");
    } catch {
      $("db-status").textContent = "unknown";
    }
  }

  // ---------- Trucks ----------
  function truckIcon(t) {
    const color = STATUS_COLOR[t.dutyStatus] || "#8a94a3";
    const ring = t.hos && t.hos.violations.length ? " violation-ring" : "";
    return L.divIcon({
      className: "",
      html: `<div class="truck-marker${ring}" style="background:${color}">${t.id}</div>`,
      iconSize: [26, 26],
      iconAnchor: [13, 13]
    });
  }

  function popupHtml(t) {
    return `<b>${escapeHtml(t.plateNumber)}</b> · ${escapeHtml(t.model)}<br>
      Driver: ${escapeHtml(t.driverName || "—")}<br>
      ${STATUS_LABEL[t.dutyStatus] || "—"} · ${Math.round(t.speedKmh || 0)} km/h`;
  }

  function drawTrucks() {
    for (const t of trucks) {
      if (t.lat == null || t.lng == null) continue;
      let marker = truckMarkers.get(t.id);
      if (!marker) {
        marker = L.marker([t.lat, t.lng]).addTo(map);
        marker.on("click", () => selectTruck(t.id));
        truckMarkers.set(t.id, marker);
      }
      marker.setLatLng([t.lat, t.lng]);
      marker.setIcon(truckIcon(t));
      marker.bindPopup(popupHtml(t));
    }
  }

  function renderTruckList() {
    const list = $("truck-list");
    list.innerHTML = trucks.map((t) => {
      const violations = t.hos ? t.hos.violations.length : 0;
      const status = t.dutyStatus || "OffDuty";
      return `<li class="truck${t.id === selectedTruckId ? " selected" : ""}" data-id="${t.id}">
        <span class="dot s-${status}"></span>
        <div>
          <div class="plate">${escapeHtml(t.plateNumber)}</div>
          <div class="meta">${escapeHtml(t.driverName || "No driver")} · ${STATUS_LABEL[status]}</div>
          ${violations ? `<div class="warn">⚠ ${violations} HOS violation${violations > 1 ? "s" : ""}</div>` : ""}
        </div>
        <div class="speed">${Math.round(t.speedKmh || 0)}<div class="meta">km/h</div></div>
      </li>`;
    }).join("");
  }

  function renderStats() {
    const count = (s) => trucks.filter((t) => t.dutyStatus === s).length;
    const violations = trucks.filter((t) => t.hos && t.hos.violations.length).length;
    $("stats").innerHTML = [
      ["Trucks", trucks.length],
      ["Driving", count("Driving")],
      ["On duty", count("OnDuty")],
      ["Resting", count("OffDuty") + count("Sleeper")],
      ["Violations", violations]
    ].map(([label, value]) => `<span class="stat">${label} <b>${value}</b></span>`).join("");
  }

  async function refreshTrucks() {
    try {
      trucks = await getJson("/api/trucks/positions");
      showDbDown(false);
      drawTrucks();
      renderTruckList();
      renderStats();
      if (selectedTruckId != null) await refreshDriverPanel();
    } catch (err) {
      console.warn(err.message);
    }
  }

  // ---------- Driver panel ----------
  async function selectTruck(id) {
    selectedTruckId = id;
    renderTruckList();
    const t = trucks.find((x) => x.id === id);
    if (t && t.lat != null) map.panTo([t.lat, t.lng]);
    $("driver-panel").hidden = false;
    await refreshDriverPanel();
  }

  function hosRow(label, left, max) {
    const pct = Math.max(0, Math.min(100, (left / max) * 100));
    const cls = left <= 0 ? "empty" : pct < 20 ? "low" : "";
    return `<div class="hos-row">
      <span>${label}</span>
      <div class="bar"><span class="${cls}" style="width:${pct}%"></span></div>
      <span class="val">${hours(left)}</span>
    </div>`;
  }

  function renderLogChart(log) {
    // Classic ELD grid: 4 rows (Off, Sleeper, Driving, On duty) x 24 hours.
    const rows = ["OffDuty", "Sleeper", "Driving", "OnDuty"];
    const labels = ["OFF", "SB", "D", "ON"];
    const W = 320, H = 110, left = 28, top = 6, rowH = 22;
    const width = W - left - 4;
    const from = new Date(log.from).getTime();
    const to = new Date(log.to).getTime();
    const x = (time) => left + ((time - from) / (to - from)) * width;
    const y = (status) => top + rows.indexOf(status) * rowH + rowH / 2;

    let svg = `<svg viewBox="0 0 ${W} ${H}" role="img" aria-label="Driver duty log">`;
    rows.forEach((_, i) => {
      svg += `<line class="grid" x1="${left}" x2="${W - 4}" y1="${top + i * rowH}" y2="${top + i * rowH}"/>`;
      svg += `<text x="2" y="${top + i * rowH + rowH / 2 + 3}">${labels[i]}</text>`;
    });
    svg += `<line class="grid" x1="${left}" x2="${W - 4}" y1="${top + 4 * rowH}" y2="${top + 4 * rowH}"/>`;
    for (let h = 0; h <= 24; h += 6) {
      const gx = left + (h / 24) * width;
      svg += `<line class="grid" x1="${gx}" x2="${gx}" y1="${top}" y2="${top + 4 * rowH}"/>`;
      svg += `<text x="${gx - 6}" y="${H - 2}">${h === 24 ? "now" : `-${24 - h}h`}</text>`;
    }

    let d = "";
    for (const p of log.periods) {
      const x1 = x(new Date(p.start).getTime());
      const x2 = x(new Date(p.end).getTime());
      const py = y(p.status);
      d += d ? ` V${py} H${x2}` : `M${x1} ${py} H${x2}`;
    }
    if (d) svg += `<path class="line" d="${d}"/>`;
    svg += "</svg>";
    return svg;
  }

  async function refreshDriverPanel() {
    const t = trucks.find((x) => x.id === selectedTruckId);
    if (!t) return;

    $("dp-title").textContent = `${t.plateNumber} · ${t.driverName || "No driver"}`;
    $("dp-sub").textContent = `${t.model} · ${STATUS_LABEL[t.dutyStatus] || "—"} · ` +
      (t.lastSeenAt ? `last ping ${new Date(t.lastSeenAt).toLocaleString()}` : "no pings yet");

    if (t.hos) {
      $("dp-hos").innerHTML =
        hosRow("Driving left", t.hos.drivingHoursLeft, 11) +
        hosRow("14-h window", t.hos.windowHoursLeft, 14) +
        hosRow("Break due in", t.hos.breakDueInHours, 8);
      $("dp-violations").innerHTML = t.hos.violations
        .map((v) => `<div class="violation">⚠ ${escapeHtml(v)}</div>`).join("");
    } else {
      $("dp-hos").innerHTML = "";
      $("dp-violations").innerHTML = "";
    }

    if (t.driverId != null) {
      try {
        const log = await getJson(`/api/drivers/${t.driverId}/logs?hours=24`);
        $("dp-log").innerHTML = renderLogChart(log);
      } catch (err) {
        console.warn(err.message);
      }
    }

    try {
      const track = await getJson(`/api/trucks/${t.id}/track?points=200`);
      const latlngs = track.map((p) => [p.lat, p.lng]);
      if (trail) trail.setLatLngs(latlngs);
      else trail = L.polyline(latlngs, { color: "#1f6feb", weight: 3, opacity: 0.7 }).addTo(map);
    } catch (err) {
      console.warn(err.message);
    }
  }

  $("dp-close").addEventListener("click", () => {
    selectedTruckId = null;
    $("driver-panel").hidden = true;
    if (trail) { map.removeLayer(trail); trail = null; }
    renderTruckList();
  });

  $("truck-list").addEventListener("click", (e) => {
    const item = e.target.closest(".truck");
    if (item) selectTruck(Number(item.dataset.id));
  });

  // ---------- Warehouses (static, loaded once) ----------
  async function loadWarehouses() {
    try {
      const warehouses = await getJson("/api/warehouses");
      const icon = L.divIcon({ className: "", html: '<div class="wh-marker"></div>', iconSize: [18, 18], iconAnchor: [9, 9] });
      for (const w of warehouses) {
        L.marker([w.lat, w.lng], { icon }).addTo(map)
          .bindPopup(`<b>${escapeHtml(w.name)}</b><br>Warehouse · ${escapeHtml(w.city)}`);
      }
    } catch (err) {
      console.warn(err.message);
      setTimeout(loadWarehouses, 5000);
    }
  }

  // ---------- Orders ----------
  async function refreshOrders() {
    try {
      const orders = await getJson("/api/orders");
      $("order-list").innerHTML = orders.map((o) => `
        <li class="order">
          <div class="top">
            <span class="code">${escapeHtml(o.code)}</span>
            <span class="badge o-${o.status}">${o.status}</span>
          </div>
          <div>${escapeHtml(o.customerName)}</div>
          <div class="meta">${escapeHtml(o.originWarehouseName || "")} → ${escapeHtml(o.destinationCity)} ·
            ${Math.round(o.weightKg).toLocaleString()} kg</div>
        </li>`).join("") || '<li class="order meta">No orders yet.</li>';
    } catch (err) {
      console.warn(err.message);
    }
  }

  // ---------- Tabs ----------
  document.querySelectorAll(".tab").forEach((tab) => {
    tab.addEventListener("click", () => {
      document.querySelectorAll(".tab").forEach((t) => t.classList.toggle("active", t === tab));
      $("tab-trucks").hidden = tab.dataset.tab !== "trucks";
      $("tab-orders").hidden = tab.dataset.tab !== "orders";
      if (tab.dataset.tab === "orders") refreshOrders();
    });
  });

  // ---------- Start ----------
  refreshHealth();
  refreshTrucks();
  loadWarehouses();
  setInterval(refreshTrucks, POLL_MS);
  setInterval(refreshHealth, POLL_MS * 2);
  setInterval(refreshOrders, POLL_MS * 5);
})();
