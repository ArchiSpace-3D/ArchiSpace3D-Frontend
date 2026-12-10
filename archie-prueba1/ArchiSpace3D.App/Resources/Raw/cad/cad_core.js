const canvas = document.getElementById('canvas');
const ctx = canvas.getContext('2d');
const measureDialog = document.getElementById('measure-dialog');
const toastEl = document.getElementById('toast');
const SCALE = 50; // 50 px = 1 metro
const GRID_STEP = SCALE * 0.25; // Snap 0.25m

let isDarkTheme = false;
let isReadOnly = false;
let mode = 'freehand'; // freehand, walls, rect, modules, measure, pan
let currentModuleType = 'room'; // room, door, window, column, stairs, sofa, bed, table, kitchen, bath
let snapOrthogonal = false;
let snapGridEnabled = true;

let offsetX = 0;
let offsetY = 0;
let zoom = 1.0;

let points = [];
let modules = [];
let historyStack = [];
let redoStack = [];
let isDirty = false;

// Pines de sugerencias del cliente visibles para el arquitecto
let suggestionPins = []; // [{ id, zona, texto, estado, x, y }]
let showSuggestionPins = true;

// Herramienta Regla (Measure)
let measureA = null;
let measureB = null;

// Herramienta Rectángulo / Habitación rápida
let rectStart = null;
let rectEnd = null;

let activePointers = new Map();
let lastPinchCenter = null;
let lastPinchDist = null;
let multiTouchGesture = false;

let isDrawing = false;
let panStartScreen = { x: 0, y: 0 };
let panInitialOffset = { x: 0, y: 0 };
let draggingModuleIndex = -1;
let dragModuleOffset = { x: 0, y: 0 };
let moduleMovedDuringDrag = false;

let currentPath = [];
let tempStartPoint = null;
let tempEndPoint = null;
let currentSnapPoint = null;
let activeGuides = []; // [{ axis: 'x'|'y', value: number }]

let editingPathIndex = -1;
let editingSegmentIndex = -1;
let editingModuleIndex = -1;

// Cliente solo lectura
let pickMode = false;
let highlightedZone = null;

// Estado 3D Pro
let scene, camera, renderer, controls, planGroup, lightsGroup;
let is3DInitialized = false;
let is3DActive = false;
let isRenderPaused = false;
let anim3DFrmId = null;
let autoOrbitEnabled = false;
let cutawayEnabled = false;
let arCameraEnabled = false;
let vrWalkEnabled = false;
let vrStereoEnabled = false;
let vrFullscreenEnabled = false;
let arCameraStream = null;
let arMaquetteScale = 1.0;
let arMaquetteYOffset = 0;
let arMaquetteRotY = 0;
let stereoCam = null;
let skyDomeMesh = null;
let pinBeacons3D = [];
let lightingPreset = 'day';      // day, sunset, night
let materialStyle = 'maquette';  // maquette, concrete, warm
let importedGlbModels = [];      // [{ id, name, format, b64, px, py, pz, ry, scale }]
let importedGlbGroup = null;

let floors = [{ name: 'Nivel 1', elevation: 0, height: 2.8, points: [], modules: [] }];
let activeFloorIdx = 0;
let showAllFloors3D = true;

function syncActiveFloorStore() {
    if (!Array.isArray(floors) || floors.length === 0) {
        floors = [{ name: 'Nivel 1', elevation: 0, height: 2.8, points: [], modules: [] }];
        activeFloorIdx = 0;
    }
    activeFloorIdx = Math.max(0, Math.min(floors.length - 1, activeFloorIdx));
    floors[activeFloorIdx].points = points;
    floors[activeFloorIdx].modules = modules;
}

function showToast(msg) {
    toastEl.textContent = msg;
    toastEl.style.opacity = '1';
    clearTimeout(window._toastTimer);
    window._toastTimer = setTimeout(() => { toastEl.style.opacity = '0'; }, 2300);
}

function setWallPreset(val) {
    document.getElementById('wallLength').value = val.toFixed(2);
}

function setRoomPreset(name) {
    document.getElementById('modLabel').value = name;
}

const _notifyQueue = [];
let _notifyBusy = false;

function flushNotifyQueue() {
    if (_notifyBusy || _notifyQueue.length === 0) return;
    _notifyBusy = true;
    const url = _notifyQueue.shift();
    try { window.location.href = url; } catch (e) { console.error(e); }
    setTimeout(() => {
        _notifyBusy = false;
        flushNotifyQueue();
    }, 35);
}

