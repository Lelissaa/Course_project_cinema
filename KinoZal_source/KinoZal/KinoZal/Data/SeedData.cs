using KinoZal.Models;

namespace KinoZal.Data;

/// <summary>Начальное наполнение базы при первом запуске программы.</summary>
public static class SeedData
{
    public static CinemaData Create(DateTime today)
    {
        var data = new CinemaData();

        data.Users.Add(new Employee
        {
            Id = 1, Login = "admin", PasswordHash = PasswordHasher.Hash("admin123"),
            FullName = "Администратор кинотеатра", Email = "admin@kinozal.local", IsAdmin = true
        });
        data.Users.Add(new Employee
        {
            Id = 2, Login = "kassir", PasswordHash = PasswordHasher.Hash("kassir123"),
            FullName = "Кассир Смирнова А.В.", Email = "kassa@kinozal.local", IsAdmin = false
        });
        data.Users.Add(new Viewer
        {
            Id = 3, Login = "user", PasswordHash = PasswordHasher.Hash("user123"),
            FullName = "Иван Петров", Email = "ivan@example.com", Phone = "+7 900 123-45-67",
            BonusPoints = 150
        });

        data.Halls.Add(new Hall { Id = 1, Name = "Зал 1 «Большой»", Rows = 8, SeatsPerRow = 12, VipRows = new List<int> { 7, 8 } });
        data.Halls.Add(new Hall { Id = 2, Name = "Зал 2 «Малый»", Rows = 6, SeatsPerRow = 10, VipRows = new List<int> { 6 } });
        data.Halls.Add(new Hall { Id = 3, Name = "Зал 3 «VIP»", Rows = 4, SeatsPerRow = 8, VipRows = new List<int> { 1, 2, 3, 4 } });

        data.Movies.Add(new Movie
        {
            Id = 1, Title = "Интерстеллар", Genre = "Фантастика", DurationMinutes = 169, AgeRating = "12+",
            Director = "Кристофер Нолан", Year = 2014,
            Description = "Группа исследователей отправляется через червоточину в поисках планеты, пригодной для жизни человечества."
        });
        data.Movies.Add(new Movie
        {
            Id = 2, Title = "Дюна: Часть вторая", Genre = "Фантастика", DurationMinutes = 166, AgeRating = "12+",
            Director = "Дени Вильнёв", Year = 2024,
            Description = "Пол Атрейдес объединяется с фрименами, чтобы отомстить заговорщикам, уничтожившим его семью."
        });
        data.Movies.Add(new Movie
        {
            Id = 3, Title = "Мастер и Маргарита", Genre = "Драма", DurationMinutes = 157, AgeRating = "18+",
            Director = "Михаил Локшин", Year = 2024,
            Description = "Экранизация романа М. А. Булгакова о визите Воланда в Москву 1930-х годов."
        });
        data.Movies.Add(new Movie
        {
            Id = 4, Title = "Чебурашка", Genre = "Семейный", DurationMinutes = 113, AgeRating = "6+",
            Director = "Дмитрий Дьяченко", Year = 2023,
            Description = "Добрая история о необычном пушистом зверьке, который поселился в приморском городке."
        });
        data.Movies.Add(new Movie
        {
            Id = 5, Title = "Начало", Genre = "Триллер", DurationMinutes = 148, AgeRating = "12+",
            Director = "Кристофер Нолан", Year = 2010,
            Description = "Специалист по проникновению в сны получает задание не украсть идею, а внедрить её."
        });

        // Расписание на 7 дней: в каждом зале по четыре сеанса в день.
        var times = new[] { new TimeSpan(10, 0, 0), new TimeSpan(13, 30, 0), new TimeSpan(17, 0, 0), new TimeSpan(20, 30, 0) };
        int sessionId = 1;
        for (int day = 0; day < 7; day++)
        {
            foreach (var hall in data.Halls)
            {
                for (int i = 0; i < times.Length; i++)
                {
                    int movieId = (day + hall.Id + i) % data.Movies.Count + 1;
                    decimal price = times[i].Hours >= 17 ? 450m : 350m;
                    data.Sessions.Add(new Session
                    {
                        Id = sessionId++,
                        MovieId = movieId,
                        HallId = hall.Id,
                        StartTime = today.AddDays(day).Add(times[i]),
                        BasePrice = price
                    });
                }
            }
        }

        return data;
    }
}
