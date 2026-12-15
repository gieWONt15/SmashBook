# Changelog

Wszystkie istotne zmiany w projekcie są opisywane w tym pliku.
Format: [Keep a Changelog](https://keepachangelog.com/pl/1.1.0/), wersjonowanie: [SemVer](https://semver.org/lang/pl/).

## [Unreleased]

## [1.0.0] - 2026-12-15

### Dodane

- Model danych: kategorie usług, usługi, terminy i rezerwacje powiązane z kontami Identity; migracja `InitialCreate`
  z danymi słownikowymi oraz `DbSeeder` z rolami, kontem administratora i danymi demonstracyjnymi.
- Rejestracja, logowanie i wylogowanie (ASP.NET Core Identity), role `Admin` i `User`, polskie komunikaty błędów.
- Katalog usług z filtrem kategorii, wyszukiwarką i najbliższym wolnym terminem; strona szczegółów usługi.
- Formularz rezerwacji z kalendarzem dostępnych dni (flatpickr) i godzinami ładowanymi przez AJAX.
- „Moje rezerwacje”: lista nadchodzących i historii, zmiana terminu, anulowanie z potwierdzeniem.
- Panel administratora: pulpit ze statystykami i wykresami (Chart.js), lista rezerwacji z decyzjami AJAX,
  kalendarz FullCalendar, zarządzanie terminami z generatorem serii, CRUD usług.
- REST API dostępności (`/api/services/...`) i kalendarza (`/api/admin/calendar`).
- Powiadomienia e-mail (SMTP lub zapis do plików HTML) o zmianach statusu rezerwacji.
- Walidacja po stronie serwera i przeglądarki, w tym własne atrybuty `[MustBeTrue]` i `[NotInPast]`.
- Testy jednostkowe xUnit logiki rezerwacji i terminów.
- CI w GitHub Actions oraz workflow wydania z automatycznym sprawozdaniem PDF i zrzutami ekranu.

[Unreleased]: https://github.com/<login>/SmashBook/compare/v1.0.0...HEAD
[1.0.0]: https://github.com/<login>/SmashBook/releases/tag/v1.0.0
