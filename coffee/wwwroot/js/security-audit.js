(() => {
    "use strict";
    const root = document.querySelector(".audit");
    const get = selector => root.querySelector(selector);
    const search = get("#audit-q");
    const fullHint = search.placeholder;
    const compact = window.matchMedia("(max-width: 960px)");
    function updateHint() {
        search.placeholder = compact.matches ? "Tìm trong nhật ký…" : fullHint;
    }
    compact.addEventListener("change", updateHint);
    updateHint();
    const actor = get("#audit-actor");
    const action = get("#audit-action");
    const outcome = get("#audit-outcome");
    const limit = get("#audit-limit");
    const dates = get("#audit-dates");
    const { from, to } = dates.querySelector("form").elements;
    const range = get("#audit-range span");
    const defaultRange = range.textContent;
    const detail = get("#audit-detail");
    const nav = get("nav");
    const normalize = value => value.toLowerCase().normalize("NFD").replace(/\p{M}/gu, "").replaceAll("đ", "d");
    const displayDate = value => value.split("-").reverse().join("/");
    const records = Array.from(root.querySelectorAll("tbody tr"), tr => {
        const input = tr.querySelector("input");
        const who = tr.querySelector("bdi").textContent;
        const activity = tr.querySelector("code").textContent;
        const result = tr.querySelector(".audit-result").textContent;
        const time = tr.querySelector("time").textContent;
        const full = tr.dataset.activity;
        const words = normalize([who, full, result, time].join(" "));
        tr.querySelector(".audit-view").addEventListener("click", () => {
            const fields = [input.value, time, who, full, result];
            detail.querySelectorAll("dd").forEach((cell, i) => { cell.textContent = fields[i]; });
            detail.showModal();
        });
        return { tr, input, who, activity, result, words, day: tr.dataset.day };
    });
    let startDay = "", endDay = "", page = 1;

    function render(newPage = 1) {
        const text = normalize(search.value.trim());
        const active = text || actor.value || action.value || outcome.value || startDay || endDay;
        const size = Number(limit.value);
        let total = 0;
        for (const item of records) {
            const match = item.words.includes(text) &&
                (!actor.value || item.who === actor.value) &&
                (!action.value || item.activity === action.value) &&
                (!outcome.value || item.result === outcome.value) &&
                (!startDay || item.day >= startDay) && (!endDay || item.day <= endDay);
            // Submit the filtered IDs to Excel independent of the current page.
            item.input.disabled = !match;
            if (match) total++;
        }
        const pages = Math.max(1, Math.ceil(total / size));
        page = Math.min(pages, Math.max(1, newPage));
        const start = (page - 1) * size;
        const end = Math.min(start + size, total);
        let index = 0;
        for (const { tr, input } of records) {
            tr.hidden = input.disabled || index < start || index >= end;
            if (!input.disabled) index++;
        }
        get(".audit-filter-info").hidden = !active;
        get(".audit-filter-info span").textContent = total + " bản ghi phù hợp";
        get(".audit-empty").hidden = total > 0;
        get("#audit-export button").disabled = !total;
        get("#audit-count").textContent = total ? "Hiển thị " + (start + 1) + "–" + end + " trong " + total + " bản ghi" : "0 bản ghi";
        nav.replaceChildren();
        if (pages === 1) return;
        function button(value, label, caption) {
            const element = document.createElement("button");
            element.type = "button";
            element.textContent = label;
            element.setAttribute("aria-label", caption);
            element.disabled = value < 1 || value > pages;
            if (value === page) element.setAttribute("aria-current", "page");
            element.addEventListener("click", () => {
                render(value);
                nav.querySelector("[aria-current]").focus({ preventScroll: true });
                if (get(".audit-panel").getBoundingClientRect().top < 0)
                    get(".audit-panel").scrollIntoView({ block: "start" });
            });
            nav.append(element);
        }
        button(page - 1, "«", "Trang trước");
        for (let n = 1; n <= pages; n++) {
            if (n === 1 || n === pages || Math.abs(n - page) <= 1 ||
                (page <= 3 && n <= 4) || (page >= pages - 2 && n >= pages - 3)) {
                button(n, String(n), "Trang " + n);
            } else if (nav.lastElementChild.tagName !== "SPAN") {
                const gap = document.createElement("span");
                gap.textContent = "…";
                nav.append(gap);
            }
        }
        button(page + 1, "»", "Trang sau");
    }

    function applyDates(first, last) {
        startDay = first;
        endDay = last;
        range.textContent = first && last ? (first === last ? displayDate(first) : displayDate(first) + " – " + displayDate(last))
            : first ? "Từ " + displayDate(first) : last ? "Đến " + displayDate(last) : defaultRange;
        dates.close();
        render();
    }
    get("#audit-range").addEventListener("click", () => {
        from.value = startDay;
        to.value = endDay;
        to.setCustomValidity("");
        dates.showModal();
    });
    dates.addEventListener("input", () => to.setCustomValidity(""));
    dates.querySelector("form").addEventListener("submit", e => {
        e.preventDefault();
        if (from.value && to.value && from.value > to.value) {
            to.setCustomValidity("Ngày kết thúc phải từ ngày bắt đầu trở đi.");
            to.reportValidity();
            return;
        }
        applyDates(from.value, to.value);
    });
    for (const preset of dates.querySelectorAll("[data-days]")) {
        preset.addEventListener("click", () => {
            const days = Number(preset.dataset.days);
            const today = root.dataset.today;
            const first = new Date(today + "T00:00:00Z");
            first.setUTCDate(first.getUTCDate() - days + 1);
            applyDates(days ? first.toISOString().slice(0, 10) : "", days ? today : "");
        });
    }
    for (const close of root.querySelectorAll("[data-close]"))
        close.addEventListener("click", () => close.closest("dialog").close());
    for (const select of [actor, action, outcome, limit])
        select.addEventListener("change", () => render());
    search.addEventListener("input", () => render());
    get("#audit-clear").addEventListener("click", () => {
        search.value = actor.value = action.value = outcome.value = "";
        applyDates("", "");
        search.focus();
    });
    get("#audit-refresh").addEventListener("click", () => location.reload());
    render();
})();
