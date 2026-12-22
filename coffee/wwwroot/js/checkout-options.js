(() => {
    const form = document.querySelector(".checkout-dialog-form");
    if (!form) return;
    const { Note: note, Voucher: voucher, RouteToken: token, QuotedFee: chargedFee } = form.elements;
    const shortcuts = form.querySelector("[data-dropoffs]");
    const help = form.querySelector("#delivery-note-help");
    const notes = [...shortcuts.querySelectorAll("button")];
    const selected = text => note.value.split(/[;\n]/).some(part => part.trim() === text);
    function syncNotes() {
        help.textContent = "";
        for (const option of notes)
            option.setAttribute("aria-pressed", String(selected(option.textContent)));
    }
    shortcuts.hidden = false;
    for (const option of notes) option.addEventListener("click", () => {
        const text = option.textContent;
        let next = note.value;
        if (selected(text)) {
            // Remove only complete phrases, preserving custom instructions and line breaks.
            next = next.split("\n").map(line => line.split(";").filter(part => part.trim() !== text)
                .join(";").trimStart()).join("\n").trim();
        } else next = [note.value.trimEnd(), text].filter(Boolean).join("; ");
        if (next.length > note.maxLength) {
            help.textContent = "Ghi chú tối đa " + note.maxLength + " ký tự. Hãy rút gọn trước khi thêm.";
            return;
        }
        note.value = next;
        note.dispatchEvent(new Event("input", { bubbles: true }));
    });
    note.addEventListener("input", syncNotes);
    window.addEventListener("pageshow", syncNotes);
    syncNotes();

    const route = form.querySelector("[data-route]");
    const panel = form.querySelector("[data-offer-list]");
    const main = panel.querySelector("[data-offer-choice]");
    const others = panel.querySelector("[data-offer-others]");
    const details = panel.querySelector("details");
    const money = amount => amount.toLocaleString("vi-VN") + "đ";
    function updateOffers({ applied, dirty }) {
        const known = !!token.value && !!route.dataset.grossFee;
        const fee = Number(route.dataset.grossFee);
        const free = route.dataset.freeship === "yes";
        const saved = route.querySelector("[data-ship-saving]");
        saved.hidden = !known || !free || dirty || fee <= 0;
        saved.querySelector("b").textContent = saved.hidden ? "" : money(fee);
        const savings = route.querySelector("[data-total-saving]");
        const amount = Number(savings.dataset.totalSaving) + (known && free ? fee : 0);
        savings.hidden = dirty || !known || amount <= 0;
        savings.querySelector("b").textContent = savings.hidden ? "" : money(amount);
        const offers = JSON.parse(route.dataset.offers || "[]");
        panel.hidden = dirty || !offers.length || !known;
        if (panel.hidden) return;
        const active = !dirty && !!applied;
        const current = Number(route.dataset.base) + Number(chargedFee.value);
        // Only the delivery fee changes when the shopper chooses another address.
        const quotedFee = Number(route.dataset.offerFee);
        for (const offer of offers) {
            offer.saving = offer.Percent == null ? fee : offer.Amount;
            offer.total = offer.PayableTotal == null ? Infinity :
                offer.PayableTotal + (offer.Percent == null ? 0 : fee - quotedFee);
            offer.selected = active && offer.Code.toUpperCase() === applied.toUpperCase();
        }
        offers.sort((a, b) => a.total - b.total || Number(b.selected) - Number(a.selected));
        main.replaceChildren();
        others.replaceChildren();
        const best = offers[0].total;
        // Never recommend replacing a better private code or a free delivery with a zero benefit.
        const recommend = best < current;
        panel.hidden = offers.every(o => o.selected || !o.saving || !Number.isFinite(o.total));
        if (panel.hidden) return;
        for (const [index, offer] of offers.entries()) {
            if (offer.selected || !Number.isFinite(offer.total)) continue;
            const top = index === 0 && recommend;
            const button = document.createElement("button");
            button.type = "button";
            button.className = "delivery-offer";
            button.dataset.useOffer = offer.Code;
            button.disabled = !offer.saving;
            const label = document.createElement("span");
            const value = document.createElement("strong");
            const description = document.createElement("small");
            const extra = current - offer.total;
            value.textContent = top ? (active ? "Tiết kiệm thêm " : "Tiết kiệm ") + money(extra)
                : offer.saving ? "Giảm " + money(offer.saving) : offer.Percent == null ? "Đã miễn phí giao" : "Không giảm thêm";
            description.textContent = offer.Code + " · " +
                (offer.Percent == null ? "Miễn phí giao hàng" : "Giảm " + offer.Percent + "% tiền món");
            if (active && extra < 0) description.textContent += " · Tiết kiệm ít hơn mã đang dùng";
            label.append(value, description);
            const action = document.createElement("b");
            action.textContent = offer.saving ? (active ? "Đổi mã" : "Dùng mã") : "";
            button.append(label, action);
            button.addEventListener("click", () => {
                if (!token.value || document.body.dataset.accountChanged) return;
                voucher.value = offer.Code;
                voucher.dispatchEvent(new Event("input", { bubbles: true }));
                form.requestSubmit(form.querySelector("[data-preview]"));
            });
            (top ? main : others).append(button);
        }
        details.hidden = !others.childElementCount;
        details.querySelector("summary").textContent = (recommend || active ? "Mã khác" : "Ưu đãi") +
            " (" + others.childElementCount + ")";
    }
    form.addEventListener("checkout:offers", event => updateOffers(event.detail));
})();
