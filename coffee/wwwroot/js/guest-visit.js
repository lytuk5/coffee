(() => {
    const lock = "dua-hau-guest:" + location.origin;
    const {reset, token} = document.currentScript.dataset;
    const marker = "coffee.guestTab";
    // No cart, identity or permissions in this short-lived navigation hint.
    function markNavigation() {
        document.cookie = "coffee.nav=1; Path=/; Max-Age=8; SameSite=Strict";
    }
    if (!reset) {
        document.cookie = "coffee.nav=; Path=/; Max-Age=0; SameSite=Strict";
        window.navigation?.addEventListener("navigate", event => {
            if (event.destination.sameDocument || event.downloadRequest != null) return;
            if (new URL(event.destination.url).origin === location.origin) markNavigation();
        });
        try { sessionStorage.setItem(marker, "open"); } catch { /* Storage disabled. */ }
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
        const navigation = performance.getEntriesByType("navigation")[0]?.type;
        const internal = document.currentScript.dataset.internal === "1" && navigation === "navigate";
        let sameTab = false;
        try { sameTab = navigation === "navigate" && sessionStorage.getItem(marker) === "open"; }
        catch { /* Fall back to the open-tab check. */ }
        const anotherTab = navigator.locks &&
            await navigator.locks.request(lock, {ifAvailable:true}, acquired => !acquired);
        if (navigation !== "reload" && !internal && !sameTab && !anotherTab) {
            try { sessionStorage.removeItem("coffee.menuDestination"); } catch { /* Storage disabled. */ }
            const response = await fetch(reset, {
                method:"POST", headers:{"RequestVerificationToken":token}, redirect:"error"
            });
            if (!response.ok) throw new Error();
        }
        markNavigation();
        if (typeof document.cookie === "string" && !document.cookie.split("; ").includes("coffee.nav=1"))
            throw new Error("Cookies disabled");
        const destination = location.href;
        history.replaceState(null, "", reset);
        location.replace(destination);
    }
    enter().catch(() => {
        document.querySelector("p").textContent = "Không thể mở phiên mua hàng. Hãy bật cookie cho trang này và thử lại.";
    });
})();
