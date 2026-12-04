window.pulseApp = (function () {
    let eventSource = null;

    function getStorage(key) {
        try {
            return window.localStorage.getItem(key);
        } catch {
            return null;
        }
    }

    function setStorage(key, value) {
        try {
            window.localStorage.setItem(key, value);
        } catch {
            // Ignore storage quota or private-mode restrictions
        }
    }

    function applyTheme(themeId, density) {
        const root = document.documentElement;
        root.setAttribute("data-theme", themeId || "midnight-pulse");
        root.setAttribute("data-density", density || "comfortable");

        const bg = getComputedStyle(root).getPropertyValue("--bg-canvas").trim();
        const themeMeta = document.querySelector('meta[name="theme-color"]');
        if (themeMeta && bg) {
            themeMeta.setAttribute("content", bg);
        }
    }

    async function toggleFullscreen() {
        try {
            if (!document.fullscreenElement) {
                if (document.documentElement.requestFullscreen) {
                    await document.documentElement.requestFullscreen();
                    return true;
                }
                return false;
            } else {
                if (document.exitFullscreen) {
                    await document.exitFullscreen();
                }
                return false;
            }
        } catch {
            return false;
        }
    }

    function startEvents(url, dotNetRef) {
        stopEvents();
        eventSource = new EventSource(url);

        eventSource.onopen = () => {
            dotNetRef.invokeMethodAsync("OnStreamOpen");
        };

        eventSource.onerror = () => {
            dotNetRef.invokeMethodAsync("OnStreamError");
        };

        eventSource.addEventListener("snapshot", (event) => {
            dotNetRef.invokeMethodAsync("OnSnapshotReceived", event.data);
        });

        eventSource.addEventListener("device-updated", (event) => {
            dotNetRef.invokeMethodAsync("OnDeviceUpdated", event.data);
        });
    }

    function stopEvents() {
        if (eventSource) {
            eventSource.close();
            eventSource = null;
        }
    }

    return {
        getStorage,
        setStorage,
        applyTheme,
        toggleFullscreen,
        startEvents,
        stopEvents
    };
})();
