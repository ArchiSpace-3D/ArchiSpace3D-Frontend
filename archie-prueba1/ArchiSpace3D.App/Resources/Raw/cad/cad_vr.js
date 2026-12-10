// ==================== MODO CÁMARA AR & RECORRIDO VR (CUATERNIÓN NATIVO + COLISIÓN + ESTÉREO) ====================
let _vrX = null, _vrY = null, _vrZ = null, _vrQSwap = null;

function ensureVrMathConstants() {
    if (!_vrQSwap && typeof THREE !== 'undefined' && THREE.Quaternion && THREE.Vector3) {
        _vrX = new THREE.Vector3(1, 0, 0);
        _vrY = new THREE.Vector3(0, 1, 0);
        _vrZ = new THREE.Vector3(0, 0, 1);
        _vrQSwap = new THREE.Quaternion(-Math.SQRT1_2, 0, 0, Math.SQRT1_2);
    }
    return !!_vrQSwap;
}

const vrState = {
    yaw: 0, pitch: -0.02,
    touchYawOffset: 0, touchPitchOffset: 0,
    anchorYaw: null, anchorFlat: false, liveQuat: null,
    lastNativeMs: 0, gyroSource: 'detecting',
    moveTimer: null, moveDelayTimer: null,
    activeFloorIdx: 0, floorY: 0,
    dragging: false, tapStartX: 0, tapStartY: 0, lastX: 0, lastY: 0,
    listenerBound: false, pointerBound: false
};

function updateVrGyroBadge() {
    const el = document.getElementById('vr-gyro-badge');
    if (!el) return;
    if (!vrWalkEnabled) { el.style.display = 'none'; return; }
    el.style.display = 'block';
    const hasNative = vrState.lastNativeMs > 0 && (Date.now() - vrState.lastNativeMs) < 1500;
    const labels = {
        'rotation-9axis': 'Giro 9 ejes · Toca centrar',
        'game-6axis': 'Giro 6 ejes · Toca centrar',
        'geomag-fusion': 'Brújula+Acel · Toca centrar',
        'accel-mag': 'Acel+Brújula · Toca centrar',
        'maui-orientation': 'Sensor nativo · Toca centrar',
        'touch-fallback': 'Modo táctil · Desliza 1 dedo'
    };
    el.textContent = hasNative
        ? (labels[vrState.gyroSource] || 'Giroscopio activo · Toca centrar')
        : (vrState.gyroSource === 'touch-fallback' ? 'Modo táctil · Desliza 1 dedo' : 'Calibrando giroscopio…');
    el.classList.toggle('gyro-on', hasNative);
}

window.onNativeGyroMeta = function(source) {
    vrState.gyroSource = source || 'unknown';
    updateVrGyroBadge();
};

function extractHorizonYaw(qThree) {
    const fwd = new THREE.Vector3(0, 0, -1).applyQuaternion(qThree);
    if (fwd.x * fwd.x + fwd.z * fwd.z >= 0.04) {
        return { yaw: Math.atan2(-fwd.x, -fwd.z), isFlat: false };
    }
    const upv = new THREE.Vector3(0, 1, 0).applyQuaternion(qThree);
    const yaw = (fwd.y < 0) ? Math.atan2(-upv.x, -upv.z) : Math.atan2(upv.x, upv.z);
    return { yaw, isFlat: true };
}

function applyIncomingVrQuat(qThree, isNative) {
    if (!qThree) return;
    const info = extractHorizonYaw(qThree);
    if (vrState.anchorYaw === null || (vrState.anchorFlat && !info.isFlat)) {
        vrState.anchorYaw = info.yaw;
        vrState.anchorFlat = info.isFlat;
    }
    if (vrState.liveQuat) {
        if (vrState.liveQuat.dot(qThree) < 0) {
            qThree = qThree.clone().set(-qThree.x, -qThree.y, -qThree.z, -qThree.w);
        }
        vrState.liveQuat.slerp(qThree, isNative ? 0.58 : 0.45);
    } else {
        vrState.liveQuat = qThree.clone();
    }
}

