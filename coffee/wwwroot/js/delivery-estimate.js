(() => {
    const box = document.querySelector("[data-estimate-box]");
    if (!box) return;
    function updateAvailability() {
        box.toggleAttribute("data-estimate", document.querySelector("[data-store-hours]")?.dataset.open === "yes");
    }
    updateAvailability();
    document.addEventListener("store:changed", updateAvailability);
    const field = box.querySelector("#menu-destination");
    const title = box.querySelector("[data-estimate-title]");
    const initial = title.textContent;
    const output = box.querySelector("output");
    const choices = box.querySelector("[data-estimate-choices]");
    const keep = box.querySelector("[data-keep-estimate]");
    const reset = box.querySelector("[data-reset-estimate]");
    const retry = box.querySelector("[data-retry-estimate]");
    const key = "coffee.menuDestination";
    const scope = document.body.dataset.viewScope;
    let pending, timer, candidate, composing = false;
    function clear() {
        pending?.abort();
        clearTimeout(timer);
        candidate = null;
        title.textContent = initial;
        choices.replaceChildren();
        retry.hidden = keep.hidden = true;
        reset.hidden = !field.value;
        output.textContent = field.value.trim() ? "Nhập đủ địa chỉ để xem phí giao." : "Phí tạm tính trước khi áp dụng mã ưu đãi.";
        try { sessionStorage.removeItem(key); } catch { /* Estimate still works. */ }
    }
    function summary(fee, meters) {
        const distance = meters < 1000 ? meters + " m" : (meters / 1000).toLocaleString("vi-VN") + " km";
        return distance + " · " + (fee ? "Phí giao " + fee.toLocaleString("vi-VN") + "đ" : "Miễn phí giao hàng");
    }
    function selected(item) {
        field.value = item.label;
        title.textContent = "Đã chọn · " + summary(item.fee, item.meters);
        reset.hidden = false;
        keep.hidden = true;
        output.textContent = "Đã chọn cho lần đặt tiếp theo trong thẻ này. Phí sẽ được tính lại khi đặt đơn.";
        timer = setTimeout(clear, Math.max(0, item.until - Date.now()));
    }
    function restore() {
        let prior;
        try { prior = JSON.parse(sessionStorage.getItem(key)); } catch { /* Storage disabled. */ }
        clear();
        if (prior?.scope === scope && prior.until > Date.now() && typeof prior.label === "string" &&
            Number.isSafeInteger(prior.fee) && Number.isSafeInteger(prior.meters)) {
            try { sessionStorage.setItem(key, JSON.stringify(prior)); selected(prior); } catch { /* Ignore stale choice. */ }
        }
    }
    async function estimate(choice) {
        clear();
        const destination = field.value.trim();
        if (composing || destination.length < 6) return;
        const controller = pending = new AbortController();
        const current = () => !controller.signal.aborted && destination === field.value.trim() && !document.body.dataset.accountChanged;
        const body = new URLSearchParams({
            address: destination,
            __RequestVerificationToken: box.querySelector("[name=__RequestVerificationToken]").value
        });
        if (choice) body.set("selection", choice.id);
        output.textContent = "Đang tính phí giao…";
        try {
            const response = await fetch(box.querySelector("[data-estimate-url]").dataset.estimateUrl, {
                method:"POST", body, cache:"no-store", redirect:"error",
                signal:AbortSignal.any([controller.signal, AbortSignal.timeout(15000)])
            });
            if (!current()) return;
            if (response.status === 429) {
                output.textContent = "Quá nhiều lần tra cứu. Hãy thử lại sau một phút.";
                retry.hidden = false;
                return;
            }
            const data = await response.json();
            if (!current()) return;
            if (!response.ok || !data.id) {
                for (const item of data.choices || []) {
                    const button = document.createElement("button");
                    button.type = "button";
                    button.textContent = item.label;
                    button.addEventListener("click", () => { field.value = item.label; estimate(item); });
                    choices.append(button);
                }
                retry.hidden = !!choices.childElementCount;
                output.textContent = data.error || "Chưa tính được phí giao.";
                return;
            }
            candidate = { scope, label:destination, id:data.id, fee:data.fee, meters:data.meters, until:Date.now()+600000 };
            output.textContent = (data.location && data.location !== destination ? data.location + " · " : "") +
                summary(data.fee, data.meters) + " trước ưu đãi";
            keep.hidden = false;
            timer = setTimeout(() => { clear(); retry.hidden = false; output.textContent = "Phí tạm tính đã hết hạn."; },600000);
        } catch {
            if (current()) {
                output.textContent = "Chưa kết nối được. Hãy thử lại hoặc nhập địa chỉ khi đặt hàng.";
                retry.hidden = false;
            }
        }
    }
    function edited(event) {
        clear();
        if (!composing && !event?.isComposing && field.value.trim().length >= 6)
            timer = setTimeout(estimate,800);
    }
    field.addEventListener("input",edited);
    field.addEventListener("compositionstart", () => { composing = true; clear(); });
    field.addEventListener("compositionend", () => { composing = false; edited(); });
    field.addEventListener("keydown", e => {
        if (e.key === "Enter" && !composing && !e.isComposing) { e.preventDefault(); estimate(); }
    });
    reset.addEventListener("click", () => { field.value = ""; clear(); field.focus(); });
    retry.addEventListener("click", () => estimate());
    keep.addEventListener("click", () => {
        if (!candidate || candidate.label !== field.value.trim() || candidate.until <= Date.now()) return;
        try {
            sessionStorage.setItem(key, JSON.stringify(candidate));
            clearTimeout(timer);
            selected(candidate);
            box.open = false;
            box.querySelector("summary").focus();
        } catch { output.textContent = "Trình duyệt chặn lưu tạm. Vui lòng nhập lại khi đặt đơn."; }
    });
    restore();
    box.hidden = false;
    window.addEventListener("pageshow", e => { if (e.persisted) { field.value = ""; restore(); } });
    window.addEventListener("pagehide", () => { pending?.abort(); clearTimeout(timer); });
})();
