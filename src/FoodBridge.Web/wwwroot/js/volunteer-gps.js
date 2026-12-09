window.initVolunteerGpsBroadcaster = function (config) {
    const consentCheckbox = document.getElementById(config.consentCheckboxId);
    const startBtn = document.getElementById(config.startBtnId);
    const stopBtn = document.getElementById(config.stopBtnId);
    const simulateBtn = document.getElementById(config.simulateBtnId);
    const statusEl = document.getElementById(config.statusElementId);

    const mapCtrl = window.FoodBridgeMaps.initTrackingMap({
        containerId: config.mapContainerId,
        pickupLat: config.pickupLat,
        pickupLng: config.pickupLng,
        dropoffLat: config.dropoffLat,
        dropoffLng: config.dropoffLng,
        volunteerLat: config.initialVolunteerLat,
        volunteerLng: config.initialVolunteerLng
    });

    let watchId = null;
    let simStep = 0;

    if (!window.signalR) {
        if (statusEl) statusEl.textContent = "SignalR client library missing.";
        return;
    }

    const connection = new signalR.HubConnectionBuilder()
        .withUrl("/hubs/tracking")
        .withAutomaticReconnect()
        .build();

    function setStatus(msg) {
        if (statusEl) statusEl.textContent = msg;
    }

    function sendCoords(lat, lng, accuracy) {
        if (mapCtrl) mapCtrl.updateVolunteer(lat, lng);
        connection.invoke("SendVolunteerLocation", config.taskId, lat, lng, accuracy || null)
            .then(() => setStatus(`Live GPS sent: ${lat.toFixed(5)}, ${lng.toFixed(5)} at ${new Date().toLocaleTimeString()}`))
            .catch((err) => setStatus("GPS broadcast error: " + (err.message || err)));
    }

    connection.start()
        .then(() => connection.invoke("JoinTaskTracking", config.taskId))
        .then(() => setStatus("Connected to SignalR tracking hub."))
        .catch((err) => setStatus("Hub connection failed: " + err));

    if (consentCheckbox) {
        consentCheckbox.addEventListener("change", () => {
            const granted = consentCheckbox.checked;
            connection.invoke("SetGpsConsent", config.taskId, granted)
                .then(() => {
                    setStatus(granted ? "GPS sharing consent enabled." : "GPS sharing paused.");
                    if (!granted && watchId !== null && navigator.geolocation) {
                        navigator.geolocation.clearWatch(watchId);
                        watchId = null;
                    }
                })
                .catch((err) => setStatus("Failed updating consent: " + err));
        });
    }

    if (startBtn) {
        startBtn.addEventListener("click", () => {
            if (consentCheckbox && !consentCheckbox.checked) {
                setStatus("Enable GPS consent checkbox first.");
                return;
            }
            if (!navigator.geolocation) {
                setStatus("Browser Geolocation API is not supported on this device.");
                return;
            }
            if (watchId !== null) return;

            setStatus("Requesting browser GPS location...");
            watchId = navigator.geolocation.watchPosition(
                (pos) => sendCoords(pos.coords.latitude, pos.coords.longitude, pos.coords.accuracy),
                (err) => setStatus("Geolocation error: " + err.message),
                { enableHighAccuracy: true, maximumAge: 5000, timeout: 15000 }
            );
        });
    }

    if (stopBtn) {
        stopBtn.addEventListener("click", () => {
            if (watchId !== null && navigator.geolocation) {
                navigator.geolocation.clearWatch(watchId);
                watchId = null;
                setStatus("Live GPS watch stopped.");
            }
        });
    }

    if (simulateBtn) {
        simulateBtn.addEventListener("click", () => {
            if (consentCheckbox && !consentCheckbox.checked) {
                setStatus("Enable GPS consent checkbox first.");
                return;
            }
            simStep = (simStep + 1) % 6;
            const t = simStep / 5;
            const lat = config.pickupLat + (config.dropoffLat - config.pickupLat) * t;
            const lng = config.pickupLng + (config.dropoffLng - config.pickupLng) * t;
            sendCoords(lat, lng, 12);
        });
    }
};