function computeDeviceQuaternion(alphaDeg, betaDeg, gammaDeg, screenAngleDeg) {
    if (!ensureVrMathConstants()) return null;
    const euler = new THREE.Euler(
        THREE.MathUtils.degToRad(betaDeg || 0),
        THREE.MathUtils.degToRad(alphaDeg || 0),
        -THREE.MathUtils.degToRad(gammaDeg || 0),
        'YXZ'
    );
    const q = new THREE.Quaternion().setFromEuler(euler);
    q.multiply(_vrQSwap);
    if (screenAngleDeg) {
        const q0 = new THREE.Quaternion().setFromAxisAngle(_vrZ, -THREE.MathUtils.degToRad(screenAngleDeg));
        q.multiply(q0);
    }
    return q;
}

window.onNativeGyroQuat = function(qx, qy, qz, qw, screenDeg) {
    if (!vrWalkEnabled || !is3DActive || !ensureVrMathConstants()) return;
    const qAnd = new THREE.Quaternion(qx, qy, qz, qw).normalize();
    const qThree = _vrQSwap.clone().multiply(qAnd);
    if (screenDeg) {
        qThree.multiply(new THREE.Quaternion().setFromAxisAngle(_vrZ, -THREE.MathUtils.degToRad(screenDeg)));
    }
    const wasIdle = vrState.lastNativeMs === 0;
    vrState.lastNativeMs = Date.now();
    applyIncomingVrQuat(qThree, true);
    if (wasIdle) updateVrGyroBadge();
};

function onVrDeviceOrientation(e) {
    if (!vrWalkEnabled || !is3DActive || e == null || e.alpha === null || e.beta === null) return;
    if (Date.now() - vrState.lastNativeMs < 500) return;
    const screenDeg = (window.screen && window.screen.orientation && window.screen.orientation.angle) || window.orientation || 0;
    const qThree = computeDeviceQuaternion(e.alpha, e.beta, e.gamma || 0, screenDeg);
    if (!qThree) return;
    applyIncomingVrQuat(qThree, false);
}

window.vrRecenter = function() {
    if (!vrWalkEnabled) return;
    vrState.touchYawOffset = 0;
    vrState.touchPitchOffset = 0;
    vrState.pitch = -0.02;
    if (vrState.liveQuat) {
        const info = extractHorizonYaw(vrState.liveQuat);
        vrState.anchorYaw = info.yaw;
        vrState.anchorFlat = info.isFlat;
    } else {
        vrState.anchorYaw = null;
        vrState.anchorFlat = false;
    }
    updateVrCameraOrientation();
    render3DFrame();
    showToast("Vista VR centrada");
};

function attachThreeInteractions(domEl) {
    if (!domEl || vrState.pointerBound) return;
    vrState.pointerBound = true;
    domEl.addEventListener('pointerdown', (e) => {
        vrState.dragging = true;
        vrState.tapStartX = e.clientX;
        vrState.tapStartY = e.clientY;
        vrState.lastX = e.clientX;
        vrState.lastY = e.clientY;
    });
    domEl.addEventListener('pointermove', (e) => {
        if (!vrWalkEnabled || !vrState.dragging) return;
        const dx = e.clientX - vrState.lastX;
        const dy = e.clientY - vrState.lastY;
        vrState.lastX = e.clientX;
        vrState.lastY = e.clientY;
        vrState.touchYawOffset -= dx * 0.0055;
        vrState.touchPitchOffset = Math.max(-0.9, Math.min(0.9, vrState.touchPitchOffset - dy * 0.0045));
    });
    const endPointer = (e) => {
        const wasDragging = vrState.dragging;
        vrState.dragging = false;
        if (!wasDragging || vrWalkEnabled || !camera || pinBeacons3D.length === 0) return;
        const moved = Math.hypot(e.clientX - vrState.tapStartX, e.clientY - vrState.tapStartY);
        if (moved < 9 && THREE.Raycaster) {
            const mx = (e.clientX / window.innerWidth) * 2 - 1;
            const my = -(e.clientY / window.innerHeight) * 2 + 1;
            const rc = new THREE.Raycaster();
            rc.setFromCamera(new THREE.Vector2(mx, my), camera);
            const hits = rc.intersectObjects(pinBeacons3D, false);
            if (hits.length > 0 && hits[0].object.userData && hits[0].object.userData.pin) {
                const pin = hits[0].object.userData.pin;
                notifyApp('pin', { id: pin.id, zona: pin.zona, texto: pin.texto, estado: pin.estado, img: pin.imagenUrl || '' });
            }
        }
    };
    domEl.addEventListener('pointerup', endPointer);
    domEl.addEventListener('pointercancel', () => { vrState.dragging = false; });
}

