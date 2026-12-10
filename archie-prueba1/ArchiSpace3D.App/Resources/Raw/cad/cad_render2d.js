// ==================== RENDERIZADO 2D PROFESIONAL ====================
function drawDimensionPill(text, x, y, bgColor, textColor) {
    ctx.font = 'bold 11px -apple-system, sans-serif';
    const tw = ctx.measureText(text).width + 12;
    const th = 19;
    ctx.fillStyle = bgColor;
    ctx.beginPath();
    if (ctx.roundRect) ctx.roundRect(x - tw / 2, y - th / 2, tw, th, 7);
    else ctx.rect(x - tw / 2, y - th / 2, tw, th);
    ctx.fill();
    ctx.fillStyle = textColor;
    ctx.textAlign = 'center';
    ctx.textBaseline = 'middle';
    ctx.fillText(text, x, y);
    ctx.textAlign = 'start';
    ctx.textBaseline = 'alphabetic';
}

function fillRoundSquare(cx, cy, size, radius) {
    ctx.beginPath();
    if (ctx.roundRect) ctx.roundRect(cx - size / 2, cy - size / 2, size, size, radius);
    else ctx.rect(cx - size / 2, cy - size / 2, size, size);
    ctx.fill();
}

function drawArchitecturalGrid() {
    const vw = window.innerWidth, vh = window.innerHeight;
    const worldLeft = -offsetX / zoom, worldTop = -offsetY / zoom;
    const worldRight = (vw - offsetX) / zoom, worldBottom = (vh - offsetY) / zoom;

    // Cuadrícula menor (0.25m) si zoom suficiente
    if (zoom >= 0.72) {
        ctx.strokeStyle = isDarkTheme ? 'rgba(255,255,255,0.035)' : 'rgba(15,23,42,0.04)';
        ctx.lineWidth = 1 / zoom;
        const sx = Math.floor(worldLeft / GRID_STEP) * GRID_STEP;
        const sy = Math.floor(worldTop / GRID_STEP) * GRID_STEP;
        ctx.beginPath();
        for (let x = sx; x <= worldRight; x += GRID_STEP) { ctx.moveTo(x, worldTop); ctx.lineTo(x, worldBottom); }
        for (let y = sy; y <= worldBottom; y += GRID_STEP) { ctx.moveTo(worldLeft, y); ctx.lineTo(worldRight, y); }
        ctx.stroke();
    }

    // Cuadrícula mayor (1.0m)
    ctx.strokeStyle = isDarkTheme ? 'rgba(255,255,255,0.085)' : 'rgba(15,23,42,0.09)';
    ctx.lineWidth = 1 / zoom;
    const mx = Math.floor(worldLeft / SCALE) * SCALE;
    const my = Math.floor(worldTop / SCALE) * SCALE;
    ctx.beginPath();
    for (let x = mx; x <= worldRight; x += SCALE) { ctx.moveTo(x, worldTop); ctx.lineTo(x, worldBottom); }
    for (let y = my; y <= worldBottom; y += SCALE) { ctx.moveTo(worldLeft, y); ctx.lineTo(worldRight, y); }
    ctx.stroke();
}

