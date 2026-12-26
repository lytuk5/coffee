// wwwroot/js/site.js
// Chỉ xử lý giao diện (hộp thoại chọn món, menu điện thoại, toast).
// Toàn bộ nghiệp vụ (giỏ hàng, đặt hàng) chạy ở phía máy chủ qua các Controller.

(function () {
    "use strict";

    const {viewScope, scopeUrl, home} = document.body.dataset;
    const lockTemplate = document.getElementById("session-lock-template");
    const lockedOnLoad = lockTemplate?.dataset.lockScope;
    const customerScope = lockedOnLoad || (lockTemplate && viewScope);
    const lockChannel = customerScope && "BroadcastChannel" in window
        ? new BroadcastChannel("coffee-lock-" + customerScope) : null;
    let leavingAccount = false;
    let checkTimer;

    function leaveAccount() {
        leavingAccount = true;
        clearInterval(checkTimer);
        document.body.dataset.accountChanged = "true";
        window.dispatchEvent(new Event("account-ended"));
        document.body.replaceChildren();
        try { sessionStorage.removeItem("coffee.checkoutDraft"); } catch {}
    }

    function showSessionLock(locked, broadcast = true) {
        if (leavingAccount || !customerScope || locked?.scope !== customerScope) return;
        const dialog = lockTemplate.content.querySelector("dialog").cloneNode(true);
        const {reason, untilUtc} = locked.notice;
        dialog.querySelector(".login-lock-reason").textContent = reason;
        const time = dialog.querySelector("time");
        if (untilUtc) {
            const date = new Date(untilUtc);
            const local = new Intl.DateTimeFormat("vi-VN", {
                timeZone: "Asia/Ho_Chi_Minh", hourCycle: "h23",
                hour: "2-digit", minute: "2-digit", second: "2-digit",
                day: "2-digit", month: "2-digit", year: "numeric"
            });
            const parts = Object.fromEntries(local.formatToParts(date).map(p => [p.type, p.value]));
            time.dateTime = date.toISOString();
            time.textContent = parts.hour + ":" + parts.minute + ":" + parts.second +
                " ngày " + parts.day + "/" + parts.month + "/" + parts.year;
            time.closest(".login-lock-duration").hidden = false;
        }
        const back = event => {
            event.preventDefault();
            location.replace(home);
        };
        dialog.addEventListener("cancel", back);
        dialog.querySelector("a").addEventListener("click", back);
        leaveAccount();
        document.title = dialog.querySelector("h2").textContent + " - Dưa Hấu Coffee";
        document.body.append(dialog);
        dialog.showModal();
        // Other tabs share the cookie that was just removed. Notify only this session.
        if (broadcast) lockChannel?.postMessage(locked);
        lockChannel?.close();
    }
    if (lockChannel) lockChannel.onmessage = event => showSessionLock(event.data, false);
    if (lockedOnLoad) {
        const { reason, untilUtc } = lockTemplate.dataset;
        window.addEventListener("DOMContentLoaded", () => {
            showSessionLock({ scope: lockedOnLoad, notice: { reason, untilUtc } });
        }, { once: true });
        return;
    }

    async function verifyScope() {
        if (leavingAccount || !scopeUrl) return;
        try {
            const response = await fetch(scopeUrl, {
                cache: "no-store", signal: AbortSignal.timeout(10000),
                headers: customerScope ? {"X-View-Scope": customerScope} : {}
            });
            if (!response.ok || response.redirected) return;
            const result = await response.json();
            if (result.scope === viewScope || leavingAccount) return;
            if (customerScope && result.locked?.scope === customerScope) {
                showSessionLock(result.locked);
                return;
            }
            // Allow the tab that cleared the shared cookie to deliver its notice.
            if (lockChannel && result.scope === "guest")
                await new Promise(resolve => setTimeout(resolve, 250));
            if (leavingAccount) return;
            leaveAccount();
            location.replace(home);
        } catch { /* Check again when connectivity returns. */ }
    }
    if ("BroadcastChannel" in window && viewScope) {
        const sessions = new BroadcastChannel("coffee-session");
        sessions.onmessage = event => { if (event.data !== viewScope) verifyScope(); };
        sessions.postMessage(viewScope);
    }
    if (customerScope) {
        // A late tab can miss both the chat disconnect and the other tab's broadcast.
        window.addEventListener("DOMContentLoaded", verifyScope, { once: true });
        window.addEventListener("account-check", verifyScope);
        checkTimer = setInterval(() => {
            if (!document.hidden && navigator.onLine) verifyScope();
        }, 15000);
    }
    window.addEventListener("pageshow", e => { if (e.persisted) verifyScope(); });
    document.addEventListener("visibilitychange", () => { if (!document.hidden) verifyScope(); });
    window.addEventListener("online", verifyScope);
    try {
        if (!navigator.cookieEnabled) throw new Error();
        sessionStorage.setItem("coffee.storageProbe", "1");
        sessionStorage.removeItem("coffee.storageProbe");
    } catch {
        const warning = document.querySelector("[data-storage-warning]");
        if (warning) warning.hidden = false;
    }

    const PLACEHOLDER = "/images/Menu/placeholder.svg";
    const formatCurrency = (n) => Number(n).toLocaleString("vi-VN") + "đ";

    // ---------- Toast: tự ẩn sau 3 giây ----------
    document.querySelectorAll("#toast-container .toast, .cart-confirmation .toast").forEach((toast) => {
        setTimeout(() => {
            toast.classList.remove("toast-show");
            setTimeout(() => {
                if (toast.closest(".cart-confirmation")) toast.style.visibility = "hidden";
                else toast.remove();
            }, 300);
        }, 3000);
    });

    // ---------- Menu trên điện thoại ----------
    const toggle = document.getElementById("mobile-menu-toggle");
    const nav = document.querySelector(".main-nav");
    if (toggle && nav) {
        function setMenuOpen(open) {
            nav.classList.toggle("nav-open", open);
            toggle.setAttribute("aria-expanded", String(open));
        }

        toggle.addEventListener("click", () => setMenuOpen(toggle.getAttribute("aria-expanded") === "false"));
        const header = toggle.closest("header");
        document.addEventListener("focusin", event => {
            if (toggle.getAttribute("aria-expanded") === "true" && !header.contains(event.target)) setMenuOpen(false);
        });
        document.addEventListener("keydown", (event) => {
            if (event.key !== "Escape" || !toggle.offsetWidth || toggle.getAttribute("aria-expanded") !== "true") return;
            setMenuOpen(false);
            toggle.focus();
        });
    }

    document.addEventListener("click", event => {
        if (!toggle || toggle.contains(event.target)) return;
        if (!nav.contains(event.target) || event.target.closest("a")) {
            nav.classList.remove("nav-open");
            toggle.setAttribute("aria-expanded", "false");
        }
    });

    // ---------- Xác nhận trước khi hủy đơn ----------
    document.addEventListener("click", event => {
        const button = event.target.closest("[data-confirm]");
        if (button?.matches("[data-refund-confirm],[data-review-confirm]") && !button.form.reportValidity()) {
            event.preventDefault();
            return;
        }
        const confirmingReceipt = button?.hasAttribute("data-confirm-receipt");
        if (confirmingReceipt || button?.matches('button[name="approve"][value="true"]')) {
            const statement = button.form?.querySelector('input[name="checkedStatement"]');
            const warning = button.form?.querySelector("[data-statement-error]");
            if (statement && warning && statement.checked === confirmingReceipt) {
                event.preventDefault();
                if (warning.hidden) {
                    const guidance = warning.textContent;
                    if (confirmingReceipt) warning.textContent = warning.dataset.conflict;
                    warning.hidden = false;
                    statement.setAttribute("aria-invalid", "true");
                    statement.addEventListener("change", () => {
                        warning.hidden = true;
                        warning.textContent = guidance;
                        statement.removeAttribute("aria-invalid");
                    }, { once: true });
                }
                statement.focus();
                return;
            }
        }
        if (button && !window.confirm(button.dataset.confirm)) event.preventDefault();
    });

    document.addEventListener("click", (event) => {
        const button = event.target.closest("[data-password-toggle]");
        if (!button) return;

        const input = document.getElementById(button.getAttribute("aria-controls"));
        if (!input) return;

        setPasswordVisibility(button, input, input.type === "password");
    });

    function setPasswordVisibility(button, input, visible) {
        input.type = visible ? "text" : "password";
        button.textContent = visible ? "Ẩn" : "Hiện";
        button.setAttribute("aria-label", visible ? "Ẩn mật khẩu" : "Hiện mật khẩu");
        button.setAttribute("aria-pressed", String(visible));
    }

    const loginDialog = document.getElementById("login-dialog");
    if (loginDialog && typeof loginDialog.showModal === "function") {
        const standalone = loginDialog.hasAttribute("open");
        const title = loginDialog.querySelector("#login-dialog-title");
        const error = loginDialog.querySelector(".login-dialog-error");
        let changing = false;

        function showLockNotice() {
            const back = loginDialog.querySelector("[data-back-to-login]");
            if (!back) return false;
            loginDialog.setAttribute("aria-describedby", "login-lock-info");
            back.focus({ preventScroll: true });
            loginDialog.scrollTop = 0;
            return true;
        }

        function clearLockNotice() {
            const notice = loginDialog.querySelector(".login-lock");
            if (!notice) return;
            notice.remove();
            loginDialog.removeAttribute("aria-describedby");
            title.textContent = "Đăng nhập";
        }

        function clearAccountSecrets() {
            clearLockNotice();
            for (const field of loginDialog.querySelectorAll('input[type="password"], input[autocomplete$="-password"], input[autocomplete="one-time-code"]'))
                field.value = "";
            for (const button of loginDialog.querySelectorAll("[data-password-toggle]")) {
                const input = document.getElementById(button.getAttribute("aria-controls"));
                if (input) setPasswordVisibility(button, input, false);
            }
            error.hidden = true;
        }
        loginDialog.addEventListener("close", clearAccountSecrets);
        window.addEventListener("pagehide", clearAccountSecrets);

        if (standalone) {
            loginDialog.removeAttribute("open");
            loginDialog.showModal();
            showLockNotice();
            loginDialog.addEventListener("close", () => {
                window.location.assign(loginDialog.dataset.loginBack);
            });
        }

        document.querySelectorAll("[data-open-login]").forEach((link) => {
            link.addEventListener("click", (event) => {
                if (event.ctrlKey || event.metaKey || event.shiftKey || event.altKey) return;
                event.preventDefault();
                if (!loginDialog.open) loginDialog.showModal();
            });
        });

        loginDialog.querySelector("[data-close-login]")?.addEventListener("click", () => {
            loginDialog.close();
        });

        async function loadAccountContent(url, options, focusPassword = false) {
            if (changing) return;
            changing = true;
            error.hidden = true;
            try {
                const response = await fetch(url, {
                    ...options,
                    headers: { "X-Account-Dialog": "1" }
                });
                if (response.redirected) {
                    window.location.assign(response.url);
                    return;
                }

                if (!loginDialog.open) return;
                if (response.status === 429) {
                    error.textContent = await response.text();
                    error.hidden = false;
                    return;
                }

                const result = new DOMParser().parseFromString(await response.text(), "text/html");
                const content = result.querySelector("[data-account-content]");
                if (!response.ok || !content) throw new Error("Account request failed");
                loginDialog.querySelector("[data-account-content]").replaceWith(content);
                title.textContent = content.dataset.title;
                if (showLockNotice()) return;
                const focus = focusPassword ? content.querySelector('input[type="password"]') : null;
                (focus ?? content.querySelector("[autofocus]"))?.focus();
            } catch {
                if (!loginDialog.open) return;
                error.textContent = "Chưa thể hoàn tất. Vui lòng thử lại.";
                error.hidden = false;
            } finally {
                changing = false;
            }
        }

        loginDialog.addEventListener("click", (event) => {
            if (event.target.closest("[data-back-to-login]")) {
                event.preventDefault();
                clearLockNotice();
                loginDialog.querySelector("#login-user-name")?.focus();
                return;
            }
            const link = event.target.closest("[data-account-view]");
            if (!link || event.ctrlKey || event.metaKey || event.shiftKey || event.altKey) return;
            event.preventDefault();
            loadAccountContent(link.href);
        });

        loginDialog.addEventListener("submit", async (event) => {
            const form = event.target;
            if (!form.matches("[data-account-form]")) return;
            event.preventDefault();
            if (changing) return;

            const button = form.querySelector('button[type="submit"], button:not([type])');
            button.disabled = true;
            await loadAccountContent(form.action, {
                method: "POST",
                body: new URLSearchParams(new FormData(form))
            }, form.querySelector("#login-password") !== null);
            button.disabled = false;
        });
    }

    const promotion = document.getElementById("promotion-dialog");
    if (promotion) {
        const form = promotion.querySelector("form");
        const discount = form.elements.discountPercent;
        const hasDiscount = form.elements.hasDiscount;
        function updateDiscountInput() {
            promotion.querySelector("[data-promotion-discount]").hidden = !hasDiscount.checked;
            discount.disabled = !hasDiscount.checked;
            discount.required = hasDiscount.checked;
        }

        document.querySelectorAll("[data-promotion]").forEach(button => {
            button.addEventListener("click", () => {
                form.elements.id.value = button.dataset.id;
                form.elements.isHot.checked = button.dataset.hot === "true";
                discount.value = button.dataset.discount || "";
                hasDiscount.checked = discount.value !== "";
                promotion.querySelector("h2").textContent = button.dataset.name;
                updateDiscountInput();
                promotion.showModal();
            });
        });
        hasDiscount.addEventListener("change", updateDiscountInput);
        promotion.querySelector("[data-promotion-close]").addEventListener("click", () => promotion.close());
    }

    window.addEventListener("pageshow", event => {
        if (event.persisted) document.querySelectorAll("form[aria-busy]").forEach(form => form.removeAttribute("aria-busy"));
    });
    const checkoutDialog = document.getElementById("checkout-dialog");
    if (checkoutDialog && typeof checkoutDialog.showModal === "function") {
        checkoutDialog.removeAttribute("open");
        checkoutDialog.showModal();
        // Some mobile keyboards pan the visible area without resizing the page.
        const viewport = window.visualViewport;
        if (viewport) {
            const fitCheckout = () => {
                const clipped = viewport.scale === 1 && viewport.height < window.innerHeight - 1;
                const style = checkoutDialog.style;
                style.top = clipped ? viewport.offsetTop + "px" : "";
                style.bottom = clipped ? Math.max(0, window.innerHeight - viewport.offsetTop - viewport.height) + "px" : "";
                style.maxHeight = clipped ? viewport.height * 0.94 + "px" : "";
            };
            viewport.addEventListener("resize", fitCheckout);
            viewport.addEventListener("scroll", fitCheckout);
            window.addEventListener("resize", fitCheckout);
            fitCheckout();
        }
        // Deferred checkout code restores the edited draft before DOMContentLoaded.
        document.addEventListener("DOMContentLoaded", () => {
            // The server error belongs to the submitted value. Keep it available if the user undoes an edit.
            const rejectedPhone = checkoutDialog.querySelector('#RecipientPhone[aria-invalid="true"]');
            const phoneError = checkoutDialog.querySelector("#recipient-phone-error");
            if (rejectedPhone && phoneError) {
                const syncPhoneError = () => {
                    const unchanged = rejectedPhone.value === rejectedPhone.defaultValue;
                    phoneError.hidden = !unchanged;
                    rejectedPhone.classList.toggle("input-validation-error", unchanged);
                    if (unchanged) rejectedPhone.setAttribute("aria-invalid", "true");
                    else rejectedPhone.removeAttribute("aria-invalid");
                };
                rejectedPhone.addEventListener("input", syncPhoneError);
                syncPhoneError();
            }
            const invalid = checkoutDialog.querySelector(".input-validation-error, .validation-summary-errors");
            if (invalid) {
                if (invalid.matches(".validation-summary-errors")) invalid.tabIndex = -1;
                invalid.focus();
            }
        }, { once: true });
        checkoutDialog.addEventListener("close", () => {
            if (!leavingAccount) window.location.assign(checkoutDialog.dataset.back);
        });
    }

    if (checkoutDialog) {
        const method = checkoutDialog.querySelector("[name='PaymentMethod']");
        const summary = checkoutDialog.querySelector("[data-transfer-summary]");
        const submit = checkoutDialog.querySelector("[data-checkout-submit]");
        const help = checkoutDialog.querySelector("#transfer-help");
        if (method && submit && help) {
            const updatePayment = () => {
                const transfer = method.value === "transfer";
                const qr = summary?.dataset.qr === "yes";
                const free = method.options[0].textContent === "Không cần thanh toán";
                if (summary) summary.hidden = !transfer || !!method.form.dataset.quoteDirty;
                if (free) {
                    submit.textContent = "Đặt đơn 0đ";
                    help.textContent = "Đơn này không cần thanh toán.";
                } else if (transfer) {
                    submit.textContent = qr ? "Đặt đơn và xem QR" : "Đặt đơn và xem tài khoản";
                    help.textContent = qr ? "Mã QR sẽ hiện sau khi đặt đơn." : "Thông tin chuyển khoản sẽ hiện sau khi đặt đơn.";
                } else {
                    submit.textContent = "Đặt đơn · " + checkoutDialog.querySelector(".checkout-dialog-total strong").textContent;
                    help.textContent = summary ? "Trả tiền mặt cho người giao hàng." : "Quán hiện chỉ nhận tiền mặt khi giao hàng.";
                }
            };
            method.addEventListener("change", updatePayment);
            updatePayment();
        }
    }

    const paymentStatuses = Array.from(document.querySelectorAll("[data-payment-status]"));
    if (paymentStatuses.length && !document.querySelector("[data-stages]")) {
        const url = new URL(document.querySelector('[data-status-url]').dataset.statusUrl, location.href);
        const started = performance.now();
        for (const panel of paymentStatuses) url.searchParams.append('ids', panel.dataset.paymentStatus);
        const checkPayments = async () => {
            if (leavingAccount) return;
            if (!document.hidden) {
                try {
                    const response = await fetch(url, { cache: "no-store", signal: AbortSignal.timeout(8000) });
                    if (!response.ok) throw new Error('Payment status unavailable');
                    const waiting = new Set(await response.json());
                    if (leavingAccount) return;
                    const elapsed = (performance.now() - started) / 1000;
                    if (paymentStatuses.some(panel => !waiting.has(panel.dataset.paymentStatus) ||
                        (panel.matches(".transfer-payment") && elapsed >= Number(panel.dataset.seconds)))) {
                        window.location.reload();
                        return;
                    }
                } catch {
                    // The page retries after temporary network failures.
                }
            }
            setTimeout(checkPayments, 5000);
        };
        setTimeout(checkPayments, 5000);
    }

    document.querySelectorAll("[data-menu-gallery]").forEach((gallery) => {
        const mainPhoto = gallery.querySelector("[data-gallery-main]");
        const thumbnails = Array.from(gallery.querySelectorAll("[data-gallery-photo]"));
        if (thumbnails.length < 2) return;

        const reducedMotion = window.matchMedia("(prefers-reduced-motion: reduce)");
        let selected = 0;
        let timer;

        function show(index) {
            selected = index;
            mainPhoto.src = thumbnails[index].dataset.galleryPhoto;
            if (!reducedMotion.matches) {
                mainPhoto.animate([{ opacity: .55 }, { opacity: 1 }], { duration: 260 });
            }
            thumbnails.forEach((photo, position) => {
                photo.setAttribute("aria-pressed", String(position === index));
            });
        }

        function schedule() {
            clearTimeout(timer);
            if (reducedMotion.matches || document.hidden) return;
            timer = setTimeout(() => {
                show((selected + 1) % thumbnails.length);
                schedule();
            }, 3500);
        }

        thumbnails.forEach((thumbnail, index) => {
            thumbnail.addEventListener("click", () => {
                show(index);
                schedule();
            });
        });
        document.addEventListener("visibilitychange", schedule);
        schedule();
    });


    function updateBadge(count) {
        for (const link of document.querySelectorAll("[data-cart-link]")) {
            link.setAttribute("aria-label", "Giỏ hàng, " + count + " phần");
            const badge = link.querySelector(".badge");
            badge.hidden = !Number(count);
            badge.textContent = count > 99 ? "99+" : count;
        }
    }

    function notify(message, error = false) {
        if (leavingAccount) return;
        const toast = document.createElement("div");
        toast.className = "toast toast-show " + (error ? "toast-error" : "toast-success");
        toast.setAttribute("role", error ? "alert" : "status");
        toast.textContent = message;
        document.getElementById("toast-container").replaceChildren(toast);
        setTimeout(() => toast.remove(), error ? 6000 : 3000);
    }

    async function sendCart(form, submitter) {
        const response = await fetch(form.action, {
            method: "POST", body: new FormData(form, submitter),
            headers: { "X-Cart-Update": "1" }, redirect: "error",
            signal: AbortSignal.timeout(15000)
        });
        if (response.status === 409 && !leavingAccount) location.reload();
        if (!response.ok) throw new Error("Cart update failed");
        return response;
    }

    const cart = document.querySelector(".view-cart");
    const cartChannel = "BroadcastChannel" in window ? new BroadcastChannel("coffee-cart") : null;
    const notice = document.getElementById("network-notice");
    function networkMessage(text) {
        const parent = document.querySelector("dialog[open]") || document.body;
        if (notice.parentElement !== parent) parent.prepend(notice);
        notice.textContent = text;
        notice.hidden = !text;
    }
    function offline() {
        networkMessage("Mất kết nối mạng. Giỏ hàng sẽ được đồng bộ khi có mạng trở lại.");
    }
    async function syncCart() {
        if (leavingAccount) return;
        if (!navigator.onLine) return offline();
        if (cart?.inert) return setTimeout(syncCart, 400);
        try {
            const response = await fetch(notice.dataset.summary, {cache:"no-store"});
            if (!response.ok) throw new Error();
            const data = await response.json();
            networkMessage("");
            updateBadge(data.count);
            document.dispatchEvent(new Event("cart:summary"));
            if (checkoutDialog) {
                const token = checkoutDialog.querySelector("[name=CheckoutToken]").value;
                if (data.revision !== token) networkMessage("Giỏ hàng đã thay đổi. Hãy quay lại giỏ để kiểm tra trước khi đặt.");
                return;
            }
            if (cart && !leavingAccount) return location.reload();
            const summary = document.querySelector("[data-cart-summary]");
            if (summary) {
                summary.hidden = !data.count;
                summary.querySelector("span").textContent = "Giỏ hàng (" + data.count + ") · " + formatCurrency(data.total);
            }
        } catch {
            networkMessage("Chưa kết nối được với quán. Đang thử đồng bộ lại giỏ hàng…");
            setTimeout(syncCart, 5000);
        }
    }
    window.addEventListener("offline", offline);
    window.addEventListener("online", syncCart);
    if (!navigator.onLine) offline();
    if (cartChannel) cartChannel.onmessage = syncCart;
    if (cart && !checkoutDialog) {
        const checkout = () => cart.querySelector("[data-cart-checkout]");
        cart.addEventListener("input", event => {
            const input = event.target;
            if (!input.matches(".quantity-input")) return;
            const feedback = input.form.querySelector(".cart-quantity-feedback");
            feedback.hidden = input.validity.valid;
            feedback.textContent = "Nhập số nguyên từ 1 đến " + input.max + ".";
            input.setAttribute("aria-invalid", String(!input.validity.valid));
            checkout().disabled = checkout().dataset.blocked === "yes" || !!cart.querySelector("input:invalid");
        });
        cart.addEventListener("change", event => {
            const input = event.target;
            if (input.matches(".quantity-input") && input.validity.valid && input.value !== input.defaultValue)
                input.form.requestSubmit();
        });
        cart.addEventListener("submit", async event => {
            const form = event.target;
            if (form.method !== "post") return;
            event.preventDefault();
            if (cart.inert) return;
            const row = form.closest(".cart-item-row");
            const index = Array.from(cart.querySelectorAll(".cart-item-row")).indexOf(row);
            const controls = "button, .quantity-input";
            const target = Array.from(row.querySelectorAll(controls)).indexOf(document.activeElement);
            cart.setAttribute("aria-busy", "true");
            const request = sendCart(form, event.submitter);
            cart.inert = true;
            try {
                const fragment = document.createElement("template");
                fragment.innerHTML = await (await request).text();
                const next = fragment.content.querySelector(".view-cart");
                if (!next) throw new Error("Cart unavailable");
                cart.replaceChildren(...next.childNodes);
                cart.dataset.count = next.dataset.count;
                updateBadge(next.dataset.count);
                cartChannel?.postMessage("changed");
                if (next.dataset.error) notify(next.dataset.error, true);
                cart.inert = false;
                const rows = cart.querySelectorAll(".cart-item-row");
                const updated = rows[Math.min(index, rows.length - 1)];
                const focus = updated?.querySelectorAll(controls)[target];
                (focus && !focus.disabled ? focus : updated?.querySelector("input.quantity-input") || cart.querySelector("a"))?.focus({preventScroll:true});
            } catch {
                notify("Chưa xác minh được giỏ hàng. Hãy tải lại trước khi đặt.", true);
                if (checkout()) checkout().disabled = true;
                const retry = document.createElement("a");
                retry.href = location.href;
                retry.className = "btn-secondary";
                retry.textContent = "Tải lại giỏ hàng";
                cart.querySelector(".cart-layout").replaceWith(retry);
            } finally {
                cart.inert = false;
                cart.removeAttribute("aria-busy");
            }
        });
    }

    document.addEventListener("submit", async event => {
        const form = event.target;
        if (event.defaultPrevented || !form.matches("#item-modal form, .menu-detail-form:has([data-order-size]), .checkout-dialog-form")) return;
        if (form.hasAttribute("aria-busy")) {
            event.preventDefault();
            return;
        }
        form.setAttribute("aria-busy", "true");
        if (form.matches(".checkout-dialog-form") || event.submitter?.value === "true" || form.elements.buyNow?.value === "true") return;
        event.preventDefault();
        const message = form.querySelector(".cart-message");
        if (message) message.hidden = true;
        try {
            const result = await (await sendCart(form, event.submitter)).json();
            updateBadge(result.count);
            document.dispatchEvent(new Event("cart:summary"));
            if (!result.error) cartChannel?.postMessage("changed");
            const summary = document.querySelector("[data-cart-summary]");
            if (summary && result.total != null) {
                summary.hidden = !result.count;
                summary.querySelector("span").textContent = "Giỏ hàng (" + result.count + ") · " + formatCurrency(result.total);
            }
            if (result.error) {
                if (message && modal?.open) {
                    message.hidden = false;
                    message.textContent = result.error;
                } else notify(result.error, true);
            } else {
                modal?.close();
                notify(result.success);
            }
        } catch {
            modal?.close();
            notify("Chưa xác minh được kết quả. Hãy kiểm tra giỏ trước khi thêm lại.", true);
        } finally {
            form.removeAttribute("aria-busy");
        }
    });
    window.addEventListener("pageshow", () => {
        document.querySelectorAll("form[aria-busy]").forEach(form => form.removeAttribute("aria-busy"));
    });

    function quantityError(input) {
        if (input.max === "0") return "Không thể thêm món này.";
        if (input.max === "1") return "Chỉ có thể thêm 1 phần.";
        return "Nhập số nguyên từ 1 đến " + input.max;
    }

    function stepQuantity(input, delta) {
        const next = Math.trunc(input.valueAsNumber || 1) + Number(delta);
        input.value = Math.max(1, Math.min(Number(input.max), next));
    }

    const orderForm = document.querySelector(".dish-order");
    if (orderForm) {
        const quantity = orderForm.elements.quantity;
        const updateTotal = () => {
            const choice = orderForm.querySelector("[data-order-size]:checked");
            const price = Number(choice.dataset.price);
            const n = quantity.valueAsNumber;
            document.querySelector("[data-unit-price]").textContent = formatCurrency(price);
            const original = document.querySelector("[data-list-price]");
            if (original) original.textContent = formatCurrency(choice.dataset.list);
            orderForm.querySelector("[data-order-size-price]").textContent = !quantity.disabled && quantity.validity.valid
                ? "Tạm tính: " + formatCurrency(price * n) : quantityError(quantity);
            orderForm.querySelector("[data-order-line]").textContent = !quantity.disabled && quantity.validity.valid
                ? n + " × " + orderForm.dataset.dishName + " (Size " + choice.value + ")" : "";
            for (const button of orderForm.querySelectorAll("[data-step]"))
                button.disabled = quantity.max === "0" || (button.dataset.step === "-1" ? n <= 1 : n >= Number(quantity.max));
        };
        for (const button of orderForm.querySelectorAll("[data-step]")) {
            button.addEventListener("click", () => {
                stepQuantity(quantity, button.dataset.step);
                updateTotal();
            });
        }
        orderForm.addEventListener("input", updateTotal);
        window.addEventListener("pageshow", updateTotal);
        updateTotal();
    }

    // ---------- Hộp thoại chọn size / số lượng / ghi chú ----------
    const modal = document.getElementById("item-modal");
    if (!modal) return;

    const form = modal.querySelector("form");
    const field = (name) => form.querySelector(`[name="${name}"]`);
    const byId = (id) => document.getElementById(id);

    const quantityInput = field("quantity");

    function updatePrice() {
        const checked = form.querySelector('input[name="size"]:checked');
        const price = checked ? Number(checked.dataset.price) : null;
        byId("modal-price").textContent = !quantityInput.disabled && quantityInput.validity.valid ? "Tạm tính " + formatCurrency(price * quantityInput.valueAsNumber) : quantityError(quantityInput);
        for (const button of modal.querySelectorAll("[data-qty]"))
            button.disabled = quantityInput.max === "0" || (button.dataset.qty === "-1"
                ? quantityInput.valueAsNumber <= 1 : quantityInput.valueAsNumber >= Number(quantityInput.max));
    }

    function openModal(button) {
        const isBuyNow = button.dataset.mode === "buyNow";
        const options = form.querySelector(".drink-options");
        options.style.display = button.dataset.drink === "no" ? "none" : "";
        const sizes = JSON.parse(button.dataset.sizes || "[]");
        if (sizes.length === 0) sizes.push({ label: "M", price: Number(button.dataset.price) });

        field("itemId").value = button.dataset.id;
        const existingCart = modal.querySelector("[data-existing-cart]");
        if (existingCart) {
            const badge = document.querySelector("[data-cart-link] .badge:not([hidden])");
            existingCart.hidden = !isBuyNow || !badge;
            existingCart.textContent = badge ? "Đơn này sẽ gồm cả " + badge.textContent.trim() + " phần đang có trong giỏ." : "";
        }
        field("buyNow").value = isBuyNow ? "true" : "false";
        field("note").value = "";
        for (const select of form.querySelectorAll(".drink-options select")) select.selectedIndex = 0;

        byId("modal-title").textContent = isBuyNow ? "Mua ngay" : "Thêm vào giỏ hàng";
        byId("modal-confirm").textContent = isBuyNow ? "Tiếp tục" : "Thêm vào giỏ";
        byId("modal-name").textContent = button.dataset.name;

        const img = byId("modal-image");
        img.onerror = () => { img.onerror = null; img.src = PLACEHOLDER; };
        img.src = button.dataset.image || PLACEHOLDER;
        img.alt = button.dataset.name;

        const sizeGroup = byId("modal-size-group");
        const sizeList = byId("modal-size-list");
        sizeList.innerHTML = "";

        if (sizes.length > 0) {
            sizeGroup.classList.remove("hidden");
            sizes.forEach((size, index) => {
                const label = document.createElement("label");
                label.className = "size-option";

                const input = document.createElement("input");
                input.type = "radio";
                input.name = "size";
                input.value = size.label;
                input.dataset.price = size.price;
                input.required = true;
                input.checked = index === Math.max(0, sizes.findIndex(option => option.label === "M"));
                input.addEventListener("change", updatePrice);

                const text = document.createElement("span");
                text.textContent = `${size.label} — ${formatCurrency(size.price)}`;

                label.append(input, text);
                sizeList.appendChild(label);
            });
        } else {
            sizeGroup.classList.add("hidden");
        }

        quantityInput.value = 1;
        const card = button.closest("[data-portions-id]");
        quantityInput.max = card?.dataset.maximum || "99";
        quantityInput.disabled = quantityInput.max === "0";
        byId("modal-confirm").disabled = quantityInput.disabled;
        const hint = byId("modal-portions");
        hint.textContent = card?.querySelector("[data-portions-hint]")?.textContent || "";
        hint.hidden = !hint.textContent;
        updatePrice();
        form.querySelector(".cart-message").hidden = true;
        modal.showModal();
    }

    function closeModal() {
        modal.close();
    }

    document.querySelectorAll("[data-open-item]").forEach((btn) => {
        btn.addEventListener("click", () => openModal(btn));
    });

    quantityInput.addEventListener("input", updatePrice);
    modal.querySelectorAll("[data-qty]").forEach((btn) => {
        btn.addEventListener("click", () => {
            stepQuantity(quantityInput, btn.dataset.qty);
            updatePrice();
        });
    });

    modal.querySelectorAll("[data-close-modal]").forEach((btn) => {
        btn.addEventListener("click", closeModal);
    });

    modal.addEventListener("click", (e) => {
        if (e.target === modal) closeModal();
    });


})();

