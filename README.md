# AutoTJ

AutoTJ — веб-сайт для поиска, просмотра и размещения объявлений о продаже автомобилей в Таджикистане.

Проект состоит из backend на ASP.NET Core и frontend, который включает статические HTML-страницы сайта и отдельную React/Vite-заготовку.

## Возможности сайта

- регистрация и вход пользователей;
- JWT-аутентификация;
- просмотр каталога автомобилей;
- поиск и фильтрация объявлений;
- просмотр страницы отдельного автомобиля;
- создание, редактирование и удаление собственных объявлений;
- загрузка до 8 фотографий автомобиля;
- добавление автомобилей в избранное;
- просмотр и редактирование профиля пользователя;
- загрузка и удаление аватара пользователя;
- счётчик просмотров автомобилей;
- хранение данных в SQL Server.

> Текущая модель статусов автомобилей содержит `Published` и `Sold`. В публичный каталог попадают опубликованные автомобили. Административные endpoints модерации в текущей версии проекта не зарегистрированы.

## Технологии

### Backend

- .NET 10;
- ASP.NET Core Web API;
- Entity Framework Core 10;
- SQL Server;
- ASP.NET Core Identity;
- JWT Bearer Authentication;
- OpenAPI в режиме Development;
- CORS для локального frontend.

### Frontend

- HTML5 и CSS3;
- JavaScript modules;
- React 19;
- Vite;
- React Router;
- Bootstrap;
- Oxlint.

## Структура проекта

```text
AutoTJ/
├── Controllers/          API-контроллеры
│   ├── AuthController    регистрация и вход
│   ├── CarsController    каталог и объявления автомобилей
│   ├── FavoritesController избранные автомобили
│   └── ProfileController профиль и аватар
├── Data/                 DbContext и миграции EF Core
├── DTOs/                 модели запросов и ответов API
├── Entities/             сущности базы данных
├── Repositories/         работа с данными
├── Services/             бизнес-логика автомобилей, избранного и JWT
├── wwwroot/uploads/      загруженные фотографии автомобилей и аватары
├── frontend/             frontend проекта
│   ├── *.html            основные статические страницы сайта
│   ├── src/              React/Vite-приложение
│   └── package.json      frontend-зависимости и команды
├── Program.cs            регистрация сервисов и middleware
├── appsettings.json      конфигурация подключения к базе и JWT
└── AutoTJ.csproj         файл backend-проекта
```

## Требования

Перед запуском установите:

- .NET SDK 10;
- Node.js и npm;
- SQL Server Express с экземпляром `SQLEXPRESS` либо измените connection string;
- Visual Studio 2026 или другую IDE с поддержкой .NET 10.

## Настройка базы данных

По умолчанию backend использует SQL Server:

```text
Server=.\SQLEXPRESS;Database=AutoTJ;Trusted_Connection=True;TrustServerCertificate=True;MultipleActiveResultSets=true
```

Строка подключения находится в `AutoTJ/appsettings.json` в секции `ConnectionStrings:DefaultConnection`.

Если параметры SQL Server отличаются, измените эту строку перед запуском.

Для применения миграций выполните из корня репозитория:

```powershell
dotnet ef database update --project .\AutoTJ\AutoTJ.csproj --startup-project .\AutoTJ\AutoTJ.csproj
```

Основные таблицы базы данных:

- автомобили и фотографии автомобилей;
- пользователи ASP.NET Identity;
- избранное;
- сообщения;
- роли и claims Identity.

## Запуск backend

Откройте PowerShell в корне репозитория и выполните:

```powershell
dotnet restore .\AutoTJ\AutoTJ.csproj
dotnet build .\AutoTJ\AutoTJ.csproj
dotnet run --project .\AutoTJ\AutoTJ.csproj --launch-profile http
```

Backend будет доступен по адресу:

```text
http://localhost:5252
```

HTTPS-профиль использует:

```text
https://localhost:7000
```

В режиме Development OpenAPI доступен через endpoint, настроенный ASP.NET Core.

## Запуск frontend

### React/Vite-приложение

```powershell
Set-Location .\AutoTJ\frontend
npm install
npm run dev
```

Обычно Vite запускается по адресу:

```text
http://localhost:5173
```

Для production-сборки:

```powershell
npm run build
```

Для проверки lint:

```powershell
npm run lint
```

### Статические HTML-страницы

В папке `AutoTJ/frontend` также находятся страницы:

- `Home.html` — главная страница;
- `Cotalog.html` — каталог автомобилей;
- `CarDetails.html` — детали автомобиля;
- `CreateListing.html` — создание объявления;
- `Login.html` — вход;
- `Register.html` — регистрация;
- `Profile.html` — профиль пользователя;
- `Favorites.html` — избранное;
- `Messages.html` — сообщения;
- `About.html` — информация о сайте;
- `Contacts.html` — контакты;
- `Rules.html` — правила сайта;
- `Privacy.html` — политика конфиденциальности.

