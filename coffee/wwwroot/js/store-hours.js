(() => {
    "use strict";
    const status = () => document.querySelector("[data-store-hours]");
    const each = (selector, fn) => document.querySelectorAll(selector).forEach(fn);
    function update(panel, {open, title, detail}) {
        const changed = (panel.dataset.open === "yes") !== open;
        if (!changed && panel.querySelector("strong").textContent === title &&
            panel.querySelector("span").textContent === detail) return;
        panel.dataset.open = open ? "yes" : "no";
        panel.querySelector("strong").textContent = title;
        panel.querySelector("span").textContent = detail;
        panel.querySelector("[data-retained]").hidden = open || !document.querySelector(".cart-item-row");
        each("[data-store-cta]", el => el.textContent = open ? "Đặt món ngay" : "Xem thực đơn");
        each("[data-store-add]", el => el.textContent = open ? "+ Thêm món" : "Xem thực đơn");
        each("[data-store-hide]", el => el.hidden = !open);
        each("[data-store-message]", el => {
            el.hidden = open;
            el.textContent = title;
        });
        each("[data-store-reorder]", button => {
            button.disabled = !open;
            button.textContent = open ? "↻ Đặt lại đơn này" : title;
        });
        each("[data-cart-checkout]", button => {
            const blocked = !open || button.dataset.invalidCart === "yes";
            button.dataset.blocked = blocked ? "yes" : "no";
            button.disabled = blocked || !!button.closest(".view-cart").querySelector("input:invalid");
            button.textContent = open ? "Tiếp tục đặt hàng" : title;
        });
        document.dispatchEvent(new Event("store:changed"));
        if (!open) {
            each("[data-open-item], .dish-buttons button, #modal-confirm", el => el.disabled = true);
        } else if (changed) {
            // Recheck stock and quantities before enabling the purchase buttons.
            document.dispatchEvent(new Event("store:opened"));
        }
    }

    let timer, pending;
    async function refresh() {
        clearTimeout(timer);
        pending?.abort();
        const panel = status();
        if (document.hidden || !panel) return;
        const request = pending = new AbortController();
        const timeout = setTimeout(() => request.abort(), 8000);
        let delay = 10000;
        try {
            const result = await fetch(panel.dataset.storeHours, {cache:"no-store", signal:request.signal});
            if (!result.ok || result.redirected) return;
            const state = await result.json();
            // AJAX cart edits replace the panel with a fresh server response.
            if (!request.signal.aborted && panel === status() && typeof state.open === "boolean") {
                update(panel, state);
                delay = state.refreshMs;
            }
        } catch { /* The server still checks availability for every purchase. */ }
        finally {
            clearTimeout(timeout);
            if (pending === request && !document.hidden) timer = setTimeout(refresh, delay);
        }
    }
    document.addEventListener("visibilitychange", refresh);
    window.addEventListener("online", refresh);
    window.addEventListener("pageshow", event => { if (event.persisted) refresh(); });
    const panel = status();
    if (panel) timer = setTimeout(refresh, Number(panel.dataset.refresh));
})();
