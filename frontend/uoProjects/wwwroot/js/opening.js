(() => {
    const parameters = new URLSearchParams(location.search);
    const heading = document.getElementById("heading");
    const message = document.getElementById("message");
    const retry = document.getElementById("retry");
    if (parameters.get("kind") === "outlook") {
        document.title = "Opening Outlook · uoProjects";
        heading.textContent = "Opening Outlook…";
        message.textContent = "Your request is being saved before Outlook opens.";
        return;
    }
    const channelId = parameters.get("channel");
    if (!channelId) return;
    const channel = new BroadcastChannel(channelId);
    channel.onmessage = event => {
        if (event.data?.type !== "open-pdf") return;
        channel.close();
        const { endpoint, accessToken } = event.data;
        async function load() {
            retry.classList.add("hidden");
            heading.textContent = "Opening PDF…";
            message.textContent = "Preparing your private document link…";
            try {
                const response = await fetch(endpoint, {
                    headers: { Authorization: `Bearer ${accessToken}` },
                    credentials: "omit",
                    redirect: "error",
                    signal: AbortSignal.timeout(30000)
                });
                if (!response.ok) {
                    heading.textContent = "Could not open PDF";
                    if (response.status === 401) {
                        message.textContent = "Return to the app and sign in again, then reopen the document.";
                    } else if (response.status === 403 || response.status === 404) {
                        message.textContent = "This document is no longer available to you. Return to the app to check your files.";
                    } else {
                        message.textContent = "The document service is unavailable. Please try again.";
                        retry.classList.remove("hidden");
                    }
                    return;
                }
                const signed = await response.json();
                const url = new URL(signed.url);
                if (!['http:', 'https:'].includes(url.protocol)) throw new Error("Invalid document link");
                location.replace(url.href);
            } catch {
                heading.textContent = "Could not open PDF";
                message.textContent = "The document service could not be reached. Please try again.";
                retry.classList.remove("hidden");
            }
        }
        retry.addEventListener("click", load);
        load();
    };
    channel.postMessage({ type: "ready" });
})();
