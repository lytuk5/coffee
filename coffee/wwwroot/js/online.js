(() => {
    const form = document.querySelector(".checkout-dialog-form");
    if (form) {
        const preview = form.querySelector("[data-preview]");
        const route = form.querySelector("[data-route]");
        let voucherDirty = false;
        const changed = () => {
            preview.textContent = "Cập nhật tiền";
            form.querySelector(".checkout-dialog-total strong").textContent = "Cần cập nhật";
            form.querySelector("[data-checkout-submit]").disabled = true;
            form.querySelector("[data-transfer-summary]")?.setAttribute("hidden", "");
        };
        form.elements.Voucher.addEventListener("input", () => { voucherDirty = true; changed(); });
        if (route) {
            const fields = form.elements;
            const address = fields.Address;
            const button = route.querySelector("[data-route-button]");
            const output = route.querySelector("output");
            const submit = form.querySelector("[data-checkout-submit]");
            const feeLabel = form.querySelector("[data-fee-label]");
            const total = form.querySelector(".checkout-dialog-total strong");
            const money = amount => amount.toLocaleString("vi-VN") + "đ";
            let pending, timer;
            function invalidate() {
                pending?.abort();
                clearTimeout(timer);
                fields.RouteToken.value = "";
                fields.QuotedFee.value = "0";
                output.textContent = "Nhập địa chỉ và ghim điểm giao để tính phí.";
                feeLabel.textContent = "Chưa tính phí giao";
                total.textContent = "Chờ phí giao";
                submit.disabled = true;
                const transfer = form.querySelector("[data-transfer-amount]");
                if (transfer) transfer.textContent = "Chờ phí giao";
            }
            function scheduleRefresh(remainingMs) {
                clearTimeout(timer);
                const delay = Math.max(0, Number(remainingMs) - 2000);
                timer = setTimeout(() => calculate(true), Math.min(delay || 1000, 600000));
            }
            async function calculate(renew = false) {
                invalidate();
                const destination = address.value.trim();
                if (destination.length < 6 || !fields.DeliveryPin.value) return;
                const controller = pending = new AbortController();
                output.textContent = "Đang tính quãng đường…";
                try {
                    const body = new URLSearchParams({
                        address: destination, deliveryPin: fields.DeliveryPin.value, checkoutToken: fields.CheckoutToken.value,
                        __RequestVerificationToken: fields.__RequestVerificationToken.value
                    });
                    const response = await fetch(route.dataset.route, { method: "POST", body, signal: controller.signal });
                    if (response.status === 429) throw new Error("Vui lòng chờ một phút trước khi thử lại.");
                    const result = await response.json();
                    if (controller.signal.aborted || address.value.trim() !== destination) return;
                    if (!response.ok || !result.token) throw new Error(result.error || "Không tìm thấy đường đi.");
                    fields.RouteToken.value = result.token;
                    fields.QuotedFee.value = result.fee;
                    const amount = Number(route.dataset.base) + result.fee;
                    output.textContent = (result.meters / 1000).toLocaleString("vi-VN") + " km · " +
                        (result.fee ? money(result.fee) : "Miễn phí giao hàng");
                    feeLabel.textContent = "Phí giao " + money(result.fee);
                    if (!voucherDirty) {
                        total.textContent = money(amount);
                        const transfer = form.querySelector("[data-transfer-amount]");
                        if (transfer) transfer.textContent = money(amount);
                        fields.PaymentMethod.options[0].textContent = amount ? "Thanh toán khi nhận hàng (COD)" : "Không cần thanh toán";
                        fields.PaymentMethod.options[1].disabled = !amount || !transfer;
                        if (transfer) form.querySelector("#transfer-help").textContent = amount
                            ? "Chọn chuyển khoản để xem thông tin sau khi đặt đơn." : "Đơn này không có số tiền cần chuyển.";
                        if (!amount) fields.PaymentMethod.value = "cash";
                        fields.PaymentMethod.dispatchEvent(new Event("change"));
                        submit.disabled = false;
                    } else changed();
                    if (renew) output.textContent += " · Đã tính lại phí. Kiểm tra tổng tiền trước khi xác nhận.";
                    scheduleRefresh(result.remainingMs);
                } catch (error) {
                    if (!controller.signal.aborted)
                        output.textContent = error.constructor === Error ? error.message : "Chưa tính được phí. Vui lòng thử lại.";
                }
            }
            button.addEventListener("click", e => { e.preventDefault(); calculate(); });
            fields.DeliveryPin.addEventListener("change", () => calculate());
            address.addEventListener("input", () => {
                const book = form.querySelector("[data-address-book]");
                if (book) book.selectedIndex = 0;
                fields.DeliveryPin.value = "";
                fields.DeliveryPin.dispatchEvent(new Event("restore-pin"));
                invalidate();
                output.textContent = "Địa chỉ đã thay đổi. Vui lòng ghim lại điểm giao.";
            });
            form.querySelector("[data-address-book]")?.addEventListener("change", () => queueMicrotask(calculate));
            if (!fields.RouteToken.value) calculate();
            else scheduleRefresh(route.dataset.remainingMs);
        }
        form.querySelector("[data-address-book]")?.addEventListener("change", event => {
            const selected = event.target.selectedOptions[0];
            form.elements.Address.value = selected.value;
            if (route) {
                form.elements.DeliveryPin.value = selected.dataset.pin || "";
                form.elements.DeliveryPin.dispatchEvent(new Event("restore-pin"));
            }
        });
    }

    const alert = document.querySelector("[data-latest]");
    if (alert) {
        let audio, last;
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
        window.addEventListener("order-arrived", e => arrived(e.detail));
        async function checkLatest() {
            const previous = last;
            try {
                const response = await fetch(alert.dataset.latest, {cache: "no-store"});
                if (!response.ok || response.redirected || previous !== last) return;
                const id = await response.json();
                if (last === undefined) last = id;
                else arrived(id);
            } catch { /* Retry after reconnecting. */ }
            finally { setTimeout(checkLatest, 30000); }
        }
        checkLatest();
    }

    const list = document.querySelector("[data-stages]");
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
                stages[c.dataset.live] !== Number(c.dataset.stage));
            if (!changed.length) return;
            const result = await fetch(location.href, {cache: "no-store"});
            if (!result.ok || result.redirected) return;
            const page = new DOMParser().parseFromString(await result.text(), "text/html");
            for (const card of changed) {
                const next = page.getElementById(card.id);
                if (next) card.replaceWith(next);
            }
        } catch { /* Keep previous order details while offline. */ }
        finally { setTimeout(watchOrders, 5000); }
    }
    if (list) setTimeout(watchOrders, 5000);
})();
