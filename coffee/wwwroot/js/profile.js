(() => {
    const trigger = document.querySelector("[data-profile-url]");
    const dialog = document.getElementById("profile-dialog");
    if (!trigger || !dialog) return;
    const body = dialog.querySelector("[data-profile-body]");
    dialog.querySelector("button").addEventListener("click", () => dialog.close());
    dialog.addEventListener("click", e => {
        if (e.target !== dialog) return;
        const r = dialog.getBoundingClientRect();
        if (e.clientX < r.left || e.clientX > r.right || e.clientY < r.top || e.clientY > r.bottom) dialog.close();
    });
    body.addEventListener("submit", async event => {
        const form = event.target;
        if (!form.matches("[data-name-form]")) return;
        event.preventDefault();
        const save = form.querySelector("button");
        if (save.disabled) return;
        const name = form.elements.fullName;
        const status = form.querySelector("[data-name-feedback]");
        status.hidden = false;
        status.textContent = "Đang lưu…";
        save.disabled = true;
        name.readOnly = true;
        try {
            const response = await fetch(form.action, {
                method: "POST", body: new FormData(form), signal: AbortSignal.timeout(15000)
            });
            if (response.redirected || [401, 403].includes(response.status)) {
                status.textContent = "Phiên đã hết hạn. Hãy tải lại trang để đăng nhập.";
                return;
            }
            const data = await response.json();
            if (!response.ok) {
                status.textContent = data.message || "Chưa lưu được họ tên. Vui lòng thử lại.";
                return;
            }
            name.value = data.fullName || "";
            form.closest("[data-profile-name]").querySelector("[data-name-value]").textContent =
                data.fullName || "Thêm họ tên";
            status.textContent = data.fullName ? "Đã lưu họ tên." : "Đã chuyển sang dùng tên đăng nhập.";
        } catch {
            status.textContent = "Chưa xác nhận được thay đổi. Vui lòng mở lại hồ sơ để kiểm tra.";
        } finally {
            name.readOnly = false;
            save.disabled = false;
        }
    });
    body.addEventListener("input", event => {
        if (event.target.matches("#profile-name"))
            event.target.form.querySelector("[data-name-feedback]").hidden = true;
    });
    trigger.addEventListener("click", async () => {
        body.textContent = "Đang tải thông tin…";
        dialog.showModal();
        dialog.scrollTop = 0;
        const request = new AbortController();
        dialog.addEventListener("close", () => request.abort(), { once: true });
        try {
            const response = await fetch(trigger.dataset.profileUrl, { cache: "no-store", signal: request.signal });
            if (response.redirected) {
                body.textContent = "Phiên đã hết hạn. Hãy tải lại trang để đăng nhập.";
                return;
            }
            if (!response.ok) throw new Error();
            const doc = new DOMParser().parseFromString(await response.text(), "text/html");
            const info = doc.querySelector("[data-profile-info]");
            if (!info) throw new Error();
            if (!request.signal.aborted) body.replaceChildren(info);
        } catch {
            if (!request.signal.aborted) body.textContent = "Chưa tải được thông tin. Vui lòng đóng và mở lại.";
        }
    });
})();

(() => {
    const gift = document.getElementById("registration-gift");
    const logout = document.getElementById("account-logout");
    if (!gift || !logout || !gift.showModal) return;

    // A redirect followed by fetch during sign-in never runs this script.
    let claimed = false;
    async function announce() {
        if (document.hidden) {
            document.addEventListener("visibilitychange", announce, { once: true });
            return;
        }
        const active = document.querySelector("dialog[open]");
        if (active) {
            active.addEventListener("close", announce, { once: true });
            return;
        }
        if (claimed) {
            gift.showModal();
            return;
        }
        try {
            const response = await fetch(gift.dataset.claimUrl, {
                method: "POST",
                body: new FormData(logout)
            });
            if (!response.ok || response.redirected || await response.json() !== true) return;
        } catch {
            return;
        }
        claimed = true;
        if (gift.isConnected) announce();
    }
    window.addEventListener("pagehide", () => gift.close());
    announce();
})();
