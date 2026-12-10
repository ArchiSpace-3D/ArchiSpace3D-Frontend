// ==================== API INTEROP MAUI ====================
window.setTheme = function(dark) {
    isDarkTheme = !!dark;
    document.body.classList.toggle('dark', isDarkTheme);
    draw2D();
    if (is3DInitialized && is3DActive) build3DScene();
};

window.setReadOnly = function(readOnly) {
    isReadOnly = !!readOnly;
    if (isReadOnly) mode = 'pan';
    draw2D();
    if (typeof renderFloorBar === 'function') renderFloorBar();
};

window.setPickMode = function(enabled) {
    pickMode = !!enabled;
    document.body.classList.toggle('pick', pickMode);
    if (!pickMode) highlightedZone = null;
    draw2D();
};

window.setSuggestionPinsBase64 = function(b64) {
    try {
        const binary = atob(b64);
        const bytes = new Uint8Array(binary.length);
        for (let i = 0; i < binary.length; i++) bytes[i] = binary.charCodeAt(i);
        suggestionPins = JSON.parse(new TextDecoder('utf-8').decode(bytes)) || [];
        draw2D();
    } catch (e) { suggestionPins = []; }
};

window.toggleSuggestionPins = function(enabled) {
    showSuggestionPins = !!enabled;
    draw2D();
    showToast(showSuggestionPins ? "Pines de sugerencias visibles" : "Pines de sugerencias ocultos");
};

window.setModuleType = function(type) {
    currentModuleType = type || 'room';
    window.switchMode('modules');
};

window.toggleOrtho = function(enabled) {
    snapOrthogonal = !!enabled;
    showToast(snapOrthogonal ? "Modo Orto 90° activado" : "Modo Orto desactivado");
};

window.toggleGridSnap = function(enabled) {
    snapGridEnabled = !!enabled;
    showToast(snapGridEnabled ? "Ajuste a cuadrícula (0.25 m) activo" : "Ajuste libre sin cuadrícula");
};

window.switchMode = function(newMode) {
    if (isReadOnly && newMode !== 'pan') return;
    mode = newMode;
    tempStartPoint = null; tempEndPoint = null;
    rectStart = null; rectEnd = null;
    if (newMode !== 'measure') { measureA = null; measureB = null; }
    currentSnapPoint = null; activeGuides = [];
    draw2D();
};

window.fitToScreen = function() {
    if (is3DActive && is3DInitialized && camera && controls) {
        window.setCameraPreset('perspective');
        return;
    }
    const b = planBounds();
    if (!b) {
        offsetX = 0; offsetY = 0; zoom = 1.0;
        draw2D();
        return;
    }
    const padX = 76, padTop = 130, padBottom = 235;
    const availW = Math.max(120, window.innerWidth - padX * 2);
    const availH = Math.max(120, window.innerHeight - padTop - padBottom);
    const planW = Math.max(60, b.maxX - b.minX);
    const planH = Math.max(60, b.maxY - b.minY);
    zoom = Math.max(0.28, Math.min(2.2, Math.min(availW / planW, availH / planH)));
    const cx = (b.minX + b.maxX) / 2, cy = (b.minY + b.maxY) / 2;
    offsetX = window.innerWidth / 2 - cx * zoom;
    offsetY = padTop + availH / 2 - cy * zoom;
    draw2D();
};

window.setPageActive = function(active) {
    isRenderPaused = !active;
    if (isRenderPaused) {
        if (typeof stopVrMove === 'function') stopVrMove();
        if (vrWalkEnabled) window.toggleVrWalkMode(false);
        stop3DLoop();
        if (arCameraEnabled) stopArCameraFeed();
        if (vrState.listenerBound) {
            window.removeEventListener('deviceorientation', onVrDeviceOrientation);
            vrState.listenerBound = false;
        }
    } else if (is3DActive && is3DInitialized) {
        if (arCameraEnabled) startArCameraFeed();
        if (vrWalkEnabled && !vrState.listenerBound) {
            vrState.anchorYaw = null; vrState.liveQuat = null; vrState.lastNativeMs = 0;
            window.addEventListener('deviceorientation', onVrDeviceOrientation);
            vrState.listenerBound = true;
        }
        start3DLoop();
        if (renderer && scene && camera) renderer.render(scene, camera);
    } else {
        draw2D();
    }
};

