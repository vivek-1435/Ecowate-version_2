(function (window) {
    const readyCallbacks = [];
    let googleMapsLoaded = false;

    window.foodBridgeMapsReady = function () {
        googleMapsLoaded = !!(window.google && window.google.maps);
        while (readyCallbacks.length > 0) {
            const fn = readyCallbacks.shift();
            try { fn(); } catch (e) { console.error("Map callback error", e); }
        }
    };

    function onMapsReady(fn) {
        if (!window.FOODBRIDGE_MAPS_KEY) {
            fn(false);
            return;
        }
        if (googleMapsLoaded || (window.google && window.google.maps)) {
            googleMapsLoaded = true;
            fn(true);
        } else {
            readyCallbacks.push(() => fn(true));
        }
    }

    function createFallbackCanvas(container, centerLat, centerLng, hintText) {
        container.innerHTML = "";
        const surface = document.createElement("div");
        surface.className = "fb-fallback-map";

        const banner = document.createElement("div");
        banner.className = "fb-fallback-banner";
        banner.textContent = hintText || "Interactive Map (Demo Mode — set GOOGLE_MAPS_API_KEY for Google Maps tiles)";
        surface.appendChild(banner);

        container.appendChild(surface);

        const state = {
            surface,
            centerLat,
            centerLng,
            span: 0.08,
            markers: new Map()
        };

        function toPercent(lat, lng) {
            const x = 50 + ((lng - state.centerLng) / state.span) * 100;
            const y = 50 - ((lat - state.centerLat) / state.span) * 100;
            return {
                x: Math.max(5, Math.min(95, x)),
                y: Math.max(10, Math.min(92, y))
            };
        }

        function fromOffset(offsetX, offsetY) {
            const rect = surface.getBoundingClientRect();
            const px = (offsetX / rect.width) * 100;
            const py = (offsetY / rect.height) * 100;
            const lng = state.centerLng + ((px - 50) / 100) * state.span;
            const lat = state.centerLat - ((py - 50) / 100) * state.span;
            return { lat: Number(lat.toFixed(6)), lng: Number(lng.toFixed(6)) };
        }

        function setMarker(key, lat, lng, label, color, onClick) {
            let el = state.markers.get(key);
            if (!el) {
                el = document.createElement("div");
                el.className = "fb-fallback-pin";
                const dot = document.createElement("span");
                dot.className = "fb-fallback-pin-dot";
                const text = document.createElement("span");
                text.className = "fb-fallback-pin-label";
                el.appendChild(dot);
                el.appendChild(text);
                surface.appendChild(el);
                state.markers.set(key, el);
            }
            const pos = toPercent(lat, lng);
            el.style.left = pos.x + "%";
            el.style.top = pos.y + "%";
            el.querySelector(".fb-fallback-pin-dot").style.backgroundColor = color || "#16a34a";
            el.querySelector(".fb-fallback-pin-label").textContent = `${label} (${lat.toFixed(4)}, ${lng.toFixed(4)})`;
            el.onclick = onClick ? (ev) => { ev.stopPropagation(); onClick(); } : null;
        }

        function recenter(lat, lng) {
            state.centerLat = lat;
            state.centerLng = lng;
        }

        return { surface, setMarker, fromOffset, recenter };
    }

    window.FoodBridgeMaps = {
        initLocationPicker: function (opts) {
            const container = document.getElementById(opts.containerId);
            if (!container) return;
            const latInput = document.getElementById(opts.latInputId);
            const lngInput = document.getElementById(opts.lngInputId);
            const useGpsBtn = opts.useGpsBtnId ? document.getElementById(opts.useGpsBtnId) : null;

            const startLat = parseFloat(latInput?.value) || opts.defaultLat || 37.7749;
            const startLng = parseFloat(lngInput?.value) || opts.defaultLng || -122.4194;

            function updateInputs(lat, lng) {
                if (latInput) latInput.value = Number(lat).toFixed(6);
                if (lngInput) lngInput.value = Number(lng).toFixed(6);
            }

            onMapsReady(function (hasGoogle) {
                if (hasGoogle) {
                    const center = { lat: startLat, lng: startLng };
                    const map = new google.maps.Map(container, { center, zoom: 13 });
                    const marker = new google.maps.Marker({ position: center, map, draggable: true });

                    map.addListener("click", (e) => {
                        marker.setPosition(e.latLng);
                        updateInputs(e.latLng.lat(), e.latLng.lng());
                    });
                    marker.addListener("dragend", (e) => {
                        updateInputs(e.latLng.lat(), e.latLng.lng());
                    });

                    if (useGpsBtn && navigator.geolocation) {
                        useGpsBtn.addEventListener("click", () => {
                            navigator.geolocation.getCurrentPosition((pos) => {
                                const p = { lat: pos.coords.latitude, lng: pos.coords.longitude };
                                map.setCenter(p);
                                marker.setPosition(p);
                                updateInputs(p.lat, p.lng);
                            });
                        });
                    }
                } else {
                    const fb = createFallbackCanvas(container, startLat, startLng, "Click anywhere on map to set pin (Google Maps fallback mode)");
                    fb.setMarker("picked", startLat, startLng, "Selected Pin", "#16a34a");
                    fb.surface.addEventListener("click", (e) => {
                        const rect = fb.surface.getBoundingClientRect();
                        const coords = fb.fromOffset(e.clientX - rect.left, e.clientY - rect.top);
                        fb.setMarker("picked", coords.lat, coords.lng, "Selected Pin", "#16a34a");
                        updateInputs(coords.lat, coords.lng);
                    });

                    if (useGpsBtn && navigator.geolocation) {
                        useGpsBtn.addEventListener("click", () => {
                            navigator.geolocation.getCurrentPosition((pos) => {
                                fb.recenter(pos.coords.latitude, pos.coords.longitude);
                                fb.setMarker("picked", pos.coords.latitude, pos.coords.longitude, "My GPS", "#16a34a");
                                updateInputs(pos.coords.latitude, pos.coords.longitude);
                            });
                        });
                    }
                }
            });
        },

        initDiscoveryMap: function (opts) {
            const container = document.getElementById(opts.containerId);
            if (!container) return;

            onMapsReady(function (hasGoogle) {
                if (hasGoogle) {
                    const map = new google.maps.Map(container, {
                        center: { lat: opts.centerLat, lng: opts.centerLng },
                        zoom: 12
                    });
                    new google.maps.Marker({
                        position: { lat: opts.centerLat, lng: opts.centerLng },
                        map,
                        title: "Search Center",
                        icon: "http://maps.google.com/mapfiles/ms/icons/blue-dot.png"
                    });

                    const infoWindow = new google.maps.InfoWindow();
                    (opts.items || []).forEach((item) => {
                        const marker = new google.maps.Marker({
                            position: { lat: item.latitude, lng: item.longitude },
                            map,
                            title: item.title
                        });
                        marker.addListener("click", () => {
                            infoWindow.setContent(`<div><strong>${item.title}</strong><br/>${item.quantity}<br/><a href="${item.detailsUrl}">View &amp; Claim</a></div>`);
                            infoWindow.open(map, marker);
                        });
                    });
                } else {
                    const fb = createFallbackCanvas(container, opts.centerLat, opts.centerLng, "Available Food Map (Click any pin to open listing)");
                    fb.setMarker("center", opts.centerLat, opts.centerLng, "Search Center", "#2563eb");
                    (opts.items || []).forEach((item) => {
                        fb.setMarker("item-" + item.id, item.latitude, item.longitude, item.title, "#16a34a", () => {
                            if (item.detailsUrl) window.location.href = item.detailsUrl;
                        });
                    });
                }
            });
        },

        initTrackingMap: function (opts) {
            const container = document.getElementById(opts.containerId);
            if (!container) return null;

            const controller = {
                updateVolunteer: function () { }
            };

            onMapsReady(function (hasGoogle) {
                if (hasGoogle) {
                    const map = new google.maps.Map(container, {
                        center: { lat: opts.pickupLat, lng: opts.pickupLng },
                        zoom: 13
                    });
                    new google.maps.Marker({
                        position: { lat: opts.pickupLat, lng: opts.pickupLng },
                        map,
                        title: "Pickup Location",
                        icon: "http://maps.google.com/mapfiles/ms/icons/green-dot.png"
                    });
                    new google.maps.Marker({
                        position: { lat: opts.dropoffLat, lng: opts.dropoffLng },
                        map,
                        title: "Dropoff Location",
                        icon: "http://maps.google.com/mapfiles/ms/icons/orange-dot.png"
                    });

                    let volMarker = null;
                    if (opts.volunteerLat && opts.volunteerLng) {
                        volMarker = new google.maps.Marker({
                            position: { lat: opts.volunteerLat, lng: opts.volunteerLng },
                            map,
                            title: "Volunteer Live GPS",
                            icon: "http://maps.google.com/mapfiles/ms/icons/blue-dot.png"
                        });
                    }

                    controller.updateVolunteer = function (lat, lng) {
                        const pos = { lat, lng };
                        if (!volMarker) {
                            volMarker = new google.maps.Marker({
                                position: pos,
                                map,
                                title: "Volunteer Live GPS",
                                icon: "http://maps.google.com/mapfiles/ms/icons/blue-dot.png"
                            });
                        } else {
                            volMarker.setPosition(pos);
                        }
                    };
                } else {
                    const midLat = (opts.pickupLat + opts.dropoffLat) / 2;
                    const midLng = (opts.pickupLng + opts.dropoffLng) / 2;
                    const fb = createFallbackCanvas(container, midLat, midLng, "Live Delivery Map: Green=Pickup, Amber=Dropoff, Blue=Volunteer");
                    fb.setMarker("pickup", opts.pickupLat, opts.pickupLng, "Pickup", "#16a34a");
                    fb.setMarker("dropoff", opts.dropoffLat, opts.dropoffLng, "Dropoff", "#d97706");
                    if (opts.volunteerLat && opts.volunteerLng) {
                        fb.setMarker("volunteer", opts.volunteerLat, opts.volunteerLng, "Volunteer", "#2563eb");
                    }
                    controller.updateVolunteer = function (lat, lng) {
                        fb.setMarker("volunteer", lat, lng, "Volunteer (Live)", "#2563eb");
                    };
                }
            });

            return controller;
        }
    };
})(window);
