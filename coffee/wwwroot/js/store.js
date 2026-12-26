(() => {
    const form = document.querySelector(".store-config form");
    const fields = form.elements;
    // Native time controls follow the device's 12/24-hour preference. Keep the
    // original field for posting TimeOnly, and offer 24:00 as the end of a day.
    function timePicker(input, closing) {
        const label = input.closest("label");
        const caption = label.textContent.trim().toLowerCase();
        const field = document.createElement("div");
        const picker = document.createElement("div");
        picker.className = "store-time";
        function part(title, count) {
            const select = document.createElement("select");
            select.setAttribute("aria-label", title + " " + caption);
            for (let i = 0; i < count; i++) {
                const value = String(i).padStart(2, "0");
                select.add(new Option(value, value));
            }
            return select;
        }
        const hours = part("Giờ", closing ? 25 : 24);
        const minutes = part("Phút", 60);
        hours.id = input.id + "-hours";
        minutes.id = input.id + "-minutes";
        const [hour, minute] = input.value.split(":");
        hours.value = closing && hour === "00" && minute === "00" ? "24" : hour;
        minutes.value = minute;
        function sync() {
            const endOfDay = hours.value === "24";
            if (endOfDay) minutes.value = "00";
            minutes.disabled = endOfDay;
            input.value = (endOfDay ? "00" : hours.value) + ":" + minutes.value;
        }
        input.type = "hidden";
        label.htmlFor = hours.id;
        label.replaceWith(field);
        field.append(label, picker);
        picker.append(hours, ":", minutes);
        picker.addEventListener("change", sync);
        window.addEventListener("pageshow", sync);
        sync();
    }
    timePicker(fields.Opens, false);
    timePicker(fields.Closes, true);

    const list = form.querySelector("[data-coupon-list]");
    const addCode = form.querySelector("[data-add-code]");
    function updateRows() {
        const codes = new Set();
        for (const [i, row] of Array.from(list.children).entries()) {
            for (const field of row.querySelectorAll("input"))
                field.name = field.name.replace(/^offers\[\d+\]/, "offers[" + i + "]");
            const code = row.querySelector("[data-code]");
            const ship = row.querySelector("[data-ship]").checked;
            const percent = row.querySelector("[data-percent]");
            percent.disabled = ship;
            if (ship) percent.value = "";
            percent.placeholder = ship ? "—" : "10";
            percent.required = !ship && !!code.value.trim();
            code.required = ship || !!percent.value || row.querySelector("[data-public]").checked;
            const id = code.value.trim().toUpperCase();
            code.setCustomValidity(id && codes.has(id) ? "Mã này đã có trong danh sách." : "");
            codes.add(id);
            row.querySelector("[data-remove-code]").setAttribute("aria-label", "Xóa mã " + (id || "dòng " + (i + 1)));
        }
    }
    addCode.addEventListener("click", () => {
        list.append(document.querySelector("#coupon-template").content.cloneNode(true));
        updateRows();
        list.lastElementChild.querySelector("[data-code]").focus();
    });
    list.addEventListener("click", event => {
        const remove = event.target.closest("[data-remove-code]");
        if (!remove) return;
        const row = remove.closest("[data-coupon-row]");
        const next = row.nextElementSibling || row.previousElementSibling;
        row.remove();
        updateRows();
        if (next) next.querySelector("[data-code]").focus();
        else addCode.click();
    });
    list.addEventListener("input", updateRows);
    window.addEventListener("pageshow", updateRows);
    updateRows();
    const sample = form.querySelector("[data-example]");
    function update() {
        form.querySelector("[data-pause]").textContent = form.querySelector("#Paused").checked ? "Đang tạm dừng" : "Theo giờ bán";
        form.querySelector("[data-free-alert]").hidden = fields.PricePerKm.valueAsNumber !== 0;
        const cost = Math.max(0, Math.round(sample.valueAsNumber * 1000) - Math.round(fields.FreeKm.valueAsNumber * 1000))
            * fields.PricePerKm.valueAsNumber / 1000;
        form.querySelector("[data-sample]").textContent = Number.isFinite(cost) && cost >= 0
            ? Math.round(cost).toLocaleString("vi-VN") + "đ" : "—";
    }
    form.addEventListener("submit", event => {
        if (fields.PricePerKm.valueAsNumber === 0 &&
            !confirm("Đơn giá 0đ sẽ miễn phí giao hàng cho mọi đơn trong phạm vi. Bạn vẫn muốn lưu?"))
            event.preventDefault();
    });
    form.addEventListener("input", update);
    update();
})();