function drawArchitecturalSymbol(m, strokeColor, subtleFill) {
    const w = m.w || 60, h = m.h || 60;
    const t = m.type;
    ctx.save();
    ctx.translate(m.x, m.y);
    ctx.rotate(m.rotation || 0);

    if (t === 'column') {
        ctx.fillStyle = strokeColor;
        ctx.fillRect(-w / 2, -h / 2, w, h);
        ctx.strokeStyle = isDarkTheme ? '#0D0E12' : '#FFFFFF';
        ctx.lineWidth = 1.5;
        ctx.beginPath();
        ctx.moveTo(-w / 2, -h / 2); ctx.lineTo(w / 2, h / 2);
        ctx.moveTo(w / 2, -h / 2); ctx.lineTo(-w / 2, h / 2);
        ctx.stroke();
    } else if (t === 'stairs') {
        ctx.fillStyle = subtleFill;
        ctx.strokeStyle = strokeColor;
        ctx.lineWidth = 1.8;
        ctx.fillRect(-w / 2, -h / 2, w, h);
        ctx.strokeRect(-w / 2, -h / 2, w, h);
        const steps = Math.max(4, Math.round(w / 14));
        const stepW = w / steps;
        ctx.beginPath();
        for (let s = 1; s < steps; s++) {
            const sx = -w / 2 + s * stepW;
            ctx.moveTo(sx, -h / 2); ctx.lineTo(sx, h / 2);
        }
        // Flecha de sentido
        ctx.moveTo(-w * 0.36, 0); ctx.lineTo(w * 0.36, 0);
        ctx.moveTo(w * 0.24, -h * 0.16); ctx.lineTo(w * 0.36, 0); ctx.lineTo(w * 0.24, h * 0.16);
        ctx.stroke();
    } else if (t === 'sofa') {
        ctx.fillStyle = subtleFill;
        ctx.strokeStyle = strokeColor;
        ctx.lineWidth = 1.6;
        ctx.beginPath();
        if (ctx.roundRect) ctx.roundRect(-w / 2, -h / 2, w, h, 7);
        else ctx.rect(-w / 2, -h / 2, w, h);
        ctx.fill(); ctx.stroke();
        ctx.strokeRect(-w / 2 + 4, -h / 2 + 4, w - 8, h * 0.28);
        ctx.beginPath();
        ctx.moveTo(-w / 6, -h / 2 + h * 0.32); ctx.lineTo(-w / 6, h / 2 - 4);
        ctx.moveTo(w / 6, -h / 2 + h * 0.32); ctx.lineTo(w / 6, h / 2 - 4);
        ctx.stroke();
    } else if (t === 'bed') {
        ctx.fillStyle = subtleFill;
        ctx.strokeStyle = strokeColor;
        ctx.lineWidth = 1.6;
        ctx.fillRect(-w / 2, -h / 2, w, h);
        ctx.strokeRect(-w / 2, -h / 2, w, h);
        // Almohadas
        const pw = w * 0.36, ph = h * 0.18;
        ctx.strokeRect(-w * 0.42, -h / 2 + 6, pw, ph);
        ctx.strokeRect(w * 0.06, -h / 2 + 6, pw, ph);
        // Doblez sábana
        ctx.beginPath();
        ctx.moveTo(-w / 2, -h * 0.08); ctx.lineTo(w / 2, -h * 0.08);
        ctx.stroke();
    } else if (t === 'table') {
        ctx.fillStyle = subtleFill;
        ctx.strokeStyle = strokeColor;
        ctx.lineWidth = 1.6;
        ctx.fillRect(-w / 2, -h / 2, w, h);
        ctx.strokeRect(-w / 2, -h / 2, w, h);
        // Sillas
        const ch = 8, cw = w * 0.24;
        [-w * 0.26, w * 0.26].forEach(cx => {
            ctx.strokeRect(cx - cw / 2, -h / 2 - ch - 3, cw, ch);
            ctx.strokeRect(cx - cw / 2, h / 2 + 3, cw, ch);
        });
    } else if (t === 'kitchen') {
        ctx.fillStyle = subtleFill;
        ctx.strokeStyle = strokeColor;
        ctx.lineWidth = 1.6;
        ctx.fillRect(-w / 2, -h / 2, w, h);
        ctx.strokeRect(-w / 2, -h / 2, w, h);
        // Estufa (4 hornillas) + Lavaplatos
        const r = Math.min(w, h) * 0.14;
        const sx = -w * 0.25;
        [[-1, -1], [1, -1], [-1, 1], [1, 1]].forEach(([dx, dy]) => {
            ctx.beginPath();
            ctx.arc(sx + dx * r * 1.3, dy * r * 1.1, r * 0.85, 0, Math.PI * 2);
            ctx.stroke();
        });
        ctx.strokeRect(w * 0.08, -h * 0.32, w * 0.32, h * 0.64);
    } else if (t === 'bath') {
        ctx.fillStyle = subtleFill;
        ctx.strokeStyle = strokeColor;
        ctx.lineWidth = 1.6;
        ctx.fillRect(-w / 2, -h / 2, w, h);
        ctx.strokeRect(-w / 2, -h / 2, w, h);
        ctx.beginPath();
        if (ctx.roundRect) ctx.roundRect(-w * 0.42, -h * 0.36, w * 0.84, h * 0.72, 10);
        else ctx.rect(-w * 0.42, -h * 0.36, w * 0.84, h * 0.72);
        ctx.stroke();
        ctx.beginPath();
        ctx.arc(w * 0.26, 0, 3.5, 0, Math.PI * 2);
        ctx.fillStyle = strokeColor;
        ctx.fill();
    }

    ctx.restore();
}

