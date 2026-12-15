/* ==========================================================================
   Panel administratora: menu mobilne, decyzje AJAX, formularze terminów
   ========================================================================== */
(function () {
    'use strict';

    const SmashBook = window.SmashBook || {};

    // ---------- Menu boczne na małych ekranach ----------
    const sidebar = document.getElementById('adminSidebar');
    document.querySelectorAll('[data-sidebar-toggle]').forEach((button) =>
        button.addEventListener('click', (event) => {
            event.stopPropagation();
            sidebar?.classList.toggle('is-open');
        }));
    document.addEventListener('click', (event) => {
        if (sidebar?.classList.contains('is-open') && !sidebar.contains(event.target)) {
            sidebar.classList.remove('is-open');
        }
    });

    // ---------- Zatwierdzanie / odrzucanie rezerwacji bez przeładowania ----------
    const rejectElement = document.getElementById('rejectModal');
    const rejectModal = rejectElement && window.bootstrap ? bootstrap.Modal.getOrCreateInstance(rejectElement) : null;
    let pendingRejectForm = null;

    function adjustCount(element, delta) {
        if (!element) {
            return;
        }

        const value = Math.max(0, (parseInt(element.textContent, 10) || 0) + delta);
        element.textContent = String(value);
    }

    function renderStatus(cell, result) {
        const badge = document.createElement('span');
        badge.className = `status status--${result.css}`;
        const icon = document.createElement('i');
        icon.className = `bi ${result.icon}`;
        icon.setAttribute('aria-hidden', 'true');
        badge.append(icon, document.createTextNode(result.label));
        cell.replaceChildren(badge);
    }

    async function sendDecision(form) {
        const buttons = form.closest('[data-decision]')?.querySelectorAll('button') ?? [];
        buttons.forEach((button) => { button.disabled = true; });

        try {
            const result = await SmashBook.fetchJson(form.action, { method: 'POST', body: new FormData(form) });
            const row = form.closest('[data-reservation-row]');

            if (row) {
                const cell = row.querySelector('[data-status-cell]');
                if (cell) {
                    renderStatus(cell, result);
                }
                row.querySelector('[data-decision]')?.remove();
                row.classList.add('is-updated');
            }

            adjustCount(document.querySelector('[data-status-tab="Pending"] .status-tab__count'), -1);
            adjustCount(document.querySelector(`[data-status-tab="${result.status}"] .status-tab__count`), 1);

            const sidebarBadge = document.querySelector('.admin-nav .badge');
            if (sidebarBadge) {
                adjustCount(sidebarBadge, -1);
                if (sidebarBadge.textContent === '0') {
                    sidebarBadge.remove();
                }
            }

            SmashBook.toast?.(result.message, 'success');
        } catch (error) {
            buttons.forEach((button) => { button.disabled = false; });
            SmashBook.toast?.(error.message, 'error');
        }
    }

    document.addEventListener('submit', (event) => {
        const form = event.target;
        if (!(form instanceof HTMLFormElement) || !form.dataset.ajaxDecision || !SmashBook.fetchJson) {
            return;
        }

        event.preventDefault();

        if (form.dataset.ajaxDecision === 'reject' && rejectModal) {
            pendingRejectForm = form;
            rejectElement.querySelector('[data-reject-summary]').textContent = form.dataset.summary || '';
            const textarea = rejectElement.querySelector('textarea');
            textarea.value = '';
            textarea.dispatchEvent(new Event('input'));
            rejectModal.show();
            return;
        }

        sendDecision(form);
    });

    if (rejectElement && rejectModal) {
        rejectElement.addEventListener('shown.bs.modal', () => rejectElement.querySelector('textarea').focus());
        rejectElement.querySelector('[data-reject-confirm]').addEventListener('click', () => {
            if (!pendingRejectForm) {
                return;
            }

            pendingRejectForm.querySelector('input[name="comment"]').value = rejectElement.querySelector('textarea').value.trim();
            rejectModal.hide();
            sendDecision(pendingRejectForm);
            pendingRejectForm = null;
        });
    }

    // ---------- Wspólne dla formularzy terminów ----------
    const toMinutes = (text) => {
        const match = /^(\d{1,2}):(\d{2})/.exec(text || '');
        return match ? Number(match[1]) * 60 + Number(match[2]) : null;
    };
    const fromMinutes = (minutes) => `${String(Math.floor(minutes / 60)).padStart(2, '0')}:${String(minutes % 60).padStart(2, '0')}`;
    const parseDate = (text) => {
        const parts = (text || '').split('-').map(Number);
        return parts.length === 3 && !parts.some(Number.isNaN) ? new Date(parts[0], parts[1] - 1, parts[2]) : null;
    };

    function bindCapacity(form) {
        const select = form.querySelector('[data-service-options]');
        const capacity = form.querySelector('[data-capacity-input]');
        if (select && capacity) {
            select.addEventListener('change', () => {
                capacity.value = select.selectedOptions[0]?.dataset.capacity || capacity.value;
            });
        }
        return select;
    }

    // ---------- Pojedynczy termin: podgląd godziny zakończenia ----------
    const slotForm = document.querySelector('[data-slot-form]');
    if (slotForm) {
        const select = bindCapacity(slotForm);
        const startInput = slotForm.querySelector('input[type="time"]');
        const preview = slotForm.querySelector('[data-slot-preview]');

        const update = () => {
            const duration = Number(select?.selectedOptions[0]?.dataset.duration || 0);
            const start = toMinutes(startInput?.value);
            if (!duration || start === null) {
                return;
            }

            const end = start + duration;
            preview.textContent = end >= 24 * 60
                ? 'Termin musi zakończyć się przed północą.'
                : `Termin: ${fromMinutes(start)}–${fromMinutes(end)} (${duration} min).`;
        };

        slotForm.addEventListener('input', update);
        slotForm.addEventListener('change', update);
        update();
    }

    // ---------- Generator terminów: podgląd liczby terminów ----------
    const generator = document.querySelector('[data-generator-form]');
    if (generator) {
        const select = bindCapacity(generator);
        const countElement = document.querySelector('[data-gen-count]');
        const detailsElement = document.querySelector('[data-gen-details]');
        const field = (name) => generator.querySelector(`[data-gen-${name}]`);

        const update = () => {
            const duration = Number(select?.selectedOptions[0]?.dataset.duration || 60);
            const days = Array.from(generator.querySelectorAll('[data-gen-day]:checked')).map((box) => Number(box.dataset.genDay));
            const from = parseDate(field('from').value);
            const to = parseDate(field('to').value);
            const start = toMinutes(field('start').value);
            const end = toMinutes(field('end').value);

            if (!from || !to || to < from || start === null || end === null || end <= start || days.length === 0) {
                countElement.textContent = '–';
                detailsElement.textContent = 'Uzupełnij zakres dat, godziny i dni tygodnia.';
                return;
            }

            const perDay = Math.floor((end - start) / duration);
            let dayCount = 0;
            for (const day = new Date(from); day <= to; day.setDate(day.getDate() + 1)) {
                if (days.includes(day.getDay())) {
                    dayCount++;
                }
            }

            countElement.textContent = String(perDay * dayCount);
            detailsElement.textContent =
                `${SmashBook.plural(dayCount, 'dzień', 'dni', 'dni')} × ${SmashBook.plural(perDay, 'termin', 'terminy', 'terminów')} po ${duration} min (ostatni: ${fromMinutes(start + Math.max(perDay - 1, 0) * duration)}).`;
        };

        generator.querySelectorAll('[data-days-preset]').forEach((button) =>
            button.addEventListener('click', () => {
                const preset = button.dataset.daysPreset.split(',').map(Number);
                generator.querySelectorAll('[data-gen-day]').forEach((box) => {
                    box.checked = preset.includes(Number(box.dataset.genDay));
                });
                update();
            }));

        generator.addEventListener('input', update);
        generator.addEventListener('change', update);
        update();
    }
})();
