# КиноЗал — приложение для кинотеатра (C#, Windows Forms)

Курсовой проект по дисциплине «Программная инженерия».

## Запуск

1. Установите Visual Studio 2026 с рабочей нагрузкой «Разработка классических приложений .NET» (.NET 10 SDK).
2. Откройте `KinoZal.sln`.
3. Нажмите F5 (сборка Debug | Any CPU).

Внешние пакеты NuGet не используются — только стандартная библиотека .NET 10 (Windows Forms, System.Text.Json).

Если установлена только Visual Studio 2022 с .NET 8 SDK, замените в `KinoZal/KinoZal.csproj`
`net10.0-windows` на `net8.0-windows` — код совместим с обеими версиями.
Учтите, что поддержка .NET 8 завершена 10.11.2026, поэтому основной целевой платформой выбрана .NET 10 (LTS).

Главное окно открывается развёрнутым на весь экран; клавиша **F11** переключает полноэкранный режим без рамки
(удобно для кассы и терминала самообслуживания). Список фильмов и карточка сеансов растягиваются под размер экрана.

При первом запуске создаётся файл данных `%AppData%\KinoZal\cinema_data.json`
с демонстрационным репертуаром на 7 дней. Чтобы начать «с чистого листа», удалите этот файл.

## Демо-учётные записи

| Роль          | Логин  | Пароль    |
|---------------|--------|-----------|
| Администратор | admin  | admin123  |
| Кассир        | kassir | kassir123 |
| Зритель       | user   | user123   |

Тестовая карта для оплаты (платёж эмулируется): `4111 1111 1111 1111`, срок — любой будущий (например, `12/29`), CVV — любые три цифры.

## Структура

```
KinoZal/
  Models/    Movie, Hall, Session, Ticket (+TicketStatus), User → Viewer / Employee
  Data/      DataStore (JSON-хранилище), SeedData (начальные данные)
  Services/  AuthService, BookingService, PaymentService, CatalogService, ReportService
  Forms/     LoginForm, RegisterForm, MainForm, SeatSelectionForm, PaymentForm,
             MyTicketsForm, TicketCheckForm, AdminForm, MovieEditForm
  UI/        Ui (оформление), TicketPrinter (печать билетов)
```