function updateVrCameraOrientation() {
    if (!camera || !vrWalkEnabled) return;
    if (vrState.liveQuat && vrState.anchorYaw !== null && ensureVrMathConstants()) {
        const yawAdjust = (vrState.yaw + vrState.touchYawOffset) - vrState.anchorYaw;
        const qCam = new THREE.Quaternion().setFromAxisAngle(_vrY, yawAdjust).multiply(vrState.liveQuat);
        if (vrState.touchPitchOffset) {
            qCam.multiply(new THREE.Quaternion().setFromAxisAngle(_vrX, vrState.touchPitchOffset));
        }
        camera.quaternion.copy(qCam);
        return;
    }
    const baseEuler = new THREE.Euler(
        Math.max(-1.1, Math.min(1.1, vrState.pitch + vrState.touchPitchOffset)),
        vrState.yaw + vrState.touchYawOffset,
        0,
        'YXZ'
    );
    camera.quaternion.setFromEuler(baseEuler);
}

function pointToSegDistSq(px, pz, x1, z1, x2, z2) {
    const dx = x2 - x1, dz = z2 - z1;
    const l2 = dx * dx + dz * dz;
    if (l2 < 1) return Math.hypot(px - x1, pz - z1) ** 2;
    const t = Math.max(0, Math.min(1, ((px - x1) * dx + (pz - z1) * dz) / l2));
    return (px - (x1 + t * dx)) ** 2 + (pz - (z1 + t * dz)) ** 2;
}

function hitsSolidWall(px, pz) {
    const radSq = 12 * 12;
    for (const seg of vrWallObstacles) {
        if (seg.floorIdx !== undefined && seg.floorIdx !== vrState.activeFloorIdx) continue;
        if (pointToSegDistSq(px, pz, seg.x1, seg.z1, seg.x2, seg.z2) < radSq) return true;
    }
    return false;
}

function moveVrAlong(forwardM, strafeM) {
    if (!vrWalkEnabled || !camera) return;
    const forward = new THREE.Vector3(0, 0, -1).applyQuaternion(camera.quaternion);
    forward.y = 0;
    if (forward.lengthSq() > 0.0001) forward.normalize();
    const right = new THREE.Vector3(1, 0, 0).applyQuaternion(camera.quaternion);
    right.y = 0;
    if (right.lengthSq() > 0.0001) right.normalize();

    const totalDx = (forward.x * forwardM + right.x * strafeM) * SCALE;
    const totalDz = (forward.z * forwardM + right.z * strafeM) * SCALE;
    const totalLen = Math.hypot(totalDx, totalDz);
    const steps = Math.max(1, Math.ceil(totalLen / 8));
    const stepDx = totalDx / steps;
    const stepDz = totalDz / steps;

    let blocked = false;
    for (let s = 0; s < steps; s++) {
        const nx = camera.position.x + stepDx;
        const nz = camera.position.z + stepDz;
        if (!hitsSolidWall(nx, nz)) {
            camera.position.x = nx;
            camera.position.z = nz;
        } else if (!hitsSolidWall(nx, camera.position.z)) {
            camera.position.x = nx;
        } else if (!hitsSolidWall(camera.position.x, nz)) {
            camera.position.z = nz;
        } else {
            blocked = true;
            break;
        }
    }
    if (blocked && steps === 1) {
        showToast("Muro sólido — pasa por una puerta");
    } else if (blocked && Math.abs(totalLen) > 0.1) {
        clearTimeout(window._vrWallToastTimer);
        window._vrWallToastTimer = setTimeout(() => {}, 600);
    }
    camera.position.y = (vrState.floorY || 0) + 82;
    render3DFrame();
}

