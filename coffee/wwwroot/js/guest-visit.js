(() => {
    const lock = "dua-hau-guest:" + location.origin;
    const {reset, token} = document.currentScript.dataset;
    if (!reset) {
        if (navigator.locks) {
            const lifetime = new Promise(resolve => window.addEventListener("pagehide", resolve, {once:true}));
            navigator.locks.request(lock, {mode:"shared"}, () => lifetime);
        }
        window.addEventListener("pageshow", event => {
            if (event.persisted) location.reload();
        });
        return;
    }

    async function enter() {
        const reload = performance.getEntriesByType("navigation")[0]?.type === "reload";
        const anotherTab = navigator.locks &&
            await navigator.locks.request(lock, {ifAvailable:true}, acquired => !acquired);
        if (!reload && !anotherTab) {
            const response = await fetch(reset, {
                method:"POST", headers:{"RequestVerificationToken":token}, redirect:"error"
            });
            if (!response.ok) throw new Error();
        }
        const destination = location.href;
        history.replaceState(null, "", reset);
        location.replace(destination);
    }
    enter().catch(() => {
        document.querySelector("p").textContent = "Không thể mở phiên mua hàng. Vui lòng thử lại.";
    });
})();
