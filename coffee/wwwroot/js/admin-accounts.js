(() => {
    const status = document.querySelector(".copy-feedback");
    let timer;
    function feedback(message) {
        clearTimeout(timer);
        status.textContent = message;
        status.hidden = false;
        timer = setTimeout(() => { status.hidden = true; }, 3500);
    }
    document.addEventListener("click", async event => {
        const button = event.target.closest("[data-copy-phone]");
        if (!button || button.disabled) return;
        const body = new FormData();
        body.set("id", button.dataset.copyPhone);
        body.set("__RequestVerificationToken", document.querySelector(".member-export [name=__RequestVerificationToken]").value);
        button.disabled = true;
        try {
            const response = await fetch(button.dataset.url, { method: "POST", body, redirect: "error" });
            const phone = (await response.text()).trim();
            if (!response.ok || !/^0[0-9]{9}$/.test(phone)) throw new Error();
            await navigator.clipboard.writeText(phone);
            feedback("Đã sao chép số điện thoại.");
        } catch {
            feedback("Không sao chép được. Mở Chi tiết để xem số điện thoại.");
        } finally {
            button.disabled = false;
        }
    });
    for (const field of document.querySelectorAll(".access-confirm textarea")) {
        field.addEventListener("input", () => field.setCustomValidity(
            field.value.trim() ? "" : "Vui lòng nhập lý do khóa."
        ));
    }
})();
