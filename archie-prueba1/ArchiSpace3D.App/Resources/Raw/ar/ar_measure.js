// ==================== MOTOR AR DE MEDICIÓN PROFESIONAL ARCHIE ====================
(() => {
    if (typeof THREE === 'undefined') {
        document.getElementById('readoutMain').textContent = 'Motor 3D no disponible';
        document.getElementById('readoutSub').textContent = 'Usa el botón + Manual debajo para registrar medidas';
        return;
    }

    // ---- Estado principal ----
    let camera, scene, renderer, controls;
    let floorGrid = null;
    let reticleGroup = null;
    let activeStream = null;
    let isArPaused = false;
    let isFrozen = false;
    let arRafId = null;

    let cameraHeight = 1.50;
    let currentMode = 'distancia'; // 'distancia' | 'area' | 'altura'
    let currentUnit = 'm';         // 'm' | 'cm' | 'ft'
    let orthoSnap = true;
    let hasCameraFeed = false;
    let hasGyro = false;
    let lastHudTickMs = 0;

    // Puntos de medición
    const points3D = [];       // Array de THREE.Vector3
    const pointMeshes = [];    // Pines en escena
    const segmentLines = [];   // Líneas fijas
    let previewLine = null;    // Línea dinámica hacia la retícula
    let areaFillMesh = null;   // Malla translúcida para área m²
    let heightBasePoint = null;
    let heightTopY = 2.40;
    let draggingPointIdx = -1;

    // Órbita manual de respaldo (cuando no hay giroscopio o en emulador)
    let fallbackYaw = 0;
    let fallbackPitch = -0.46; // apuntando ligeramente hacia el piso
    let isPointerDown = false;
    let pointerStartX = 0, pointerStartY = 0;
    let pointerMoved = false;

    const raycaster = new THREE.Raycaster();
    const floorPlane = new THREE.Plane(new THREE.Vector3(0, 1, 0), 0);
    const screenCenter = new THREE.Vector2(0, 0);

    // Cuaternión giroscopio nativo (Android SensorManager + fallback DeviceOrientation)
    const _zee = new THREE.Vector3(0, 0, 1);
    const _yAxis = new THREE.Vector3(0, 1, 0);
    const _euler = new THREE.Euler();
    const _q0 = new THREE.Quaternion();
    const _q1 = new THREE.Quaternion(-Math.SQRT1_2, 0, 0, Math.SQRT1_2);

    class SafeOrientationControls {
        constructor(obj) {
            this.object = obj;
            this.object.rotation.reorder('YXZ');
            this.deviceOrientation = null;
            this.screenOrientation = 0;
            this.nativeQuat = null;
            this.anchorYaw = null;
            this.anchorFlat = false;
            this.lastNativeMs = 0;

            window.onNativeGyroQuat = (qx, qy, qz, qw, screenDeg) => {
                if (isArPaused) return;
                const qAnd = new THREE.Quaternion(qx, qy, qz, qw).normalize();
                const qThree = _q1.clone().multiply(qAnd);
                const sDeg = (typeof screenDeg === 'number') ? screenDeg : this.screenOrientation;
                if (sDeg) {
                    qThree.multiply(_q0.setFromAxisAngle(_zee, -THREE.MathUtils.degToRad(sDeg)));
                }
                const fwd = new THREE.Vector3(0, 0, -1).applyQuaternion(qThree);
                const isFlat = (fwd.x * fwd.x + fwd.z * fwd.z) < 0.04;
                const yaw = !isFlat
                    ? Math.atan2(-fwd.x, -fwd.z)
                    : (() => {
                        const upv = new THREE.Vector3(0, 1, 0).applyQuaternion(qThree);
                        return (fwd.y < 0) ? Math.atan2(-upv.x, -upv.z) : Math.atan2(upv.x, upv.z);
                    })();
                if (this.anchorYaw === null || (this.anchorFlat && !isFlat)) {
                    this.anchorYaw = yaw;
                    this.anchorFlat = isFlat;
                }
                if (this.nativeQuat) {
                    if (this.nativeQuat.dot(qThree) < 0) {
                        qThree.set(-qThree.x, -qThree.y, -qThree.z, -qThree.w);
                    }
                    this.nativeQuat.slerp(qThree, 0.58);
                } else {
                    this.nativeQuat = qThree;
                }
                this.lastNativeMs = Date.now();
                hasGyro = true;
            };

            window.onNativeGyroMeta = () => {};

            window.addEventListener('deviceorientation', (e) => {
                if (Date.now() - this.lastNativeMs < 600) return;
                if (e && (e.beta !== null || e.gamma !== null || e.alpha !== null)) {
                    const moving = Math.abs(e.beta || 0) > 0.01 || Math.abs(e.gamma || 0) > 0.01 || Math.abs(e.alpha || 0) > 0.01;
                    if (moving) hasGyro = true;
                    this.deviceOrientation = e;
                }
            });

            const onOrient = () => {
                this.screenOrientation = (screen.orientation && screen.orientation.angle) || window.orientation || 0;
            };
            onOrient();
            window.addEventListener('orientationchange', onOrient);
        }

        resetNativeAnchor() {
            this.nativeQuat = null;
            this.anchorYaw = null;
            this.anchorFlat = false;
            this.lastNativeMs = 0;
        }

        update() {
            if (isFrozen) return;
            if (this.nativeQuat && (Date.now() - this.lastNativeMs) < 2000 && this.anchorYaw !== null) {
                const yawAdjust = fallbackYaw - this.anchorYaw;
                this.object.quaternion.setFromAxisAngle(_yAxis, yawAdjust).multiply(this.nativeQuat);
                return;
            }
            if (!hasGyro || !this.deviceOrientation) {
                const qYaw = new THREE.Quaternion().setFromAxisAngle(_yAxis, fallbackYaw);
                const qPitch = new THREE.Quaternion().setFromAxisAngle(new THREE.Vector3(1, 0, 0), fallbackPitch);
                this.object.quaternion.copy(qYaw).multiply(qPitch);
                return;
            }
            const d = this.deviceOrientation;
            const alpha = THREE.MathUtils.degToRad(d.alpha || 0);
            const beta = THREE.MathUtils.degToRad(d.beta || 0);
            const gamma = THREE.MathUtils.degToRad(d.gamma || 0);
            const orient = THREE.MathUtils.degToRad(this.screenOrientation || 0);

            _euler.set(beta, alpha, -gamma, 'YXZ');
            this.object.quaternion.setFromEuler(_euler);
            this.object.quaternion.multiply(_q1);
            this.object.quaternion.multiply(_q0.setFromAxisAngle(_zee, -orient));
        }
    }

    init();
    startArLoop();

    async function init() {
        scene = new THREE.Scene();
        camera = new THREE.PerspectiveCamera(56, window.innerWidth / Math.max(1, window.innerHeight), 0.02, 80);
        camera.position.set(0, cameraHeight, 0);

        controls = new SafeOrientationControls(camera);

        renderer = new THREE.WebGLRenderer({ antialias: true, alpha: true });
        renderer.setPixelRatio(Math.min(window.devicePixelRatio || 1, 1.5));
        renderer.setSize(window.innerWidth, window.innerHeight);
        document.body.appendChild(renderer.domElement);

        createReferenceGrid();
        createLiveReticle();
        wireUiEvents();

        window.addEventListener('resize', onResize);
        window.addEventListener('pagehide', () => window.pauseArSession());

        await startCameraFeed();
        updateReadout();
    }

    function createReferenceGrid() {
        floorGrid = new THREE.GridHelper(24, 48, 0x38BDF8, 0x1E3A5F);
        floorGrid.position.y = -0.002;
        if (Array.isArray(floorGrid.material)) {
            floorGrid.material.forEach(m => { m.transparent = true; m.opacity = 0.24; });
        } else if (floorGrid.material) {
            floorGrid.material.transparent = true;
            floorGrid.material.opacity = 0.24;
        }
        scene.add(floorGrid);
    }

    function createLiveReticle() {
        reticleGroup = new THREE.Group();

        const outer = new THREE.Mesh(
            new THREE.RingGeometry(0.065, 0.082, 32).rotateX(-Math.PI / 2),
            new THREE.MeshBasicMaterial({ color: 0x38BDF8, side: THREE.DoubleSide, transparent: true, opacity: 0.95, depthTest: false })
        );
        const inner = new THREE.Mesh(
            new THREE.CircleGeometry(0.018, 24).rotateX(-Math.PI / 2),
            new THREE.MeshBasicMaterial({ color: 0xFFFFFF, side: THREE.DoubleSide, depthTest: false })
        );
        inner.position.y = 0.001;

        const armGeo = new THREE.BufferGeometry().setFromPoints([
            new THREE.Vector3(-0.11, 0.001, 0), new THREE.Vector3(-0.075, 0.001, 0),
            new THREE.Vector3(0.075, 0.001, 0), new THREE.Vector3(0.11, 0.001, 0),
            new THREE.Vector3(0, 0.001, -0.11), new THREE.Vector3(0, 0.001, -0.075),
            new THREE.Vector3(0, 0.001, 0.075), new THREE.Vector3(0, 0.001, 0.11)
        ]);
        const arms = new THREE.LineSegments(armGeo, new THREE.LineBasicMaterial({ color: 0x7DD3FC, transparent: true, opacity: 0.85, depthTest: false }));

        reticleGroup.add(outer, inner, arms);
        reticleGroup.position.set(0, 0, -2.0);
        scene.add(reticleGroup);
    }

    function onResize() {
        camera.aspect = window.innerWidth / Math.max(1, window.innerHeight);
        camera.updateProjectionMatrix();
        renderer.setSize(window.innerWidth, window.innerHeight);
    }

    function wireUiEvents() {
        document.querySelectorAll('.mode-btn').forEach(btn => {
            btn.addEventListener('click', () => setMode(btn.dataset.mode));
        });

        document.getElementById('calibToggleBtn').addEventListener('click', () => {
            document.getElementById('calib-drawer').classList.toggle('open');
        });

        document.getElementById('freezeBtn').addEventListener('click', toggleFreeze);
        document.getElementById('unitBtn').addEventListener('click', cycleUnit);
        document.getElementById('undoBtn').addEventListener('click', undoLastPoint);
        document.getElementById('clearBtn').addEventListener('click', clearAll);
        document.getElementById('addPointBtn').addEventListener('click', addPointFromReticle);
        document.getElementById('saveMeasureBtn').addEventListener('click', confirmAndSave);
        document.getElementById('snapBtn').addEventListener('click', toggleOrthoSnap);

        const slider = document.getElementById('heightSlider');
        slider.addEventListener('input', () => setCameraHeight(parseFloat(slider.value)));

        document.querySelectorAll('.preset-height').forEach(chip => {
            chip.addEventListener('click', () => {
                const h = parseFloat(chip.dataset.h);
                setCameraHeight(h);
                document.querySelectorAll('.preset-height').forEach(c => c.classList.remove('active'));
                chip.classList.add('active');
            });
        });

        const vSlider = document.getElementById('heightTargetSlider');
        vSlider.addEventListener('input', () => {
            heightTopY = parseFloat(vSlider.value);
            updateVerticalVisual();
            updateReadout();
        });

        // Calibración por objeto de referencia
        document.getElementById('openRefBtn').addEventListener('click', openRefCalibrationModal);
        document.getElementById('refCancelBtn').addEventListener('click', () => {
            document.getElementById('ref-modal').classList.remove('open');
        });
        document.getElementById('refApplyBtn').addEventListener('click', applyRefCalibration);
        document.querySelectorAll('.ref-preset').forEach(c => {
            c.addEventListener('click', () => {
                document.getElementById('refRealMeters').value = c.dataset.m;
            });
        });

        // Gestos táctiles en el lienzo
        renderer.domElement.addEventListener('pointerdown', onCanvasPointerDown);
        renderer.domElement.addEventListener('pointermove', onCanvasPointerMove);
        window.addEventListener('pointerup', onCanvasPointerUp);
    }

    function setMode(mode) {
        if (currentMode === mode) return;
        currentMode = mode;
        document.querySelectorAll('.mode-btn').forEach(b => b.classList.toggle('active', b.dataset.mode === mode));
        clearAll();
        document.getElementById('vertical-helper').classList.toggle('visible', mode === 'altura');
        document.getElementById('addPointBtn').textContent = mode === 'altura' ? '+ Base' : '+ Punto';
        updateReadout();
    }

    function setCameraHeight(h) {
        cameraHeight = Math.max(0.25, Math.min(3.5, h));
        camera.position.set(0, cameraHeight, 0);
        document.getElementById('heightSlider').value = cameraHeight.toFixed(2);
        document.getElementById('heightLabel').textContent = `Altura cámara: ${cameraHeight.toFixed(2)} m`;
        updateReadout();
    }

    function toggleOrthoSnap() {
        orthoSnap = !orthoSnap;
        const btn = document.getElementById('snapBtn');
        btn.classList.toggle('active', orthoSnap);
        btn.textContent = orthoSnap ? '90° ON' : '90° OFF';
    }

    function toggleFreeze() {
        isFrozen = !isFrozen;
        const btn = document.getElementById('freezeBtn');
        const vid = document.getElementById('video-bg');
        btn.classList.toggle('active', isFrozen);
        btn.textContent = isFrozen ? 'En vivo' : 'Fijar cuadro';
        try { isFrozen ? vid.pause() : vid.play(); } catch (_) {}
        if (reticleGroup) reticleGroup.visible = !isFrozen;
        updateReadout();
    }

    function cycleUnit() {
        currentUnit = currentUnit === 'm' ? 'cm' : (currentUnit === 'cm' ? 'ft' : 'm');
        document.getElementById('unitBtn').textContent = currentUnit;
        refreshWorldLabels();
        updateReadout();
    }

    function formatLen(meters) {
        if (currentUnit === 'cm') return `${(meters * 100).toFixed(1)} cm`;
        if (currentUnit === 'ft') return `${(meters * 3.28084).toFixed(2)} ft`;
        return meters < 1.0 ? `${(meters * 100).toFixed(1)} cm` : `${meters.toFixed(2)} m`;
    }

    function formatArea(sqMeters) {
        if (currentUnit === 'ft') return `${(sqMeters * 10.7639).toFixed(2)} ft²`;
        return `${sqMeters.toFixed(2)} m²`;
    }

    // ---- Proyección exacta de retícula ----
    function getReticleFloorPoint() {
        raycaster.setFromCamera(screenCenter, camera);
        const hit = new THREE.Vector3();
        if (raycaster.ray.intersectPlane(floorPlane, hit)) {
            const d = hit.distanceTo(camera.position);
            if (d >= 0.2 && d <= 18.0) return hit;
        }

        // Si apunta por encima del horizonte, proyectar dirección horizontal a alcance máximo seguro
        const dir = new THREE.Vector3();
        camera.getWorldDirection(dir);
        dir.y = 0;
        if (dir.lengthSq() < 1e-4) dir.set(0, 0, -1);
        dir.normalize().multiplyScalar(5.5);
        return new THREE.Vector3(dir.x, 0, dir.z);
    }

    function applySnapIfEnabled(candidate) {
        if (!orthoSnap || points3D.length === 0) return candidate;
        const prev = points3D[points3D.length - 1];
        const dx = candidate.x - prev.x;
        const dz = candidate.z - prev.z;
        const dist = Math.hypot(dx, dz);
        if (dist < 0.08) return candidate;

        const deg = Math.atan2(dz, dx) * 180 / Math.PI;
        const snapDeg = Math.round(deg / 90) * 90;
        if (Math.abs(deg - snapDeg) <= 6.5) {
            const rad = snapDeg * Math.PI / 180;
            return new THREE.Vector3(prev.x + Math.cos(rad) * dist, 0, prev.z + Math.sin(rad) * dist);
        }
        return candidate;
    }

    function getVerticalPlaneHeight() {
        if (!heightBasePoint) return heightTopY;
        const normal = new THREE.Vector3(camera.position.x - heightBasePoint.x, 0, camera.position.z - heightBasePoint.z);
        if (normal.lengthSq() < 1e-5) normal.set(0, 0, 1);
        normal.normalize();
        const vPlane = new THREE.Plane().setFromNormalAndCoplanarPoint(normal, heightBasePoint);
        raycaster.setFromCamera(screenCenter, camera);
        const hit = new THREE.Vector3();
        if (raycaster.ray.intersectPlane(vPlane, hit)) {
            return Math.max(0.10, Math.min(6.0, hit.y));
        }
        return heightTopY;
    }

    // ---- Construcción y edición de puntos ----
    function createPinMesh(pos, colorHex = 0x38BDF8) {
        const grp = new THREE.Group();
        const disc = new THREE.Mesh(
            new THREE.CircleGeometry(0.048, 28).rotateX(-Math.PI / 2),
            new THREE.MeshBasicMaterial({ color: colorHex, side: THREE.DoubleSide, depthTest: false })
        );
        const stem = new THREE.Mesh(
            new THREE.CylinderGeometry(0.008, 0.008, 0.06, 12),
            new THREE.MeshBasicMaterial({ color: 0xFFFFFF, depthTest: false })
        );
        stem.position.y = 0.03;
        const cap = new THREE.Mesh(
            new THREE.SphereGeometry(0.022, 16, 16),
            new THREE.MeshBasicMaterial({ color: colorHex, depthTest: false })
        );
        cap.position.y = 0.065;
        grp.add(disc, stem, cap);
        grp.position.copy(pos);
        scene.add(grp);
        return grp;
    }

    function addPointFromReticle() {
        if (currentMode === 'altura') {
            if (!heightBasePoint) {
                heightBasePoint = getReticleFloorPoint().clone();
                pointMeshes.push(createPinMesh(heightBasePoint, 0x10B981));
                document.getElementById('addPointBtn').textContent = 'Fijar Altura';
                document.getElementById('vertical-helper').classList.add('visible');
                updateVerticalVisual();
            } else {
                if (hasGyro && !isFrozen) heightTopY = getVerticalPlaneHeight();
                confirmAndSave();
            }
            updateReadout();
            return;
        }

        let pt = getReticleFloorPoint();
        pt = applySnapIfEnabled(pt);
        pt.y = 0;

        points3D.push(pt);
        pointMeshes.push(createPinMesh(pt, points3D.length === 1 ? 0x2563EB : 0x38BDF8));
        rebuildGeometry();
        updateReadout();
    }

    function undoLastPoint() {
        if (currentMode === 'altura') {
            clearAll();
            return;
        }
        if (points3D.length === 0) return;
        points3D.pop();
        const m = pointMeshes.pop();
        if (m) scene.remove(m);
        rebuildGeometry();
        updateReadout();
    }

    function clearAll() {
        points3D.length = 0;
        heightBasePoint = null;
        while (pointMeshes.length) scene.remove(pointMeshes.pop());
        while (segmentLines.length) scene.remove(segmentLines.pop());
        if (previewLine) { scene.remove(previewLine); previewLine = null; }
        if (areaFillMesh) { scene.remove(areaFillMesh); areaFillMesh = null; }
        if (currentMode === 'altura') {
            document.getElementById('addPointBtn').textContent = '+ Base';
        } else {
            document.getElementById('addPointBtn').textContent = '+ Punto';
        }
        refreshWorldLabels();
        updateReadout();
    }

    function updateVerticalVisual() {
        while (segmentLines.length) scene.remove(segmentLines.pop());
        if (previewLine) { scene.remove(previewLine); previewLine = null; }
        if (!heightBasePoint) return;

        const topPt = new THREE.Vector3(heightBasePoint.x, heightTopY, heightBasePoint.z);
        const geo = new THREE.BufferGeometry().setFromPoints([heightBasePoint, topPt]);
        const line = new THREE.Line(geo, new THREE.LineBasicMaterial({ color: 0x34D399, linewidth: 4, depthTest: false }));
        scene.add(line);
        segmentLines.push(line);

        const cap = createPinMesh(topPt, 0x34D399);
        segmentLines.push(cap);
        refreshWorldLabels();
    }

    function rebuildGeometry() {
        while (segmentLines.length) scene.remove(segmentLines.pop());
        if (areaFillMesh) { scene.remove(areaFillMesh); areaFillMesh = null; }

        if (points3D.length >= 2) {
            for (let i = 0; i < points3D.length - 1; i++) {
                const geo = new THREE.BufferGeometry().setFromPoints([
                    points3D[i].clone().setY(0.01),
                    points3D[i + 1].clone().setY(0.01)
                ]);
                segmentLines.push(new THREE.Line(geo, new THREE.LineBasicMaterial({ color: 0x38BDF8, depthTest: false })));
                scene.add(segmentLines[segmentLines.length - 1]);
            }
        }

        if (currentMode === 'area' && points3D.length >= 3) {
            // Línea de cierre poligonal
            const closeGeo = new THREE.BufferGeometry().setFromPoints([
                points3D[points3D.length - 1].clone().setY(0.01),
                points3D[0].clone().setY(0.01)
            ]);
            const closeLine = new THREE.Line(closeGeo, new THREE.LineBasicMaterial({ color: 0x34D399, depthTest: false }));
            segmentLines.push(closeLine);
            scene.add(closeLine);

            // Relleno translúcido en el suelo
            const shape = new THREE.Shape(points3D.map(p => new THREE.Vector2(p.x, -p.z)));
            const geom = new THREE.ShapeGeometry(shape).rotateX(-Math.PI / 2);
            areaFillMesh = new THREE.Mesh(
                geom,
                new THREE.MeshBasicMaterial({ color: 0x10B981, transparent: true, opacity: 0.24, side: THREE.DoubleSide, depthTest: false })
            );
            areaFillMesh.position.y = 0.005;
            scene.add(areaFillMesh);
        }

        refreshWorldLabels();
    }

    function computeMetrics() {
        if (currentMode === 'altura') {
            return { len: heightTopY, area: 0, perimeter: heightTopY, width: 0, height: heightTopY };
        }
        if (points3D.length < 2) {
            return { len: 0, area: 0, perimeter: 0, width: 0, height: 0 };
        }

        let total = 0;
        let lastSeg = 0;
        for (let i = 0; i < points3D.length - 1; i++) {
            lastSeg = points3D[i].distanceTo(points3D[i + 1]);
            total += lastSeg;
        }

        if (currentMode === 'area' && points3D.length >= 3) {
            total += points3D[points3D.length - 1].distanceTo(points3D[0]);
            // Fórmula de Gauss / Shoelace en XZ
            let sum = 0;
            for (let i = 0; i < points3D.length; i++) {
                const a = points3D[i];
                const b = points3D[(i + 1) % points3D.length];
                sum += (a.x * b.z - b.x * a.z);
            }
            const area = Math.abs(sum) * 0.5;
            const xs = points3D.map(p => p.x);
            const zs = points3D.map(p => p.z);
            const dx = Math.max(...xs) - Math.min(...xs);
            const dz = Math.max(...zs) - Math.min(...zs);
            return { len: Math.max(dx, dz), width: Math.min(dx, dz), area, perimeter: total, height: 0 };
        }

        return { len: points3D.length === 2 ? lastSeg : total, width: 0, area: 0, perimeter: total, height: 0 };
    }

    // ---- Proyección 3D -> Etiquetas HTML flotantes ----
    function projectToScreen(vec3) {
        const p = vec3.clone().project(camera);
        if (p.z > 1) return null;
        return {
            x: (p.x * 0.5 + 0.5) * window.innerWidth,
            y: (-p.y * 0.5 + 0.5) * window.innerHeight
        };
    }

    function refreshWorldLabels() {
        const layer = document.getElementById('labels-layer');
        if (!layer) return;
        layer.innerHTML = '';

        if (currentMode === 'altura' && heightBasePoint) {
            const mid = new THREE.Vector3(heightBasePoint.x, heightTopY * 0.5, heightBasePoint.z);
            const scr = projectToScreen(mid);
            if (scr) {
                const el = document.createElement('div');
                el.className = 'world-label area';
                el.style.left = scr.x + 'px';
                el.style.top = scr.y + 'px';
                el.textContent = `H: ${formatLen(heightTopY)}`;
                layer.appendChild(el);
            }
            return;
        }

        for (let i = 0; i < points3D.length - 1; i++) {
            const mid = points3D[i].clone().lerp(points3D[i + 1], 0.5).setY(0.08);
            const scr = projectToScreen(mid);
            if (!scr) continue;
            const el = document.createElement('div');
            el.className = 'world-label';
            el.style.left = scr.x + 'px';
            el.style.top = scr.y + 'px';
            el.textContent = formatLen(points3D[i].distanceTo(points3D[i + 1]));
            layer.appendChild(el);
        }

        if (currentMode === 'area' && points3D.length >= 3) {
            const m = computeMetrics();
            const c = points3D.reduce((acc, p) => acc.add(p), new THREE.Vector3()).divideScalar(points3D.length).setY(0.12);
            const scr = projectToScreen(c);
            if (scr) {
                const el = document.createElement('div');
                el.className = 'world-label area';
                el.style.left = scr.x + 'px';
                el.style.top = scr.y + 'px';
                el.textContent = formatArea(m.area);
                layer.appendChild(el);
            }
        }

        // Etiqueta en vivo desde último punto a la retícula
        if (!isFrozen && points3D.length >= 1 && reticleGroup) {
            const last = points3D[points3D.length - 1];
            const cur = reticleGroup.position;
            const liveDist = last.distanceTo(cur);
            const scr = projectToScreen(last.clone().lerp(cur, 0.5).setY(0.09));
            if (scr && liveDist > 0.02) {
                const el = document.createElement('div');
                el.className = 'world-label live';
                el.style.left = scr.x + 'px';
                el.style.top = scr.y + 'px';
                el.textContent = formatLen(liveDist);
                layer.appendChild(el);
            }
        }
    }

    function updateReadout() {
        const main = document.getElementById('readoutMain');
        const sub = document.getElementById('readoutSub');
        const saveBtn = document.getElementById('saveMeasureBtn');

        const pitchDeg = Math.round(THREE.MathUtils.radToDeg(new THREE.Euler().setFromQuaternion(camera.quaternion, 'YXZ').x));

        if (currentMode === 'altura') {
            if (!heightBasePoint) {
                main.textContent = 'Altura (Piso → Techo)';
                sub.textContent = `Apunta a la base del muro y pulsa + Base · ${cameraHeight.toFixed(2)}m cámara`;
                saveBtn.style.display = 'none';
            } else {
                main.textContent = `Altura: ${formatLen(heightTopY)}`;
                sub.textContent = hasGyro ? 'Inclina hacia arriba o ajusta el deslizador derecho' : 'Ajusta el deslizador vertical a la derecha';
                saveBtn.style.display = 'inline-flex';
            }
            return;
        }

        const m = computeMetrics();
        if (points3D.length === 0) {
            main.textContent = hasCameraFeed ? 'Apunta al suelo y toca + Punto' : 'Plano 3D interactivo · + Punto';
            sub.textContent = `Altura ${cameraHeight.toFixed(2)}m · Inclinación ${pitchDeg}° · ${currentMode === 'area' ? 'Modo Área' : 'Modo Distancia'}`;
            saveBtn.style.display = 'none';
        } else if (points3D.length === 1) {
            const liveDist = reticleGroup ? points3D[0].distanceTo(reticleGroup.position) : 0;
            main.textContent = `${formatLen(liveDist)}`;
            sub.textContent = 'Mueve la retícula y toca + Punto para fijar el tramo';
            saveBtn.style.display = 'none';
        } else if (currentMode === 'area' && points3D.length >= 3) {
            main.textContent = `${formatArea(m.area)}  ·  P: ${formatLen(m.perimeter)}`;
            sub.textContent = `${points3D.length} vértices · ${formatLen(m.len)} × ${formatLen(m.width)}`;
            saveBtn.style.display = 'inline-flex';
        } else {
            main.textContent = points3D.length === 2 ? formatLen(m.len) : `Total: ${formatLen(m.perimeter)}`;
            sub.textContent = isFrozen
                ? 'Cuadro fijado: arrastra los puntos para afinar'
                : `${points3D.length} puntos · Sigue tocando + Punto o Guarda`;
            saveBtn.style.display = 'inline-flex';
        }
    }

    // ---- Interacción táctil (mover cámara respaldo o arrastrar vértices en cuadro fijado) ----
    function onCanvasPointerDown(e) {
        isPointerDown = true;
        pointerMoved = false;
        pointerStartX = e.clientX;
        pointerStartY = e.clientY;
        draggingPointIdx = -1;

        if (isFrozen && points3D.length > 0) {
            const ndc = new THREE.Vector2(
                (e.clientX / window.innerWidth) * 2 - 1,
                -(e.clientY / window.innerHeight) * 2 + 1
            );
            raycaster.setFromCamera(ndc, camera);
            const hit = new THREE.Vector3();
            if (raycaster.ray.intersectPlane(floorPlane, hit)) {
                let minD = 0.55;
                points3D.forEach((p, idx) => {
                    const d = p.distanceTo(hit);
                    if (d < minD) { minD = d; draggingPointIdx = idx; }
                });
            }
        }
    }

    function onCanvasPointerMove(e) {
        if (!isPointerDown) return;
        const dx = e.clientX - pointerStartX;
        const dy = e.clientY - pointerStartY;
        if (Math.hypot(dx, dy) > 6) pointerMoved = true;

        if (isFrozen && draggingPointIdx >= 0) {
            const ndc = new THREE.Vector2(
                (e.clientX / window.innerWidth) * 2 - 1,
                -(e.clientY / window.innerHeight) * 2 + 1
            );
            raycaster.setFromCamera(ndc, camera);
            const hit = new THREE.Vector3();
            if (raycaster.ray.intersectPlane(floorPlane, hit) && hit.distanceTo(camera.position) < 25) {
                hit.y = 0;
                points3D[draggingPointIdx].copy(hit);
                if (pointMeshes[draggingPointIdx]) pointMeshes[draggingPointIdx].position.copy(hit);
                rebuildGeometry();
                updateReadout();
            }
            return;
        }

        if (!isFrozen) {
            fallbackYaw -= dx * 0.0045;
            if (!hasGyro) {
                fallbackPitch = Math.max(-1.42, Math.min(-0.08, fallbackPitch - dy * 0.0045));
            }
            pointerStartX = e.clientX;
            pointerStartY = e.clientY;
        }
    }

    function onCanvasPointerUp() {
        isPointerDown = false;
        draggingPointIdx = -1;
    }

    // ---- Calibración con Objeto de Referencia ----
    function openRefCalibrationModal() {
        if (points3D.length < 2) {
            document.getElementById('refHint').textContent = 'Primero marca 2 puntos sobre un objeto conocido (ej. una tarjeta o baldosa) y luego pulsa Calibrar.';
        } else {
            const measured = points3D[0].distanceTo(points3D[1]);
            document.getElementById('refHint').textContent = `Medida AR actual entre P1 y P2: ${measured.toFixed(2)} m. Indica su medida real:`;
        }
        document.getElementById('ref-modal').classList.add('open');
    }

    function applyRefCalibration() {
        const realM = parseFloat(document.getElementById('refRealMeters').value);
        if (!(realM > 0.02)) return;

        if (points3D.length >= 2) {
            const measured = points3D[0].distanceTo(points3D[1]);
            if (measured > 0.01) {
                const factor = realM / measured;
                setCameraHeight(cameraHeight * factor);
                clearAll();
            }
        }
        document.getElementById('ref-modal').classList.remove('open');
    }

    // ---- Confirmación y envío tipado a MAUI ----
    function confirmAndSave() {
        const m = computeMetrics();
        if (currentMode === 'altura') {
            if (!heightBasePoint) return;
            const p1 = JSON.stringify({ x: +heightBasePoint.x.toFixed(3), y: 0, z: +heightBasePoint.z.toFixed(3) });
            const p2 = JSON.stringify({ x: +heightBasePoint.x.toFixed(3), y: +heightTopY.toFixed(3), z: +heightBasePoint.z.toFixed(3) });
            const url = `archispace://medida?modo=altura&d=${encodeURIComponent(heightTopY.toFixed(3))}&h=${encodeURIComponent(heightTopY.toFixed(3))}&p1=${encodeURIComponent(p1)}&p2=${encodeURIComponent(p2)}`;
            clearAll();
            window.location.href = url;
            return;
        }

        if (points3D.length < 2) return;
        const first = points3D[0];
        const last = points3D[points3D.length - 1];
        const p1 = JSON.stringify({ x: +first.x.toFixed(3), y: 0, z: +first.z.toFixed(3) });
        const p2 = JSON.stringify({ x: +last.x.toFixed(3), y: 0, z: +last.z.toFixed(3) });

        let url = `archispace://medida?modo=${encodeURIComponent(currentMode)}&d=${encodeURIComponent(m.len.toFixed(3))}&p1=${encodeURIComponent(p1)}&p2=${encodeURIComponent(p2)}`;
        if (currentMode === 'area' && points3D.length >= 3) {
            url += `&w=${encodeURIComponent(m.width.toFixed(3))}&area=${encodeURIComponent(m.area.toFixed(3))}&p=${encodeURIComponent(m.perimeter.toFixed(3))}`;
        }
        clearAll();
        window.location.href = url;
    }

    // ---- Cámara WebView y bucle principal ----
    async function startCameraFeed() {
        if (isArPaused || activeStream) return;
        if (!navigator.mediaDevices || !navigator.mediaDevices.getUserMedia) return;
        try {
            try {
                activeStream = await navigator.mediaDevices.getUserMedia({
                    video: { facingMode: { ideal: 'environment' }, width: { ideal: 1280 }, height: { ideal: 720 } },
                    audio: false
                });
            } catch (_) {
                activeStream = await navigator.mediaDevices.getUserMedia({ video: true, audio: false });
            }

            if (activeStream && !isArPaused) {
                hasCameraFeed = true;
                document.getElementById('video-bg').srcObject = activeStream;
                if (floorGrid) floorGrid.visible = false;
            } else if (activeStream) {
                stopCameraFeed();
            }
        } catch (_) {
            hasCameraFeed = false;
            if (floorGrid) floorGrid.visible = true;
        }
    }

    function stopCameraFeed() {
        try {
            if (activeStream) {
                activeStream.getTracks().forEach(t => t.stop());
                activeStream = null;
            }
            const video = document.getElementById('video-bg');
            if (video) video.srcObject = null;
        } catch (_) {}
    }

    function startArLoop() {
        if (isArPaused || arRafId !== null) return;
        const tick = () => {
            if (isArPaused) { arRafId = null; return; }
            if (controls) controls.update();

            if (!isFrozen && reticleGroup) {
                let target = getReticleFloorPoint();
                target = applySnapIfEnabled(target);
                reticleGroup.position.lerp(target, 0.45);

                const dist = camera.position.distanceTo(reticleGroup.position);
                reticleGroup.scale.setScalar(Math.max(0.5, dist * 0.42));

                if (previewLine) { scene.remove(previewLine); previewLine = null; }
                if (points3D.length >= 1 && currentMode !== 'altura') {
                    const lastPt = points3D[points3D.length - 1];
                    const geo = new THREE.BufferGeometry().setFromPoints([
                        lastPt.clone().setY(0.012),
                        reticleGroup.position.clone().setY(0.012)
                    ]);
                    previewLine = new THREE.Line(geo, new THREE.LineDashedMaterial({ color: 0x93C5FD, dashSize: 0.08, gapSize: 0.05, depthTest: false }));
                    if (previewLine.computeLineDistances) previewLine.computeLineDistances();
                    scene.add(previewLine);
                }
            }

            if (currentMode === 'altura' && heightBasePoint && hasGyro && !isFrozen) {
                heightTopY = getVerticalPlaneHeight();
                document.getElementById('heightTargetSlider').value = heightTopY.toFixed(2);
                updateVerticalVisual();
            }

            if (renderer && scene && camera) renderer.render(scene, camera);

            const now = performance.now();
            if (now - lastHudTickMs >= 75) {
                lastHudTickMs = now;
                refreshWorldLabels();
                updateReadout();
            }

            arRafId = requestAnimationFrame(tick);
        };
        arRafId = requestAnimationFrame(tick);
    }

    window.pauseArSession = function () {
        isArPaused = true;
        if (arRafId !== null) { cancelAnimationFrame(arRafId); arRafId = null; }
        stopCameraFeed();
    };

    window.resumeArSession = function () {
        if (!isArPaused) return;
        isArPaused = false;
        if (controls && controls.resetNativeAnchor) controls.resetNativeAnchor();
        startArLoop();
        startCameraFeed();
    };
})();
