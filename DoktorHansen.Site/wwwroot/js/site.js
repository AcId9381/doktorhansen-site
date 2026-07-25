// Tailwind toast: showToast(message, { type: "success" | "error" | "info", delayMs })
window.showToast = function (message, opts = {}) {
    const { type = "success", delayMs = 3000 } = opts;
    const region = ensureToastRegion();

    const palette = {
        success: "bg-emerald-600 text-white",
        error:   "bg-rose-600 text-white",
        info:    "bg-sky-600 text-white",
    };

    const toast = document.createElement("div");
    toast.className = `
    pointer-events-auto w-80 rounded-xl shadow-lg ring-1 ring-black/10
    ${palette[type] || palette.success}
    transition transform duration-200 ease-out
    opacity-0 translate-y-2
  `.replace(/\s+/g, " ").trim();

    toast.innerHTML = `<div class="px-4 py-3 text-sm">${escapeHtml(message)}</div>`;
    region.appendChild(toast);

    requestAnimationFrame(() => {
        toast.classList.remove("opacity-0","translate-y-2");
        toast.classList.add("opacity-100","translate-y-0");
    });

    const remove = () => {
        toast.classList.remove("opacity-100","translate-y-0");
        toast.classList.add("opacity-0","translate-y-2");
        setTimeout(() => toast.remove(), 200);
    };
    const timeout = setTimeout(remove, delayMs);
    toast.addEventListener("click", () => { clearTimeout(timeout); remove(); });
};

function ensureToastRegion() {
    let region = document.getElementById("toast-region");
    if (!region) {
        region = document.createElement("div");
        region.id = "toast-region";
        region.className = "fixed bottom-4 right-4 z-50 space-y-2";
        document.body.appendChild(region);
    }
    return region;
}

function escapeHtml(str) {
    return String(str)
        .replaceAll("&","&amp;").replaceAll("<","&lt;").replaceAll(">","&gt;")
        .replaceAll('"',"&quot;").replaceAll("'","&#039;");
}

function copyFromTextarea(id) {
    const el = document.getElementById(id);
    if (!el) return;
    const text = (el.value ?? "").trimEnd();
    navigator.clipboard.writeText(text).then(() => {
        window.showToast?.("Copied to clipboard", { type: "success" });
    }).catch(err => {
        console.error("Copy failed:", err);
        window.showToast?.("Failed to copy", { type: "error" });
    });
}

// Theming: two independent axes — family (footer picker) and mode (header toggle).
// data-theme = `${family}-${mode}`; the `dark` class follows mode. The anti-FOUC
// bootstrap in _ThemeBootstrap.cshtml sets the initial values before first paint.
const THEME_FAMILIES = ["solarized", "gruvbox", "catppuccin", "everforest"];
const DEFAULT_FAMILY = "solarized";

function currentThemeMode() {
    return (document.documentElement.dataset.theme || "").endsWith("-dark") ? "dark" : "light";
}

function currentThemeFamily() {
    const family = (document.documentElement.dataset.theme || "").replace(/-(light|dark)$/, "");
    return THEME_FAMILIES.includes(family) ? family : DEFAULT_FAMILY;
}

function applyTheme(family, mode) {
    const html = document.documentElement;
    html.dataset.theme = `${family}-${mode}`;
    html.classList.toggle("dark", mode === "dark");
    localStorage.setItem("themeFamily", family);
    localStorage.setItem("themeMode", mode);
}

document.addEventListener("DOMContentLoaded", () => {
    const toggle = document.getElementById("theme-toggle");
    if (toggle) {
        toggle.addEventListener("click", () => {
            const next = currentThemeMode() === "dark" ? "light" : "dark";
            applyTheme(currentThemeFamily(), next);
        });
    }

    const picker = document.getElementById("theme-family");
    if (picker) {
        picker.value = currentThemeFamily();
        picker.addEventListener("change", () => {
            applyTheme(picker.value, currentThemeMode());
        });
    }
});
