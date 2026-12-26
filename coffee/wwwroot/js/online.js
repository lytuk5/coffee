(() => {
    if (document.body?.dataset.accountChanged) return;
    const form = document.querySelector(".checkout-dialog-form");
    // Only the signed-in address book can carry a checkout draft through a save.
    const draftKey = "coffee.checkoutDraft";
    let draft;
    try {
        const raw = sessionStorage.getItem(draftKey);
        draft = JSON.parse(raw);
        const scope = document.body?.dataset?.viewScope;
        const inBook = document.querySelector("[data-checkout-addresses]") && scope && scope !== "guest";
        if (!inBook || !draft?.viaBook || draft.scope !== scope || draft.until <= Date.now()) {
            sessionStorage.removeItem(draftKey);
        }
        if (draft?.scope !== scope) draft = null;
    } catch { /* Checkout still works without browser storage. */ }
    if (form) {
        const preview = form.querySelector("[data-preview]");
        const route = form.querySelector("[data-route]");
        const state = form.querySelector("#checkout-state");
        function setStatus(message, compact = false) {
            state.toggleAttribute("data-compact", compact);
            state.textContent = message;
        }
        let voucherDirty = false;
        const points = form.elements.SkipLoyalty;
        let savedChoice = points?.value;
        const pointsChanged = () => points?.value !== savedChoice;
        const changed = () => {
            setStatus(rejected() ? "Mã không hợp lệ. Hãy sửa hoặc xóa mã giảm giá." : pointsChanged() ? "Bấm Áp dụng để xác nhận lựa chọn dùng điểm." : "Bấm Áp dụng để kiểm tra mã giảm giá.");
            form.querySelector("[data-checkout-submit]").textContent = "Đặt đơn";
            form.dataset.quoteDirty = "true";
            form.querySelector(".checkout-dialog-total strong").textContent = "Cần cập nhật";
            form.querySelector("[data-checkout-submit]").disabled = true;
            form.querySelector("[data-transfer-summary]")?.setAttribute("hidden", "");
        };
        let rejectedVoucher = form.elements.Voucher.dataset.invalid === "yes" ? form.elements.Voucher.value.trim() : "";
        let originalVoucher = rejectedVoucher ? "" : form.elements.Voucher.value.trim();
        const voucherError = form.querySelector("#voucher-error");
        const rejected = () => rejectedVoucher && rejectedVoucher === form.elements.Voucher.value.trim();
        voucherDirty = !!rejectedVoucher;
        if (route) {
            const fields = form.elements;
            const checkout = new AbortController();
            const { signal: ended } = checkout;
            let shopTimer;
            const address = fields.Address;
            const addressBook = form.querySelector("[data-address-book]");
            let version = fields.CheckoutToken.value;
            const names = ["RecipientName", "RecipientPhone", "Address", "Note"];
            if (fields.PointsUserName) names.push("PointsUserName");
            names.push("Voucher");
            let toBook = false;
            const defaultAddress = form.dataset.defaultAddress || "";
            form.querySelector("[data-manage-addresses]")?.addEventListener("click", e => {
                toBook = !e.ctrlKey && !e.metaKey && !e.shiftKey && !e.altKey;
            });
            let restoreTransfer = false;
            let pendingReview;
            // A normal POST returns the current server quote. Reloading that POST can
            // replay older fields, so restore the edits made since the last response.
            const restoreDraft = form.dataset.postback !== "yes" ||
                window.performance?.getEntriesByType?.("navigation")[0]?.type === "reload";
            if (restoreDraft && version && draft?.version === version && draft.path === location.pathname &&
                draft.until > Date.now() && names.every(key => typeof draft.values?.[key] === "string")) {
                restoreTransfer = draft.method === "transfer";
                // Only restore a review from the same short-lived, version-matched checkout draft.
                if (typeof draft.review?.count === "string" && /^\d{1,5}$/.test(draft.review.count) &&
                    (draft.review.amount === null || (Number.isSafeInteger(draft.review.amount) && draft.review.amount >= 0)))
                    pendingReview = draft.review;
                if (points && typeof draft.keepPoints === "boolean") {
                    points.value = String(draft.keepPoints);
                    const toggle = form.querySelector("[data-use-points]");
                    if (toggle && !toggle.disabled) toggle.checked = !draft.keepPoints;
                }
                voucherDirty = pointsChanged() || originalVoucher !== draft.values.Voucher.trim();
                const changedDefault = draft.viaBook && draft.previousDefault !== defaultAddress;
                for (const key of names) {
                    if (key !== "Address" || !changedDefault) fields[key].value = draft.values[key];
                }
                if (voucherError) voucherError.hidden = !rejected();
                if (voucherDirty) changed();
                fields.RouteToken.value = fields.DeliveryPin.value = "";
                if (addressBook && !changedDefault) addressBook.selectedIndex = 0;
            }
            fields.PaymentMethod.addEventListener("change", () => { restoreTransfer = false; });
            window.addEventListener("pagehide", () => {
                resetPin();
                if (!version || document.body?.dataset.accountChanged) return;
                try {
                    const values = Object.fromEntries(names.map(key => [key, fields[key].value]));
                    sessionStorage.setItem(draftKey, JSON.stringify({
                        version, method: fields.PaymentMethod.value, path: location.pathname, values, keepPoints: points?.value === "true",
                        scope: document.body?.dataset?.viewScope, viaBook: toBook, previousDefault: defaultAddress,
                        until: Date.now() + (toBook ? 300000 : 60000),
                        review: needsReview() ? { count: reviewCount, amount: reviewAmount } : undefined
                    }));
                } catch { /* Storage disabled. */ }
            });
            let distance = route.querySelector("[data-distance]");
            const output = form.querySelector(".delivery-result");
            const addressHelp = form.querySelector("#address-help");
            const submit = form.querySelector("[data-checkout-submit]");
            const notice = form.querySelector("[data-availability]");
            let closed = Boolean(notice?.dataset?.availability && !notice.hidden);
            let checking = false;
            let checkingPreview = false;
            let queuedPreview = null;
            const pricingInputs = ["Address", "Voucher", "PointsUserName", "SkipLoyalty"];
            const previewKey = () => JSON.stringify(pricingInputs.map(key => fields[key]?.value));
            let composingAddress = false;
            let locating, candidate;
            let refreshDeferred = false;
            const review = form.querySelector("[data-review-cart]");
            const showBill = form.querySelector("[data-show-bill]");
            const needsReview = () => review?.hidden === false;
            const acceptCart = review?.querySelector("[data-accept-cart]");
            function updateReviewButton() {
                if (!needsReview()) return;
                acceptCart.disabled = closed || composingAddress || voucherDirty || !fields.RouteToken.value;
                if (voucherDirty) {
                    acceptCart.textContent = rejected() ? "Sửa hoặc xóa mã giảm giá" : "Cập nhật mã giảm giá trước khi kiểm tra";
                } else {
                    acceptCart.textContent = acceptCart.disabled
                        ? "Đang chờ phí giao hàng" : "Tôi đã kiểm tra giỏ hàng";
                }
            }
            // Keep the last complete quote across shop closure, network retries and invalidation.
            let quotedAmount = fields.RouteToken.value && !voucherDirty
                ? Number(route.dataset.base) + Number(fields.QuotedFee.value) : null;
            let quotedAddress = quotedAmount === null ? null : address.value.trim();
            let reviewAmount = null;
            let reviewCount = null;
            function requireReview(before) {
                reviewCount ??= before;
                reviewAmount ??= quotedAmount;
                review.hidden = false;
                updateReviewButton();
                showBill.hidden = false;
                submit.hidden = true;
                submit.disabled = true;
                const message = review.querySelector("[data-review-message]");
                const changes = [];
                if (reviewCount !== state.dataset.count)
                    changes.push("Số lượng đã đổi từ " + reviewCount + " thành " + state.dataset.count + " phần.");
                if (reviewAmount !== null && fields.RouteToken.value && !voucherDirty) {
                    const current = Number(route.dataset.base) + Number(fields.QuotedFee.value);
                    if (reviewAmount !== current)
                        changes.push("Tổng thanh toán đã đổi từ " + money(reviewAmount) + " thành " + money(current) + ".");
                }
                message.textContent = (changes.join(" ") || "Món hoặc ưu đãi đã thay đổi.") +
                    " Kiểm tra lại hóa đơn bên trên trước khi đặt.";
            }
            if (pendingReview && review) {
                reviewAmount = pendingReview.amount;
                requireReview(pendingReview.count);
            }
            function inspectBill() {
                const details = route.querySelector("details");
                details.open = true;
                details.querySelector("summary").focus({ preventScroll: true });
                details.scrollIntoView({ block: "center" });
            }
            showBill?.addEventListener("click", inspectBill);
            function updateOrderButton() {
                submit.disabled = !!locating || closed || composingAddress || voucherDirty || !fields.RouteToken.value || needsReview();
                if (needsReview()) setStatus("Hóa đơn đã đổi. Kiểm tra lại trước khi đặt.");
            }
            acceptCart?.addEventListener("click", () => {
                if (!needsReview() || closed || composingAddress || voucherDirty || !fields.RouteToken.value) return;
                review.hidden = true;
                reviewAmount = reviewCount = null;
                showBill.hidden = true;
                submit.hidden = false;
                renderQuote(Number(fields.QuotedFee.value));
                if (!submit.disabled) submit.focus();
                else address.focus();
            });
            form.addEventListener?.("submit", event => {
                if (locating && event.submitter !== preview) {
                    event.preventDefault();
                    locate.focus();
                    return;
                }
                if (composingAddress || needsReview() || ((pointsChanged() || checkingPreview) && event.submitter === preview)) {
                    event.preventDefault();
                    if (composingAddress) return;
                    if (event.submitter === preview) {
                        // Keep the original cart comparison while applying a voucher.
                        if (checkingPreview) {
                            queuedPreview = previewKey();
                        } else if (!closed) {
                            refreshPreview(true);
                        }
                    } else {
                        inspectBill();
                    }
                }
            });
            // Coalesce clicks while waiting. Only replay inputs explicitly applied by the shopper.
            async function refreshPreview(applyingVoucher = false) {
                if (ended.aborted) return;
                checkingPreview = true;
                try {
                    do {
                        queuedPreview = null;
                        const stale = await requestQuote(applyingVoucher);
                        if (!stale || composingAddress || queuedPreview !== previewKey()) break;
                        applyingVoucher = true;
                    } while (!document.body?.dataset.accountChanged);
                } finally {
                    queuedPreview = null;
                    checkingPreview = false;
                }
            }
            const closedMessage = notice?.textContent;
            async function requestQuote(applyingVoucher) {
                if (!closed && (!applyingVoucher || !fields.RouteToken.value)) invalidate();
                closed = true;
                submit.disabled = true;
                notice.hidden = false;
                notice.textContent = applyingVoucher ? "Đang cập nhật ưu đãi và tổng tiền…" : "Quán đang nhận đơn. Đang cập nhật giá và phí giao…";
                if (composingAddress) {
                    refreshDeferred = true;
                    notice.textContent = "Nhập xong địa chỉ để cập nhật hóa đơn.";
                    return;
                }
                refreshDeferred = false;
                const data = new FormData(form);
                // Preview only needs pricing inputs. Contact details and notes stay in the form.
                for (const name of ["RecipientName", "RecipientPhone", "Note"]) data.delete(name);
                data.set("preview", "true");
                try {
                    const response = await fetch(form.action, {
                        method: "POST", body: data, cache: "no-store", headers: { "X-Checkout-Refresh": "1" },
                        signal: AbortSignal.any([ended, AbortSignal.timeout(15000)])
                    });
                    if (!response.ok) throw new Error();
                    const doc = new DOMParser().parseFromString(await response.text(), "text/html");
                    if (ended.aborted) return;
                    const next = doc.querySelector(".checkout-dialog-form");
                    const nextNotice = next?.querySelector("[data-availability]");
                    if (!nextNotice || document.body?.dataset.accountChanged) {
                        notice.textContent = "Giỏ hoặc phiên đăng nhập đã thay đổi. Vui lòng về giỏ hàng để kiểm tra.";
                        return;
                    }
                    if (!nextNotice.hidden) {
                        notice.textContent = closedMessage;
                        return;
                    }
                    if (composingAddress || pricingInputs.some(key =>
                        fields[key] && fields[key].value !== data.get(key))) {
                        notice.textContent = "Thông tin đã thay đổi. Đang chờ tính lại…";
                        return true;
                    }
                    // Preserve inputs, focus, and handlers. Only copy server-rendered quote fields.
                    for (const key of ["CheckoutToken", "QuotedLoyaltyPercent", "QuotedLoyaltyCost", "SkipLoyalty", "QuotedFee",
                        "QuotedVoucher", "RouteToken", "DeliveryPin"]) {
                        fields[key].value = next.elements[key].value;
                    }
                    // A background request must not silently accept another tab's cart.
                    const cartChanged = version !== fields.CheckoutToken.value;
                    if (cartChanged) resetPin();
                    version = fields.CheckoutToken.value;
                    const dialog = form.closest("dialog");
                    for (const selector of ["#checkout-dialog-title", ".checkout-items", ".delivery-rate:not(#address-help)"]) {
                        const current = dialog.querySelector(selector), fresh = doc.querySelector("#checkout-dialog " + selector);
                        if (current && fresh) current.replaceChildren(...fresh.childNodes);
                    }
                    savedChoice = points.value;
                    form.querySelector("[data-loyalty-panel]").replaceChildren(...next.querySelector("[data-loyalty-panel]").childNodes);
                    const bill = next.querySelector("[data-route]");
                    route.replaceChildren(...bill.childNodes);
                    Object.assign(route.dataset, bill.dataset);
                    distance = route.querySelector("[data-distance]");
                    feeLabel = route.querySelector("[data-fee-label]");
                    total = route.querySelector(".checkout-dialog-total strong");
                    const priorCount = state.dataset.count;
                    state.dataset.count = next.querySelector("#checkout-state").dataset.count;
                    const validation = dialog.querySelector(".admin-validation");
                    const nextValidation = doc.querySelector("#checkout-dialog .admin-validation");
                    if (validation && nextValidation) validation.replaceWith(nextValidation);
                    for (const selector of ["#voucher-error", ".delivery-result"]) {
                        const current = form.querySelector(selector), fresh = next.querySelector(selector);
                        if (current && fresh) {
                            current.replaceChildren(...fresh.childNodes);
                            current.className = fresh.className;
                            current.hidden = fresh.hidden;
                        }
                    }
                    fields.Voucher.dataset.invalid = next.elements.Voucher.dataset.invalid;
                    rejectedVoucher = fields.Voucher.dataset.invalid === "yes" ? fields.Voucher.value.trim() : "";
                    originalVoucher = rejectedVoucher ? "" : fields.Voucher.value.trim();
                    voucherDirty = !!rejectedVoucher;
                    showDiscount();
                    addressHelp.hidden = !!fields.RouteToken.value;
                    const nextAmount = Number(route.dataset.base) + Number(fields.QuotedFee.value);
                    const amountChanged = quotedAmount !== null && fields.RouteToken.value &&
                        !voucherDirty && nextAmount !== quotedAmount;
                    if (cartChanged || (amountChanged && !applyingVoucher) || needsReview()) requireReview(priorCount);
                    closed = false;
                    updateReviewButton();
                    notice.dataset.revision = nextNotice.dataset.revision;
                    notice.textContent = closedMessage;
                    notice.hidden = true;
                    if (!fields.RouteToken.value) calculate(!applyingVoucher);
                    else {
                        showDiscount();
                        renderQuote(Number(fields.QuotedFee.value));
                        scheduleRefresh(route.dataset.remainingMs);
                    }
                } catch {
                    notice.textContent = "Chưa cập nhật được tổng tiền. Giữ trang này mở để tự thử lại.";
                }
            }
            async function checkShop() {
                if (ended.aborted || !notice || checking || checkingPreview || document.hidden || form.hasAttribute("aria-busy")) return;
                checking = true;
                try {
                    const response = await fetch(notice.dataset.availability, {
                        cache: "no-store", signal: AbortSignal.any([ended, AbortSignal.timeout(5000)])
                    });
                    if (!response.ok) return;
                    const shop = await response.json();
                    if (ended.aborted) return;
                    if (shop.scope !== document.body.dataset.viewScope && document.body.dataset.viewScope) {
                        invalidate();
                        closed = true;
                        notice.hidden = false;
                        notice.textContent = "Phiên đã thay đổi. Vui lòng về giỏ hàng để kiểm tra.";
                        return;
                    }
                    if (shop.open === false) {
                        if (!closed) invalidate();
                        closed = true;
                        notice.hidden = false;
                        submit.disabled = true;
                        notice.textContent = closedMessage;
                        setStatus("Đang chờ quán mở lại.");
                    } else if (!checkingPreview && shop.open === true && (closed || shop.revision !== notice.dataset.revision)) {
                        await refreshPreview();
                    }
                } catch { /* Retry on the next tick. The order transaction also checks availability. */ }
                finally { checking = false; }
            }
            if (notice?.dataset?.availability) {
                shopTimer = setInterval(checkShop, 5000);
                document.addEventListener("visibilitychange", checkShop, { signal: ended });
                window.addEventListener("online", checkShop, { signal: ended });
                window.addEventListener("pageshow", checkShop, { signal: ended });
            }
            let feeLabel = form.querySelector("[data-fee-label]");
            let total = form.querySelector(".checkout-dialog-total strong");
            const money = amount => amount.toLocaleString("vi-VN") + "đ";
            function showQuote(fee, amount) {
                setStatus("Giao " + money(fee) + " · Tổng " + state.dataset.count + " phần " + money(amount), true);
            }
            function renderQuote(fee) {
                updateReviewButton();
                if (voucherDirty) return changed();
                const amount = Number(route.dataset.base) + fee;
                quotedAddress = address.value.trim();
                quotedAmount = amount;
                if (needsReview()) requireReview(state.dataset.count);
                total.parentElement.firstChild.textContent = "Tổng thanh toán ";
                total.textContent = money(amount);
                const transfer = form.querySelector("[data-transfer-amount]");
                if (transfer) transfer.textContent = money(amount);
                fields.PaymentMethod.options[0].textContent = amount ? "Trả khi nhận hàng (COD)" : "Không cần thanh toán";
                fields.PaymentMethod.options[1].disabled = !amount || !transfer;
                if (restoreTransfer && transfer && amount) fields.PaymentMethod.value = "transfer";
                restoreTransfer = false;
                if (!amount || !transfer) fields.PaymentMethod.value = "cash";
                delete form.dataset.quoteDirty;
                fields.PaymentMethod.dispatchEvent(new Event("change"));
                showQuote(fee, amount);
                updateOrderButton();
            }
            const applied = form.querySelector(".voucher-applied");
            function showDiscount() {
                if (typeof CustomEvent === "function")
                    form.dispatchEvent(new CustomEvent("checkout:offers", {
                        detail: { applied: originalVoucher, dirty: voucherDirty }
                    }));
                const amount = Number(fields.QuotedVoucher?.value);
                if (!applied) return;
                const line = route.querySelector("[data-voucher-line]");
                if (line) line.hidden = voucherDirty;
                const free = route.dataset.freeship === "yes";
                if (free && fields.RouteToken.value) {
                    feeLabel.textContent = voucherDirty ? "Cần cập nhật" : "Freeship · 0đ";
                    output.hidden = voucherDirty;
                } else output.hidden = false;
                applied.hidden = voucherDirty || !originalVoucher;
                const benefit = free ? "Freeship · Miễn phí giao hàng"
                    : amount > 0 ? "−" + money(amount) : "Mã hợp lệ, không giảm thêm";
                applied.querySelector("span").textContent = applied.hidden ? ""
                    : "Đã áp dụng " + originalVoucher + " · " + benefit;
            }
            form.querySelector("[data-clear-voucher]")?.addEventListener("click", () => {
                fields.Voucher.value = "";
                fields.Voucher.dispatchEvent(new Event("input", { bubbles: true }));
                fields.Voucher.focus();
                form.requestSubmit(preview);
            });
            showDiscount();
            form.addEventListener?.("change", event => {
                if (!event.target.matches("[data-use-points]")) return;
                points.value = String(!event.target.checked);
                voucherDirty = true;
                changed();
                showDiscount();
                form.requestSubmit(preview);
            });
            fields.Voucher.addEventListener("input", () => {
                voucherDirty = pointsChanged() || fields.Voucher.value.trim() !== originalVoucher;
                showDiscount();
                if (needsReview()) requireReview(state.dataset.count);
                if (voucherError) voucherError.hidden = !rejected();
                if (voucherDirty) return changed();
                if (fields.RouteToken.value) renderQuote(Number(fields.QuotedFee.value));
                else if (!retryScheduled) calculate();
            });
            const retryButton = form.querySelector("[data-retry-shipping]");
            const choices = form.querySelector(".delivery-choices");
            let selection;
            const locate = form.querySelector("[data-locate]");
            const pinStatus = form.querySelector("#pin-status");
            const usePin = form.querySelector("[data-use-pin]");
            function resetPin(message = "") {
                if (!locate) return;
                const wasLocating = !!locating;
                locating?.abort();
                locating = candidate = null;
                pinStatus.textContent = message;
                usePin.hidden = true;
                usePin.textContent = "";
                locate.querySelector("span").textContent = "Dùng vị trí hiện tại";
                if (wasLocating) updateOrderButton();
            }
            function chooseAddress(item) {
                resetPin();
                selection = item;
                address.value = item.label;
                fields.DeliveryPin.value = "";
                if (addressBook) addressBook.selectedIndex = 0;
                form.querySelector("[data-move-area]").hidden = true;
                calculate();
            }
            usePin?.addEventListener("click", () => {
                if (candidate) chooseAddress(candidate);
            });
            locate?.addEventListener("click", () => {
                if (locating) return resetPin();
                if (!window.isSecureContext || !navigator.geolocation)
                    return resetPin("Không thể định vị. Dùng HTTPS hoặc nhập địa chỉ thủ công.");
                const controller = locating = new AbortController();
                updateOrderButton();
                const { signal } = controller;
                const previous = address.value;
                const token = fields.CheckoutToken.value;
                const stale = () => {
                    if (signal.aborted) return true;
                    if (previous === address.value && token === fields.CheckoutToken.value) return false;
                    resetPin();
                    return true;
                };
                locate.querySelector("span").textContent = "Hủy định vị";
                pinStatus.textContent = "Đang lấy vị trí hiện tại…";
                navigator.geolocation.getCurrentPosition(async ({ coords }) => {
                    if (stale()) return;
                    if (coords.accuracy > 100)
                        return resetPin("Vị trí chưa chính xác. Thử lại hoặc nhập địa chỉ.");
                    pinStatus.textContent = "Đang tìm địa chỉ gần ghim…";
                    try {
                        const body = new URLSearchParams({
                            nearPin: coords.longitude.toFixed(6) + "," + coords.latitude.toFixed(6),
                            checkoutToken: token, __RequestVerificationToken: fields.__RequestVerificationToken.value
                        });
                        const response = await fetch(route.dataset.route, {
                            method: "POST", body, signal: AbortSignal.any([signal, AbortSignal.timeout(12000)])
                        });
                        if (stale()) return;
                        if (response.status === 429) return resetPin("Quá nhiều yêu cầu. Thử lại sau ít phút.");
                        const result = await response.json();
                        if (stale()) return;
                        if (!response.ok || !result.choices?.length)
                            return resetPin(result.error || "Không tìm thấy địa chỉ. Vui lòng nhập tay.");
                        candidate = result.choices[0];
                        pinStatus.textContent = "Kiểm tra địa chỉ gần ghim trước khi chọn.";
                        usePin.textContent = "Dùng địa chỉ này · " + candidate.label;
                        usePin.hidden = false;
                        locate.querySelector("span").textContent = "Bỏ ghim";
                    } catch {
                        if (!stale()) resetPin("Không tra được vị trí. Thử lại hoặc nhập địa chỉ.");
                    }
                }, error => {
                    if (!stale()) resetPin(error.code === 1
                        ? "Bạn chưa cấp quyền vị trí. Hãy nhập địa chỉ hoặc cho phép định vị."
                        : "Không lấy được vị trí. Thử lại hoặc nhập địa chỉ.");
                }, { enableHighAccuracy: true, timeout: 10000, maximumAge: 0 });
            });

            function suggest(items, destination) {
                for (const item of items || []) {
                    const button = document.createElement("button");
                    button.type = "button";
                    const title = document.createElement("strong");
                    const detail = document.createElement("small");
                    const parts = item.label.split(", ");
                    title.textContent = parts.splice(0, /^\d/.test(item.label) ? 2 : 1).join(" ");
                    detail.textContent = parts.join(", ");
                    button.append(title,detail);
                    button.addEventListener("click", () => {
                        if (address.value.trim() !== destination) return;
                        chooseAddress(item);
                    });
                    choices.append(button);
                }
            }
            retryButton.addEventListener("click", () => calculate(true));
            let pending, timer, retryScheduled = false, reconnect = false;
            window.addEventListener("account-ended", () => {
                checkout.abort();
                clearInterval(shopTimer);
                clearTimeout(timer);
                pending?.abort();
                resetPin();
                queuedPreview = null;
            }, { once: true });
            window.addEventListener("online", () => {
                if (reconnect) calculate(true);
            }, { signal: ended });
            function invalidate() {
                reconnect = retryScheduled = false;
                pending?.abort();
                choices.replaceChildren();
                addressHelp.hidden = false;
                if (selection && selection.label !== address.value.trim()) selection = null;
                retryButton.hidden = true;
                setStatus(address.value.trim() ? "Đang tính phí giao…" : "Nhập địa chỉ để tính phí và đặt hàng.", !address.value.trim());
                form.dataset.quoteDirty = "true";
                form.querySelector("[data-transfer-summary]")?.setAttribute("hidden", "");
                clearTimeout(timer);
                fields.RouteToken.value = "";
                fields.QuotedFee.value = "0";
                route.dataset.grossFee = "";
                showDiscount();
                if (needsReview()) requireReview(state.dataset.count);
                distance.textContent = "";
                output.hidden = false;
                output.textContent = "";
                feeLabel.textContent = address.value.trim() ? "Đang tính…" : "Nhập địa chỉ để tính phí";
                total.parentElement.firstChild.textContent = "Tạm tính ";
                total.textContent = money(Number(route.dataset.base));
                submit.textContent = "Đặt đơn · " + total.textContent;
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
                if (ended.aborted || composingAddress) return;
                invalidate();
                if (closed) {
                    setStatus("Đang chờ quán mở lại.");
                    return;
                }
                const destination = address.value.trim();
                if (destination.length < 6) {
                    feeLabel.textContent = "Chưa tính phí";
                    setStatus(destination ? "Nhập địa chỉ đầy đủ để tính phí." : "Nhập địa chỉ để xem phí giao hàng.", !destination);
                    if (destination) output.textContent = "Thêm số nhà, tên đường hoặc tên địa điểm.";
                    return;
                }
                const controller = pending = new AbortController();
                let received = false;
                const timeout = setTimeout(() => controller.abort("timeout"), 15000);
                setStatus("Đang tính quãng đường…");
                try {
                    const body = new URLSearchParams({
                        address: destination, checkoutToken: fields.CheckoutToken.value,
                        __RequestVerificationToken: fields.__RequestVerificationToken.value
                    });
                    if (selection) body.set("selection", selection.id);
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
                    suggest(result.choices, destination);
                    if (selection && !response.ok && !result.deliveryPin) selection = null;
                    if (!response.ok || !result.token) throw new Error(result.error || "Không tìm thấy đường đi.");
                    addressHelp.hidden = true;
                    fields.RouteToken.value = result.token;
                    const free = route.dataset.freeship === "yes";
                    const fee = free ? 0 : result.fee;
                    route.dataset.grossFee = String(result.fee);
                    fields.QuotedFee.value = fee;
                    fields.DeliveryPin.value = result.deliveryPin;
                    distance.textContent = "· " + (result.meters < 1000 ? result.meters + " m" : (result.meters / 1000).toLocaleString("vi-VN") + " km");
                    output.textContent = result.location === destination
                        ? "Cách quán " + distance.textContent.slice(2)
                        : [result.location, distance.textContent.slice(2)].filter(Boolean).join(" · ");
                    output.textContent += " · " + (fee ? "Phí giao " + money(fee) : "Miễn phí giao hàng");
                    feeLabel.textContent = fee ? money(fee) : "Miễn phí";
                    showDiscount();
                    if (renew && review && !voucherDirty && quotedAddress === destination && quotedAmount !== null &&
                        quotedAmount !== Number(route.dataset.base) + fee) requireReview(state.dataset.count);
                    renderQuote(fee);
                    if (renew) output.textContent += " Đã tính lại phí. Kiểm tra tổng tiền trước khi xác nhận.";
                    scheduleRefresh(result.remainingMs);
                } catch (error) {
                    if (ended.aborted || pending !== controller || address.value.trim() !== destination ||
                        (controller.signal.aborted && controller.signal.reason !== "timeout")) return;
                    reconnect = !received && error?.name === "TypeError";
                    retryButton.hidden = retryScheduled || choices.childElementCount > 0;
                    setStatus(reconnect ? "Kiểm tra kết nối. Phí giao sẽ tự tính lại khi có mạng." : "Chưa có phí giao. Xem thông báo ở ô địa chỉ.");
                    feeLabel.textContent = "Chưa tính phí";
                    output.textContent = reconnect ? "Không kết nối được. Khi có mạng, bấm Tính lại phí giao nếu cần." :
                        controller.signal.reason === "timeout" ? "Tính phí quá lâu. Vui lòng thử lại." :
                        error?.constructor === Error ? error.message : "Chưa tính được phí. Vui lòng thử lại.";
                } finally {
                    clearTimeout(timeout);
                }
            }
            address.addEventListener("compositionstart", () => {
                resetPin();
                composingAddress = true;
                invalidate();
            });
            function addressChanged(event) {
                resetPin();
                selection = null;
                if (addressBook) addressBook.selectedIndex = 0;
                fields.DeliveryPin.value = "";
                invalidate();
                if (composingAddress || event?.isComposing) return;
                timer = setTimeout(() => {
                    if (refreshDeferred) checkShop();
                    else calculate();
                }, 800);
            }
            address.addEventListener("input", addressChanged);
            address.addEventListener("compositionend", event => {
                composingAddress = false;
                addressChanged(event);
            });
            addressBook?.addEventListener("change", event => {
                resetPin();
                const selected = event.target.selectedOptions[0];
                selection = null;
                address.value = selected.value;
                fields.DeliveryPin.value = "";
                calculate();
            });
            if (pointsChanged() && !closed) refreshPreview(true);
            else if (!fields.RouteToken.value) calculate();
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
        const stats = document.querySelector(".od-stats [data-order-count]")?.closest(".od-stats");
        function updateCounts(counts) {
            if (!stats || !counts) return;
            // Keep in-progress edits, the selected filter and the current row in place.
            for (const field of stats.querySelectorAll("[data-order-count]")) {
                const key = field.dataset.orderCount;
                const value = counts[key];
                if (!Number.isInteger(value)) continue;
                field.textContent = value + " đơn";
                if (key === "waiting") field.closest("a").classList.toggle("od-alert", value > 0);
            }
        }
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
                const {latest, pending, cancellations, counts} = await response.json();
                if (request.signal.aborted || previous !== last) return;
                if (last !== undefined) arrived(latest);
                last = latest;
                updateCounts(counts);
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
    function scheduleOrderTimers(root) {
        for (const panel of root.querySelectorAll(".transfer-payment[data-seconds]")) {
            const card = panel.closest?.("[data-live]");
            const deadline = Date.now() + Number(panel.dataset.seconds) * 1000;
            if (card) card.dataset.refreshAt = String(deadline);
        }
        for (const form of root.querySelectorAll("form[data-direct-ms]")) {
            const delay = Number(form.dataset.directMs);
            const expire = () => {
                const notice = form.parentElement?.querySelector(".cancel-expired");
                if (notice) notice.hidden = false;
                form.remove();
            };
            if (!(delay > 0)) expire();
            else setTimeout(expire, delay);
        }
    }
    if (list) scheduleOrderTimers(list);

    // New orders can push an old card onto another page. Reconcile by order ID
    // without detaching a review the customer is currently writing.
    function reconcileHistory(page) {
        const incoming = page.querySelector("[data-stages]");
        if (!incoming) return;
        const rows = [...incoming.querySelectorAll("[data-live]")];
        const current = new Map([...list.querySelectorAll("[data-live]")].map(card => [card.id, card]));
        for (const card of current.values()) {
            if (incoming.querySelector("#" + card.id)) continue;
            const editing = card.querySelector(".order-review[open]") ||
                [...card.querySelectorAll(".order-review textarea, .order-review input[type=radio]")]
                    .some(field => field.type === "radio" ? field.checked !== field.defaultChecked : field.value !== field.defaultValue);
            if (!editing) card.remove();
            else if (!card.dataset.draft) {
                card.dataset.draft = "true";
                const note = document.createElement("p");
                note.textContent = "Đơn đã sang trang khác. Bạn vẫn có thể hoàn tất đánh giá tại đây.";
                card.prepend(note);
            }
        }
        // Within a customer's history existing rows retain their relative order.
        let cursor = list.firstElementChild;
        for (const row of rows) {
            const old = current.get(row.id);
            if (old && !old.dataset.live) {
                cursor = old.nextElementSibling;
                continue;
            }
            if (old) old.replaceWith(row);
            else list.insertBefore(row, cursor);
            scheduleOrderTimers(row);
            cursor = row.nextElementSibling;
        }
        const footer = page.querySelector(".history-footer");
        if (footer) document.querySelector(".history-footer")?.replaceWith(footer);
    }

    async function watchOrders() {
        if (document.body?.dataset.accountChanged) return;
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
                (stages[c.dataset.live].refunded ||
                 (stages[c.dataset.live].refundStage ?? "") !== (c.dataset.refundStage ?? "") ||
                 Date.now() >= Number(c.dataset.refreshAt) || stages[c.dataset.live].status !== Number(c.dataset.stage) ||
                 stages[c.dataset.live].review !== c.dataset.review ||
                 stages[c.dataset.live].reported !== (c.dataset.reported === "1") ||
                 stages[c.dataset.live].confirmed !== (c.dataset.confirmed === "1")));
            if (!changed.length || document.body?.dataset.accountChanged) return;
            const result = await fetch(location.href, {cache: "no-store"});
            if (!result.ok || result.redirected) return;
            const page = new DOMParser().parseFromString(await result.text(), "text/html");
            if (page.body && page.body.dataset.viewScope !== document.body.dataset.viewScope) return;
            if (changed.some(card => !page.getElementById(card.id))) return reconcileHistory(page);
            for (const card of changed) {
                const next = page.getElementById(card.id);
                if (next) { card.replaceWith(next); scheduleOrderTimers(next); }
            }
        } catch { /* Keep previous order details while offline. */ }
        finally { if (!document.body?.dataset.accountChanged) setTimeout(watchOrders, 5000); }
    }
    if (list) setTimeout(watchOrders, 5000);
})();

