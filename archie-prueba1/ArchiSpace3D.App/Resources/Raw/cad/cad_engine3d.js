// ==================== MOTOR 3D ARQUITECTÓNICO (ESCENA, ILUMINACIÓN, MUROS Y MOBILIARIO) ====================
// ==================== INICIALIZACIÓN & LIMPIEZA 3D ====================
function init3D() {
    const container = document.getElementById('three-container');
    scene = new THREE.Scene();

    lightsGroup = new THREE.Group();
    scene.add(lightsGroup);

    planGroup = new THREE.Group();
    scene.add(planGroup);

    camera = new THREE.PerspectiveCamera(46, window.innerWidth / Math.max(1, window.innerHeight), 1, 9000);
    camera.position.set(340, 390, 420);

    stereoCam = THREE.StereoCamera ? new THREE.StereoCamera() : null;
    if (stereoCam) {
        stereoCam.aspect = 0.5;
        stereoCam.eyeSep = 2.8;
    }

    renderer = new THREE.WebGLRenderer({ antialias: true, preserveDrawingBuffer: true, alpha: true });
    renderer.setPixelRatio(Math.min(window.devicePixelRatio || 1, 2));
    renderer.setSize(window.innerWidth, window.innerHeight);
    renderer.setClearColor(0x000000, 0);
    renderer.shadowMap.enabled = true;
    renderer.shadowMap.type = THREE.PCFSoftShadowMap;
    renderer.toneMapping = THREE.ACESFilmicToneMapping;
    renderer.toneMappingExposure = 1.1;

    container.innerHTML = '';
    container.appendChild(renderer.domElement);

    controls = new THREE.OrbitControls(camera, renderer.domElement);
    controls.enableDamping = true;
    controls.dampingFactor = 0.07;
    controls.maxPolarAngle = Math.PI / 2 - 0.03;
    controls.autoRotateSpeed = 1.6;

    attachThreeInteractions(renderer.domElement);
    is3DInitialized = true;
    start3DLoop();
}

function disposeGroupChildren(group) {
    if (!group) return;
    const disposedGeos = new Set();
    const disposedMats = new Set();
    group.traverse((obj) => {
        if (obj.geometry && !disposedGeos.has(obj.geometry)) {
            disposedGeos.add(obj.geometry);
            obj.geometry.dispose();
        }
        if (obj.material) {
            const list = Array.isArray(obj.material) ? obj.material : [obj.material];
            for (const mat of list) {
                if (mat && !disposedMats.has(mat)) {
                    disposedMats.add(mat);
                    if (mat.map) mat.map.dispose();
                    mat.dispose();
                }
            }
        }
        if (obj.shadow && obj.shadow.map) {
            obj.shadow.map.dispose();
            obj.shadow.map = null;
        }
    });
    while (group.children.length > 0) group.remove(group.children[0]);
}

