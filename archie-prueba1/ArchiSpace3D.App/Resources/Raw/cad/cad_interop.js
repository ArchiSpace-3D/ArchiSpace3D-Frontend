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
            window.setCameraPreset('perspective');
        }, () => {
            is3DActive = false;
            showToast("Se requiere conexión a internet para el motor 3D");
        });
    } else {
        canvasContainer.style.display = 'block';
        container.style.display = 'none';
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
    return lightingPreset;
};

window.cycleMaterialStyle = function() {
    const order = ['maquette', 'concrete', 'warm'];
    const labels = { maquette: 'Acabado: Maqueta Blanca', concrete: 'Acabado: Concreto Moderno', warm: 'Acabado: Cálido Minimalista' };
    materialStyle = order[(order.indexOf(materialStyle) + 1) % order.length];
    if (is3DActive) build3DScene();
    showToast(labels[materialStyle]);
    return materialStyle;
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

window.loadData = function(jsonString) {
    try {
        if (!jsonString) return;
        const parsed = typeof jsonString === 'string' ? JSON.parse(jsonString) : jsonString;
        if (Array.isArray(parsed)) { points = []; modules = []; }
        else { points = parsed.points || []; modules = parsed.modules || []; }
        historyStack = []; redoStack = []; isDirty = false;
        highlightedZone = null; tempStartPoint = null; tempEndPoint = null;
        measureA = null; measureB = null;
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

window.clearCanvas = function() {
    points = []; modules = []; historyStack = []; redoStack = []; isDirty = false;
    highlightedZone = null; tempStartPoint = null; tempEndPoint = null;
    measureA = null; measureB = null; offsetX = 0; offsetY = 0; zoom = 1.0;
    draw2D();
    if (is3DActive) build3DScene();
    emitStats();
};

window.getExportData = function() {
    return JSON.stringify({ points: points, modules: modules });
};

window.markSaved = function() {
    isDirty = false;
    emitStats();
};

window.hasUnsavedChanges = function() {
    return !!isDirty;
};

resize();
