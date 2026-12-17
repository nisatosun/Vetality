// Shared by every page.

// Small screens: the button opens and closes the menu. A link to a section of the page (/#services)
// may not load a new page, so it closes the menu by hand.
const menu = document.getElementById("navWrap");
const menuButton = document.getElementById("menuToggle");
function setMenu(open) {
    menu.classList.toggle("open", open);
    menuButton?.setAttribute("aria-expanded", open);
}
menuButton?.addEventListener("click", () => setMenu(!menu.classList.contains("open")));
document.querySelectorAll("#navLinks a").forEach(link => link.addEventListener("click", () => setMenu(false)));

// <form data-confirm="Emin misiniz?">: asks before sending (delete, cancel). The server checks every rule anyway.
document.querySelectorAll("form[data-confirm]").forEach(form =>
    form.addEventListener("submit", event => {
        if (!confirm(form.dataset.confirm)) event.preventDefault();
    }));

// Filters above a list (date, veterinarian): choosing a value sends the form. While a year is being typed
// the date input already reports values such as 0002-12-04; those are not sent.
document.querySelectorAll("form.auto-submit :is(input, select)").forEach(field =>
    field.addEventListener("change", () => {
        if (field.type !== "date" || !field.value || field.value >= "2000") field.form.submit();
    }));

// Photo chosen in a form: shown before it is uploaded (FileReader reads the file in the browser only).
document.querySelectorAll("input[type=file][data-preview]").forEach(input =>
    input.addEventListener("change", () => {
        const file = input.files[0];
        if (!file) return;
        const reader = new FileReader();
        reader.onload = () => {
            const image = document.createElement("img");
            image.src = reader.result;
            image.alt = "Önizleme";
            document.querySelector(input.dataset.preview).replaceChildren(image);
        };
        reader.readAsDataURL(file);
    }));

// Reject window of the appointment lists: the form posts to the address on the button that opened it.
const rejectModal = document.getElementById("rejectModal");
rejectModal?.addEventListener("show.bs.modal", event => {
    rejectModal.querySelector("form").action = event.relatedTarget.dataset.url;
});
rejectModal?.addEventListener("shown.bs.modal", () => rejectModal.querySelector("textarea").focus());
