/* ==========================================================================
   Kalendarz rezerwacji (FullCalendar) – zdarzenia pobierane z /api/admin/calendar
   ========================================================================== */
(function () {
    'use strict';

    const element = document.getElementById('calendar');
    if (!element || !window.FullCalendar || !window.SmashBook) {
        return;
    }

    const filter = document.querySelector('[data-calendar-filter]');
    const modalElement = document.getElementById('eventModal');
    const modal = modalElement ? bootstrap.Modal.getOrCreateInstance(modalElement) : null;
    const palette = {
        pending: { background: '#e0a23a', border: '#c48521', text: '#2b1a02' },
        approved: { background: '#2f9a64', border: '#237a4e', text: '#ffffff' },
        full: { background: '#16325c', border: '#0e2140', text: '#ffffff' },
        free: { background: '#ffffff', border: '#2f6db3', text: '#16325c' }
    };

    const pad = (value) => String(value).padStart(2, '0');
    const toIsoDate = (date) => `${date.getFullYear()}-${pad(date.getMonth() + 1)}-${pad(date.getDate())}`;

    const calendar = new FullCalendar.Calendar(element, {
        locale: 'pl',
        firstDay: 1,
        initialView: window.matchMedia('(max-width: 767px)').matches ? 'timeGridDay' : 'timeGridWeek',
        height: 'auto',
        allDaySlot: false,
        nowIndicator: true,
        slotMinTime: '07:00:00',
        slotMaxTime: '22:00:00',
        slotDuration: '00:30:00',
        slotLabelFormat: { hour: '2-digit', minute: '2-digit', hour12: false },
        eventTimeFormat: { hour: '2-digit', minute: '2-digit', hour12: false },
        headerToolbar: { left: 'prev,next today', center: 'title', right: 'timeGridDay,timeGridWeek,dayGridMonth' },
        buttonText: { today: 'Dziś', day: 'Dzień', week: 'Tydzień', month: 'Miesiąc' },
        events: (info, success, failure) => {
            const params = new URLSearchParams({ start: toIsoDate(info.start), end: toIsoDate(info.end) });
            if (filter?.value) {
                params.set('serviceId', filter.value);
            }

            SmashBook.fetchJson(`${element.dataset.eventsUrl}?${params}`)
                .then((events) => success(events.map((event) => {
                    const colors = palette[event.extendedProps.state] || palette.approved;
                    return { ...event, backgroundColor: colors.background, borderColor: colors.border, textColor: colors.text };
                })))
                .catch((error) => {
                    SmashBook.toast?.(error.message, 'error');
                    failure(error);
                });
        },
        eventClick: ({ event }) => {
            if (!modal) {
                return;
            }

            const props = event.extendedProps;
            modalElement.querySelector('[data-event-title]').textContent = props.service;
            modalElement.querySelector('[data-event-when]').textContent = `${props.date}, ${props.time}`;
            modalElement.querySelector('[data-event-capacity]').textContent = `Zajęte miejsca: ${props.taken} z ${props.capacity}`;

            const list = modalElement.querySelector('[data-event-reservations]');
            list.replaceChildren();
            if (props.reservations.length === 0) {
                const item = document.createElement('li');
                item.className = 'list-group-item text-body-secondary';
                item.textContent = 'Termin jest wolny.';
                list.append(item);
            }

            props.reservations.forEach((reservation) => {
                const item = document.createElement('li');
                item.className = 'list-group-item d-flex justify-content-between align-items-center';
                const name = document.createElement('span');
                name.textContent = `#${reservation.id} ${reservation.customer}`;
                const badge = document.createElement('span');
                badge.className = `status status--${reservation.css}`;
                badge.textContent = reservation.status;
                item.append(name, badge);
                list.append(item);
            });

            modal.show();
        }
    });

    calendar.render();
    filter?.addEventListener('change', () => calendar.refetchEvents());
})();