Для корректной работы запросов к API лучше открывать frontend через Vite, Live Server или другой локальный HTTP-сервер, а не через `file://`.

## Авторизация

Регистрация:

```http
POST http://localhost:5252/api/auth/register
Content-Type: application/json

{
  "firstName": "Иван",
  "lastName": "Иванов",
  "email": "ivan@example.com",
  "phoneNumber": "+992900000000",
  "password": "Password123!",
  "confirmPassword": "Password123!"
}
```

Вход:

```http
POST http://localhost:5252/api/auth/login
Content-Type: application/json

{
  "email": "ivan@example.com",
  "password": "Password123!",
  "rememberMe": true
}
```

В ответе backend возвращает JWT. Для защищённых запросов его нужно передавать так:

```http
Authorization: Bearer <JWT_TOKEN>
```

## API автомобилей

Базовый адрес:

```text
/api/cars
```

| Метод | URL | Доступ | Назначение |
|---|---|---|---|
| GET | `/api/cars` | публичный | каталог автомобилей с поиском и фильтрами |
| GET | `/api/cars/filters` | публичный | доступные значения фильтров |
| GET | `/api/cars/{id}` | публичный | опубликованный автомобиль |
| GET | `/api/cars/my` | авторизованный | объявления текущего пользователя |
| GET | `/api/cars/{id}/edit` | владелец | данные объявления для редактирования |
| POST | `/api/cars` | авторизованный | создание объявления |
| PUT | `/api/cars/{id}` | владелец | изменение объявления |
| DELETE | `/api/cars/{id}` | владелец | удаление объявления |
| POST | `/api/cars/images` | авторизованный | загрузка фотографий автомобиля |

Поддерживаемые изображения автомобиля:

- JPG;
- PNG;
- WEBP;
- максимум 8 файлов;
- максимум 10 МБ на один файл.

Изображения сохраняются в `AutoTJ/wwwroot/uploads/cars` и доступны через `/uploads/cars/...`.

## API избранного

Базовый адрес:

```text
/api/favorites
```

| Метод | URL | Назначение |
|---|---|---|
| GET | `/api/favorites` | список избранных автомобилей пользователя |
| GET | `/api/favorites/ids` | идентификаторы избранных автомобилей |
| POST | `/api/favorites` | добавить автомобиль в избранное |
| DELETE | `/api/favorites/{carId}` | удалить автомобиль из избранного |

Пример добавления:

```json
{
  "carId": "00000000-0000-0000-0000-000000000000"
}
```

## API профиля

Базовый адрес:

```text
/api/users
```

| Метод | URL | Назначение |
|---|---|---|
| GET | `/api/users/me` | получить текущий профиль |
| PUT | `/api/users/me` | изменить имя, фамилию и телефон |
| POST | `/api/users/me/avatar` | загрузить аватар |
| DELETE | `/api/users/me/avatar` | удалить аватар |

Аватары сохраняются в `AutoTJ/wwwroot/uploads/avatars`. Максимальный размер — 5 МБ; разрешены JPG, PNG и WEBP.

## Логика объявлений

- владелец определяется по JWT, а не по данным frontend;
- пользователь может редактировать и удалять только свои объявления;
- публичный каталог использует опубликованные автомобили;
- статус `Sold` используется для обозначения проданного автомобиля;
- изображения загружаются отдельным запросом до или после сохранения объявления;
- поля `EngineVolume`, `Drive`, `Condition` и `ViewCount` хранят дополнительные данные автомобиля.

## Безопасность

- JWT-секрет хранится в конфигурации и не должен публиковаться в открытом репозитории;
- production-секреты рекомендуется передавать через User Secrets, переменные окружения или защищённое хранилище;
- SQL Server credentials не следует хранить в Git;
- доступ к защищённым API выполняется только с Bearer-токеном;
- CORS в Development разрешает локальные источники, в production список источников ограничен.

## Полезные команды

```powershell
# Восстановить зависимости backend
dotnet restore .\AutoTJ\AutoTJ.csproj

# Собрать backend
dotnet build .\AutoTJ\AutoTJ.csproj

# Запустить backend
dotnet run --project .\AutoTJ\AutoTJ.csproj --launch-profile http

# Обновить базу данных
dotnet ef database update --project .\AutoTJ\AutoTJ.csproj --startup-project .\AutoTJ\AutoTJ.csproj

# Frontend
Set-Location .\AutoTJ\frontend
npm install
npm run dev
npm run build
npm run lint
```

## Автор проекта

**AutoTJ** — проект для публикации и поиска автомобильных объявлений в Таджикистане.