window.vrStep = function(meters) { moveVrAlong(meters || 0.65, 0); };
window.vrStrafe = function(meters) { moveVrAlong(0, meters || 0.65); };

window.stopVrMove = function() {
    if (vrState.moveDelayTimer) { clearTimeout(vrState.moveDelayTimer); vrState.moveDelayTimer = null; }
    if (vrState.moveTimer) { clearInterval(vrState.moveTimer); vrState.moveTimer = null; }
};

window.startVrMove = function(fwdDir, strafeDir) {
    window.stopVrMove();
    if (!vrWalkEnabled) return;
    moveVrAlong((fwdDir || 0) * 0.55, (strafeDir || 0) * 0.55);
    vrState.moveDelayTimer = setTimeout(() => {
        if (!vrWalkEnabled) return;
        vrState.moveTimer = setInterval(() => {
            if (!vrWalkEnabled) { window.stopVrMove(); return; }
            moveVrAlong((fwdDir || 0) * 0.16, (strafeDir || 0) * 0.16);
        }, 60);
    }, 170);
};

function aimCameraAtBestPortal(startX, startZ, bounds, sourceModules) {
    const portals = (sourceModules || modules).filter(m => m.type === 'door' || m.type === 'window');
    let bestTarget = null, bestScore = Infinity;
    for (const p of portals) {
        const px = p.x - bounds.cx, pz = p.y - bounds.cy;
        const d = Math.hypot(px - startX, pz - startZ);
        const score = d - (p.type === 'door' ? 120 : 0);
        if (d >= 70 && score < bestScore) { bestScore = score; bestTarget = { x: px, z: pz }; }
    }
    const tx = bestTarget ? bestTarget.x : 0;
    const tz = bestTarget ? bestTarget.z : -100;
    vrState.yaw = Math.atan2(startX - tx, startZ - tz);
    vrState.pitch = -0.02;
    vrState.touchYawOffset = 0;
    vrState.touchPitchOffset = 0;
    vrState.anchorYaw = vrState.liveQuat ? extractHorizonYaw(vrState.liveQuat).yaw : null;
    vrState.anchorFlat = false;
}

window.vrTeleportRoom = function(roomIdx, floorIdx) {
    if (!vrWalkEnabled || !camera) return;
    if (typeof syncActiveFloorStore === 'function') syncActiveFloorStore();
    const bounds = getPlanCentroid();
    const allRooms = [];
    const list = (Array.isArray(floors) && floors.length > 0) ? floors : [{ elevation: 0, modules }];
    list.forEach((fl, fi) => {
        for (const m of (fl.modules || [])) {
            if ((m.type || 'room') === 'room') allRooms.push({ rm: m, fi, elev: fl.elevation || fi * 2.95, mods: fl.modules });
        }
    });

    let sx = 0, sz = bounds.radius * 0.95, fIdx = 0, fy = 0, sMods = modules;
    if (roomIdx >= 0 && roomIdx < allRooms.length) {
        const chosen = allRooms[roomIdx];
        sx = chosen.rm.x - bounds.cx;
        sz = chosen.rm.y - bounds.cy;
        fIdx = chosen.fi;
        fy = chosen.elev * SCALE;
        sMods = chosen.mods;
    } else if (typeof floorIdx === 'number' && floorIdx >= 0 && floorIdx < list.length) {
        fIdx = floorIdx;
        fy = (list[fIdx].elevation || fIdx * 2.95) * SCALE;
        sMods = list[fIdx].modules || modules;
    }
    vrState.activeFloorIdx = fIdx;
    vrState.floorY = fy;
    camera.position.set(sx, fy + 82, sz);
    aimCameraAtBestPortal(sx, sz, bounds, sMods);
    updateVrCameraOrientation();
    render3DFrame();
    const chips = document.querySelectorAll('.vr-room-chip');
    chips.forEach((el, idx) => el.classList.toggle('active', idx === (roomIdx >= 0 ? roomIdx : allRooms.length)));
};