document.addEventListener("change", function (event) {
    if (!event.target.matches("[data-size-price-toggle]")) return;
    const field = event.target.closest(".menu-size-price").querySelector("[data-size-price-field]");
    field.hidden = !event.target.checked;
    field.querySelector("input").disabled = !event.target.checked;
    if (event.target.checked) field.querySelector("input").focus();
});

document.addEventListener("change", event => {
    if (!event.target.matches("[data-category-select]")) return;
    const form = event.target.form;
    const field = form.querySelector("[data-new-category]");
    const input = field.querySelector("input");
    field.hidden = event.target.value !== "+new";
    input.disabled = field.hidden;
    const remove = form.querySelector("[data-delete-category]");
    remove.disabled = remove.hasAttribute("aria-busy") || !event.target.value || !field.hidden;
    if (!field.hidden) input.focus();
});

document.addEventListener("click", async event => {
    const button = event.target.closest("[data-delete-category]");
    if (!button || button.disabled) return;

    const form = button.form;
    const select = form.querySelector("[data-category-select]");
    const option = select.selectedOptions[0];
    if (!option?.value || option.value === "+new") return;
    const name = option.textContent.trim();
    if (!window.confirm(`Xóa danh mục “${name}”?`)) return;

    const status = form.querySelector("[data-category-status]");
    const submit = form.querySelector('button:not([type]), button[type="submit"]');
    const body = new FormData();
    body.set("id", option.value);
    body.set("__RequestVerificationToken", form.elements["__RequestVerificationToken"].value);
    status.hidden = true;
    button.disabled = true;
    button.setAttribute("aria-busy", "true");
    submit.disabled = true;

    try {
        const response = await fetch(button.dataset.deleteCategory, { method: "POST", body });
        if (response.status === 204) {
            if (option.selected) select.value = "";
            option.remove();
            const filter = document.querySelector("[data-category-filter]");
            Array.from(filter?.options ?? []).find(entry => entry.value === option.value)?.remove();
            status.textContent = `Đã xóa danh mục “${name}”.`;
        } else if (!response.redirected && (response.status === 409 || response.status === 404)) {
            status.textContent = await response.text();
        } else {
            throw new Error("Category deletion failed");
        }
    } catch {
        status.textContent = "Chưa thể xóa danh mục. Vui lòng thử lại.";
    } finally {
        status.hidden = false;
        submit.disabled = false;
        button.removeAttribute("aria-busy");
        button.disabled = !select.value || select.value === "+new";
    }
});