// Keep delivery instructions available to the driver when the customer separates them.
{
    const address = document.querySelector("#checkout-dialog #Address");
    const note = document.querySelector("#checkout-dialog #Note");
    const move = document.querySelector("[data-move-area]");
    if (address && note && move) {
        const suffix = /[,\s]+((?:tổ(?:\s+dân\s+phố)?|khu\s+phố|kp\.?)\s*\d+[a-z]?(?:[,\s]+(?:khu\s+phố|kp\.?)\s*\d+[a-z]?)?)\s*$/iu;
        function splitArea() {
            const match = suffix.exec(address.value);
            if (!match || !address.value.slice(0, match.index).trim()) return null;
            const extra = [note.value.trim(), match[1]].filter(Boolean).join(", ");
            return extra.length <= note.maxLength ? { extra, index: match.index } : null;
        }
        function refresh() { move.hidden = !splitArea(); }
        address.addEventListener("input", refresh);
        note.addEventListener("input", refresh);
        address.form.addEventListener("change", refresh);
        window.addEventListener("pageshow", refresh);
        refresh();
        move.addEventListener("click", () => {
            const parts = splitArea();
            if (!parts) return;
            note.value = parts.extra;
            address.value = address.value.slice(0, parts.index).trim();
            note.dispatchEvent(new Event("input", { bubbles: true }));
            address.dispatchEvent(new Event("input", { bubbles: true }));
            address.focus();
            address.setSelectionRange(address.value.length, address.value.length);
        });
    }
}
