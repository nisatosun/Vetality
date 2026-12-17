// Search in the user list (D122): hides the rows whose name and e-mail do not contain the text.
// toLocaleLowerCase("tr"): "I" → "ı", "İ" → "i".
document.getElementById("userSearch").addEventListener("input", event => {
    const text = event.target.value.trim().toLocaleLowerCase("tr");
    document.querySelectorAll("#usersTableBody tr").forEach(row => {
        const searched = `${row.cells[0].textContent} ${row.cells[1].textContent}`.toLocaleLowerCase("tr");
        row.hidden = !searched.includes(text);
    });
});
