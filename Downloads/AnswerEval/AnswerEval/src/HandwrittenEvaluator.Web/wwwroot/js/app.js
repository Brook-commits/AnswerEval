window.appInterop = {
    download: function (filename, mime, content) {
        const blob = new Blob([content], { type: mime + ";charset=utf-8" });
        const url = URL.createObjectURL(blob);
        const a = document.createElement("a");
        a.href = url;
        a.download = filename;
        document.body.appendChild(a);
        a.click();
        a.remove();
        setTimeout(() => URL.revokeObjectURL(url), 1000);
    },
    storageGet: function (key) {
        try { return window.localStorage.getItem(key); } catch { return null; }
    },
    storageSet: function (key, value) {
        try { window.localStorage.setItem(key, value); } catch { /* ignore */ }
    },
    storageRemove: function (key) {
        try { window.localStorage.removeItem(key); } catch { /* ignore */ }
    }
};