function notifyApp(action, params) {
    try {
        const q = Object.keys(params || {})
            .map(k => encodeURIComponent(k) + '=' + encodeURIComponent(params[k]))
            .join('&');
        _notifyQueue.push('archie://' + action + '?' + q + '&t=' + Date.now());
        flushNotifyQueue();
    } catch (e) { console.error(e); }
}

function computeStats() {
    syncActiveFloorStore();
    let wallMeters = 0;
    let wallSegments = 0;
    let roomArea = 0;
    let rooms = 0;
    let objects = 0;
    for (const fl of floors) {
        const fPts = fl.points || [];
        const fMods = fl.modules || [];
        for (const path of fPts) {
            for (let i = 0; i < path.length - 1; i++) {
                wallMeters += Math.hypot(path[i + 1].x - path[i].x, path[i + 1].y - path[i].y) / SCALE;
                wallSegments++;
            }
        }
        for (const m of fMods) {
            objects++;
            if ((m.type || 'room') === 'room') {
                rooms++;
                roomArea += ((m.w || 100) / SCALE) * ((m.h || 100) / SCALE);
            }
        }
    }
    if (roomArea <= 0 && wallSegments >= 3) {
        const b = planBounds();
        if (b) roomArea = ((b.maxX - b.minX) / SCALE) * ((b.maxY - b.minY) / SCALE);
    }
    return {
        area: roomArea.toFixed(1),
        walls: wallSegments,
        wallMeters: wallMeters.toFixed(1),
        rooms: rooms,
        objects: objects,
        floors: floors.length,
        activeFloor: activeFloorIdx + 1,
        canUndo: historyStack.length > 0 ? '1' : '0',
        canRedo: redoStack.length > 0 ? '1' : '0',
        dirty: isDirty ? '1' : '0'
    };
}

function emitStats() {
    if (isReadOnly) return;
    clearTimeout(window._statsTimer);
    window._statsTimer = setTimeout(() => {
        notifyApp('stats', computeStats());
    }, 90);
}

function pushHistory() {
    historyStack.push(JSON.stringify({ points, modules }));
    if (historyStack.length > 50) historyStack.shift();
    redoStack = [];
    isDirty = true;
    emitStats();
}

function resize() {
    const dpr = Math.min(window.devicePixelRatio || 1, 2);
    canvas.width = Math.floor(window.innerWidth * dpr);
    canvas.height = Math.floor(window.innerHeight * dpr);
    canvas.style.width = window.innerWidth + 'px';
    canvas.style.height = window.innerHeight + 'px';
    ctx.setTransform(dpr, 0, 0, dpr, 0, 0);
    draw2D();
    if (is3DInitialized && renderer && camera) {
        camera.aspect = window.innerWidth / Math.max(1, window.innerHeight);
        camera.updateProjectionMatrix();
        renderer.setSize(window.innerWidth, window.innerHeight);
    }
}
window.addEventListener('resize', resize);

function getWorldPos(clientX, clientY) {
    return { x: (clientX - offsetX) / zoom, y: (clientY - offsetY) / zoom };
}

function getSnappedPos(x, y) {
    activeGuides = [];
    const snapDist = 16 / zoom;
    let bestPoint = null;
    let bestD = snapDist;
    const check = (px, py, kind) => {
        const d = Math.hypot(x - px, y - py);
        if (d < bestD) { bestD = d; bestPoint = { x: px, y: py, kind }; }
    };

    const guideTol = 7 / zoom;
    let guideX = null, guideY = null;

    for (const path of points) {
        for (let i = 0; i < path.length; i++) {
            const p = path[i];
            check(p.x, p.y, 'vertex');
            if (Math.abs(x - p.x) < guideTol && guideX === null) guideX = p.x;
            if (Math.abs(y - p.y) < guideTol && guideY === null) guideY = p.y;
            if (i + 1 < path.length) {
                const midX = (p.x + path[i + 1].x) / 2;
                const midY = (p.y + path[i + 1].y) / 2;
                check(midX, midY, 'midpoint');
            }
        }
    }
    if (tempStartPoint) {
        check(tempStartPoint.x, tempStartPoint.y, 'vertex');
        if (Math.abs(x - tempStartPoint.x) < guideTol) guideX = tempStartPoint.x;
        if (Math.abs(y - tempStartPoint.y) < guideTol) guideY = tempStartPoint.y;
    }

    if (bestPoint) return bestPoint;

    let rx = x, ry = y;
    if (guideX !== null) { rx = guideX; activeGuides.push({ axis: 'x', value: guideX }); }
    if (guideY !== null) { ry = guideY; activeGuides.push({ axis: 'y', value: guideY }); }

    if (snapGridEnabled) {
        if (guideX === null) rx = Math.round(rx / GRID_STEP) * GRID_STEP;
        if (guideY === null) ry = Math.round(ry / GRID_STEP) * GRID_STEP;
        return { x: rx, y: ry, kind: 'grid' };
    }
    return (guideX !== null || guideY !== null) ? { x: rx, y: ry, kind: 'guide' } : null;
}