function configure3DLighting() {
    if (!lightsGroup) return;
    disposeGroupChildren(lightsGroup);
    skyDomeMesh = null;

    let bgHex, fogHex, hemiSky, hemiGnd, sunCol, sunInt, sunPos, interiorLight = false;
    if (lightingPreset === 'sunset') {
        bgHex = isDarkTheme ? 0x1E1824 : 0xF3DFC8;
        fogHex = bgHex; hemiSky = 0xFFD9B3; hemiGnd = 0x5C4B51;
        sunCol = 0xFFA552; sunInt = 1.18; sunPos = [460, 220, 260];
        interiorLight = true;
    } else if (lightingPreset === 'night') {
        bgHex = 0x0B101B; fogHex = bgHex; hemiSky = 0x334D7A; hemiGnd = 0x0F172A;
        sunCol = 0x93C5FD; sunInt = 0.52; sunPos = [-280, 420, -240];
        interiorLight = true;
    } else {
        bgHex = isDarkTheme ? 0x111319 : 0xEAF0F6;
        fogHex = bgHex; hemiSky = 0xFFFFFF; hemiGnd = isDarkTheme ? 0x262936 : 0xCBD5E1;
        sunCol = 0xFFFDF8; sunInt = 0.98; sunPos = [320, 520, 280];
    }

    if (arCameraEnabled) {
        scene.background = null;
        scene.fog = null;
    } else {
        scene.background = new THREE.Color(bgHex);
        scene.fog = new THREE.Fog(fogHex, 1200, 2600);
        if (vrWalkEnabled) {
            const skyTex = makeSkyTexture(lightingPreset, isDarkTheme);
            if (skyTex) {
                skyDomeMesh = new THREE.Mesh(
                    new THREE.SphereGeometry(1900, 28, 18),
                    new THREE.MeshBasicMaterial({ map: skyTex, side: THREE.BackSide, fog: false })
                );
                lightsGroup.add(skyDomeMesh);
            }
        }
    }

    const hemi = new THREE.HemisphereLight(hemiSky, hemiGnd, vrWalkEnabled ? 0.88 : 0.78);
    lightsGroup.add(hemi);

    const sun = new THREE.DirectionalLight(sunCol, sunInt);
    sun.position.set(sunPos[0], sunPos[1], sunPos[2]);
    sun.castShadow = true;
    sun.shadow.mapSize.width = 1024;
    sun.shadow.mapSize.height = 1024;
    sun.shadow.camera.near = 40;
    sun.shadow.camera.far = 1800;
    const d = 550;
    sun.shadow.camera.left = -d; sun.shadow.camera.right = d;
    sun.shadow.camera.top = d; sun.shadow.camera.bottom = -d;
    sun.shadow.bias = -0.0005;
    lightsGroup.add(sun);

    const rim = new THREE.DirectionalLight(0xBFD7FF, 0.34);
    rim.position.set(-340, 240, -300);
    lightsGroup.add(rim);

    // Iluminación ambiental cálida por habitación en VR / Atardecer / Noche
    if (interiorLight || vrWalkEnabled) {
        const bounds = getPlanCentroid();
        const rooms = modules.filter(m => (m.type || 'room') === 'room').slice(0, 4);
        if (rooms.length > 0) {
            for (const rm of rooms) {
                const bulb = new THREE.PointLight(0xFFE0B2, vrWalkEnabled ? 0.65 : 0.75, 420, 1.5);
                bulb.position.set(rm.x - bounds.cx, 118, rm.y - bounds.cy);
                lightsGroup.add(bulb);
            }
        } else {
            const warmBulb = new THREE.PointLight(0xFFD28E, 0.9, 620, 1.4);
            warmBulb.position.set(0, 115, 0);
            lightsGroup.add(warmBulb);
        }
    }

    // Suelo de estudio / paisaje exterior VR o sombra transparente AR
    const groundGeo = new THREE.PlaneGeometry(5000, 5000);
    const groundCol = vrWalkEnabled
        ? (lightingPreset === 'night' ? 0x152028 : (lightingPreset === 'sunset' ? 0x5E6248 : 0x7E9672))
        : (isDarkTheme || lightingPreset === 'night' ? 0x111520 : 0xE2E8F0);
    const groundMat = arCameraEnabled
        ? new THREE.ShadowMaterial({ opacity: 0.34 })
        : new THREE.MeshStandardMaterial({ color: groundCol, roughness: 0.94 });
    const ground = new THREE.Mesh(groundGeo, groundMat);
    ground.rotation.x = -Math.PI / 2;
    ground.position.y = -4.2 + (arCameraEnabled ? arMaquetteYOffset : 0);
    ground.receiveShadow = true;
    lightsGroup.add(ground);

    if (!arCameraEnabled && !vrWalkEnabled) {
        const grid = new THREE.GridHelper(
            2400, 48,
            lightingPreset === 'night' || isDarkTheme ? 0x2A3650 : 0xB8C5D6,
            lightingPreset === 'night' || isDarkTheme ? 0x1A2133 : 0xD3DCE6
        );
        grid.position.y = -3.8;
        lightsGroup.add(grid);
    }

    // Anillo retícula AR cuando superponemos maqueta sobre cámara en vivo
    if (arCameraEnabled && !vrWalkEnabled) {
        const bounds = getPlanCentroid();
        const rOut = Math.max(120, bounds.radius * 1.15) * arMaquetteScale;
        const ring = new THREE.Mesh(
            new THREE.RingGeometry(rOut - 3, rOut, 48).rotateX(-Math.PI / 2),
            new THREE.MeshBasicMaterial({ color: 0x38BDF8, transparent: true, opacity: 0.65, side: THREE.DoubleSide })
        );
        ring.position.y = -2.5 + arMaquetteYOffset;
        lightsGroup.add(ring);
    }
}

function getPlanCentroid() {
    if (typeof syncActiveFloorStore === 'function') syncActiveFloorStore();
    let minX = Infinity, minY = Infinity, maxX = -Infinity, maxY = -Infinity;
    const list = (Array.isArray(floors) && floors.length > 0) ? floors : [{ points, modules }];
    for (const fl of list) {
        for (const path of (fl.points || [])) {
            for (const p of path) {
                minX = Math.min(minX, p.x); minY = Math.min(minY, p.y);
                maxX = Math.max(maxX, p.x); maxY = Math.max(maxY, p.y);
            }
        }
        for (const m of (fl.modules || [])) {
            const w = m.w || 100, h = m.h || 100;
            minX = Math.min(minX, m.x - w / 2); minY = Math.min(minY, m.y - h / 2);
            maxX = Math.max(maxX, m.x + w / 2); maxY = Math.max(maxY, m.y + h / 2);
        }
    }
    if (!isFinite(minX)) return { cx: window.innerWidth / 2, cy: window.innerHeight / 2, w: 300, h: 300, radius: 220 };
    const w = Math.max(180, maxX - minX + 90);
    const h = Math.max(180, maxY - minY + 90);
    return { cx: (minX + maxX) / 2, cy: (minY + maxY) / 2, w, h, radius: Math.max(w, h) * 0.65 };
}

function addBox(parent, w, h, d, mat, x, y, z, shadow = true) {
    const mesh = new THREE.Mesh(new THREE.BoxGeometry(w, h, d), mat);
    mesh.position.set(x, y, z);
    if (shadow) { mesh.castShadow = true; mesh.receiveShadow = true; }
    parent.add(mesh);
    return mesh;
}

