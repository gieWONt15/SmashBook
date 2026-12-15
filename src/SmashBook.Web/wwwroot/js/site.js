/* ==========================================================================
   SmashBook – wspólne skrypty interfejsu (vanilla JS + Bootstrap 5)
   ========================================================================== */
(function () {
    'use strict';

    const SmashBook = (window.SmashBook = window.SmashBook || {});

    /** Polska odmiana: plural(5, 'termin', 'terminy', 'terminów') → "5 terminów". */
    SmashBook.plural = function (count, one, few, many) {
        const lastTwo = Math.abs(count) % 100;
        const last = lastTwo % 10;
        const word = count === 1 ? one
            : last >= 2 && last <= 4 && (lastTwo < 12 || lastTwo > 14) ? few
            : many;
        return `${count} ${word}`;
    };

    /** Wyświetla komunikat w prawym dolnym rogu (Bootstrap Toast). */
    SmashBook.toast = function (message, variant = 'success') {
        const container = document.getElementById('toastContainer');
        if (!container || !window.bootstrap) {
            return;
        }

        const toast = document.createElement('div');
        toast.className = `toast toast--${variant}`;
        toast.setAttribute('role', variant === 'error' ? 'alert' : 'status');

        const row = document.createElement('div');
        row.className = 'd-flex';
        const body = document.createElement('div');
        body.className = 'toast-body';
        const icon = document.createElement('i');
        icon.className = `bi ${variant === 'error' ? 'bi-exclamation-triangle-fill' : 'bi-check-circle-fill'} me-2`;
        icon.setAttribute('aria-hidden', 'true');
        body.append(icon, document.createTextNode(message));
        const close = document.createElement('button');
        close.type = 'button';
        close.className = 'btn-close me-2 m-auto';
        close.setAttribute('data-bs-dismiss', 'toast');
        close.setAttribute('aria-label', 'Zamknij');
        row.append(body, close);
        toast.append(row);
        container.append(toast);

        toast.addEventListener('hidden.bs.toast', () => toast.remove());
        bootstrap.Toast.getOrCreateInstance(toast, { delay: 5000 }).show();
    };

    /** fetch() z nagłówkami AJAX; rzuca błąd z komunikatem serwera, gdy odpowiedź nie jest 2xx. */
    SmashBook.fetchJson = async function (url, options = {}) {
        const { headers = {}, ...rest } = options;
        const response = await fetch(url, {
            credentials: 'same-origin',
            ...rest,
            headers: { Accept: 'application/json', 'X-Requested-With': 'XMLHttpRequest', ...headers }
        });

        const isJson = (response.headers.get('content-type') || '').includes('application/json');
        const data = isJson ? await response.json() : null;

        if (!response.ok) {
            const error = new Error((data && data.error) || `Serwer zwrócił błąd ${response.status}. Spróbuj ponownie.`);
            error.status = response.status;
            throw error;
        }

        return data;
    };

    // --- Komunikaty TempData (po przekierowaniu) -------------------------------
    if (window.bootstrap) {
        document.querySelectorAll('.toast[data-autoshow]').forEach((element) =>
            bootstrap.Toast.getOrCreateInstance(element, { delay: 6000 }).show());
    }

    // --- Okno potwierdzenia dla formularzy z atrybutem data-confirm -------------
    const confirmElement = document.getElementById('confirmModal');
    if (confirmElement && window.bootstrap) {
        const modal = bootstrap.Modal.getOrCreateInstance(confirmElement);
        const okButton = confirmElement.querySelector('[data-confirm-ok]');
        let pendingForm = null;

        document.addEventListener('submit', (event) => {
            const form = event.target;
            if (!(form instanceof HTMLFormElement) || !form.dataset.confirm || form.dataset.confirmed === 'true') {
                return;
            }

            event.preventDefault();
            pendingForm = form;
            confirmElement.querySelector('[data-confirm-title]').textContent = form.dataset.confirmTitle || 'Potwierdź operację';
            confirmElement.querySelector('[data-confirm-body]').textContent = form.dataset.confirm;
            okButton.textContent = form.dataset.confirmOk || 'Potwierdź';
            okButton.className = `btn ${form.dataset.confirmVariant === 'danger' ? 'btn-danger' : 'btn-primary'}`;
            modal.show();
        });

        okButton.addEventListener('click', () => {
            if (!pendingForm) {
                return;
            }

            pendingForm.dataset.confirmed = 'true';
            modal.hide();
            pendingForm.requestSubmit();
            pendingForm = null;
        });

        confirmElement.addEventListener('shown.bs.modal', () => okButton.focus());
    }

    // --- Licznik znaków pól tekstowych (data-counter) ---------------------------
    document.querySelectorAll('[data-counter]').forEach((field) => {
        let output = null;
        for (let sibling = field.nextElementSibling; sibling && !output; sibling = sibling.nextElementSibling) {
            output = sibling.matches('[data-counter-output]') ? sibling : sibling.querySelector('[data-counter-output]');
        }

        if (!output) {
            return;
        }

        const max = Number(field.getAttribute('maxlength')) || 0;
        const update = () => {
            output.textContent = `${field.value.length} / ${max}`;
            output.classList.toggle('text-danger', max > 0 && field.value.length >= max);
        };
        field.addEventListener('input', update);
        update();
    });

    // --- Natychmiastowe filtrowanie listy (data-filter-input) -------------------
    document.querySelectorAll('[data-filter-input]').forEach((input) => {
        const target = document.querySelector(input.dataset.filterInput);
        if (!target) {
            return;
        }

        const items = target.querySelectorAll('[data-filter-item]');
        const emptyMessage = target.parentElement.querySelector('.filter-empty');

        input.addEventListener('input', () => {
            const phrase = input.value.trim().toLocaleLowerCase('pl-PL');
            let visible = 0;
            items.forEach((item) => {
                const matches = !phrase || (item.dataset.filterText || '').includes(phrase);
                item.hidden = !matches;
                visible += matches ? 1 : 0;
            });
            if (emptyMessage) {
                emptyMessage.hidden = visible > 0;
            }
        });
    });

    // --- Pokaż / ukryj hasło ----------------------------------------------------
    document.querySelectorAll('[data-toggle-password]').forEach((button) => {
        button.addEventListener('click', () => {
            const input = button.parentElement.querySelector('input');
            const show = input.type === 'password';
            input.type = show ? 'text' : 'password';
            button.setAttribute('aria-label', show ? 'Ukryj hasło' : 'Pokaż hasło');
            button.querySelector('.bi').className = `bi ${show ? 'bi-eye-slash' : 'bi-eye'}`;
        });
    });

    // --- Siła hasła przy rejestracji -------------------------------------------
    document.querySelectorAll('[data-password-strength]').forEach((input) => {
        const box = document.querySelector(input.dataset.passwordStrength);
        if (!box) {
            return;
        }

        const rules = {
            length: (value) => value.length >= 8,
            upper: (value) => /[A-ZĄĆĘŁŃÓŚŹŻ]/.test(value),
            lower: (value) => /[a-ząćęłńóśźż]/.test(value),
            digit: (value) => /\d/.test(value)
        };
        const bar = box.querySelector('.password-strength__bar span');

        const update = () => {
            let score = 0;
            Object.entries(rules).forEach(([name, test]) => {
                const met = test(input.value);
                box.querySelector(`[data-rule="${name}"]`)?.classList.toggle('is-met', met);
                score += met ? 1 : 0;
            });
            box.dataset.score = String(score);
            bar.style.width = `${score * 25}%`;
        };

        input.addEventListener('input', update);
        update();
    });
})();
