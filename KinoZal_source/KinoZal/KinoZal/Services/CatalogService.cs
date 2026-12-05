using KinoZal.Data;
using KinoZal.Models;

namespace KinoZal.Services;

/// <summary>Ведение репертуара (фильмы) и расписания (сеансы) администратором.</summary>
public class CatalogService
{
    /// <summary>Перерыв между сеансами в одном зале на уборку.</summary>
    public static readonly TimeSpan CleaningBreak = TimeSpan.FromMinutes(15);

    private readonly DataStore _store;

    public CatalogService(DataStore store)
    {
        _store = store;
    }

    public IEnumerable<string> GetGenres() =>
        _store.Data.Movies.Select(m => m.Genre).Distinct().OrderBy(g => g);

    public void SaveMovie(Movie movie)
    {
        if (string.IsNullOrWhiteSpace(movie.Title))
            throw new CatalogException("Укажите название фильма.");
        if (movie.DurationMinutes < 30 || movie.DurationMinutes > 300)
            throw new CatalogException("Длительность фильма должна быть от 30 до 300 минут.");

        if (string.IsNullOrWhiteSpace(movie.Genre))
            throw new CatalogException("Укажите жанр фильма.");

        if (movie.Id == 0)
        {
            movie.Id = _store.NextMovieId();
            _store.Data.Movies.Add(movie);
        }
        else
        {
            var existing = _store.GetMovie(movie.Id) ?? throw new CatalogException("Фильм не найден.");
            existing.Title = movie.Title;
            existing.Genre = movie.Genre;
            existing.DurationMinutes = movie.DurationMinutes;
            existing.AgeRating = movie.AgeRating;
            existing.Director = movie.Director;
            existing.Year = movie.Year;
            existing.Description = movie.Description;
        }
        _store.Save();
    }

    public void DeleteMovie(Movie movie)
    {
        bool hasFutureSessions = _store.Data.Sessions.Any(s => s.MovieId == movie.Id && s.StartTime > DateTime.Now);
        if (hasFutureSessions)
            throw new CatalogException("Нельзя удалить фильм, на который запланированы сеансы.");
        _store.Data.Movies.Remove(movie);
        _store.Save();
    }

    public Session AddSession(int movieId, int hallId, DateTime start, decimal basePrice)
    {
        var movie = _store.GetMovie(movieId) ?? throw new CatalogException("Выберите фильм.");
        var hall = _store.GetHall(hallId) ?? throw new CatalogException("Выберите зал.");
        if (start <= DateTime.Now)
            throw new CatalogException("Сеанс можно запланировать только на будущее время.");
        if (basePrice <= 0)
            throw new CatalogException("Цена билета должна быть больше нуля.");

        DateTime end = start.AddMinutes(movie.DurationMinutes) + CleaningBreak;
        foreach (var other in _store.Data.Sessions.Where(s => s.HallId == hall.Id))
        {
            var otherMovie = _store.GetMovie(other.MovieId);
            int otherDuration = otherMovie?.DurationMinutes ?? 0;
            DateTime otherEnd = other.StartTime.AddMinutes(otherDuration) + CleaningBreak;
            bool overlaps = start < otherEnd && other.StartTime < end;
            if (overlaps)
                throw new CatalogException(
                    $"{hall.Name} занят: сеанс «{otherMovie?.Title}» в {other.StartTime:dd.MM HH:mm}.");
        }

        var session = new Session
        {
            Id = _store.NextSessionId(),
            MovieId = movie.Id,
            HallId = hall.Id,
            StartTime = start,
            BasePrice = basePrice
        };
        _store.Data.Sessions.Add(session);
        _store.Save();
        return session;
    }

    public void DeleteSession(Session session)
    {
        bool hasTickets = _store.Data.Tickets.Any(t => t.SessionId == session.Id && t.OccupiesSeat);
        if (hasTickets)
            throw new CatalogException("На сеанс уже проданы или забронированы билеты — удаление невозможно.");
        _store.Data.Sessions.Remove(session);
        _store.Save();
    }
}
