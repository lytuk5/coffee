// Cart mutations in the current tab and cross-tab sync both raise cart:summary.
(() => {
    "use strict";
    const catalog = document.querySelector("[data-portions-url]");
    const rows = new Map(Array.from(catalog.querySelectorAll('[data-portions-id]:not([data-portions-id=""])'),
        row => [row.dataset.portionsId, row]));
    if (!rows.size) return;

    const modal = document.querySelector("#item-modal");
    function update(row, item) {
        const closed = document.querySelector("[data-store-hours]")?.dataset.open === "no";
        row.dataset.maximum = String(item.maximum);
        const hint = row.querySelector("[data-portions-hint]");
        hint.textContent = item.hint;
        hint.hidden = !item.hint;
        row.querySelector("[data-check-portions]").hidden = item.maximum > 0 || !item.selected;
        for (const button of row.querySelectorAll("[data-open-item], [name=buyNow]"))
            button.disabled = closed || !item.maximum;

        const isCurrent = modal?.open && modal.querySelector("[name=itemId]").value === item.id;
        if (isCurrent) {
            const caption = modal.querySelector("#modal-portions");
            caption.textContent = item.hint;
            caption.hidden = !item.hint;
            modal.querySelector("#modal-confirm").disabled = closed || !item.maximum;
        }
        const input = (isCurrent ? modal : row).querySelector("[name=quantity]");
        if (input && input.max !== String(item.maximum)) {
            input.max = String(item.maximum);
            input.disabled = !item.maximum;
            // Keep the customer's quantity and recipe, even if a second tab changed the limit.
            input.dispatchEvent(new Event("input", {bubbles:true}));
        }
    }

    const url = new URL(catalog.dataset.portionsUrl, location.href);
    for (const id of rows.keys()) url.searchParams.append("ids", id);
    let pending;
    async function refresh() {
        pending?.abort();
        const request = pending = new AbortController();
        try {
            const response = await fetch(url, {cache:"no-store", signal:request.signal});
            if (!response.ok || response.redirected) return;
            const result = await response.json();
            if (request.signal.aborted || result.scope !== document.body.dataset.viewScope) return;
            const current = new Map(result.items.map(item => [item.id,item]));
            for (const [id,row] of rows)
                update(row, current.get(id) || {id, maximum:0, hint:"Món đã ngừng bán"});
        } catch { /* Retain the last known limits. Cart.Add always enforces stock on the server. */ }
    }
    document.addEventListener("cart:summary", refresh);
    document.addEventListener("store:opened", refresh);
    window.addEventListener("pageshow", event => { if (event.persisted) refresh(); });
    document.addEventListener("visibilitychange", () => { if (!document.hidden) refresh(); });
})();
