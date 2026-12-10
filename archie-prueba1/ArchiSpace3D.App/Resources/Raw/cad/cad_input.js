// ==================== EVENTOS TÁCTILES / PUNTERO ====================
let wallPressStartScreen = null;

canvas.addEventListener('touchmove', (e) => {
    if (measureDialog.style.display !== 'block' && e.cancelable) e.preventDefault();
}, { passive: false });

canvas.addEventListener('pointerdown', (e) => {
    if (measureDialog.style.display === 'block') return;
    activePointers.set(e.pointerId, { x: e.clientX, y: e.clientY });

    if (activePointers.size === 2) {
        multiTouchGesture = true;
        isDrawing = false;
        draggingModuleIndex = -1;
        rectStart = null; rectEnd = null;
        wallPressStartScreen = null;
        const pts = Array.from(activePointers.values());
        lastPinchDist = Math.hypot(pts[0].x - pts[1].x, pts[0].y - pts[1].y);
        lastPinchCenter = { x: (pts[0].x + pts[1].x) / 2, y: (pts[0].y + pts[1].y) / 2 };
        return;
    }
    if (activePointers.size > 1) return;

    try { if (canvas.setPointerCapture) canvas.setPointerCapture(e.pointerId); } catch (_) {}
    panStartScreen = { x: e.clientX, y: e.clientY };

    const wp = getWorldPos(e.clientX, e.clientY);

    // Arquitecto: tocar un pin de sugerencia del cliente
    if (!isReadOnly && mode === 'pan') {
        const pin = hitTestSuggestionPin(wp.x, wp.y);
        if (pin) {
            notifyApp('pin', { id: pin.id, zona: pin.zona, texto: pin.texto, estado: pin.estado, img: pin.imagenUrl || '' });
            return;
        }
    }

    if (isReadOnly || mode === 'pan') {
        panInitialOffset = { x: offsetX, y: offsetY };
        if (!isReadOnly) {
            // Priorizar objetos pequeños; limitar exclusión de muro en zooms alejados para poder arrastrar cuartos pequeños
            let hitMod = hitTestModuleFiltered(wp.x, wp.y, false);
            if (hitMod < 0) {
                const wallTol = Math.min(16, 10 / Math.max(0.25, zoom));
                const roomInset = Math.min(12, 8 / Math.max(0.25, zoom));
                if (!findNearestWallProjection(wp.x, wp.y, wallTol)) {
                    hitMod = hitTestModuleFiltered(wp.x, wp.y, true, roomInset);
                }
            }
            if (hitMod >= 0) {
                draggingModuleIndex = hitMod;
                moduleMovedDuringDrag = false;
                dragModuleOffset = { x: wp.x - modules[hitMod].x, y: wp.y - modules[hitMod].y };
                pushHistory();
                return;
            }
        }
        isDrawing = true;
        return;
    }

    const snapped = getSnappedPos(wp.x, wp.y);
    const finalPos = snapped || wp;

    if (mode === 'measure') {
        if (!measureA || measureB) {
            measureA = { x: finalPos.x, y: finalPos.y };
            measureB = null;
        } else {
            const target = applyOrtho(measureA, finalPos);
            measureB = { x: target.x, y: target.y };
            const dist = (Math.hypot(measureB.x - measureA.x, measureB.y - measureA.y) / SCALE).toFixed(2);
            showToast(`Medición: ${dist} m`);
            notifyApp('measure', { dist });
        }
        draw2D();
        return;
    }

    if (mode === 'rect') {
        rectStart = { x: finalPos.x, y: finalPos.y };
        rectEnd = { x: finalPos.x, y: finalPos.y };
        isDrawing = true;
        draw2D();
        return;
    }

    if (mode === 'modules') {
        pushHistory();
        let placeX = finalPos.x, placeY = finalPos.y, rot = 0;
        if (currentModuleType === 'door' || currentModuleType === 'window') {
            const nearWall = findNearestWallProjection(wp.x, wp.y, 48 / zoom);
            if (nearWall) {
                placeX = nearWall.x;
                placeY = nearWall.y;
                rot = nearWall.angle;
            }
        }
        const spec = defaultModuleSpec(currentModuleType);
        modules.push({
            x: placeX, y: placeY, w: spec.w, h: spec.h,
            type: currentModuleType, label: spec.label, rotation: rot
        });
        draw2D();
        showToast(`${zoneNameFor({ type: currentModuleType, label: spec.label })} colocado`);
        emitStats();
        return;
    }

    if (mode === 'walls') {
        wallPressStartScreen = { x: e.clientX, y: e.clientY };
        if (!tempStartPoint) {
            tempStartPoint = { x: finalPos.x, y: finalPos.y };
            tempEndPoint = null;
            draw2D();
        } else {
            let endCandidate = applyOrtho(tempStartPoint, finalPos);
            const snapEnd = getSnappedPos(endCandidate.x, endCandidate.y);
            if (snapEnd && !snapOrthogonal) endCandidate = snapEnd;

            tempEndPoint = { x: endCandidate.x, y: endCandidate.y };
            wallPressStartScreen = null;
            const currentLength = Math.max(0.1, Math.hypot(tempEndPoint.x - tempStartPoint.x, tempEndPoint.y - tempStartPoint.y) / SCALE).toFixed(2);
            openWallDialog("Crear Muro", currentLength, -1, -1);
        }
        return;
    }

    if (mode === 'freehand') {
        isDrawing = true;
        currentPath = [{ x: finalPos.x, y: finalPos.y }];
        draw2D();
    }
});

