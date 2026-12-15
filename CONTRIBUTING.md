# Zasady pracy z repozytorium

## Gałęzie

| Gałąź | Przeznaczenie |
| --- | --- |
| `main` | kod wydany; każde wydanie oznaczone tagiem `vX.Y.Z` |
| `develop` | integracja ukończonych funkcji |
| `feature/<nazwa>` | nowa funkcja, tworzona od `develop` |
| `fix/<nazwa>` | poprawka błędu, tworzona od `develop` |
| `release/<wersja>` | przygotowanie wydania (wersja, CHANGELOG), łączona do `main` i z powrotem do `develop` |

Gałęzie łączymy przez pull request z opcją *merge commit* (`--no-ff`), aby historia pokazywała, z której gałęzi
pochodzą zmiany.

## Commity

Stosujemy [Conventional Commits](https://www.conventionalcommits.org/pl/v1.0.0/):

```text
<typ>(<obszar>): <opis w trybie rozkazującym>
```

Typy: `feat`, `fix`, `refactor`, `test`, `docs`, `style`, `build`, `ci`, `chore`.
Przykłady: `feat(reservations): add booking form with AJAX slot loading`, `fix(admin): keep filters after approval`.

## Przed wysłaniem pull requesta

```bash
dotnet build
dotnet test
```

- nowa logika biznesowa ma testy w `tests/SmashBook.Tests`,
- zmiana modelu danych ma migrację EF Core (`dotnet ef migrations add … --output-dir Data/Migrations`),
- opis zmian trafia do sekcji *Unreleased* w `CHANGELOG.md`.

## Wydanie

1. `git switch -c release/X.Y.Z develop`
2. Podnieś `<Version>` w `src/SmashBook.Web/SmashBook.Web.csproj`, przenieś wpisy z *Unreleased* do nowej wersji
   w `CHANGELOG.md` i dodaj `docs/releases/vX.Y.Z.md`.
3. Połącz gałąź do `main`, oznacz tagiem `vX.Y.Z` (`git tag -a`), połącz `main` z powrotem do `develop`.
4. Wypchnięcie tagu uruchamia workflow **Release**, który publikuje paczkę i sprawozdanie PDF.
