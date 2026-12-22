(() => {
    const form = document.querySelector(".store-config form");
    const fields = form.elements;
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
