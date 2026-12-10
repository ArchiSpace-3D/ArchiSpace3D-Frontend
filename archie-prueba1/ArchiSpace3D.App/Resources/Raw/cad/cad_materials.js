// ==================== MOTOR 3D ARQUITECTÓNICO PRO + AR CÁMARA + VR 1ª PERSONA ====================
function loadScriptWithFallback(primarySrc, fallbackSrc, onLoad, onError) {
    const s = document.createElement('script');
    s.src = primarySrc;
    s.onload = onLoad;
    s.onerror = () => {
        if (!fallbackSrc) { onError && onError(); return; }
        const fb = document.createElement('script');
        fb.src = fallbackSrc;
        fb.onload = onLoad;
        fb.onerror = onError;
        document.head.appendChild(fb);
    };
    document.head.appendChild(s);
}

let _threeLoadState = 'idle';
const _threeCallbacks = [];

function loadThreeJs(callback, onError) {
    if (window.THREE && window.THREE.OrbitControls) {
        callback && callback();
        return;
    }
    _threeCallbacks.push({ callback, onError });
    if (_threeLoadState === 'loading') return;
    _threeLoadState = 'loading';

    const flushOk = () => {
        _threeLoadState = 'loaded';
        while (_threeCallbacks.length > 0) {
            const item = _threeCallbacks.shift();
            try { item.callback && item.callback(); } catch (_) {}
        }
    };
    const flushErr = () => {
        _threeLoadState = 'idle';
        while (_threeCallbacks.length > 0) {
            const item = _threeCallbacks.shift();
            try { item.onError && item.onError(); } catch (_) {}
        }
    };

    loadScriptWithFallback(
        "three.min.js",
        "https://cdnjs.cloudflare.com/ajax/libs/three.js/r128/three.min.js",
        () => {
            loadScriptWithFallback(
                "OrbitControls.js",
                "https://cdn.jsdelivr.net/npm/three@0.128.0/examples/js/controls/OrbitControls.js",
                () => {
                    loadScriptWithFallback(
                        "GLTFLoader.js",
                        "https://cdn.jsdelivr.net/npm/three@0.128.0/examples/js/loaders/GLTFLoader.js",
                        flushOk,
                        flushOk
                    );
                },
                flushErr
            );
        },
        flushErr
    );
}

// ==================== TEXTURAS PROCEDURALES OFFLINE ====================
let _procCanvases = null;

function createPatternCanvas(size, drawFn) {
    try {
        const c = document.createElement('canvas');
        c.width = size; c.height = size;
        if (!c.getContext) return null;
        const g = c.getContext('2d');
        if (!g) return null;
        drawFn(g, size);
        return c;
    } catch (_) { return null; }
}

function getProceduralCanvases() {
    if (_procCanvases) return _procCanvases;
    const woodFloor = createPatternCanvas(256, (g, s) => {
        g.fillStyle = '#D9C3A3';
        g.fillRect(0, 0, s, s);
        const rows = 8, rowH = s / rows;
        for (let r = 0; r < rows; r++) {
            const tone = (r % 3 === 0) ? 'rgba(130,90,48,0.08)' : (r % 2 === 0 ? 'rgba(255,255,255,0.08)' : 'rgba(90,60,30,0.05)');
            g.fillStyle = tone;
            g.fillRect(0, r * rowH, s, rowH);
            g.strokeStyle = 'rgba(85,58,32,0.22)';
            g.lineWidth = 1.2;
            g.beginPath(); g.moveTo(0, r * rowH); g.lineTo(s, r * rowH); g.stroke();
            const jointX = ((r * 89) % (s - 40)) + 20;
            g.beginPath(); g.moveTo(jointX, r * rowH); g.lineTo(jointX, (r + 1) * rowH); g.stroke();
            g.strokeStyle = 'rgba(110,75,40,0.08)';
            g.lineWidth = 1;
            for (let k = 0; k < 4; k++) {
                const gy = r * rowH + ((k + 1) / 5) * rowH;
                g.beginPath(); g.moveTo(0, gy); g.lineTo(s, gy + ((k % 2 === 0) ? 1.5 : -1.5)); g.stroke();
            }
        }
    });

    const stoneTile = createPatternCanvas(256, (g, s) => {
        g.fillStyle = '#DFE5EC';
        g.fillRect(0, 0, s, s);
        const cells = 4, step = s / cells;
        for (let y = 0; y < cells; y++) {
            for (let x = 0; x < cells; x++) {
                g.fillStyle = ((x + y) % 2 === 0) ? 'rgba(255,255,255,0.16)' : 'rgba(148,163,184,0.12)';
                g.fillRect(x * step + 1, y * step + 1, step - 2, step - 2);
            }
        }
        g.strokeStyle = 'rgba(100,116,139,0.28)';
        g.lineWidth = 1.6;
        for (let i = 0; i <= cells; i++) {
            const p = i * step;
            g.beginPath(); g.moveTo(p, 0); g.lineTo(p, s); g.stroke();
            g.beginPath(); g.moveTo(0, p); g.lineTo(s, p); g.stroke();
        }
    });

    const plaster = createPatternCanvas(128, (g, s) => {
        g.fillStyle = '#FFFFFF';
        g.fillRect(0, 0, s, s);
        for (let i = 0; i < 180; i++) {
            const px = (i * 47) % s, py = (i * 83) % s;
            g.fillStyle = (i % 2 === 0) ? 'rgba(15,23,42,0.03)' : 'rgba(148,163,184,0.04)';
            g.fillRect(px, py, 2, 2);
        }
    });

    _procCanvases = { woodFloor, stoneTile, plaster };
    return _procCanvases;
}

function makeTiledTexture(canvasSrc, repeatX, repeatY) {
    if (!canvasSrc || !THREE.CanvasTexture) return null;
    const tex = new THREE.CanvasTexture(canvasSrc);
    tex.wrapS = THREE.RepeatWrapping;
    tex.wrapT = THREE.RepeatWrapping;
    tex.repeat.set(Math.max(1, repeatX), Math.max(1, repeatY));
    return tex;
}

function makeSkyTexture(preset, dark) {
    const c = createPatternCanvas(256, (g, s) => {
        const grad = g.createLinearGradient(0, 0, 0, s);
        if (preset === 'sunset') {
            grad.addColorStop(0.0, '#1E1B4B');
            grad.addColorStop(0.42, '#7C2D12');
            grad.addColorStop(0.62, '#FB923C');
            grad.addColorStop(1.0, '#FDE68A');
        } else if (preset === 'night') {
            grad.addColorStop(0.0, '#020617');
            grad.addColorStop(0.55, '#0F172A');
            grad.addColorStop(1.0, '#1E293B');
        } else {
            grad.addColorStop(0.0, dark ? '#0F172A' : '#38BDF8');
            grad.addColorStop(0.52, dark ? '#1E293B' : '#BAE6FD');
            grad.addColorStop(1.0, dark ? '#334155' : '#F1F5F9');
        }
        g.fillStyle = grad;
        g.fillRect(0, 0, s, s);
        if (preset === 'night') {
            g.fillStyle = 'rgba(255,255,255,0.75)';
            for (let i = 0; i < 60; i++) {
                const sx = (i * 73 + 17) % s, sy = (i * 41 + 9) % (s * 0.55);
                g.fillRect(sx, sy, 1.5, 1.5);
            }
        }
    });
    return c ? new THREE.CanvasTexture(c) : null;
}

