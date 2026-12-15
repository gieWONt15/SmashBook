# SmashBook – rezerwacje kortów tenisowych

![.NET](https://img.shields.io/badge/.NET-10.0-512BD4?logo=dotnet&logoColor=white)
![ASP.NET Core MVC](https://img.shields.io/badge/ASP.NET%20Core-MVC-5C2D91)
![EF Core](https://img.shields.io/badge/EF%20Core-SQLite-003B57?logo=sqlite&logoColor=white)
![Bootstrap](https://img.shields.io/badge/Bootstrap-5.3-7952B3?logo=bootstrap&logoColor=white)
![Licencja](https://img.shields.io/badge/licencja-MIT-green)

Aplikacja webowa w architekturze **MVC**, w której klienci klubu tenisowego rezerwują korty, treningi
i warsztaty, a recepcja (administrator) zarządza ofertą, terminami i zatwierdza rezerwacje.
Projekt zaliczeniowy z przedmiotu **Technologie Webowe**.

## Spis treści

- [Funkcje](#funkcje)
- [Technologie](#technologie)
- [Szybki start](#szybki-start)
- [Konfiguracja](#konfiguracja)
- [Architektura](#architektura)
- [Model danych](#model-danych)
- [REST API](#rest-api)
- [Testy i CI/CD](#testy-i-cicd)
- [Sprawozdanie PDF i zrzuty ekranu](#sprawozdanie-pdf-i-zrzuty-ekranu)
- [Praca z repozytorium](#praca-z-repozytorium)

## Funkcje

**Użytkownik**

- rejestracja i logowanie (ASP.NET Core Identity), polskie komunikaty walidacji,
- katalog usług z filtrem kategorii, wyszukiwarką i najbliższym wolnym terminem,
- rezerwacja w trzech krokach: usługa → dzień (kalendarz pokazuje tylko dni z wolnymi miejscami) → godzina (AJAX),
- „Moje rezerwacje”: nadchodzące i historia, zmiana terminu, anulowanie z potwierdzeniem,
- powiadomienia e-mail o każdej zmianie statusu.

**Administrator** (obszar `/Admin`, rola `Admin`)

- pulpit ze statystykami (aktywne i oczekujące rezerwacje, przychód, obłożenie) i wykresami,
- lista rezerwacji z filtrami; zatwierdzanie i odrzucanie z powodem bez przeładowania strony,
- kalendarz rezerwacji (FullCalendar) zasilany z REST API,
- zarządzanie terminami: pojedyncze terminy i generator serii z kontrolą kolizji,
- CRUD usług z ukrywaniem usług, które mają historię rezerwacji.

**Reguły biznesowe**: limit miejsc w terminie, brak rezerwacji w przeszłości i dla ukrytych usług,
brak podwójnej rezerwacji, zmiana terminu wymaga ponownego zatwierdzenia, decyzja tylko dla rezerwacji oczekujących.

## Technologie

| Obszar | Wykorzystanie |
| --- | --- |
| Backend | .NET 10, ASP.NET Core MVC (kontrolery, Razor, Areas, ViewComponent), REST API |
| Dane | Entity Framework Core 10 + SQLite, migracje, seed (`HasData` + `DbSeeder`) |
| Uwierzytelnianie | ASP.NET Core Identity, role `Admin` / `User`, blokada konta |
| Frontend | Bootstrap 5.3 + własny motyw, jQuery Validation Unobtrusive, flatpickr, FullCalendar 6, Chart.js 4 |
| Powiadomienia | SMTP (`System.Net.Mail`) lub zapis wiadomości do plików HTML |
| Jakość | xUnit (SQLite in-memory), GitHub Actions, Playwright (zrzuty ekranu i sprawozdanie PDF) |

## Szybki start

Wymagania: [.NET SDK 10](https://dotnet.microsoft.com/download) (Visual Studio 2022/2026, Rider lub VS Code).

```bash
git clone https://github.com/<login>/SmashBook.git
cd SmashBook
dotnet run --project src/SmashBook.Web
```

Aplikacja działa pod adresem <http://localhost:5080>. Przy pierwszym uruchomieniu automatycznie
powstaje baza `src/SmashBook.Web/App_Data/smashbook.db` z migracją, rolami, kontami i danymi demonstracyjnymi
(grafik terminów na 5 tygodni i przykładowe rezerwacje).

| Konto | E-mail | Hasło |
| --- | --- | --- |
| Administrator | `admin@smashbook.test` | `Admin123!` |
| Użytkownik | `jan.kowalski@smashbook.test` | `User123!` |

Aby zacząć od czystej bazy, usuń katalog `src/SmashBook.Web/App_Data`.

## Konfiguracja

Najważniejsze sekcje `appsettings.json`:

| Klucz | Znaczenie |
| --- | --- |
| `ConnectionStrings:DefaultConnection` | ścieżka do pliku SQLite |
| `Email:Provider` | `File` – wiadomości zapisywane w `App_Data/mails`, `Smtp` – wysyłka przez serwer SMTP |
| `Email:Smtp:*` | host, port, SSL, login i hasło (np. SendGrid: `smtp.sendgrid.net`, login `apikey`) |
| `Email:AdminAddress` | adres recepcji otrzymujący powiadomienia o nowych rezerwacjach |
| `Seed:DemoData` | `true` – dane demonstracyjne przy pierwszym uruchomieniu |

Hasło SMTP trzymaj poza repozytorium, np. w User Secrets:

```bash
dotnet user-secrets set "Email:Smtp:Password" "<hasło>" --project src/SmashBook.Web
```

Nowa migracja po zmianie modelu:

```bash
dotnet tool install --global dotnet-ef
dotnet ef migrations add NazwaMigracji --project src/SmashBook.Web --output-dir Data/Migrations
```

## Architektura

```mermaid
flowchart TB
    B["Przeglądarka – formularze, linki, fetch"] -- "żądanie HTTP" --> R["Routing + Identity"]
    R --> C["Controller<br/>MVC, Area Admin, REST API"]
    C --> S["Services – logika biznesowa"]
    S --> N["Powiadomienia e-mail"]
    S --> M["Model – EF Core AppDbContext"] --> DB[("SQLite")]
    C -- "ViewModel" --> V["View – Razor"] --> H["HTML"]
    C -- "API" --> J["JSON"]
```

```text
src/SmashBook.Web/
├── Areas/Admin/        panel administratora (kontrolery + widoki)
├── Controllers/        MVC oraz Api/ (REST)
├── Data/               AppDbContext, migracje, SeedData, DbSeeder
├── Infrastructure/     walidatory, model binder, Identity, rozszerzenia
├── Models/             encje domenowe
├── Services/           logika biznesowa + Email/
├── ViewComponents/     licznik oczekujących rezerwacji
├── ViewModels/         modele formularzy i widoków
├── Views/              widoki Razor, layout, partiale
└── wwwroot/            css/ i js/ (booking.js, admin.js, validation.js …)
tests/SmashBook.Tests/  testy xUnit
tools/report/           generator zrzutów ekranu i sprawozdania PDF
docs/                   diagramy, szablon sprawozdania, notatki wydań
```

## Model danych

```mermaid
erDiagram
    AspNetUsers ||--o{ Reservations : "składa"
    ServiceCategories ||--o{ Services : "grupuje"
    Services ||--o{ TimeSlots : "udostępnia"
    Services ||--o{ Reservations : "dotyczy"
    TimeSlots ||--o{ Reservations : "zajmuje"

    Services {
        int Id PK
        int CategoryId FK
        string Name
        decimal Price
        int DurationMinutes
        int MaxParticipants
        bool IsActive
    }
    TimeSlots {
        int Id PK
        int ServiceId FK
        datetime StartTime
        datetime EndTime
        int Capacity
    }
    Reservations {
        int Id PK
        string UserId FK
        int ServiceId FK
        int TimeSlotId FK
        datetime Date
        string Status
        decimal TotalPrice
    }
```

Pełny diagram: [`docs/images/erd.svg`](docs/images/erd.svg).

## REST API

| Metoda i adres | Dostęp | Opis |
| --- | --- | --- |
| `GET /api/services` | publiczny | aktywne usługi z ceną i najbliższym wolnym terminem |
| `GET /api/services/{id}/dates?from=RRRR-MM-DD&to=RRRR-MM-DD` | publiczny | dni z wolnymi terminami |
| `GET /api/services/{id}/slots?date=RRRR-MM-DD` | publiczny | godziny w danym dniu i liczba wolnych miejsc |
| `GET /api/admin/calendar?start=…&end=…&serviceId=` | `Admin` | zdarzenia kalendarza FullCalendar |
| `GET /health` | publiczny | stan aplikacji |

## Testy i CI/CD

```bash
dotnet test
```

Testy (`tests/SmashBook.Tests`) działają na SQLite w pamięci i obejmują reguły rezerwacji, przejścia statusów,
generator terminów oraz formatowanie. Czas jest zamrożony przez `TimeProvider`.

- **CI** (`.github/workflows/ci.yml`) – build i testy przy każdym pushu i pull requeście do `main` / `develop`.
- **Release** (`.github/workflows/release.yml`) – po wypchnięciu tagu `v*`: testy, `dotnet publish`,
  automatyczne zrzuty ekranu, sprawozdanie PDF i wydanie GitHub z paczką ZIP i PDF.

## Sprawozdanie PDF i zrzuty ekranu

Generator w `tools/report` kompiluje aplikację, uruchamia ją na czystej bazie, przechodzi przez wszystkie widoki
jako gość, użytkownik i administrator (Playwright), zapisuje zrzuty w `docs/screenshots/` i składa
`artifacts/SmashBook-dokumentacja.pdf` z szablonu `docs/report/report.html`.

```bash
# Linux / macOS
./scripts/generate-report.sh --author "Imię Nazwisko"
# Windows (PowerShell)
.\scripts\generate-report.ps1 --author "Imię Nazwisko"
```

Wymaga Node.js 20+. Samo złożenie PDF z istniejących zrzutów: `node tools/report/generate.mjs --pdf-only`.

## Praca z repozytorium

- `main` – wersje wydane (tagi `vX.Y.Z`), `develop` – integracja,
  `feature/*` – nowe funkcje, `release/*` – przygotowanie wydania.
- Commity w konwencji [Conventional Commits](https://www.conventionalcommits.org/pl/v1.0.0/),
  zmiany opisane w [`CHANGELOG.md`](CHANGELOG.md).
- Szczegóły: [`CONTRIBUTING.md`](CONTRIBUTING.md).

## Licencja

Projekt udostępniony na licencji [MIT](LICENSE).