let _draw2DRafPending = false;
function scheduleDraw2D() {
    if (typeof requestAnimationFrame !== 'function') { draw2D(); return; }
    if (_draw2DRafPending) return;
    _draw2DRafPending = true;
    requestAnimationFrame(() => {
        _draw2DRafPending = false;
        draw2D();
    });
}

canvas.addEventListener('pointermove', (e) => {
    if (measureDialog.style.display === 'block') return;
    if (activePointers.has(e.pointerId)) {
        activePointers.set(e.pointerId, { x: e.clientX, y: e.clientY });
    }

    if (activePointers.size === 2) {
        const pts = Array.from(activePointers.values());
        const newDist = Math.hypot(pts[0].x - pts[1].x, pts[0].y - pts[1].y);
        const newCenter = { x: (pts[0].x + pts[1].x) / 2, y: (pts[0].y + pts[1].y) / 2 };

        if (lastPinchCenter && lastPinchDist > 5) {
            offsetX += (newCenter.x - lastPinchCenter.x);
            offsetY += (newCenter.y - lastPinchCenter.y);
            const oldZoom = zoom;
            zoom = Math.max(0.22, Math.min(4.5, zoom * (newDist / lastPinchDist)));
            const zoomRatio = zoom / oldZoom;
            offsetX = newCenter.x - (newCenter.x - offsetX) * zoomRatio;
            offsetY = newCenter.y - (newCenter.y - offsetY) * zoomRatio;
            scheduleDraw2D();
        }
        lastPinchCenter = newCenter;
        lastPinchDist = newDist;
        return;
    }
    if (activePointers.size > 1) return;

    const wp = getWorldPos(e.clientX, e.clientY);

    if (draggingModuleIndex >= 0 && !isReadOnly) {
        if (Math.hypot(e.clientX - panStartScreen.x, e.clientY - panStartScreen.y) > 6) {
            moduleMovedDuringDrag = true;
        }
        const m = modules[draggingModuleIndex];
        let nx = wp.x - dragModuleOffset.x;
        let ny = wp.y - dragModuleOffset.y;
        if (m.type === 'door' || m.type === 'window') {
            const nearWall = findNearestWallProjection(nx, ny, 38 / zoom);
            if (nearWall) { nx = nearWall.x; ny = nearWall.y; m.rotation = nearWall.angle; }
        } else if (snapGridEnabled) {
            nx = Math.round(nx / GRID_STEP) * GRID_STEP;
            ny = Math.round(ny / GRID_STEP) * GRID_STEP;
        }
        m.x = nx; m.y = ny;
        scheduleDraw2D();
        return;
    }

    if ((isReadOnly || mode === 'pan') && isDrawing) {
        offsetX = panInitialOffset.x + (e.clientX - panStartScreen.x);
        offsetY = panInitialOffset.y + (e.clientY - panStartScreen.y);
        scheduleDraw2D();
        return;
    }

    currentSnapPoint = getSnappedPos(wp.x, wp.y);

    if (mode === 'rect' && isDrawing && rectStart) {
        const target = currentSnapPoint || wp;
        rectEnd = { x: target.x, y: target.y };
        scheduleDraw2D();
        return;
    }

    if (mode === 'walls' && tempStartPoint && measureDialog.style.display !== 'block') {
        let target = applyOrtho(tempStartPoint, wp);
        if (currentSnapPoint && !snapOrthogonal) target = currentSnapPoint;
        tempEndPoint = { x: target.x, y: target.y };
        scheduleDraw2D();
        return;
    }

    if (mode === 'freehand' && isDrawing) {
        let target = wp;
        if (snapGridEnabled) {
            target = {
                x: Math.round(target.x / GRID_STEP) * GRID_STEP,
                y: Math.round(target.y / GRID_STEP) * GRID_STEP
            };
        }
        if (currentSnapPoint && currentSnapPoint.kind !== 'grid') target = currentSnapPoint;
        const last = currentPath[currentPath.length - 1];
        if (!last || Math.hypot(target.x - last.x, target.y - last.y) >= 4 / zoom) {
            currentPath.push({ x: target.x, y: target.y });
            scheduleDraw2D();
        }
    }
});

