
document.addEventListener("DOMContentLoaded", function () {

    const themeToggle = document.getElementById("themeToggle");
    const themeIcon = document.getElementById("themeIcon");

    const root = document.documentElement;

    const storageKey = "fixtrack-theme";

    // ==========================================
    // GET SAVED THEME
    // ==========================================

    function getInitialTheme() {

        try {
            const savedTheme = localStorage.getItem(storageKey);

            if (savedTheme === "light" || savedTheme === "dark") {
                return savedTheme;
            }
        }
        catch (error) {
            console.warn("Theme preference unavailable.");
        }

        // Follow operating system preference.
        return window.matchMedia &&
            window.matchMedia("(prefers-color-scheme: dark)").matches
            ? "dark"
            : "light";
    }

    // ==========================================
    // APPLY THEME
    // ==========================================

    function applyTheme(theme) {

        root.setAttribute("data-theme", theme);

        // Bootstrap also supports color modes.
        root.setAttribute("data-bs-theme", theme);

        if (themeIcon) {
            themeIcon.textContent =
                theme === "dark" ? "☀" : "☾";
        }

        if (themeToggle) {
            themeToggle.setAttribute(
                "aria-label",
                theme === "dark"
                    ? "Switch to light mode"
                    : "Switch to dark mode"
            );
        }

        try {
            localStorage.setItem(storageKey, theme);
        }
        catch (error) {
            console.warn("Could not save theme preference.");
        }
    }

    // ==========================================
    // INITIALIZE
    // ==========================================

    applyTheme(getInitialTheme());

    // ==========================================
    // TOGGLE BUTTON
    // ==========================================

    if (themeToggle) {

        themeToggle.addEventListener("click", function () {

            const currentTheme =
                root.getAttribute("data-theme");

            const newTheme =
                currentTheme === "dark" ? "light" : "dark";

            applyTheme(newTheme);
        });

    }

});
    