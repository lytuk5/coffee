(() => {
    const parse = pin => pin ? pin.split(",").map(Number).reverse() : null;
    for (const box of document.querySelectorAll(".pin-picker")) {
        const input = box.querySelector("input[type=hidden]");
        const [latBox, lonBox] = box.querySelectorAll("input[type=text]");
        const status = box.querySelector("[role=status]");
        const origin = parse(box.dataset.origin);
        const panel = box.querySelector(".pin-map");
        const map = L.map(panel, {scrollWheelZoom:false, attributionControl:true});
        map.attributionControl.setPrefix(false);
        const icon = name => L.divIcon({className:name,iconSize:[20,20],iconAnchor:[10,10]});
        if (origin) L.marker(origin, {icon:icon("pin-origin"),interactive:false}).addTo(map).bindTooltip("Quán",{permanent:true});
        let marker, revision = 0;
        const address = input.form?.querySelector(input.name === "ShopPin" ? "[name=ShopAddress]" : "[name=address]");
        address?.addEventListener("input", () => set(null, false));
        function set(point, notify = true, center = true) {
            revision++;
            const [lat,lon] = point || [];
            if (lat >= 8 && lat <= 24 && lon >= 102 && lon <= 110) {
                latBox.value = lat.toFixed(6);
                lonBox.value = lon.toFixed(6);
                input.value = lonBox.value + "," + latBox.value;
                if (!marker) {
                    marker = L.marker(point,{icon:icon("pin-dot"),draggable:true,title:"Điểm đã chọn"}).addTo(map);
                    marker.on("dragend", () => {
                        const pos = marker.getLatLng();
                        set([pos.lat,pos.lng],true,false);
                    });
                }
                marker.setLatLng(point);
                if (center) map.setView(point,16);
                status.textContent = "Đã ghim · " + latBox.value + ", " + lonBox.value + ". Kéo chấm đỏ để chỉnh.";
            } else {
                input.value = "";
                marker?.remove();
                marker = null;
                latBox.value = lonBox.value = "";
                status.textContent = "Chọn điểm trên bản đồ Việt Nam hoặc dùng vị trí hiện tại.";
            }
            if (notify) input.dispatchEvent(new Event("change",{bubbles:true}));
        }
        map.on("click", e => set([e.latlng.lat,e.latlng.lng],true,map.getZoom()<12));
        box.querySelector("[data-place]").onclick = () => set([latBox,lonBox].map(f=>Number(f.value.trim().replace(",","."))));
        box.querySelector("[data-locate]").onclick = () => {
            const request = ++revision;
            const failed = () => { if (request === revision) status.textContent = "Không xác định được vị trí. Bạn có thể chạm trực tiếp lên bản đồ."; };
            if (!navigator.geolocation) return failed();
            status.textContent = "Đang lấy vị trí…";
            navigator.geolocation.getCurrentPosition(p => request === revision && set([p.coords.latitude,p.coords.longitude]),failed,
                {timeout:10000,enableHighAccuracy:true});
        };
        input.addEventListener("restore-pin", () => set(parse(input.value),false));
        const initial = parse(input.value);
        map.setView(initial || origin || [10.7769,106.7009],initial ? 16 : origin ? 14 : 12);
        if (initial) set(initial,false);
        new ResizeObserver(()=>map.invalidateSize()).observe(panel);
        const observer = new IntersectionObserver(entries => {
            if (!entries.some(e=>e.isIntersecting)) return;
            observer.disconnect();
            L.tileLayer("https://tile.openstreetmap.org/{z}/{x}/{y}.png", {
                maxZoom:19,referrerPolicy:"origin",
                attribution:'&copy; <a href="https://www.openstreetmap.org/copyright" target="_blank" rel="noopener">OpenStreetMap contributors</a>'
            }).on("tileerror", () => {
                status.textContent = "Không tải được một số ô bản đồ. Bạn có thể dùng vị trí hiện tại hoặc nhập tọa độ.";
            }).addTo(map);
        });
        observer.observe(panel);
    }
})();