function applyOrtho(anchor, target) {
    if (!snapOrthogonal || !anchor) return target;
    const dx = Math.abs(target.x - anchor.x);
    const dy = Math.abs(target.y - anchor.y);
    return dx >= dy ? { x: target.x, y: anchor.y } : { x: anchor.x, y: target.y };
}

function simplifyPath(pts, tolerance) {
    if (pts.length <= 2) return pts;
    let dmax = 0, index = 0;
    const start = pts[0], end = pts[pts.length - 1];
    const dx = end.x - start.x, dy = end.y - start.y;
    const lenSq = dx * dx + dy * dy;
    for (let i = 1; i < pts.length - 1; i++) {
        let d;
        if (lenSq === 0) d = Math.hypot(pts[i].x - start.x, pts[i].y - start.y);
        else {
            const t = Math.max(0, Math.min(1, ((pts[i].x - start.x) * dx + (pts[i].y - start.y) * dy) / lenSq));
            d = Math.hypot(pts[i].x - (start.x + t * dx), pts[i].y - (start.y + t * dy));
        }
        if (d > dmax) { index = i; dmax = d; }
    }
    if (dmax > tolerance) {
        const rec1 = simplifyPath(pts.slice(0, index + 1), tolerance);
        const rec2 = simplifyPath(pts.slice(index), tolerance);
        return rec1.slice(0, -1).concat(rec2);
    }
    return [start, end];
}

function rectifyWallPath(rawPts) {
    if (!rawPts || rawPts.length < 2) return [];
    const tol = (snapOrthogonal ? 12 : 9) / Math.max(0.25, zoom);
    const simplified = simplifyPath(rawPts, tol).map(p => ({ x: p.x, y: p.y }));
    if (simplified.length < 2) return simplified;

    // Primer vértice ajustado a vértice existente o cuadrícula
    const startSnap = getSnappedPos(simplified[0].x, simplified[0].y);
    if (startSnap) { simplified[0].x = startSnap.x; simplified[0].y = startSnap.y; }

    // Rectificar tramos casi horizontales o verticales y alinear a cuadrícula / vértices
    const orthoCosTol = snapOrthogonal ? 0.45 : 0.22; // ~26° en Orto, ~12.7° automático
    for (let i = 1; i < simplified.length; i++) {
        const prev = simplified[i - 1];
        const cur = simplified[i];
        const dx = cur.x - prev.x;
        const dy = cur.y - prev.y;
        const len = Math.hypot(dx, dy);
        if (len < 1) continue;

        if (snapGridEnabled || snapOrthogonal) {
            if (Math.abs(dy) / len <= orthoCosTol) {
                cur.y = prev.y;
                if (snapGridEnabled) cur.x = Math.round(cur.x / GRID_STEP) * GRID_STEP;
            } else if (Math.abs(dx) / len <= orthoCosTol) {
                cur.x = prev.x;
                if (snapGridEnabled) cur.y = Math.round(cur.y / GRID_STEP) * GRID_STEP;
            } else if (snapGridEnabled) {
                cur.x = Math.round(cur.x / GRID_STEP) * GRID_STEP;
                cur.y = Math.round(cur.y / GRID_STEP) * GRID_STEP;
            }
        }

        const endSnap = getSnappedPos(cur.x, cur.y);
        if (endSnap && endSnap.kind !== 'grid') {
            cur.x = endSnap.x;
            cur.y = endSnap.y;
        }
    }

    // Cerrar lazo limpiamente si termina cerca del inicio
    const first = simplified[0];
    const last = simplified[simplified.length - 1];
    if (simplified.length >= 3 && Math.hypot(last.x - first.x, last.y - first.y) <= 22 / Math.max(0.25, zoom)) {
        last.x = first.x;
        last.y = first.y;
    }

    // Eliminar vértices duplicados consecutivos
    const clean = [simplified[0]];
    for (let i = 1; i < simplified.length; i++) {
        const prev = clean[clean.length - 1];
        if (Math.hypot(simplified[i].x - prev.x, simplified[i].y - prev.y) >= 3) {
            clean.push(simplified[i]);
        }
    }
    return clean;
}