canvas.addEventListener('pointerup', (e) => {
    try { if (canvas.releasePointerCapture) canvas.releasePointerCapture(e.pointerId); } catch (_) {}
    const wasMultiTouch = multiTouchGesture;
    activePointers.delete(e.pointerId);
    if (activePointers.size === 0) multiTouchGesture = false;
    if (activePointers.size < 2) { lastPinchCenter = null; lastPinchDist = null; }
    if (measureDialog.style.display === 'block') return;

    const movedScreen = Math.hypot(e.clientX - panStartScreen.x, e.clientY - panStartScreen.y);

    if (draggingModuleIndex >= 0) {
        const idx = draggingModuleIndex;
        draggingModuleIndex = -1;
        if (!moduleMovedDuringDrag) {
            historyStack.pop();
            openModuleDialog(idx);
        } else {
            emitStats();
        }
        draw2D();
        return;
    }

    if (wasMultiTouch) {
        isDrawing = false;
        draggingModuleIndex = -1;
        rectStart = null; rectEnd = null;
        wallPressStartScreen = null;
        currentPath = []; currentSnapPoint = null; activeGuides = [];
        draw2D();
        return;
    }

    if (isReadOnly || mode === 'pan') {
        isDrawing = false;
        if (isReadOnly && movedScreen < 8) {
            handleReadOnlyTap(e.clientX, e.clientY);
            return;
        }
        if (!isReadOnly && movedScreen < 8) {
            const wp = getWorldPos(e.clientX, e.clientY);
            const smallHit = hitTestModuleFiltered(wp.x, wp.y, false);
            if (smallHit >= 0) { openModuleDialog(smallHit); return; }
            const nearWall = findNearestWallProjection(wp.x, wp.y, 22 / zoom);
            if (nearWall) {
                const seg = points[nearWall.pathIdx];
                const p1 = seg[nearWall.segIdx], p2 = seg[nearWall.segIdx + 1];
                const len = (Math.hypot(p2.x - p1.x, p2.y - p1.y) / SCALE).toFixed(2);
                openWallDialog("Editar Muro", len, nearWall.pathIdx, nearWall.segIdx);
                return;
            }
            const roomHit = hitTestModuleFiltered(wp.x, wp.y, true);
            if (roomHit >= 0) { openModuleDialog(roomHit); return; }
        }
        return;
    }

    // Muros de Precisión: soporta tanto tocar-tocar como arrastrar-soltar
    if (mode === 'walls' && tempStartPoint && wallPressStartScreen) {
        const dragDist = Math.hypot(e.clientX - wallPressStartScreen.x, e.clientY - wallPressStartScreen.y);
        wallPressStartScreen = null;
        if (dragDist >= 22) {
            const wp = getWorldPos(e.clientX, e.clientY);
            const snapped = getSnappedPos(wp.x, wp.y);
            let endCandidate = applyOrtho(tempStartPoint, snapped || wp);
            const snapEnd = getSnappedPos(endCandidate.x, endCandidate.y);
            if (snapEnd && !snapOrthogonal) endCandidate = snapEnd;
            tempEndPoint = { x: endCandidate.x, y: endCandidate.y };
            const currentLength = Math.max(0.1, Math.hypot(tempEndPoint.x - tempStartPoint.x, tempEndPoint.y - tempStartPoint.y) / SCALE).toFixed(2);
            openWallDialog("Crear Muro", currentLength, -1, -1);
            draw2D();
        }
        return;
    }

    if (mode === 'rect' && isDrawing && rectStart && rectEnd) {
        isDrawing = false;
        const w = Math.abs(rectEnd.x - rectStart.x);
        const h = Math.abs(rectEnd.y - rectStart.y);
        const finalW = w > 24 ? w : 180;
        const finalH = h > 24 ? h : 150;
        const x1 = w > 24 ? Math.min(rectStart.x, rectEnd.x) : rectStart.x - finalW / 2;
        const y1 = h > 24 ? Math.min(rectStart.y, rectEnd.y) : rectStart.y - finalH / 2;
        const x2 = x1 + finalW, y2 = y1 + finalH;

        pushHistory();
        // 4 muros cerrados + espacio interior etiquetado
        points.push([
            { x: x1, y: y1 }, { x: x2, y: y1 },
            { x: x2, y: y2 }, { x: x1, y: y2 },
            { x: x1, y: y1 }
        ]);
        const num = modules.filter(m => (m.type || 'room') === 'room').length + 1;
        modules.push({
            x: (x1 + x2) / 2, y: (y1 + y2) / 2,
            w: finalW, h: finalH,
            type: 'room', label: 'Ambiente ' + num, rotation: 0
        });
        rectStart = null; rectEnd = null; activeGuides = [];
        draw2D();
        showToast(`Habitación ${((finalW / SCALE) * (finalH / SCALE)).toFixed(1)} m² creada`);
        emitStats();
        return;
    }

    if (mode === 'freehand' && isDrawing) {
        isDrawing = false;
        if (currentPath.length > 1) {
            const rectified = rectifyWallPath(currentPath);
            let perimeter = 0;
            for (let i = 0; i + 1 < rectified.length; i++) {
                perimeter += Math.hypot(rectified[i + 1].x - rectified[i].x, rectified[i + 1].y - rectified[i].y);
            }
            if (rectified.length >= 2 && perimeter >= 10) {
                pushHistory();
                points.push(rectified);
            }
        }
        currentPath = []; currentSnapPoint = null; activeGuides = [];
        draw2D();
        emitStats();
    }
});