window.toggleArCameraMode = async function(enabled) {
    arCameraEnabled = !!enabled;
    const arHud = document.getElementById('ar-hud');
    if (arCameraEnabled) {
        if (!is3DActive) {
            window.switchCameraMode(true);
            await new Promise(r => setTimeout(r, 150));
        }
        const ok = await startArCameraFeed();
        if (!ok) {
            arCameraEnabled = false;
            if (arHud) arHud.style.display = 'none';
            return;
        }
        if (arHud) arHud.style.display = vrWalkEnabled ? 'none' : 'flex';
        applyArMaquetteTransform();
        if (is3DInitialized) configure3DLighting();
        start3DLoop();
        render3DFrame();
        showToast("Modo Cámara AR activo");
    } else {
        if (arHud) arHud.style.display = 'none';
        stopArCameraFeed();
        applyArMaquetteTransform();
        if (is3DInitialized) configure3DLighting();
        render3DFrame();
        showToast("Cámara AR desactivada");
    }
};

window.toggleVrWalkMode = function(enabled) {
    vrWalkEnabled = !!enabled;
    const hud = document.getElementById('vr-hud');
    const roomsHud = document.getElementById('vr-rooms');
    const arHud = document.getElementById('ar-hud');
    const div = document.getElementById('vr-stereo-divider');
    if (vrWalkEnabled) {
        if (!is3DActive) window.switchCameraMode(true);
        loadThreeJs(() => {
            if (!is3DInitialized) init3D();
            autoOrbitEnabled = false;
            cutawayEnabled = false;
            build3DScene();

            const bounds = getPlanCentroid();
            const startFloor = (Array.isArray(floors) && floors[activeFloorIdx]) ? floors[activeFloorIdx] : { elevation: 0, modules };
            const sMods = startFloor.modules || modules;
            const firstRoom = sMods.find(m => (m.type || 'room') === 'room');
            let startX = firstRoom ? (firstRoom.x - bounds.cx) : 0;
            let startZ = firstRoom ? (firstRoom.y - bounds.cy) : bounds.radius * 0.4;
            vrState.activeFloorIdx = activeFloorIdx || 0;
            vrState.floorY = (startFloor.elevation || 0) * SCALE;
            if (typeof hitsSolidWall === 'function' && hitsSolidWall(startX, startZ)) {
                startZ += 36;
                if (hitsSolidWall(startX, startZ)) startZ -= 72;
            }
            camera.fov = 68;
            camera.updateProjectionMatrix();
            camera.position.set(startX, vrState.floorY + 82, startZ);
            aimCameraAtBestPortal(startX, startZ, bounds, sMods);
            updateVrCameraOrientation();

            if (controls) { controls.autoRotate = false; controls.enabled = false; }
            if (!vrState.listenerBound) {
                window.addEventListener('deviceorientation', onVrDeviceOrientation);
                vrState.listenerBound = true;
            }
            if (arHud) arHud.style.display = 'none';
            const fbar = document.getElementById('floor-bar');
            if (fbar) fbar.style.display = 'none';
            if (hud) hud.style.display = 'flex';
            if (roomsHud) { renderVrRoomChips(); roomsHud.style.display = 'flex'; }
            if (typeof updateVrGyroBadge === 'function') updateVrGyroBadge();
            if (div) div.style.display = vrStereoEnabled ? 'block' : 'none';
            start3DLoop();
            render3DFrame();
            showToast("Recorrido VR 1ª persona (1.65 m)");
        });
    } else {
        if (typeof stopVrMove === 'function') stopVrMove();
        if (hud) hud.style.display = 'none';
        if (roomsHud) roomsHud.style.display = 'none';
        if (div) div.style.display = 'none';
        const badge = document.getElementById('vr-gyro-badge');
        if (badge) badge.style.display = 'none';
        if (vrStereoEnabled) window.toggleVrStereo(false);
        if (vrFullscreenEnabled) window.toggleVrFullscreen(false);
        if (typeof renderFloorBar === 'function') renderFloorBar();
        if (arHud) arHud.style.display = arCameraEnabled ? 'flex' : 'none';
        if (vrState.listenerBound) {
            window.removeEventListener('deviceorientation', onVrDeviceOrientation);
            vrState.listenerBound = false;
        }
        vrState.anchorYaw = null;
        vrState.anchorFlat = false;
        vrState.liveQuat = null;
        vrState.lastNativeMs = 0;
        if (camera) { camera.fov = 46; camera.updateProjectionMatrix(); }
        if (controls) controls.enabled = true;
        if (is3DInitialized && is3DActive) {
            build3DScene();
            window.setCameraPreset('perspective');
        }
        render3DFrame();
        showToast("Vista Maqueta 3D restaurada");
    }
};