function drawArchitectHUD() {
    const vw = window.innerWidth, vh = window.innerHeight;
    const ink = isDarkTheme ? 'rgba(255,255,255,0.55)' : 'rgba(0,0,0,0.5)';

    // Brújula Norte minimalista (izquierda abajo, sobre el inspector)
    const cx = 30, cy = vh - 224;
    ctx.save();
    ctx.strokeStyle = ink;
    ctx.fillStyle = ink;
    ctx.lineWidth = 1.4;
    ctx.beginPath(); ctx.arc(cx, cy, 13, 0, Math.PI * 2); ctx.stroke();
    ctx.beginPath(); ctx.moveTo(cx, cy - 9); ctx.lineTo(cx - 4, cy + 4); ctx.lineTo(cx, cy + 1); ctx.lineTo(cx + 4, cy + 4); ctx.closePath(); ctx.fill();
    ctx.font = 'bold 9px -apple-system, sans-serif';
    ctx.textAlign = 'center';
    ctx.fillText('N', cx, cy - 16);

    // Barra de escala dinámica
    const pxPerMeter = SCALE * zoom;
    const meters = pxPerMeter > 80 ? 1 : (pxPerMeter > 36 ? 2 : 5);
    const barW = meters * pxPerMeter;
    const bx = 56, by = vh - 216;
    ctx.beginPath();
    ctx.moveTo(bx, by); ctx.lineTo(bx + barW, by);
    ctx.moveTo(bx, by - 4); ctx.lineTo(bx, by + 4);
    ctx.moveTo(bx + barW, by - 4); ctx.lineTo(bx + barW, by + 4);
    ctx.stroke();
    ctx.textAlign = 'left';
    ctx.font = '600 10px -apple-system, sans-serif';
    ctx.fillText(`${meters} m · ${Math.round(zoom * 100)}%`, bx, by - 7);
    ctx.restore();
}