canvas.addEventListener('pointercancel', (e) => {
    try { if (canvas.releasePointerCapture) canvas.releasePointerCapture(e.pointerId); } catch (_) {}
    activePointers.delete(e.pointerId);
    if (activePointers.size === 0) multiTouchGesture = false;
    isDrawing = false; draggingModuleIndex = -1; wallPressStartScreen = null;
    currentSnapPoint = null; rectStart = null; rectEnd = null; activeGuides = [];
    currentPath = [];
    draw2D();
});

// ==================== DIÁLOGO INSPECTOR ====================
function openWallDialog(title, lengthVal, pathIdx, segIdx) {
    document.getElementById('measure-title').innerText = title;
    document.getElementById('measure-subtitle').innerText = "Define la longitud exacta en metros.";
    editingPathIndex = pathIdx;
    editingSegmentIndex = segIdx;
    editingModuleIndex = -1;
    document.getElementById('wall-inputs').style.display = 'block';
    document.getElementById('module-inputs').style.display = 'none';
    document.getElementById('btnDeleteElement').style.display = pathIdx >= 0 ? 'block' : 'none';
    document.getElementById('wallLength').value = lengthVal;
    measureDialog.style.display = 'block';
    notifyApp('dialog', { open: '1' });
}

function openModuleDialog(modIdx) {
    const m = modules[modIdx];
    const isRoom = (m.type || 'room') === 'room';
    document.getElementById('measure-title').innerText = 'Editar ' + zoneNameFor(m);
    document.getElementById('measure-subtitle').innerText = "Ajusta dimensiones, nombre o rotación.";
    editingModuleIndex = modIdx;
    editingPathIndex = -1;
    editingSegmentIndex = -1;

    document.getElementById('wall-inputs').style.display = 'none';
    document.getElementById('module-inputs').style.display = 'block';
    document.getElementById('mod-label-wrap').style.display = isRoom ? 'block' : 'none';
    document.getElementById('modLabel').value = m.label || '';
    document.getElementById('modWidth').value = ((m.w || 100) / SCALE).toFixed(2);
    document.getElementById('modHeight').value = ((m.h || 100) / SCALE).toFixed(2);
    document.getElementById('modRotation').value = m.rotation ? Math.round((m.rotation * 180) / Math.PI) : 0;
    document.getElementById('btnDeleteElement').style.display = 'block';
    measureDialog.style.display = 'block';
    notifyApp('dialog', { open: '1' });
}

