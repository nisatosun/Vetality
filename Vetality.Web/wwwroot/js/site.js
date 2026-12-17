// Mobile menu: a link to a section of the page (/#services) may not load a new page, so the open menu
// must be closed by hand. Uses Bootstrap's own Collapse; on wide screens the menu is not "open" and nothing happens.
document.querySelectorAll("#main-menu a[href*='#']").forEach(link =>
    link.addEventListener("click", () =>
        bootstrap.Collapse.getOrCreateInstance("#main-menu", { toggle: false }).hide()));
