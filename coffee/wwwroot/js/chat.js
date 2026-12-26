(function () {
    "use strict";

    const widget = document.querySelector("[data-cafe-chat]");
    if (!widget) return;

    const panel = widget.querySelector(".chat-panel");
    const launcher = widget.querySelector("[data-chat-open]");
    const minimize = widget.querySelector("[data-chat-minimize]");
    const announcement = widget.querySelector(".chat-announcement");
    const unread = widget.querySelector("[data-chat-unread]");
    const chatCount = widget.querySelector("[data-chat-count]");
    const picker = widget.querySelector("[data-chat-customer]");
    const status = widget.querySelector("[data-chat-status]");
    const list = widget.querySelector("[data-chat-messages]");
    const form = widget.querySelector("[data-chat-form]");
    const input = form.elements.message;
    const send = form.querySelector("button");
    const isAdmin = widget.dataset.role === "admin";
    // Account management and the audit log have their own header without a cart.
    const adminHeader = document.querySelector(".accounts-top, .audit-top");
    const cartLink = document.querySelector("#main-header .quick-cart");
    if (adminHeader) {
        adminHeader.append(launcher);
    } else if (cartLink && window.matchMedia) {
        const compact = window.matchMedia("(max-width: 768px)");
        const dock = () => {
            const focused = document.activeElement === launcher;
            if (compact.matches) cartLink.before(launcher);
            else widget.append(launcher);
            if (focused) launcher.focus({ preventScroll: true });
        };
        dock();
        compact.addEventListener?.("change", dock);
    }
    const timeFormat = new Intl.DateTimeFormat("vi-VN", {
        day: "2-digit", month: "2-digit", hour: "2-digit", minute: "2-digit"
    });

    launcher.addEventListener("click", () => {
        launcher.hidden = true;
        launcher.setAttribute("aria-expanded", "true");
        panel.hidden = false;
        if (window.signalR) {
            if (picker && unreadConversations.get(notifiedChat)?.size && notifiedChat !== selected &&
                conversations.has(notifiedChat) && connected && !sending) {
                picker.value = notifiedChat;
                picker.dispatchEvent(new Event("change"));
            } else {
                markRead();
                loadMessages();
            }
        }
        list.scrollTop = list.scrollHeight;
        if (!input.disabled) input.focus();
        else minimize.focus();
    });

    // Polling replaces order cards, including their contact buttons.
    document.addEventListener("click", event => {
        const button = event.target.closest("[data-contact-order]");
        if (!button) return;
        if (panel.hidden) launcher.click();
        if (!input.value.trim() || input.value === input.dataset.draft) {
            input.value = "Hỗ trợ đơn #" + button.dataset.contactOrder + " ";
            input.dataset.draft = input.value;
        }
        if (!input.disabled) input.focus();
    });

    minimize.addEventListener("click", () => {
        selectForDeletion(null);
        panel.hidden = true;
        launcher.hidden = false;
        launcher.setAttribute("aria-expanded", "false");
        launcher.focus({ preventScroll: true });
    });

    if (!window.signalR) {
        status.textContent = "Chưa thể tải trò chuyện. Vui lòng tải lại trang.";
        return;
    }

    const connection = new signalR.HubConnectionBuilder()
        .withUrl(widget.dataset.hub)
        .withAutomaticReconnect({ nextRetryDelayInMilliseconds: () => 3000 })
        .build();
    const messages = new Map();
    const expandedDates = new Set();
    const deletedMessages = new Set();
    const conversations = new Map();
    const drafts = new Map();
    const unreadConversations = new Map();
    let notifiedChat = null;
    let messageToDelete = null;
    let selected = null;
    let connected = false;
    let sending = false;
    let historyRequest = null;
    let conversationRefresh = null;
    let connectionVersion = 0;
    let inboxCursor = null;
    let catchingUp = false;
    const liveDuringSync = new Set();

    function updateUnread() {
        const count = [...unreadConversations.values()].reduce((total, ids) => total + ids.size, 0);
        if (isAdmin && !unreadConversations.get(notifiedChat)?.size) {
            notifiedChat = [...unreadConversations].find(([, ids]) => ids.size)?.[0] ?? null;
        }
        const sender = isAdmin ? conversations.get(notifiedChat) || "khách hàng" : "Dưa Hấu Coffee";
        const message = count ? `${count} tin chưa đọc. Tin mới từ ${sender}` : "";
        if (announcement.textContent !== message) announcement.textContent = message;
        launcher.title = message || "Mở trò chuyện";
        unread.hidden = count === 0;
        unread.textContent = count > 99 ? "99+" : String(count);
        chatCount.hidden = count === 0;
        chatCount.textContent = unread.textContent;
        launcher.setAttribute("aria-label", count ? `Mở trò chuyện, ${count} tin chưa đọc` : "Mở trò chuyện");
    }

    function markRead() {
        unreadConversations.delete(isAdmin ? selected : null);
        updateUnread();
        if (isAdmin) renderConversations();
    }

    function selectForDeletion(id) {
        messageToDelete = id;
        list.classList.toggle("chat-selecting", id !== null);
        list.querySelectorAll(".chat-message").forEach(item => {
            const active = item.dataset.messageId === String(id);
            item.classList.toggle("chat-selected", active);
            const remove = item.querySelector(".chat-delete");
            if (remove) remove.hidden = !active;
        });
    }

    panel.addEventListener("click", event => {
        if (!event.target.closest(".chat-selected")) selectForDeletion(null);
    });

    panel.addEventListener("keydown", event => {
        if (event.key !== "Escape" || messageToDelete === null) return;
        event.preventDefault();
        const trigger = list.querySelector(".chat-selected .chat-message-text");
        selectForDeletion(null);
        trigger?.focus();
    });

    function watchLongPress(button, id) {
        let timer;
        let origin;
        let held = false;
        const cancel = () => {
            clearTimeout(timer);
            origin = null;
        };

        button.addEventListener("pointerdown", event => {
            if (event.button !== 0) return;
            held = false;
            origin = { x: event.clientX, y: event.clientY };
            timer = setTimeout(() => {
                held = true;
                selectForDeletion(id);
            }, 500);
        });
        button.addEventListener("pointermove", event => {
            if (origin && Math.hypot(event.clientX - origin.x, event.clientY - origin.y) > 10)
                cancel();
        });
        ["pointerup", "pointercancel", "pointerleave"].forEach(name => button.addEventListener(name, cancel));
        button.addEventListener("contextmenu", event => {
            event.preventDefault();
            cancel();
            selectForDeletion(id);
        });
        button.addEventListener("click", event => {
            if (!held) return;
            event.stopImmediatePropagation();
            held = false;
        }, { capture: true });
    }

    function updateControls() {
        if (picker) picker.disabled = !connected || conversations.size === 0 || sending;
        input.disabled = !connected || sending || (isAdmin && !selected);
        send.disabled = input.disabled;
    }

    function renderConversations() {
        const options = [new Option(conversations.size ? "Chọn khách hàng" : "Chưa có cuộc trò chuyện", "")];
        for (const [id, name] of conversations) {
            const count = unreadConversations.get(id)?.size ?? 0;
            options.push(new Option(count ? `${name} (${count})` : name, id));
        }
        picker.replaceChildren(...options);
        if (selected && !conversations.has(selected)) {
            selected = null;
            historyRequest = null;
            input.value = "";
            messages.clear();
            displayMessages([]);
        }
        picker.value = selected || "";
        updateControls();
    }

    async function loadConversations() {
        const arrivals = new Map();
        conversationRefresh = arrivals;
        try {
            const entries = await connection.invoke("GetConversations");
            if (conversationRefresh !== arrivals) return;

            conversations.clear();
            entries.forEach(entry => conversations.set(entry.customerId, entry.userName));
            arrivals.forEach((name, id) => conversations.set(id, name));
            // A different tab may delete the last message while this client is offline.
            for (const id of unreadConversations.keys()) {
                if (!conversations.has(id)) unreadConversations.delete(id);
            }
            updateUnread();
            renderConversations();
        } finally {
            if (conversationRefresh === arrivals) conversationRefresh = null;
        }
    }

    function displayMessages(incoming, scrollToEnd = false) {
        const wasAtEnd = list.scrollHeight - list.scrollTop - list.clientHeight < 40;
        const oldTop = list.scrollTop;
        incoming.forEach(message => {
            if (!deletedMessages.has(message.id)) messages.set(message.id, message);
        });
        const ordered = Array.from(messages.values()).sort((a, b) => a.id - b.id);
        const removed = ordered.splice(0, Math.max(0, ordered.length - 100));
        removed.forEach(message => {
            messages.delete(message.id);
            expandedDates.delete(message.id);
        });

        list.replaceChildren(...ordered.map((message) => {
            const row = document.createElement("li");
            row.className = "chat-message-row";
            const item = document.createElement("div");
            item.dataset.messageId = message.id;
            item.className = message.fromAdmin === isAdmin ? "chat-message chat-own" : "chat-message";

            const text = document.createElement("button");
            text.type = "button";
            text.className = "chat-message-text";
            text.textContent = message.text;
            const time = document.createElement("time");
            time.dateTime = message.sentAt;
            time.textContent = timeFormat.format(new Date(message.sentAt));
            time.hidden = !expandedDates.has(message.id);
            text.setAttribute("aria-expanded", String(!time.hidden));
            text.addEventListener("click", () => {
                time.hidden = !time.hidden;
                text.setAttribute("aria-expanded", String(!time.hidden));
                if (time.hidden) expandedDates.delete(message.id);
                else expandedDates.add(message.id);
            });
            item.append(text);
            if (isAdmin && !message.fromAdmin) {
                watchLongPress(text, message.id);
                text.setAttribute("aria-keyshortcuts", "Delete");
                text.title = "Nhấn giữ hoặc nhấn phím Delete để hiện nút xóa";
                const remove = document.createElement("button");
                remove.type = "button";
                remove.className = "chat-delete";
                remove.textContent = "Xóa";
                remove.setAttribute("aria-label", "Xóa tin nhắn của khách");
                remove.disabled = !connected;
                remove.addEventListener("click", async () => {
                    if (!connected || !window.confirm("Xóa vĩnh viễn tin nhắn này?")) return;
                    remove.disabled = true;
                    try {
                        if (!await connection.invoke("DeleteCustomerMessage", message.customerAccountId, message.id))
                            removeMessage(message.customerAccountId, message.id);
                    } catch {
                        status.textContent = "Chưa thể xóa tin nhắn. Vui lòng thử lại.";
                    } finally {
                        remove.disabled = !connected;
                    }
                });
                text.addEventListener("keydown", event => {
                    if (event.key !== "Delete" || !connected) return;
                    event.preventDefault();
                    selectForDeletion(message.id);
                    remove.focus();
                });
                item.append(remove);
            }
            row.append(time, item);
            return row;
        }));

        selectForDeletion(messages.has(messageToDelete) ? messageToDelete : null);
        list.scrollTop = scrollToEnd || wasAtEnd ? list.scrollHeight : oldTop;
    }

    async function loadMessages() {
        if (!connected || panel.hidden || historyRequest || (isAdmin && !selected)) return;

        // Keep this marker after success so reopening this conversation reuses its history.
        const request = {};
        historyRequest = request;
        try {
            const history = await connection.invoke("GetMessages", selected);
            if (historyRequest === request) {
                if (status.textContent === "Chưa thể tải tin nhắn.") status.textContent = "";
                displayMessages(history, true);
            }
        } catch {
            if (historyRequest !== request) return;
            historyRequest = null;
            if (connected) status.textContent = "Chưa thể tải tin nhắn.";
        }
    }

    if (picker) {
        picker.addEventListener("change", () => {
            const customer = picker.value || null;
            if (selected === customer) return;

            if (selected) drafts.set(selected, input.value);
            selected = customer;
            historyRequest = null;
            input.value = drafts.get(selected) || "";
            markRead();
            messages.clear();
            displayMessages([]);
            renderConversations();
            status.textContent = "";
            loadMessages();
        });
    }

    connection.on("NewOrder", id => window.dispatchEvent(new CustomEvent("order-arrived", { detail: id })));
    function recordUnread(message) {
        const key = isAdmin ? message.customerAccountId : null;
        if ((!panel.hidden && (!isAdmin || selected === key)) || deletedMessages.has(message.id)) return;
        if (!unreadConversations.has(key)) unreadConversations.set(key, new Set());
        const ids = unreadConversations.get(key);
        if (ids.has(message.id)) return;
        ids.add(message.id);
        notifiedChat = key;
    }

    connection.on("MessageReceived", (message, senderName) => {
        const inCurrentChat = !isAdmin || selected === message.customerAccountId;
        const isIncoming = message.fromAdmin !== isAdmin;
        if (isAdmin && isIncoming && senderName) {
            conversationRefresh?.set(message.customerAccountId, senderName);
            if (!conversations.has(message.customerAccountId))
                conversations.set(message.customerAccountId, senderName);
        }

        if (isIncoming) {
            if (catchingUp) liveDuringSync.add(message.id);
            else inboxCursor = Math.max(inboxCursor ?? 0, message.id);
            recordUnread(message);
            updateUnread();
        }

        if (inCurrentChat) displayMessages([message]);
        if (isAdmin && isIncoming) {
            if (conversations.has(message.customerAccountId)) renderConversations();
            else loadConversations().catch(() => {
                if (connected) status.textContent = "Chưa thể tải danh sách khách.";
            });
        }
    });

    function removeMessage(customerId, messageId) {
        deletedMessages.add(messageId);
        expandedDates.delete(messageId);
        unreadConversations.get(isAdmin ? customerId : null)?.delete(messageId);
        updateUnread();
        const restoreFocus = list.contains(document.activeElement) &&
            document.activeElement.closest(".chat-message")?.dataset.messageId === String(messageId);
        if (messages.delete(messageId)) displayMessages([]);
        if (restoreFocus) (picker || input).focus();
        if (isAdmin) loadConversations().catch(() => {
            if (connected) status.textContent = "Chưa thể tải danh sách khách.";
        });
    }

    connection.on("MessageDeleted", removeMessage);

    form.addEventListener("submit", async (event) => {
        event.preventDefault();
        const text = input.value.trim();
        if (!text || input.disabled) return;

        sending = true;
        updateControls();
        status.textContent = "";
        try {
            const currentMessage = await connection.invoke("SendMessage", selected, text);
            displayMessages([currentMessage], true);
            input.value = "";
        } catch {
            status.textContent = "Chưa thể gửi tin nhắn. Vui lòng thử lại.";
        } finally {
            sending = false;
            updateControls();
            if (!panel.hidden && !input.disabled) input.focus();
        }
    });

    async function reconcileUnread(version) {
        // Preserve new arrivals and changes made by opening a chat during this request.
        const snapshot = Array.from(unreadConversations, ([key, ids]) =>
            Array.from(ids, id => ({ key, id }))).flat();
        for (let offset = 0; offset < snapshot.length; offset += 100) {
            const batch = snapshot.slice(offset, offset + 100);
            const existing = new Set(await connection.invoke("ExistingIncomingMessages", batch.map(item => item.id)));
            if (!connected || version !== connectionVersion) return;
            for (const { key, id } of batch) {
                const current = unreadConversations.get(key);
                if (!current || existing.has(id)) continue;
                current.delete(id);
                if (!current.size) unreadConversations.delete(key);
            }
        }
        if (snapshot.length) {
            updateUnread();
            if (isAdmin) renderConversations();
        }
    }

    async function syncInbox(version) {
        let page;
        do {
            page = await connection.invoke("IncomingSince", inboxCursor);
            if (version !== connectionVersion) return;
            for (const entry of page.entries) {
                if (!liveDuringSync.has(entry.id)) recordUnread(entry);
            }
            inboxCursor = page.cursor;
        } while (page.entries.length === 100);
        for (const id of liveDuringSync) inboxCursor = Math.max(inboxCursor, id);
        liveDuringSync.clear();
        catchingUp = false;
        updateUnread();
        if (isAdmin) renderConversations();
    }

    async function restoreChat() {
        const version = ++connectionVersion;
        catchingUp = true;
        connected = true;
        updateControls();
        status.textContent = "";
        try {
            if (isAdmin) await loadConversations();
        } catch {
            if (connected) status.textContent = "Chưa thể tải danh sách khách.";
        }
        if (version !== connectionVersion) return;
        loadMessages();
        try {
            await reconcileUnread(version);
            if (version !== connectionVersion) return;
            await syncInbox(version);
        } catch {
            if (connected && version === connectionVersion && !status.textContent)
                status.textContent = "Chưa cập nhật được số tin chưa đọc.";
            if (connected && version === connectionVersion) {
                setTimeout(() => {
                    if (version === connectionVersion && connected) restoreChat();
                }, 5000);
            }
        }
    }

    function disconnectChat(message) {
        connectionVersion++;
        connected = false;
        historyRequest = null;
        conversationRefresh = null;
        messages.clear();
        deletedMessages.clear();
        displayMessages([]);
        status.textContent = message;
        updateControls();
    }

    const checkAccount = () => window.dispatchEvent(new Event("account-check"));
    window.addEventListener("account-ended", () => connection.stop(), { once: true });

    connection.onreconnecting(() => {
        checkAccount();
        disconnectChat("Đang kết nối lại…");
    });

    connection.onreconnected(() => {
        checkAccount();
        return restoreChat();
    });

    async function connect() {
        if (document.body.dataset.accountChanged) return;
        try {
            await connection.start();
            checkAccount();
            await restoreChat();
        } catch {
            status.textContent = "Đang chờ kết nối…";
            setTimeout(connect, 3000);
        }
    }

    connection.onclose(() => {
        if (document.body.dataset.accountChanged) return;
        checkAccount();
        disconnectChat("Đã mất kết nối. Đang kết nối lại…");
        setTimeout(connect, 3000);
    });

    connect();
}());