function rotateSelected90() {
    const rotEl = document.getElementById('modRotation');
    const cur = parseFloat(rotEl.value) || 0;
    rotEl.value = ((cur + 90) % 360).toString();
}

function duplicateSelected() {
    if (editingModuleIndex < 0 || editingModuleIndex >= modules.length) return;
    pushHistory();
    const src = modules[editingModuleIndex];
    modules.push({ ...src, x: src.x + 28, y: src.y + 28 });
    cancelMeasurement();
    showToast("Elemento duplicado");
    emitStats();
}

function cancelMeasurement() {
    measureDialog.style.display = 'none';
    notifyApp('dialog', { open: '0' });
    tempStartPoint = null; tempEndPoint = null;
    editingPathIndex = -1; editingSegmentIndex = -1; editingModuleIndex = -1;
    draw2D();
}

function deleteSelectedElement() {
    pushHistory();
    if (editingModuleIndex >= 0 && editingModuleIndex < modules.length) {
        modules.splice(editingModuleIndex, 1);
        showToast("Elemento eliminado");
    } else if (editingPathIndex >= 0 && editingPathIndex < points.length) {
        points.splice(editingPathIndex, 1);
        showToast("Muro eliminado");
    }
    cancelMeasurement();
    emitStats();
}

function confirmMeasurement() {
    measureDialog.style.display = 'none';
    notifyApp('dialog', { open: '0' });

    if (editingModuleIndex >= 0 && editingModuleIndex < modules.length) {
        pushHistory();
        const m = modules[editingModuleIndex];
        const w = parseFloat(document.getElementById('modWidth').value);
        const h = parseFloat(document.getElementById('modHeight').value);
        const r = parseFloat(document.getElementById('modRotation').value);
        const lbl = document.getElementById('modLabel').value.trim();
        if (!isNaN(w) && w > 0) m.w = w * SCALE;
        if (!isNaN(h) && h > 0) m.h = h * SCALE;
        if (!isNaN(r)) m.rotation = (r * Math.PI) / 180;
        if ((m.type || 'room') === 'room') m.label = lbl;
    } else {
        const length = parseFloat(document.getElementById('wallLength').value);
        if (!isNaN(length) && length > 0) {
            pushHistory();
            if (editingPathIndex >= 0 && editingSegmentIndex >= 0) {
                const path = points[editingPathIndex];
                const p1 = path[editingSegmentIndex], p2 = path[editingSegmentIndex + 1];
                const angle = Math.atan2(p2.y - p1.y, p2.x - p1.x);
                const newX = p1.x + Math.cos(angle) * (length * SCALE);
                const newY = p1.y + Math.sin(angle) * (length * SCALE);
                const deltaX = newX - p2.x, deltaY = newY - p2.y;
                for (let k = editingSegmentIndex + 1; k < path.length; k++) {
                    path[k].x += deltaX; path[k].y += deltaY;
                }
            } else if (tempStartPoint && tempEndPoint) {
                const dx = tempEndPoint.x - tempStartPoint.x, dy = tempEndPoint.y - tempStartPoint.y;
                const angle = (dx === 0 && dy === 0) ? 0 : Math.atan2(dy, dx);
                const finalX = tempStartPoint.x + Math.cos(angle) * (length * SCALE);
                const finalY = tempStartPoint.y + Math.sin(angle) * (length * SCALE);

                points.push([{ x: tempStartPoint.x, y: tempStartPoint.y }, { x: finalX, y: finalY }]);
                tempStartPoint = { x: finalX, y: finalY };
                tempEndPoint = null;
                editingPathIndex = -1; editingSegmentIndex = -1; editingModuleIndex = -1;
                draw2D();
                emitStats();
                return;
            }
        }
    }

    tempStartPoint = null; tempEndPoint = null;
    editingPathIndex = -1; editingSegmentIndex = -1; editingModuleIndex = -1;
    draw2D();
    emitStats();
}

