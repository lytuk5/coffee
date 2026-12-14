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
