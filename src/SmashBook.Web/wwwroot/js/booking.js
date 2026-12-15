/* ==========================================================================
   Formularz rezerwacji
   1. Kalendarz (flatpickr) pokazuje tylko dni z wolnymi terminami – GET /api/services/{id}/dates
   2. Po wybraniu dnia godziny są pobierane bez przeładowania strony – GET /api/services/{id}/slots
   3. Walidacja przed wysłaniem: bez wybranej godziny formularz nie zostanie wysłany
   ========================================================================== */
(function () {
    'use strict';

    const form = document.querySelector('[data-booking]');
    if (!form || !window.SmashBook) {
        return;
    }

    const DAYS_AHEAD = 45;
    const apiBase = (form.dataset.apiBase || '/api/services').replace(/\/$/, '');
    const ownSlotId = Number(form.dataset.ownSlot || 0);

    const serviceInput = form.querySelector('[data-service-select]');
    const dateInput = form.querySelector('[data-date-input]');
    const datesHint = form.querySelector('[data-dates-hint]');
    const slotsBox = form.querySelector('[data-slots]');
    const slotInput = form.querySelector('[data-slot-input]');
    const slotError = form.querySelector('[data-slot-error]');
    const submitButton = form.querySelector('[data-submit]');
    const summary = {
        service: form.querySelector('[data-summary-service]'),
        date: form.querySelector('[data-summary-date]'),
        time: form.querySelector('[data-summary-time]'),
        duration: form.querySelector('[data-summary-duration]'),
        price: form.querySelector('[data-summary-price]')
    };

    const dayFormatter = new Intl.DateTimeFormat('pl-PL', { weekday: 'long', day: 'numeric', month: 'long' });
    const initialDate = dateInput.value || null;
    dateInput.value = '';

    let selectedSlotId = Number(slotInput.value || 0);
    let datesRequest = 0;
    let slotsRequest = 0;
    let picker = null;

    // ---------- Pomocnicze ----------

    const pad = (value) => String(value).padStart(2, '0');
    const toIsoDate = (date) => `${date.getFullYear()}-${pad(date.getMonth() + 1)}-${pad(date.getDate())}`;
    const parseIsoDate = (text) => {
        const [year, month, day] = text.split('-').map(Number);
        return new Date(year, month - 1, day);
    };
    const capitalize = (text) => text.charAt(0).toLocaleUpperCase('pl-PL') + text.slice(1);
    const serviceId = () => Number(serviceInput.value);

    function hint(text, extraClass = '') {
        slotsBox.replaceChildren();
        const paragraph = document.createElement('p');
        paragraph.className = `slot-grid__hint ${extraClass}`.trim();
        paragraph.textContent = text;
        slotsBox.append(paragraph);
    }

    function showSlotError(message) {
        slotError.textContent = message;
    }

    function updateServiceSummary() {
        if (serviceInput.tagName !== 'SELECT') {
            return;
        }

        const option = serviceInput.selectedOptions[0];
        if (option) {
            summary.service.textContent = option.dataset.name;
            summary.price.textContent = option.dataset.price;
            summary.duration.textContent = option.dataset.duration;
        }
    }

    function setSlot(id, label) {
        selectedSlotId = id || 0;
        slotInput.value = String(selectedSlotId);
        summary.time.textContent = selectedSlotId ? label : '–';

        slotsBox.querySelectorAll('.slot').forEach((button) =>
            button.setAttribute('aria-pressed', String(Number(button.dataset.slotId) === selectedSlotId)));

        if (selectedSlotId) {
            showSlotError('');
        }
    }

    // ---------- Godziny wybranego dnia (AJAX) ----------

    function renderSlots(slots) {
        slotsBox.replaceChildren();

        if (slots.length === 0) {
            hint('W tym dniu nie ma już wolnych godzin.');
            setSlot(0);
            return;
        }

        let selected = null;

        slots.forEach((slot) => {
            const isOwn = slot.id === ownSlotId;
            const selectable = slot.available || isOwn;

            const button = document.createElement('button');
            button.type = 'button';
            button.className = 'slot';
            button.dataset.slotId = String(slot.id);
            button.disabled = !selectable;
            button.setAttribute('aria-pressed', 'false');
            button.setAttribute('aria-label', selectable ? `Godzina ${slot.label}` : `Godzina ${slot.label} – zajęta`);

            const time = document.createElement('span');
            time.className = 'slot__time';
            time.textContent = slot.time;

            const meta = document.createElement('span');
            meta.className = 'slot__meta';
            meta.textContent = isOwn ? 'Twój obecny termin'
                : !slot.available ? 'Zajęte'
                : slot.capacity > 1 ? `wolne miejsca: ${slot.free} z ${slot.capacity}`
                : `do ${slot.label.split('–')[1] || ''}`;

            button.append(time, meta);
            button.addEventListener('click', () => setSlot(slot.id, slot.label));
            slotsBox.append(button);

            if (selectable && slot.id === selectedSlotId) {
                selected = slot;
            }
        });

        if (selected) {
            setSlot(selected.id, selected.label);
        } else {
            setSlot(0);
        }
    }

    async function loadSlots(dateText) {
        const request = ++slotsRequest;
        slotsBox.replaceChildren(...Array.from({ length: 6 }, () => {
            const skeleton = document.createElement('div');
            skeleton.className = 'slot-skeleton';
            return skeleton;
        }));

        try {
            const slots = await SmashBook.fetchJson(`${apiBase}/${serviceId()}/slots?date=${dateText}`);
            if (request === slotsRequest) {
                renderSlots(slots);
            }
        } catch (error) {
            if (request === slotsRequest) {
                hint('Nie udało się pobrać godzin. Odśwież stronę i spróbuj ponownie.', 'text-danger');
            }
        }
    }

    function onDateSelected(dateText) {
        if (!dateText) {
            summary.date.textContent = '–';
            setSlot(0);
            hint('Najpierw wybierz dzień w kalendarzu.');
            return;
        }

        summary.date.textContent = capitalize(dayFormatter.format(parseIsoDate(dateText)));
        loadSlots(dateText);
    }

    // ---------- Dni z wolnymi terminami (AJAX) ----------

    async function loadDates(preferredDate) {
        const request = ++datesRequest;
        const from = new Date();
        const to = new Date();
        to.setDate(to.getDate() + DAYS_AHEAD);

        datesHint.textContent = 'Wczytuję dostępne dni…';
        hint('Najpierw wybierz dzień w kalendarzu.');

        let dates;
        try {
            dates = await SmashBook.fetchJson(`${apiBase}/${serviceId()}/dates?from=${toIsoDate(from)}&to=${toIsoDate(to)}`);
        } catch (error) {
            if (request === datesRequest) {
                datesHint.textContent = 'Nie udało się pobrać kalendarza. Odśwież stronę i spróbuj ponownie.';
            }
            return;
        }

        if (request !== datesRequest) {
            return;
        }

        // Przy edycji dzień obecnego terminu musi być dostępny, nawet jeśli termin jest pełny.
        if (preferredDate && ownSlotId && !dates.includes(preferredDate)) {
            dates.push(preferredDate);
            dates.sort();
        }

        datesHint.textContent = dates.length
            ? `${SmashBook.plural(dates.length, 'dzień', 'dni', 'dni')} z wolnymi godzinami w ciągu ${DAYS_AHEAD} dni.`
            : 'Brak wolnych terminów w najbliższych tygodniach – wybierz inną usługę.';

        const initial = preferredDate && dates.includes(preferredDate) ? preferredDate : (dates[0] || null);

        if (picker) {
            picker.set('enable', dates.length ? dates : [() => false]);
            if (initial) {
                picker.setDate(initial, true);
                picker.jumpToDate(initial);
            } else {
                picker.clear();
                onDateSelected(null);
            }
        } else {
            dateInput.value = initial || '';
            onDateSelected(initial);
        }
    }

    // ---------- Inicjalizacja ----------

    const maxDate = new Date();
    maxDate.setDate(maxDate.getDate() + DAYS_AHEAD);

    if (window.flatpickr) {
        picker = window.flatpickr(dateInput, {
            inline: true,
            locale: window.flatpickr.l10ns && window.flatpickr.l10ns.pl ? 'pl' : 'default',
            dateFormat: 'Y-m-d',
            altInput: true,
            altFormat: 'l, j F Y',
            minDate: 'today',
            maxDate: toIsoDate(maxDate),
            enable: [() => false],
            onChange: (selectedDates, dateText) => onDateSelected(dateText)
        });
    } else {
        // Awaryjnie: natywne pole daty przeglądarki.
        dateInput.type = 'date';
        dateInput.readOnly = false;
        dateInput.min = toIsoDate(new Date());
        dateInput.max = toIsoDate(maxDate);
        dateInput.addEventListener('change', () => onDateSelected(dateInput.value));
    }

    if (serviceInput.tagName === 'SELECT') {
        serviceInput.addEventListener('change', () => {
            updateServiceSummary();
            setSlot(0);
            loadDates(null);
        });
    }

    form.addEventListener('submit', (event) => {
        if (!Number(slotInput.value)) {
            event.preventDefault();
            showSlotError('Wybierz godzinę z listy wolnych terminów.');
            slotsBox.scrollIntoView({ behavior: 'smooth', block: 'center' });
            return;
        }

        // Blokada podwójnego wysłania (po walidacji jQuery Validation).
        setTimeout(() => {
            if (!event.defaultPrevented && submitButton) {
                submitButton.disabled = true;
                submitButton.textContent = 'Wysyłanie…';
            }
        }, 0);
    });

    updateServiceSummary();
    loadDates(initialDate);
})();
