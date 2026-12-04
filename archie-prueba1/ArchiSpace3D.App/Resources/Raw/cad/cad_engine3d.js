// ==================== MOTOR 3D ARQUITECTÓNICO PRO (THREE.JS OFFLINE + FALLBACK CDN) ====================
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

function loadThreeJs(callback, onError) {
    if (window.THREE && window.THREE.OrbitControls) { callback(); return; }
    loadScriptWithFallback(
        "three.min.js",
        "https://cdnjs.cloudflare.com/ajax/libs/three.js/r128/three.min.js",
        () => {
            loadScriptWithFallback(
                "OrbitControls.js",
                "https://cdn.jsdelivr.net/npm/three@0.128.0/examples/js/controls/OrbitControls.js",
                callback,
                onError
            );
        },
        onError
    );
}

function init3D() {
    const container = document.getElementById('three-container');
    scene = new THREE.Scene();

    lightsGroup = new THREE.Group();
    scene.add(lightsGroup);

    planGroup = new THREE.Group();
    scene.add(planGroup);

    camera = new THREE.PerspectiveCamera(46, window.innerWidth / Math.max(1, window.innerHeight), 1, 9000);
    camera.position.set(340, 390, 420);

    renderer = new THREE.WebGLRenderer({ antialias: true, preserveDrawingBuffer: true });
    renderer.setPixelRatio(Math.min(window.devicePixelRatio || 1, 2));
    renderer.setSize(window.innerWidth, window.innerHeight);
    renderer.shadowMap.enabled = true;
    renderer.shadowMap.type = THREE.PCFSoftShadowMap;
    renderer.toneMapping = THREE.ACESFilmicToneMapping;
    renderer.toneMappingExposure = 1.08;

    container.innerHTML = '';
    container.appendChild(renderer.domElement);

    controls = new THREE.OrbitControls(camera, renderer.domElement);
    controls.enableDamping = true;
    controls.dampingFactor = 0.07;
    controls.maxPolarAngle = Math.PI / 2 - 0.03;
    controls.autoRotateSpeed = 1.6;

    is3DInitialized = true;
    animate3D();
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

    let bgHex, fogHex, hemiSky, hemiGnd, sunCol, sunInt, sunPos, interiorLight = false;
    if (lightingPreset === 'sunset') {
        bgHex = isDarkTheme ? 0x1E1824 : 0xF3DFC8;
        fogHex = bgHex; hemiSky = 0xFFD9B3; hemiGnd = 0x5C4B51;
        sunCol = 0xFFA552; sunInt = 1.15; sunPos = [460, 220, 260];
        interiorLight = true;
    } else if (lightingPreset === 'night') {
        bgHex = 0x0B101B; fogHex = bgHex; hemiSky = 0x334D7A; hemiGnd = 0x0F172A;
        sunCol = 0x93C5FD; sunInt = 0.45; sunPos = [-280, 420, -240];
        interiorLight = true;
    } else {
        bgHex = isDarkTheme ? 0x111319 : 0xEAF0F6;
        fogHex = bgHex; hemiSky = 0xFFFFFF; hemiGnd = isDarkTheme ? 0x262936 : 0xCBD5E1;
        sunCol = 0xFFFDF8; sunInt = 0.95; sunPos = [320, 520, 280];
    }

    scene.background = new THREE.Color(bgHex);
    scene.fog = new THREE.Fog(fogHex, 1400, 4200);

    const hemi = new THREE.HemisphereLight(hemiSky, hemiGnd, 0.72);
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

    const rim = new THREE.DirectionalLight(0xBFD7FF, 0.28);
    rim.position.set(-340, 240, -300);
    lightsGroup.add(rim);

    if (interiorLight) {
        const warmBulb = new THREE.PointLight(0xFFD28E, 1.0, 620, 1.4);
        warmBulb.position.set(0, 110, 0);
        lightsGroup.add(warmBulb);
    }

    // Plano de suelo infinito sutil + cuadrícula
    const groundGeo = new THREE.PlaneGeometry(5000, 5000);
    const groundMat = new THREE.MeshStandardMaterial({
        color: isDarkTheme || lightingPreset === 'night' ? 0x111520 : 0xE2E8F0,
        roughness: 0.95
    });
    const ground = new THREE.Mesh(groundGeo, groundMat);
    ground.rotation.x = -Math.PI / 2;
    ground.position.y = -4.2;
    ground.receiveShadow = true;
    lightsGroup.add(ground);

    const grid = new THREE.GridHelper(
        2400, 48,
        lightingPreset === 'night' || isDarkTheme ? 0x2A3650 : 0xB8C5D6,
        lightingPreset === 'night' || isDarkTheme ? 0x1A2133 : 0xD3DCE6
    );
    grid.position.y = -3.8;
    lightsGroup.add(grid);
}