function draw2D() {
    if (isReadOnly) { drawClientPlan(); return; }

    const vw = window.innerWidth, vh = window.innerHeight;
    ctx.clearRect(0, 0, vw, vh);
    ctx.save();
    ctx.translate(offsetX, offsetY);
    ctx.scale(zoom, zoom);

    drawArchitecturalGrid();

    // Guías de alineación inteligentes (estilo Apple Keynote / Figma)
    if (activeGuides.length > 0) {
        ctx.save();
        ctx.strokeStyle = 'rgba(0, 122, 255, 0.55)';
        ctx.lineWidth = 1.2 / zoom;
        ctx.setLineDash([5 / zoom, 4 / zoom]);
        const wL = -offsetX / zoom, wR = (vw - offsetX) / zoom;
        const wT = -offsetY / zoom, wB = (vh - offsetY) / zoom;
        for (const g of activeGuides) {
            ctx.beginPath();
            if (g.axis === 'x') { ctx.moveTo(g.value, wT); ctx.lineTo(g.value, wB); }
            else { ctx.moveTo(wL, g.value); ctx.lineTo(wR, g.value); }
            ctx.stroke();
        }
        ctx.restore();
    }

    const wallOuter = isDarkTheme ? '#F2F2F7' : '#111827';
    const wallCore = isDarkTheme ? '#2C2C2E' : '#334155';
    const pillBg = isDarkTheme ? 'rgba(28, 28, 30, 0.94)' : 'rgba(255, 255, 255, 0.95)';
    const pillText = isDarkTheme ? '#0A84FF' : '#007AFF';
    const symStroke = isDarkTheme ? '#AEAEB2' : '#334155';
    const symFill = isDarkTheme ? 'rgba(255,255,255,0.06)' : 'rgba(15,23,42,0.05)';

    // 0. Calco tenue del nivel inferior para alinear muros y escaleras multi-piso
    if (activeFloorIdx > 0 && Array.isArray(floors) && floors[activeFloorIdx - 1]) {
        const below = floors[activeFloorIdx - 1];
        ctx.save();
        ctx.globalAlpha = 0.22;
        ctx.strokeStyle = isDarkTheme ? '#60A5FA' : '#3B82F6';
        ctx.lineWidth = 4;
        ctx.setLineDash([6, 4]);
        for (const bp of (below.points || [])) {
            if (!bp || bp.length < 2) continue;
            ctx.beginPath();
            ctx.moveTo(bp[0].x, bp[0].y);
            for (let i = 1; i < bp.length; i++) ctx.lineTo(bp[i].x, bp[i].y);
            ctx.stroke();
        }
        ctx.setLineDash([]);
        for (const bm of (below.modules || [])) {
            if (bm.type === 'stairs' || bm.type === 'column') {
                drawArchitecturalSymbol(bm, ctx.strokeStyle, 'transparent');
            }
        }
        ctx.restore();
    }

    // 1. Módulos de habitación (Zonas con color semántico + m²)
    for (const m of modules) {
        if ((m.type || 'room') !== 'room') continue;
        const w = m.w || 100, h = m.h || 100;
        const pal = roomPalette(m.label, isDarkTheme);
        ctx.save();
        ctx.translate(m.x, m.y);
        ctx.rotate(m.rotation || 0);

        ctx.fillStyle = pal.fill;
        ctx.strokeStyle = pal.stroke;
        ctx.lineWidth = 1.6;
        ctx.fillRect(-w / 2, -h / 2, w, h);
        ctx.strokeRect(-w / 2, -h / 2, w, h);

        const wMts = (w / SCALE), hMts = (h / SCALE);
        const area = (wMts * hMts).toFixed(1);
        ctx.textAlign = 'center';
        ctx.textBaseline = 'middle';
        ctx.fillStyle = isDarkTheme ? '#FFFFFF' : '#0F172A';
        if (m.label) {
            ctx.font = 'bold 12px -apple-system, sans-serif';
            ctx.fillText(m.label.toUpperCase(), 0, -9);
            ctx.font = '600 10px -apple-system, sans-serif';
            ctx.fillStyle = pal.stroke;
            ctx.fillText(`${area} m²`, 0, 5);
            ctx.font = '10px -apple-system, sans-serif';
            ctx.fillStyle = isDarkTheme ? '#AEAEB2' : '#64748B';
            ctx.fillText(`${wMts.toFixed(1)} × ${hMts.toFixed(1)} m`, 0, 18);
        } else {
            ctx.font = 'bold 12px -apple-system, sans-serif';
            ctx.fillText(`${area} m²`, 0, 0);
        }
        ctx.restore();
    }

    // 2. Mobiliario, columnas y escaleras
    for (const m of modules) {
        const t = m.type || 'room';
        if (t === 'room' || t === 'door' || t === 'window') continue;
        drawArchitecturalSymbol(m, symStroke, symFill);
    }

    // 3. Muros arquitectónicos (doble capa CAD con poché + cotas)
    ctx.lineCap = 'round';
    ctx.lineJoin = 'round';
    for (const path of points) {
        if (!path || path.length < 2) continue;
        ctx.beginPath();
        ctx.moveTo(path[0].x, path[0].y);
        for (let i = 1; i < path.length; i++) ctx.lineTo(path[i].x, path[i].y);
        ctx.strokeStyle = wallOuter;
        ctx.lineWidth = 8;
        ctx.stroke();

        ctx.strokeStyle = wallCore;
        ctx.lineWidth = 4;
        ctx.stroke();

        // Vértices limpios
        ctx.fillStyle = isDarkTheme ? '#0A84FF' : '#007AFF';
        for (const pt of path) {
            ctx.beginPath(); ctx.arc(pt.x, pt.y, 3.2, 0, Math.PI * 2); ctx.fill();
        }

        // Cotas de cada tramo
        for (let i = 0; i < path.length - 1; i++) {
            const p1 = path[i], p2 = path[i + 1];
            const len = Math.hypot(p2.x - p1.x, p2.y - p1.y) / SCALE;
            if (len >= 0.35) {
                const midX = (p1.x + p2.x) / 2, midY = (p1.y + p2.y) / 2;
                drawDimensionPill(len.toFixed(2) + ' m', midX, midY - 14, pillBg, pillText);
            }
        }
    }

    // 4. Puertas y ventanas encima de los muros
    for (const m of modules) {
        if (m.type !== 'door' && m.type !== 'window') continue;
        const w = m.w || 45;
        ctx.save();
        ctx.translate(m.x, m.y);
        ctx.rotate(m.rotation || 0);
        ctx.fillStyle = isDarkTheme ? '#0D0E12' : '#F2F2F7';
        ctx.fillRect(-w / 2, -5.5, w, 11);

        if (m.type === 'door') {
            ctx.strokeStyle = '#FF9500';
            ctx.lineWidth = 2.6;
            ctx.beginPath(); ctx.moveTo(-w / 2, 0); ctx.lineTo(-w / 2, -w); ctx.stroke();
            ctx.lineWidth = 1.4;
            ctx.setLineDash([4, 3]);
            ctx.beginPath(); ctx.arc(-w / 2, 0, w, -Math.PI / 2, 0); ctx.stroke();
            ctx.setLineDash([]);
        } else {
            ctx.fillStyle = 'rgba(50, 173, 230, 0.35)';
            ctx.strokeStyle = '#0A84FF';
            ctx.lineWidth = 2;
            ctx.fillRect(-w / 2, -4.5, w, 9);
            ctx.strokeRect(-w / 2, -4.5, w, 9);
            ctx.beginPath(); ctx.moveTo(-w / 2, 0); ctx.lineTo(w / 2, 0); ctx.stroke();
        }
        ctx.restore();
    }

    // 5. Cotas exteriores totales del proyecto
    const b = planBounds();
    if (b && (b.maxX - b.minX) > 20 && (b.maxY - b.minY) > 20) {
        const subInk = isDarkTheme ? '#8E8E93' : '#6E6E73';
        ctx.strokeStyle = subInk;
        ctx.lineWidth = 1 / zoom;
        const yTop = b.minY - 30;
        ctx.setLineDash([4 / zoom, 4 / zoom]);
        ctx.beginPath(); ctx.moveTo(b.minX, yTop); ctx.lineTo(b.maxX, yTop); ctx.stroke();
        ctx.setLineDash([]);
        ctx.beginPath();
        ctx.moveTo(b.minX, yTop - 5); ctx.lineTo(b.minX, yTop + 5);
        ctx.moveTo(b.maxX, yTop - 5); ctx.lineTo(b.maxX, yTop + 5);
        ctx.stroke();
        drawDimensionPill(((b.maxX - b.minX) / SCALE).toFixed(2) + ' m', (b.minX + b.maxX) / 2, yTop, pillBg, subInk);

        const xLeft = b.minX - 30;
        ctx.setLineDash([4 / zoom, 4 / zoom]);
        ctx.beginPath(); ctx.moveTo(xLeft, b.minY); ctx.lineTo(xLeft, b.maxY); ctx.stroke();
        ctx.setLineDash([]);
        ctx.beginPath();
        ctx.moveTo(xLeft - 5, b.minY); ctx.lineTo(xLeft + 5, b.minY);
        ctx.moveTo(xLeft - 5, b.maxY); ctx.lineTo(xLeft + 5, b.maxY);
        ctx.stroke();
        ctx.save();
        ctx.translate(xLeft, (b.minY + b.maxY) / 2);
        ctx.rotate(-Math.PI / 2);
        drawDimensionPill(((b.maxY - b.minY) / SCALE).toFixed(2) + ' m', 0, 0, pillBg, subInk);
        ctx.restore();
    }

    // 6. Pines geolocalizados de sugerencias del cliente
    if (showSuggestionPins && suggestionPins.length > 0) {
        const origin = planOriginPx();
        suggestionPins.forEach((pin, idx) => {
            const px = origin.x + pin.x * SCALE;
            const py = origin.y + pin.y * SCALE;
            const est = (pin.estado || '').toLowerCase();
            const color = est.includes('aprob') ? '#34C759' : (est.includes('rechaz') ? '#FF3B30' : '#FF9500');
            const r = 13 / zoom;

            ctx.save();
            ctx.beginPath(); ctx.arc(px, py, r + 4 / zoom, 0, Math.PI * 2);
            ctx.fillStyle = color + '33'; ctx.fill();
            ctx.beginPath(); ctx.arc(px, py, r, 0, Math.PI * 2);
            ctx.fillStyle = color; ctx.fill();
            ctx.strokeStyle = '#FFFFFF'; ctx.lineWidth = 2 / zoom; ctx.stroke();

            ctx.fillStyle = '#FFFFFF';
            ctx.font = `bold ${Math.max(10, Math.round(11 / zoom))}px -apple-system, sans-serif`;
            ctx.textAlign = 'center'; ctx.textBaseline = 'middle';
            ctx.fillText(String(idx + 1), px, py);
            ctx.restore();
        });
    }

    // 7. Previsualización de Rectángulo rápido
    if (mode === 'rect' && rectStart && rectEnd) {
        const x1 = Math.min(rectStart.x, rectEnd.x), y1 = Math.min(rectStart.y, rectEnd.y);
        const rw = Math.abs(rectEnd.x - rectStart.x), rh = Math.abs(rectEnd.y - rectStart.y);
        ctx.fillStyle = 'rgba(0, 122, 255, 0.16)';
        ctx.strokeStyle = '#007AFF';
        ctx.lineWidth = 2.5 / zoom;
        ctx.setLineDash([6 / zoom, 4 / zoom]);
        ctx.fillRect(x1, y1, rw, rh);
        ctx.strokeRect(x1, y1, rw, rh);
        ctx.setLineDash([]);
        const wm = (rw / SCALE).toFixed(2), hm = (rh / SCALE).toFixed(2);
        const area = ((rw / SCALE) * (rh / SCALE)).toFixed(1);
        drawDimensionPill(`${wm} × ${hm} m (${area} m²)`, x1 + rw / 2, y1 - 14 / zoom, '#007AFF', '#FFFFFF');
    }

    // 8. Herramienta Regla (Measure)
    if (measureA) {
        ctx.fillStyle = '#34C759';
        ctx.beginPath(); ctx.arc(measureA.x, measureA.y, 6 / zoom, 0, Math.PI * 2); ctx.fill();
        if (measureB) {
            ctx.beginPath(); ctx.arc(measureB.x, measureB.y, 6 / zoom, 0, Math.PI * 2); ctx.fill();
            ctx.strokeStyle = '#34C759';
            ctx.lineWidth = 2.5 / zoom;
            ctx.setLineDash([6 / zoom, 4 / zoom]);
            ctx.beginPath(); ctx.moveTo(measureA.x, measureA.y); ctx.lineTo(measureB.x, measureB.y); ctx.stroke();
            ctx.setLineDash([]);
            const d = (Math.hypot(measureB.x - measureA.x, measureB.y - measureA.y) / SCALE).toFixed(2);
            drawDimensionPill(`${d} m`, (measureA.x + measureB.x) / 2, (measureA.y + measureB.y) / 2 - 14 / zoom, '#34C759', '#FFFFFF');
        }
    }

    // 9. Trazo libre en curso
    if (currentPath.length > 0) {
        ctx.beginPath();
        ctx.moveTo(currentPath[0].x, currentPath[0].y);
        for (let i = 1; i < currentPath.length; i++) ctx.lineTo(currentPath[i].x, currentPath[i].y);
        ctx.strokeStyle = '#007AFF';
        ctx.lineWidth = 5;
        ctx.stroke();
    }

    // 10. Previsualización de muro secuencial
    if (tempStartPoint) {
        ctx.beginPath(); ctx.arc(tempStartPoint.x, tempStartPoint.y, 6 / zoom, 0, Math.PI * 2);
        ctx.fillStyle = '#FF3B30'; ctx.fill();
        if (tempEndPoint) {
            ctx.beginPath(); ctx.moveTo(tempStartPoint.x, tempStartPoint.y); ctx.lineTo(tempEndPoint.x, tempEndPoint.y);
            ctx.strokeStyle = '#FF3B30'; ctx.lineWidth = 5;
            ctx.setLineDash([6, 5]); ctx.stroke(); ctx.setLineDash([]);
            const len = Math.hypot(tempEndPoint.x - tempStartPoint.x, tempEndPoint.y - tempStartPoint.y) / SCALE;
            drawDimensionPill(len.toFixed(2) + ' m', (tempStartPoint.x + tempEndPoint.x) / 2, (tempStartPoint.y + tempEndPoint.y) / 2 - 14, '#FF3B30', '#FFFFFF');
        }
    }

    // 11. Indicador de Snap Magnético
    if (currentSnapPoint && currentSnapPoint.kind !== 'grid') {
        ctx.beginPath(); ctx.arc(currentSnapPoint.x, currentSnapPoint.y, 7 / zoom, 0, Math.PI * 2);
        ctx.fillStyle = currentSnapPoint.kind === 'midpoint' ? '#FF9500' : '#34C759';
        ctx.fill();
        ctx.strokeStyle = '#FFFFFF'; ctx.lineWidth = 2 / zoom; ctx.stroke();
    }

    ctx.restore();
    drawArchitectHUD();
}