function addCyl(parent, rt, rb, h, mat, x, y, z, shadow = true) {
    const mesh = new THREE.Mesh(new THREE.CylinderGeometry(rt, rb, h, 14), mat);
    mesh.position.set(x, y, z);
    if (shadow) { mesh.castShadow = true; mesh.receiveShadow = true; }
    parent.add(mesh);
    return mesh;
}

// ==================== VANOS REALES EN MUROS (PUERTAS Y VENTANAS) ====================
function getOpeningMetrics(wallHeight) {
    const dh = Math.min(wallHeight * 0.84, 108);
    const sillY = Math.min(wallHeight * 0.34, 46);
    const winTop = Math.min(wallHeight - 6, sillY + Math.min(wallHeight * 0.48, 62));
    return { dh, sillY, winTop, winSpanH: Math.max(12, winTop - sillY) };
}

function collectSegmentOpenings(p1, p2, length, wallThickness, sourceModules) {
    const dx = p2.x - p1.x, dy = p2.y - p1.y;
    const ux = dx / length, uy = dy / length;
    const nx = -uy, ny = ux;
    const wallAngle = Math.atan2(dy, dx);
    const raw = [];
    const mods = sourceModules || modules;

    for (const m of mods) {
        if (m.type !== 'door' && m.type !== 'window') continue;
        const proj = (m.x - p1.x) * ux + (m.y - p1.y) * uy;
        const perp = Math.abs((m.x - p1.x) * nx + (m.y - p1.y) * ny);
        const aligned = Math.abs(Math.cos((m.rotation || 0) - wallAngle)) >= 0.78;
        if (!aligned || perp > Math.max(18, wallThickness * 2.1)) continue;
        if (proj < -10 || proj > length + 10) continue;

        const halfSpan = (m.w || 45) * 0.48;
        const s = Math.max(2, proj - halfSpan);
        const e = Math.min(length - 2, proj + halfSpan);
        if (e - s >= 6) raw.push({ start: s, end: e, type: m.type });
    }

    if (raw.length === 0) return [];
    raw.sort((a, b) => a.start - b.start);
    const merged = [raw[0]];
    for (let i = 1; i < raw.length; i++) {
        const prev = merged[merged.length - 1];
        const cur = raw[i];
        if (cur.start <= prev.end + 1) {
            prev.end = Math.max(prev.end, cur.end);
            if (cur.type === 'door') prev.type = 'door';
        } else {
            merged.push(cur);
        }
    }
    return merged;
}

// Obstáculos sólidos para colisión VR (puertas abiertas dejan pasar)
let vrWallObstacles = [];

function registerSolidWallCollision(p1, p2, length, openings, bounds, floorIdx) {
    const ux = (p2.x - p1.x) / length, uy = (p2.y - p1.y) / length;
    const fIdx = (typeof floorIdx === 'number') ? floorIdx : 0;
    const addSpan = (a, b) => {
        if (b - a < 4) return;
        vrWallObstacles.push({
            floorIdx: fIdx,
            x1: p1.x + ux * a - bounds.cx,
            z1: p1.y + uy * a - bounds.cy,
            x2: p1.x + ux * b - bounds.cx,
            z2: p1.y + uy * b - bounds.cy
        });
    };
    let cursor = 0;
    for (const iv of openings) {
        if (iv.start > cursor + 2) addSpan(cursor, iv.start);
        if (iv.type !== 'door') addSpan(iv.start, iv.end); // Ventanas sí bloquean paso; puertas dejan pasar
        cursor = Math.max(cursor, iv.end);
    }
    if (cursor < length - 2) addSpan(cursor, length);
}

function buildSegmentedWall(g, length, wallHeight, wallThickness, mats, openings, op) {
    const halfL = length / 2;
    const emitSolid = (a, b) => {
        const startPad = a <= 0.5 ? wallThickness * 0.35 : 0;
        const endPad = b >= length - 0.5 ? wallThickness * 0.35 : 0;
        const sa = a - startPad, sb = b + endPad;
        const segW = sb - sa;
        if (segW < 1) return;
        const cx = (sa + sb) / 2 - halfL;
        addBox(g, segW, wallHeight, wallThickness, mats.wall, cx, wallHeight / 2, 0);
        addBox(g, segW + 0.4, 2.2, wallThickness + 0.4, mats.wallCap, cx, wallHeight + 1.1, 0, false);
        // Zócalo / guardaescoba arquitectónico interior y exterior
        addBox(g, segW, 3.8, wallThickness + 1.0, mats.baseboard, cx, 1.9, 0, false);
    };

    if (!openings || openings.length === 0) {
        emitSolid(0, length);
        return;
    }

    let cursor = 0;
    for (const iv of openings) {
        if (iv.start > cursor + 0.5) emitSolid(cursor, iv.start);
        const openW = iv.end - iv.start;
        const cx = (iv.start + iv.end) / 2 - halfL;

        if (iv.type === 'door') {
            const lintelH = wallHeight - op.dh;
            if (lintelH > 1.5) {
                addBox(g, openW, lintelH, wallThickness, mats.wall, cx, op.dh + lintelH / 2, 0);
                addBox(g, openW + 0.4, 2.2, wallThickness + 0.4, mats.wallCap, cx, wallHeight + 1.1, 0, false);
            }
        } else {
            if (op.sillY > 1.5) {
                addBox(g, openW, op.sillY, wallThickness, mats.wall, cx, op.sillY / 2, 0);
                addBox(g, openW, 3.8, wallThickness + 1.0, mats.baseboard, cx, 1.9, 0, false);
            }
            const headerH = wallHeight - op.winTop;
            if (headerH > 1.5) {
                addBox(g, openW, headerH, wallThickness, mats.wall, cx, op.winTop + headerH / 2, 0);
                addBox(g, openW + 0.4, 2.2, wallThickness + 0.4, mats.wallCap, cx, wallHeight + 1.1, 0, false);
            }
        }
        cursor = Math.max(cursor, iv.end);
    }

    if (cursor < length - 0.5) emitSolid(cursor, length);
}

