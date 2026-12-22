(() => {
    const form = document.querySelector("#guest-cart");
    if (!form) return;
    const button = form.querySelector("[data-transfer]");
    function update() {
        const count = form.querySelectorAll("input[name=choices]:checked").length;
        button.disabled = !count;
        button.textContent = count ? "Chuyển món đã chọn (" + count + ")" : "Chuyển món đã chọn";
    }
    form.addEventListener("change", update);
    window.addEventListener("pageshow", update);
    update();
})();
