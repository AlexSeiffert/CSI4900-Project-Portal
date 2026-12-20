window.requestOutlook = (() => {
    const windows = new Map();
    let confirmationTarget = null;
    let outlookPending = false;
    let leftApp = false;
    function scrollToConfirmation() {
        if (!outlookPending || !leftApp || document.hidden || !confirmationTarget) return;
        const target = document.getElementById(confirmationTarget);
        if (!target) return;
        window.scrollTo({ top: document.documentElement.scrollHeight, behavior: matchMedia("(prefers-reduced-motion: reduce)").matches ? "auto" : "smooth" });
        target.focus({ preventScroll: true });
        leftApp = false;
    }
    window.addEventListener("blur", () => { if (outlookPending) leftApp = true; });
    function returnedToApp() {
        if (outlookPending) leftApp = true;
        scrollToConfirmation();
    }
    window.addEventListener("focus", returnedToApp);
    document.addEventListener("visibilitychange", () => {
        if (document.hidden && outlookPending) leftApp = true;
        else returnedToApp();
    });
    return {
        requestKey(key) {
            let value = sessionStorage.getItem(key);
            if (!value) {
                value = crypto.randomUUID();
                sessionStorage.setItem(key, value);
            }
            return value;
        },
        clearRequestKey(key) { sessionStorage.removeItem(key); },
        watchConfirmation(id) {
            confirmationTarget = id;
            scrollToConfirmation();
        },
        clearConfirmation() {
            confirmationTarget = null;
            outlookPending = false;
            leftApp = false;
        },
        openPdf(endpoint, accessToken) {
            const channelId = `pdf-${crypto.randomUUID()}`;
            const channel = new BroadcastChannel(channelId);
            const timeout = setTimeout(() => channel.close(), 30000);
            channel.onmessage = event => {
                if (event.data?.type !== "ready") return;
                clearTimeout(timeout);
                channel.postMessage({ type: "open-pdf", endpoint, accessToken });
                channel.close();
            };
            const loading = new URL("opening.html", document.baseURI);
            loading.searchParams.set("channel", channelId);
            const tab = window.open(loading.href, "_blank");
            if (!tab) { clearTimeout(timeout); channel.close(); return false; }
            tab.opener = null;
            return true;
        },
        open(kind = "file") {
            if (kind === "outlook") { outlookPending = true; leftApp = false; }
            const loading = new URL("opening.html", document.baseURI);
            loading.searchParams.set("kind", kind === "outlook" ? "outlook" : "file");
            const tab = window.open(loading.href, "_blank");
            if (!tab) return null;
            tab.opener = null;
            const id = crypto.randomUUID();
            windows.set(id, tab);
            return id;
        },
        navigate(id, url, storageKey = null) {
            if (storageKey) sessionStorage.removeItem(storageKey);
            const tab = windows.get(id);
            if (!tab || tab.closed) return false;
            tab.location.replace(url);
            windows.delete(id);
            return true;
        },
        close(id) {
            windows.get(id)?.close();
            windows.delete(id);
        },
        copy(text) { return navigator.clipboard.writeText(text); }
    };
})();