// ==================== DETALLE DE VENTANAS, PUERTAS Y MOBILIARIO 3D ====================
function build3DFurniture(m, group, wallHeight, wallThickness, mats, op) {
    const w = m.w || 80, h = m.h || 80;
    const t = m.type;

    if (t === 'door') {
        const dh = op.dh;
        const frameT = 3.2;
        const frameDepth = wallThickness + 2.8;
        // Marco completo con moldura + umbral metálico
        addBox(group, frameT, dh, frameDepth, mats.woodDark, -w / 2 + frameT / 2, dh / 2, 0);
        addBox(group, frameT, dh, frameDepth, mats.woodDark, w / 2 - frameT / 2, dh / 2, 0);
        addBox(group, w + 2, frameT, frameDepth + 0.6, mats.woodDark, 0, dh - frameT / 2, 0);
        addBox(group, w - frameT * 2, 1.2, wallThickness + 1.2, mats.metal, 0, 0.6, 0, false);

        // Hoja abierta 80° hacia el interior para despejar el vano en maqueta 3D y paso VR
        const leafW = Math.max(10, w - frameT * 2);
        const leafH = Math.max(12, dh - frameT);
        const pivot = new THREE.Group();
        pivot.position.set(-w / 2 + frameT, 0, 0);
        pivot.rotation.y = 1.40;
        addBox(pivot, leafW, leafH, 3.2, mats.wood, leafW / 2, leafH / 2, 0);
        addBox(pivot, leafW * 0.66, leafH * 0.34, 3.8, mats.woodDark, leafW / 2, leafH * 0.68, 0, false);
        addBox(pivot, leafW * 0.66, leafH * 0.32, 3.8, mats.woodDark, leafW / 2, leafH * 0.25, 0, false);
        // Bisagras y manijas ambos lados
        addCyl(pivot, 0.9, 0.9, 5, mats.metal, 0.4, dh * 0.22, 1.6, false);
        addCyl(pivot, 0.9, 0.9, 5, mats.metal, 0.4, dh * 0.78, 1.6, false);
        [-1, 1].forEach(side => {
            addBox(pivot, 1.8, 3.8, 1.4, mats.metal, leafW - 6.5, dh * 0.46, side * 2.1, false);
            addBox(pivot, 6.0, 1.4, 1.4, mats.metal, leafW - 8.5, dh * 0.46, side * 3.1, false);
        });
        group.add(pivot);
    } else if (t === 'window') {
        const sillY = op.sillY;
        const wh = op.winSpanH;
        const ft = 2.6;
        const frameDepth = wallThickness + 2.6;
        // Botaguas / alféizar biselado exterior e interior
        addBox(group, w + 8, 3.2, wallThickness + 8.5, mats.wallCap, 0, sillY + 0.5, 0);
        addBox(group, w + 6, 1.2, wallThickness + 6.5, mats.frame, 0, sillY - 1.4, 0, false);
        // Marco perimetral aluminio oscuro + parteluz + tragaluz superior
        addBox(group, w, ft, frameDepth, mats.frame, 0, sillY + wh - ft / 2, 0);
        addBox(group, w, ft, frameDepth, mats.frame, 0, sillY + ft * 0.9, 0);
        addBox(group, ft, wh, frameDepth, mats.frame, -w / 2 + ft / 2, sillY + wh / 2, 0);
        addBox(group, ft, wh, frameDepth, mats.frame, w / 2 - ft / 2, sillY + wh / 2, 0);
        addBox(group, 2.0, wh - ft, 3.4, mats.frame, 0, sillY + wh / 2, 0, false);
        if (w >= 50) {
            addBox(group, w - ft * 2, 1.8, 3.2, mats.frame, 0, sillY + wh * 0.70, 0, false);
        }
        // Cierre metálico central de hoja corrediza
        addBox(group, 1.2, 4.5, 4.0, mats.metal, 2.0, sillY + wh * 0.42, 0, false);
        // Cristal arquitectónico transparente doble (deja ver dentro y a través del muro)
        addBox(group, Math.max(6, w - ft * 2), Math.max(6, wh - ft * 2), 1.4, mats.glass, 0, sillY + wh / 2, 0, false);
    } else if (t === 'column') {
        addBox(group, w + 5, 4.5, h + 5, mats.baseboard, 0, 2.25, 0);
        addBox(group, w, wallHeight, h, mats.concrete, 0, wallHeight / 2, 0);
        addBox(group, w + 3, 3.5, h + 3, mats.wallCap, 0, wallHeight - 1.75, 0, false);
    } else if (t === 'stairs') {
        const steps = 10;
        const stepW = w / steps;
        const maxH = Math.min(wallHeight, 130);
        const stepH = maxH / steps;
        for (let s = 0; s < steps; s++) {
            const sh = (s + 1) * stepH;
            addBox(group, stepW - 0.8, 3.2, h, mats.wood, -w / 2 + stepW * (s + 0.5), sh - 1.6, 0);
            addBox(group, stepW * 0.45, Math.max(2, sh - 3.2), h * 0.25, mats.frame, -w / 2 + stepW * (s + 0.5), (sh - 3.2) / 2, 0);
        }
        // Baranda de acero lateral continua + postes verticales
        const railH = 38;
        [-h / 2 + 2.5, h / 2 - 2.5].forEach(rz => {
            addCyl(group, 1.1, 1.1, railH, mats.metal, -w / 2 + 6, stepH + railH / 2, rz, false);
            addCyl(group, 1.1, 1.1, railH, mats.metal, 0, maxH * 0.5 + railH / 2, rz, false);
            addCyl(group, 1.1, 1.1, railH, mats.metal, w / 2 - 6, maxH + railH / 2, rz, false);
            const railLen = Math.hypot(w - 10, maxH - stepH);
            const railMesh = addBox(group, railLen, 2.2, 2.2, mats.frame, 0, (maxH + stepH) / 2 + railH, rz, false);
            railMesh.rotation.z = Math.atan2(maxH - stepH, w - 10);
        });
    } else if (t === 'sofa') {
        // Patas metálicas + base + cojines modulares + almohadones + mesa de centro
        [[-1, -1], [1, -1], [-1, 1], [1, 1]].forEach(([sx, sz]) => {
            addCyl(group, 1.2, 0.9, 5, mats.frame, sx * (w * 0.42), 2.5, sz * (h * 0.38));
        });
        addBox(group, w, 12, h, mats.fabric, 0, 11, 0);
        const seats = w >= 85 ? 3 : 2;
        const sw = (w * 0.78) / seats;
        for (let i = 0; i < seats; i++) {
            const cx = -w * 0.39 + sw * (i + 0.5);
            addBox(group, sw - 1.8, 5.5, h * 0.74, mats.pillow, cx, 19.5, h * 0.08);
            addBox(group, sw - 2.2, 16, h * 0.16, mats.fabricDark, cx, 26, -h * 0.28);
        }
        addBox(group, w, 24, h * 0.20, mats.fabricDark, 0, 22, -h * 0.40);
        addBox(group, w * 0.11, 20, h, mats.fabricDark, -w * 0.445, 17, 0);
        addBox(group, w * 0.11, 20, h, mats.fabricDark, w * 0.445, 17, 0);
        // Mesa de centro minimalista si hay espacio
        if (w >= 80) {
            const cty = 14, ctw = w * 0.46, ctd = Math.min(26, h * 0.48);
            addBox(group, ctw, 2.2, ctd, mats.glass, 0, cty, h * 0.92, false);
            addBox(group, ctw * 0.85, 1.5, ctd * 0.8, mats.wood, 0, 5, h * 0.92);
        }
    } else if (t === 'bed') {
        // Patas + base madera + colchón + edredón doblado + almohadas + veladores laterales
        [[-1, -1], [1, -1], [-1, 1], [1, 1]].forEach(([sx, sz]) => {
            addCyl(group, 1.4, 1.1, 6, mats.woodDark, sx * (w * 0.44), 3, sz * (h * 0.44));
        });
        addBox(group, w, 9, h, mats.woodDark, 0, 10.5, 0);
        addBox(group, w - 4, 10, h - 4, mats.linen, 0, 19.5, 0);
        addBox(group, w - 2, 11.2, h * 0.62, mats.fabric, 0, 20.5, h * 0.17);
        addBox(group, w + 4, 42, 5.5, mats.woodDark, 0, 24, -h / 2 + 2.8);
        addBox(group, w * 0.36, 5.5, h * 0.18, mats.pillow, -w * 0.22, 26.5, -h * 0.31);
        addBox(group, w * 0.36, 5.5, h * 0.18, mats.pillow, w * 0.22, 26.5, -h * 0.31);
        // Mesitas de noche + lámparas cálidas
        [-w / 2 - 14, w / 2 + 14].forEach(nx => {
            addBox(group, 18, 22, 18, mats.wood, nx, 11, -h * 0.36);
            addCyl(group, 4.5, 5.5, 8, mats.linen, nx, 28, -h * 0.36, false);
            addCyl(group, 1.2, 1.6, 5, mats.metal, nx, 24, -h * 0.36, false);
        });
    } else if (t === 'table') {
        const th = 36;
        addBox(group, w, 3.6, h, mats.wood, 0, th, 0);
        [[-1, -1], [1, -1], [-1, 1], [1, 1]].forEach(([sx, sz]) => {
            addBox(group, 3.2, th - 1, 3.2, mats.frame, sx * (w / 2 - 6), (th - 1) / 2, sz * (h / 2 - 6));
        });
        // Centro de mesa
        addCyl(group, 6.5, 4.5, 3.2, mats.ceramic, 0, th + 3.2, 0, false);
        // 4 sillas completas con espaldar
        [-w * 0.26, w * 0.26].forEach(cx => {
            [-1, 1].forEach(dir => {
                const cz = dir * (h / 2 + 12);
                addBox(group, 18, 3, 17, mats.fabric, cx, 21, cz);
                addBox(group, 18, 20, 2.8, mats.fabricDark, cx, 31, cz + dir * 7.2);
                [[-7, -6], [7, -6], [-7, 6], [7, 6]].forEach(([lx, lz]) => {
                    addBox(group, 1.8, 20, 1.8, mats.frame, cx + lx, 10, cz + lz);
                });
            });
        });
    } else if (t === 'kitchen') {
        addBox(group, w, 42, h, mats.cabinet, 0, 21, 0);
        // Puertas de gabinetes frontales con tiradores
        const doors = Math.max(2, Math.round(w / 28));
        const dw = (w - 4) / doors;
        for (let i = 0; i < doors; i++) {
            const dx = -w / 2 + 2 + dw * (i + 0.5);
            addBox(group, dw - 2, 34, 1.4, mats.wallCap, dx, 21, h / 2 + 0.4, false);
            addBox(group, 1.2, 7, 1.8, mats.metal, dx - dw * 0.3, 29, h / 2 + 1.4, false);
        }
        addBox(group, w + 2.5, 3.2, h + 2.5, mats.countertop, 0, 43.6, 0);
        // Estufa vitrocerámica + 4 quemadores + tarja + grifo cuello de ganso
        addBox(group, w * 0.30, 1.2, h * 0.58, mats.frame, -w * 0.24, 45.6, 0, false);
        [-w * 0.29, -w * 0.19].forEach(bx => {
            [-h * 0.14, h * 0.14].forEach(bz => {
                addCyl(group, 3.6, 3.6, 0.6, mats.wallCap, bx, 46.4, bz, false);
            });
        });
        addBox(group, w * 0.26, 1.2, h * 0.54, mats.metal, w * 0.22, 45.4, 0, false);
        addCyl(group, 1.2, 1.4, 12, mats.metal, w * 0.22, 51, -h * 0.24, false);
        addBox(group, 1.8, 1.8, 7.5, mats.metal, w * 0.22, 57, -h * 0.14, false);
    } else if (t === 'bath') {
        // Tina / ducha con mampara de cristal transparente y grifería cromada
        addBox(group, w, 24, h, mats.ceramic, 0, 12, 0);
        addBox(group, w - 10, 16, h - 10, mats.glass, 0, 18, 0, false);
        addBox(group, 1.8, wallHeight * 0.68, h, mats.glass, w / 2 - 2, wallHeight * 0.34, 0, false);
        addCyl(group, 1.4, 1.4, wallHeight * 0.65, mats.metal, -w * 0.38, wallHeight * 0.32, 0, false);
        addCyl(group, 4.5, 3.0, 2.0, mats.metal, -w * 0.26, wallHeight * 0.63, 0, false);
    }
}

