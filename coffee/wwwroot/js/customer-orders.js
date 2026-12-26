(() => {
    document.addEventListener("click", async event => {
            const button = event.target.closest("[data-copy]");
            if (!button) return;
            const label = button.querySelector("span");
            const original = label.dataset.original ??= label.textContent;
            try {
                await navigator.clipboard.writeText(button.dataset.copy);
                label.textContent = "Đã chép";
            } catch {
                window.prompt("Sao chép nội dung này", button.dataset.copy);
            }
            clearTimeout(button.copyTimer);
            button.copyTimer = setTimeout(() => label.textContent = original, 1600);
    });

    const sheet = document.querySelector(".pay-sheet");
    if (!sheet) return;
    const timer = sheet.querySelector("time");
    const status = sheet.querySelector(".pay-check");
    const original = status.textContent;
    const duration = Number(sheet.dataset.seconds) * 1000;
    const deadline = performance.now() + duration;
    const wallDeadline = Date.now() + duration;
    let leaving = false;
    const back = () => {
        if (leaving) return;
        leaving = true;
        sheet.querySelector(".pay-columns").hidden = true;
        clearInterval(interval);
        window.location.replace(sheet.dataset.back);
    };
    function tick() {
        const seconds = Math.max(0, Math.ceil(Math.min(deadline - performance.now(), wallDeadline - Date.now()) / 1000));
        timer.textContent = [Math.floor(seconds / 60), seconds % 60].map(n => String(n).padStart(2, "0")).join(":");
        if (!seconds) {
            sheet.querySelector(".pay-clock span").textContent = "Đã hết hạn. Không chuyển tiền.";
            back();
        }
    }
    const interval = setInterval(tick, 1000);
    window.addEventListener("account-ended", () => {
        leaving = true;
        clearInterval(interval);
    }, { once: true });
    tick();
    let pending = false;
    async function check() {
        if (leaving || document.hidden) return;
        tick();
        if (leaving || pending) return;
        pending = true;
        try {
            const response = await fetch(sheet.dataset.check, { cache: "no-store", signal: AbortSignal.timeout(8000) });
            if (response.status === 404) return back();
            if (!response.ok) throw new Error();
            const state = await response.json();
            if (!state.awaiting || state.expired) return back();
            status.textContent = original;
        } catch {
            status.textContent = "Chưa kiểm tra được. Đang thử lại…";
        } finally { pending = false; }
    }
    if (leaving) return;
    setInterval(check, 4000);
    document.addEventListener("visibilitychange", check);
    window.addEventListener("pageshow", event => { if (event.persisted) check(); });
})();
