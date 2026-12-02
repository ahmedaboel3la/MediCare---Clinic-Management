// T18 – Notification bell + real-time toasts.
// 1) On page load: GET /Notifications/Recent -> fill the bell list and the unread badge.
// 2) Connect to the SignalR hub; on "notificationReceived" -> add to the list, update the badge, show a toast.
// 3) Clicking a notification (or "Mark all as read") -> POST, then update the badge.
(function () {
    "use strict";
    const t = window.mcT || function (k) { var a = arguments; return String(k).replace(/\{(\d+)\}/g, function (m, i) { return a[+i + 1]; }); };

    const root = document.getElementById("mc-notifications");
    if (!root) return;   // anonymous user: the partial rendered nothing

    const list = root.querySelector("[data-notif-list]");
    const empty = root.querySelector("[data-notif-empty]");
    const badge = root.querySelector("[data-notif-count]");
    const markAllButton = root.querySelector("[data-notif-mark-all]");
    const toasts = document.querySelector("[data-notif-toasts]");
    const token = root.querySelector("[data-notif-token] input[name='__RequestVerificationToken']")?.value;

    // ---------- UI helpers ----------

    function setUnread(count) {
        badge.textContent = count > 9 ? "9+" : String(count);
        badge.hidden = count <= 0;
        root.querySelector("[data-notif-button]")
            .setAttribute("aria-label", count > 0 ? t("Notifications, {0} unread", count) : t("Notifications"));
    }

    function timeAgo(iso) {
        // The server sends UTC without "Z"; add it so the browser converts to local time.
        const date = new Date(/[zZ]|[+-]\d\d:\d\d$/.test(iso) ? iso : iso + "Z");
        const seconds = Math.max(0, (Date.now() - date.getTime()) / 1000);
        if (seconds < 60) return t("just now");
        if (seconds < 3600) return t("{0} min ago", Math.floor(seconds / 60));
        if (seconds < 86400) return t("{0} h ago", Math.floor(seconds / 3600));
        return date.toLocaleDateString(window.mcLocale);
    }

    // Built with textContent (never innerHTML) so a message can't inject HTML.
    function renderItem(n) {
        const li = document.createElement("li");
        li.className = "mc-notif-item" + (n.isRead ? "" : " unread");
        li.dataset.id = n.id;
        li.tabIndex = 0;
        li.setAttribute("role", "button");

        const title = document.createElement("div");
        title.className = "mc-notif-title";
        title.textContent = n.title;

        const message = document.createElement("div");
        message.className = "mc-notif-message";
        message.textContent = n.message;

        const time = document.createElement("div");
        time.className = "mc-notif-time";
        time.textContent = timeAgo(n.createdAt);

        li.append(title, message, time);
        return li;
    }

    function refreshEmptyState() {
        empty.hidden = list.children.length > 0;
    }

    function showToast(n) {
        const toast = document.createElement("div");
        toast.className = "toast";
        toast.setAttribute("role", "status");
        toast.setAttribute("aria-live", "polite");

        const header = document.createElement("div");
        header.className = "toast-header";
        const strong = document.createElement("strong");
        strong.className = "me-auto";
        strong.textContent = n.title;
        const close = document.createElement("button");
        close.type = "button";
        close.className = "btn-close";
        close.setAttribute("data-bs-dismiss", "toast");
        close.setAttribute("aria-label", t("Close"));
        header.append(strong, close);

        const body = document.createElement("div");
        body.className = "toast-body";
        body.textContent = n.message;

        toast.append(header, body);
        toasts.append(toast);

        const instance = bootstrap.Toast.getOrCreateInstance(toast, { delay: 6000 });
        toast.addEventListener("hidden.bs.toast", () => toast.remove());
        instance.show();
    }

    async function post(url) {
        const response = await fetch(url, {
            method: "POST",
            headers: { "RequestVerificationToken": token }
        });
        if (!response.ok) throw new Error(`POST ${url} failed: ${response.status}`);
        return response.json();
    }

    // ---------- Load the latest notifications ----------

    async function loadRecent() {
        const response = await fetch(root.dataset.recentUrl, { headers: { "Accept": "application/json" } });
        if (!response.ok) return;
        const data = await response.json();
        list.replaceChildren(...data.items.map(renderItem));
        setUnread(data.unreadCount);
        refreshEmptyState();
    }

    // ---------- Mark as read ----------

    async function markRead(li) {
        if (!li.classList.contains("unread")) return;
        const data = await post(`${root.dataset.markReadUrl}/${li.dataset.id}`);
        li.classList.remove("unread");
        setUnread(data.unreadCount);
    }

    list.addEventListener("click", e => {
        const li = e.target.closest(".mc-notif-item");
        if (li) markRead(li).catch(console.error);
    });
    list.addEventListener("keydown", e => {
        const li = e.target.closest(".mc-notif-item");
        if (li && (e.key === "Enter" || e.key === " ")) {
            e.preventDefault();
            markRead(li).catch(console.error);
        }
    });

    markAllButton.addEventListener("click", async () => {
        try {
            const data = await post(root.dataset.markAllUrl);
            list.querySelectorAll(".mc-notif-item.unread").forEach(li => li.classList.remove("unread"));
            setUnread(data.unreadCount);
        } catch (err) {
            console.error(err);
        }
    });

    // ---------- Real time (SignalR) ----------

    function connect() {
        if (!window.signalR) {
            console.warn("SignalR client not loaded; notifications will appear after a refresh.");
            return;
        }

        const connection = new signalR.HubConnectionBuilder()
            .withUrl(root.dataset.hubUrl)
            .withAutomaticReconnect()          // retries after 0, 2, 10, 30 seconds
            .configureLogging(signalR.LogLevel.Warning)
            .build();

        connection.on("notificationReceived", ({ notification, unreadCount }) => {
            list.prepend(renderItem(notification));
            while (list.children.length > 10) list.lastElementChild.remove();
            refreshEmptyState();
            setUnread(unreadCount);
            showToast(notification);
        });

        // After a reconnect we may have missed messages: reload the list.
        connection.onreconnected(() => loadRecent().catch(console.error));

        connection.start().catch(err => console.error("SignalR connection failed:", err));
        window.mcNotificationConnection = connection;   // handy for debugging in the console
    }

    loadRecent().catch(console.error);
    connect();
})();
