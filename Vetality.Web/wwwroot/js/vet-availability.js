// Working hours form (D121): unchecking a day closes its time fields. Disabled fields are not posted.
// Also checks end > start before sending; the service checks this and every other rule again.
document.querySelectorAll(".day-row").forEach(row => {
    const [start, end] = row.querySelectorAll("input[type=time]");
    const check = row.querySelector("input[type=checkbox]");

    function validate() {
        end.setCustomValidity(check.checked && start.value && end.value && end.value <= start.value
            ? "Bitiş saati başlangıçtan sonra olmalıdır." : "");
    }

    check.addEventListener("change", () => {
        row.classList.toggle("off", !check.checked);
        start.disabled = end.disabled = !check.checked;
        validate();
    });
    start.addEventListener("input", validate);
    end.addEventListener("input", validate);
});
