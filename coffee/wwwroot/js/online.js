(() => {
    const form = document.querySelector(".checkout-dialog-form");
    // Consume once, including on navigation away from checkout or after logout.
    const draftKey = "coffee.checkoutDraft";
    let draft;
    try {
        const raw = sessionStorage.getItem(draftKey);
        sessionStorage.removeItem(draftKey);
        draft = JSON.parse(raw);
    } catch { /* Checkout still works without browser storage. */ }
    if (form) {
        const preview = form.querySelector("[data-preview]");
        const route = form.querySelector("[data-route]");
        const state = form.querySelector("#checkout-state");
        let voucherDirty = false;
        const changed = () => {
            state.classList.remove("high-fee");
            state.textContent = rejected() ? "Mã không hợp lệ. Hãy sửa hoặc xóa mã giảm giá." : "Bấm Cập nhật tiền để kiểm tra mã giảm giá.";
            form.dataset.quoteDirty = "true";
            preview.textContent = "Cập nhật tiền";
            form.querySelector(".checkout-dialog-total strong").textContent = "Cần cập nhật";
            form.querySelector("[data-checkout-submit]").disabled = true;
            form.querySelector("[data-transfer-summary]")?.setAttribute("hidden", "");
        };
        const rejectedVoucher = form.elements.Voucher.dataset.invalid === "yes" ? form.elements.Voucher.value.trim() : "";
        const originalVoucher = rejectedVoucher ? "" : form.elements.Voucher.value.trim();
        const voucherError = form.querySelector("#voucher-error");
        const rejected = () => rejectedVoucher && rejectedVoucher === form.elements.Voucher.value.trim();
        voucherDirty = !!rejectedVoucher;
        if (route) {
            const fields = form.elements;
            const address = fields.Address;
            const version = fields.CheckoutToken.value;
            const names = ["RecipientName", "RecipientPhone", "Address", "Note"];
            if (fields.PointsUserName) names.push("PointsUserName");
            names.push("Voucher");
            let restoreTransfer = false;
            // A normal POST returns the current server quote. Reloading that POST can
            // replay older fields, so restore the edits made since the last response.
            const restoreDraft = form.dataset.postback !== "yes" ||
                window.performance?.getEntriesByType?.("navigation")[0]?.type === "reload";
            if (restoreDraft && version && draft?.version === version && draft.path === location.pathname &&
                draft.until > Date.now() && names.every(key => typeof draft.values?.[key] === "string")) {
                restoreTransfer = draft.method === "transfer";
                voucherDirty = originalVoucher !== draft.values.Voucher.trim();
                for (const key of names) fields[key].value = draft.values[key];
                if (voucherError) voucherError.hidden = !rejected();
                if (voucherDirty) changed();
                fields.RouteToken.value = fields.DeliveryPin.value = "";
                const book = form.querySelector("[data-address-book]");
                if (book) book.selectedIndex = 0;
            }
            fields.PaymentMethod.addEventListener("change", () => { restoreTransfer = false; });
            window.addEventListener("pagehide", () => {
                if (!version || document.body?.dataset.accountChanged) return;
                try {
                    const values = Object.fromEntries(names.map(key => [key, fields[key].value]));
                    sessionStorage.setItem(draftKey, JSON.stringify({
                        version, method: fields.PaymentMethod.value, path: location.pathname, until: Date.now() + 60000, values
                    }));
                } catch { /* Storage disabled. */ }
            });
            const distance = route.querySelector("[data-distance]");
            const output = form.querySelector(".delivery-result");
            const submit = form.querySelector("[data-checkout-submit]");
            const feeLabel = form.querySelector("[data-fee-label]");
            const total = form.querySelector(".checkout-dialog-total strong");
            const money = amount => amount.toLocaleString("vi-VN") + "đ";
            function showQuote(fee, amount) {
                const high = fee > Number(route.dataset.subtotal);
                state.classList.toggle("high-fee", high);
                state.textContent = (high ? "Phí giao cao hơn tiền món. " : "") +
                    "Giao " + money(fee) + " · Tổng " + state.dataset.count + " phần " + money(amount);
            }
            function renderQuote(fee) {
                if (voucherDirty) return changed();
                const amount = Number(route.dataset.base) + fee;
                total.textContent = money(amount);
                const transfer = form.querySelector("[data-transfer-amount]");
                if (transfer) transfer.textContent = money(amount);
                fields.PaymentMethod.options[0].textContent = amount ? "Thanh toán khi nhận hàng (COD)" : "Không cần thanh toán";
                fields.PaymentMethod.options[1].disabled = !amount || !transfer;
                if (transfer) form.querySelector("#transfer-help").textContent = amount
                    ? "Chọn chuyển khoản để xem thông tin sau khi đặt đơn." : "Đơn này không có số tiền cần chuyển.";
                if (restoreTransfer && transfer && amount) fields.PaymentMethod.value = "transfer";
                restoreTransfer = false;
                if (!amount || !transfer) fields.PaymentMethod.value = "cash";
                delete form.dataset.quoteDirty;
                fields.PaymentMethod.dispatchEvent(new Event("change"));
                showQuote(fee, amount);
                submit.disabled = false;
            }
            fields.Voucher.addEventListener("input", () => {
                voucherDirty = fields.Voucher.value.trim() !== originalVoucher;
                if (voucherError) voucherError.hidden = !rejected();
                if (voucherDirty) return changed();
                preview.textContent = "Áp dụng";
                if (fields.RouteToken.value) renderQuote(Number(fields.QuotedFee.value));
                else if (!retryScheduled) calculate();
            });
            const retryButton = form.querySelector("[data-retry-shipping]");
            retryButton.addEventListener("click", () => calculate(true));
            let pending, timer, retryScheduled = false, reconnect = false;
            window.addEventListener("online", () => {
                if (reconnect) calculate(true);
            });
            function invalidate() {
                reconnect = retryScheduled = false;
                pending?.abort();
                retryButton.hidden = true;
                state.classList.remove("high-fee");
                state.textContent = address.value.trim() ? "Đang tính phí giao…" : "Nhập địa chỉ để tính phí và đặt hàng.";
                form.dataset.quoteDirty = "true";
                form.querySelector("[data-transfer-summary]")?.setAttribute("hidden", "");
                clearTimeout(timer);
                fields.RouteToken.value = "";
                fields.QuotedFee.value = "0";
                distance.textContent = "";
                output.textContent = "";
                feeLabel.textContent = address.value.trim() ? "Đang tính…" : "—";
                total.textContent = "—";
                submit.disabled = true;
                const transfer = form.querySelector("[data-transfer-amount]");
                if (transfer) transfer.textContent = "Chờ phí giao";
            }
            function scheduleRefresh(remainingMs) {
                clearTimeout(timer);
                const delay = Math.max(0, Number(remainingMs) - 2000);
                timer = setTimeout(() => calculate(true), Math.min(delay || 1000, 600000));
            }
            async function calculate(renew = false, retry = true) {
                invalidate();
                const destination = address.value.trim();
                if (destination.length < 6) {
                    feeLabel.textContent = "—";
                    state.textContent = destination ? "Nhập địa chỉ đầy đủ để tính phí." : "Nhập địa chỉ để xem phí giao hàng.";
                    if (destination) output.textContent = "Thêm số nhà, tên đường hoặc tên địa điểm.";
                    return;
                }
                const controller = pending = new AbortController();
                let received = false;
                const timeout = setTimeout(() => controller.abort("timeout"), 15000);
                state.textContent = "Đang tính quãng đường…";
                try {
                    const body = new URLSearchParams({
                        address: destination, checkoutToken: fields.CheckoutToken.value,
                        __RequestVerificationToken: fields.__RequestVerificationToken.value
                    });
                    const response = await fetch(route.dataset.route, { method: "POST", body, signal: controller.signal });
                    if (controller.signal.aborted || address.value.trim() !== destination) return;
                    received = true;
                    if (response.status === 429) {
                        if (!retry) throw new Error("Vẫn quá lượt tính phí. Vui lòng nhập lại địa chỉ sau.");
                        const header = response.headers.get("Retry-After");
                        const seconds = Number(header) || (Date.parse(header) - Date.now()) / 1000;
                        const delay = seconds > 0 ? Math.ceil(seconds) : 60;
                        if (delay > 1800) throw new Error("Quá lượt tính phí. Vui lòng thử lại sau.");
                        retryScheduled = true;
                        timer = setTimeout(() => calculate(true, false), delay * 1000);
                        throw new Error("Sẽ tự tính lại phí sau " + (delay === 60 ? "một phút" : delay + " giây") + ".");
                    }
                    const result = await response.json();
                    if (controller.signal.aborted || address.value.trim() !== destination) return;
                    if (!response.ok || !result.token) throw new Error(result.error || "Không tìm thấy đường đi.");
                    fields.RouteToken.value = result.token;
                    fields.QuotedFee.value = result.fee;
                    fields.DeliveryPin.value = result.deliveryPin;
                    distance.textContent = "· " + (result.meters < 1000 ? result.meters + " m" : (result.meters / 1000).toLocaleString("vi-VN") + " km");
                    output.textContent = [result.location, distance.textContent.slice(2)].filter(Boolean).join(" · ");
                    feeLabel.textContent = result.fee ? money(result.fee) : "Miễn phí";
                    renderQuote(result.fee);
                    if (renew) output.textContent += " Đã tính lại phí. Kiểm tra tổng tiền trước khi xác nhận.";
                    scheduleRefresh(result.remainingMs);
                } catch (error) {
                    if (pending !== controller || address.value.trim() !== destination ||
                        (controller.signal.aborted && controller.signal.reason !== "timeout")) return;
                    reconnect = !received && error?.name === "TypeError";
                    retryButton.hidden = retryScheduled;
                    state.textContent = reconnect ? "Kiểm tra kết nối. Phí giao sẽ tự tính lại khi có mạng." : "Chưa có phí giao. Xem thông báo ở ô địa chỉ.";
                    feeLabel.textContent = "—";
                    output.textContent = reconnect ? "Không kết nối được. Khi có mạng, bấm Tính lại phí giao nếu cần." :
                        controller.signal.reason === "timeout" ? "Tính phí quá lâu. Vui lòng thử lại." :
                        error?.constructor === Error ? error.message : "Chưa tính được phí. Vui lòng thử lại.";
                } finally {
                    clearTimeout(timeout);
                }
            }
            address.addEventListener("input", () => {
                const book = form.querySelector("[data-address-book]");
                if (book) book.selectedIndex = 0;
                fields.DeliveryPin.value = "";
                invalidate();
                timer = setTimeout(calculate, 800);
            });
            form.querySelector("[data-address-book]")?.addEventListener("change", event => {
                const selected = event.target.selectedOptions[0];
                address.value = selected.value;
                fields.DeliveryPin.value = "";
                calculate();
            });
            if (!fields.RouteToken.value) calculate();
            else {
                const fee = Number(fields.QuotedFee.value);
                if (voucherDirty) changed();
                else showQuote(fee, Number(route.dataset.base) + fee);
                scheduleRefresh(route.dataset.remainingMs);
            }
        }
    }

    const alert = document.querySelector("[data-latest]");
    if (alert) {
        let audio, last, latestTimer, latestRequest;
        const bell = document.querySelector("[data-order-audio]");
        function ring() {
            if (!audio) return;
            const wave = audio.createOscillator();
            const gain = audio.createGain();
            wave.frequency.value = 880;
            gain.gain.setValueAtTime(0.12, audio.currentTime);
            gain.gain.exponentialRampToValueAtTime(0.001, audio.currentTime + 0.55);
            wave.connect(gain).connect(audio.destination);
            wave.start();
            wave.stop(audio.currentTime + 0.56);
        }
        bell?.addEventListener("click", async () => {
            if (audio) { audio.close(); audio = null; }
            else { audio = new AudioContext(); await audio.resume(); ring(); }
            bell.textContent = audio ? "Tắt chuông" : "Bật chuông";
        });
        function arrived(id) {
            if (!id || id === last) return;
            last = id;
            alert.textContent = "Đơn mới #" + id.slice(-6).toUpperCase() + " · Xem đơn";
            alert.hidden = false;
            ring();
        }
        // SignalR may replay several arrivals just after the browser reconnects.
        function refreshCounts() {
            latestRequest?.abort();
            latestRequest = null;
            clearTimeout(latestTimer);
            latestTimer = setTimeout(checkLatest, 250);
        }
        window.addEventListener("order-arrived", e => {
            arrived(e.detail);
            refreshCounts();
        });
        window.addEventListener("online", refreshCounts);
        async function checkLatest() {
            clearTimeout(latestTimer);
            latestRequest?.abort();
            const request = latestRequest = new AbortController();
            const timeout = setTimeout(() => request.abort(), 10000);
            const previous = last;
            try {
                const response = await fetch(alert.dataset.latest, {cache: "no-store", signal: request.signal});
                if (!response.ok || response.redirected || previous !== last) return;
                const {latest, pending, cancellations} = await response.json();
                if (request.signal.aborted || previous !== last) return;
                if (last !== undefined) arrived(latest);
                last = latest;
                alert.hidden = !pending && !cancellations;
                alert.textContent = pending + " đơn chờ xử lý · " + cancellations + " yêu cầu hủy · Xem đơn";
            } catch { /* Retry after reconnecting. */ }
            finally {
                clearTimeout(timeout);
                if (latestRequest === request) {
                    latestRequest = null;
                    latestTimer = setTimeout(checkLatest, 30000);
                }
            }
        }
        checkLatest();
    }

    const list = document.querySelector("[data-stages]");
    function scheduleCancellation(root) {
        for (const form of root.querySelectorAll("form[data-direct-ms]")) {
            const delay = Number(form.dataset.directMs);
            if (delay <= 0) continue;
            setTimeout(() => {
                form.elements.requestApproval.value = "true";
                form.querySelector("small").textContent = "Đã hết 5 phút. Chỉ hủy khi quán đồng ý.";
                const button = form.querySelector("button");
                button.textContent = "Yêu cầu hủy đơn";
                button.dataset.confirm = "Gửi yêu cầu hủy toàn bộ đơn đến quán?";
            }, delay);
        }
    }
    if (list) scheduleCancellation(list);
    async function watchOrders() {
        const cards = [...list.querySelectorAll("[data-live]")].filter(c => c.dataset.live);
        if (!cards.length) return;
        try {
            if (document.hidden) return;
            const url = new URL(list.dataset.stages, location.href);
            for (const card of cards) url.searchParams.append("ids", card.dataset.live);
            const response = await fetch(url, {cache: "no-store"});
            if (!response.ok || response.redirected) return;
            const stages = await response.json();
            const changed = cards.filter(c => stages[c.dataset.live] != null &&
                (stages[c.dataset.live].status !== Number(c.dataset.stage) || stages[c.dataset.live].review !== c.dataset.review ||
                 stages[c.dataset.live].reported !== (c.dataset.reported === "1") ||
                 stages[c.dataset.live].confirmed !== (c.dataset.confirmed === "1")));
            if (!changed.length) return;
            const result = await fetch(location.href, {cache: "no-store"});
            if (!result.ok || result.redirected) return;
            const page = new DOMParser().parseFromString(await result.text(), "text/html");
            for (const card of changed) {
                const next = page.getElementById(card.id);
                if (next) { card.replaceWith(next); scheduleCancellation(next); }
            }
        } catch { /* Keep previous order details while offline. */ }
        finally { setTimeout(watchOrders, 5000); }
    }
    if (list) setTimeout(watchOrders, 5000);
})();
