(() => {
    "use strict";

    const cart = document.querySelector(".view-cart");
    const template = document.querySelector("#cart-edit-template");
    if (!cart || !template || !window.HTMLDialogElement) return;
    const money = n => n.toLocaleString("vi-VN") + "đ";

    cart.addEventListener("click", event => {
        const button = event.target.closest("[data-edit-item]");
        if (!button || cart.inert) return;
        const row = button.closest(".cart-item-row");
        const item = JSON.parse(button.dataset.editItem);
        const dialog = template.content.querySelector("dialog").cloneNode(true);
        const form = dialog.querySelector("form");
        const fields = form.elements;
        const size = fields.size;
        const count = fields.editCount;
        const save = form.querySelector('[type="submit"]');
        dialog.querySelector("h2").textContent = "Sửa món · " + item.name;
        fields.key.value = row.querySelector('[name="key"]').value;
        fields.revision.value = row.querySelector('[name="revision"]').value;
        fields.expectedName.value = item.name;
        fields.drink.value = String(item.drink);

        count.add(new Option("Tất cả " + item.quantity + " phần", item.quantity));
        if (item.valid) {
            for (let n = 1; n < item.quantity; n++)
                count.add(new Option(n + " phần", n));
        }
        form.querySelector("[data-count-label]").hidden = count.options.length === 1;
        if (item.sizes.length) {
            if (!item.sizes.some(s => s.label === item.size)) size.add(new Option("Chọn lại kích cỡ", ""));
            for (const option of item.sizes) {
                size.add(new Option("Size " + option.label + " · " + money(option.price),
                    option.label, false, option.label === item.size));
            }
        } else {
            size.disabled = true;
            form.querySelector("[data-size-label]").hidden = true;
        }
        form.querySelector(".drink-options").hidden = !item.drink;
        for (const name of ["sugar", "ice"]) {
            fields[name].disabled = !item.drink;
            fields[name].value = item[name] ?? "";
        }
        fields.note.value = item.note;

        const peers = Array.from(cart.querySelectorAll("[data-edit-item]"))
            .filter(other => other !== button)
            .map(other => JSON.parse(other.dataset.editItem))
            .filter(other => other.id === item.id && other.valid);
        function preview() {
            const price = size.disabled ? item.price : item.sizes.find(s => s.label === size.value)?.price;
            const amount = Number(count.value);
            fields.expectedPrice.value = price ?? "";
            const note = fields.note.value.trim();
            const same = other => (other.size ?? "") === size.value &&
                ["sugar", "ice"].every(k => String(other[k] ?? "") === (item.drink ? fields[k].value : "")) &&
                other.note.replace(/\r\n?/g, "\n") === note;
            const existing = peers.find(same);
            const split = amount < item.quantity;
            let hint = "";
            let blocked = price == null || (item.valid && same(item));
            if (price == null) hint = "Chọn kích cỡ đang bán để tiếp tục.";
            else if (same(item) && item.valid) hint = "Hãy thay đổi lựa chọn hoặc ghi chú để lưu.";
            else if (existing && existing.quantity + amount > 99) {
                hint = "Gộp các phần cùng tùy chọn sẽ vượt quá 99 phần.";
                blocked = true;
            } else if (existing) hint = "Các phần cùng tùy chọn sẽ gộp thành " + (existing.quantity + amount) + " phần.";
            else if (split) hint = (item.quantity - amount) + " phần còn lại giữ nguyên.";
            else if (!item.valid) hint = "Cập nhật cả dòng theo thực đơn hiện tại.";
            form.querySelector("[data-edit-price]").textContent = price == null ? "" :
                amount + " × " + money(price) + " = " + money(price * amount);
            form.querySelector("[data-edit-message]").textContent = hint;
            save.disabled = blocked;
        }
        form.addEventListener("input", preview);
        form.addEventListener("change", preview);
        form.querySelector("[data-edit-cancel]").addEventListener("click", () => dialog.close());
        // Leave the form in its row until the existing AJAX cart handler has read it.
        form.addEventListener("submit", () => dialog.close());
        function keepNotice() {
            const notice = dialog.querySelector("#network-notice");
            if (notice) document.body.append(notice);
        }
        dialog.addEventListener("close", () => { keepNotice(); dialog.remove(); }, {once:true});
        form.addEventListener("submit", keepNotice);
        preview();
        row.append(dialog);
        dialog.showModal();
    });

    // Follow the edited row even if it has merged or moved after an AJAX refresh.
    new MutationObserver(() => {
        const edited = cart.querySelector("[data-edited-item]");
        if (!edited) return;
        const button = edited.closest(".cart-item-row").querySelector("[data-edit-item]");
        button?.focus({preventScroll:true});
        edited.scrollIntoView({block:"nearest"});
    }).observe(cart, {childList:true});
})();