function findNearestWallProjection(wx, wy, maxDistWorld) {
    let best = null, bestD = maxDistWorld;
    for (let pi = 0; pi < points.length; pi++) {
        const path = points[pi];
        for (let si = 0; si < path.length - 1; si++) {
            const p1 = path[si], p2 = path[si + 1];
            const dx = p2.x - p1.x, dy = p2.y - p1.y;
            const lenSq = dx * dx + dy * dy;
            if (lenSq < 1) continue;
            const t = Math.max(0, Math.min(1, ((wx - p1.x) * dx + (wy - p1.y) * dy) / lenSq));
            const projX = p1.x + t * dx, projY = p1.y + t * dy;
            const d = Math.hypot(wx - projX, wy - projY);
            if (d < bestD) {
                bestD = d;
                best = { x: projX, y: projY, angle: Math.atan2(dy, dx), pathIdx: pi, segIdx: si };
            }
        }
    }
    return best;
}

function hitTestModuleFiltered(wx, wy, wantRoomOnly, roomBorderInset = 0) {
    for (let i = modules.length - 1; i >= 0; i--) {
        const m = modules[i];
        const isRoom = (m.type || 'room') === 'room';
        if (isRoom !== wantRoomOnly) continue;
        const w = Math.max(12, (m.w || 100) - (isRoom ? roomBorderInset * 2 : 0));
        const h = Math.max(isRoom ? 12 : 24, (m.h || 100) - (isRoom ? roomBorderInset * 2 : 0));
        const cos = Math.cos(-(m.rotation || 0));
        const sin = Math.sin(-(m.rotation || 0));
        const lx = (wx - m.x) * cos - (wy - m.y) * sin;
        const ly = (wx - m.x) * sin + (wy - m.y) * cos;
        const pad = isRoom ? (roomBorderInset > 0 ? 0 : 4) : 10;
        if (Math.abs(lx) <= w / 2 + pad && Math.abs(ly) <= h / 2 + pad) return i;
    }
    return -1;
}

function hitTestModule(wx, wy) {
    // Priorizar elementos pequeños (puertas, ventanas, muebles, columnas) sobre habitaciones
    const smallHit = hitTestModuleFiltered(wx, wy, false);
    if (smallHit >= 0) return smallHit;
    return hitTestModuleFiltered(wx, wy, true);
}

function hitTestSuggestionPin(wx, wy) {
    if (!showSuggestionPins || suggestionPins.length === 0) return null;
    const origin = planOriginPx();
    const hitR = 20 / zoom;
    for (let i = suggestionPins.length - 1; i >= 0; i--) {
        const pin = suggestionPins[i];
        const px = origin.x + pin.x * SCALE;
        const py = origin.y + pin.y * SCALE;
        if (Math.hypot(wx - px, wy - py) <= hitR) return pin;
    }
    return null;
}

function planOriginPx() {
    let minX = Infinity, minY = Infinity;
    for (const path of points) {
        for (const p of path) { minX = Math.min(minX, p.x); minY = Math.min(minY, p.y); }
    }
    for (const m of modules) {
        minX = Math.min(minX, m.x - (m.w || 100) / 2);
        minY = Math.min(minY, m.y - (m.h || 100) / 2);
    }
    if (!isFinite(minX) || !isFinite(minY)) return { x: 0, y: 0 };
    return { x: minX, y: minY };
}

function planBounds() {
    let minX = Infinity, minY = Infinity, maxX = -Infinity, maxY = -Infinity;
    for (const path of points) {
        for (const p of path) {
            minX = Math.min(minX, p.x); minY = Math.min(minY, p.y);
            maxX = Math.max(maxX, p.x); maxY = Math.max(maxY, p.y);
        }
    }
    for (const m of modules) {
        const w = m.w || 100, h = m.h || 100;
        minX = Math.min(minX, m.x - w / 2); minY = Math.min(minY, m.y - h / 2);
        maxX = Math.max(maxX, m.x + w / 2); maxY = Math.max(maxY, m.y + h / 2);
    }
    if (!isFinite(minX)) return null;
    return { minX, minY, maxX, maxY };
}

