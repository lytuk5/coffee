(() => {
    const root = document.querySelector(".order-journal");
    const copy = root?.querySelector("[data-order-copy]");
    if (!copy) return;
    copy.addEventListener("click", async () => {
        try {
            await navigator.clipboard.writeText(copy.dataset.orderCopy);
            copy.nextElementSibling.textContent = "Đã sao chép";
        } catch {
            const range = document.createRange();
            range.selectNodeContents(root.querySelector(".journal-id span"));
            const selection = window.getSelection();
            selection.removeAllRanges();
            selection.addRange(range);
            copy.nextElementSibling.textContent = "Đã chọn mã, hãy sao chép.";
        }
    });
    const qty = root.querySelector("#incident-qty");
    const { kind, itemId } = qty.form.elements;
    const buttons = root.querySelectorAll("[data-delta]");
    function update() {
        const affected = ["missing", "spill"].includes(kind.value);
        itemId.required = qty.required = affected;
        qty.max = itemId.selectedOptions[0]?.dataset.limit || "";
        for (const button of buttons) {
            button.disabled = button.dataset.delta === "-1" ? Number(qty.value) <= 1
                : !!qty.max && Number(qty.value) >= Number(qty.max);
        }
    }
    for (const button of buttons) button.addEventListener("click", () => {
        if (button.dataset.delta === "1") qty.stepUp();
        else qty.stepDown();
        update();
    });
    qty.form.addEventListener("input", update);
    update();
})();