window.switchCameraMode = function(is3D) {
    const container = document.getElementById('three-container');
    const canvasContainer = document.getElementById('canvas-container');
    measureDialog.style.display = 'none';
    notifyApp('dialog', { open: '0' });
    is3DActive = !!is3D;
    if (is3DActive) {
        loadThreeJs(() => {
            canvasContainer.style.display = 'none';
            container.style.display = 'block';
            if (!is3DInitialized) init3D();
            build3DScene();
            if (!vrWalkEnabled) window.setCameraPreset('perspective');
            start3DLoop();
            if (typeof renderFloorBar === 'function') renderFloorBar();
        }, () => {
            is3DActive = false;
            showToast("Se requiere conexión a internet para el motor 3D");
        });
    } else {
        if (vrWalkEnabled) window.toggleVrWalkMode(false);
        if (arCameraEnabled) {
            arCameraEnabled = false;
            stopArCameraFeed();
            const ah = document.getElementById('ar-hud');
            if (ah) ah.style.display = 'none';
            if (typeof applyArMaquetteTransform === 'function') applyArMaquetteTransform();
        }
        stop3DLoop();
        canvasContainer.style.display = 'block';
        container.style.display = 'none';
        if (typeof renderFloorBar === 'function') renderFloorBar();
        draw2D();
    }
};

window.setCameraPreset = function(preset) {
    if (!is3DInitialized || !camera || !controls) return;
    const b = getPlanCentroid();
    const r = Math.max(240, b.radius * 1.45);
    if (preset === 'top') {
        camera.position.set(0, r * 1.65, 10);
        showToast("Vista Zenital (Maqueta)");
    } else if (preset === 'front') {
        camera.position.set(0, r * 0.42, r * 1.35);
        showToast("Vista Fachada Frontal");
    } else {
        camera.position.set(r * 0.85, r * 0.92, r * 0.95);
    }
    controls.target.set(0, cutawayEnabled ? 20 : 42, 0);
    controls.update();
};

window.toggleAutoOrbit = function(enabled) {
    autoOrbitEnabled = !!enabled;
    if (controls) controls.autoRotate = autoOrbitEnabled;
    showToast(autoOrbitEnabled ? "Auto-órbita 3D activada" : "Auto-órbita pausada");
};

window.toggleCutaway = function(enabled) {
    cutawayEnabled = !!enabled;
    if (is3DActive) build3DScene();
    showToast(cutawayEnabled ? "Modo Corte Maqueta (1.3 m)" : "Altura Real de Muros (2.8 m)");
};

window.cycleLightingPreset = function() {
    const order = ['day', 'sunset', 'night'];
    const labels = { day: 'Iluminación: Estudio Día', sunset: 'Iluminación: Atardecer', night: 'Iluminación: Noche' };
    lightingPreset = order[(order.indexOf(lightingPreset) + 1) % order.length];
    if (is3DActive) build3DScene();
    showToast(labels[lightingPreset]);
};

window.cycleMaterialStyle = function() {
    const order = ['maquette', 'concrete', 'warm'];
    const labels = { maquette: 'Acabado: Maqueta Blanca', concrete: 'Acabado: Concreto Moderno', warm: 'Acabado: Cálido Minimalista' };
    materialStyle = order[(order.indexOf(materialStyle) + 1) % order.length];
    if (is3DActive) build3DScene();
    showToast(labels[materialStyle]);
};

