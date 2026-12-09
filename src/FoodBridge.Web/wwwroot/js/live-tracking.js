window.initLiveTaskViewer = function (config) {
    const statusEl = document.getElementById(config.statusElementId);
    const coordsEl = document.getElementById(config.coordsElementId);

    const mapCtrl = window.FoodBridgeMaps.initTrackingMap({
        containerId: config.mapContainerId,
        pickupLat: config.pickupLat,
        pickupLng: config.pickupLng,
        dropoffLat: config.dropoffLat,
        dropoffLng: config.dropoffLng,
        volunteerLat: config.initialVolunteerLat,
        volunteerLng: config.initialVolunteerLng
    });

    if (!window.signalR) {
        if (statusEl) statusEl.textContent = "SignalR client unavailable.";
        return;
    }

    const connection = new signalR.HubConnectionBuilder()
        .withUrl("/hubs/tracking")
        .withAutomaticReconnect()
        .build();

    connection.on("ReceiveVolunteerLocation", function (payload) {
        if (payload.taskId !== config.taskId) return;
        if (mapCtrl) mapCtrl.updateVolunteer(payload.latitude, payload.longitude);
        if (coordsEl) {
            coordsEl.textContent = `${payload.latitude.toFixed(5)}, ${payload.longitude.toFixed(5)} (updated ${new Date(payload.updatedAt).toLocaleTimeString()})`;
        }
        if (statusEl) {
            statusEl.textContent = `Live GPS Active (${payload.status})`;
        }
    });

    connection.on("GpsConsentChanged", function (payload) {
        if (payload.taskId !== config.taskId) return;
        if (statusEl) {
            statusEl.textContent = payload.gpsConsentGranted
                ? "Volunteer GPS sharing enabled."
                : "Volunteer paused GPS sharing.";
        }
    });

    connection.start()
        .then(() => connection.invoke("JoinTaskTracking", config.taskId))
        .then((snapshot) => {
            if (snapshot && snapshot.gpsConsentGranted && snapshot.latitude && snapshot.longitude) {
                if (mapCtrl) mapCtrl.updateVolunteer(snapshot.latitude, snapshot.longitude);
                if (coordsEl) {
                    coordsEl.textContent = `${snapshot.latitude.toFixed(5)}, ${snapshot.longitude.toFixed(5)}`;
                }
            }
            if (statusEl) {
                statusEl.textContent = snapshot.gpsConsentGranted
                    ? "Connected to live tracking stream."
                    : "Waiting for volunteer GPS sharing consent.";
            }
        })
        .catch((err) => {
            console.error("SignalR tracking join failed:", err);
            if (statusEl) statusEl.textContent = "Unable to connect to live tracking.";
        });
};
