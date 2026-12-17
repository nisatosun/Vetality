// Appointment create/edit form (F11, D19, D72, D118): service → veterinarians; veterinarian + date → times as
// buttons; every choice is repeated in the summary card.
// The lists only help the member; the server checks every rule again on POST (§5.1).

// The chosen time is in a hidden input, and jQuery Validation skips hidden inputs by default.
// Runs before the page is ready, when the form's validator is created.
$.validator.setDefaults({ ignore: ":hidden:not(#Time)" });

$(function () {
    const $form = $("#appointment-form");
    const $service = $("#ServiceId");
    const $veterinarian = $("#VeterinarianId");
    const $date = $("#Date");
    const $time = $("#Time");
    const $slots = $("#slotsGrid");
    const $message = $("#slot-message");

    // ---------- summary card ----------

    function updateSummary() {
        const service = $service.find(":selected").data();
        const pet = $("#PetId").val() ? $("#PetId option:selected").text().trim() : "";
        $("#sumPet").text(pet.replace(/ · .*\)$/, ")") || "—");   // "Pamuk (Kedi · Tekir)" → "Pamuk (Kedi)"
        $("#sumService").text(service.name ?? "—");
        $("#sumDuration").text(service.duration ? `${service.duration} dakika` : "—");
        $("#sumPrice").text(service.price ?? "—");
        $("#sumVet").text($veterinarian.find(":selected").data("name") ?? "—");
        $("#sumDate").text($date.val().split("-").reverse().join(".") || "—");   // 2026-12-04 → 04.12.2026
        $("#sumTime").text($time.val() || "—");
    }

    // ---------- lists ----------

    function fillVeterinarians(placeholder, list, selected) {
        $veterinarian.empty().append($("<option>").val("").text(placeholder));
        list.forEach(v => $("<option>").val(v.id).text(v.specialties ? `${v.name} (${v.specialties})` : v.name)
            .data("name", v.name).appendTo($veterinarian));
        if (selected && list.some(v => v.id === selected)) $veterinarian.val(selected);
    }

    // No times to show: says why; the previous choice is dropped.
    function clearSlots(message) {
        $slots.empty();
        $time.val("");
        $message.text(message);
        updateSummary();
    }

    function loadVeterinarians(selected) {
        clearSlots("Saatleri görmek için hizmet, hekim ve tarih seçin.");
        if (!$service.val()) {
            fillVeterinarians("Önce hizmet seçin", []);
            return $.Deferred().resolve();
        }
        return $.getJSON($form.data("veterinarians-url"), { serviceId: $service.val() })
            .done(list => {
                fillVeterinarians(list.length ? "Hekim seçiniz..." : "Bu hizmeti veren hekim yok", list, selected);
                updateSummary();
            });
    }

    function loadSlots(selected) {
        clearSlots("Saatleri görmek için hizmet, hekim ve tarih seçin.");
        if (!$service.val() || !$veterinarian.val() || !$date.val() || !$date.valid()) return;

        $.getJSON($form.data("slots-url"),
            { veterinarianId: $veterinarian.val(), serviceId: $service.val(), date: $date.val() })
            .done(slots => {
                clearSlots(slots.some(s => s.free) ? "" : "Bu hekimin seçilen günde uygun saati yok; başka bir gün veya hekim seçin.");
                slots.forEach(s => $("<button type='button' class='slot-btn'>").text(s.time)
                    .toggleClass("disabled", !s.free).prop("disabled", !s.free).appendTo($slots));
                if (slots.some(s => s.free && s.time === selected)) choose(selected);
            })
            .fail(xhr => clearSlots(xhr.responseJSON?.errors?.join(" ") ?? "Saatler yüklenemedi."));
    }

    function choose(time) {
        $slots.children().each((_, button) => {
            const chosen = button.textContent === time;
            $(button).toggleClass("selected", chosen).attr("aria-pressed", chosen);
        });
        $time.val(time).valid();   // valid(): removes "Saat seçilmelidir." if it was shown
        updateSummary();
    }

    // ---------- events ----------

    $service.on("change", () => loadVeterinarians());
    $veterinarian.on("change", () => loadSlots());
    $date.on("change", () => loadSlots());
    $("#PetId").on("change", updateSummary);
    $slots.on("click", ".slot-btn", event => choose(event.target.textContent));

    // Edit form, or a failed POST: restore the choices the server sent back.
    const selectedTime = $time.val();
    $.when(loadVeterinarians($veterinarian.data("selected"))).done(() => loadSlots(selectedTime));
});