function getPlanCentroid() {
    const b = planBounds();
    if (!b) return { cx: window.innerWidth / 2, cy: window.innerHeight / 2, w: 300, h: 300, radius: 220 };
    const w = Math.max(180, b.maxX - b.minX + 90);
    const h = Math.max(180, b.maxY - b.minY + 90);
    return { cx: (b.minX + b.maxX) / 2, cy: (b.minY + b.maxY) / 2, w, h, radius: Math.max(w, h) * 0.65 };
}

function addBox(parent, w, h, d, mat, x, y, z, shadow = true) {
    const mesh = new THREE.Mesh(new THREE.BoxGeometry(w, h, d), mat);
    mesh.position.set(x, y, z);
    if (shadow) { mesh.castShadow = true; mesh.receiveShadow = true; }
    parent.add(mesh);
    return mesh;
}

function build3DFurniture(m, group, wallHeight, wallThickness, mats) {
    const w = m.w || 80, h = m.h || 80;
    const t = m.type;

    if (t === 'door') {
        const dh = Math.min(wallHeight * 0.84, 108);
        const frameT = 4;
        // Marco puerta
        addBox(group, frameT, dh, wallThickness + 3, mats.woodDark, -w / 2 + frameT / 2, dh / 2, 0);
        addBox(group, frameT, dh, wallThickness + 3, mats.woodDark, w / 2 - frameT / 2, dh / 2, 0);
        addBox(group, w, frameT, wallThickness + 3, mats.woodDark, 0, dh - frameT / 2, 0);
        // Hoja de puerta abierta 28°
        const pivot = new THREE.Group();
        pivot.position.set(-w / 2 + frameT, 0, 0);
        pivot.rotation.y = 0.48;
        addBox(pivot, w - frameT * 2, dh - frameT, 3.5, mats.wood, (w - frameT * 2) / 2, (dh - frameT) / 2, 0);
        addBox(pivot, 5, 2, 7, mats.metal, (w - frameT * 2) - 8, dh * 0.46, 0, false);
        group.add(pivot);
    } else if (t === 'window') {
        const sillY = Math.min(wallHeight * 0.34, 46);
        const wh = Math.min(wallHeight * 0.48, 62);
        // Alféizar + marco
        addBox(group, w + 4, 3.5, wallThickness + 6, mats.wallCap, 0, sillY, 0);
        addBox(group, w, 3, wallThickness + 2, mats.frame, 0, sillY + wh, 0);
        addBox(group, 3, wh, wallThickness + 2, mats.frame, -w / 2 + 1.5, sillY + wh / 2, 0);
        addBox(group, 3, wh, wallThickness + 2, mats.frame, w / 2 - 1.5, sillY + wh / 2, 0);
        addBox(group, 2, wh, 3, mats.frame, 0, sillY + wh / 2, 0, false);
        // Vidrio reflectante
        addBox(group, w - 5, wh - 4, 2, mats.glass, 0, sillY + wh / 2, 0, false);
    } else if (t === 'column') {
        addBox(group, w + 4, 5, h + 4, mats.wallCap, 0, 2.5, 0);
        addBox(group, w, wallHeight, h, mats.concrete, 0, wallHeight / 2, 0);
    } else if (t === 'stairs') {
        const steps = 9;
        const stepW = w / steps;
        const maxH = Math.min(wallHeight, 130);
        const stepH = maxH / steps;
        for (let s = 0; s < steps; s++) {
            const sh = (s + 1) * stepH;
            addBox(group, stepW - 0.6, sh, h, mats.wood, -w / 2 + stepW * (s + 0.5), sh / 2, 0);
        }
    } else if (t === 'sofa') {
        addBox(group, w, 16, h, mats.fabric, 0, 10, 0);
        addBox(group, w, 24, h * 0.25, mats.fabricDark, 0, 22, -h * 0.375);
        addBox(group, w * 0.12, 20, h, mats.fabricDark, -w * 0.44, 16, 0);
        addBox(group, w * 0.12, 20, h, mats.fabricDark, w * 0.44, 16, 0);
    } else if (t === 'bed') {
        addBox(group, w, 10, h, mats.woodDark, 0, 6, 0);
        addBox(group, w - 4, 12, h - 4, mats.linen, 0, 16, 0);
        addBox(group, w, 34, 6, mats.woodDark, 0, 18, -h / 2 + 3);
        addBox(group, w * 0.36, 6, h * 0.18, mats.pillow, -w * 0.22, 24, -h * 0.32);
        addBox(group, w * 0.36, 6, h * 0.18, mats.pillow, w * 0.22, 24, -h * 0.32);
    } else if (t === 'table') {
        const th = 36;
        addBox(group, w, 3.5, h, mats.wood, 0, th, 0);
        [[-1, -1], [1, -1], [-1, 1], [1, 1]].forEach(([sx, sz]) => {
            addBox(group, 3.5, th, 3.5, mats.woodDark, sx * (w / 2 - 5), th / 2, sz * (h / 2 - 5));
        });
        [-w * 0.25, w * 0.25].forEach(cx => {
            addBox(group, 18, 22, 16, mats.fabric, cx, 11, -h / 2 - 11);
            addBox(group, 18, 22, 16, mats.fabric, cx, 11, h / 2 + 11);
        });
    } else if (t === 'kitchen') {
        addBox(group, w, 42, h, mats.cabinet, 0, 21, 0);
        addBox(group, w + 2, 3, h + 2, mats.countertop, 0, 43.5, 0);
        addBox(group, w * 0.28, 1.5, h * 0.56, mats.frame, -w * 0.24, 45.5, 0, false);
        addBox(group, w * 0.28, 1.5, h * 0.56, mats.metal, w * 0.22, 45.5, 0, false);
    } else if (t === 'bath') {
        addBox(group, w, 26, h, mats.ceramic, 0, 13, 0);
        addBox(group, w - 8, 20, h - 8, mats.glass, 0, 16, 0, false);
    }
}

