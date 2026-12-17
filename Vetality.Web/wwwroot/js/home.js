// Home page only. Menu shadow after scrolling a little.
const navWrap = document.getElementById("navWrap");
window.addEventListener("scroll", () => navWrap.classList.toggle("scrolled", window.scrollY > 20));

// Sections appear when they come into view: IntersectionObserver calls us once 12% of an element is visible.
const observer = new IntersectionObserver(entries => {
    entries.filter(entry => entry.isIntersecting).forEach(entry => {
        entry.target.classList.add("visible");
        observer.unobserve(entry.target);
    });
}, { threshold: 0.12 });
document.querySelectorAll(".reveal:not(.visible)").forEach(element => observer.observe(element));
