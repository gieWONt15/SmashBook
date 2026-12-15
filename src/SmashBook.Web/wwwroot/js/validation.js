/* ==========================================================================
   Rozszerzenia jQuery Validation (walidacja po stronie przeglądarki):
   polskie komunikaty, przecinek dziesiętny i reguły dla własnych atrybutów
   [MustBeTrue] oraz [NotInPast] z SmashBook.Web.Infrastructure.
   ========================================================================== */
(function ($) {
    'use strict';

    if (!$ || !$.validator || !$.validator.unobtrusive) {
        return;
    }

    $.extend($.validator.messages, {
        required: 'To pole jest wymagane.',
        email: 'Podaj poprawny adres e-mail.',
        number: 'Podaj poprawną liczbę.',
        digits: 'Podaj liczbę całkowitą.',
        maxlength: $.validator.format('Maksymalnie {0} znaków.'),
        minlength: $.validator.format('Minimalnie {0} znaków.'),
        range: $.validator.format('Podaj wartość od {0} do {1}.'),
        equalTo: 'Wartości muszą być identyczne.'
    });

    // Kwoty wpisane z przecinkiem ("79,99") są poprawne.
    $.validator.methods.number = function (value, element) {
        return this.optional(element) || /^-?\d+(?:[.,]\d+)?$/.test(String(value).replace(/\s/g, ''));
    };

    $.validator.methods.range = function (value, element, param) {
        const number = parseFloat(String(value).replace(',', '.'));
        return this.optional(element) || (number >= Number(param[0]) && number <= Number(param[1]));
    };

    // [MustBeTrue] – pole wyboru musi być zaznaczone (reguła "required" dla checkboxa).
    $.validator.unobtrusive.adapters.addBool('mustbetrue', 'required');

    // [NotInPast] – data w formacie RRRR-MM-DD nie może być wcześniejsza niż dziś.
    $.validator.addMethod('notinpast', function (value, element) {
        if (this.optional(element)) {
            return true;
        }

        const parts = String(value).split('-').map(Number);
        if (parts.length !== 3 || parts.some(Number.isNaN)) {
            return true;
        }

        const today = new Date();
        today.setHours(0, 0, 0, 0);
        return new Date(parts[0], parts[1] - 1, parts[2]) >= today;
    });
    $.validator.unobtrusive.adapters.addBool('notinpast');

    // Klasy Bootstrapa dla pól z błędem.
    $.validator.setDefaults({
        highlight: (element) => $(element).addClass('is-invalid'),
        unhighlight: (element) => $(element).removeClass('is-invalid')
    });
})(window.jQuery);
