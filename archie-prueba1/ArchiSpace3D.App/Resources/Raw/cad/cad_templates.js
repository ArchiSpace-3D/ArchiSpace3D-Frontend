// ==================== PLANTILLAS ARQUITECTÓNICAS RÁPIDAS ====================
window.loadTemplate = function(templateKey) {
    if (isReadOnly) return;
    pushHistory();
    const cx = window.innerWidth / 2, cy = window.innerHeight / 2;
    const S = SCALE;

    if (templateKey === 'studio') {
        // Estudio moderno 6m x 6m = 36 m²
        const x1 = cx - 3 * S, y1 = cy - 3 * S, x2 = cx + 3 * S, y2 = cy + 3 * S;
        points = [
            [{ x: x1, y: y1 }, { x: x2, y: y1 }, { x: x2, y: y2 }, { x: x1, y: y2 }, { x: x1, y: y1 }],
            [{ x: x1 + 3.5 * S, y: y1 }, { x: x1 + 3.5 * S, y: y1 + 2.4 * S }, { x: x2, y: y1 + 2.4 * S }]
        ];
        modules = [
            { x: x1 + 1.75 * S, y: cy, w: 3.4 * S, h: 5.8 * S, type: 'room', label: 'Sala / Dormitorio', rotation: 0 },
            { x: x1 + 4.75 * S, y: y1 + 1.2 * S, w: 2.4 * S, h: 2.3 * S, type: 'room', label: 'Baño', rotation: 0 },
            { x: x1 + 4.75 * S, y: y1 + 4.2 * S, w: 2.4 * S, h: 3.4 * S, type: 'room', label: 'Cocina', rotation: 0 },
            { x: x1 + 1.5 * S, y: y2, w: 0.9 * S, h: 14, type: 'door', label: '', rotation: 0 },
            { x: x1 + 3.5 * S, y: y1 + 1.3 * S, w: 0.8 * S, h: 14, type: 'door', label: '', rotation: Math.PI / 2 },
            { x: x1 + 1.75 * S, y: y1, w: 1.8 * S, h: 14, type: 'window', label: '', rotation: 0 },
            { x: x1 + 1.7 * S, y: y1 + 1.4 * S, w: 1.9 * S, h: 2.0 * S, type: 'bed', label: 'Cama', rotation: 0 },
            { x: x1 + 1.6 * S, y: y1 + 4.3 * S, w: 2.1 * S, h: 0.95 * S, type: 'sofa', label: 'Sofá', rotation: Math.PI },
            { x: x2 - 0.55 * S, y: y1 + 4.2 * S, w: 2.4 * S, h: 0.7 * S, type: 'kitchen', label: 'Cocina', rotation: Math.PI / 2 },
            { x: x2 - 1.1 * S, y: y1 + 1.1 * S, w: 1.6 * S, h: 1.1 * S, type: 'bath', label: 'Baño', rotation: 0 }
        ];
        showToast("Plantilla Estudio (36 m²) cargada");
    } else if (templateKey === 'apartment') {
        // Apartamento 10m x 7m = 70 m²
        const x1 = cx - 5 * S, y1 = cy - 3.5 * S, x2 = cx + 5 * S, y2 = cy + 3.5 * S;
        points = [
            [{ x: x1, y: y1 }, { x: x2, y: y1 }, { x: x2, y: y2 }, { x: x1, y: y2 }, { x: x1, y: y1 }],
            [{ x: cx, y: y1 }, { x: cx, y: y2 }],
            [{ x: cx, y: cy + 0.5 * S }, { x: x2, y: cy + 0.5 * S }],
            [{ x: x1, y: cy + 0.6 * S }, { x: cx, y: cy + 0.6 * S }]
        ];
        modules = [
            { x: x1 + 2.5 * S, y: y1 + 2.05 * S, w: 4.8 * S, h: 3.9 * S, type: 'room', label: 'Sala Comedor', rotation: 0 },
            { x: x1 + 2.5 * S, y: cy + 2.05 * S, w: 4.8 * S, h: 2.8 * S, type: 'room', label: 'Cocina', rotation: 0 },
            { x: cx + 2.5 * S, y: y1 + 2.0 * S, w: 4.8 * S, h: 3.8 * S, type: 'room', label: 'Dormitorio Principal', rotation: 0 },
            { x: cx + 2.5 * S, y: cy + 2.0 * S, w: 4.8 * S, h: 2.8 * S, type: 'room', label: 'Baño', rotation: 0 },
            { x: x1 + 2.2 * S, y: y2, w: 1.0 * S, h: 14, type: 'door', label: '', rotation: 0 },
            { x: cx, y: y1 + 2.1 * S, w: 0.9 * S, h: 14, type: 'door', label: '', rotation: Math.PI / 2 },
            { x: cx, y: cy + 1.8 * S, w: 0.85 * S, h: 14, type: 'door', label: '', rotation: Math.PI / 2 },
            { x: x1 + 2.5 * S, y: y1, w: 2.4 * S, h: 14, type: 'window', label: '', rotation: 0 },
            { x: cx + 2.5 * S, y: y1, w: 2.0 * S, h: 14, type: 'window', label: '', rotation: 0 },
            { x: x1 + 2.2 * S, y: y1 + 1.4 * S, w: 2.2 * S, h: 0.95 * S, type: 'sofa', label: 'Sofá', rotation: 0 },
            { x: x1 + 2.6 * S, y: y1 + 3.0 * S, w: 1.8 * S, h: 1.1 * S, type: 'table', label: 'Comedor', rotation: 0 },
            { x: x1 + 2.4 * S, y: y2 - 0.65 * S, w: 2.8 * S, h: 0.72 * S, type: 'kitchen', label: 'Cocina', rotation: 0 },
            { x: cx + 2.6 * S, y: y1 + 1.9 * S, w: 2.0 * S, h: 2.1 * S, type: 'bed', label: 'Cama', rotation: 0 },
            { x: cx + 3.4 * S, y: cy + 2.0 * S, w: 1.8 * S, h: 1.3 * S, type: 'bath', label: 'Baño', rotation: 0 }
        ];
        showToast("Plantilla Apartamento (70 m²) cargada");
    } else {
        // Casa Moderna 12m x 9m = 108 m² con terraza
        const x1 = cx - 6 * S, y1 = cy - 4.5 * S, x2 = cx + 6 * S, y2 = cy + 4.5 * S;
        points = [
            [{ x: x1, y: y1 }, { x: x2, y: y1 }, { x: x2, y: y2 }, { x: x1, y: y2 }, { x: x1, y: y1 }],
            [{ x: x1 + 6 * S, y: y1 }, { x: x1 + 6 * S, y: y2 }],
            [{ x: x1, y: y1 + 5.5 * S }, { x: x1 + 6 * S, y: y1 + 5.5 * S }],
            [{ x: x1 + 6 * S, y: y1 + 4.5 * S }, { x: x2, y: y1 + 4.5 * S }]
        ];
        modules = [
            { x: x1 + 3 * S, y: y1 + 2.75 * S, w: 5.8 * S, h: 5.3 * S, type: 'room', label: 'Sala Principal', rotation: 0 },
            { x: x1 + 3 * S, y: y1 + 7.25 * S, w: 5.8 * S, h: 3.3 * S, type: 'room', label: 'Terraza', rotation: 0 },
            { x: x1 + 9 * S, y: y1 + 2.25 * S, w: 5.8 * S, h: 4.3 * S, type: 'room', label: 'Dormitorio', rotation: 0 },
            { x: x1 + 9 * S, y: y1 + 6.75 * S, w: 5.8 * S, h: 4.3 * S, type: 'room', label: 'Cocina y Comedor', rotation: 0 },
            { x: x1 + 3 * S, y: y1, w: 1.2 * S, h: 14, type: 'door', label: '', rotation: 0 },
            { x: x1 + 3 * S, y: y1 + 5.5 * S, w: 2.2 * S, h: 14, type: 'window', label: '', rotation: 0 },
            { x: x1 + 9 * S, y: y1, w: 2.2 * S, h: 14, type: 'window', label: '', rotation: 0 },
            { x: x1 + 6 * S, y: y1 + 2.3 * S, w: 0.95 * S, h: 14, type: 'door', label: '', rotation: Math.PI / 2 },
            { x: x1 + 6 * S, y: y1 + 6.8 * S, w: 0.95 * S, h: 14, type: 'door', label: '', rotation: Math.PI / 2 },
            { x: x1 + 2.6 * S, y: y1 + 2.6 * S, w: 2.4 * S, h: 1.0 * S, type: 'sofa', label: 'Sofá', rotation: 0 },
            { x: x1 + 9.2 * S, y: y1 + 2.2 * S, w: 2.0 * S, h: 2.1 * S, type: 'bed', label: 'Cama', rotation: 0 },
            { x: x1 + 9.2 * S, y: y1 + 5.8 * S, w: 2.0 * S, h: 1.15 * S, type: 'table', label: 'Comedor', rotation: 0 },
            { x: x1 + 9.2 * S, y: y2 - 0.65 * S, w: 3.0 * S, h: 0.72 * S, type: 'kitchen', label: 'Cocina', rotation: 0 },
            { x: x1 + 1.4 * S, y: y1 + 1.2 * S, w: 2.2 * S, h: 1.1 * S, type: 'stairs', label: 'Escalera', rotation: 0 }
        ];
        showToast("Plantilla Casa Moderna (108 m²) cargada");
    }
    window.fitToScreen();
    if (is3DActive) build3DScene();
    emitStats();
};