window.exportSnapshotBase64 = function() {
    try {
        if (is3DActive && renderer && scene && camera) {
            renderer.render(scene, camera);
            return renderer.domElement.toDataURL('image/png');
        }
        return canvas.toDataURL('image/png');
    } catch (e) {
        console.error(e);
        return '';
    }
};

window.undoLastAction = function() {
    if (isReadOnly) return;
    if (tempStartPoint) { tempStartPoint = null; tempEndPoint = null; draw2D(); return; }
    if (historyStack.length > 0) {
        try {
            redoStack.push(JSON.stringify({ points, modules }));
            const prev = JSON.parse(historyStack.pop());
            points = prev.points || [];
            modules = prev.modules || [];
            draw2D();
            if (is3DActive) build3DScene();
            showToast("Deshecho");
            emitStats();
        } catch (e) { console.error(e); }
    }
};

window.redoLastAction = function() {
    if (isReadOnly || redoStack.length === 0) return;
    try {
        historyStack.push(JSON.stringify({ points, modules }));
        const next = JSON.parse(redoStack.pop());
        points = next.points || [];
        modules = next.modules || [];
        draw2D();
        if (is3DActive) build3DScene();
        showToast("Rehecho");
        emitStats();
    } catch (e) { console.error(e); }
};

function renderFloorBar() {
    const bar = document.getElementById('floor-bar');
    if (!bar) return;
    if (vrWalkEnabled || (isReadOnly && (!Array.isArray(floors) || floors.length <= 1))) {
        bar.style.display = 'none';
        return;
    }
    bar.style.display = 'flex';
    bar.innerHTML = '';
    floors.forEach((fl, idx) => {
        const b = document.createElement('button');
        b.className = 'floor-chip' + (idx === activeFloorIdx ? ' active' : '');
        b.textContent = fl.name || `N${idx + 1}`;
        b.onclick = () => window.switchFloor(idx);
        bar.appendChild(b);
    });
    if (!isReadOnly && floors.length < 4) {
        const addBtn = document.createElement('button');
        addBtn.className = 'floor-chip floor-chip-add';
        addBtn.textContent = '+ Piso';
        addBtn.onclick = () => window.addFloor();
        bar.appendChild(addBtn);
    }
    if (is3DActive && floors.length > 1) {
        const modeBtn = document.createElement('button');
        modeBtn.className = 'floor-chip floor-chip-3d';
        modeBtn.textContent = showAllFloors3D ? 'Edificio' : 'Solo Piso';
        modeBtn.onclick = () => window.toggleAllFloors3D();
        bar.appendChild(modeBtn);
    }
}

window.switchFloor = function(idx) {
    if (!Array.isArray(floors) || idx < 0 || idx >= floors.length) return;
    syncActiveFloorStore();
    activeFloorIdx = idx;
    points = floors[activeFloorIdx].points || [];
    modules = floors[activeFloorIdx].modules || [];
    historyStack = []; redoStack = [];
    tempStartPoint = null; tempEndPoint = null;
    draggingModuleIndex = -1;
    renderFloorBar();
    draw2D();
    if (is3DActive) build3DScene();
    emitStats();
    showToast(`${floors[activeFloorIdx].name} activo`);
};

window.addFloor = function(customName) {
    if (isReadOnly || floors.length >= 4) return;
    syncActiveFloorStore();
    const prev = floors[floors.length - 1];
    const nextIdx = floors.length + 1;
    const elev = Number(((prev.elevation || 0) + (prev.height || 2.8) + 0.15).toFixed(2));
    const name = customName || (nextIdx === 4 ? 'Cubierta' : `Nivel ${nextIdx}`);
    // Copiar solo contorno exterior como guía inicial limpia para alinear el piso superior
    const copiedPerimeter = (prev.points && prev.points.length > 0 && prev.points[0].length >= 4)
        ? [prev.points[0].map(p => ({ x: p.x, y: p.y }))]
        : [];
    floors.push({ name, elevation: elev, height: 2.75, points: copiedPerimeter, modules: [] });
    isDirty = true;
    window.switchFloor(floors.length - 1);
};

window.toggleAllFloors3D = function() {
    showAllFloors3D = !showAllFloors3D;
    renderFloorBar();
    if (is3DActive) build3DScene();
    showToast(showAllFloors3D ? 'Vista edificio completo' : `Aislado: ${floors[activeFloorIdx].name}`);
};

