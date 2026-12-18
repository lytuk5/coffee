(() => {
    const form = document.querySelector(".store-config form");
    const fields = form.elements;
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
