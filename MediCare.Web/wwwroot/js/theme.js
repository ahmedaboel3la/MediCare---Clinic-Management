// T04 / T30 – Light / dark toggle.
// The saved choice is applied by the small inline script in each layout's <head> (no flash of the
// wrong theme); this file only wires the [data-theme-toggle] buttons.
(function () {
    "use strict";
    const t = window.mcT || function (k) { var a = arguments; return String(k).replace(/\{(\d+)\}/g, function (m, i) { return a[+i + 1]; }); };

    const KEY = "mc-theme";
    const root = document.documentElement;

    function current() {
        return root.getAttribute("data-theme") === "dark" ? "dark" : "light";
    }

    function apply(theme) {
        root.setAttribute("data-theme", theme);
        document.querySelectorAll("[data-theme-toggle]").forEach(function (button) {
            button.setAttribute("aria-pressed", String(theme === "dark"));
            button.setAttribute("aria-label", theme === "dark" ? t("Switch to light mode") : t("Switch to dark mode"));
            const label = button.querySelector("[data-theme-label]");
            if (label) label.textContent = theme === "dark" ? t("Light mode") : t("Dark mode");
        });
    }

    function save(theme) {
        try { localStorage.setItem(KEY, theme); } catch { /* private window: theme just isn't remembered */ }
    }

    document.addEventListener("click", function (event) {
        const button = event.target.closest("[data-theme-toggle]");
        if (!button) return;
        const next = current() === "dark" ? "light" : "dark";
        apply(next);
        save(next);
    });

    apply(current());
})();
