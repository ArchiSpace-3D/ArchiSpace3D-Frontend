// ==================== PARSER DXF NATIVO ====================
function parseDxfNative(dxfText) {
    const lines = dxfText.replace(/\r\n/g, '\n').replace(/\r/g, '\n').split('\n');
    const pairs = [];
    for (let i = 0; i + 1 < lines.length; i += 2) {
        const code = parseInt(lines[i].trim(), 10);
        if (!isNaN(code)) pairs.push({ code, val: lines[i + 1].trim() });
    }
    const segments = [];
    let inEntities = false, idx = 0;
    while (idx < pairs.length) {
        const p = pairs[idx];
        if (p.code === 0 && p.val === 'SECTION') {
            if (idx + 1 < pairs.length && pairs[idx + 1].code === 2 && pairs[idx + 1].val === 'ENTITIES') {
                inEntities = true; idx += 2; continue;
            }
        }
        if (p.code === 0 && p.val === 'ENDSEC') { inEntities = false; idx++; continue; }
        if (!inEntities) { idx++; continue; }

        if (p.code === 0 && p.val === 'LINE') {
            idx++; let x1 = 0, y1 = 0, x2 = 0, y2 = 0;
            while (idx < pairs.length && pairs[idx].code !== 0) {
                const c = pairs[idx].code, v = parseFloat(pairs[idx].val);
                if (c === 10) x1 = v; else if (c === 20) y1 = v; else if (c === 11) x2 = v; else if (c === 21) y2 = v;
                idx++;
            }
            if (!isNaN(x1) && !isNaN(y1) && !isNaN(x2) && !isNaN(y2)) segments.push({ p1: { x: x1, y: y1 }, p2: { x: x2, y: y2 } });
            continue;
        }
        if (p.code === 0 && p.val === 'LWPOLYLINE') {
            idx++; const verts = []; let curX = null, closed = false;
            while (idx < pairs.length && pairs[idx].code !== 0) {
                const c = pairs[idx].code, raw = pairs[idx].val;
                if (c === 70) closed = (parseInt(raw, 10) & 1) === 1;
                else if (c === 10) curX = parseFloat(raw);
                else if (c === 20 && curX !== null) { verts.push({ x: curX, y: parseFloat(raw) }); curX = null; }
                idx++;
            }
            for (let k = 0; k + 1 < verts.length; k++) segments.push({ p1: verts[k], p2: verts[k + 1] });
            if (closed && verts.length > 2) segments.push({ p1: verts[verts.length - 1], p2: verts[0] });
            continue;
        }
        if (p.code === 0 && p.val === 'POLYLINE') {
            idx++; let closed = false;
            while (idx < pairs.length && pairs[idx].code !== 0) {
                if (pairs[idx].code === 70) closed = (parseInt(pairs[idx].val, 10) & 1) === 1;
                idx++;
            }
            const verts = [];
            while (idx < pairs.length && !(pairs[idx].code === 0 && pairs[idx].val === 'SEQEND')) {
                if (pairs[idx].code === 0 && pairs[idx].val === 'VERTEX') {
                    idx++; let vx = 0, vy = 0;
                    while (idx < pairs.length && pairs[idx].code !== 0) {
                        if (pairs[idx].code === 10) vx = parseFloat(pairs[idx].val);
                        else if (pairs[idx].code === 20) vy = parseFloat(pairs[idx].val);
                        idx++;
                    }
                    verts.push({ x: vx, y: vy });
                } else idx++;
            }
            for (let k = 0; k + 1 < verts.length; k++) segments.push({ p1: verts[k], p2: verts[k + 1] });
            if (closed && verts.length > 2) segments.push({ p1: verts[verts.length - 1], p2: verts[0] });
            continue;
        }
        idx++;
    }
    return segments;
}

window.processDXFText = function(dxfString) {
    try {
        const segments = parseDxfNative(dxfString);
        if (!segments || segments.length === 0) { showToast("No se encontraron líneas en el DXF"); return; }
        pushHistory();
        let minX = Infinity, minY = Infinity, maxX = -Infinity, maxY = -Infinity;
        for (const s of segments) {
            minX = Math.min(minX, s.p1.x, s.p2.x); minY = Math.min(minY, s.p1.y, s.p2.y);
            maxX = Math.max(maxX, s.p1.x, s.p2.x); maxY = Math.max(maxY, s.p1.y, s.p2.y);
        }
        const midX = (minX + maxX) / 2, midY = (minY + maxY) / 2;
        const span = Math.max(maxX - minX, maxY - minY, 1);
        const unitFactor = span > 500 ? (SCALE / 1000) : (span > 80 ? (SCALE / 100) : SCALE);
        for (const s of segments) {
            points.push([
                { x: (s.p1.x - midX) * unitFactor + window.innerWidth / 2, y: -(s.p1.y - midY) * unitFactor + window.innerHeight / 2 },
                { x: (s.p2.x - midX) * unitFactor + window.innerWidth / 2, y: -(s.p2.y - midY) * unitFactor + window.innerHeight / 2 }
            ]);
        }
        window.fitToScreen();
        if (is3DActive) build3DScene();
        showToast(`Plano DXF importado (${segments.length} trazos)`);
        emitStats();
    } catch (err) {
        console.error(err);
        showToast("Error al interpretar el DXF");
    }
};

window.processDXFBase64 = function(b64) {
    try {
        const binary = atob(b64);
        const bytes = new Uint8Array(binary.length);
        for (let i = 0; i < binary.length; i++) bytes[i] = binary.charCodeAt(i);
        window.processDXFText(new TextDecoder('utf-8').decode(bytes));
    } catch (e) { showToast("Error leyendo DXF"); }
};

