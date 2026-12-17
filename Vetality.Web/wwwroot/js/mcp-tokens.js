// "Kopyala" next to a new token (D118). The button exists only right after a token was created.
const copyButton = document.getElementById("copyBtn");
copyButton?.addEventListener("click", async () => {
    await navigator.clipboard.writeText(document.getElementById("new-token").textContent);
    const label = copyButton.innerHTML;
    copyButton.innerHTML = '<i class="bi bi-check2"></i> Kopyalandı';
    setTimeout(() => copyButton.innerHTML = label, 2000);
});