function build3DScene() {
    if (!is3DInitialized || !planGroup) return;
    disposeGroupChildren(planGroup);
    vrWallObstacles = [];
    pinBeacons3D = [];

    configure3DLighting();

    const bounds = getPlanCentroid();
    const wallHeight = cutawayEnabled ? 64 : 138;
    const wallThickness = 8.5;
    const opMetrics = getOpeningMetrics(wallHeight);

    const stylePalettes = {
        maquette: { wall: 0xF8FAFC, cap: 0x94A3B8, slab: 0xECEFF4, baseboard: 0x64748B },
        concrete: { wall: 0xB8B5AD, cap: 0x6B7280, slab: 0xD6D3CD, baseboard: 0x475569 },
        warm:     { wall: 0xEFE6D8, cap: 0x9C8368, slab: 0xE6DAC8, baseboard: 0x785D43 }
    };
    const sp = stylePalettes[materialStyle] || stylePalettes.maquette;
    const texSrc = getProceduralCanvases();

    const wallTex = texSrc.plaster ? makeTiledTexture(texSrc.plaster, 3, 2) : null;
    const mats = {
        wall: new THREE.MeshStandardMaterial({ color: sp.wall, map: wallTex, roughness: 0.78 }),
        wallCap: new THREE.MeshStandardMaterial({ color: sp.cap, roughness: 0.65 }),
        baseboard: new THREE.MeshStandardMaterial({ color: sp.baseboard, roughness: 0.55 }),
        slab: new THREE.MeshStandardMaterial({ color: isDarkTheme ? 0x1E222B : sp.slab, roughness: 0.9 }),
        concrete: new THREE.MeshStandardMaterial({ color: 0x9CA3AF, roughness: 0.85 }),
        wood: new THREE.MeshStandardMaterial({ color: 0xA67449, roughness: 0.58 }),
        woodDark: new THREE.MeshStandardMaterial({ color: 0x5C3D25, roughness: 0.68 }),
        frame: new THREE.MeshStandardMaterial({ color: 0x1E293B, roughness: 0.36, metalness: 0.58 }),
        metal: new THREE.MeshStandardMaterial({ color: 0xD4AF37, roughness: 0.28, metalness: 0.76 }),
        glass: new THREE.MeshStandardMaterial({
            color: 0x93C5FD, transparent: true, opacity: 0.24,
            roughness: 0.06, metalness: 0.30, depthWrite: false, side: THREE.DoubleSide
        }),
        fabric: new THREE.MeshStandardMaterial({ color: 0x64748B, roughness: 0.9 }),
        fabricDark: new THREE.MeshStandardMaterial({ color: 0x475569, roughness: 0.92 }),
        linen: new THREE.MeshStandardMaterial({ color: 0xF1F5F9, roughness: 0.88 }),
        pillow: new THREE.MeshStandardMaterial({ color: 0xE2E8F0, roughness: 0.84 }),
        cabinet: new THREE.MeshStandardMaterial({ color: 0xF8FAFC, roughness: 0.52 }),
        countertop: new THREE.MeshStandardMaterial({ color: 0x334155, roughness: 0.32 }),
        ceramic: new THREE.MeshStandardMaterial({ color: 0xFFFFFF, roughness: 0.22 })
    };

    if (typeof syncActiveFloorStore === 'function') syncActiveFloorStore();
    const renderAll = showAllFloors3D || vrWalkEnabled;
    const floorsToBuild = (Array.isArray(floors) && floors.length > 0)
        ? (renderAll ? floors.map((f, i) => ({ fl: f, idx: i })) : [{ fl: floors[activeFloorIdx], idx: activeFloorIdx }])
        : [{ fl: { elevation: 0, height: 2.8, points, modules }, idx: 0 }];

    const hasAnyGeom = floorsToBuild.some(x => (x.fl.points || []).length > 0 || (x.fl.modules || []).length > 0);
    if (hasAnyGeom) {
        addBox(planGroup, bounds.w, 6, bounds.h, mats.slab, 0, -3, 0, true);
    }

    for (const item of floorsToBuild) {
        const fl = item.fl;
        const fIdx = item.idx;
        const fPts = fl.points || [];
        const fMods = fl.modules || [];
        const baseY = renderAll ? (fl.elevation || fIdx * 2.95) * SCALE : 0;
        const floorGroup = new THREE.Group();
        floorGroup.position.set(0, baseY, 0);
        planGroup.add(floorGroup);

        // Losa de entrepiso para niveles superiores (Nivel 2, 3...)
        if (renderAll && fIdx > 0 && (fPts.length > 0 || fMods.length > 0)) {
            let fx1 = Infinity, fy1 = Infinity, fx2 = -Infinity, fy2 = -Infinity;
            for (const pth of fPts) for (const pt of pth) {
                fx1 = Math.min(fx1, pt.x); fy1 = Math.min(fy1, pt.y);
                fx2 = Math.max(fx2, pt.x); fy2 = Math.max(fy2, pt.y);
            }
            for (const fm of fMods) {
                const fw = fm.w || 100, fh = fm.h || 100;
                fx1 = Math.min(fx1, fm.x - fw / 2); fy1 = Math.min(fy1, fm.y - fh / 2);
                fx2 = Math.max(fx2, fm.x + fw / 2); fy2 = Math.max(fy2, fm.y + fh / 2);
            }
            if (isFinite(fx1)) {
                const sw = Math.max(80, fx2 - fx1 + 12), sh = Math.max(80, fy2 - fy1 + 12);
                addBox(floorGroup, sw, 7.5, sh, mats.slab, (fx1 + fx2) / 2 - bounds.cx, -3.75, (fy1 + fy2) / 2 - bounds.cy, true);
            }
        }

        // Pisos con textura procedural por habitación
        for (const m of fMods) {
            if ((m.type || 'room') !== 'room') continue;
            const w = m.w || 100, h = m.h || 100;
            const pal = roomPalette(m.label, isDarkTheme);
            const isWetOrDeck = /bañ|bano|cocin|terraz|patio|deck|jard/i.test(m.label || '');
            const floorTex = makeTiledTexture(isWetOrDeck ? texSrc.stoneTile : texSrc.woodFloor, w / 95, h / 95);
            const floorMat = new THREE.MeshStandardMaterial({
                color: isWetOrDeck ? 0xE8EEF2 : pal.floor3d,
                map: floorTex,
                roughness: isWetOrDeck ? 0.58 : 0.72
            });
            const floorMesh = addBox(floorGroup, w - 2, 2.2, h - 2, floorMat, m.x - bounds.cx, 1.1, m.y - bounds.cy, true);
            floorMesh.rotation.y = -(m.rotation || 0);
        }

        // Muros segmentados con vanos reales + colisión VR por nivel
        for (const path of fPts) {
            for (let i = 0; i < path.length - 1; i++) {
                const p1 = path[i], p2 = path[i + 1];
                const dx = p2.x - p1.x, dy = p2.y - p1.y;
                const length = Math.hypot(dx, dy);
                if (length < 2) continue;

                const angle = Math.atan2(dy, dx);
                const g = new THREE.Group();
                g.position.set((p1.x + p2.x) / 2 - bounds.cx, 0, (p1.y + p2.y) / 2 - bounds.cy);
                g.rotation.y = -angle;
                const openings = collectSegmentOpenings(p1, p2, length, wallThickness, fMods);
                registerSolidWallCollision(p1, p2, length, openings, bounds, fIdx);
                buildSegmentedWall(g, length, wallHeight, wallThickness, mats, openings, opMetrics);
                floorGroup.add(g);
            }
        }

        for (const m of fMods) {
            if ((m.type || 'room') === 'room') continue;
            const g = new THREE.Group();
            const baseM = (m.type === 'door' || m.type === 'window') ? 0 : 2;
            g.position.set(m.x - bounds.cx, baseM, m.y - bounds.cy);
            g.rotation.y = -(m.rotation || 0);
            build3DFurniture(m, g, wallHeight, wallThickness, mats, opMetrics);
            floorGroup.add(g);
        }
    }

    // Balizas 3D interactivas de sugerencias geolocalizadas
    if (showSuggestionPins && suggestionPins.length > 0 && THREE.SphereGeometry) {
        const origin = planOriginPx();
        suggestionPins.forEach(pin => {
            const px = (origin.x + pin.x * SCALE) - bounds.cx;
            const pz = (origin.y + pin.y * SCALE) - bounds.cy;
            const est = (pin.estado || '').toLowerCase();
            const colHex = est.includes('aprob') ? 0x34C759 : (est.includes('rechaz') ? 0xFF3B30 : 0xFF9500);

            const stemMat = new THREE.MeshBasicMaterial({ color: colHex, transparent: true, opacity: 0.72 });
            const stem = addCyl(planGroup, 1.0, 1.0, 26, stemMat, px, wallHeight + 13, pz, false);
            stem.userData = { pin };

            const head = new THREE.Mesh(
                new THREE.SphereGeometry(7.2, 16, 12),
                new THREE.MeshStandardMaterial({ color: colHex, emissive: colHex, emissiveIntensity: 0.38, roughness: 0.25 })
            );
            head.position.set(px, wallHeight + 29, pz);
            head.userData = { pin, baseY: wallHeight + 29 };
            planGroup.add(head);
            pinBeacons3D.push(head);
        });
    }

    // Modelos 3D importados (.glb / .gltf via THREE.GLTFLoader)
    renderImportedGlbModels();

    applyArMaquetteTransform();

    if (controls && !vrWalkEnabled) {
        controls.target.set(0, wallHeight * 0.25 + (arCameraEnabled ? arMaquetteYOffset : 0), 0);
        controls.autoRotate = autoOrbitEnabled;
        controls.update();
    }
    render3DFrame();
}

