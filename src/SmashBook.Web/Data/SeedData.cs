namespace SmashBook.Web.Data;

/// <summary>
/// Dane słownikowe zapisywane w migracji (EF Core <c>HasData</c>).
/// Obiekty anonimowe nie mają nawigacji, więc EF zapisuje wyłącznie wartości kolumn.
/// </summary>
public static class SeedData
{
    public static readonly object[] Categories =
    [
        new { Id = 1, Name = "Korty", Description = "Wynajem kortów na godziny: mączka ceglana, nawierzchnia twarda i hala.", Icon = "bi-grid-3x3", DisplayOrder = 1 },
        new { Id = 2, Name = "Treningi", Description = "Zajęcia z trenerem – indywidualne i w małych grupach.", Icon = "bi-stopwatch", DisplayOrder = 2 },
        new { Id = 3, Name = "Warsztaty", Description = "Spotkania tematyczne prowadzone przez trenerów klubu.", Icon = "bi-people", DisplayOrder = 3 }
    ];

    public static readonly object[] Services =
    [
        new { Id = 1, CategoryId = 1, Name = "Kort ceglany nr 1", Description = "Klasyczna mączka ceglana: wolniejsza piłka i dłuższe wymiany. Kort oświetlony do 21:00.", Price = 90m, DurationMinutes = 60, MaxParticipants = 1, IsActive = true },
        new { Id = 2, CategoryId = 1, Name = "Kort twardy nr 2", Description = "Szybka nawierzchnia akrylowa z równym odbiciem piłki. Dobry wybór do gry ofensywnej.", Price = 80m, DurationMinutes = 60, MaxParticipants = 1, IsActive = true },
        new { Id = 3, CategoryId = 1, Name = "Kort w hali", Description = "Zadaszony i ogrzewany kort – gra niezależnie od pogody, także zimą.", Price = 120m, DurationMinutes = 60, MaxParticipants = 1, IsActive = true },
        new { Id = 4, CategoryId = 2, Name = "Trening indywidualny", Description = "Godzina pracy z trenerem nad techniką uderzeń, serwisem i taktyką. Dla każdego poziomu zaawansowania.", Price = 180m, DurationMinutes = 60, MaxParticipants = 1, IsActive = true },
        new { Id = 5, CategoryId = 2, Name = "Trening grupowy", Description = "Zajęcia w grupie do 4 osób: rozgrzewka, ćwiczenia techniczne i gra punktowa. Cena za osobę.", Price = 70m, DurationMinutes = 90, MaxParticipants = 4, IsActive = true },
        new { Id = 6, CategoryId = 3, Name = "Warsztaty gry deblowej", Description = "Dwie godziny o ustawieniu, komunikacji i schematach gry w parze. Prowadzi trener klubowy.", Price = 150m, DurationMinutes = 120, MaxParticipants = 8, IsActive = true },
        new { Id = 7, CategoryId = 1, Name = "Kort trawiasty", Description = "Kort sezonowy otwierany latem. Poza sezonem rezerwacje są wyłączone.", Price = 140m, DurationMinutes = 60, MaxParticipants = 1, IsActive = false }
    ];
}