function build3DScene() {
    if (!is3DInitialized || !planGroup) return;
    disposeGroupChildren(planGroup);

    configure3DLighting();

    const bounds = getPlanCentroid();
    const wallHeight = cutawayEnabled ? 64 : 138; // 1.28m maqueta vs 2.76m completo
    const wallThickness = 8.5;

    const stylePalettes = {
        maquette: { wall: 0xF8FAFC, cap: 0x94A3B8, slab: 0xECEFF4 },
        concrete: { wall: 0xB8B5AD, cap: 0x6B7280, slab: 0xD6D3CD },
        warm:     { wall: 0xEFE6D8, cap: 0x9C8368, slab: 0xE6DAC8 }
    };
    const sp = stylePalettes[materialStyle] || stylePalettes.maquette;

    const mats = {
        wall: new THREE.MeshStandardMaterial({ color: sp.wall, roughness: 0.78 }),
        wallCap: new THREE.MeshStandardMaterial({ color: sp.cap, roughness: 0.65 }),
        slab: new THREE.MeshStandardMaterial({ color: isDarkTheme ? 0x1E222B : sp.slab, roughness: 0.9 }),
        concrete: new THREE.MeshStandardMaterial({ color: 0x9CA3AF, roughness: 0.85 }),
        wood: new THREE.MeshStandardMaterial({ color: 0xA67449, roughness: 0.62 }),
        woodDark: new THREE.MeshStandardMaterial({ color: 0x5C3D25, roughness: 0.7 }),
        frame: new THREE.MeshStandardMaterial({ color: 0x1F2937, roughness: 0.4, metalness: 0.5 }),
        metal: new THREE.MeshStandardMaterial({ color: 0xD4AF37, roughness: 0.3, metalness: 0.7 }),
        glass: new THREE.MeshStandardMaterial({ color: 0x7DD3FC, transparent: true, opacity: 0.52, roughness: 0.12, metalness: 0.15 }),
        fabric: new THREE.MeshStandardMaterial({ color: 0x64748B, roughness: 0.9 }),
        fabricDark: new THREE.MeshStandardMaterial({ color: 0x475569, roughness: 0.92 }),
        linen: new THREE.MeshStandardMaterial({ color: 0xF1F5F9, roughness: 0.88 }),
        pillow: new THREE.MeshStandardMaterial({ color: 0xDBEAFE, roughness: 0.85 }),
        cabinet: new THREE.MeshStandardMaterial({ color: 0xF8FAFC, roughness: 0.55 }),
        countertop: new THREE.MeshStandardMaterial({ color: 0x334155, roughness: 0.35 }),
        ceramic: new THREE.MeshStandardMaterial({ color: 0xFFFFFF, roughness: 0.25 })
    };

    // Losa arquitectónica base
    if (points.length > 0 || modules.length > 0) {
        addBox(planGroup, bounds.w, 6, bounds.h, mats.slab, 0, -3, 0, true);
    }

    // Suelos refinados por habitación (ya no cubos azules!)
    for (const m of modules) {
        if ((m.type || 'room') !== 'room') continue;
        const w = m.w || 100, h = m.h || 100;
        const pal = roomPalette(m.label, isDarkTheme);
        const floorMat = new THREE.MeshStandardMaterial({ color: pal.floor3d, roughness: 0.82 });
        const floorMesh = addBox(planGroup, w - 2, 2.2, h - 2, floorMat, m.x - bounds.cx, 1.1, m.y - bounds.cy, true);
        floorMesh.rotation.y = -(m.rotation || 0);
    }

    // Muros + remate superior oscuro tipo maqueta Apple
    for (const path of points) {
        for (let i = 0; i < path.length - 1; i++) {
            const p1 = path[i], p2 = path[i + 1];
            const dx = p2.x - p1.x, dy = p2.y - p1.y;
            const length = Math.hypot(dx, dy);
            if (length < 2) continue;

            const angle = Math.atan2(dy, dx);
            const g = new THREE.Group();
            g.position.set((p1.x + p2.x) / 2 - bounds.cx, 0, (p1.y + p2.y) / 2 - bounds.cy);
            g.rotation.y = -angle;
            addBox(g, length + wallThickness * 0.5, wallHeight, wallThickness, mats.wall, 0, wallHeight / 2, 0);
            addBox(g, length + wallThickness * 0.52, 2.2, wallThickness + 0.4, mats.wallCap, 0, wallHeight + 1.1, 0, false);
            planGroup.add(g);
        }
    }

    // Puertas, ventanas, columnas, escaleras y mobiliario 3D
    for (const m of modules) {
        if ((m.type || 'room') === 'room') continue;
        const g = new THREE.Group();
        g.position.set(m.x - bounds.cx, 2, m.y - bounds.cy);
        g.rotation.y = -(m.rotation || 0);
        build3DFurniture(m, g, wallHeight, wallThickness, mats);
        planGroup.add(g);
    }

    if (controls) {
        controls.target.set(0, wallHeight * 0.25, 0);
        controls.autoRotate = autoOrbitEnabled;
        controls.update();
    }
}

function animate3D() {
    if (!is3DInitialized) return;
    requestAnimationFrame(animate3D);
    if (is3DActive && controls && renderer && scene && camera) {
        controls.update();
        renderer.render(scene, camera);
    }
}