function renderVrRoomChips() {
    const host = document.getElementById('vr-rooms');
    if (!host) return;
    if (typeof syncActiveFloorStore === 'function') syncActiveFloorStore();
    const list = (Array.isArray(floors) && floors.length > 0) ? floors : [{ modules }];
    const multi = list.length > 1;
    const allRooms = [];
    list.forEach((fl, fi) => {
        for (const rm of (fl.modules || [])) {
            if ((rm.type || 'room') === 'room') allRooms.push({ rm, fi });
        }
    });
    host.innerHTML = '';
    allRooms.forEach((entry, idx) => {
        const b = document.createElement('button');
        b.className = 'vr-room-chip' + (idx === 0 ? ' active' : '');
        const baseName = (entry.rm.label && entry.rm.label.trim()) ? entry.rm.label.trim() : `Sala ${idx + 1}`;
        b.textContent = multi ? `N${entry.fi + 1} · ${baseName}` : baseName;
        b.onclick = () => window.vrTeleportRoom(idx, entry.fi);
        host.appendChild(b);
    });
    const ext = document.createElement('button');
    ext.className = 'vr-room-chip' + (allRooms.length === 0 ? ' active' : '');
    ext.textContent = 'Exterior';
    ext.onclick = () => window.vrTeleportRoom(-1, 0);
    host.appendChild(ext);
}

window.adjustArScale = function(delta) {
    arMaquetteScale = Math.max(0.4, Math.min(2.6, Math.round((arMaquetteScale + delta) * 10) / 10));
    const lbl = document.getElementById('ar-scale-label');
    if (lbl) lbl.textContent = `Escala ${arMaquetteScale.toFixed(1)}×`;
    applyArMaquetteTransform();
    if (is3DInitialized) configure3DLighting();
    render3DFrame();
};

window.adjustArHeight = function(delta) {
    arMaquetteYOffset = Math.max(-120, Math.min(140, arMaquetteYOffset + delta));
    applyArMaquetteTransform();
    if (is3DInitialized) configure3DLighting();
    render3DFrame();
};

window.rotateArMaquette = function() {
    arMaquetteRotY = (arMaquetteRotY + Math.PI / 4) % (Math.PI * 2);
    applyArMaquetteTransform();
    render3DFrame();
};

window.toggleVrStereo = function(forceVal) {
    vrStereoEnabled = (typeof forceVal === 'boolean') ? forceVal : !vrStereoEnabled;
    const btn = document.getElementById('btn-vr-stereo');
    const div = document.getElementById('vr-stereo-divider');
    if (btn) btn.classList.toggle('active', vrStereoEnabled);
    if (div) div.style.display = (vrStereoEnabled && vrWalkEnabled) ? 'block' : 'none';
    if (!vrStereoEnabled && renderer) {
        renderer.setScissorTest(false);
        renderer.setViewport(0, 0, window.innerWidth, window.innerHeight);
    }
    render3DFrame();
    showToast(vrStereoEnabled ? "Visor VR Estéreo (doble lente)" : "Vista VR pantalla única");
};

window.toggleVrFullscreen = function(forceVal) {
    vrFullscreenEnabled = (typeof forceVal === 'boolean') ? forceVal : !vrFullscreenEnabled;
    document.body.classList.toggle('vr-fullscreen', vrFullscreenEnabled);
    const btn = document.getElementById('btn-vr-fs');
    if (btn) btn.classList.toggle('active', vrFullscreenEnabled);
    notifyApp('vrfs', { on: vrFullscreenEnabled ? '1' : '0' });
};

