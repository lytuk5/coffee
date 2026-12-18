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
    const deadline = performance.now() + Number(sheet.dataset.seconds) * 1000;
    const back = () => window.location.replace(sheet.dataset.back);
    function tick() {
        const seconds = Math.max(0, Math.ceil((deadline - performance.now()) / 1000));
        timer.textContent = [Math.floor(seconds / 60), seconds % 60].map(n => String(n).padStart(2, "0")).join(":");
        if (!seconds) {
            sheet.querySelector(".pay-columns").hidden = true;
            sheet.querySelector(".pay-clock span").textContent = "Đã hết hạn. Không chuyển tiền.";
            clearInterval(interval);
            back();
        }
    }
    const interval = setInterval(tick, 1000);
    tick();
    let pending = false;
    async function check() {
        if (pending || document.hidden) return;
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
    setInterval(check, 4000);
    document.addEventListener("visibilitychange", check);
    window.addEventListener("pageshow", event => { if (event.persisted) check(); });
})();
