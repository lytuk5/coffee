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