async function startArCameraFeed() {
    if (arCameraStream) return true;
    const videoEl = document.getElementById('ar-camera-bg');
    if (!navigator.mediaDevices || !navigator.mediaDevices.getUserMedia) {
        showToast("Cámara AR no disponible en este dispositivo");
        return false;
    }
    try {
        try {
            arCameraStream = await navigator.mediaDevices.getUserMedia({
                video: { facingMode: { ideal: "environment" }, width: { ideal: 1280 }, height: { ideal: 720 } },
                audio: false
            });
        } catch (_) {
            arCameraStream = await navigator.mediaDevices.getUserMedia({ video: true, audio: false });
        }
        if (!arCameraEnabled) { stopArCameraFeed(); return false; }
        if (videoEl) {
            videoEl.srcObject = arCameraStream;
            videoEl.style.display = 'block';
            try { await videoEl.play(); } catch (_) {}
        }
        document.body.classList.add('ar-active');
        return true;
    } catch (_) {
        showToast("Activa el permiso de cámara para ver en AR");
        return false;
    }
}

function stopArCameraFeed() {
    try {
        if (arCameraStream) {
            arCameraStream.getTracks().forEach(t => { try { t.stop(); } catch (_) {} });
            arCameraStream = null;
        }
        const videoEl = document.getElementById('ar-camera-bg');
        if (videoEl) {
            try { videoEl.pause(); } catch (_) {}
            videoEl.srcObject = null;
            videoEl.style.display = 'none';
        }
    } catch (_) {}
    document.body.classList.remove('ar-active');
}

function render3DFrame() {
    if (!renderer || !scene || !camera) return;
    if (!vrWalkEnabled && pinBeacons3D.length > 0) {
        const t = Date.now() * 0.004;
        for (let i = 0; i < pinBeacons3D.length; i++) {
            const b = pinBeacons3D[i];
            if (b.userData && typeof b.userData.baseY === 'number') {
                b.position.y = b.userData.baseY + Math.sin(t + i) * 2.4;
            }
        }
    }
    if (vrWalkEnabled) updateVrCameraOrientation();
    else if (controls) controls.update();

    if (vrWalkEnabled && vrStereoEnabled && stereoCam) {
        const w = window.innerWidth, h = Math.max(1, window.innerHeight);
        const halfW = Math.floor(w / 2);
        camera.updateMatrixWorld(true);
        stereoCam.aspect = 0.5;
        stereoCam.update(camera);
        renderer.setScissorTest(true);
        renderer.setViewport(0, 0, halfW, h);
        renderer.setScissor(0, 0, halfW, h);
        renderer.render(scene, stereoCam.cameraL);
        renderer.setViewport(halfW, 0, w - halfW, h);
        renderer.setScissor(halfW, 0, w - halfW, h);
        renderer.render(scene, stereoCam.cameraR);
        renderer.setScissorTest(false);
        renderer.setViewport(0, 0, w, h);
    } else {
        renderer.render(scene, camera);
    }
}

function stop3DLoop() {
    if (anim3DFrmId !== null && typeof cancelAnimationFrame === 'function') {
        cancelAnimationFrame(anim3DFrmId);
    }
    anim3DFrmId = null;
}

function start3DLoop() {
    if (!is3DInitialized || !is3DActive || isRenderPaused || anim3DFrmId !== null) return;
    const tick = () => {
        if (!is3DInitialized || !is3DActive || isRenderPaused) {
            anim3DFrmId = null;
            return;
        }
        render3DFrame();
        anim3DFrmId = typeof requestAnimationFrame === 'function' ? requestAnimationFrame(tick) : null;
    };
    anim3DFrmId = typeof requestAnimationFrame === 'function' ? requestAnimationFrame(tick) : null;
}