function hitTestZone(wx, wy) {
    for (const wantRoom of [false, true]) {
        for (let i = modules.length - 1; i >= 0; i--) {
            const m = modules[i];
            const isRoom = (m.type || 'room') === 'room';
            if (isRoom !== wantRoom) continue;
            const w = m.w || 100;
            const h = Math.max(m.h || 100, 14);
            const cos = Math.cos(-(m.rotation || 0));
            const sin = Math.sin(-(m.rotation || 0));
            const lx = (wx - m.x) * cos - (wy - m.y) * sin;
            const ly = (wx - m.x) * sin + (wy - m.y) * cos;
            const pad = isRoom ? 0 : 10;
            if (Math.abs(lx) <= w / 2 + pad && Math.abs(ly) <= h / 2 + pad) return i;
        }
    }
    return -1;
}

function zoneNameFor(m) {
    const t = m.type || 'room';
    const names = {
        door: 'Puerta', window: 'Ventana', column: 'Columna', stairs: 'Escalera',
        sofa: 'Sofá', bed: 'Cama', table: 'Comedor', kitchen: 'Cocina', bath: 'Baño'
    };
    if (names[t]) return names[t];
    return (m.label && m.label.trim()) ? m.label.trim() : 'Espacio';
}

function roomPalette(label, dark) {
    const l = (label || '').toLowerCase();
    if (/cocin/.test(l)) return { fill: dark ? 'rgba(255,159,10,0.16)' : 'rgba(255,149,0,0.12)', stroke: '#FF9500', floor3d: 0xD6D3CD };
    if (/bañ|bano|aseo/.test(l)) return { fill: dark ? 'rgba(90,200,250,0.16)' : 'rgba(50,173,230,0.13)', stroke: '#32ADE6', floor3d: 0xCBD5E1 };
    if (/dorm|hab|recam|cuart/.test(l)) return { fill: dark ? 'rgba(175,82,222,0.16)' : 'rgba(175,82,222,0.11)', stroke: '#AF52DE', floor3d: 0xD8C3A5 };
    if (/terraz|patio|jard|balc/.test(l)) return { fill: dark ? 'rgba(48,209,88,0.16)' : 'rgba(52,199,89,0.12)', stroke: '#34C759', floor3d: 0xB8C5B2 };
    if (/ofic|estud/.test(l)) return { fill: dark ? 'rgba(94,92,230,0.16)' : 'rgba(88,86,214,0.11)', stroke: '#5856D6', floor3d: 0xC9C2B8 };
    return { fill: dark ? 'rgba(10,132,255,0.14)' : 'rgba(0,122,255,0.10)', stroke: dark ? '#0A84FF' : '#007AFF', floor3d: 0xDECBB1 };
}

function defaultModuleSpec(type) {
    switch (type) {
        case 'door': return { w: 45, h: 14, label: '' };
        case 'window': return { w: 65, h: 14, label: '' };
        case 'column': return { w: 20, h: 20, label: 'Columna' };
        case 'stairs': return { w: 120, h: 65, label: 'Escalera' };
        case 'sofa': return { w: 105, h: 48, label: 'Sofá' };
        case 'bed': return { w: 95, h: 105, label: 'Cama' };
        case 'table': return { w: 90, h: 55, label: 'Comedor' };
        case 'kitchen': return { w: 130, h: 36, label: 'Cocina' };
        case 'bath': return { w: 90, h: 70, label: 'Baño' };
        default: return { w: 180, h: 150, label: 'Espacio ' + (modules.filter(m => (m.type || 'room') === 'room').length + 1) };
    }
}

function handleReadOnlyTap(clientX, clientY) {
    const wp = getWorldPos(clientX, clientY);
    const origin = planOriginPx();
    let name = null, type = 'point';
    const idx = hitTestZone(wp.x, wp.y);
    if (idx >= 0) {
        const m = modules[idx];
        name = zoneNameFor(m);
        type = m.type || 'room';
        highlightedZone = { idx: idx, wx: wp.x, wy: wp.y };
    } else if (pickMode) {
        const nearWall = findNearestWallProjection(wp.x, wp.y, 28 / zoom);
        name = nearWall ? 'Muro' : 'Zona del plano';
        type = nearWall ? 'wall' : 'point';
        highlightedZone = { idx: -1, wx: wp.x, wy: wp.y };
    } else {
        return;
    }
    draw2D();
    notifyApp('zone', {
        name: name, type: type,
        x: ((wp.x - origin.x) / SCALE).toFixed(2),
        y: ((wp.y - origin.y) / SCALE).toFixed(2)
    });
}