// ==================== RENDERIZADO CLIENTE (SOLO LECTURA — CONSERVADO INTACTO) ====================
function drawClientPlan() {
    ctx.clearRect(0, 0, window.innerWidth, window.innerHeight);
    ctx.save();
    ctx.translate(offsetX, offsetY);
    ctx.scale(zoom, zoom);

    const navy = isDarkTheme ? '#C9D6F2' : '#0B2A5B';
    const labelColor = isDarkTheme ? '#E2E8F0' : '#1F2A44';
    const subColor = isDarkTheme ? '#94A3B8' : '#6B7389';
    const pageBg = pickMode ? (isDarkTheme ? '#090A0D' : '#D8D8DD') : (isDarkTheme ? '#0D0E12' : '#F2F2F7');
    const baseFill = isDarkTheme ? '#1E2430' : '#FFFFFF';
    const outdoorFill = isDarkTheme ? '#232B3D' : '#EEF0F8';
    const pickFill = isDarkTheme ? '#2A2F3A' : '#DCDCE0';

    for (const m of modules) {
        if ((m.type || 'room') !== 'room') continue;
        const w = m.w || 100, h = m.h || 100;
        const label = (m.label || '').trim();
        const outdoor = /terraza|patio|balc|jard/i.test(label);
        ctx.save();
        ctx.translate(m.x, m.y); ctx.rotate(m.rotation || 0);
        ctx.fillStyle = pickMode ? pickFill : (outdoor ? outdoorFill : baseFill);
        ctx.fillRect(-w / 2, -h / 2, w, h);
        ctx.strokeStyle = navy; ctx.lineWidth = 2.5;
        ctx.strokeRect(-w / 2, -h / 2, w, h);

        ctx.textAlign = 'center'; ctx.textBaseline = 'middle';
        if (label) {
            ctx.fillStyle = labelColor; ctx.font = 'bold 11px sans-serif';
            ctx.fillText(label.toUpperCase(), 0, pickMode ? 0 : -6);
        }
        if (!pickMode) {
            ctx.fillStyle = subColor; ctx.font = '10px monospace';
            ctx.fillText(((w / SCALE) * (h / SCALE)).toFixed(1) + ' m²', 0, label ? 9 : 0);
        }
        ctx.restore();
    }

    // Mobiliario y estructura también visibles en el plano del cliente
    for (const m of modules) {
        const t = m.type || 'room';
        if (t === 'room' || t === 'door' || t === 'window') continue;
        drawArchitecturalSymbol(m, subColor, 'transparent');
    }

    ctx.lineCap = 'square'; ctx.lineJoin = 'miter';
    ctx.strokeStyle = navy; ctx.lineWidth = 4;
    for (const path of points) {
        if (!path || path.length < 2) continue;
        ctx.beginPath(); ctx.moveTo(path[0].x, path[0].y);
        for (let i = 1; i < path.length; i++) ctx.lineTo(path[i].x, path[i].y);
        ctx.stroke();
    }

    for (const m of modules) {
        if (m.type !== 'door' && m.type !== 'window') continue;
        const w = m.w || 45;
        ctx.save();
        ctx.translate(m.x, m.y); ctx.rotate(m.rotation || 0);
        ctx.fillStyle = pickMode ? pickFill : baseFill;
        ctx.fillRect(-w / 2, -4, w, 8);
        if (m.type === 'door') {
            ctx.strokeStyle = navy; ctx.lineWidth = 2;
            ctx.beginPath(); ctx.moveTo(-w / 2, 0); ctx.lineTo(-w / 2, -w); ctx.stroke();
            ctx.lineWidth = 1.2; ctx.setLineDash([3, 3]);
            ctx.beginPath(); ctx.arc(-w / 2, 0, w, -Math.PI / 2, 0); ctx.stroke(); ctx.setLineDash([]);
        } else {
            ctx.strokeStyle = navy; ctx.lineWidth = 1.5;
            ctx.strokeRect(-w / 2, -3, w, 6);
            ctx.beginPath(); ctx.moveTo(-w / 2, 0); ctx.lineTo(w / 2, 0); ctx.stroke();
        }
        ctx.restore();
    }

    const b = planBounds();
    if (b && !pickMode) {
        const wTxt = ((b.maxX - b.minX) / SCALE).toFixed(2) + ' m';
        const hTxt = ((b.maxY - b.minY) / SCALE).toFixed(2) + ' m';
        ctx.strokeStyle = subColor; ctx.lineWidth = 1;
        const yTop = b.minY - 26;
        ctx.setLineDash([5, 4]); ctx.beginPath(); ctx.moveTo(b.minX, yTop); ctx.lineTo(b.maxX, yTop); ctx.stroke(); ctx.setLineDash([]);
        ctx.beginPath(); ctx.moveTo(b.minX, yTop - 5); ctx.lineTo(b.minX, yTop + 5); ctx.moveTo(b.maxX, yTop - 5); ctx.lineTo(b.maxX, yTop + 5); ctx.stroke();
        drawDimensionPill(wTxt, (b.minX + b.maxX) / 2, yTop, pageBg, subColor);

        const xLeft = b.minX - 26;
        ctx.setLineDash([5, 4]); ctx.beginPath(); ctx.moveTo(xLeft, b.minY); ctx.lineTo(xLeft, b.maxY); ctx.stroke(); ctx.setLineDash([]);
        ctx.beginPath(); ctx.moveTo(xLeft - 5, b.minY); ctx.lineTo(xLeft + 5, b.minY); ctx.moveTo(xLeft - 5, b.maxY); ctx.lineTo(xLeft + 5, b.maxY); ctx.stroke();
        ctx.save(); ctx.translate(xLeft, (b.minY + b.maxY) / 2); ctx.rotate(-Math.PI / 2);
        drawDimensionPill(hTxt, 0, 0, pageBg, subColor); ctx.restore();
    }

    if (highlightedZone) {
        const hz = highlightedZone;
        const hm = (hz.idx >= 0 && hz.idx < modules.length) ? modules[hz.idx] : null;
        if (hm) {
            const hw = hm.w || 100, hh = Math.max(hm.h || 100, 14);
            ctx.save(); ctx.translate(hm.x, hm.y); ctx.rotate(hm.rotation || 0);
            ctx.fillStyle = 'rgba(59, 95, 181, 0.24)'; ctx.strokeStyle = '#3B5FB5'; ctx.lineWidth = 2.5;
            ctx.fillRect(-hw / 2, -hh / 2, hw, hh); ctx.strokeRect(-hw / 2, -hh / 2, hw, hh);
            ctx.restore();
        }
        ctx.fillStyle = 'rgba(59, 95, 181, 0.28)'; fillRoundSquare(hz.wx, hz.wy, 26 / zoom, 7 / zoom);
        ctx.fillStyle = '#3B5FB5'; fillRoundSquare(hz.wx, hz.wy, 11 / zoom, 3 / zoom);
    }

    ctx.restore();
}