function renderImportedGlbModels() {
    if (!planGroup || typeof THREE === 'undefined') return;
    if (importedGlbGroup) {
        disposeGroupChildren(importedGlbGroup);
        planGroup.remove(importedGlbGroup);
        importedGlbGroup = null;
    }
    if (!Array.isArray(importedGlbModels) || importedGlbModels.length === 0 || !THREE.GLTFLoader) return;

    importedGlbGroup = new THREE.Group();
    planGroup.add(importedGlbGroup);
    const loader = new THREE.GLTFLoader();

    for (const item of importedGlbModels) {
        if (!item || !item.b64) continue;
        try {
            const binStr = atob(item.b64);
            const bytes = new Uint8Array(binStr.length);
            for (let i = 0; i < binStr.length; i++) bytes[i] = binStr.charCodeAt(i);
            loader.parse(bytes.buffer, '', (gltf) => {
                if (!importedGlbGroup || !gltf || !gltf.scene) return;
                const root = gltf.scene;
                root.traverse((obj) => {
                    if (obj.isMesh) { obj.castShadow = true; obj.receiveShadow = true; }
                });
                const sc = Math.max(0.2, Math.min(5.0, item.scale || 1)) * SCALE;
                root.scale.setScalar(sc);
                root.position.set((item.px || 0) * SCALE, (item.py || 0) * SCALE + 2, (item.pz || 0) * SCALE);
                root.rotation.y = THREE.MathUtils.degToRad(item.ry || 0);
                root.userData = { glbId: item.id };
                importedGlbGroup.add(root);
                render3DFrame();
            }, () => {});
        } catch (_) {}
    }
}

function applyArMaquetteTransform() {
    if (!planGroup) return;
    if (arCameraEnabled && !vrWalkEnabled) {
        planGroup.scale.setScalar(arMaquetteScale);
        planGroup.position.set(0, arMaquetteYOffset, 0);
        planGroup.rotation.y = arMaquetteRotY;
    } else {
        planGroup.scale.setScalar(1);
        planGroup.position.set(0, 0, 0);
        planGroup.rotation.y = 0;
    }
}

