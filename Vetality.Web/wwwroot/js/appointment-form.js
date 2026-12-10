// Appointment create/edit form (F11, D19, D72): service → veterinarians, veterinarian + date → free times.
// The lists only help the member; the server checks every rule again on POST (§5.1).
$(function () {
    const $form = $("#appointment-form");
    if ($form.length === 0) return;

    const $service = $("#ServiceId");
    const $veterinarian = $("#VeterinarianId");
    const $date = $("#Date");
    const $time = $("#Time");
    const $message = $("#slot-message");

    // Fills a <select> with a first empty option; re-selects the previous value if it is still offered.
    function fill($select, placeholder, items, selected) {
        $select.empty().append($("<option>").val("").text(placeholder));
        items.forEach(item => $select.append($("<option>").val(item.value).text(item.text)));
        if (selected && $select.find(`option[value="${selected}"]`).length) $select.val(selected);
    }

    function loadVeterinarians(selected) {
        fill($time, "Önce hekim ve tarih seçin", []);
        $message.text("");
        if (!$service.val()) {
            fill($veterinarian, "Önce hizmet seçin", []);
            return $.Deferred().resolve();
        }
        return $.getJSON($form.data("veterinarians-url"), { serviceId: $service.val() })
            .done(list => fill($veterinarian,
                list.length ? "Seçin" : "Bu hizmeti veren hekim yok",
                list.map(v => ({ value: v.id, text: v.name })), selected));
    }

    function loadSlots(selected) {
        $message.text("");
        if (!$service.val() || !$veterinarian.val() || !$date.val() || !$date.valid()) {
            fill($time, "Önce hekim ve tarih seçin", []);
            return;
        }
        $.getJSON($form.data("slots-url"),
            { veterinarianId: $veterinarian.val(), serviceId: $service.val(), date: $date.val() })
            .done(slots => {
                fill($time, slots.length ? "Seçin" : "Uygun saat yok", slots.map(s => ({ value: s, text: s })), selected);
                if (!slots.length) $message.text("Bu hekimin seçilen günde uygun saati yok; başka bir gün veya hekim seçin.");
            })
            .fail(xhr => {
                fill($time, "Uygun saat yok", []);
                $message.text(xhr.responseJSON?.errors?.join(" ") ?? "Saatler yüklenemedi.");
            });
    }

    $service.on("change", () => loadVeterinarians());
    $veterinarian.on("change", () => loadSlots());
    $date.on("change", () => loadSlots());

    // After a failed POST the server sends the previous choices back in data-selected: restore them.
    const selectedTime = $time.data("selected");
    $.when(loadVeterinarians($veterinarian.data("selected"))).done(() => loadSlots(selectedTime));
});