window.setImportedGlbModelsBase64 = function(b64) {
    try {
        const binary = atob(b64);
        const bytes = new Uint8Array(binary.length);
        for (let i = 0; i < binary.length; i++) bytes[i] = binary.charCodeAt(i);
        importedGlbModels = JSON.parse(new TextDecoder('utf-8').decode(bytes)) || [];
        if (is3DInitialized && is3DActive) renderImportedGlbModels();
    } catch (e) { importedGlbModels = []; }
};

window.loadData = function(jsonString) {
    try {
        if (!jsonString) return;
        const parsed = typeof jsonString === 'string' ? JSON.parse(jsonString) : jsonString;
        if (Array.isArray(parsed)) {
            floors = [{ name: 'Nivel 1', elevation: 0, height: 2.8, points: [], modules: [] }];
            activeFloorIdx = 0;
        } else if (Array.isArray(parsed.floors) && parsed.floors.length > 0) {
            floors = parsed.floors.map((f, idx) => ({
                name: f.name || `Nivel ${idx + 1}`,
                elevation: typeof f.elevation === 'number' ? f.elevation : Number((idx * 2.95).toFixed(2)),
                height: typeof f.height === 'number' ? f.height : 2.8,
                points: Array.isArray(f.points) ? f.points : [],
                modules: Array.isArray(f.modules) ? f.modules : []
            }));
            activeFloorIdx = (typeof parsed.activeFloor === 'number' && parsed.activeFloor >= 0 && parsed.activeFloor < floors.length)
                ? parsed.activeFloor : 0;
        } else {
            floors = [{
                name: 'Nivel 1',
                elevation: 0,
                height: 2.8,
                points: parsed.points || [],
                modules: parsed.modules || []
            }];
            activeFloorIdx = 0;
        }
        points = floors[activeFloorIdx].points;
        modules = floors[activeFloorIdx].modules;
        historyStack = []; redoStack = []; isDirty = false;
        highlightedZone = null; tempStartPoint = null; tempEndPoint = null;
        measureA = null; measureB = null;
        renderFloorBar();
        window.fitToScreen();
        if (is3DActive) build3DScene();
        emitStats();
    } catch (e) { console.error('Error al cargar plano:', e); }
};

window.loadDataBase64 = function(b64) {
    try {
        const binary = atob(b64);
        const bytes = new Uint8Array(binary.length);
        for (let i = 0; i < binary.length; i++) bytes[i] = binary.charCodeAt(i);
        window.loadData(new TextDecoder('utf-8').decode(bytes));
    } catch (e) { console.error('Error decodificando plano:', e); }
};

window.clearCanvas = function(keepHistory) {
    if (keepHistory && (points.length > 0 || modules.length > 0)) {
        pushHistory();
    } else {
        historyStack = []; redoStack = []; isDirty = false;
        offsetX = 0; offsetY = 0; zoom = 1.0;
    }
    points = []; modules = [];
    if (!keepHistory) {
        floors = [{ name: 'Nivel 1', elevation: 0, height: 2.8, points: [], modules: [] }];
        activeFloorIdx = 0;
    } else {
        syncActiveFloorStore();
    }
    highlightedZone = null; tempStartPoint = null; tempEndPoint = null;
    measureA = null; measureB = null;
    renderFloorBar();
    draw2D();
    if (is3DActive) build3DScene();
    emitStats();
};

window.getExportData = function() {
    syncActiveFloorStore();
    if (floors.length <= 1) {
        return JSON.stringify({ points: floors[0].points, modules: floors[0].modules });
    }
    return JSON.stringify({
        activeFloor: activeFloorIdx,
        floors: floors,
        points: floors[0].points,
        modules: floors[0].modules
    });
};

window.markSaved = function() {
    isDirty = false;
    emitStats();
};

window.hasUnsavedChanges = function() {
    return !!isDirty;
};

resize();
if (typeof requestAnimationFrame === 'function') requestAnimationFrame(resize);
setTimeout(resize, 120);
if (typeof renderFloorBar === 'function') renderFloorBar();
notifyApp('ready', { ok: '1' });
